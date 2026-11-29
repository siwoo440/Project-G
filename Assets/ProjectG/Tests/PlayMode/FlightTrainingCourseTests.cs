using System.Collections; // 장면 전환과 전투 프레임 대기
using System.Reflection; // 런타임 어셈블리의 훈련 상태 접근
using NUnit.Framework; // 시험 결과 단언
using UnityEngine; // 실제 대상·시간·저장 키
using UnityEngine.SceneManagement; // 등록한 훈련과 항로 장면 로드
using UnityEngine.TestTools; // 플레이 모드 시험 실행
using UnityEngine.UI; // 실제 훈련 선택과 결과 단추

namespace ProjectG.Tests // 프로젝트 검증 영역
{
    public sealed class FlightTrainingCourseTests // 정식 훈련 선택과 기존 기록 격리
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic; // 훈련 내부의 상태 조회
        private float priorCaptureStep; // 다른 시험의 프레임 시간
        private float priorScale; // 다른 시험의 전투 시간 상태
        private bool priorAudio; // 다른 시험의 오디오 정지 상태

        [SetUp] // 독립 프레임 시간과 실제 전투 설정
        public void RememberTime() // 시험에서 바꿀 상태 보관
        {
            priorCaptureStep = Time.captureDeltaTime; // 원래 캡처 간격
            priorScale = Time.timeScale; // 원래 시간 배율
            priorAudio = AudioListener.pause; // 원래 음소거 상태
            Time.captureDeltaTime = 0.1f; // 움직임과 보스 진입 확인 간격
            Time.timeScale = 1f; // 실제 훈련을 시작할 시간 배율
        }

        [TearDown] // 다음 시험에 시간 영향 방지
        public void RestoreTime() // 시험 전의 설정 복원
        {
            Time.captureDeltaTime = priorCaptureStep; // 원래 캡처 간격
            Time.timeScale = priorScale; // 원래 시간 배율
            AudioListener.pause = priorAudio; // 원래 오디오 정지 상태
        }

        [UnityTest] // 단일 이동과 다중 표적의 실제 시작·초기화
        public IEnumerator MovingAndGroupedTargetsResetWithOneRoundSelected() // 이동 표적과 한 번 모드의 실제 동작
        {
            yield return BeginTraining(); // 출격 준비에서 자유 훈련 진입
            Transform options = Find("CombatHUD").Find("FreeTraining/Options"); // 실제 개설한 훈련 선택 창
            Transform card = options.Find("Card"); // 표적과 반복 설정의 공통 상위 개체
            Component training = options.parent.GetComponent("FlightTrainingMode"); // 현재 훈련 제어기
            Component target = (Component)training.GetType().GetField("target", Hidden).GetValue(training); // 기존 피격 표적
            Click(card, "Repeat"); // 한 번 훈련으로 변경
            Click(card, "MovingTarget"); // 이동하는 한 개 표적 선택
            Vector3 start = target.transform.position; // 시작 프레임의 표적 위치
            yield return Frames(6); // 시간에 따라 움직이는 실제 표적 확인
            Assert.That(Vector3.Distance(start, target.transform.position), Is.GreaterThan(0.5f)); // 한 번 모드에서도 이동
            ShowMenu(training); // 현재 라운드에서 설정 열기
            Click(card, "TargetGroup"); // 서로 다른 거리에 놓인 표적 세 개
            Component encounter = Find("EnemyEncounter").GetComponent("FlightEnemyEncounter"); // 실제 레이더와 표적 수
            Assert.That(Value<int>(encounter, "ActiveEnemyCount"), Is.EqualTo(3)); // 세 표적 모두 활성
            Component member = Find("TrainingTarget2").GetComponent("FlightEnemy"); // 추가한 실제 피격 표적
            Strike(member); // 한 표적의 실제 격파
            Assert.That(Value<int>(encounter, "ActiveEnemyCount"), Is.EqualTo(2)); // 두 표적만 남음
            yield return Frames(17); // 반복 시간보다 긴 대기
            Assert.That(Value<int>(encounter, "ActiveEnemyCount"), Is.EqualTo(2)); // 한 번 모드에서 자동 재등장 없음
            ShowMenu(training); // 이전 상태를 확인한 뒤 설정 이동
            Click(card, "Reset"); // 현재 그룹을 처음부터 다시 시작
            Assert.That(Value<int>(encounter, "ActiveEnemyCount"), Is.EqualTo(3)); // 다중 표적과 피격 상태 정상 재설정
            Assert.That(Value<int>(member, "Health"), Is.EqualTo(Value<int>(member, "MaxHealth"))); // 실제 표적 체력 복구
        }

