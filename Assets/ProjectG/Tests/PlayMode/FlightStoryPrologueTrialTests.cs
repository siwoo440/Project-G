using System; // 실제 게임 어셈블리 타입 조회
using System.Linq; // 배치한 인물과 증거 확인
using System.Reflection; // Unity 실행 어셈블리에서 안전하게 작업 조회
using NUnit.Framework; // 프롤로그 연결 상태 검증
using UnityEngine; // 실제 Unity 리소스 로드

namespace ProjectG.Tests // 프롤로그 시험 배치 검증
{
    public sealed class FlightStoryPrologueTrialTests // 원문 장면과 실제 프리팹 연결 확인
    {
        [Test] // 실제 배치가 발행하는 장면 증거의 구조 검증
        public void TrialPrefabBindsTheFirstThreeScenesAndKeepsLaterScenesLocked() // 프롤로그 관측·접근·인계의 제작 경계
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-P-1"); // 실제 출격 메뉴가 읽는 위치
            Assert.That(prefab, Is.Not.Null, "프롤로그 시험 배치 리소스"); // 작성한 시험 프리팹 확인
            Component binding = prefab.GetComponent("FlightStoryStageBinding"); // 실제 스토리 씬의 연결
            Assert.That(binding, Is.Not.Null); // 프롤로그 출격 설정 확인
            string[] names = { "리안", "보호자", "아이", "부상한 창고 관리인", "구조대원", "선내 인수 담당자" }; // 원문에서 확인된 이름과 역할
            Transform[] actors = prefab.GetComponentsInChildren<Transform>(true); // 실제 제작한 전체 현장 객체
            foreach (string name in names) // 기획에서 확인한 각 인물
            {
                Assert.That(actors.Count(actor => actor.name == name), Is.EqualTo(1), name); // 이름마다 정확히 하나의 인물 배치
            }
            Type type = binding.GetType(); // 런타임 컴포넌트의 장면 조회
            for (int index = 1; index <= 3; index++) // 89일차에 배치할 장면 숫자
            {
                object scene = type.GetMethod("Scene").Invoke(binding, new object[] { $"P-S{index:00}" }); // 현재 장면의 실제 연결
                var producers = (MonoBehaviour[])scene.GetType().GetField("evidenceProducers").GetValue(scene); // 물리 관측을 발행할 컴포넌트
                Assert.That(producers.Length, Is.GreaterThan(0)); // 비어 있지 않은 원문 목표
                Assert.That(producers.All(producer => producer != null), Is.True, $"P-S{index:00}의 실제 생산자"); // 해당 장면의 전체 증거 생산자
            }
            Assert.That(type.GetField("spatialSafetyReviewed").GetValue(binding), Is.False); // 후속 장면과 안전 검수가 완료될 때까지 출격 제한
        }

