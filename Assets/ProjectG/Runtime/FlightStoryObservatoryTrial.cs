using System; // 현장 확인 항목의 직렬화
using UnityEngine; // 수송선 운항과 관측소 배치
using UnityEngine.InputSystem; // 위치 기반 F 확인 입력

namespace ProjectG // 프로젝트 G 실행 영역
{
    [DefaultExecutionOrder(100)] // 비행 이동 후 정찰 경계 판정
    public sealed class FlightStoryObservatoryTrial : MonoBehaviour // 1장 관측소 방어와 안전 정찰
    {
        [Serializable] // 장면별 위치와 시나리오 근거의 연결
        public sealed class Checkpoint // 현장에서 확인하는 하나의 목표
        {
            public Transform focus; // 조종사가 접근할 실제 관측 위치
            public FlightStoryEvidenceSignal evidence; // 이번 장면의 개별 목표 근거
        }

        [SerializeField] private Transform radio; // 수송선에 접근 허가를 보내는 교신 위치
        [SerializeField] private FlightStoryProtectedBody transport; // 초기 내구를 가진 수송선의 실제 몸체
        [SerializeField] private FlightStoryProtectedBody platform; // 별도 내구를 가진 설치 기반
        [SerializeField] private Transform berth; // 24wu 항로의 실제 통과 위치
        [SerializeField] private FlightStoryEvidenceSignal transportPassed; // 수송선 통과의 실제 증거
        [SerializeField] private FlightStoryEvidenceSignal defenseSecured; // 설치 작업과 다섯 배치 종료의 실제 증거
        [SerializeField] private FlightStoryEvidenceSignal[] waveReady; // 유한 관측소 웨이브의 현재 시도 시작 신호
        [SerializeField] private Checkpoint[] installation; // 담당자의 장치 확인과 당일 항로 기록
        [SerializeField] private Checkpoint[] calibration; // 새 장치와 분실 장치의 안전 관측
        [SerializeField] private Checkpoint[] survey; // 외곽 섬 원거리 정찰과 구조 요청
        [SerializeField] private GameObject[] markers; // 관측·방어·정찰의 독립 시험 표시
        [SerializeField] private Collider restrictedIsland; // 무단 접근을 막는 정찰 경계
        private const float Reach = 4f; // 현장 확인 반경
        private const float SafetyRadius = 8f; // 접근로와 설치 기반의 위협 감지 거리
        private FlightPilotVitals pilot; // 현재 시험 출격 조종사
        private string runId; // 이전 출격 신호의 재사용 방지
        private string sceneId; // 현재 활성화된 원문 장면
        private int nextWave; // 아직 준비 신호를 내지 않은 웨이브
        private int step; // 현재 단계의 실제 확인 순서
        private bool cleared; // 설치와 접근이 안전하게 끝난 상태

        internal string CurrentTask { get; private set; } // 공용 스토리 목표 HUD의 현재 안내
        internal float InstallationSeconds { get; private set; } // 이번 출격의 실제 설치 작업량

        public void Configure(Transform contact, FlightStoryProtectedBody ship, FlightStoryProtectedBody baseBody, Transform destination, FlightStoryEvidenceSignal arrived, FlightStoryEvidenceSignal secured, FlightStoryEvidenceSignal[] readiness, Checkpoint[] install, Checkpoint[] check, Checkpoint[] recon, GameObject[] groups, Collider island) // 실제 프리팹의 세 장면과 독립 보호 대상 연결
        {
            radio = contact; // 선박의 통과 허가 지점
            transport = ship; // 수송선 몸체
            platform = baseBody; // 설치 기반 몸체
            berth = destination; // 수송선의 지정 종점
            transportPassed = arrived; // 교신 뒤 실제 도착을 기록하는 근거
            defenseSecured = secured; // 방어와 설치 작업의 공동 근거
            waveReady = readiness; // 카탈로그에 지정된 다섯 배치
            installation = install; // 설치 담당자의 실제 확인 지점
            calibration = check; // 안전한 장치 점검 위치
            survey = recon; // 금지 구역 밖의 정찰 위치
            markers = groups; // 필요한 장면만 보이는 시험 표지
            restrictedIsland = island; // 외곽 섬의 접근 금지 부피
        }