        [UnityTest] // 단독 보스는 연속 도전과 다른 정산
        public IEnumerator BossPracticePreservesRushRecordAndReturningOpensTraining() // 실제 중간 보스의 정산·재도전·다른 보스 선택
        {
            const string prefEnv = "PROJECTG_MENU_TEST_KEY"; // 자동 시험의 기록 격리 설정
            string prior = System.Environment.GetEnvironmentVariable(prefEnv); // 원래 저장 키 이름
            string key = "ProjectG.TrainingCourse.Test." + System.Guid.NewGuid().ToString("N"); // 독립 저장 시험의 접두어
            System.Environment.SetEnvironmentVariable(prefEnv, key); // 실제 저장 기록과 분리
            try // 실패해도 시험용 저장 정보 정리
            {
                PlayerPrefs.SetInt(key + ".BossRush.Best.0", 7654); // 원래 아리아의 연속 도전 최고 기록
                PlayerPrefs.SetString(key + ".Resume", "ExistingStory"); // 시작 전 본편 이어서하기 값
                yield return BeginTraining(); // 준비의 실제 자유 훈련 버튼
                Click(TrainingCard(), "MidBossPractice"); // 중간 보스 단독 선택
                yield return WaitForScene("OuterIslandsStage"); // 같은 보스가 있는 실전 항로
                yield return Frames(48); // 중간 보스 진입과 보호 종료 대기
                Transform encounter = Find("EnemyEncounter"); // 실제 보스와 웨이브 공급자
                Component course = encounter.GetComponent("FlightEnemyEncounter"); // 단독 훈련으로 고른 시간표
                Assert.That(Value<bool>(course, "IsBossPractice"), Is.True); // 단독 보스 전투 모드 확인
                Assert.That(Value<bool>(course, "IsBossRush"), Is.False); // 연속 도전 기록의 적용 범위
                Assert.That(Value<bool>(course, "IsFinalBossActive"), Is.False); // 중간 보스만 출현
                Assert.That(Find("EnhancementDrops").GetComponent("FlightEnhancements") is Behaviour updates && !updates.enabled, Is.True); // 단독 보스 연습의 강화 보상 차단
                Strike(encounter.Find("MidBoss").GetComponent("FlightEnemy")); // 해당 보스의 실제 격파
                yield return Frames(3); // 전투 결과와 정산 갱신
                Assert.That(Value<bool>(course, "IsStageComplete"), Is.True); // 다른 보스 없이 단독 연습 완료
                Assert.That(PlayerPrefs.GetInt(key + ".BossRush.Best.0"), Is.EqualTo(7654)); // 짧은 단독 격파로 연속 최고 시간 보존
                Assert.That(PlayerPrefs.GetString(key + ".Resume"), Is.EqualTo("ExistingStory")); // 본편 이어서하기 격리
                Click(Find("CombatHUD").Find("SortieEnd"), "Open"); // 격리된 실제 결과로 이동
                yield return WaitForScene("FlightSortieResult"); // 단독 결과 장면
                Transform result = Find("SortieResult").Find("Panel"); // 실제 결과 카드
                Assert.That(result.Find("Outcome").GetComponent<Text>().text, Is.EqualTo("중간 보스 연습 완료")); // 결과에 선택한 실제 대상
                Assert.That(result.Find("Rewards").GetComponent<Text>().text, Does.Contain("보상과 최고 기록 없음")); // 실제 훈련 정산 안내
                Click(result, "Retry"); // 같은 보스를 다시 연습
                yield return WaitForScene("OuterIslandsStage"); // 같은 보스가 있는 새 훈련 장면
                yield return Frames(48); // 새 중간 보스 출현 대기
                Transform retryEncounter = Find("EnemyEncounter"); // 초기화된 독립 훈련
                Component retryCourse = retryEncounter.GetComponent("FlightEnemyEncounter"); // 재사용한 보스 선택
                Assert.That(Value<bool>(retryCourse, "IsMidBossActive"), Is.True); // 같은 중간 보스 재선택
                Strike(retryEncounter.Find("MidBoss").GetComponent("FlightEnemy")); // 재훈련의 실제 격파
                yield return Frames(3); // 새 결과 창 활성화
                Click(Find("CombatHUD").Find("SortieEnd"), "Open"); // 두 번째 결과 열기
                yield return WaitForScene("FlightSortieResult"); // 다른 연습을 선택할 결과 창
                Click(Find("SortieResult").Find("Panel"), "Title"); // 다른 훈련을 고르는 결과 복귀
                yield return WaitForScene("FlightPrototype"); // 다시 자유 훈련 메뉴
                Click(TrainingCard(), "FinalBossPractice"); // 최종 보스 단독 선택
                yield return WaitForScene("OuterIslandsStage"); // 같은 전투 공간에서 새 시도
                yield return Frames(48); // 최종 보스 진입과 페이즈 준비 대기
                Component finalCourse = Find("EnemyEncounter").GetComponent("FlightEnemyEncounter"); // 단독 최종 보스 일정
                Assert.That(Value<bool>(finalCourse, "IsFinalBossActive"), Is.True); // 선택한 최종 보스만 출전
                Assert.That(Value<bool>(finalCourse, "IsMidBossActive"), Is.False); // 앞 보스와 일반 웨이브 생략
            }
            finally // 시험용 기록과 환경 정리
            {
                PlayerPrefs.DeleteKey(key + ".BossRush.Best.0"); // 시험 전용 보스 기록 제거
                PlayerPrefs.DeleteKey(key + ".Resume"); // 시험 전용 본편 키 제거
                System.Environment.SetEnvironmentVariable(prefEnv, prior); // 이전 저장 환경 복원
            }
        }

