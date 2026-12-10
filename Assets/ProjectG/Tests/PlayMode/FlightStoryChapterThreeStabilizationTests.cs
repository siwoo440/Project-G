using System; // 안정화 시계 실행 자료형
using System.Collections; // 실제 출격과 프레임 대기
using System.Linq; // 현재 출격의 위협과 정산 영수증 조회
using System.Reflection; // 시험 어셈블리와 현장 로직 연결
using NUnit.Framework; // 연속 관측과 기준 이탈 검증
using UnityEngine; // 실제 통로 프리팹과 계측 위치
using UnityEngine.SceneManagement; // 정산 뒤 실제 출격 씬 종료
using static ProjectG.Tests.FlightStoryChapterThreeConvoyPlayTests; // 제3장 실제 출격과 현장 확인 공통 진입점
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // 실제 게임 자료형 조회

namespace ProjectG.Tests // 제3장 통로 방어 시험
{
    public sealed class FlightStoryChapterThreeStabilizationTests // 안정 유지 구간 검증
    {
        [Test] // 한 가장자리의 이동을 다른 계측기에 복제하는 회귀 방지
        public void EachMeterObservesItsOwnPhysicalEdge() // 실제 현장 배치의 세 독립 계측 확인
        {
            GameObject template = Resources.Load<GameObject>("StoryBindings/ST-3-2"); // 실제 출격 메뉴가 쓰는 연결 프리팹
            Assert.That(template, Is.Not.Null); // 정상 출격 위치의 실제 제작 여부
            GameObject instance = UnityEngine.Object.Instantiate(template); // 물리 위치를 바꿔볼 독립 시험 현장
            try // 실측 뒤 시험용 객체 정리 범위
            {
                Component setup = instance.GetComponent(GameType("FlightStoryChapterThreeStabilization")); // 실제 현장 운영 컴포넌트
                var meters = (Array)Value(setup, "observations"); // 제작자가 배치한 세 지역 계측대
                Assert.That(meters.Length, Is.EqualTo(3)); // 원문에 정해진 정확한 계측점 수
                Vector3[] expected = { new Vector3(-10f, 0f, 16f), new Vector3(0f, 10f, 20f), new Vector3(10f, 0f, 16f) }; // 원문의 지역 관측 좌표
                for (int index = 0; index < meters.Length; index++) // 각 기준과 가장자리의 독립 위치 설정
                {
                    object point = meters.GetValue(index); // 현재 지역의 물리 계측 장치
                    var meter = (Transform)Value(point, "meter"); // 계측 전용의 고정 관측대
                    var baseline = (Transform)Value(point, "baseline"); // 현재 지역의 실제 기준
                    var edge = (Transform)Value(point, "edge"); // 현재 지역의 실제 움직이는 가장자리
                    Assert.That(meter.localPosition, Is.EqualTo(expected[index])); // 원문의 서로 분리된 계측 좌표
                    edge.position = baseline.position + Vector3.up * (index == 2 ? .75f : .25f); // 오른쪽 가장자리만 안정 범위를 벗어난 실제 위치
                }
                MethodInfo read = meters.GetValue(0).GetType().GetMethod("ReadDeviation", BindingFlags.Instance | BindingFlags.NonPublic); // 각 계측의 실제 읽기 동작
                Assert.That(read.Invoke(meters.GetValue(0), null), Is.EqualTo(.25f)); // 왼쪽 가장자리의 독립 표본
                Assert.That(read.Invoke(meters.GetValue(1), null), Is.EqualTo(.25f)); // 높은 가장자리의 독립 표본
                Assert.That(read.Invoke(meters.GetValue(2), null), Is.EqualTo(.75f)); // 오른쪽 편차가 다른 계측에 섞이지 않는 결과
                ((Transform)Value(meters.GetValue(1), "meter")).gameObject.SetActive(false); // 상부 계측기 한 대의 관측 중단
                Assert.That(read.Invoke(meters.GetValue(1), null), Is.EqualTo(float.PositiveInfinity)); // 누락 표본을 정상 관측으로 세지 않는 결과
                Assert.That(read.Invoke(meters.GetValue(2), null), Is.EqualTo(.75f)); // 계측기 하나의 중단과 다른 물리 가장자리의 분리
            }
            finally // 공유 프리팹과 임시 계측 현장의 수명 분리
            {
                UnityEngine.Object.DestroyImmediate(instance); // 온전한 프리팹을 남긴 채 독립 시험 객체 정리
            }
        }

