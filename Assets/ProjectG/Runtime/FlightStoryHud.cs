using UnityEngine; // 기존 전투 캔버스와 현재 임무
using UnityEngine.InputSystem; // 현장 증거 확인 뒤 진행 입력
using UnityEngine.UI; // 기존 글꼴의 목표 표시

namespace ProjectG // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryHud : MonoBehaviour // 실제 스토리 전투의 현재 장면과 목표
    {
        private FlightStoryDirector director; // 증거와 성공을 관리하는 임무
        private GameObject panel; // 기존 전투 캔버스에 붙는 HUD
        private Text heading; // 현재 장면 제목
        private Text goal; // 필요한 현장 작업과 진행 키
        private string lastScene; // 마지막으로 표시한 장면
        private string lastError; // 최근 대기·오류 안내
        private string lastTask; // 현재 현장 행동 안내

        public void Bind(FlightStoryDirector value) // 전장의 임무 실행기 연결
        {
            director = value; // 실제 임무와 동일한 조건 사용
            FlightCombatHud hud = FindFirstObjectByType<FlightCombatHud>(); // 현재 씬의 기존 HUD
            Text template = hud == null ? null : hud.GetComponentInChildren<Text>(true); // 기존 한글 전투 글꼴
            if (template == null || panel != null) // 사용할 캔버스와 초기화 여부
            {
                return; // 중복 HUD 생성 방지
            }
            panel = new GameObject("StoryObjectiveHud", typeof(RectTransform), typeof(Image)); // 스토리에서만 표시되는 목표 패널
            var rect = (RectTransform)panel.transform; // 기존 캔버스 배치 범위
            rect.SetParent(hud.transform, false); // 현재 전투 해상도와 같은 스케일
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); // 왼쪽 위 기준
            rect.pivot = new Vector2(0f, 1f); // 화면 밖 방향으로 확장되지 않는 배치
            rect.anchoredPosition = new Vector2(22f, -145f); // 기존 상단 표시 바로 아래
            rect.sizeDelta = new Vector2(555f, 140f); // 한글 목표와 진행 안내 영역
            Image background = panel.GetComponent<Image>(); // 읽기 대비를 위한 배경
            background.color = new Color(.046f, .085f, .14f, .94f); // 기존 설정과 같은 어두운 톤
            background.raycastTarget = false; // 비행과 조준에 필요한 입력 보존
            heading = CreateLabel(template.font, "Heading", 29, new Vector2(.04f, .67f), new Vector2(.96f, .96f)); // 한글 장면 제목의 기준 높이
            goal = CreateLabel(template.font, "Goal", 23, new Vector2(.04f, .09f), new Vector2(.96f, .65f)); // 실제 목표와 조작 안내
            goal.alignment = TextAnchor.UpperLeft; // 여러 줄로 읽는 목표
        }

        private void Update() // 임무 진행과 필요한 경우에만 화면 갱신
        {
            if (director == null) // 일반 전장 또는 미초기화
            {
                return; // 진행 입력과 HUD 표시 생략
            }
            Keyboard keyboard = Keyboard.current; // 현재 활성 키보드
            if (director.Ready && Time.timeScale > 0f && keyboard != null && keyboard.f8Key.wasPressedThisFrame) // 실제 임무의 진행 요청
            {
                director.RequestAdvance(); // 장면이 마련한 현재 증거에서만 다음 단계
            }
            if (panel == null) // HUD가 없는 검증 전장
            {
                return; // 임무 자체는 기존 방식으로 실행
            }
            panel.SetActive(!director.Finished); // 결과 화면과 중복 표시 차단
            if (director.Finished) // 종료한 임무의 HUD 재계산 방지
            {
                return; // 현재 결과 화면 유지
            }
            string sceneId = director.Ready ? director.Attempt.CurrentSceneId : string.Empty; // 실제 실행 중인 장면
            string error = director.Error; // 현재 검증 실패 또는 대기 상태
            string task = director.Prologue?.CurrentTask ?? director.ChapterOne?.CurrentTask ?? director.Observatory?.CurrentTask
                ?? director.ChapterTwoEntry?.CurrentTask ?? director.ChapterTwoEvacuation?.CurrentTask
                ?? director.ChapterThreeConvoy?.CurrentTask ?? director.ChapterThreeStabilization?.CurrentTask
                ?? director.ChapterFourEntry?.CurrentTask ?? director.ChapterFourWaterway?.CurrentTask; // 실제 출격에서 확인할 현재 지점
            if (lastScene == sceneId && lastError == error && lastTask == task) // 읽기 상태 변경 여부
            {
                return; // 글자 레이아웃의 프레임마다 갱신 방지
            }
            lastScene = sceneId; // 이번에 표시할 장면
            lastError = error; // 이번에 표시할 대기 이유
            lastTask = task; // 이번에 표시할 현장 조작
            heading.text = director.Catalog?.Scene(sceneId)?.title ?? "임무 준비 중"; // 실제 장면 제목
            string objective = director.Catalog?.Objective(sceneId)?.goal; // 원문 목표의 실행 문구
            string instruction = string.IsNullOrEmpty(task) ? "현장 확인 후 F8로 진행" : task; // 현재 위치에서 필요한 조작 또는 다음 장면 안내
            goal.text = !string.IsNullOrEmpty(error) ? error : string.IsNullOrEmpty(objective) ? string.Empty : objective + "\n" + instruction; // 현재 작업이나 대기 이유
        }

        private Text CreateLabel(Font font, string label, int size, Vector2 min, Vector2 max) // 기존 글꼴을 재사용하는 HUD 라벨
        {
            var text = new GameObject(label, typeof(RectTransform), typeof(Text)).GetComponent<Text>(); // 실제 UGUI 텍스트
            text.transform.SetParent(panel.transform, false); // 목표 패널의 레이아웃 유지
            text.rectTransform.anchorMin = min; // 패널 비율에 따른 시작 위치
            text.rectTransform.anchorMax = max; // 패널 비율에 따른 끝 위치
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero; // 기준 크기와 어긋나는 여백 정리
            text.font = font; // 기존 한글 HUD 글꼴
            text.fontSize = size; // 현재 캔버스의 기본 글자 높이
            text.resizeTextForBestFit = true; // 여러 줄 목표의 높이에 맞추기
            text.resizeTextMinSize = 19; // 표시 영역 안의 최저 글자 높이
            text.resizeTextMaxSize = size; // 제목과 목표별 목표 글자 높이
            text.color = new Color(.91f, .95f, 1f); // 어두운 배경과 대비되는 글자
            text.alignment = TextAnchor.MiddleLeft; // 기본 텍스트 정렬 기준
            text.raycastTarget = false; // 실제 비행 입력 보존
            return text; // 생성한 제목 또는 목표
        }

        private void OnDestroy() // 실행기가 사라질 때 남은 목표 UI 제거
        {
            if (panel != null) // 기존 HUD 패널의 수명 확인
            {
                Destroy(panel); // 스토리에서 만든 목표 패널만 제거
            }
        }
    }
}
