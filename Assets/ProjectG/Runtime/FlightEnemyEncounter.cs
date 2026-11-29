using System.Collections.Generic; // 레이더에 전달할 활성 적 좌표
using UnityEngine; // 일반 마물 시험 씬
using UnityEngine.InputSystem; // 전투 시험 시작 키

namespace ProjectG // 프로젝트 게임 영역
{
    public sealed class FlightEnemyEncounter : MonoBehaviour // 연습 또는 스테이지의 실제 적 전투
    {
        [System.Serializable] // 씬에서 웨이브마다 조정할 정보
        private sealed class StageWave // 예정된 출현 시각과 경로형 적
        {
            [Min(0f)] public float startsAt; // 전투 진행 시간 기준 출발 시각
            public FlightEnemyRoute[] enemies; // 이 웨이브의 적 배치 그룹
            public FlightStageBoss boss; // 일반 적 배치 사이 또는 마지막에 등장하는 보스
        }

        [SerializeField] private FlightPilotVitals pilot; // 실제 플레이어 생존 상태
        [SerializeField] private FlightThreatPool pool; // 마물들이 함께 쓰는 적탄 풀
        [SerializeField] private FlightEnemyRoute[] routes; // 씬에서 조정하는 마물 경로
        [SerializeField] private FlightEnemy openingEnemy; // 출격 직후 첫 웨이브의 시험 표적
        [SerializeField] private FlightBindings bindings; // 설정에서 지정한 웨이브 키
        [SerializeField] private StageWave[] stageWaves = System.Array.Empty<StageWave>(); // 실전 항로의 순차 출현 목록
        [SerializeField, Min(0f)] private float stageEndTime = 80f; // 드롭 회수 구간의 시험 종료 시각
        [SerializeField] private StageWave[] bossRushWaves = System.Array.Empty<StageWave>(); // 동일 보스의 독립 출현 배열
        [SerializeField] private StageWave[] expeditionBattle = System.Array.Empty<StageWave>(); // 교전 분기의 시험 웨이브
        [SerializeField] private StageWave[] expeditionFinal = System.Array.Empty<StageWave>(); // 같은 실제 최종 보스의 탐험 배치
        [SerializeField, Min(0f)] private float expeditionBattleEnds = 19f; // 마지막 마물 이탈 뒤 완료 시각
        [SerializeField] private FlightExperience experience; // 보스 러시에서 금지할 본편 XP
        [SerializeField] private FlightEnhancements drops; // 따로 지급하는 일반 항로의 아이템
        private Vector3 openingPosition; // 재출격할 때 첫 적이 나타날 위치
        private Quaternion openingRotation; // 첫 적의 원래 비행 방향
        private FlightEnemy[] trainingTargets; // 자유 훈련에서 표시할 다중 표적
        private bool menuControlled; // 독립 훈련에서는 메뉴로 웨이브 선택
        private bool stopped; // 완료·실패·포기 뒤의 시간 고정 상태
        private FlightStageBoss activeBoss; // 현재 보스 전투와 격파 알림 대상
        private float phaseStartedAt; // 보스 격파 뒤 후속 일정의 기준 시각
        private string sortieId; // 실제 첫 전투부터 유효한 영구 정산 ID
        private FlightWeapon playerWeapon; // 해당 출격의 실제 유효 적중 기록
        private int researchNormalKills; // 이번 본편 출격의 지정 일반 적 처치 수
        private int researchEliteKills; // 이번 본편 출격의 지정 정예 적 처치 수
        private bool researchMidBoss; // 이번 본편 출격의 실제 중간 보스 격파
        private bool rewardFinalBoss; // 이번 본편 출격의 실제 최종 보스 격파
        private Transform survey; // 제1장 조사 임무의 실제 관측 위치
        private int surveyed; // 이번 출격에서 확인한 관측 위치 수
        private FlightStoryDirector story; // 진행 제어 값
        private bool storyRequested; // 스토리 실행 값

        internal FlightStoryDirector Story => story; // 진행 제어 결과 선택
        internal bool IsStoryFailure => story != null && story.Failed; // 실패 결과 선택
        internal bool StoryNeedsReceipt => story != null && story.NeedsReceipt; // 영수증 결과 선택
        internal FlightEnemy StoryTemplate => openingEnemy != null ? openingEnemy : routes.Length > 0 ? routes[0].GetComponent<FlightEnemy>() : null; // 적 결과 선택