        [Test] // 관측 누락 시 같은 구간의 교대와 예비 공급 무효화
        public void MissingSampleDiscardsHoldHandoffAndBackup() // 연속 관측 누락의 성공 차단
        {
            Type type = GameType("FlightStoryChapterThreeStabilization+ObservationWindow"); // 실제 방어에서 쓰는 관측 시계
            object window = Activator.CreateInstance(type, true); // 한 출격의 새 관측 구간
            MethodInfo record = type.GetMethod("Record", BindingFlags.Instance | BindingFlags.NonPublic); // 현장 표본 한 회의 입력
            for (int step = 0; step <= 79; step++) // 20초 직전까지의 연속 정상 관측
            {
                record.Invoke(window, new object[] { step * .25d, true, step <= 12, step >= 40 }); // 3초 교대와 5초 이상의 예비 공급
            }
            Assert.That(Value(window, "Qualified"), Is.False); // 19.75초의 조기 통과 차단
            record.Invoke(window, new object[] { 20d, true, false, true }); // 실제 20초 시점의 정상 표본
            Assert.That(Value(window, "Qualified"), Is.True); // 같은 구간의 세 조건 완료 인정
            record.Invoke(window, new object[] { 20.5d, true, false, false }); // 중간 표본이 빠진 새 정상 관측
            Assert.That(Value(window, "StableSeconds"), Is.Zero); // 누락 사이의 가상 관측 시간 금지
            for (int step = 1; step <= 80; step++) // 새 구간에서 안정 시간만 재충족
            {
                record.Invoke(window, new object[] { 20.5d + step * .25d, true, false, false }); // 이전 교대와 예비 공급의 재사용 방지
            }
            Assert.That(Value(window, "Qualified"), Is.False); // 안정 시간만으로 방어 통과 금지
        }

        [Test] // 유효 관측 중 끊어진 교대와 예비 공급의 연속성
        public void InterruptedHandoffAndBackupCannotBeAddedTogether() // 불연속 작업 시간의 성공 차단
        {
            Type type = GameType("FlightStoryChapterThreeStabilization+ObservationWindow"); // 실제 방어 관측 시계의 자료형
            object window = Activator.CreateInstance(type, true); // 처음부터 시작하는 현재 시도
            MethodInfo record = type.GetMethod("Record", BindingFlags.Instance | BindingFlags.NonPublic); // 관측 틱의 입력 경계
            for (int step = 0; step <= 80; step++) // 안정 범위의 연속 20초
            {
                bool overlap = step <= 6 || step >= 8 && step <= 14; // 각각 1.5초만 이어지는 인력 교대
                bool backup = step <= 10 || step >= 12 && step <= 22; // 각각 2.5초만 이어지는 예비 공급
                record.Invoke(window, new object[] { step * .25d, true, overlap, backup }); // 실제 조건별 겹침 표본
            }
            Assert.That(Value(window, "StableSeconds"), Is.EqualTo(20d)); // 현재 측정의 안정 유지 확인
            Assert.That(Value(window, "Qualified"), Is.False); // 중단 전후 시간을 합산한 통과 금지
        }

        internal static IEnumerator PlayAndSettle(object store, Func<object> reload) // 보급 정산부터 제3장 안전 완료까지 실제 출격
        {
            yield return Launch(7); // 보급 임무 저장으로 해금한 실제 통로 방어
            Component director = Director(); // 현재 실제 스토리 진행기
            Component field = Find("FlightStoryChapterThreeStabilization"); // 현재 현장 운용 컴포넌트
            Transform pilot = Pilot(); // 실제 상호작용에 접근할 조종사 위치
            int startingGold = (int)Value(store, "Gold"); // 준비 장면의 무보상 기준 재화
            Assert.That(Scene(director), Is.EqualTo("C03-S05")); // 보정과 승인부터 진입하는 안전 장면
            ConfirmSafe(field, pilot); // 원본·보정본·비용 분담·실제 시험 구역 확인
            yield return RequestAdvance(director); // 정상 장면 저장과 방어 장면 시작
            Assert.That(Scene(director), Is.EqualTo("C03-S06")); // 안전 근거 완료 뒤 실제 운용 시험
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "SceneEvents"), "EV_C03_S05_COMPLETE"); // 재시작 가능한 비전투 체크포인트
            Assert.That(Value(store, "Gold"), Is.EqualTo(startingGold)); // 안전 장면에서 추가 재화 없음
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 첫 실제 공격 배치 전 출격 기록 없음
            var connection = (Component)Private(field, "connection"); // 주·예비 동력의 같은 물리 연결부
            AssertClearApproaches(connection); // 실제 하늘섬 지형 안의 접근과 외곽 이탈 공간 검사
            object budget = director.GetType().GetMethod("Protection").Invoke(director, new[] { Value(connection, "TargetId") }); // 실제 피해가 닿는 단일 보호 모델
            Assert.That(Value(budget, "Durability"), Is.EqualTo(200d)); // 원문 공통 연결부 초기 내구
            Assert.That(field.GetComponentsInChildren(GameType("FlightStoryProtectedBody"), true), Has.Length.EqualTo(1)); // 주·예비에 분리 내구를 만드는 회귀 방지
            Vector3 holdingPosition = connection.transform.position + new Vector3(-14f, 10f, -10f); // 실제 적 생성점과 보호 구역에서 떨어진 대기 지점
            SignalDefense(field, pilot, "workbench"); // 문양·영창·동력의 실제 가동 확인
            pilot.position = holdingPosition; // 접근 개체와 연결부의 사격선에서 이격
            yield return ResolveWave(director, 1, "E-AIM", 2); // 출격을 시작하는 두 직선 사격형
            string runId = (string)Value(store, "PendingId"); // 첫 실제 교전이 발급한 한 출격 ID
            Assert.That(runId, Is.Not.Null.And.Not.Empty); // 실제 위협 발생 뒤 참여 기록 유효

