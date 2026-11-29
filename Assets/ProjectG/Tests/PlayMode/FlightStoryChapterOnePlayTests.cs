using System; // Unity 스토리 공간과 반사 조회
using System.Collections; // Unity PlayMode 장면과 물리 대기
using System.Linq; // 개별 소형 마물과 거리 조회
using System.Reflection; // 실제 시험 배치 필드 조회
using NUnit.Framework; // 프리팹·항로·전원 도착 검증
using UnityEngine; // 실제 Unity 움직임과 충돌 부피
using UnityEngine.SceneManagement; // 실제 하늘섬 전장에서 지형 확인
using UnityEngine.TestTools; // Unity 씬 실행 검증
using UnityEngine.UI; // 실제 해금된 임무의 편성 메뉴
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // 프롤로그에서 검증한 실제 출격 시험 경로 공유

namespace ProjectG.Tests // 1장 비공격 무리와 수송선 검증
{
    public sealed class FlightStoryChapterOnePlayTests // 원문 항로를 배치한 실제 시험본
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic; // 저장된 구성과 독립 도착 메서드 조회

        [UnityTest] // 정상 출격 씬의 지형과 실제 프리팹으로 비교
        public IEnumerator TrialFlockArrivalsRequireAllThreeWithoutCombatComponents() // 무리를 조준하거나 보상 적으로 등록하지 않는 실제 배치
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-1-1"); // 정상 메뉴가 사용하는 첫 장의 리소스
            Assert.That(prefab, Is.Not.Null, "시트에 연결한 1장 시험 프리팹"); // 첫 장의 실제 저장 자산 확인
            yield return SceneManager.LoadSceneAsync("OuterIslandsStage"); // 실제 주민 항로를 재사용하는 출격 씬
            GameObject instance = UnityEngine.Object.Instantiate(prefab); // 원본에 영향을 주지 않는 물리 검증 개체
            try // 각 경로와 실제 도착을 검증한 뒤 현장 개체 정리
            {
                Physics.SyncTransforms(); // 조립된 실제 시험 좌표의 물리 반영
                Component trail = instance.GetComponent("FlightStoryChapterOneTrial"); // 1장 프리팹의 실제 구성
                Assert.That(trail, Is.Not.Null); // 현장 목표와 무리 이탈의 담당자 확인
                var type = trail.GetType(); // 시험 프리팹에 저장된 실제 구성 자료형
                var members = (Transform[])type.GetField("flock", Fields).GetValue(trail); // 사용자 승인 세 개체의 실제 모델
                var exits = (Transform[])type.GetField("flockExit", Fields).GetValue(trail); // 각 개체에 부여된 우회 출구
                var start = (Transform)type.GetField("shipStart", Fields).GetValue(trail); // 실제 주민 수송선 출발 위치
                var end = (Transform)type.GetField("shipEnd", Fields).GetValue(trail); // 실제 주민 수송선 도착 위치
                Assert.That(Vector3.Distance(start.position, end.position), Is.EqualTo(24f).Within(.01f)); // 시트의 주민 항로 실제 길이
                Assert.That(members.Length, Is.EqualTo(3)); // 정확히 기존 소형 마물 모델 3개
                Assert.That(members.Distinct().Count(), Is.EqualTo(3)); // 중복 참조로 전원이 되는 상태 차단
                Assert.That(members.All(actor => actor.GetComponentInChildren<Collider>(true) == null && actor.GetComponentsInChildren<MonoBehaviour>(true).Length == 0), Is.True); // 비공격 무리의 충돌·자동조준·보상 참여 차단
                AssertOpenPath(start.position, end.position, 3f, "수송선 항로"); // 실제 지형과 선체 사이의 여유 확인
                MethodInfo allArrived = type.GetMethod("AllFlockArrived", Fields); // 실제 정산을 잠그는 전원 도착 판정
                Assert.That(allArrived.Invoke(trail, null), Is.False); // 초기 경로에서 완료할 수 없는 상태
                for (int index = 0; index < members.Length; index++) // 원문에 따라 마지막 개체까지 각각 확인
                {
                    AssertOpenPath(members[index].position, exits[index].position, .65f, members[index].name); // 각 개체가 실제 지형에서 빠져나갈 수 있는 경로
                    members[index].position = exits[index].position; // 해당 개체만 실제 도착 부피로 이동
                    Assert.That(allArrived.Invoke(trail, null), Is.EqualTo(index == members.Length - 1), members[index].name); // 마지막 개체의 도착 이전까지 완료 제한
                }
                members[2] = null; // 마지막 참조가 사라진 상황의 실제 입력
                Assert.That(allArrived.Invoke(trail, null), Is.False); // 누락된 개체가 있으면 정산 대기
            }
            finally // PlayMode 시험 개체 정리
            {
                UnityEngine.Object.Destroy(instance); // 원본은 유지하고 복사본만 제거
            }
        }

        internal static IEnumerator PlayUnlockedChapterAndSettle(object store, int initialGold) // 실제 프롤로그 완료 뒤 이어지는 1장 정산
        {
            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 출격 결과 뒤 정상 편성 메뉴
            yield return null; // 준비 UI의 실제 버튼 생성
            Transform briefing = GameObject.Find("SortieBriefing").transform; // 실제 출격 준비 화면
            briefing.Find("Ready/OpenStory").GetComponent<Button>().onClick.Invoke(); // 본편 임무 목록 진입
            briefing.Find("StoryMissionMenu/Mission2").GetComponent<Button>().onClick.Invoke(); // 프롤로그 완료로 해금된 1장
            Button launch = briefing.Find("StoryMissionMenu/Launch").GetComponent<Button>(); // 실제 1장 임무 시작 버튼
            Assert.That(launch.interactable, Is.True, "완료한 프롤로그로 해금된 1장"); // 새 임무의 저장과 제작 상태 확인
            launch.onClick.Invoke(); // 정상 출격의 씬 이동
            yield return Until(() => Director() != null && (bool)Value(Director(), "Ready"), "1장 실제 출격"); // 임무 진행기가 실제 씬에서 로드될 때까지 대기
            yield return null; // 1장 첫 확인 구간 초기화
            Component director = Director(); // 1장 출격의 실제 진행기
            Assert.That(Scene(director), Is.EqualTo("C01-S01")); // 카탈로그의 최초 항로 관측
            var pilot = UnityEngine.Object.FindFirstObjectByType(GameType("FlightPilotVitals")) as Component; // 실제 조종사 위치
            ((Behaviour)pilot.GetComponent("FirstFlightController")).enabled = false; // 시험이 선택한 현장 접근 위치 유지
            var trail = UnityEngine.Object.FindFirstObjectByType(GameType("FlightStoryChapterOneTrial")) as Component; // 실제 장면 목표와 물리 이탈의 제어기
            Type type = trail.GetType(); // 실제 프리팹의 구성 자료형
            MethodInfo confirm = type.GetMethod("ConfirmCheckpoint", Fields); // 게임 F 입력이 호출하는 동일 확인 경로
            FieldInfo step = type.GetField("step", Fields); // 원문 장면의 실제 작업 순번
            FieldInfo slowed = type.GetField("flockSlowed", Fields); // 실제 무리 이동의 지난 관측 여부
            yield return new WaitForSeconds(2f); // 관측소까지 즉시 이동하지 않은 상황
            Assert.That(slowed.GetValue(trail), Is.False); // 보지 않은 이동으로 실제 감속 근거가 생기지 않음
            foreach (string queue in new[] { "survey", "preparation" }) // 안전 관측과 예비 항로를 순서대로 확인
            {
                foreach (object point in (Array)type.GetField(queue, Fields).GetValue(trail)) // 실제 지도·무리·운송업자 확인 위치
                {
                    if ((bool)point.GetType().GetField("needsFlockObservation").GetValue(point)) // 무리의 실제 감속을 읽는 관측 지점
                    {
                        pilot.transform.position = ((Transform)point.GetType().GetField("focus").GetValue(point)).position; // 관측 대상으로 접근
                        yield return Until(() => (bool)slowed.GetValue(trail), "소형 무리의 실제 감속"); // 현장에 있는 동안 무리가 실제 속도를 변경
                    }
                    ConfirmPoint(point); // 실제 위치에서 발생한 해당 F 확인
                }
                yield return RequestAdvance(director); // 현재 지점 모두를 확인한 뒤 다음 원문
            }
            Assert.That(Scene(director), Is.EqualTo("C01-S03")); // 안전 관측과 예비 항로 확인 후 실제 조우
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 공격 개체 식별 전에는 전투 참여 없음
            ConfirmPoint(type.GetField("engagement", Fields).GetValue(trail)); // 공격 개체 접근과 실제 조우 확인
            MethodInfo recordPreview = type.GetMethod("RecordPreview", Fields); // 첫 실제 공격 방향 확인의 동일 입력 경로
            FieldInfo observed = type.GetField("observed", Fields); // 현재 출격의 사격 방향 확인 상태
            recordPreview.Invoke(trail, new object[] { director, true }); // 실제 예고가 없는 시점의 확인 요청
            Assert.That(observed.GetValue(trail), Is.False); // 접근 위치만으로 사격 방향 확인 방지
            Component boss = null; // 주민 항로를 향하는 단일 공격 개체
            yield return Until(() => (boss = Enemies("B-RAY").SingleOrDefault()) != null, "중갑 비늘가오리 단일 출현"); // 지정 좌표의 유한 배치 확인
            string id = (string)Value(store, "PendingId"); // 실제 조우에서 발급한 새 출격 ID
            Assert.That(id, Is.Not.Null.And.Not.Empty); // 단일 교전의 자격 확인
            yield return Until(() => (bool)Value(boss, "HasAttackPreview"), "공격 개체의 실제 사격 방향"); // 현재 개체의 첫 실제 공격 예고 대기
            recordPreview.Invoke(trail, new object[] { director, true }); // 같은 조종사 위치에서 실제 사격 방향 확인
            Assert.That(observed.GetValue(trail), Is.True); // 적의 실제 예고를 통해서만 증거 확정
            Hit(boss, 10000); // 실제 저지 단계에서 경계를 넘기지 않는 시험 피해
            Assert.That(Value(boss, "GaugeHealth"), Is.EqualTo(300)); // 중갑 비늘가오리의 첫 저지 경계
            yield return new WaitForSeconds(1f); // 실제 단계 전환 시간
            Hit(boss, 10000); // 식별한 공격 개체만 비살상 저지
            Assert.That(Value(boss, "GaugeHealth"), Is.EqualTo(0)); // 사망 없는 저지 종료
            yield return RequestAdvance(director); // 수송선과 무리 도착 전 조기 진행 시도
            Assert.That(Value(store, "PendingId"), Is.EqualTo(id)); // 공격 개체의 저지만으로 정산 차단
            yield return Until(() => Value(trail, "CurrentTask") == null, "비공격 무리 전원 이탈과 수송선 24wu 통과"); // 안전 5초와 실제 운항 확인
            yield return RequestAdvance(director); // 같은 출격의 1장 완료 정산 요청
            Assert.That(Value(director, "Finished"), Is.True); // C01-S03에서 끝난 실제 임무
            Assert.That(Value(Value(director, "Attempt"), "EliteCount"), Is.EqualTo(1)); // 공격 개체만 지정 정예 해결 1회
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 동일 출격의 정산 영수증으로 확정
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedMissions"), "M-1-1"); // 실제 정산에 함께 기록된 1장 첫 임무
            Assert.That((int)Value(store, "Gold"), Is.GreaterThan(initialGold)); // 이 출격의 실제 성공 보상

            void ConfirmPoint(object point) // 기존 현장의 실제 거리와 확인 입력 사용
            {
                var focus = (Transform)point.GetType().GetField("focus").GetValue(point); // 현재 확인할 실제 표지
                int before = (int)step.GetValue(trail); // 현재 장면의 진행 순서
                pilot.transform.position = focus.position; // 현재 확인 반경으로 시험 비행체 이동
                confirm.Invoke(trail, new[] { point, (object)true }); // F 입력이 쓰는 동일 메서드 호출
                Assert.That(step.GetValue(trail), Is.EqualTo(before + 1), focus.name); // 실제 근거가 정확히 한 단계 완료되는지 확인
            }
        }

        private static void AssertOpenPath(Vector3 from, Vector3 to, float radius, string route) // 실제 씬의 연속 항로에서 지형과 간섭 확인
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(from, to) * 2f); // 0.5wu 이하 간격의 실제 지형 표본
            for (int index = 0; index <= steps; index++) // 출발과 도착 지점을 모두 포함
            {
                Vector3 sample = Vector3.Lerp(from, to, (float)index / steps); // 현재 경로의 실제 공간 좌표
                Assert.That(Physics.CheckSphere(sample, radius, 1 << 8, QueryTriggerInteraction.Ignore), Is.False, $"{route} {sample}"); // 현재 경로를 실제로 막는 지형 없음
            }
        }
    }
}
