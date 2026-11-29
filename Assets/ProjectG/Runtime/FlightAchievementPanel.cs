using System; // 뒤로가기 동작 연결
using System.Collections.Generic; // 공개 가능한 업적 행 목록
using UnityEngine; // 기존 타이틀 캔버스 배치
using UnityEngine.UI; // 업적 상태와 페이지 조작

namespace ProjectG // 프로젝트 로컬 도전 과제
{
    internal sealed class FlightAchievementPanel // 타이틀에 열리는 업적 목록
    {
        private const int PageSize = 6; // 한 화면의 읽기 쉬운 행 수
        private static readonly Color Ink = new(.88f, .91f, .94f); // 기본 설명과 미완료 텍스트
        private static readonly Color Gold = new(.99f, .77f, .42f); // 제목과 완료 상태 강조
        private readonly GameObject panel; // 메인 메뉴의 별도 화면
        private readonly RectTransform canvasArea; // 해상도에 대응하는 실제 목록 영역
        private readonly RectTransform content; // 고정 비율의 행과 버튼 중앙 묶음
        private readonly Selectable[] order; // 기존 방향키 탐색과 공유할 버튼
        private readonly List<FlightLocalAchievements.Entry> visible = new(); // 잠긴 숨김 제목을 제외한 목록
        private readonly Text[] titles = new Text[PageSize]; // 현재 페이지의 항목 이름
        private readonly Text[] descriptions = new Text[PageSize]; // 각 실제 판정 조건
        private readonly Text[] status = new Text[PageSize]; // 달성 여부와 기획 구분
        private readonly Text pageLabel; // 전체 공시 항목 속 현재 페이지
        private readonly Button previous; // 이전 실제 공개 목록
        private readonly Button next; // 다음 실제 공개 목록
        private readonly Button back; // 타이틀 기본 메뉴 복귀
        private FlightProgressStore progress; // 실제 로컬 계정에서 읽는 상태
        private int page; // 0부터 시작하는 현재 페이지

        internal FlightAchievementPanel(Transform parent, Button template, Action close) // 기존 타이틀의 폰트와 버튼 스타일 사용
        {
            Font font = template.GetComponentInChildren<Text>(true).font; // 현재 타이틀의 한글 글꼴
            var display = new GameObject("LocalAchievements", typeof(RectTransform), typeof(Image)); // 제목과 조건을 넣을 별도 패널
            display.layer = template.gameObject.layer; // 현재 타이틀과 같은 UI 층
            canvasArea = (RectTransform)display.transform; // 캔버스 전체에 맞춘 보기 기준
            canvasArea.SetParent(parent, false); // 설정과 같은 상위 캔버스
            canvasArea.anchorMin = Vector2.zero; // 전체 보기의 왼쪽 아래
            canvasArea.anchorMax = Vector2.one; // 전체 보기의 오른쪽 위
            canvasArea.offsetMin = canvasArea.offsetMax = Vector2.zero; // 화면 가장자리까지의 패널 배치
            display.GetComponent<Image>().color = new Color(.055f, .083f, .128f, .98f); // 본문에 충분한 대비가 있는 배경
            panel = display; // 렌더와 조작을 함께 닫는 루트
            var layout = new GameObject("Content", typeof(RectTransform)); // 화면이 짧을 때 비율을 유지하는 목록 엮음
            RectTransform area = (RectTransform)layout.transform; // 내용의 중앙 기준
            area.SetParent(canvasArea, false); // 전체 배경에 붙는 중앙 목록
            area.sizeDelta = new Vector2(1040f, 900f); // 가로 1040의 최대 본문 영역
            content = area; // 화면 크기에 맞출 실제 목록
            Label(area, font, "Heading", "도전 과제", 44, new Vector2(0f, 314f), new Vector2(1040f, 62f), Gold, TextAnchor.MiddleCenter); // 페이지 제목
            Label(area, font, "Scope", "본편 출격 기록", 23, new Vector2(0f, 263f), new Vector2(1040f, 36f), Ink, TextAnchor.MiddleCenter); // 초기 시험 조건을 집계하는 전투 범위
            for (int row = 0; row < PageSize; row++) // 현재 화면에 표시할 줄 미리 생성
            {
                float y = 195f - row * 77f; // 한 줄의 제목과 설명 기준 높이
                titles[row] = Label(area, font, "Title" + (row + 1), string.Empty, 27, new Vector2(-105f, y), new Vector2(820f, 34f), Ink, TextAnchor.MiddleLeft); // 공개 상태의 과제 이름
                descriptions[row] = Label(area, font, "Condition" + (row + 1), string.Empty, 22, new Vector2(-4f, y - 38f), new Vector2(1022f, 40f), Ink, TextAnchor.MiddleLeft); // 긴 한글 조건의 두 줄 본문
                status[row] = Label(area, font, "Status" + (row + 1), string.Empty, 22, new Vector2(410f, y), new Vector2(198f, 34f), Ink, TextAnchor.MiddleRight); // 달성 및 시험 표시
            }
            pageLabel = Label(area, font, "Page", string.Empty, 22, new Vector2(0f, -309f), new Vector2(180f, 46f), Ink, TextAnchor.MiddleCenter); // 숨김 건수를 드러내지 않는 페이지 수
            previous = ActionButton(template, area, "Previous", "이전", new Vector2(-244f, -309f), () => ChangePage(-1)); // 직전 공개 페이지
            next = ActionButton(template, area, "Next", "다음", new Vector2(244f, -309f), () => ChangePage(1)); // 다음 공개 페이지
            back = ActionButton(template, area, "Back", "뒤로", new Vector2(0f, -389f), close); // 타이틀 기본 메뉴로 복귀
            order = new Selectable[] { previous, next, back }; // 기존 위아래·확인 조작의 순서
            Close(); // 처음 실행 때 메뉴만 표시
        }