        private void Update() // 실제 출격 시간과 입력을 현장 목표에 전달
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 비행체의 스토리 진행기
            if (director == null || !director.CanDriveFieldObjectives || director.Stage.id != "ST-1-2" || Time.timeScale <= 0f) // 다른 출격·일시 정지·저장 대기 중 진행 차단
            {
                return; // 연출과 메뉴가 점유한 시간의 제외
            }
            if (runId != director.Attempt.RunId) // 다른 출격의 작업량과 신호 분리
            {
                runId = director.Attempt.RunId; // 이번 시도의 실제 ID
                pilot = FindFirstObjectByType<FlightPilotVitals>(); // 현재 출격의 비행체
                sceneId = null; // 안전 저장에서 다시 시작하는 장면의 초기화
                nextWave = 0; // 재도전의 교전 배치 초기화
                cleared = false; // 이전 설치 완료 결과 제거
                InstallationSeconds = 0f; // 새 출격의 설치 작업량 초기화
            }
            string current = director.Attempt.CurrentSceneId; // 현재 플레이하는 시나리오 장면
            if (current != sceneId) // 정산과 안전 체크포인트 뒤의 씬 전환
            {
                sceneId = current; // 실제 현장 장면의 ID
                step = 0; // 새 장면의 첫 필수 확인 위치
                markers[0].SetActive(current == "C01-S04"); // 관측소 방어 표지 표시
                markers[1].SetActive(current == "C01-S05"); // 관측값 대조 표지 표시
                markers[2].SetActive(current == "C01-S06"); // 외곽 섬 정찰 표지 표시
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 현재 플레이 프레임의 F 입력
            if (sceneId == "C01-S04" && !cleared) // 수송선과 설치 기반을 실제로 보호하는 동안
            {
                AdvanceDefense(director, pressed, Time.deltaTime); // 해당 구역의 안전 조건과 작업 시계
                return; // 정산 근거 확보 전 설치 확인 차단
            }
            if (sceneId == "C01-S06" && InsideRestrictedIsland()) // 정찰 중 금지 구역 진입 확인
            {
                for (int index = 0; index < step; index++) // 경계 진입 전에 인정한 정찰 근거
                {
                    survey[index].evidence.SetPresent(runId, false); // 이전 정찰 근거 무효화
                }
                step = 0; // 안전선 복귀 후 첫 지점부터 재확인
                CurrentTask = "정찰 경계 밖으로 복귀"; // 무단 진입 상태의 안내
                return; // 금지 영역에서 정찰 진행 차단
            }
            Checkpoint[] tasks = sceneId == "C01-S04" ? installation : sceneId == "C01-S05" ? calibration : survey; // 각 단계에 제작한 확인 지점
            CurrentTask = step < tasks.Length ? tasks[step].focus.name + " · F 확인" : null; // 다음 목표 또는 F8 진행 상태
            if (step < tasks.Length) // 실제 확인이 남은 현재 장면
            {
                Confirm(tasks[step], pressed); // 현재 위치에서 다음 목표 확인
            }
        }