            bool hit = (bool)connection.GetType().GetMethod("TryDamage").Invoke(connection, new object[] { 10f, "stabilization-test-hit", false }); // 실제 연결부 피해 경로를 통한 복구 가능 손상
            Assert.That(hit, Is.True); // 현재 출격의 피해 수락
            yield return Until(() => !(bool)Value(field, "linked"), "공통 동력 연결 손상"); // 연결부 내구가 남은 운영 대기
            Assert.That(Value(budget, "Durability"), Is.EqualTo(190d)); // 공통 물리 내구의 실제 감소
            pilot.position = ((Transform)Value(field, "reconnectPoint")).position; // 손상 구역 밖의 실제 재연결 지점
            for (int sample = 0; sample < 14; sample++) // 4초에 미치지 않는 0.25초 작업 표본
            {
                Invoke(field, "AdvanceDefense", false, true, .25f); // 실제 F 유지가 호출하는 물리 작업 판정
            }
            Assert.That(Value(field, "linked"), Is.False); // 4초를 채우기 전 조기 연결 차단
            Invoke(field, "AdvanceDefense", false, false, .25f); // 실제 재연결 키 해제에 따른 지속 조건 취소
            Assert.That(Value(field, "reconnectSeconds"), Is.EqualTo(0f)); // 입력을 놓은 뒤 작업 시간 초기화
            for (int sample = 0; sample < 16; sample++) // 중단 없이 지속한 정확한 4초
            {
                Invoke(field, "AdvanceDefense", false, true, .25f); // 실제 입력과 동일한 거리·안전·시간 판정
            }
            Assert.That(Value(field, "linked"), Is.True, "안전 위치의 4초 재연결"); // 실제 공통 연결 복구 확인
            Assert.That(Value(budget, "Durability"), Is.EqualTo(190d)); // 연결 복구와 내구 회복의 분리
            SignalDefense(field, pilot, "handoffPoint"); // 실제 시전대로 교대 인력을 부르는 확인
            SignalDefense(field, pilot, "backupPoint"); // 주 공급에서 예비 공급으로 실제 전환
            pilot.position = holdingPosition; // 교대와 예비 공급 응답 동안 외부에서 대기
            yield return ResolveWave(director, 2, "E-CHARGE", 1); // 실제 지연 출현하는 돌진형 접근
            yield return ResolveWave(director, 3, "E-AIM", 2); // 실제 상한 뒤 마지막 직선 사격형 쌍
            object window = Value(field, "window"); // 진행기 실측 틱으로 기록하는 유효 관측 구간
            yield return Until(() => (bool)Value(window, "Qualified"), "세 지점 20초·교대 3초·예비 공급 5초"); // 실제 설비와 측정에서 충족하는 모든 시간 조건
            Assert.That(Value(store, "PendingId"), Is.EqualTo(runId)); // 아직 안전 종료를 확인하지 않은 같은 방어 출격