        internal Selectable[] Show(FlightProgressStore source) // 현재 영구 저장 자료로 업적 표 갱신
        {
            progress = source; // 현재 이용 중인 사용자 프로필
            visible.Clear(); // 이미 공개된 행의 이전 표시 제외
            foreach (FlightLocalAchievements.Entry entry in FlightLocalAchievements.All) // 실제 기획 후보 순서 사용
            {
                if (entry.IsVisible(progress.HasLocalAchievement(entry.Achievement))) // 달성 전 숨김 항목 전체 제외
                {
                    visible.Add(entry); // 제목과 설명이 허용된 과제만 노출
                }
            }
            page = 0; // 매번 첫 목록으로 열기
            panel.SetActive(true); // 실제 활성 화면으로 전환
            Canvas.ForceUpdateCanvases(); // 활성 프레임의 실제 캔버스 크기 확인
            float scale = Mathf.Min(1f, canvasArea.rect.width / 1080f, canvasArea.rect.height / 900f); // 짧거나 좁은 화면의 내용 비율
            content.localScale = Vector3.one * scale; // 제목과 페이지 조작에 같은 비율 사용
            Paint(); // 사용자 저장 상태를 현재 페이지에 표시
            back.Select(); // 키보드의 이용 가능한 기본 포커스
            return order; // 타이틀의 방향키 탐색에 연결
        }

        internal void Close() // 메인 화면의 다른 설정과 함께 패널 닫기
        {
            panel.SetActive(false); // 모든 행과 버튼 함께 숨김
        }

        private void ChangePage(int offset) // 이전과 다음 버튼의 공유 동작
        {
            page += offset; // 실제 공개 목록의 현재 페이지 이동
            Paint(); // 이동 뒤의 상태와 읽기 순서 갱신
            back.Select(); // 마지막 페이지의 비활성 버튼 포커스 제외
        }

