using System; // 독립 검증용 설정 키
using UnityEngine; // 화면 해상도와 전역 음량
using UnityEngine.UI; // 실제 화면 설정 버튼과 슬라이더

namespace ProjectG // 프로젝트 게임 영역
{
    public sealed class FlightTitleSettings : MonoBehaviour // 메인 화면의 화면 및 음량 설정
    {
        private static readonly Vector2Int[] Resolutions = { new(1920, 1080), new(1600, 900), new(1280, 720), new(1024, 576), new(1280, 800), new(1024, 768) }; // 저장 순서를 보존한 16대9·16대10·4대3
        [SerializeField] private Slider volume; // 실제 마스터 음량 값
        [SerializeField] private Slider sensitivity; // 비행 마우스 감도 값
        [SerializeField] private Button displayMode; // 창 모드와 전체 화면 전환
        [SerializeField] private Button resolution; // 해상도 순환
        [SerializeField] private Button apply; // 저장 확정
        [SerializeField] private Text volumeLabel; // 음량의 실제 퍼센트
        [SerializeField] private Text sensitivityLabel; // 비행 마우스 감도의 퍼센트
        [SerializeField] private Text modeLabel; // 현재 선택한 화면 유형
        [SerializeField] private Text resolutionLabel; // 실제 해상도
        [SerializeField] private Text feedback; // 저장 결과
        private int selectedResolution; // 지원 해상도 배열 위치
        private bool full; // 전체 화면 선택
        private FlightAudioSliders audioLevels; // 배경음악·전투·UI의 개별 음량

        internal static string TestPrefix => Environment.GetEnvironmentVariable("PROJECTG_MENU_TEST_KEY"); // 자동 검증 편의 키
        internal static bool CanStore => !string.IsNullOrEmpty(TestPrefix) || FlightBindings.UsesPreferences; // 사용자 또는 독립 검증 저장
        internal static string Key(string suffix) => (TestPrefix ?? "ProjectG.Flight") + "." + suffix; // 일시정지와 같은 사용자 설정 이름

        internal static Vector3 ReadAudioLevels() // 두 메뉴와 씬 전환이 함께 쓰는 음량
        {
            return CanStore ? new Vector3(ReadAudioLevel("MusicVolume"), ReadAudioLevel("CombatVolume"), ReadAudioLevel("UiVolume")) : Vector3.one; // 키 또는 기존 기본 비율
        }

        internal static void SaveAudioLevels(Vector3 levels) // 현재 프로필에 세 음량 기록
        {
            PlayerPrefs.SetFloat(Key("MusicVolume"), levels.x); // 배경 및 결과 음악 배율
            PlayerPrefs.SetFloat(Key("CombatVolume"), levels.y); // 전투 효과음 배율
            PlayerPrefs.SetFloat(Key("UiVolume"), levels.z); // 메뉴 효과음 배율
        }

        private static float ReadAudioLevel(string suffix) // 오래된 저장과 손상된 음량 처리
        {
            float saved = PlayerPrefs.GetFloat(Key(suffix), 1f); // 기존 사용자의 기본값 100퍼센트
            return float.IsNaN(saved) ? 1f : Mathf.Clamp01(saved); // 유효한 슬라이더 범위
        }

        internal Selectable[] IncludeAudioNavigation(Selectable[] currentOrder) // 제목의 기존 키 선택 순서에 행 추가
        {
            int afterMaster = Array.IndexOf(currentOrder, volume) + 1; // 기존 마스터 바로 뒤 위치
            var order = new Selectable[currentOrder.Length + audioLevels.Sliders.Length]; // 기존 순서와 개별 음량 공간
            Array.Copy(currentOrder, 0, order, 0, afterMaster); // 마스터까지 기존 순서 복사
            Array.Copy(audioLevels.Sliders, 0, order, afterMaster, audioLevels.Sliders.Length); // 배경·전투·UI 순서 복사
            Array.Copy(currentOrder, afterMaster, order, afterMaster + audioLevels.Sliders.Length, currentOrder.Length - afterMaster); // 뒤쪽의 감도와 적용·복귀 보존
            return order; // 실제 타이틀 탐색 배열
        }

        internal void Initialize() // 실제 메뉴를 시작할 때 설정 버튼 연결
        {
            displayMode.onClick.AddListener(ToggleDisplay); // 지원 창 모드 선택
            resolution.onClick.AddListener(CycleResolution); // 다음 화면 크기 선택
            apply.onClick.AddListener(Apply); // 현재 선택 저장
            volume.onValueChanged.AddListener(_ => UpdateLabels()); // 조정된 음량 표시
            sensitivity.onValueChanged.AddListener(_ => UpdateLabels()); // 조정된 마우스 배율 표시
            var audioLayout = new Vector2(44f, 230f); // 이름과 퍼센트 사이의 슬라이더 중심과 너비
            audioLevels = new FlightAudioSliders(volume, volumeLabel, "VolumeTitle", 28f, 45f, audioLayout, UpdateLabels); // 배경·전투·UI의 실제 조절 행
            FlightAudioSliders.PlaceSetting(sensitivity, sensitivityLabel, "SensitivityTitle", -152f, audioLayout); // 감도를 음량 다음에 배치
            Restore(); // 최초 표시의 현재 설정
            ApplyAudio(); // 저장된 실제 소리 설정
            if (CanStore && PlayerPrefs.HasKey(Key("Screen"))) // 기존 사용자 표시 설정
            {
                ApplyDisplay(); // 다시 열어도 같은 모드 사용
            }
        }

