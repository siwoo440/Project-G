using System; // 정렬과 클릭 동작 전달
using System.Linq; // 장면과 임무의 현재 상태 조회
using UnityEngine; // 화면 배치와 리소스
using UnityEngine.InputSystem; // 물리 입력과 동일한 메뉴 탐색
using UnityEngine.UI; // 기존 제목과 같은 캔버스 UI

namespace ProjectG // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryMenu : MonoBehaviour // 출격 준비의 임무 목록
    {
        private const int PageSize = 6; // 한 화면에 들어가는 임무 수
        private readonly Button[] rows = new Button[PageSize]; // 재사용할 임무 선택 버튼
        private RectTransform panel; // 출격 준비에 올리는 전체 패널
        private Font font; // 준비 화면과 같은 한글 글꼴
        private Text heading; // 선택한 임무 이름
        private Text sceneHeading; // 현재 열람하는 장면 이름
        private Text story; // 원문 대사와 목표
        private ScrollRect script; // 내용이 긴 장면의 스크롤 영역
        private Text pageLabel; // 현재 임무 페이지 번호
        private Button previousPage; // 이전 목록 페이지
        private Button nextPage; // 다음 목록 페이지
        private Button previousScene; // 선택 임무의 이전 장면
        private Button nextScene; // 선택 임무의 다음 장면
        private Button launch; // 검수된 임무 출격
        private Button recollect; // 선택 기록의 읽음 표시
        private FlightBroomPilot selectedPilot; // 이번 출격의 편성 조종사
        private int selected; // 현재 임무 인덱스
        private int sceneIndex; // 임무 안의 원문 장면 인덱스
        private int page; // 임무 목록의 현재 페이지
        public bool IsOpen => panel != null && panel.gameObject.activeSelf; // 기존 준비 메뉴의 모달 경계

        internal void Initialize(Transform parent, Button template) // 원본 버튼을 사용하는 임무 패널
        {
            font = template.GetComponentInChildren<Text>(true).font; // 기존 UI와 일치하는 한글 글꼴
            panel = Area(parent, "StoryMissionMenu", Vector2.zero, Vector2.one); // 출격 준비 상단의 전체 패널
            panel.gameObject.AddComponent<Image>().color = new Color(.045f, .083f, .13f, .99f); // 가독성 높은 기존 어두운 톤
            Label(panel, "Title", "본편 임무", 46, new Vector2(.08f, .9f), new Vector2(.73f, .98f)); // 임무 목록 제목
            AddButton(template, "Close", "닫기 Esc", new Vector2(.83f, .91f), new Vector2(.96f, .975f), Close); // 화면 닫기
            for (int index = 0; index < rows.Length; index++) // 같은 크기의 임무 버튼 생성
            {
                int slot = index; // 클릭 시 유지할 현재 행
                float top = .87f - index * .106f; // 행별 상단 위치
                rows[index] = AddButton(template, "Mission" + (index + 1), "", new Vector2(.045f, top - .091f), new Vector2(.345f, top), () => Select(page * PageSize + slot)); // 해당 임무 선택
            }

            previousPage = AddButton(template, "PreviousPage", "‹", new Vector2(.045f, .145f), new Vector2(.128f, .21f), () => ChangePage(-1)); // 이전 임무 페이지
            pageLabel = Label(panel, "Page", "", 26, new Vector2(.132f, .145f), new Vector2(.253f, .21f)); // 임무 페이지 표시
            pageLabel.alignment = TextAnchor.MiddleCenter; // 페이지 버튼 사이 중앙 표시
            nextPage = AddButton(template, "NextPage", "›", new Vector2(.262f, .145f), new Vector2(.345f, .21f), () => ChangePage(1)); // 다음 임무 페이지
            heading = Label(panel, "MissionTitle", "", 37, new Vector2(.39f, .804f), new Vector2(.95f, .88f)); // 선택한 임무 제목
            previousScene = AddButton(template, "PreviousScene", "‹", new Vector2(.39f, .718f), new Vector2(.457f, .784f), () => ChangeScene(-1)); // 이전 원문 장면
            sceneHeading = Label(panel, "SceneTitle", "", 27, new Vector2(.475f, .718f), new Vector2(.866f, .784f)); // 원문 장면 제목
            sceneHeading.alignment = TextAnchor.MiddleCenter; // 좌우 이동 사이의 장면 정보
            nextScene = AddButton(template, "NextScene", "›", new Vector2(.883f, .718f), new Vector2(.95f, .784f), () => ChangeScene(1)); // 다음 원문 장면
            RectTransform viewport = Area(panel, "ScriptViewport", new Vector2(.39f, .23f), new Vector2(.95f, .701f)); // 원문 열람 창
            viewport.gameObject.AddComponent<RectMask2D>(); // 내용의 화면 경계
            viewport.gameObject.AddComponent<Image>().color = new Color(.075f, .13f, .20f, 1f); // 스크롤 입력 영역과 행 대비
            script = viewport.gameObject.AddComponent<ScrollRect>(); // 긴 원문을 읽는 스크롤 컨트롤
            script.viewport = viewport; // 고정된 열람 범위
            script.horizontal = false; // 가로 이동 차단
            script.movementType = ScrollRect.MovementType.Clamped; // 문서 끝에서 정지
            script.scrollSensitivity = 42f; // 휠 한 칸의 읽기 이동
            story = Label(viewport, "Script", "", 25, new Vector2(.027f, 1f), new Vector2(.973f, 1f)); // 기존 한글 글꼴의 실제 대본
            story.alignment = TextAnchor.UpperLeft; // 원문 읽기 순서
            story.horizontalOverflow = HorizontalWrapMode.Wrap; // 열람 폭에 맞춘 줄바꿈
            story.verticalOverflow = VerticalWrapMode.Overflow; // 본문 전체를 스크롤 높이로 계산
            story.rectTransform.pivot = new Vector2(.5f, 1f); // 상단 기준 본문 확장
            script.content = story.rectTransform; // 실제 이동하는 글자 영역
            launch = AddButton(template, "Launch", "", new Vector2(.625f, .125f), new Vector2(.95f, .202f), Launch); // 조건에 맞는 임무 출발
            recollect = AddButton(template, "Read", "읽음 표시", new Vector2(.39f, .125f), new Vector2(.605f, .202f), MarkRead); // 선택 서사 읽음 기록
            Close(); // 첫 진입에는 출격 준비 화면 표시
        }

        public void Open(FlightBroomPilot pilot) // 현재 조종사로 본편 임무 보기
        {
            selectedPilot = pilot; // 실제 선택된 편성에 연결
            panel.gameObject.SetActive(true); // 출격 준비 위에 메뉴 표시
            panel.SetAsLastSibling(); // 다른 준비 화면 위에 표시
            Paint(); // 현재 영구 저장과 카탈로그 표시
        }

        public void Close() // 출격 준비로 복귀
        {
            if (panel != null) // 초기화 이후의 모달 상태
            {
                panel.gameObject.SetActive(false); // 메뉴 레이캐스트와 입력 해제
            }
        }

        internal void HandleKeys(Keyboard keyboard) // 메뉴가 열린 동안의 단축키
        {
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.f7Key.wasPressedThisFrame) // 현행 메뉴와 같은 닫기
            {
                Close(); // 모달 상호작용 종료
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame) // 위아래 임무 이동
            {
                Select(selected + (keyboard.upArrowKey.wasPressedThisFrame ? -1 : 1)); // 실제 임무 선택 갱신
            }
            else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) // 좌우 장면 이동
            {
                ChangeScene(keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 1); // 같은 임무의 원문 장면
            }
            else if (keyboard.enterKey.wasPressedThisFrame && launch.interactable) // 검수된 임무만 시작
            {
                Launch(); // 마우스와 동일한 진입 경로
            }
        }

        private void Select(int index) // 다른 임무의 첫 장면 선택
        {
            int count = FlightStorySelection.Catalog?.stages.Length ?? 0; // 원문 카탈로그의 임무 수
            selected = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1)); // 카탈로그 경계 내 선택
            page = selected / PageSize; // 선택한 임무가 표시되는 페이지
            sceneIndex = 0; // 해당 임무의 첫 장면
            Paint(); // 임무와 원문 갱신
        }

        private void ChangePage(int offset) => Select((page + offset) * PageSize); // 다음 페이지의 첫 임무
        private void ChangeScene(int offset) // 같은 임무의 다른 원문 장면
        {
            FlightStoryStage stage = FlightStorySelection.Catalog?.stages[selected]; // 현재 선택한 임무
            if (stage != null) // 유효한 임무 안의 장면
            {
                sceneIndex = Mathf.Clamp(sceneIndex + offset, 0, stage.sceneIds.Length - 1); // 현재 임무의 장면 경계
                Paint(); // 다른 원문 장면 표시
            }
        }

        private void Paint() // 실제 임무 상태와 원문을 읽고 표시
        {
            FlightStoryCatalog catalog = FlightStorySelection.Catalog; // 읽기 전용 시나리오 원문
            int count = catalog?.stages.Length ?? 0; // 표시할 전체 임무 수
            FlightStoryProgressData progress = FlightProgress.Current.StoryProgress; // 현재 사용자의 실제 진행
            for (int index = 0; index < rows.Length; index++) // 현재 페이지의 표시 행
            {
                int ordinal = page * PageSize + index; // 전체 임무에서의 행 번호
                bool present = ordinal < count; // 마지막 페이지의 실제 항목 여부
                rows[index].gameObject.SetActive(present); // 없는 행 숨김
                if (!present) // 실제 임무가 없는 행
                {
                    continue; // 표시할 다음 행
                }
                FlightStoryStage item = catalog.stages[ordinal]; // 실제 카탈로그의 해당 임무
                bool done = item.missionIds.All(progress.CompletedMissions.Contains); // 해당 임무 그룹의 전체 완료
                string state = done ? "완료" : FlightStorySelection.IsUnlocked(item, progress) ? "열림" : "잠김"; // 저장에서 가져온 접근 상태
                SetLabel(rows[index], $"{item.title}\n{state}"); // 목록의 임무와 접근 상태
                rows[index].interactable = ordinal != selected; // 현재 선택한 임무의 버튼 상태
            }
            pageLabel.text = count == 0 ? "" : $"{page + 1} / {(count + PageSize - 1) / PageSize}"; // 실제 페이지 수
            previousPage.interactable = page > 0; // 이전 목록 접근 가능
            nextPage.interactable = (page + 1) * PageSize < count; // 다음 목록 접근 가능
            if (count == 0) // 카탈로그를 안전하게 읽지 못한 경우
            {
                heading.text = "시나리오를 불러오지 못했습니다."; // 열람 실패 안내
                launch.interactable = false; // 출격 차단
                recollect.gameObject.SetActive(false); // 읽음 기록 차단
                return; // 가장 가까운 실패 상태 표시
            }
            FlightStoryStage stage = catalog.stages[selected]; // 선택한 임무
            string id = stage.sceneIds[sceneIndex]; // 선택 임무의 현재 원문 장면
            heading.text = stage.title; // 상세 임무 제목
            sceneHeading.text = $"{sceneIndex + 1}/{stage.sceneIds.Length}  {catalog.Scene(id).title}"; // 장면 위치와 제목
            previousScene.interactable = sceneIndex > 0; // 앞 장면이 있는지 확인
            nextScene.interactable = sceneIndex + 1 < stage.sceneIds.Length; // 뒷 장면이 있는지 확인
            story.text = catalog.Objective(id).goal + "\n\n" + string.Join("\n\n", catalog.lines.Where(line => line.sceneId == id).Select(line => string.IsNullOrWhiteSpace(line.speaker) ? line.text : line.speaker + "  " + line.text)); // 목표와 원문 대사의 읽기 표시
            Canvas.ForceUpdateCanvases(); // 현재 화면 폭에 맞춘 글자 배치 갱신
            story.rectTransform.sizeDelta = new Vector2(0f, Mathf.Max(script.viewport.rect.height, story.preferredHeight + 22f)); // 원문 전체를 담는 스크롤 높이
            script.verticalNormalizedPosition = 1f; // 선택한 원문을 첫 줄부터 표시
            bool unlocked = FlightStorySelection.IsUnlocked(stage, progress); // 선행 임무 완료 여부
            launch.interactable = unlocked && !stage.optional && FlightStorySelection.IsAuthored(stage); // 실제 검수된 본편 출격 조건
            SetLabel(launch, launch.interactable ? "선택 임무 시작" : unlocked ? "장면 준비 중" : "선행 임무 잠김"); // 시작 또는 대기 사유
            recollect.gameObject.SetActive(CanMarkRead(stage, id, progress)); // 읽음 표시 가능한 선택 장면
        }

        private static bool CanMarkRead(FlightStoryStage stage, string id, FlightStoryProgressData progress) // 현재 안전하게 열람할 수 있는 선택 기록
        {
            return stage.optional && progress.OperationClear && !FlightStorySelection.IsUrgent(progress) && FlightStorySelection.IsUnlocked(stage, progress) // 작전이 끝난 선택 서브의 회상
                || stage.id == "M-E-1" && id == "E-S05" && progress.CompletedMissions.Contains("M-E-1"); // 결말 이후 선택 후일담
        }

        private void Launch() // 현재 조종사로 같은 시나리오 출격 시작
        {
            FlightStoryStage stage = FlightStorySelection.Catalog.stages[selected]; // 실제 선택한 임무
            FlightStoryProgressData progress = FlightProgress.Current.StoryProgress; // 현재 임무 완료의 근거
            FlightStoryPlayMode mode = stage.missionIds.All(progress.CompletedMissions.Contains) ? FlightStoryPlayMode.StoryReplay : FlightStoryPlayMode.Story; // 완료한 구간의 선택 재도전
            if (launch.interactable && FlightStorySelection.Request(stage.id, selectedPilot, mode)) // 현재 카탈로그와 실제 연결의 재확인
            {
                Close(); // 출격 씬으로 이어질 모달 종료
            }
        }

        private void MarkRead() // 실제 열람한 선택 대사만 기록
        {
            FlightStoryStage stage = FlightStorySelection.Catalog.stages[selected]; // 현재 선택 임무
            string id = stage.sceneIds[sceneIndex]; // 현재 실제 열람 장면
            if (CanMarkRead(stage, id, FlightProgress.Current.StoryProgress)) // 저장 직전 선택 기록 조건
            {
                FlightProgress.Current.SaveStoryCheckpoint(new FlightStoryCheckpoint { MissionId = stage.missionIds[0], SeenScenes = new[] { id }, RecollectionOnly = true }); // 보상 없는 열람 표시
            }
        }

        private Button AddButton(Button template, string name, string caption, Vector2 min, Vector2 max, Action click) // 준비 화면과 같은 버튼 스타일
        {
            Button button = Instantiate(template, panel); // 기존 버튼 스프라이트와 선택 색상 복제
            button.name = name; // 씬에서 읽을 실제 버튼 이름
            Place((RectTransform)button.transform, min, max); // 현재 캔버스의 비율 배치
            button.onClick = new Button.ButtonClickedEvent(); // 원본 기능과 분리
            button.onClick.AddListener(() => click()); // 해당 임무 메뉴의 조작
            SetLabel(button, caption); // 현재 버튼 안내
            FlightCraftedUi.FitLabel(button, 30); // 작은 화면에서 잘림 방지
            return button; // 새 메뉴의 실제 버튼
        }

        private static void SetLabel(Button button, string caption) => button.GetComponentInChildren<Text>(true).text = caption; // 기존 템플릿의 한글 라벨

        private Text Label(Transform parent, string name, string caption, int size, Vector2 min, Vector2 max) // 같은 글꼴의 제목과 본문
        {
            Text label = Area(parent, name, min, max).gameObject.AddComponent<Text>(); // 정규화 위치의 실제 텍스트
            label.font = font; // 출격 준비의 사용자 글꼴
            label.fontSize = size; // 캔버스 기준의 글자 크기
            label.color = new Color(.90f, .94f, .98f); // 어두운 패널에서의 충분한 대비
            label.text = caption; // 현재 표시할 내용
            label.alignment = TextAnchor.MiddleLeft; // 읽기 편한 왼쪽 기준
            label.raycastTarget = false; // 스크롤과 버튼 입력을 가로채지 않음
            return label; // 표시할 실제 텍스트
        }

        private static RectTransform Area(Transform parent, string name, Vector2 min, Vector2 max) // 부모 캔버스 안의 비율 영역
        {
            var area = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; // 레이아웃용 새 오브젝트
            area.SetParent(parent, false); // 프로젝트 캔버스 규칙 사용
            area.gameObject.layer = parent.gameObject.layer; // 기존 UI 렌더링 층
            Place(area, min, max); // 부모 화면의 비율 위치
            return area; // 생성한 배치 영역
        }

        private static void Place(RectTransform area, Vector2 min, Vector2 max) // 같은 화면 비율의 크기 배치
        {
            area.anchorMin = min; // 정규화된 왼쪽 아래 모서리
            area.anchorMax = max; // 정규화된 오른쪽 위 모서리
            area.offsetMin = Vector2.zero; // 추가 왼쪽·아래 여백 초기화
            area.offsetMax = Vector2.zero; // 추가 오른쪽·위 여백 초기화
        }
    }
}