        public int WaveNumber { get; private set; } = 1; // 시작 웨이브 번호
        public float ElapsedSeconds
        {
            get; private set;
        } // 전투 시계의 경과 시간
        public float TotalSeconds
        {
            get; private set;
        } // 메뉴와 카드 선택을 포함한 소요 시간
        public bool IsStageComplete
        {
            get; private set;
        } // 일반 전투 항로의 종료 상태
        public bool IsPreparing => storyRequested ? story == null || story.Attempt == null || !story.Attempt.CombatStarted : IsStage && !stopped && ElapsedSeconds < stageWaves[0].startsAt; // 실제 첫 전투 전 준비
        public bool IsMidBossActive => storyRequested ? story != null && story.MidBossActive : activeBoss is FlightMidBoss; // 중간 활성 결과 선택
        public bool IsFinalBossActive => storyRequested ? story != null && story.FinalBossActive : activeBoss is FlightFinalBoss; // 최종 활성 결과 선택
        public bool IsBossRush => Mode == FlightSortieMode.BossRush; // 출격 시 결정한 연속 보스 모드
        public bool IsBossPractice => FlightSortieChoice.IsBossPractice(Mode); // 본편 정산과 기록에서 분리한 단독 훈련
        public bool IsExpedition => Mode == FlightSortieMode.Expedition; // 지도에서 들어간 탐험 전투
        public int ChapterMission => Mode == FlightSortieMode.ChapterRecon ? 1 : Mode == FlightSortieMode.ChapterDefense ? 2 : 0; // 지정 임무 번호
        internal bool ChapterStopped => stopped; // 제1장 전투 종료 여부
        internal string ChapterObjective => ChapterMission == 1 ? $"표식까지 비행해 항로 흔적 관측 ({surveyed}/3)" : "기존 비행 시험 보스를 저지해 관측소 항로 확보"; // 현재 임무 목표
        internal FlightSortieMode Mode
        {
            get; private set;
        } // 실제 씬에 고정한 도전 방식
        private bool IsStage => stageWaves.Length > 0; // 실전 웨이브의 씬 등록 여부
        internal bool CanSwitchPilot => !storyRequested && Mode == FlightSortieMode.Story && (!IsStage || WaveNumber == 0 && !stopped); // 조종사 결과 선택
        private bool HasOpeningTarget => !IsStage && WaveNumber == 1; // 시험 씬의 시작 표적 표시 여부

        public int ActiveEnemyCount // 현재 웨이브에서 아직 보이는 적 수
        {
            get // 실제 활성 개체만 합산
            {
                if (storyRequested)
                    return story != null ? story.ActiveCount : 0; // 활성 개수 조건 확인
                if (HasOpeningTarget) // 시작 시험 표적
                {
                    if (trainingTargets == null) // 원래 시작 표적 한 개
                    {
                        return openingEnemy != null && openingEnemy.gameObject.activeInHierarchy ? 1 : 0; // 현재 살아 있는 원래 표적
                    }
                    int targetCount = 0; // 자유 훈련에서 살아 있는 표적 수
                    foreach (FlightEnemy member in trainingTargets) // 레이더에 등록한 현재 표적
                    {
                        if (member != null && member.gameObject.activeInHierarchy) // 현재 활성화한 실제 피격 표적
                        {
                            targetCount++; // 남은 훈련 표적 누계
                        }
                    }
                    return targetCount; // 반복을 결정할 훈련 표적 수
                }

                int count = activeBoss != null ? 1 : 0; // 보스를 포함한 활성 개체 누계
                foreach (FlightEnemyRoute route in routes) // 씬의 세 경로
                {
                    if (route.gameObject.activeInHierarchy) // 아직 처치·이탈하지 않은 적
                    {
                        count++; // 현재 웨이브에 남아 있는 수
                    }
                }
                return count; // 표시가 참조할 실제 값
            }
        }

