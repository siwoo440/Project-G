using System.Collections; // 씬 전환과 프레임 대기
using NUnit.Framework; // 실제 UI·입력·판정 단언
using UnityEngine; // 시야각·피격 위치·저장
using UnityEngine.InputSystem; // 자동 시험에만 쓰는 가상 키보드
using UnityEngine.InputSystem.LowLevel; // 현재 프레임의 독립 입력
using UnityEngine.SceneManagement; // 실제 프로젝트의 배포 연습 씬
using UnityEngine.TestTools; // Unity PlayMode 브리지
using UnityEngine.UI; // 일시정지의 실제 설정 버튼

namespace ProjectG.Tests // 프로젝트 검증 영역
{
    public sealed class FlightAccessibilityTests // 일시정지 설정과 실제 비행 동작
    {
        [UnityTest] // 조작 상태와 기존 실제 피격 반경
        public IEnumerator PauseAccessibilityPersistsToggleAndPreservesHitRadius() // 가상 입력과 독립 설정 보존
        {
            const string environmentKey = "PROJECTG_MENU_TEST_KEY"; // 일반 사용자와 분리한 설정
            string previous = System.Environment.GetEnvironmentVariable(environmentKey); // 이전 시험 환경
            string prefix = "ProjectG.Menu.Access." + System.Guid.NewGuid().ToString("N"); // 시험 전용 저장
            bool previousBackground = Application.runInBackground; // 실제 사용자 포커스 동작을 보존
            var previousInput = InputSystem.settings.backgroundBehavior; // 현재 입력의 포커스 설정
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode; // 원래 에디터 입력 대상
            float previousFrame = Time.captureDeltaTime; // 원래 렌더 시간
            Application.runInBackground = true; // 포커스 제약과 별개인 PlayMode
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // 그래픽 없는 시험에서 입력 허용
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; // 가상 입력의 실제 게임 대상
            Time.captureDeltaTime = 1f / 60f; // 같은 프레임 조건
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>(); // 시스템 입력과 분리한 장치
            System.Environment.SetEnvironmentVariable(environmentKey, prefix); // 임시 프로필 연결
            try // 설정 전후와 씬 재로드 검증
            {
                yield return SceneManager.LoadSceneAsync("FlightPrototype"); // 실제 배포의 준비된 연습 씬
                yield return Frames(3); // 입력과 설정 메뉴 연결
                Camera view = Camera.main; // 실제 3D 비행 카메라
                float originalFov = view.fieldOfView; // 이전 씬에서 편집한 기본 시야
                Component pilot = Object.FindFirstObjectByType(System.Type.GetType("ProjectG.FirstFlightController, Assembly-CSharp", true)) as Component; // 현재 비행체
                var focus = pilot.GetType().GetProperty("IsFocusHeld"); // 실제 이동·사격의 집중 상태
                Component vitals = pilot.GetComponent("FlightPilotVitals"); // 접촉 판정 소유자
                var hitRadius = vitals.GetType().GetField("hitRadius", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); // 기체 실제 피격 반경
                float before = (float)hitRadius.GetValue(vitals); // 화면 설정 전의 수치
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); // 가상 키보드로 실제 일시정지
                yield return Frames(3); // 화면 버튼 연결
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); // 멈춤 키 해제
                Transform pause = GameObject.Find("PauseMenu").transform; // 실제 현재 화면
                Click(pause, "MenuButtons/Settings"); // 설정의 실제 진입
                Click(pause, "Settings/AccessTab"); // 접근성 탭 열기
                Transform options = pause.Find("Settings/AccessSettings"); // 현재 보이는 설정
                Click(options, "Focus"); // Shift 기본 방식에서 홀드 해제
                Click(options, "NormalMarker"); // 평상시 피격 표시
                Click(options, "Fov"); // 기존 카메라 시야보다 넓은 단계
                Click(options, "InvertY"); // 수직 조준 방향 반전 저장
                Click(options, "Contrast"); // 적탄 외형 강조 저장
                Assert.That(PlayerPrefs.GetInt(prefix + ".Access.Focus"), Is.EqualTo(1)); // 실제 프로필의 독립 설정
                Assert.That(PlayerPrefs.GetInt(prefix + ".Access.InvertY"), Is.EqualTo(1)); // 수직 반전 저장
                Assert.That(PlayerPrefs.GetInt(prefix + ".Access.Contrast"), Is.EqualTo(1)); // 탄막 대비 저장
                Click(pause, "MenuButtons/Continue"); // 기체 조작으로 복귀
                yield return Frames(4); // 즉시 적용될 표시 확인
                Assert.That(view.fieldOfView, Is.EqualTo(originalFov * 1.15f).Within(.01f)); // 기존 렌더 카메라에만 시야각 적용
                LineRenderer marker = view.transform.Find("PilotHitRing").GetComponent<LineRenderer>(); // 실제 피격점 표시
                Assert.That(marker.enabled, Is.True); // 집중하지 않아도 설정한 원 활성화
                Assert.That(marker.GetPosition(0).magnitude, Is.EqualTo(before).Within(.001f)); // 실제 피격 반경의 크기
                Assert.That((float)hitRadius.GetValue(vitals), Is.EqualTo(before)); // 접촉 판정 수치 유지
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift)); // 집중 전환 누름
                yield return Frames(3); // 실제 이동 속도 상태 갱신
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); // 집중 키를 뗀 입력
                yield return Frames(3); // 누름 유지가 끝난 전환 상태
                Assert.That(focus.GetValue(pilot), Is.EqualTo(true)); // 토글의 지속
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift)); // 다시 눌러 집중 종료
                yield return Frames(3); // 입력 처리
                Assert.That(focus.GetValue(pilot), Is.EqualTo(false)); // 두 번째 입력으로 원상 복귀
                yield return SceneManager.LoadSceneAsync("FlightPrototype"); // 저장한 프로필의 다음 출격
                yield return Frames(3); // 새 카메라의 설정 초기화
                Assert.That(Camera.main.fieldOfView, Is.EqualTo(originalFov * 1.15f).Within(.01f)); // 같은 프로필의 다음 카메라
            }
            finally // 이 실행이 만든 입력 장치와 설정만 정리
            {
                InputSystem.RemoveDevice(keyboard); // 시험 키보드 삭제
                foreach (string option in new[] { "Focus", "NormalMarker", "Fov", "InvertY", "Contrast" }) // 이번 시험에서 바꾼 값만 제거
                {
                    PlayerPrefs.DeleteKey(prefix + ".Access." + option); // 사용자 기본 프로필에 영향 없음
                }
                PlayerPrefs.Save(); // 독립 시험 키 삭제 반영
                System.Environment.SetEnvironmentVariable(environmentKey, previous); // 기존 테스트 환경 복원
                Application.runInBackground = previousBackground; // 원래 앱 포커스
                InputSystem.settings.backgroundBehavior = previousInput; // 이전 입력 포커스
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput; // 이전 에디터 입력
                Time.captureDeltaTime = previousFrame; // 원래 렌더 속도
                Time.timeScale = 1f; // 실패 후에만 필요할 시계 복구
            }
        }

        private static void Click(Transform panel, string path) // 사용자의 UI 버튼과 같은 동작
        {
            panel.Find(path).GetComponent<Button>().onClick.Invoke(); // 실제 씬의 연결 호출
        }

        private static IEnumerator Frames(int count) // Unity가 입력·렌더 순서대로 갱신하는 시간
        {
            for (int frame = 0; frame < count; frame++) // 지정한 개수의 실제 프레임
            {
                yield return null; // 다음 카메라 갱신 대기
            }
        }
    }
}
