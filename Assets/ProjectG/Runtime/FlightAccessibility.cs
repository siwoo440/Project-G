using UnityEngine; // 실제 설정 저장과 카메라 표시

namespace ProjectG // 프로젝트 접근성 영역
{
    internal static class FlightAccessibility // 3D 비행과 표시의 공용 설정
    {
        internal enum Setting // 설정 탭에서 고르는 값
        {
            Focus, NormalMarker, FocusMarker, Fov, Vertical, InvertX, InvertY, Contrast // 조작·조준·탄막 표시
        }

        private static readonly int[] Defaults = { 0, 0, 1, 1, 1, 0, 0, 0 }; // 홀드·일반 숨김·집중 표시 및 기존 시점
        private static readonly int[] Counts = { 2, 2, 2, 3, 3, 2, 2, 2 }; // 옵션별 순환 값
        private static readonly float[] Scales = { .85f, 1f, 1.15f }; // 기본 화면과 입력 감도 기준의 시험 배율
        private static readonly int[] Selected = new int[Defaults.Length]; // 읽어 둔 현재 선택
        private static string loadedKey; // 실제 설정 또는 독립 검증 프로필

        internal static bool ToggleFocus => Read(Setting.Focus) == 1; // Shift 토글 방식 여부
        internal static bool ShowMarker(bool focused) => Read(focused ? Setting.FocusMarker : Setting.NormalMarker) == 1; // 별개 피격점 표시
        internal static float FovScale => Scales[Read(Setting.Fov)]; // 기존 카메라 시야 대비 배율
        internal static float VerticalScale => Scales[Read(Setting.Vertical)]; // 기본 가로 감도와 별도의 세로 보정
        internal static float XDirection => Read(Setting.InvertX) == 1 ? -1f : 1f; // 수평 조준 반전
        internal static float YDirection => Read(Setting.InvertY) == 1 ? -1f : 1f; // 수직 조준 반전
        internal static bool HighContrast => Read(Setting.Contrast) == 1; // 형상과 판정은 그대로인 적탄 대비

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] // 플레이 실행마다 원래 저장 읽기
        private static void Reset() // 이전 플레이의 메모리 값 초기화
        {
            loadedKey = null; // 새 실행의 실제 프로필 조회
        }

        internal static int Read(Setting option) // 옵션의 현재 값을 한 프로필에서 공유
        {
            if (loadedKey == null) // 씬 시작 전 첫 조회의 초기화
            {
                RefreshProfile(); // 현재 프로필의 저장 읽기
            }
            return Selected[(int)option]; // 미리 읽은 설정 값
        }

        internal static void Next(Setting option) // 실제 UI에서 선택한 다음 값
        {
            RefreshProfile(); // 활성 프로필의 저장을 기준으로 변경
            int index = (int)option; // 고정 설정 번호
            Selected[index] = (Selected[index] + 1) % Counts[index]; // 지원하는 값만 순환
            if (FlightTitleSettings.CanStore) // 사용자 및 독립 시험 저장
            {
                PlayerPrefs.SetInt(FlightTitleSettings.Key("Access." + option), Selected[index]); // 옵션별 기존 프로필 키
                PlayerPrefs.Save(); // 다음 진입에서도 같은 값 사용
            }
        }

        internal static string Label(Setting option) // 실제 현재 선택을 표시하는 단추
        {
            int value = Read(option); // 옵션의 현재 단계
            switch (option) // 기능별 간단한 설명
            {
                case Setting.Focus: return value == 0 ? "집중 · 누르는 동안" : "집중 · 켜기/끄기"; // 홀드와 전환
                case Setting.NormalMarker: return value == 0 ? "일반 피격점 · 숨김" : "일반 피격점 · 표시"; // 비집중 상태의 피격점
                case Setting.FocusMarker: return value == 0 ? "집중 피격점 · 숨김" : "집중 피격점 · 표시"; // 집중 상태의 피격점
                case Setting.Fov: return $"카메라 시야 · {Mathf.RoundToInt(Scales[value] * 100f)}%"; // 기존 시야각 기준
                case Setting.Vertical: return $"세로 감도 · {Mathf.RoundToInt(Scales[value] * 100f)}%"; // 가로 설정 대비 세로 배율
                case Setting.InvertX: return value == 0 ? "가로 반전 · 끔" : "가로 반전 · 켬"; // 마우스 가로 방향
                case Setting.InvertY: return value == 0 ? "세로 반전 · 끔" : "세로 반전 · 켬"; // 마우스 세로 방향
                default: return value == 0 ? "적탄 대비 · 기본" : "적탄 대비 · 강화"; // 적탄의 외형 대비
            }
        }

        internal static void RefreshProfile() // 이전 설정 순서와 사용자 폴더를 보존
        {
            string requested = FlightTitleSettings.Key("Access"); // 테스트와 배포의 서로 다른 키
            if (requested == loadedKey) // 이미 같은 프로필을 읽은 프레임
            {
                return; // 매 프레임 디스크 설정 재요청 방지
            }
            loadedKey = requested; // 다음 조회에서 사용할 활성 키
            foreach (Setting option in System.Enum.GetValues(typeof(Setting))) // 한국어 UI와 연결된 항목
            {
                int index = (int)option; // 저장 범위를 검증할 위치
                int value = FlightTitleSettings.CanStore ? PlayerPrefs.GetInt(FlightTitleSettings.Key("Access." + option), Defaults[index]) : Defaults[index]; // 기존 저장이 없으면 기본 동작
                Selected[index] = value >= 0 && value < Counts[index] ? value : Defaults[index]; // 손상된 설정의 범위 복구
            }
        }
    }
}