        public void CopyActivePositions(List<Vector3> positions) // 레이더에 현재 웨이브의 실제 적 위치 전달
        {
            if (storyRequested)
            {
                positions.Clear();
                story?.CopyPositions(positions);
                return;
            } // 클리어 조건 확인
            positions.Clear(); // 이전 웨이브의 표시 제거
            if (HasOpeningTarget) // 시험 전투의 실제 표적
            {
                if (trainingTargets != null) // 여러 표적을 선택한 자유 훈련
                {
                    foreach (FlightEnemy member in trainingTargets) // 정식 레이더와 같은 실제 표적 좌표
                    {
                        if (member != null && member.gameObject.activeInHierarchy) // 아직 격파하지 않은 표적
                        {
                            positions.Add(member.transform.position); // 해당 표적의 현재 위치
                        }
                    }
                    return; // 다중 훈련 중 원래 단일 표시 중복 방지
                }
                if (openingEnemy != null && openingEnemy.gameObject.activeInHierarchy) // 처치 전에만 표시
                {
                    positions.Add(openingEnemy.transform.position); // 시작 표적의 현재 월드 좌표
                }
                return; // 초기에는 경로 마물 없음
            }

            if (activeBoss != null) // 현재 활성 보스의 실제 위치
            {
                positions.Add(activeBoss.transform.position); // 레이더 및 전투 목표 갱신
            }
            foreach (FlightEnemyRoute route in routes) // 현재 웨이브의 이동 중인 적
            {
                if (route.gameObject.activeInHierarchy) // 처치·이탈 전의 실제 적
                {
                    positions.Add(route.transform.position); // 레이더와 같은 프레임의 위치
                }
            }
        }

        private void Awake() // 첫 웨이브의 배치 기억
        {
            storyRequested = FlightStorySelection.Pending != null; // 스토리 실행 값 갱신
            ApplyModeWaves(); // 출격 방식에 맞게 별도의 편집된 웨이브 사용
            if (IsStage) // 실전 씬의 준비 상태
            {
                WaveNumber = 0; // 첫 출현 전까지 웨이브 미시작
                playerWeapon = pilot.GetComponent<FlightWeapon>(); // 정식 출격의 실제 과제 공급원
                if (Mode == FlightSortieMode.Story) // 본편에서만 영구 저장 복구
                {
                    FlightProgress.Current.Recover(); // 본편을 직접 열었을 때 이전 출격 복원
                }
            }
            else if (openingEnemy != null) // 편집 가능한 시작 표적
            {
                openingPosition = openingEnemy.transform.position; // 초기 등장 위치
                openingRotation = openingEnemy.transform.rotation; // 초기 회전
            }
        }

        private void Start() // 본편과 분리한 모드의 보상과 성장 설정
        {
            if (storyRequested) // 스토리 실행 조건 확인
            {
                StopTrial(); // 스토리 실행 처리
                if (openingEnemy != null)
                    openingEnemy.gameObject.SetActive(false); // 활성 조건 확인
                pool.ReturnAll(); // 스토리 실행 처리
                FlightStorySelection.StartInScene(this, pilot, pool); // 준비가 끝난 스토리만 진입
                return; // 기존 출격·훈련과 웨이브 상태 격리
            }
            if (ChapterMission == 1) // 제1장 항로 조사 출격
            {
                ResetSurvey(); // 첫 관측 위치 준비
            }
            if (IsExpedition) // 정상 본편의 영구 보상과 별개인 임시 성장
            {
                experience.RestoreExpedition(FlightExpedition.Current.carry); // 앞 전투 결과의 체력과 레벨 및 카드
            }
            else if (Mode != FlightSortieMode.Story) // 별도 도전의 규칙대로 성장
            {
                experience.enabled = false; // 레벨업과 경험치 조각 제외
                drops.enabled = false; // 중간 보스의 본편 강화 아이템 제외
            }
        }