        private void Paint() // 같은 행을 현재 업적과 상태로 채우기
        {
            int pageCount = (visible.Count + PageSize - 1) / PageSize; // 숨김을 제외한 실제 페이지 개수
            for (int row = 0; row < PageSize; row++) // 표시할 행의 목록 위치
            {
                int index = page * PageSize + row; // 공개 업적 배열에서의 행 위치
                bool present = index < visible.Count; // 마지막 페이지의 빈 행 판정
                titles[row].gameObject.SetActive(present); // 제목과 숨김을 동기화
                descriptions[row].gameObject.SetActive(present); // 빈 설명 행 제외
                status[row].gameObject.SetActive(present); // 빈 결과 행 제외
                if (!present) // 현재 행에 공개 항목 없음
                {
                    continue; // 현재 공개 문자열만 다음에 입력
                }
                FlightLocalAchievements.Entry entry = visible[index]; // 실제 제목과 설명 기준
                bool complete = progress.HasLocalAchievement(entry.Achievement); // 현재 저장에서 확인된 결과
                titles[row].text = entry.Title; // 지정된 공개 표시 이름
                descriptions[row].text = entry.Description; // 실제 달성 요구 조건
                status[row].text = (entry.Confirmed ? "확정" : "초기 시험") + (complete ? "  ·  달성" : "  ·  미달성"); // 기획 상태와 달성 상태
                status[row].color = complete ? Gold : Ink; // 완료 행의 구분 색
            }
            pageLabel.text = $"{page + 1} / {pageCount}"; // 공개 과제의 현재 페이지
            previous.interactable = page > 0; // 첫 페이지에서 앞 이동 차단
            next.interactable = page + 1 < pageCount; // 마지막 페이지에서 다음 이동 차단
        }

        private static Button ActionButton(Button template, Transform parent, string name, string label, Vector2 position, Action action) // 타이틀과 같은 말투와 버튼 상태
        {
            Button button = UnityEngine.Object.Instantiate(template, parent); // 실제 한글 글꼴과 배경의 기존 양식
            button.name = name; // 하이러키에서 찾을 실제 이름
            button.onClick = new Button.ButtonClickedEvent(); // 복제 원본의 리스너 제거
            button.onClick.AddListener(() => action()); // 마우스와 키보드가 공유하는 버튼 동작
            RectTransform rect = (RectTransform)button.transform; // 캔버스 기준 버튼 배치
            rect.anchoredPosition = position; // 동일한 로컬 중앙 좌표 적용
            rect.sizeDelta = new Vector2(154f, 52f); // 페이지 그룹 버튼의 통일 너비
            button.GetComponentInChildren<Text>(true).text = label; // 실제 탐색 명령의 한국어 이름
            FlightCraftedUi.FitLabel(button, 24); // 기존 메뉴 방식의 글자 크기 보정
            return button; // 키보드 순서에 포함할 버튼
        }

        private static Text Label(Transform parent, Font font, string name, string content, int size, Vector2 position, Vector2 dimensions, Color color, TextAnchor alignment) // 과제 제목과 조건의 공용 텍스트 양식
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Text)); // 타이틀의 표준 한글 텍스트
            RectTransform rect = (RectTransform)item.transform; // 행에 배치할 위치와 크기
            rect.SetParent(parent, false); // 업적 화면의 직속 행으로 배치
            rect.anchoredPosition = position; // 중앙 기준 행 좌표
            rect.sizeDelta = dimensions; // 글자 크기와 줄의 여유 영역
            Text label = item.GetComponent<Text>(); // 실제 Unity UI 텍스트
            label.font = font; // 기존 화면과 같은 한국어 글꼴
            label.text = content; // 생성 시 보여 줄 제목 또는 초기 문구
            label.fontSize = size; // 제목·본문·상태의 크기
            label.color = color; // 배경과 본문 대비
            label.alignment = alignment; // 상태와 이름의 시각 정렬
            label.resizeTextForBestFit = true; // 긴 한글 조건의 잘림을 막는 크기 보정
            label.resizeTextMinSize = 18; // 작은 화면에서의 최저 기준
            label.resizeTextMaxSize = size; // 원래 행의 최대 글자 크기
            label.raycastTarget = false; // 문구가 클릭 입력을 막지 않도록 설정
            return label; // 표시와 페이지를 갱신할 실제 요소
        }
    }
}