        [Test] // 구조선 접근과 각 주민 구조 수치의 실제 프리팹 확인
        public void TrialUsesTheAuthoredShipAndIndividualRescueDistances() // 24wu 접근과 12wu 인계의 원문 수치
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-P-1"); // 출격 메뉴가 사용하는 실제 프리팹
            Assert.That(prefab, Is.Not.Null, "프롤로그 시험 배치 리소스"); // 실제 에셋 존재 확인
            Transform[] actors = prefab.GetComponentsInChildren<Transform>(true); // 배와 주민의 기존 배치
            Transform Find(string name) => actors.Single(actor => actor.name == name); // 명시한 이름의 단일 배치 조회
            Transform dock = Find("구조선 접근 지점"); // 지역 원점에서 접근할 갑판 중심
            Transform boat = Find("구조선"); // 이동 전 실제 선체
            Assert.That(Vector3.Distance(Find("구조선 대기 지점").position, dock.position), Is.EqualTo(24f).Within(.01f)); // 구조선의 원문 접근 거리
            foreach (string[] route in new[] { new[] { "창고 아동 대기 지점", "아동 인계 지점" }, new[] { "창고 관리인 대기 지점", "관리인 인계 지점" } }) // 두 주민만의 별도 경로
            {
                Transform landing = Find(route[1]); // 이동하는 선체에 고정한 인계 위치
                Vector3 afterApproach = landing.position + dock.position - boat.position; // 24wu 접근 후 실제 갑판 좌표
                Assert.That(landing.parent, Is.EqualTo(boat)); // 선체를 따라가는 인계 위치
                Assert.That(Vector3.Distance(afterApproach, Find(route[0]).position), Is.EqualTo(12f).Within(.01f), route[0]); // 각 주민의 실제 이동 거리
            }
        }

        [Test] // 실제 구조 코드의 거리 확인과 중단된 시간 처리
        public void TrialMovesAtThreeAndRestartsAnInterruptedIndividualHold() // 주민 이동과 개별 인계를 같은 현장에서 확인
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-P-1"); // 실제 프롤로그 시험 프리팹
            Assert.That(prefab, Is.Not.Null, "프롤로그 시험 배치 리소스"); // 실제 에셋 존재 확인
            GameObject root = UnityEngine.Object.Instantiate(prefab); // 원본 자산을 유지하는 시험 인스턴스
            try // 시험 뒤 복사본 정리
            {
                Component trial = root.GetComponent("FlightStoryPrologueTrial"); // 실제 구조 로직의 컴포넌트
                const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic; // 비공개 직렬화 작업 조회 옵션
                Type type = trial.GetType(); // 실제 실행 컴포넌트의 자료형
                var handoff = (Array)type.GetField("handoff", fields).GetValue(trial); // 제작 도구가 설정한 주민 인계 계획
                object stage = handoff.GetValue(2); // 아이가 처음 갑판으로 이동하는 실제 작업
                Type stepType = stage.GetType(); // 인계 조건과 이동 지점의 자료형
                var person = (Transform)stepType.GetField("person").GetValue(stage); // 장면의 실제 아이 위치
                var target = (Transform)stepType.GetField("destination").GetValue(stage); // 구조선의 실제 인계 위치
                target.parent.position = root.GetComponentsInChildren<Transform>(true).Single(item => item.name == "구조선 접근 지점").position; // 구조선 접근을 완료한 위치의 시험 설정
                var point = person.position; // 창고에서 구조를 기다리는 원래 위치
                MethodInfo advance = type.GetMethod("Advance", fields); // 게임 프레임에서 실행하는 동일 작업
                void Tick(Vector3 observer, bool pressed, float seconds) => advance.Invoke(trial, new object[] { stage, observer, pressed, seconds }); // 실제 거리·시간·현장 입력 전달
                Tick(point + Vector3.right * 5f, true, 1f); // 상호작용 범위 바깥의 확인 입력
                Assert.That(person.position, Is.EqualTo(point)); // 멀리서 요청해도 주민 이동 유지
                Tick(point, true, 1f); // 현장에 도착한 구조 입력
                Assert.That(Vector3.Distance(person.position, point), Is.EqualTo(3f).Within(.01f)); // 주민 이동 속도 검증
                Tick(person.position, false, 3f); // 실제 나머지 인계 경로 이동
                Assert.That(person.position, Is.EqualTo(target.position)); // 선체의 개인 인수 위치에 실제 도착
                Tick(person.position, false, 2.5f); // 예정된 4초에 못 미친 인계 시간
                Tick(person.position + Vector3.right * 5f, false, 1f); // 현장을 벗어나 개별 인계 중단
                Tick(person.position, true, 2.5f); // 현장 복구 후 인계 다시 시작
                Assert.That(type.GetField("step", fields).GetValue(trial), Is.EqualTo(0)); // 이전 시간 합산에 의한 오완료 차단
                Tick(person.position, false, 1.5f); // 연속 4초 충족
                Assert.That(type.GetField("step", fields).GetValue(trial), Is.EqualTo(1)); // 해당 사람의 인계만 완료
            }
            finally // 독립된 Unity 자산 검증 종료
            {
                UnityEngine.Object.DestroyImmediate(root); // PlayMode 시험 인스턴스 정리
            }
        }
    }
}