        private void ApplyModeWaves() // 같은 씬의 모드별 출현 목록 등록
        {
            FlightSortieMode requested = FlightSortieChoice.PendingMode; // 시작 전에 한 번 받은 진입점
            if (requested == FlightSortieMode.BossRush && bossRushWaves.Length > 0) // 보스가 배치된 실전 씬
            {
                Mode = requested; // 두 보스 직행 규칙
                stageWaves = bossRushWaves; // 보스 러시 전용 배열
            }
            else if (FlightSortieChoice.IsBossPractice(requested)) // 자유 훈련에서 고른 실제 보스
            {
                Mode = requested; // 보스가 누락된 장면에서도 본편으로 진입하지 않는 훈련 모드
                bool middle = requested == FlightSortieMode.PracticeMidBoss; // 중간 또는 최종 보스 선택
                StageWave bossWave = System.Array.Find(bossRushWaves, wave => wave != null && (middle ? wave.boss is FlightMidBoss : wave.boss is FlightFinalBoss)); // 같은 출현점과 공격을 가진 실제 보스
                stageWaves = bossWave == null ? System.Array.Empty<StageWave>() : new[] { bossWave }; // 선택한 보스 한 마리의 독립 일정
            }
            else if (requested == FlightSortieMode.ChapterRecon && IsStage && FlightProgress.Current.CanStartChapter(1)) // 실제 해금된 항로 조사
            {
                Mode = requested; // 다른 모드의 웨이브와 분리
            }
            else if (requested == FlightSortieMode.ChapterDefense && IsStage && FlightProgress.Current.CanStartChapter(2)) // 실제 해금된 관측소 방어
            {
                foreach (StageWave wave in stageWaves) // 원래 외곽 항로의 편집 자산
                {
                    if (wave.boss is FlightMidBoss) // 정식 제1장 보스 전까지 사용할 기존 상대
                    {
                        Mode = requested; // 별도 진행과 보상 규칙
                        stageWaves = new[] { new StageWave { startsAt = 3f, enemies = System.Array.Empty<FlightEnemyRoute>(), boss = wave.boss } }; // 관측소의 실제 보스 하나
                        break; // 본편의 웨이브 원본 보존
                    }
                }
            }
            else if (requested == FlightSortieMode.Expedition && FlightExpedition.Current != null) // 유효한 탐험 체크포인트
            {
                bool final = FlightExpedition.Current.node == FlightExpeditionNode.Final; // 지도에서 승인한 마지막 상대
                StageWave[] waves = final ? expeditionFinal : expeditionBattle; // 현재 지점의 예정 배치
                if (waves.Length > 0) // 실전 씬의 직렬화 자료 확인
                {
                    Mode = requested; // 별도 탐험 보상과 전투 규칙
                    stageWaves = waves; // 지도에 해당하는 적과 보스
                    stageEndTime = final ? stageEndTime : expeditionBattleEnds; // 마지막 마물 이후 지점 완료
                }
            }
        }

        private void Update() // 연습 시나리오의 입력 확인
        {
            if (storyRequested) // 스토리 실행 조건 확인
            {
                if (story != null && story.Ready && !stopped) // 스토리 실행 조건 확인
                {
                    TotalSeconds += Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime); // 초 값 갱신
                    ElapsedSeconds = (float)story.Attempt.Now; // 경과 시간 초 값 갱신
                    WaveNumber = story.WaveCount; // 웨이브 값 갱신
                }
                return; // 현재 처리 종료
            }
            if (IsStage) // 실전 스테이지의 자동 진행
            {
                UpdateStage(); // 실전 기록과 출현 일정 갱신
                return; // 실전에서 연습 웨이브 키 제외
            }
            if (Time.timeScale == 0f) // 카드 선택 중 연습 진행 동결
            {
                return; // 연습 웨이브를 시작하지 않는 시간
            }
            if (pilot.IsDefeated) // 출격 실패면 전투 시간 중단
            {
                StopTrial(); // 씬의 마물 초기화
                return; // 중단 상태의 시험 시작 차단
            }
            ElapsedSeconds += Time.deltaTime; // 출격 경과 시간 누적
            Keyboard keyboard = menuControlled ? null : Keyboard.current; // 메뉴 훈련과 기본 시험 단축키 분리
            if (keyboard != null && bindings.Pressed(keyboard, FlightAction.Wave)) // 설정한 시험 웨이브 시작
            {
                StartTrial(); // 실제 출현 위치와 체력 복구
            }
        }

        internal void UseTrainingMenu() // 자유 훈련 메뉴만 경로 선택 권한 확보
        {
            menuControlled = true; // 개발용 웨이브 단축키 차단
        }

        internal void SetTrainingTargets(FlightEnemy[] targets) // 다중 훈련의 실제 레이더 연결
        {
            trainingTargets = targets; // 현재 훈련 메뉴가 고른 표적 배열
        }

        public void StartTrial() // 실제 마물 출현 동작
        {
            if (storyRequested)
                return; // 스토리 실행 조건 확인
            if (IsStage) // 실전 일정에 수동 출현 제외
            {
                return; // 씬에 등록된 자동 출현 유지
            }
            StopTrial(); // 이전 마물의 상태 정리
            WaveNumber++; // 새로운 시험 웨이브 번호
            if (openingEnemy != null) // 시작 표적이 연결된 씬
            {
                openingEnemy.gameObject.SetActive(false); // 현재 웨이브 집계에서 정리
            }
            pool.ReturnAll(); // 이전 연습 탄막 정리
            foreach (FlightEnemyRoute route in routes) // 조준형·확산형·돌진형 순회
            {
                route.Begin(pool, pilot.transform); // 마물의 실제 입체 경로 활성화
            }
        }