        private void AdvanceDefense(FlightStoryDirector director, bool pressed, float seconds) // 접근로·설치 작업·유한 배치 진행
        {
            if (nextWave == 0) // 수송선의 실제 교신 전 대기
            {
                CurrentTask = radio.name + " · F 확인"; // 현재 현장에 필요한 첫 상호작용
                if (!pressed || !At(radio) || !waveReady[0].SetPresent(runId, true)) // 올바른 조종사 위치와 현재 시도의 첫 배치 신호
                {
                    return; // 신호 누락 상태에서 운항과 전투 대기
                }
                nextWave = 1; // 첫 배치 이후 다음 순번
            }
            if (!director.Attempt.CombatStarted) // 첫 실제 교전과 참여 저장 확인
            {
                CurrentTask = "첫 교전 시작 대기"; // 전투 참여 기록 대기 안내
                return; // 첫 교전 전 선박 운항과 설치 시계 정지
            }
            if (nextWave < waveReady.Length && director.CanReleaseNextWave(waveReady[nextWave - 1].FactId, waveReady[nextWave].FactId, 2) && waveReady[nextWave].SetPresent(runId, true)) // 실제 교전 시각과 직전 배치, 생존 한도 확인
            {
                nextWave++; // 한 시도의 유한 배치 신호 진행
            }
            if (transport.transform.position != berth.position) // 선박이 아직 접근 중인 상태
            {
                MoveTransport(director, seconds); // 전방 위협과 실제 지형을 확인한 운항
                CurrentTask = "수송선의 24wu 접근을 엄호"; // 선박 도착이 필요한 현재 목표
                return; // 선박 도착 전 설치 시계 차단
            }
            transportPassed.SetPresent(runId, true); // 실제 수송선의 24wu 통과 확인
            if (director.HasThreatNear(platform.transform.position, SafetyRadius, Vector3.zero)) // 설치 구역 내부의 현재 위협 점유
            {
                CurrentTask = "설치 구역의 위협 제거 · 작업 일시 중지"; // 기존 작업량을 유지하는 대기 이유
                return; // 안전 복구 이전의 작업 시간 누적 차단
            }
            InstallationSeconds = Mathf.Min(60f, InstallationSeconds + seconds); // 같은 출격 안에서 이어지는 60초 작업량
            CurrentTask = InstallationSeconds < 60f ? $"관측 장치 설치 {Mathf.FloorToInt(InstallationSeconds)}/60초" : "남은 접근 개체의 처치 또는 안전 이탈 확인"; // 실제 진행 시간과 잔류 위협 표시
            if (InstallationSeconds >= 60f && director.AreCurrentWavesSafe()) // 모든 배치의 실제 처치 또는 외곽 이탈 확인
            {
                cleared = defenseSecured.SetPresent(runId, true); // 작업과 위협 해소가 모두 끝난 실제 근거
            }
        }

        private void MoveTransport(FlightStoryDirector director, float seconds) // 지형과 위협을 피하는 수송선 진행
        {
            Transform ship = transport.transform; // 수송선의 물리 몸체
            Vector3 route = berth.position - ship.position; // 남아 있는 실제 항로 방향
            Vector3 center = ship.TransformPoint(transport.LocalCenter); // 현재 선체 피격 중심
            if (director.HasThreatNear(center, SafetyRadius, route.normalized)) // 선박 전방 8wu의 현재 위협 확인
            {
                return; // 안전 확인 뒤 같은 위치에서 운항 재개
            }
            Vector3 next = Vector3.MoveTowards(ship.position, berth.position, 3f * seconds); // 시트의 실제 3wu/s 운항
            if (!Physics.CheckSphere(center + next - ship.position, transport.Radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 실제 환경 지형과의 겹침 확인
            {
                ship.position = next; // 지형이 없는 항로에서만 실제 이동
            }
        }

        private void Confirm(Checkpoint point, bool pressed) // 현재 위치에 따른 설치·관측·정찰 근거 발행
        {
            if (!pressed || !At(point.focus)) // 현장 접근과 실제 F 입력
            {
                return; // 멀리서 같은 순서의 근거 생성 방지
            }
            if (sceneId != "C01-S04" && InsideRestrictedIsland()) // 안전선 밖에서만 인정하는 외곽 섬 관측
            {
                return; // 무단 접근 구역의 기록 요청 거부
            }
            if (point.evidence.SetPresent(runId, true)) // 이번 시도와 실제 장면의 검증
            {
                step++; // 다음 관측 지점 개방
            }
        }

        private bool InsideRestrictedIsland() // 조종사와 정찰 경계의 실제 점유 판정
        {
            return pilot != null && FlightStorySpatial.OverlapsSphere(restrictedIsland, pilot.transform.position, .65f); // 조종사 반경과 접근 금지 부피의 교차
        }

        private bool At(Transform point) // 현재 조종사의 실제 확인 위치
        {
            return pilot != null && (pilot.transform.position - point.position).sqrMagnitude <= Reach * Reach; // 현장 입력의 유효 반경
        }
    }
}
