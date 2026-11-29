using UnityEngine; // 첫 작전 패널의 표시와 실제 보스 조건
using UnityEngine.InputSystem; // 기존 키와 독립적인 작전 기록 단축키
using UnityEngine.UI; // 씬에 배치한 작전 기록과 통신 패널

namespace ProjectG // 프로젝트 게임 영역
{
    [DisallowMultipleComponent] // 한 씬에서 기록 또는 통신 하나
    public sealed class FlightFirstIncident : MonoBehaviour // 작전 기록 보기와 두 보스의 짧은 통신
    {
        [SerializeField] private FlightIncidentScript script; // 승인을 받은 원본 문장
        [SerializeField] private GameObject panel; // 하이러키에서 편집하는 그림과 텍스트
        [SerializeField] private Button open; // 준비·정산의 작전 기록 열기
        [SerializeField] private Button close; // 준비·정산의 기록 닫기
        [SerializeField] private Text heading; // 통신의 현재 분기 이름
        [SerializeField] private Text content; // 작전 기록과 화면 안내 본문
        [SerializeField] private Text result; // 실제 출격 결과에 대응한 추가 한 줄
        [SerializeField] private FlightEnemyEncounter encounter; // 통신이 연결된 정식 실전 항로
        [SerializeField] private FlightWeapon weapon; // 최초 만남에 참여하는 실제 조종사
        private Button chapter; // 작전 기록과 제1장 도입의 전환 버튼
        private Button launchChapter; // 현재 가능한 제1장 임무 출격
        private System.Action<int> requestChapter; // 준비 화면에만 연결할 게임 동작
        private bool showingChapter; // 현재 읽는 기록의 종류
        private static bool openingViewed; // 같은 실행의 재출격에서 도입 반복 방지
        private bool midSeen; // 현재 출격의 중간 보스 메시지 상태
        private bool finalSeen; // 현재 출격의 마지막 보스 메시지 상태
        private float previousCombatTime; // 같은 씬 안의 재시작을 알 수 있는 시간
        private float expires; // 다음 프레임에서 표시를 유지할 전투 시간

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] // 새 게임 실행의 도입 표시 상태
        private static void ResetOpening() // 이전 플레이 모드의 임시 기록 제거
        {
            openingViewed = false; // 새 프로세스에서 첫 도입 한 번 표시
        }

        private void Start() // 기록 열기와 실제 첫 출격 안내
        {
            if (encounter == null) // 준비와 정산의 열람 패널
            {
                open.onClick.AddListener(OpenArchive); // 기존 버튼과 같은 열기
                close.onClick.AddListener(CloseArchive); // 다시 출발이나 결과 버튼으로 돌아가기
                CreateArchiveTab(); // 기존 패널 안의 제1장 열람 버튼
                ShowArchivePage(false); // 첫 사건 기록을 기본으로 표시
                return; // 열람에 전투 시계 없음
            }
            if (encounter.ChapterMission != 0) // 제1장 목표를 보여 줄 전투 화면
            {
                return; // 첫 사건 대사와 다른 기록
            }
            if (encounter.Mode != FlightSortieMode.Story) // 보스 도전과 탐험에는 본편 서사 진행 없음
            {
                enabled = false; // 기록과 실제 서사는 이후 본편에서 실행
                return; // 보스 러시에는 본편의 조우 문구 제외
            }
            if (!openingViewed && (weapon.ActivePilot is FlightBroomPilot.Aria or FlightBroomPilot.Rian)) // 기획서의 첫 만남에 해당하는 두 조종사
            {
                openingViewed = true; // 재출격해도 같은 도입을 반복하지 않음
                Broadcast("외곽 항로 · 첫 사건", script.Opening); // 처음 출격할 때 실제 교신 대사 표시
            }
        }