        private static IEnumerator BeginTraining() // 실제 준비 화면에서 자유 훈련 선택
        {
            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 정식 배포의 출격 화면
            yield return Frames(3); // 캐릭터와 버튼의 초기화
            Transform ready = Find("SortieBriefing").Find("Ready"); // 실제 준비 카드
            Click(ready, "SelectAria"); // 기록 슬롯을 확정하는 조종사
            Click(ready, "FreeTraining"); // F4가 공유하는 실제 진입 버튼
            yield return WaitForScene("FlightPrototype"); // 설정이 열릴 훈련 장면
        }

        private static IEnumerator WaitForScene(string destination) // 유효 시간 안의 장면 전환 확인
        {
            float deadline = Time.realtimeSinceStartup + 30f; // 느린 배치의 비동기 씬 전환 허용 시간
            while (SceneManager.GetActiveScene().name != destination && Time.realtimeSinceStartup < deadline) // 실제 활성 장면 전환 대기
            {
                yield return null; // 비동기 전환의 다음 프레임
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(destination)); // 요청한 배포 장면 열림
            yield return Frames(3); // 장면 내부 버튼과 상태 초기화
        }

        private static IEnumerator Frames(int count) // 고정 전투 프레임 진행
        {
            for (int index = 0; index < count; index++) // 필요한 프레임 수
            {
                yield return null; // 다음 플레이 모드 프레임
            }
        }

        private static Transform Find(string name) // 활성 장면의 실제 개체
        {
            GameObject item = GameObject.Find(name); // 알려진 하이러키 이름
            Assert.That(item, Is.Not.Null, name); // 없는 배치를 명확하게 표시
            return item.transform; // 실제 배치 경로 접근
        }

        private static Transform TrainingCard() // 자유 훈련 선택지의 공통 카드
        {
            return Find("CombatHUD").Find("FreeTraining/Options/Card"); // 실제 활성 훈련 창의 카드
        }

        private static void Click(Transform panel, string name) // 실제 배치한 선택 단추 실행
        {
            Button button = panel.Find(name).GetComponent<Button>(); // 해당 동작의 실제 UI
            Assert.That(button.interactable, Is.True, name); // 현재 고를 수 있는 실제 선택
            button.onClick.Invoke(); // 버튼에 연결된 원래 콜백
        }

        private static void ShowMenu(Component training) // 전투 상태에서 기존 F4 메뉴 열기
        {
            training.GetType().GetMethod("Open", Hidden).Invoke(training, null); // 같은 정지와 입력 분리 처리
        }

        private static void Strike(Component target) // 실제 피격 처리를 거친 시험용 격파
        {
            target.GetType().GetMethod("ReceiveHit").Invoke(target, new object[] { 5000 }); // 확실하게 체력이 소진되는 통제 피해
        }

        private static T Value<T>(Component source, string member) // 공개 런타임 상태 읽기
        {
            return (T)source.GetType().GetProperty(member).GetValue(source); // 실제 씬 로직의 계산 결과
        }
    }
}