        internal void Restore() // 적용하지 않고 나간 설정은 보존값으로 복원
        {
            selectedResolution = 0; // 지원되는 1080p 기본 크기
            full = Screen.fullScreenMode != FullScreenMode.Windowed; // 처음 화면의 현재 상태
            if (CanStore) // 저장한 사용자의 화면 설정
            {
                string[] screen = PlayerPrefs.GetString(Key("Screen"), "").Split(':'); // 선택 번호와 창 모드
                if (screen.Length == 2 && int.TryParse(screen[0], out int index) && index >= 0 && index < Resolutions.Length) // 유효한 저장 크기
                {
                    selectedResolution = index; // 다시 사용할 화면 크기
                    full = screen[1] == "1"; // 원래 선택한 창 또는 전체 화면
                }
            }
            volume.SetValueWithoutNotify(CanStore ? PlayerPrefs.GetFloat(Key("Volume"), 1f) : 1f); // 기존 일시정지의 같은 음량
            audioLevels.Restore(ReadAudioLevels()); // 디스크의 확정된 개별 값
            sensitivity.SetValueWithoutNotify(CanStore ? PlayerPrefs.GetFloat(Key("Sensitivity"), 100f) : 100f); // 기존 비행 감도
            feedback.text = ""; // 지난 화면에서 남긴 확인 제거
            UpdateLabels(); // 저장에서 읽은 표시 적용
        }

        private void ToggleDisplay() // 전체 화면 선택 전환
        {
            full = !full; // 두 창 유형의 순환
            UpdateLabels(); // 변경한 창 종류 표시
        }

        private void CycleResolution() // 다음 지원 크기 선택
        {
            selectedResolution = (selectedResolution + 1) % Resolutions.Length; // 표시할 다음 크기
            UpdateLabels(); // 변경한 해상도 반영
        }

        private void Apply() // 사용자 승인 후 화면 및 소리 저장
        {
            if (CanStore) // 현재 시작화면의 저장 사용
            {
                PlayerPrefs.SetString(Key("Screen"), $"{selectedResolution}:{(full ? 1 : 0)}"); // 전체 화면·해상도 설정
                PlayerPrefs.SetFloat(Key("Volume"), volume.value); // 일시정지와 공유하는 음량
                SaveAudioLevels(audioLevels.Values); // 확정한 세 음량 저장
                PlayerPrefs.SetFloat(Key("Sensitivity"), sensitivity.value); // 기존 비행 감도 저장
                PlayerPrefs.Save(); // 다음 실행에 즉시 반영
            }
            ApplyAudio(); // 해당 화면과 다음 출격의 실제 음량
            FlightAudio.Play(FlightSfx.UiConfirm); // 적용한 음량으로 설정 저장 신호
            ApplyDisplay(); // 실제 실행의 화면 설정
            feedback.text = "설정을 저장했습니다."; // 적용 메시지
        }

        private void UpdateLabels() // 화면에 보이는 조작값
        {
            Vector2Int size = Resolutions[selectedResolution]; // 현재 선택한 화면 크기
            resolutionLabel.text = $"{size.x} × {size.y}"; // 해상도 수치
            modeLabel.text = full ? "전체 화면" : "창 모드"; // 표시 유형
            volumeLabel.text = $"{Mathf.RoundToInt(volume.value * 100f)}%"; // 마스터 음량 백분율
            audioLevels.RefreshLabels(); // 개별 음량의 백분율
            sensitivityLabel.text = $"{Mathf.RoundToInt(sensitivity.value)}%"; // 마우스 감도 백분율
        }

        private void ApplyAudio() // 기존 사용자 음소거도 함께 확인
        {
            bool muted = CanStore && PlayerPrefs.GetInt(Key("Muted"), 0) != 0; // 일시정지에서 저장한 음소거 여부
            AudioListener.volume = muted ? 0f : volume.value; // PC에서 실제로 사용하는 전역 소리
            FlightAudio.SetAudioLevels(audioLevels.Values); // 실제 세 소스에도 확정한 볼륨 적용
        }