        internal void RestartTrial() // 시험 출격을 다시 시작할 때
        {
            if (storyRequested) // 스토리 실행 조건 확인
            {
                if (story != null && story.RestartStory()) // 스토리 실행 조건 확인
                {
                    stopped = false;
                    IsStageComplete = false;
                    ElapsedSeconds = 0;
                    TotalSeconds = 0;
                    WaveNumber = 0;
                } // 경과 시간 초 값 구성
                return; // 현재 처리 종료
            }
            Conclude(false); // 참여 후 재시작한 이전 실전을 실패로 한 번 정산
            playerWeapon?.StopFirstTask(); // 다음 출격에서 누적 적중 횟수 재시작
            sortieId = null; // 새 출격은 첫 웨이브에서 별도 ID 발급
            researchNormalKills = 0; // 이전 출격의 일반 적 과제 초기화
            researchEliteKills = 0; // 이전 출격의 정예 보상 조건 초기화
            researchMidBoss = false; // 이전 출격의 보스 과제 초기화
            rewardFinalBoss = false; // 이전 출격의 최종 보스 보상 초기화
            StopTrial(); // 이전 웨이브 정리
            WaveNumber = IsStage ? 0 : 1; // 실전 준비 또는 시험 첫 웨이브
            ElapsedSeconds = 0f; // 첫 타이머
            TotalSeconds = 0f; // 전체 소요 시간 초기화
            phaseStartedAt = 0f; // 다음 출격의 최초 절대 시각 기준
            stopped = false; // 새 출격의 자동 진행 재개
            IsStageComplete = false; // 이전 항로의 완료 상태 초기화
            if (ChapterMission == 1) // 항로 조사 재출격
            {
                ResetSurvey(); // 초기 자세에서 관측 위치와 진척 복원
            }
            if (IsExpedition) // 진행 중인 노드를 같은 상태에서 다시 시작
            {
                experience.RestoreExpedition(FlightExpedition.Current?.carry); // 직전 완료 노드의 상태 복구
            }
            if (openingEnemy != null) // 저장된 시작 표적
            {
                openingEnemy.gameObject.SetActive(false); // 기존 적 체력 초기화 준비
                if (!IsStage) // 시험 씬의 첫 표적 복원
                {
                    openingEnemy.transform.SetPositionAndRotation(openingPosition, openingRotation); // 시작 위치와 방향
                    openingEnemy.gameObject.SetActive(true); // 새 연습의 첫 적 복귀
                }
            }
        }

        internal FlightProgressReceipt Conclude(bool cleared) // 결과, 일시정지 포기와 재출격의 공통 정산
        {
            if (storyRequested)
                return story?.Conclude(cleared); // 클리어 조건 확인
            string stageId = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path; // 현재 본편 스테이지의 안정적인 씬 경로
            FlightBroomEquipment equipment = playerWeapon != null ? playerWeapon.GetComponent<FlightBroomEquipment>() : null; // 실제 조종사의 부품 카탈로그
            if (sortieId == null) // 실제 본편에 아직 참여하지 않은 경우
            {
                return null; // 연습·탐험·보스 도전에 이 정산 없음
            }
            return FlightProgress.Current.CompleteWithLocalAchievements(sortieId, cleared, playerWeapon.FirstTaskReady, researchNormalKills, researchEliteKills, researchMidBoss, rewardFinalBoss, false, equipment != null ? equipment.Catalog : null, stageId, pilot.LocalAchievementEvidence); // 기존 보상과 본편 업적의 원자 정산
        }

        internal void StopStage() // 완료·실패·포기 시 실전 출격 닫기
        {
            if (storyRequested)
            {
                stopped = true;
                story?.StopStory();
                pool.ReturnAll();
                return;
            } // 스토리 실행 조건 확인
            if (!IsStage || stopped) // 연습 씬 또는 이미 종료된 출격
            {
                return; // 기존 상태 유지
            }
            stopped = true; // 이번 출격의 시간 고정
            if (survey != null) // 조사를 완료하거나 포기한 경우
            {
                survey.gameObject.SetActive(false); // 전투가 아닌 화면의 목표 숨김
            }
            StopTrial(); // 남아 있는 적 비활성화
            pool.ReturnAll(); // 이미 발사된 적탄 회수
        }

