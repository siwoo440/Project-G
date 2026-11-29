using System; // 시험 설정 범위 지정
using System.Collections; // 씬 전환 대기
using NUnit.Framework; // 검증 조건
using UnityEngine; // 음원과 설정 접근
using UnityEngine.InputSystem; // 시험용 키 입력
using UnityEngine.InputSystem.LowLevel; // 키 입력 이벤트
using UnityEngine.SceneManagement; // 실제 배포 씬 이동
using UnityEngine.TestTools; // 플레이 모드 시험
using UnityEngine.UI; // 실제 슬라이더와 버튼 접근

namespace ProjectG.Tests // 프로젝트 시험 범위
{
    public sealed class FlightAudioRoutingTests // 배포 화면의 독립 음량 검증
    {
        [UnityTest] // 제목·정지 화면 및 다음 씬의 동일한 사운드 프로필
        public IEnumerator AudioLevelsApplyIndependentlyAndPersistBetweenMenus() // 독립 음량의 실사용 경로
        {
            const string environmentKey = "PROJECTG_MENU_TEST_KEY"; // 일반 사용자와 분리한 시험 설정
            string previousKey = Environment.GetEnvironmentVariable(environmentKey); // 실행 전 설정 차이 보존
            float previousMaster = AudioListener.volume; // 실행 전 마스터 음량 보존
            bool previousBackground = Application.runInBackground; // 기존 앱 포커스 상태
            var previousInput = InputSystem.settings.backgroundBehavior; // 기존 입력 포커스 처리
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode; // 기존 에디터 입력 대상
            Application.runInBackground = true; // 그래픽 환경과 별개인 배치 동작
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; // 가상 입력의 포커스 영향 제외
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; // 게임 뷰의 가상 입력
            var keyboard = InputSystem.AddDevice<Keyboard>(); // 직접 키 입력을 대체하는 시험 장치
            string profile = "ProjectG.AudioRouting." + Guid.NewGuid().ToString("N"); // 이번 시험 전용 저장 경로
            Environment.SetEnvironmentVariable(environmentKey, profile); // 배치에서도 이 시험의 저장만 허용
            try // 성공 또는 실패 뒤 시험 환경 복원
            {
                yield return SceneManager.LoadSceneAsync("FlightMainMenu"); // 실제 타이틀 씬 열기
                yield return null; // 런타임 컨트롤 초기화 대기
                Transform rootAudio = GameObject.Find("FlightAudio").transform; // 타이틀에 연결한 세 소스
                float musicGain = Gain(rootAudio, "Music"); // 타이틀에 원래 저장된 음악 음량
                float combatGain = Gain(rootAudio, "CombatSfx"); // 타이틀에 원래 저장된 전투 음량
                float uiGain = Gain(rootAudio, "InterfaceSfx"); // 타이틀에 원래 저장된 UI 음량
                Button open = GameObject.Find("OpenSettings").GetComponent<Button>(); // 설정 화면 진입 버튼
                open.onClick.Invoke(); // 타이틀 설정 열기
                Transform settings = GameObject.Find("Settings").transform; // 활성 설정 패널
                Slider music = settings.Find("MusicVolume").GetComponent<Slider>(); // 제목 화면의 음악 음량
                Slider combat = settings.Find("CombatVolume").GetComponent<Slider>(); // 제목 화면의 전투 음량
                Slider ui = settings.Find("UiVolume").GetComponent<Slider>(); // 제목 화면의 UI 음량
                Assert.That(music.value, Is.EqualTo(20f)); // 이전 저장이 없을 때 100%
                music.value = 7f; // 아직 적용하지 않은 35%
                combat.value = 0f; // 아직 적용하지 않은 음량 끄기
                ui.value = 16f; // 아직 적용하지 않은 80%
                Assert.That(Gain(rootAudio, "Music"), Is.EqualTo(musicGain).Within(0.001f)); // 적용 전 음악 유지
                settings.Find("Back").GetComponent<Button>().onClick.Invoke(); // 수정 후 적용 없이 돌아가기
                open.onClick.Invoke(); // 저장값에서 다시 시작
                Assert.That(music.value, Is.EqualTo(20f)); // 미확정 값 폐기
                music.value = 7f; // 음악 35%로 조절
                combat.value = 0f; // 전투 소리 끄기
                ui.value = 16f; // UI 80%로 조절
                settings.Find("Apply").GetComponent<Button>().onClick.Invoke(); // 타이틀에서 변경 확정
                Assert.That(Gain(rootAudio, "Music"), Is.EqualTo(musicGain * 0.35f).Within(0.001f)); // 소스의 음악 배율
                Assert.That(Gain(rootAudio, "CombatSfx"), Is.Zero); // 소스의 전투 음소거
                Assert.That(Gain(rootAudio, "InterfaceSfx"), Is.EqualTo(uiGain * 0.80f).Within(0.001f)); // 소스의 UI 배율
                Assert.That(AudioListener.volume, Is.EqualTo(1f)); // 독립 버스 변경과 마스터의 분리
                Assert.That(PlayerPrefs.GetFloat(profile + ".CombatVolume", -1f), Is.Zero); // 0%도 보존하는 저장값
                yield return SceneManager.LoadSceneAsync("OuterIslandsStage"); // 같은 설정으로 실전 진입
                yield return null; // 실전 소스 초기화 대기
                rootAudio = GameObject.Find("FlightAudio").transform; // 전투에 연결한 세 소스
                Assert.That(Gain(rootAudio, "Music"), Is.EqualTo(musicGain * 0.35f).Within(0.001f)); // 씬 이동 뒤 음악 유지
                Assert.That(Gain(rootAudio, "CombatSfx"), Is.Zero); // 씬 이동 뒤 전투 음소거 유지
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape)); // 실제 Esc 일시정지
                yield return null; // 입력 이벤트 처리 대기
                yield return null; // 정지 메뉴 처리 대기
                Assert.That(AudioListener.pause, Is.True); // 음악·전투 정지 경로
                Transform pause = GameObject.Find("PauseMenu").transform; // 활성 정지 메뉴
                pause.Find("MenuButtons/Settings").GetComponent<Button>().onClick.Invoke(); // 정지 화면의 설정 열기
                pause.Find("Settings/AudioTab").GetComponent<Button>().onClick.Invoke(); // 소리 탭 표시
                Transform audio = pause.Find("Settings/AudioSettings"); // 정지 화면의 음량 설정
                Assert.That(audio.Find("MusicVolume").GetComponent<Slider>().value, Is.EqualTo(7f)); // 타이틀의 음악이 정지에 표시
                audio.Find("CombatVolume").GetComponent<Slider>().value = 12f; // 정지 화면에서 전투 60%
                Assert.That(Gain(rootAudio, "CombatSfx"), Is.EqualTo(combatGain * 0.60f).Within(0.001f)); // 재개 전에도 즉시 반영
                Assert.That(Gain(rootAudio, "InterfaceSfx"), Is.EqualTo(uiGain * 0.80f).Within(0.001f)); // UI 음량 독립 유지
                pause.Find("MenuButtons/Continue").GetComponent<Button>().onClick.Invoke(); // 저장 후 전투 재개
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); // 눌린 키 해제
                yield return null; // 기존 재개 예약 대기
                yield return null; // 정지 상태 해제 대기
                Assert.That(AudioListener.pause, Is.False); // 재생 재개
                Assert.That(PlayerPrefs.GetFloat(profile + ".CombatVolume"), Is.EqualTo(0.60f).Within(0.001f)); // 정지 변경 저장
                yield return SceneManager.LoadSceneAsync("FlightMainMenu"); // 제목 화면으로 복귀
                yield return null; // 재생 설정 복원 대기
                Assert.That(Gain(GameObject.Find("FlightAudio").transform, "CombatSfx"), Is.EqualTo(combatGain * 0.60f).Within(0.001f)); // 제목에서도 정지 변경 복원
            }
            finally // 독립 저장과 시험 장치 정리
            {
                foreach (string key in new[] { "Screen", "Volume", "Sensitivity", "Muted", "MusicVolume", "CombatVolume", "UiVolume" }) // 이번 시험이 만진 키
                {
                    PlayerPrefs.DeleteKey(profile + "." + key); // 시험 전용 설정 삭제
                }
                PlayerPrefs.Save(); // 시험 설정의 삭제 반영
                Environment.SetEnvironmentVariable(environmentKey, previousKey); // 이전 저장 영역 복구
                AudioListener.volume = previousMaster; // 기존 마스터 복구
                InputSystem.settings.backgroundBehavior = previousInput; // 입력 포커스 처리 복구
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput; // 에디터 입력 대상 복구
                Application.runInBackground = previousBackground; // 원래 앱 포커스 복구
                AudioListener.pause = false; // 시험 실패 시 정지 상태 제거
                Time.timeScale = 1f; // 시험 실패 시 게임 시간 복구
                InputSystem.RemoveDevice(keyboard); // 시험 전용 키보드 분리
            }
        }

        private static float Gain(Transform root, string source) // 씬에 배치한 소스의 실제 배율
        {
            return root.Find(source).GetComponent<AudioSource>().volume; // 해당 소스의 현재 음량
        }
    }
}
