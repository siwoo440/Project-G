using System; // 원문 체크포인트와 현재 시험 배열
using System.Collections; // 실제 Unity 씬과 프레임 대기
using System.Linq; // 웨이브의 새 접근 개체 검색
using System.Reflection; // 실제 F 조작의 동일 실행 진입점
using NUnit.Framework; // 제3장 보급선 시험 결과 판정
using UnityEngine; // 실제 스토리 바인딩 조회
using UnityEngine.SceneManagement; // 정상 출격 준비 씬
using UnityEngine.UI; // 정상 사용자 메뉴의 출격 버튼
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // Unity 게임의 실행 자료형 조회

namespace ProjectG.Tests // 비상 보급 플레이 검증
{
    public sealed class FlightStoryChapterThreeConvoyPlayTests // 보급과 구조선의 독립 보호 확인
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic; // 실제 시험 진행기의 위치·웨이브 상태

        [Test] // 정상 출격에 필요한 실제 프리팹 조회
        public void ConvoyBindsBothShipsAndTheApprovedBoardingRoster() // 두 선박과 승선 대상의 실제 연결
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-3-1"); // 정상 출격의 보급 호위 구간
            Assert.That(prefab, Is.Not.Null); // 실제 보급선 출격 프리팹
            Assert.That(prefab.GetComponentsInChildren(GameType("FlightStoryProtectedBody"), true), Has.Length.EqualTo(2)); // 별도 피해를 받는 보급선과 구조선
            Assert.That(prefab.GetComponentsInChildren(GameType("FlightStoryRosterMember"), true), Has.Length.EqualTo(2)); // 사용자 승인 환자와 보호자
        }

        [TestCase(144)] // 높은 프레임률에 따른 출력 손실 회귀 검증
        [TestCase(240)] // 더 짧은 공급 프레임의 실측 경계
        public void MeasuredOutputQualifiesWithinTenSecondsAtHighFrameRates(int framesPerSecond) // 정상 출력에서 지연 없는 연속 유지
        {
            var instance = new GameObject("ConvoyPowerAudit"); // 저장과 사용자 파일을 사용하지 않는 출력 시험
            try // 실제 출력 실행기의 시험 수명 관리
            {
                Component convoy = instance.AddComponent(GameType("FlightStoryChapterThreeConvoy")); // 출격이 사용하는 같은 연료와 출력 판정
                FieldInfo reserve = convoy.GetType().GetField("reserve", Fields); // 실제 관리실 연료 탱크의 현재 상태
                reserve.SetValue(convoy, 24d); // 정상 승인 전 전달받은 충분한 연료
                MethodInfo supplyPower = convoy.GetType().GetMethod("SupplyPower", Fields); // 전투 중 호출하는 같은 공급 처리
                var interval = new object[] { 1f / framesPerSecond }; // 각 프레임의 실제 경과 시간
                for (int frame = 0; frame < 10 * framesPerSecond + 1; frame++) // 양수인 실제 10초 표본
                {
                    supplyPower.Invoke(convoy, interval); // 정상 장비 가동 및 현재 연료 차감
                }
                Assert.That(Value(convoy, "OutputSeconds"), Is.EqualTo(10f)); // 높은 프레임률에서도 지정 시간에 완료
                reserve.SetValue(convoy, 0d); // 확인 도중 실제 공급 자원 소진
                supplyPower.Invoke(convoy, interval); // 다음 시점의 측정값 적용
                Assert.That(Value(convoy, "OutputSeconds"), Is.EqualTo(0f)); // 기준 이하 출력 이후 연속 관측 초기화
            }
            finally // 이 시험에서 만든 출력 객체만 정리
            {
                UnityEngine.Object.DestroyImmediate(instance); // 별도 현장 씬 오브젝트 제거
            }
        }

        internal static IEnumerator PlayAndSettle(object store, Func<object> reload) // 제2장 완료부터 제3장 보급 호위까지 실제 출격 검증
        {
            yield return Launch(6); // 정상 준비에서 첫 제3장 출격
            Component director = Director(); // 현재 실제 스토리 진행기
            Component convoy = Find("FlightStoryChapterThreeConvoy"); // 두 선박을 제어하는 실제 현장
            Transform pilot = Pilot(); // 실제 확인 위치에 접근할 조종사
            int gold = (int)Value(store, "Gold"); // 사전 조사 동안 유지할 보유 재화
            var preparations = (Array)Private(convoy, "briefing"); // 세 안전 장면의 실제 확인 위치
            for (int index = 0; index < preparations.Length; index++) // 미리 플레이하는 세 안전 장면
            {
                object route = preparations.GetValue(index); // 해당 장면의 확인 묶음
                Array points = (Array)Value(route, "points"); // 원문 및 실제 위치 기준의 F 확인
                for (int step = 0; step < points.Length; step++) // 사전 관측을 실제 순서대로 실행
                {
                    object point = points.GetValue(step); // 현재 실제 관측 위치
                    pilot.position = ((Transform)Value(point, "focus")).position; // 현재 증거 지점에 실제 접근
                    if (index == 1 && step == 2) // 보정 계측기 확인 뒤 실제 소비 표본 경과
                    {
                        yield return Until(() => (float)Value(convoy, "MeasuredRate") > 0f, "시험 설비의 실제 1초 소비량"); // 현장 측정 완료 전 계산표 확인 금지
                    }
                    Invoke(convoy, "AdvanceBriefing", route, index, true); // 실제 F 입력이 사용하는 같은 처리
                }
                Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 비전투 사전 협의에 교전 기록 없음
                Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 사전 확인의 재화 지급 금지
                yield return RequestAdvance(director); // 다음 실제 장면 저장과 입장
            }
            Assert.That(Scene(director), Is.EqualTo("C03-S04")); // 출격 준비 뒤 실제 보급 전투 진입
            Assert.That((float)Value(convoy, "MeasuredRate"), Is.GreaterThan(0f)); // 동력 설비에서 얻은 실제 양수 소비 표본
            float allocated = (float)Value(convoy, "AllocatedReserve"); // 출발 전에 봉인한 실제 유지 연료
            Assert.That(allocated, Is.GreaterThan(0f)); // 출항 전에 양수로 확정된 유지량과 여유분
            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 실제 교전 전 안전 체크포인트에서 출격 닫기
            store = reload(); // 실제 저장 파일을 다시 열어 출발 계획 복원
            yield return Launch(6); // 통상 출격 메뉴에서 보급 호위 같은 임무 재개
            director = Director(); // 안전 저장에서 재개한 실제 진행기
            convoy = Find("FlightStoryChapterThreeConvoy"); // 봉인 계획을 복원한 새로운 보급 현장
            pilot = Pilot(); // 다시 출격한 실제 조종사
            Assert.That(Scene(director), Is.EqualTo("C03-S04")); // 사전 협의를 반복하지 않는 저장 경계
            Assert.That(Value(convoy, "AllocatedReserve"), Is.EqualTo(allocated).Within(.001f)); // 같은 보정 소비량에서 복구한 봉인량
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 재개했다고 새로 발급하지 않는 전투 참여 ID
            var supply = (Component)Private(convoy, "supply"); // 상태를 독립적으로 확인할 보급선
            var rescue = (Component)Private(convoy, "rescue"); // 같은 출격의 별도 구조선
            var waypoints = (Transform[])Private(convoy, "route"); // 원문의 80wu 항로
            float length = 0f; // 실제 연결한 선박 항로 길이
            Physics.SyncTransforms(); // 실제 씬의 지형과 선박 위치 반영
            for (int index = 1; index < waypoints.Length; index++) // 하늘섬 씬의 전체 북쪽 항로 검사
            {
                length += Vector3.Distance(waypoints[index - 1].position, waypoints[index].position); // 현재 실제 항로 구간 길이 합계
                Assert.That(Physics.CheckCapsule(waypoints[index - 1].position, waypoints[index].position, 2f, 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 보급선의 실제 비행 여유
            }
            Assert.That(length, Is.EqualTo(80f)); // 북쪽 우회 왕복의 편도 지정 길이
            MethodInfo protection = director.GetType().GetMethod("Protection"); // 실제 출격의 보호 예산 조회
            object supplyBudget = protection.Invoke(director, new[] { Value(supply, "TargetId") }); // 보급선 보호 내구
            object rescueBudget = protection.Invoke(director, new[] { Value(rescue, "TargetId") }); // 구조선 보호 내구
            Assert.That(Value(supplyBudget, "Durability"), Is.EqualTo(240d)); // 보급선 초기 내구
            Assert.That(Value(rescueBudget, "Durability"), Is.EqualTo(240d)); // 구조선 초기 내구
            Assert.That(ReferenceEquals(supplyBudget, rescueBudget), Is.False); // 두 선박의 내구 상태 분리
            Assert.That(Value(convoy, "RescueProtectionActive"), Is.False); // 보급 전 구조선의 외곽 대기
            Signal(convoy, director, pilot, "launch"); // 현재 시도의 최초 실제 호위 교신
            for (int wave = 1; wave <= 3; wave++) // 가시꼬리 제비의 세 유한 배치
            {
                int expected = wave; // 각각의 실제 웨이브 번호
                Component[] enemies = Array.Empty<Component>(); // 이번 조우의 실제 접근 개체
                yield return Until(() => (int)Value(director, "WaveCount") == expected && (enemies = Enemies("E-SWALLOW").Where(e => (bool)Value(e, "CanThreaten")).ToArray()).Length == 2, $"보급 호위 웨이브 {wave}"); // 지정 배치가 모두 출현했는지 확인
                Assert.That(Value(store, "PendingId"), Is.Not.Null.And.Not.Empty); // 실제 교전 이후 발급된 출격 ID
                Assert.That(Value(convoy, "RescueProtectionActive"), Is.False); // 구조선의 조기 접근 차단
                Assert.That(enemies.All(enemy => (bool)Value(enemy, "UseSpatialAim")), Is.True); // 실제 갑판 높이까지 도달할 수 있는 가시탄 방향
                if (wave < 3) // 마지막 지정 배치는 처치 없이 실제 이탈
                {
                    yield return new WaitForSeconds(3.1f); // 실제 출현 보호와 접근 경과
                    foreach (Component enemy in enemies) // 공격하는 두 개체만 정리
                    {
                        Hit(enemy, 10000); // 실제 공격이 사용하는 동일 피해 진입점
                    }
                }
                if (wave == 1) // 첫 40wu 위치에서만 북쪽 우회 허용
                {
                    yield return Until(() => supply.transform.position == waypoints[1].position, "보급선 첫 40wu 도착"); // 실제 보급선 이동과 변경 위치 도착
                    Signal(convoy, director, pilot, "north"); // 기울어진 접안대를 피하는 승인
                }
            }
            Vector3 approachOrigin = waypoints[0].position; // 정산을 기다리는 시험 조종사의 실제 이동 기준
            for (int frame = 0; frame < 850 && !(bool)Value(convoy, "ThreatsCleared"); frame++) // 남은 공격의 30초 대기와 2초 안전 이탈
            {
                Assert.That(Value(director, "Failed"), Is.False, "외곽 이탈을 지켜보는 호위 출격 생존"); // 공격이 남아 있는 실제 시도 유지
                float phase = frame * .08f; // 가시탄의 고정 조준을 피해 이동하는 시점
                pilot.position = approachOrigin + new Vector3(17f * Mathf.Sin(phase), 18f, -2f + 8f * Mathf.Cos(phase)); // 선박 항로와 다른 위치에서 유지하는 회피 입력
                yield return null; // 실제 조준, 발사와 이탈 이동
            }
            Assert.That(Value(convoy, "ThreatsCleared"), Is.True, $"마지막 배치 실제 이탈과 접안. 남은 개체 {Value(director, "ActiveCount")}, 보급선 위치 {supply.transform.position}"); // 물리 호위 진행의 실제 결과
            Assert.That(supply.transform.position, Is.EqualTo(waypoints[3].position)); // 북쪽 지정 부두의 실제 접안
            Assert.That(Value(Value(director, "Attempt"), "NormalCount"), Is.EqualTo(4)); // 두 생존 이탈 개체의 처치 보상 제외
            Signal(convoy, director, pilot, "unload"); // 실제 하역 위치의 담당자 확인
            yield return Until(() => (float)Value(convoy, "UnloadSeconds") >= 12f, "실제 12초 하역"); // 설정 시간만큼 실제로 누적되는 작업
            Assert.That(Value(convoy, "OutputSeconds"), Is.EqualTo(0f)); // 실제 인수 전 출력 자격 금지
            yield return RequestAdvance(director); // 하역만 끝난 상태에서 조기 정산 시도
            Assert.That(Value(director, "Finished"), Is.False); // 출력·의료 구조·귀환 전 성공 금지
            Signal(convoy, director, pilot, "transfer"); // 관리실 인수와 실제 연료 공급
            yield return Until(() => (bool)Value(convoy, "RescueProtectionActive"), "출력 10초 유지 뒤 구조선 진입"); // 별도 보호 대상이 실제로 활성화되는 경계
            Assert.That(Value(convoy, "OutputSeconds"), Is.EqualTo(10f)); // 방해 없이 유지한 실제 출력 시간
            Assert.That((float)Value(convoy, "DeliveredReserve"), Is.GreaterThan(0f)); // 측정 소비량을 바탕으로 제공한 유지량과 여유분
            Assert.That(Value(convoy, "DeliveredReserve"), Is.EqualTo(allocated).Within(.001f)); // 출발 때 봉인한 실제 연료 전량 인수
            yield return Until(() => rescue.transform.position == waypoints[3].position, "구조선의 실제 북쪽 접안"); // 보급선과 다른 구조선의 실제 접근
            Signal(convoy, director, pilot, "board"); // 의료 명단의 실제 동승 승인
            yield return Until(() => rescue.transform.position == waypoints[0].position, "두 인원이 탄 구조선의 실제 80wu 귀환"); // 실제 동일 항로의 역방향 운항
            Assert.That(Value(Value(director, "Manifest"), "UnconfirmedCount"), Is.EqualTo(2)); // 실제 인계 전에는 명단 도착 미확정
            Signal(convoy, director, pilot, "handoff"); // 두 명의 실제 귀환 인계
            yield return RequestAdvance(director); // 양측의 실제 운항과 인수 뒤 정산 요청
            Assert.That(Value(director, "Finished"), Is.True); // 보급과 구조가 모두 끝난 실제 성공
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 한 출격의 안전한 정산 완료
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedMissions"), "M-3-1"); // 제3장 두 번째 출격을 여는 영구 기록
        }

        internal static IEnumerator Launch(int mission) // 기본 출격 메뉴에서 요청한 스토리 임무 실행
        {
            if (SceneManager.GetActiveScene().name != "FlightSortieBriefing") // 기존 결과·비행 장면에서 준비로 복귀
            {
                yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 사용자와 같은 실제 출격 씬 이동
            }
            yield return null; // 메뉴 초기화 프레임
            Transform briefing = GameObject.Find("SortieBriefing").transform; // 실제 편성 화면
            briefing.Find("Ready/OpenStory").GetComponent<Button>().onClick.Invoke(); // 스토리 임무 열기
            Transform menu = briefing.Find("StoryMissionMenu"); // 실제 본편 임무와 페이지 표시
            int selected = mission - 1; // 차례 번호에서 첫 번째 임무 기준으로 변환
            const int pageSize = 6; // 메뉴가 한 페이지에 제공하는 슬롯 수
            for (int page = 0; page < selected / pageSize; page++) // 첫 페이지 이후에 배치된 임무 접근
            {
                menu.Find("NextPage").GetComponent<Button>().onClick.Invoke(); // 사용자가 누르는 실제 다음 페이지
            }
            menu.Find($"Mission{selected % pageSize + 1}").GetComponent<Button>().onClick.Invoke(); // 해당 페이지의 실제 임무 슬롯
            Button launch = menu.Find("Launch").GetComponent<Button>(); // 임무 목록의 실제 출격 버튼
            Assert.That(launch.interactable, Is.True); // 선행 완료와 실제 Prefab 검증에 따른 입장 조건
            launch.onClick.Invoke(); // 실제 메뉴 진입 처리
            yield return Until(() => Director() != null && (bool)Value(Director(), "Ready"), "제3장 실제 출격"); // 실전 씬에서 바인딩 준비 대기
            yield return null; // 현재 현장의 위치 초기화
        }

        private static void Signal(Component convoy, Component director, Transform pilot, string point) // 실제 F 위치와 현재 출격 확인
        {
            pilot.position = ((Transform)Private(convoy, point)).position; // 해당 작업 표지에 실제 접근
            Invoke(convoy, "AdvanceConvoy", director, true, 0f); // 사용자의 F 입력과 동일한 근거 처리
        }

        internal static Component Find(string name) => (Component)UnityEngine.Object.FindFirstObjectByType(GameType(name)); // 실제 출격의 게임 컴포넌트 조회

        internal static Transform Pilot() // 이동 대신 직접 지정할 실제 시험 조종사 좌표
        {
            Component pilot = Find("FlightPilotVitals"); // 현재의 실제 조종사 생존체
            ((Behaviour)pilot.GetComponent("FirstFlightController")).enabled = false; // 목표 위치가 테스트 입력으로 유지되는 시뮬레이션
            return pilot.transform; // 실제 위치 기반 확인을 사용하는 비행체
        }

        internal static object Private(object target, string field) => target.GetType().GetField(field, Fields).GetValue(target); // 실제 런타임과 직렬화된 필드
        internal static void Invoke(object target, string method, params object[] arguments) => target.GetType().GetMethod(method, Fields).Invoke(target, arguments); // 정상 입력이 호출하는 같은 코드 경로
    }
}