        private void UpdateStage() // 시간과 전투 배치의 순차 진행
        {
            if (pilot.IsDefeated) // 체력이 모두 소진된 경우
            {
                StopStage(); // 실패 위치에서 시간과 적탄 정리
            }
            if (stopped) // 출격이 종료된 경우
            {
                return; // 최종 시간을 보존
            }
            TotalSeconds += Mathf.Max(Time.unscaledDeltaTime, Time.deltaTime); // 전투와 정지 시간을 모두 포함
            if (Time.timeScale == 0f) // 메뉴와 보상 선택 중
            {
                return; // 전투 시간과 자동 출현은 정지
            }
            ElapsedSeconds += Time.deltaTime; // 실제 전투 진행 시간
            if (ChapterMission == 1) // 일반 전투와 분리한 항로 위치 목표
            {
                ObserveSurvey(); // 현재 관측점의 통과 판정
                return; // 다른 본편 웨이브 미실행
            }
            if (ActiveEnemyCount > 0) // 앞 웨이브의 적이 남아 있는 경우
            {
                return; // 진행 중인 적을 중복 출현시키지 않음
            }
            if (WaveNumber < stageWaves.Length) // 전장의 예정된 다음 적 배치
            {
                StageWave next = stageWaves[WaveNumber]; // 현재 번호에 이어지는 웨이브
                if (ElapsedSeconds >= phaseStartedAt + next.startsAt) // 현재 전투 구간의 출현 시간 이후
                {
                    if (WaveNumber == 0 && Mode == FlightSortieMode.Story) // 본편에서만 실제 참여와 영구 보상을 등록
                    {
                        FlightBroomPilot actor = playerWeapon.ActivePilot; // 참가 시점의 실제 조종사
                        sortieId = FlightProgress.Current.Begin(actor); // 마물이 나오기 직전의 내구성 있는 참여 기록
                        if (sortieId != null) // 첫 전투에 정상 참여한 출격
                        {
                            playerWeapon.StartFirstTask(); // 여기서부터의 적중을 현재 과제로 인정
                            pilot.BeginLocalAchievementRun(); // 이번 본편 참여의 시험 조건 집계 시작
                        }
                    }
                    WaveNumber++; // HUD의 새 출현 번호
                    if (next.boss != null) // 일반 적과 분리된 보스 웨이브
                    {
                        pool.ReturnAll(); // 지난 웨이브의 적탄 정리
                        activeBoss = next.boss; // HUD와 레이더가 추적할 보스
                        activeBoss.Enemy.Defeated += OnBossDefeated; // 실제 격파 뒤에만 다음 전투
                        activeBoss.Begin(pool, pilot.transform); // 씬의 진입점에서 보스 출현
                    }
                    foreach (FlightEnemyRoute enemy in next.enemies) // 해당 웨이브의 준비된 적
                    {
                        FlightEnemy target = enemy.GetComponent<FlightEnemy>(); // 본편에 지정한 실제 웨이브 적
                        if (target != null && Mode == FlightSortieMode.Story && sortieId != null) // 정상 본편 출격의 지정 적만 집계
                        {
                            target.Defeated -= OnResearchEnemyDefeated; // 이전 출현의 구독 중복 방지
                            target.Defeated += OnResearchEnemyDefeated; // 실제 처치 이벤트 기록
                        }
                        enemy.Begin(pool, pilot.transform); // 실제 월드 위치에서 등장
                    }
                }
                return; // 추가 웨이브를 같은 프레임에 시작하지 않음
            }
            if (ElapsedSeconds >= phaseStartedAt + stageEndTime) // 마지막 일반 전투와 회수 구간 종료
            {
                IsStageComplete = true; // 시험 항로 완료 표시
                StopStage(); // 두 시계와 잔류 적탄 정리
            }
        }