            var observations = (Array)Value(field, "observations"); // 현장의 실제 독립 계측기 참조
            var meter = (Transform)Value(observations.GetValue(2), "meter"); // 하나만 중단시킬 오른쪽 관측대
            meter.gameObject.SetActive(false); // 현재 구간의 일부 계측 표본 중단
            yield return Until(() => !(bool)Value(window, "Qualified"), "관측 중단의 현재 구간 무효화"); // 실제 빠진 값으로 누적 완료 폐기
            yield return RequestAdvance(director); // 이전 실측만 남은 상태의 조기 정산 시도
            Assert.That(Scene(director), Is.EqualTo("C03-S06")); // 누락 관측의 안전한 대기 유지
            meter.gameObject.SetActive(true); // 같은 위치의 실제 측정 재개
            SignalDefense(field, pilot, "handoffPoint"); // 새 유효 구간에서 두 인력의 영창 재확인
            pilot.position = holdingPosition; // 새 관측 동안 통로 밖에서 대기
            yield return Until(() => (bool)Value(window, "Qualified"), "같은 출격에서 교대·예비 동력 재확인"); // 이전 값을 재사용하지 않는 새 연속 관측
            Assert.That(Value(director, "WaveCount"), Is.EqualTo(3)); // 유효 관측 재시작에서 새 위협 금지
            Assert.That(Value(Value(director, "Attempt"), "NormalCount"), Is.EqualTo(5)); // 현재 세 배치의 실제 다섯 개체만 처리
            SignalDefense(field, pilot, "returnPoint"); // 현재 안정 상태에서 실제 귀환 지원 확인
            yield return RequestAdvance(director); // S06 실제 성공·영수증의 저장 경계
            Assert.That(Scene(director), Is.EqualTo("C03-S07")); // 정산 뒤 열리는 무보상 공적 조사 준비
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 정산한 전투의 대기 ID 종료
            object receipt = Value(director, "receipt"); // 현재 출격의 실제 성공 정산 영수증
            Assert.That(Value(receipt, "RunId"), Is.EqualTo(runId)); // 최초 기록과 영수증의 동일 출격
            Assert.That(Value(receipt, "SourceStageId"), Is.EqualTo("ST-3-2")); // 보급 호위와 분리된 방어 영수증
            Assert.That(Value(receipt, "Cleared"), Is.EqualTo(true)); // 실제 방어 성공의 확정 정산
            Assert.That(Value(director, "Finished"), Is.False); // 안전 조사 준비보다 앞선 임무 전체 완료 금지
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "SceneEvents"), "EV_C03_S06_COMPLETE"); // 영수증과 함께 저장한 시험 통과
            CollectionAssert.DoesNotContain((string[])Value(Value(store, "StoryProgress"), "CompletedMissions"), "M-3-2"); // S07 이전 임무 완료 금지
            int settledGold = (int)Value(store, "Gold"); // 이미 저장한 전투 보상의 기준

            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 방어 정산 직후 실제 출격 씬 닫기
            store = reload(); // 같은 파일에서 영속 체크포인트와 영수증 재조회
            yield return Launch(7); // 동일 메뉴 경로로 안전 장면만 다시 열기
            director = Director(); // 새로운 씬의 실제 진행기
            field = Find("FlightStoryChapterThreeStabilization"); // 현재 안전 장면의 물리 현장
            pilot = Pilot(); // 다시 진입한 실제 조종사
            Assert.That(Scene(director), Is.EqualTo("C03-S07")); // S06 완료 뒤 안전한 준비에서 재개
            Assert.That(Value(director, "WaveCount"), Is.EqualTo(0)); // 이전 실제 교전의 재생성 금지
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 안전 장면 재개에서 새 전투 ID 금지
            var gate = (BoxCollider)Value(field, "closedGate"); // 아직 건널 수 없는 물리 통로
            Physics.SyncTransforms(); // 실제 통로 충돌 형상의 현재 좌표 반영
            Assert.That(Physics.CheckSphere(gate.bounds.center, .1f, 1 << 8, QueryTriggerInteraction.Ignore), Is.True); // 인간 쪽의 실제 통과 차단
            yield return new WaitForSeconds(2f); // 운용팀의 현재 가장자리 안정이 실제 수렴할 시간
            ConfirmSafe(field, pilot); // 조사 승인·인원·귀환 방침과 현재 상태 확인
            Assert.That(gate.transform.InverseTransformPoint(pilot.position).z, Is.LessThan(0f)); // 제4장 진입 전 통로 밖 집결 위치
            yield return RequestAdvance(director); // 전투 보상 없이 제3장 전체 완료 저장
            Assert.That(Value(director, "Finished"), Is.True); // 안전 후속 장면까지 마친 실제 임무 성공
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedChapters"), "C03"); // 제3장의 영구 완료 기록
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedMissions"), "M-3-2"); // 별도 후속 장면의 임무 전체 완료
            Assert.That(Value(store, "Gold"), Is.EqualTo(settledGold)); // 안전 후속 장면의 중복 지급 금지
            var receipts = (Array)Value(Value(store, "state"), "storyReceipts"); // 현재 프로필의 실제 영구 스토리 정산 이력
            Assert.That(receipts.Cast<object>().Count(item => (string)Value(item, "SourceStageId") == "ST-3-2"), Is.EqualTo(1)); // 안전 재개 뒤에도 하나뿐인 방어 영수증
        }

        private static void ConfirmSafe(Component field, Transform pilot) // 안전 장면의 현재 실제 확인 위치 순회
        {
            object route = Value(field, "safeScene"); // 현재 안전 장면의 현장 자료 묶음
            foreach (object point in (Array)Value(route, "points")) // 원문에 연결한 확인 위치 전부
            {
                pilot.position = ((Transform)Value(point, "focus")).position; // 해당 실제 확인 대상에 조종사 접근
                Invoke(field, "ConfirmSafe", true); // F 키가 지나가는 동일한 장면 근거 처리
            }
        }

        private static void SignalDefense(Component field, Transform pilot, string pointName) // 실제 설비 또는 지원 위치 확인
        {
            pilot.position = ((Transform)Value(field, pointName)).position; // 해당 실제 방어 작업 표지에 접근
            Invoke(field, "AdvanceDefense", true, false, 0f); // 현장 F 키의 같은 실행 경로
        }

        private static void AssertClearApproaches(Component connection) // 생성점과 이탈 경로의 실제 비행 장애물 검증
        {
            Component binding = Find("FlightStoryStageBinding"); // 현재 하늘섬 씬의 실제 지역 배치
            var anchor = (Transform)Value(binding, "stageAnchor"); // 원문 전장 좌표의 실제 지역 기준
            Assert.That(anchor.InverseTransformPoint(connection.transform.position), Is.EqualTo(new Vector3(0f, 0f, 18f))); // 원문의 중앙 작업대와 공통 동력 연결부 위치
            Physics.SyncTransforms(); // 임무 진입 뒤 모든 실제 지형과 배치 형상의 위치 반영
            Assert.That(Physics.CheckCapsule(anchor.TransformPoint(new Vector3(0f, 0f, -8f)), anchor.TransformPoint(new Vector3(0f, 0f, 22f)), 2f, 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 인간 측 작업대 앞의 실제 4wu 접근 폭
            foreach (object wave in (Array)Value(binding, "waves")) // 원문에서 유한하게 발행하는 세 접근 배치
            {
                var spawns = (Transform[])Value(wave, "spawnPoints"); // 현재 실제 슬롯별 출현 위치
                var combat = (Transform[])Value(wave, "combatPoints"); // 실제 지정 교전 위치
                var exit = (Transform)Value(wave, "retreatTarget"); // 해당 웨이브의 우측 외곽 이탈점
                for (int slot = 0; slot < spawns.Length; slot++) // 개체마다 실제로 통과할 경로 검사
                {
                    Assert.That(Vector3.Distance(spawns[slot].position, connection.transform.position), Is.GreaterThan(20f)); // 보호 연결부와 분리된 지정 출현 거리
                    Assert.That(Physics.CheckCapsule(spawns[slot].position, combat[slot].position, 1f, 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 등장 뒤 실제 교전까지의 비행 경로
                    Assert.That(Physics.CheckCapsule(combat[slot].position, exit.position, 1f, 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 생존 이탈이 가능한 실제 외곽 경로
                }
            }
        }

        private static IEnumerator ResolveWave(Component director, int number, string enemyId, int count) // 발행된 현재 유한 웨이브의 실제 교전 처리
        {
            Component[] current = Array.Empty<Component>(); // 이번 배치에서 출현하는 실제 접근 개체
            yield return Until(() => (int)Value(director, "WaveCount") == number && (current = Enemies(enemyId).Where(unit => (bool)Value(unit, "CanThreaten")).ToArray()).Length == count, $"통로 방어 웨이브 {number}"); // 원문의 개체 구성과 발행 경계
            Assert.That(Value(director, "ActiveCount"), Is.LessThanOrEqualTo(4)); // 이탈 중인 개체까지 포함한 동시 생존 상한
            yield return new WaitForSeconds(2.25f); // 원문의 충돌 보호와 실제 진입 경로 경과
            foreach (Component enemy in current) // 현재 등장한 지정 개체의 실제 피해 처리
            {
                Hit(enemy, 10000); // 정상 공격이 호출하는 같은 피해 경로
            }
        }
    }
}
