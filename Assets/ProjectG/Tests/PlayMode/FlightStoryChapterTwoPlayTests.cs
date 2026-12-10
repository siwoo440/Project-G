using System; // 저장 재개와 실행 자료형
using System.Collections; // 정상 Unity 씬 전환과 대기
using System.Linq; // 각 배치의 실제 대상 조회
using System.Reflection; // 실제 조작과 같은 현장 처리 호출
using NUnit.Framework; // 제2장 출격 자료 검증
using UnityEngine; // 실제 Unity 리소스 조회
using UnityEngine.SceneManagement; // 실제 출격 준비 씬
using UnityEngine.UI; // 플레이어가 누르는 출격 버튼
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // 앞선 스토리 구간의 공용 플레이 검증

namespace ProjectG.Tests // 제2장 플레이 검증 영역
{
    public sealed class FlightStoryChapterTwoPlayTests // 비전투 진입과 분리 대피의 회귀 검증
    {
        [Test] // 정상 출격 메뉴와 같은 리소스 조회
        public void ChapterTwoEntryHasAnAuthoredNoncombatRoute() // 카르덴 조우 전 안전 진입 에셋
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/M-2-1"); // 시트의 비전투 임무 바인딩
            Assert.That(prefab, Is.Not.Null); // 실제 메뉴에서 사용할 제2장 첫 구간
            Assert.That(prefab.GetComponent("FlightStoryChapterTwoEntry"), Is.Not.Null); // 물리 위치와 경계를 판정하는 실행기
        }