        private void ResetSurvey() // 최초 비행 방향 기준의 관측 경로
        {
            surveyed = 0; // 첫 관측점부터 다시 확인
            if (survey == null) // 씬의 첫 조사 임무
            {
                survey = new GameObject("ChapterSurvey").transform; // 임무에 속하는 월드 표식 묶음
                survey.SetParent(transform, false); // 씬이 닫힐 때 같이 제거
                var tint = new MaterialPropertyBlock(); // 재질 공유를 지키는 밝은 지표
                tint.SetColor("_BaseColor", new Color(0.08f, 0.95f, 0.78f)); // 항로 조사 표식의 색
                tint.SetColor("_Color", new Color(0.08f, 0.95f, 0.78f)); // 기본 재질의 표시 색
                for (int i = 0; i < 3; i++) // 현재 진행에서 사용할 관측점
                {
                    GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // 3D 공간에서 찾을 원형 표식
                    marker.name = $"Observation{i + 1}"; // 관측 순서의 고정 이름
                    marker.transform.SetParent(survey, false); // 탐색 경로의 독립 표식
                    marker.transform.localScale = new Vector3(2.5f, 0.15f, 2.5f); // 작은 항로 고리의 화면 크기
                    marker.GetComponent<Collider>().enabled = false; // 실제 비행과 투사체 충돌 제외
                    marker.GetComponent<Renderer>().SetPropertyBlock(tint); // 기존 장비와 별개의 표식 색
                }
            }
            Transform actor = pilot.transform; // 재출격의 기준 자세
            survey.GetChild(0).position = actor.position + actor.forward * 14f; // 첫째 외곽 흔적
            survey.GetChild(1).position = actor.position + actor.forward * 33f + actor.right * 6f; // 둘째 항로 기록
            survey.GetChild(2).position = actor.position + actor.forward * 54f + actor.right * 10f + Vector3.up * 3f; // 셋째 관측 장치 위치
            for (int i = 0; i < survey.childCount; i++) // 순서상 유효한 첫 표식만 표시
            {
                survey.GetChild(i).gameObject.SetActive(i == 0); // 이후 표식은 이전 관측 후 표시
            }
            survey.gameObject.SetActive(true); // 현재 출격의 관측 지표 표시
        }

        private void ObserveSurvey() // 순서대로 통과한 실제 위치를 확인
        {
            if (IsPreparing || survey == null || surveyed >= survey.childCount) // 준비 중 이동 또는 조사 목표 없음
            {
                return; // 진행 저장 차단
            }
            Transform current = survey.GetChild(surveyed); // 지금 관측해야 하는 표식
            if ((pilot.transform.position - current.position).sqrMagnitude > 9f) // 활성 위치의 3m 관측 반경
            {
                return; // 경로를 아직 통과하지 않은 상태
            }
            current.gameObject.SetActive(false); // 해당 지점의 관측 완료
            surveyed++; // 다음 목표의 순서
            if (surveyed == survey.childCount) // 마지막 위치 관측
            {
                IsStageComplete = true; // 출격 결과에서 임무 완료 저장
                StopStage(); // 전투 타이머와 표식 종료
                return; // 추가 목표 없음
            }
            survey.GetChild(surveyed).gameObject.SetActive(true); // 다음 관측 위치 표시
        }

        private void OnBossDefeated(FlightEnemy enemy) // 보스의 실제 처치 경로
        {
            if (storyRequested)
                return; // 스토리 실행 조건 확인
            enemy.Defeated -= OnBossDefeated; // 이번 웨이브의 구독 정리
            if (Mode == FlightSortieMode.Story && sortieId != null && enemy.LootTier == FlightLootTier.MidBoss) // 정상 출격의 실제 중간 보스
            {
                researchMidBoss = true; // 정상 정산에서만 반영할 심화 과제
            }
            activeBoss = null; // 전투 목표와 레이더 해제
            if (ChapterMission == 2) // 관측소의 실제 저지 성공
            {
                IsStageComplete = true; // 별도 임무 진행 완료
                StopStage(); // 잔여 탄막과 시간 종료
                return; // 일반 항로의 후속 웨이브 제외
            }
            if (IsBossPractice || enemy.LootTier == FlightLootTier.FinalBoss) // 단독 훈련 상대 또는 마지막 관문 격파
            {
                rewardFinalBoss = Mode == FlightSortieMode.Story && sortieId != null; // 실제 본편 참여의 최종 보스 지급 조건
                IsStageComplete = true; // 출격 성공과 전투·전체 시각 확정
                StopStage(); // 보스 적탄과 이후 웨이브 종료
                return; // 후속 일반 전투 없음
            }
            if (IsBossRush) // 연속 보스 사이의 시험 회복 조건
            {
                pilot.Heal(pilot.MaxHealth); // 실제 체력을 최대까지 회복
                pilot.GetComponent<FlightSkillController>().RefillMana(); // 다음 전투 시작 전 마력 복원
            }
            phaseStartedAt = ElapsedSeconds; // 보스 격파가 늦어져도 이후 시간은 격파 기준
            pool.ReturnAll(); // 보스가 남긴 적탄 회수
        }