        private void ApplyDisplay() // 실제 출격과 메뉴의 창 크기
        {
            if (Application.isBatchMode || (!FlightBindings.UsesPreferences && Environment.GetEnvironmentVariable("PROJECTG_MENU_APPLY_DISPLAY") != "1")) // 격리된 자동 테스트의 직접 디스플레이 변경 방지
            {
                return; // 검증 중에는 저장 설정만 확인
            }
            Vector2Int size = Resolutions[selectedResolution]; // 선택한 화면 해상도
            Screen.SetResolution(size.x, size.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); // 저장한 창 유형으로 적용
        }
    }

    internal sealed class FlightAudioSliders // 제목과 일시정지의 공통 음량 행
    {
        private const int VolumeSteps = 20; // 0에서 100퍼센트까지 5퍼센트 간격
        internal Slider[] Sliders { get; } = new Slider[3]; // 배경·전투·UI 순서의 조절 장치
        private readonly Text[] values = new Text[3]; // 조절 장치 옆의 현재 백분율

        internal Vector3 Values => new Vector3(Sliders[0].value, Sliders[1].value, Sliders[2].value) / VolumeSteps; // 소스에 곱할 0에서 1 사이 배율

        internal FlightAudioSliders(Slider master, Text value, string captionName, float top, float step, Vector2 layout, Action changed) // 세 슬라이더를 기존 위젯에서 복제
        {
            Transform parent = master.transform.parent; // 씬에 이미 있는 설정 패널
            Text caption = parent.Find(captionName).GetComponent<Text>(); // 기존 이름표와 같은 서체의 원본
            string[] names = { "MusicVolume", "CombatVolume", "UiVolume" }; // 씬에서 찾을 구별되는 이름
            string[] captions = { "배경 음악", "전투 효과음", "UI 효과음" }; // 사용자가 읽는 개별 채널 이름
            PlaceSetting(master, value, captionName, top, layout); // 기존 마스터는 같은 패널 첫 행
            for (int index = 0; index < Sliders.Length; index++) // 배경·전투·UI 행 설치
            {
                float y = top - step * (index + 1); // 현재 행의 수직 위치
                string name = names[index]; // 씬 계층의 이름
                Slider slider = UnityEngine.Object.Instantiate(master, parent, false); // 같은 조작부와 스프라이트 유지
                slider.name = name; // 기존 전체 음량과 구분
                slider.onValueChanged = new Slider.SliderEvent(); // 복제한 마스터 이벤트 초기화
                slider.wholeNumbers = true; // 정확한 5퍼센트 단위로 이동
                slider.minValue = 0f; // 최소 소리 범위
                slider.maxValue = VolumeSteps; // 최대 소리 범위
                slider.onValueChanged.AddListener(_ => changed()); // 메뉴의 반영 또는 레이블 갱신
                Sliders[index] = slider; // 현재 조절 장치 보존
                Text label = UnityEngine.Object.Instantiate(caption, parent, false); // 현재 설정 서체의 이름표
                label.name = name + "Title"; // 행 이름표의 고유 이름
                label.text = captions[index]; // 화면에 표시할 채널명
                Text number = UnityEngine.Object.Instantiate(value, parent, false); // 현재 설정 서체의 퍼센트
                number.name = name + "Value"; // 값의 고유 이름
                values[index] = number; // 현재 값의 숫자 표시 보존
                PlaceSetting(slider, number, label.name, y, layout); // 같은 가로 줄에 위치 지정
            }
        }

        internal void Restore(Vector3 levels) // 확정값을 개별 슬라이더로 가져오기
        {
            for (int index = 0; index < Sliders.Length; index++) // 세 채널의 값을 수신
            {
                Sliders[index].SetValueWithoutNotify(Mathf.RoundToInt(levels[index] * VolumeSteps)); // 변경 이벤트 없이 기존 수치 표시
            }
        }

        internal void RefreshLabels() // 현재 세 음량을 화면에 표시
        {
            for (int index = 0; index < Sliders.Length; index++) // 각 행의 실제 수치 조회
            {
                values[index].text = $"{Mathf.RoundToInt(Sliders[index].value * 100f / VolumeSteps)}%"; // 백분율 표기
            }
        }

        internal static void PlaceSetting(Slider slider, Text value, string captionName, float y, Vector2 layout) // 이름과 슬라이더와 값을 겹치지 않는 한 줄에 배치
        {
            var control = (RectTransform)slider.transform; // 기존 조절 영역
            control.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, layout.y); // 이름표와 값 사이의 너비
            control.anchoredPosition = new Vector2(layout.x, y); // 조절 영역의 줄 가운데
            var caption = (RectTransform)control.parent.Find(captionName); // 기존 행 이름표
            caption.anchoredPosition = new Vector2(caption.anchoredPosition.x, y); // 이름의 가로 위치와 서체 유지
            RectTransform number = value.rectTransform; // 기존 값 표시 영역
            number.anchoredPosition = new Vector2(number.anchoredPosition.x, y); // 기존 퍼센트와 같은 가로 위치
        }
    }
}