        internal bool HandleArchiveKey(Keyboard keyboard, bool canOpen) // 준비·결과 조작의 단축키를 우선 처리
        {
            if (panel.activeSelf) // 열람 중 출격과 화면 이동의 중복 입력 차단
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.f3Key.wasPressedThisFrame) // 같은 창만 닫는 입력
                {
                    CloseArchive(); // 원래 선택 화면과 버튼으로 복귀
                }
                else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) // 열람 중 두 페이지 이동
                {
                    ShowArchivePage(keyboard.rightArrowKey.wasPressedThisFrame); // 왼쪽은 사건 기록, 오른쪽은 제1장
                }
                else if (showingChapter && keyboard.enterKey.wasPressedThisFrame && launchChapter.gameObject.activeSelf) // 선택 가능한 다음 임무의 확인 키
                {
                    LaunchNextChapter(); // 현재 단계의 실제 출격
                }
                return true; // 이전 화면의 Enter·Escape에 키를 중복 전달하지 않음
            }
            if (canOpen && keyboard.f3Key.wasPressedThisFrame) // 마우스 없이 작전 기록 열기
            {
                OpenArchive(); // 화면 버튼과 같은 읽기 진입점
                return true; // 같은 키를 다른 배포 조작에 전달하지 않음
            }
            return false; // 기존 출격의 일반 입력 진행
        }

        internal void ShowResult(bool cleared) // 기록 하단에 실제 정산의 결과 한 줄
        {
            result.text = cleared ? script.ClearSummary : script.FailureSummary; // 이번 출격에서 확인된 상태에 맞는 요약
        }

        internal void SetChapterLaunch(System.Action<int> callback) // 출격 준비에만 시작 경로 연결
        {
            requestChapter = callback; // 현재 선택 조종사의 임무 실행기
        }

        private void CreateArchiveTab() // 기존 닫기 버튼과 같은 모양의 도입 버튼
        {
            RectTransform closeRect = (RectTransform)close.transform; // 패널 안의 기존 닫기 위치
            chapter = Instantiate(close, close.transform.parent); // 한국어 글꼴과 배경 스타일 재사용
            chapter.name = "ChapterBriefing"; // 첫 챕터 열람 버튼의 하이러키 이름
            chapter.onClick = new Button.ButtonClickedEvent(); // 복제한 버튼의 닫기 동작 제거
            RectTransform chapterRect = (RectTransform)chapter.transform; // 실제 버튼 영역
            chapterRect.anchoredPosition = closeRect.anchoredPosition + new Vector2(108f, 0f); // 닫기의 오른쪽
            closeRect.anchoredPosition -= new Vector2(108f, 0f); // 두 버튼의 가운데 정렬
            chapterRect.sizeDelta = new Vector2(192f, chapterRect.sizeDelta.y); // 두 한글 버튼 제목의 여유 너비
            FlightCraftedUi.FitLabel(chapter, 22); // 기존 선명한 글꼴과 잘림 방지
            chapter.onClick.AddListener(() => ShowArchivePage(!showingChapter)); // 두 페이지 전환
            launchChapter = Instantiate(chapter, close.transform.parent); // 같은 버튼 디자인의 출격
            launchChapter.name = "LaunchChapter"; // 제1장 출격 버튼의 고정 이름
            launchChapter.onClick = new Button.ButtonClickedEvent(); // 열람 동작 복사 제거
            launchChapter.onClick.AddListener(LaunchNextChapter); // 입력에 따른 다음 임무 선택
        }

        private void ShowArchivePage(bool next) // 정산에서 확정한 다음 장 열람 상태
        {
            showingChapter = next; // 현재 기록 쪽 기억
            content.text = next ? (FlightProgress.Current.HasClearedStory ? script.ChapterBriefing : script.ChapterLocked) : script.Archive; // 실제 저장 여부에 맞는 본문
            chapter.GetComponentInChildren<Text>().text = next ? "첫 사건 기록" : "제1장 브리핑"; // 이동할 대상 안내
            int mission = next && requestChapter != null ? FlightProgress.Current.ChapterStep + 1 : 0; // 실제 준비 화면의 다음 진행
            bool ready = FlightProgress.Current.CanStartChapter(mission); // 완료된 장이나 조건 미충족은 출격 버튼 숨김
            launchChapter.gameObject.SetActive(ready); // 실제 출격 자격과 표시 일치
            if (ready) // 선택할 다음 임무가 있는 경우
            {
                launchChapter.GetComponentInChildren<Text>(true).text = mission == 1 ? "1-1 출격" : "1-2 출격"; // 현재 열려 있는 목표 표시
            }
            RectTransform closeRect = (RectTransform)close.transform; // 버튼 줄의 기존 앵커
            RectTransform chapterRect = (RectTransform)chapter.transform; // 작전 기록 전환 버튼의 앵커
            RectTransform launchRect = (RectTransform)launchChapter.transform; // 임무 출격 버튼의 앵커
            float row = closeRect.anchoredPosition.y; // 기존 하단 줄 위치 유지
            closeRect.anchoredPosition = new Vector2(ready ? -216f : -108f, row); // 닫기 위치
            chapterRect.anchoredPosition = new Vector2(ready ? 0f : 108f, row); // 페이지 전환 위치
            launchRect.anchoredPosition = new Vector2(216f, row); // 임무 시작 위치
        }

        private void LaunchNextChapter() // 현재 단계가 유효할 때만 다음 임무 실행
        {
            int mission = FlightProgress.Current.ChapterStep + 1; // 최신 저장값에 따른 다음 임무
            if (showingChapter && FlightProgress.Current.CanStartChapter(mission)) // 잠금과 중복 호출 방지
            {
                requestChapter?.Invoke(mission); // 준비에서 선택한 조종사로 실제 전환
            }
        }

        private void OpenArchive() // 같은 출격에서 언제든 현재 승인 사실 재열람
        {
            FlightAudio.Play(FlightSfx.UiConfirm); // 작전 기록의 열기 신호
            ShowArchivePage(false); // 열 때마다 첫 사건 기록부터 열람
            panel.SetActive(true); // 편집 가능한 기록 UI 표시
            close.Select(); // 모달이 열린 동안 원래 버튼에 포커스가 남지 않도록 이동
        }

        private void CloseArchive() // 원래 화면에 있던 선택 상태 복귀
        {
            FlightAudio.Play(FlightSfx.UiBack); // 작전 기록의 닫기 신호
            panel.SetActive(false); // 기록만 닫고 출격·정산 상태 유지
            open.Select(); // 다시 읽거나 원래 캐릭터를 선택할 수 있는 위치
        }

        private void Update() // 정식 전투에서만 통신 발생과 건너뛰기
        {
            if (encounter == null) // 다른 화면은 별도 키 입력 처리
            {
                return; // 열람 창에 전투 시계 없음
            }
            if (encounter.ChapterMission != 0) // 장면 대신 현재 임무 목표를 읽는 전투 HUD
            {
                heading.text = encounter.ChapterMission == 1 ? "1-1 항로 흔적 조사" : "1-2 관측소 방어"; // 임무의 확정 명칭
                content.text = encounter.ChapterObjective; // 관측 위치 수 또는 방어 목표
                panel.SetActive(Time.timeScale > 0f && !encounter.IsStageComplete && !encounter.ChapterStopped); // 일시정지와 결과 중 목표 숨김
                return; // 첫 사건의 보스 대사와 격리
            }
            float elapsed = encounter.ElapsedSeconds; // 실제 새 출격과 동일 런의 경계를 구분
            if (elapsed < previousCombatTime) // 일시정지 화면의 다시하기
            {
                midSeen = false; // 새 런에서 보스 등장하면 읽을 수 있음
                finalSeen = false; // 새 런의 최종 통신도 복원
                expires = 0f; // 이전 출격의 통신 숨김
            }
            previousCombatTime = elapsed; // 다음 프레임과 같은 실행 시간 비교
            if (!midSeen && encounter.IsMidBossActive) // 실제 먼저 등장한 중간 보스
            {
                midSeen = true; // 같은 보스를 마주친 동안 한 번만 표시
                Broadcast("작전 통신 · 중간 보스", script.MidBoss); // 확인된 대면 이후 사용
            }
            if (!finalSeen && encounter.IsFinalBossActive) // 실제 최종 구간 돌입
            {
                finalSeen = true; // 페이즈 전환에는 같은 안내 반복 제외
                Broadcast("작전 통신 · 최종 보스", script.FinalBoss); // 구조선 보호와 탄막 변화의 교신
            }
            if (Time.timeScale > 0f && Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) // 훈련 키와 다른 통신 건너뛰기
            {
                expires = 0f; // 현재 창만 바로 닫기
            }
            bool visible = Time.timeScale > 0f && Time.time < expires; // 정지·레벨업과 겹치지 않는 통신
            if (panel.activeSelf != visible) // 상태가 바뀔 때만 하이러키 전환
            {
                panel.SetActive(visible); // 유효 통신이나 기존 게임 화면 표시
            }
        }

        private void Broadcast(string label, string line) // 한 화면의 편집된 제목과 메시지 재사용
        {
            heading.text = label; // 무엇을 막 만났는지 표시
            content.text = line; // 장면에 대응하는 실제 작전 교신
            expires = Time.time + 5.5f; // 전투 시간에서 짧게 표시
        }
    }
}