        private void OnDestroy() // 씬 이동 전 남은 보스 구독 정리
        {
            foreach (FlightEnemyRoute route in routes) // 등록된 일반 적의 구독 정리
            {
                FlightEnemy enemy = route.GetComponent<FlightEnemy>(); // 실제 경로 적의 처치 이벤트
                if (enemy != null) // 유효한 마물 개체
                {
                    enemy.Defeated -= OnResearchEnemyDefeated; // 씬을 떠난 정산 대상 제거
                }
            }
            if (activeBoss != null) // 전투 종료 전에 씬이 닫히는 경우
            {
                activeBoss.Enemy.Defeated -= OnBossDefeated; // 보스의 이벤트 연결 해제
            }
        }

        private void OnResearchEnemyDefeated(FlightEnemy enemy) // 실제 본편 웨이브의 지정 적 처치
        {
            enemy.Defeated -= OnResearchEnemyDefeated; // 같은 출현의 중복 집계 방지
            if (Mode == FlightSortieMode.Story && sortieId != null && enemy.LootTier == FlightLootTier.Normal) // 본편의 실제 일반·정예 적만 집계
            {
                if (enemy.IsElite) // 일반 마물과 구분되는 정예
                {
                    researchEliteKills++; // 이번 출격의 정예 보상 조건
                }
                else // 지정된 일반 마물
                {
                    researchNormalKills++; // 연구 과제와 일반 보상 조건 누적
                }
            }
        }

        private void StopTrial() // 모든 마물 코스 중단
        {
            if (activeBoss != null) // 재출격 또는 포기할 때 남은 보스
            {
                activeBoss.Enemy.Defeated -= OnBossDefeated; // 포기를 처치로 처리하지 않음
                activeBoss.gameObject.SetActive(false); // 남은 보스와 약점의 표시 제거
                activeBoss = null; // 다음 출격의 보스 참조 초기화
            }
            foreach (FlightEnemyRoute route in routes) // 표시 중인 시험 마물 확인
            {
                FlightEnemy enemy = route.GetComponent<FlightEnemy>(); // 이전 웨이브의 실제 처치 구독
                if (enemy != null) // 유효한 경로 마물
                {
                    enemy.Defeated -= OnResearchEnemyDefeated; // 포기·재출격 후 이전 집계 차단
                }
                route.gameObject.SetActive(false); // 마물의 피해와 이동을 일시 종료
            }
        }

        internal void AttachStory(FlightStoryDirector director)
        {
            story = director;
        } // 진행 제어 처리
        internal void StoryFinished()
        {
            IsStageComplete = true;
            stopped = true;
            pool.ReturnAll();
        } // 구간 완료 처리
        internal void StoryStopped()
        {
            stopped = true;
            pool.ReturnAll();
        } // 스토리 실행 처리

        internal void RegisterStoryRewardSource(FlightEnemy enemy) // 보상 원본 처리
        {
            experience?.RegisterStorySource(enemy); // 적 처리
            drops?.RegisterStorySource(enemy); // 적 처리
            pilot.GetComponent<FlightSkillController>()?.RegisterStorySource(enemy); // 적 처리
            FindFirstObjectByType<FlightScoreHud>()?.RegisterStorySource(enemy); // 적 처리
        }

        internal void RegisterStoryCombatTarget(FlightEnemy enemy) => drops?.RegisterStoryTarget(enemy, false); // 전투 대상 결과 선택

        internal void UnregisterStoryRewardSource(FlightEnemy enemy) // 보상 원본 처리
        {
            if (experience != null) // 씬 해제 순서에 관계없이 남은 경험치 연결만 정리
            {
                experience.UnregisterStorySource(enemy); // 현재 적의 경험치 구독 해제
            }
            if (drops != null) // 씬 해제 뒤 이미 제거된 획득물 처리기 보호
            {
                drops.UnregisterStorySource(enemy); // 현재 적의 획득물 구독 해제
            }
            if (pilot != null) // 복귀 요청에서 먼저 제거된 조종사 보호
            {
                pilot.GetComponent<FlightSkillController>()?.UnregisterStorySource(enemy); // 남아 있는 스킬 보상 구독 해제
            }
            FindFirstObjectByType<FlightScoreHud>()?.UnregisterStorySource(enemy); // 적 처리
        }
    }
}