        [Test] // 사용자 승인 구조 명단과 실제 카르덴 임무 확인
        public void ChapterTwoBattleHasTwoSeparateEvacuationGroups() // 양측 물리 배치와 최종 명단 연결
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-2-2"); // 카르덴 저지에서 항구 기록까지의 실제 프리팹
            Assert.That(prefab, Is.Not.Null); // 정상 임무 메뉴가 읽을 출격 자료
            Assert.That(prefab.GetComponentsInChildren(GameType("FlightStoryRosterMember"), true), Has.Length.EqualTo(4)); // 사용자 승인 주민 2명과 마물 2마리
            Assert.That(prefab.GetComponentsInChildren(GameType("FlightStoryArrivalGate"), true), Has.Length.EqualTo(2)); // 두 무리의 분리된 안전 지점
        }

        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic; // 실제 필드 확인과 입력 진입점

        internal static IEnumerator PlayUnlockedAndSettle(object store, Func<object> reload) // 제1장 완료 파일에서 시작하는 제2장 전체 검증
        {
            int gold = (int)Value(store, "Gold"); // 비전투 탐사 전 보유 재화
            yield return Launch(4); // 앞 장의 저장으로 열린 제2장 진입
            Component director = Director(); // 실제 비전투 임무 진행기
            Component entry = Find("FlightStoryChapterTwoEntry"); // 물리적 안전 관측 실행기
            Transform pilot = Pilot(); // 실제 비행체의 시험 입력 위치
            yield return RequestAdvance(director); // 확인 없이 완료하려는 시도
            Assert.That(Value(director, "Finished"), Is.False); // 실제 위치와 무관한 진행 차단
            Assert.That(UnityEngine.Object.FindObjectsByType(GameType("FlightSpellBolt"), FindObjectsSortMode.None), Is.Empty); // 임시 영역의 자동 사격 금지
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 비전투에서 참여 기록을 만들지 않는 상태
            Array checkpoints = (Array)Private(entry, "checkpoints"); // 순서대로 확인할 원문의 실제 위치
            foreach (object point in checkpoints) // 두 주민 위치, 각 경로와 안전 지점 확인
            {
                pilot.position = (Vector3)Value(Value(point, "focus"), "position"); // 현재 관측 위치의 실제 거리 조건
                Physics.SyncTransforms(); // 현재 비행체와 배치의 실제 물리 위치 반영
                Invoke(entry, "Confirm"); // 실제 F 입력과 같은 현장 판정
            }
            Assert.That(Private(entry, "step"), Is.EqualTo(checkpoints.Length)); // 모든 순서의 실제 확인 성공
            var restricted = (Collider)Private(entry, "restrictedArea"); // 표지 안쪽의 물리 제한
            pilot.position = restricted.bounds.center; // 완료 전에 임시 영역을 넘는 입력
            yield return null; // 경계 점유 판정
            yield return RequestAdvance(director); // 침범 뒤의 조기 완료 요청
            Assert.That(Value(director, "Finished"), Is.False); // 안전 위치 확인이 철회되는 경계
            pilot.position = ((Transform)Value(checkpoints.GetValue(checkpoints.Length - 1), "focus")).position; // 같은 안전 위치로 복귀
            Invoke(entry, "Confirm"); // 철회한 마지막 확인의 실제 재확인
            yield return RequestAdvance(director); // 비전투 임무의 실제 저장
            Assert.That(Value(director, "Finished"), Is.True); // 비전투 영역 조사 전체 완료
            Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 임시 영역 진입의 전투 보상 없음
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 임시 영역 진입에 별도 전투 정산 없음

            yield return Launch(5); // 비전투 탐사 뒤 열린 카르덴 임무
            director = Director(); // 새 전투 출격의 독립적인 임무 실행기
            Component battle = Find("FlightStoryChapterTwoEvacuation"); // 카르덴 저지와 양측 대피 실행기
            pilot = Pilot(); // 새 출격의 실제 조종사
            Assert.That(Scene(director), Is.EqualTo("C02-S02")); // 저지전의 최초 장면
            Assert.That(Enemies("B-KARDEN"), Is.Empty); // 경고 전 카르덴 교전 금지
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 실제 첫 교전 전 정산 ID 없음
            ConfirmScene(battle, pilot); // 카르덴 경고와 주민 대기지 확인
            Component karden = null; // 실제로 출현한 저지 대상
            yield return Until(() => (karden = Enemies("B-KARDEN").SingleOrDefault()) != null && (bool)Value(karden, "HasAttackPreview"), "카르덴 실제 등장과 압박 예고"); // 경고와 실제 공격 방향 확인
            string runId = (string)Value(store, "PendingId"); // 실제 최초 교전에 발급한 출격 ID
            Assert.That(runId, Is.Not.Null.And.Not.Empty); // 실제 교전 참여 기록
            var support = (Component)Private(battle, "support"); // 두 장면이 공유하는 실제 지지부
            object durability = director.GetType().GetMethod("Protection").Invoke(director, new[] { Value(support, "TargetId") }); // 같은 출격의 지속 내구 기록
            yield return Until(() => (double)Value(durability, "Durability") < 180d, "카르덴 압박의 지지부 실제 타격"); // 실제 압박 공격이 닿는 보호 몸체
            double inherited = (double)Value(durability, "Durability"); // 구조 장면으로 이어지는 실제 내구
            foreach (int gauge in new[] { 600, 300, 0 }) // 압박 저지의 지정 게이지 경계
            {
                Hit(karden, 10000); // 기존 공격과 같은 유효 피해 진입점
                Assert.That(Value(karden, "GaugeHealth"), Is.EqualTo(gauge)); // 초과 피해를 버리는 단계 경계
                yield return new WaitForSeconds(1f); // 다음 단계의 보호 전환 완료
            }
            Assert.That(Value(karden, "IsSuppressed"), Is.True); // 사격과 접촉을 멈춘 생존 개체
            Assert.That(Value(Value(director, "Attempt"), "MidCount"), Is.Zero); // 양측 구조 전 MID 보상 보류
            yield return RequestAdvance(director); // 저지에서 즉시 구조로 이동
            Assert.That(Scene(director), Is.EqualTo("C02-S03")); // 카르덴 생존 상태의 낙석 장면
            Assert.That(Value(store, "PendingId"), Is.EqualTo(runId)); // 같은 미정산 출격의 승계
            Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 저지 직후 재화 지급 금지
            Assert.That(Value(durability, "Durability"), Is.EqualTo(inherited)); // 붕괴 장면이 교전 피해를 유지하는 상태

            pilot.position = ((Transform)Private(battle, "debrisSignal")).position; // 잔해 출현 좌표와 떨어진 붕괴 확인
            Invoke(battle, "AdvanceRescue", director, true, 0f); // 실제 붕괴 확인 입력
            Component[] debris = Array.Empty<Component>(); // 길을 막는 초기 잔해의 실제 개체
            yield return Until(() => (debris = Enemies("H-ROCK")).Length == 2, "초기 잔해 두 개 출현"); // 잔해의 유한 배치
            yield return new WaitForSeconds(1.6f); // 출현 보호 이후 실제 타격 가능
            foreach (Component rock in debris) // 사람 쪽과 마물 쪽의 잔해
            {
                Hit(rock, 10000); // 일반 공격으로 길을 여는 동작
            }
            Assert.That(Value(Value(director, "Manifest"), "UnconfirmedCount"), Is.EqualTo(4)); // 낙석이 남으면 어느 쪽도 이동하지 않는 상태
            Component[] fall = Array.Empty<Component>(); // 실제 후속 낙석의 두 개체
            yield return Until(() => (fall = Enemies("H-ROCK").OrderBy(rock => rock.transform.position.x).ToArray()).Length == 2, "후속 낙석 두 개의 유한 출현"); // 상부와 하부 경로에 떨어지는 두 개체
            yield return new WaitForSeconds(1.6f); // 공중 공격이 가능한 초기 예고 구간
            Hit(fall[1], 10000); // 상부 낙하체의 공중 제거
            pilot.position = support.transform.position + Vector3.up * 6f; // 하부 낙석과 먼저 접촉할 실제 조종사 위치
            yield return Until(() => (bool)Private(fall[0], "rockHit"), "하부 낙석과 조종사의 접촉"); // 개별 대상의 한 번 피해 확인
            pilot.position += Vector3.left * 8f; // 조종사 피격 뒤 같은 낙석의 지지부 진행
            yield return Until(() => (bool)Private(fall[0], "rockLanded"), "하부 낙석의 실제 착지"); // 착지 뒤 잔해로 이어지는 경로
            Assert.That(Value(durability, "Durability"), Is.EqualTo(inherited - 10d)); // 조종사와 별도로 지지부에 닿은 낙석 피해 한 번
            Hit(fall[0], 10000); // 하부 낙석의 착지 뒤 정리
            yield return RequestAdvance(director); // 인계와 전원 도착 전 정산 시도
            Assert.That(Scene(director), Is.EqualTo("C02-S03")); // 낙석 제거만으로 성공하지 않는 경계
            Assert.That(Value(store, "PendingId"), Is.EqualTo(runId)); // 현재 출격의 미정산 보호
            pilot.position = ((Transform)Private(battle, "rescueSignal")).position; // 부상 마물의 안전한 접근 공간 확인
            Invoke(battle, "AdvanceRescue", director, true, 0f); // 현장의 구조 허가 입력
            yield return Until(() => (bool)Value(Value(director, "Manifest"), "AllArrived"), "카르덴 4초 인계와 양측의 실제 도착"); // 승인된 네 신원의 물리 이동
            Assert.That(Private(battle, "carrySeconds"), Is.EqualTo(4f)); // 실제 구조 4초 경계
            Assert.That(Value(Value(director, "Attempt"), "NormalCount"), Is.Zero); // 쓰러진 잔해가 일반 처치 집계에 없는 결과
            ConfirmScene(battle, pilot); // 사격 중단 뒤 실제 거리에서 구조 완료 확인
            yield return RequestAdvance(director); // 양측 구조 완료 뒤에만 실제 정산
            Assert.That(Scene(director), Is.EqualTo("C02-S04")); // 안전한 피난 사정 조사로 진행
            Assert.That(Value(Value(director, "Attempt"), "MidCount"), Is.EqualTo(1)); // 카르덴 생존 저지의 완료 집계 한 번
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 같은 출격의 정산 영수증 저장
            Assert.That(Value(director, "CombatSettled"), Is.True); // 실제 보상 경계의 영수증 상태
            int settledGold = (int)Value(store, "Gold"); // 다시 열기 전 한 번 확정된 재화
            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 실제 전투 씬 닫기
            store = reload(); // 같은 저장 파일을 닫았다 다시 열기
            yield return Launch(5); // 저장에서 정상적으로 남은 안전 장면 진입
            director = Director(); // 후속 안전 장면의 새 실행기
            battle = Find("FlightStoryChapterTwoEvacuation"); // 재개한 시험 배치의 실제 현장
            pilot = Pilot(); // 재개한 실제 조종 위치
            Assert.That(Scene(director), Is.EqualTo("C02-S04")); // 전투 이전으로 되돌아가지 않는 체크포인트
            Assert.That(Enemies("B-KARDEN"), Is.Empty); // 안전 재개에서 보스전 중복 출현 금지
            foreach (string expected in new[] { "C02-S04", "C02-S05", "C02-S06", "C02-S07" }) // 피난 설명에서 마지막 항구 요청까지
            {
                if (expected == "C02-S05" || expected == "C02-S07") // 중간 협상과 철수 완료 저장의 실제 재실행
                {
                    yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 이후 안전 장면에서 실제 씬 닫기
                    store = reload(); // 해당 체크포인트를 파일에서 다시 읽기
                    yield return Launch(5); // 정상 출격 메뉴에서 같은 임무 열기
                    director = Director(); // 실제로 재개한 진행기
                    battle = Find("FlightStoryChapterTwoEvacuation"); // 안전 장면의 실제 구조 명단
                    pilot = Pilot(); // 재개한 조종사의 현장 위치
                    foreach (object evacuee in (Array)Private(battle, "evacuees")) // 재개한 단계에서 실제 배치한 네 개체
                    {
                        var member = (Component)Value(evacuee, "member"); // 명단에 연결된 실제 구조 대상
                        var destination = (Transform)Value(evacuee, expected == "C02-S07" ? "final" : "shelter"); // 저장 단계의 지정 안전 위치
                        Assert.That(member.transform.position, Is.EqualTo(destination.position)); // 위험 구간에 다시 배치하지 않는 재개 경계
                    }
                    Assert.That(Enemies("B-KARDEN"), Is.Empty); // 안전 체크포인트에서 중복 교전 금지
                }
                Assert.That(Scene(director), Is.EqualTo(expected)); // 안전 장면의 실제 순서
                ConfirmScene(battle, pilot); // 현장에서 확인하는 대화나 교신
                if (expected == "C02-S06") // 두 진영의 최종 이동 조건
                {
                    Assert.That(Value(Value(director, "Manifest"), "UnconfirmedCount"), Is.EqualTo(4)); // 앞선 구조 도착과 별도로 추적할 최종 명단
                    yield return RequestAdvance(director); // 실제 철수 전 완료 시도
                    Assert.That(Scene(director), Is.EqualTo(expected)); // 교신만으로 철수 완료 처리 금지
                    yield return Until(() => (bool)Value(Value(director, "Manifest"), "AllArrived"), "주민과 마물의 최종 안전 지점 도착"); // 재개 뒤 실제 이동과 별도 명단
                }
                yield return RequestAdvance(director); // 현재 안전 장면의 실제 저장
                Assert.That(Value(store, "Gold"), Is.EqualTo(settledGold)); // 모든 안전 장면에서 재화 보존
            }
            Assert.That(Value(director, "Finished"), Is.True); // 항구 지원 확인 뒤 제2장 완료
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedChapters"), "C02"); // 제3장을 여는 제2장 영구 기록
        }

        private static IEnumerator Launch(int mission) // 실제 출격 메뉴의 현재 임무 실행
        {
            if (SceneManager.GetActiveScene().name != "FlightSortieBriefing") // 결과나 이전 출격에서 복귀하는 경우
            {
                yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 정상 게임의 출격 준비 전환
            }
            yield return null; // 메뉴의 실제 초기화
            Transform briefing = GameObject.Find("SortieBriefing").transform; // 실제 출격 준비 루트
            briefing.Find("Ready/OpenStory").GetComponent<Button>().onClick.Invoke(); // 본편 메뉴 열기
            briefing.Find($"StoryMissionMenu/Mission{mission}").GetComponent<Button>().onClick.Invoke(); // 검증하는 실제 본편 항목
            Button launch = briefing.Find("StoryMissionMenu/Launch").GetComponent<Button>(); // 사용자와 같은 출격 버튼
            Assert.That(launch.interactable, Is.True); // 이전 임무 완료로 열린 상태
            launch.onClick.Invoke(); // 실제 씬 진입 입력
            yield return Until(() => Director() != null && (bool)Value(Director(), "Ready"), "제2장 실제 출격"); // 물리 바인딩이 준비된 현재 출격
            yield return null; // 현장 실행기가 체크포인트를 초기화하는 프레임
        }

        private static void ConfirmScene(Component battle, Transform pilot) // 현재 장면의 실제 F 확인 반복
        {
            object route = Private(battle, "scene"); // 해당 장면의 현장 확인 항목
            foreach (object point in (Array)Value(route, "points")) // 원문에서 요구하는 현재 장면의 순서
            {
                pilot.position = ((Transform)Value(point, "focus")).position; // 실제 위치에서 상호작용
                Invoke(battle, "ConfirmNext", true); // 현장 F 입력과 동일한 거리·근거 판정
            }
        }

        private static Component Find(string name) => (Component)UnityEngine.Object.FindFirstObjectByType(GameType(name)); // 현재 출격에 로드한 실제 컴포넌트

        private static Transform Pilot() // 위치 시험에 쓸 현재 비행체
        {
            Component pilot = Find("FlightPilotVitals"); // 실제 출격한 조종사의 상태
            ((Behaviour)pilot.GetComponent("FirstFlightController")).enabled = false; // 시험이 지정한 위치의 입력 이동 고정
            return pilot.transform; // 실제 상호작용에 사용할 위치
        }

        private static object Private(object target, string field) => target.GetType().GetField(field, Fields).GetValue(target); // 실제 씬의 상태와 시험 표지

        private static void Invoke(object target, string method, params object[] arguments) => target.GetType().GetMethod(method, Fields).Invoke(target, arguments); // 실제 키 입력이 사용하는 현장 처리 호출
    }
}
