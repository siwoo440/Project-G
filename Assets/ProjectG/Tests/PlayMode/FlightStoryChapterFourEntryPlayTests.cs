using System; // 실제 프리팹 연결 자료형 조회
using System.Collections; // 정상 출격·진행 프레임 대기
using NUnit.Framework; // 현장 근거와 무보상 완료 검증
using UnityEngine; // 실제 비행체·표지·경계 좌표
using static ProjectG.Tests.FlightStoryChapterThreeConvoyPlayTests; // 정상 스토리 메뉴와 실제 현장 접근 공통 경로
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // 현재 출격·장면·저장 값 검사 공통 경로

namespace ProjectG.Tests // 제4장 첫 이세계 진입 시험
{
    public sealed class FlightStoryChapterFourEntryPlayTests // 첫 통로와 중립 통행 합의 검증
    {
        [Test] // 정상 출격이 실제로 사용하는 첫 탐사 프리팹
        public void EntryBindsTheSixCrossingRolesAndNoCombatWaves() // 원문의 여섯 진입 인원과 무교전 배치
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/M-4-1"); // 실제 임무 메뉴의 비전투 연결 에셋
            Assert.That(prefab, Is.Not.Null); // 첫 이세계 탐사 배치의 실제 제작 여부
            Component binding = prefab.GetComponent(GameType("FlightStoryStageBinding")); // 원문 임무와 실제 프리팹 연결
            Assert.That(Value(binding, "waves"), Is.Empty); // 중립 네리사와 비전투 탐사의 적 배치 금지
            Assert.That(prefab.GetComponentsInChildren(GameType("FlightStoryRosterMember"), true), Has.Length.EqualTo(6)); // 베라와 분리된 여섯 신원
            var manifest = (Array)Value(binding, "expectedRoster"); // 원문 인원이 담긴 안전 도착 명단
            var identities = new string[manifest.Length]; // 현재 명단 ID 비교 목록
            for (int index = 0; index < identities.Length; index++) // 승인된 시험 위치와 원문 인원의 대조
            {
                identities[index] = (string)Value(manifest.GetValue(index), "Id"); // 동일한 출격에 묶이는 명단 신원
            }
            CollectionAssert.AreEquivalent(new[] { "aria", "rian", "lumi", "sera", "nox", "iris" }, identities); // 첫 통로를 건너는 출처의 여섯 명
        }

        internal static IEnumerator PlayAndComplete(object store) // 앞 장 저장에서 현지 한정 합의까지 실제 출격
        {
            yield return Launch(8); // 정상 메뉴에서 제4장 첫 탐사 선택
            Component director = Director(); // 현재 정상 출격의 스토리 진행기
            Component field = Find("FlightStoryChapterFourEntry"); // 실제 프리팹에 연결한 첫 탐사 현장
            Transform pilot = Pilot(); // 실제 각 허가와 경로에 접근할 조종사
            int gold = (int)Value(store, "Gold"); // 이 비전투 탐사에 앞선 재화 기준
            Assert.That(Scene(director), Is.EqualTo("C04-S01")); // 첫 통로 앞 승인부터 시작
            var blocker = (BoxCollider)Value(field, "passageBlocker"); // 허가 전 통로의 실제 물리 차단
            var crossing = (BoxCollider[])Value(field, "crossingPoints"); // 순서대로 통과할 실제 세 경로 지점
            Assert.That(blocker.enabled, Is.True); // 통행 허가와 귀환 표지 전 닫힌 통로
            pilot.position = crossing[2].transform.position; // 입구와 내부를 건너뛴 반대편 지점
            Invoke(field, "AdvanceEntry", director, false, 0f); // 비행 중 일반 프레임과 같은 경로 확인
            yield return RequestAdvance(director); // 허가 없는 위치 변경만으로 다음 장면 요청
            Assert.That(Scene(director), Is.EqualTo("C04-S01")); // 통행 허가와 실제 통로 확인 전 이동 완료 금지
            ConfirmEntry(field, director, pilot, "permit"); // 실제 안정과 베라의 입장 승인 확인
            Assert.That(blocker.enabled, Is.True); // 귀환 표지 확인까지 실제 통로 동작 보류
            ConfirmEntry(field, director, pilot, "returnMarker"); // 녹스가 먼저 확인한 귀환 표지와 왕복 경로
            Assert.That(blocker.enabled, Is.False); // 허가와 귀환 기준에 맞춘 물리 통로 개방
            Physics.SyncTransforms(); // 현재 시험 지형의 실제 충돌 형상 반영
            Assert.That(Physics.CheckCapsule(crossing[0].transform.position, crossing[2].transform.position, 1f, 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 안정화 통로의 실제 연결 공간
            foreach (BoxCollider point in crossing) // 입구·내부·반대편을 거치는 현재 비행
            {
                pilot.position = point.transform.position; // 허가된 실제 이동 구간 안의 조종사 위치
                Invoke(field, "AdvanceEntry", director, false, 0f); // 순서별 실측 통로 통과 확인
            }
            object manifest = Value(director, "Manifest"); // 이번 탐사에 봉인한 여섯 신원의 명단
            yield return Until(() => (bool)Value(manifest, "AllArrived"), "첫 통로를 건넌 조사대 여섯 명의 실제 도착"); // 각 출발점에서 안전 대기 지점까지의 물리 이동
            var vera = (Transform)Value(field, "vera"); // 인간 쪽 운영에 남는 별도 역할
            var safeArrival = (BoxCollider)Value(field, "arrivalVolume"); // 여섯 명이 들어간 반대쪽 안전 대기 지점
            Assert.That(safeArrival.bounds.Contains(vera.position), Is.False); // 같은 세계로 베라를 동반하는 회귀 방지
            yield return RequestAdvance(director); // 여섯 도착 후 양쪽 인원 확인을 빠뜨린 진행 요청
            Assert.That(Scene(director), Is.EqualTo("C04-S01")); // 최종 연락 근거 없이 진입 저장 금지
            ConfirmEntry(field, director, pilot, "reception"); // 베라의 남은 위치와 여섯 도착을 양쪽에서 확인
            yield return RequestAdvance(director); // 실제 첫 이세계 진입의 무보상 체크포인트
            Assert.That(Scene(director), Is.EqualTo("C04-S02")); // 수로 경계 바깥의 현지 접촉
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "SceneEvents"), "EV_C04_S01_COMPLETE"); // 첫 진입과 귀환 경로의 영구 기록
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 실제 무교전 이동에서 전투 출격 기록 없음

            var nerissa = (Transform)Value(field, "nerissa"); // 중립 현지 협력자의 실제 접촉 위치
            var pictures = (Transform[])Value(field, "picturePoints"); // 경로·시각·멈춤의 실제 세 그림
            ConfirmTalk(field, pilot, nerissa); // 제한된 공용어로 먼저 안전한 접촉
            foreach (Transform picture in pictures) // 그림과 해당 현장의 실제 뜻 확인
            {
                ConfirmTalk(field, pilot, picture); // 바깥길·노출 표지·대기 바위 순서
            }
            ConfirmTalk(field, pilot, pictures[1]); // 바깥길 대신 시각을 먼저 제시한 되읽기
            ConfirmTalk(field, pilot, nerissa); // 뜻이 모두 일치하기 전에 승인 요청
            yield return RequestAdvance(director); // 오답 중의 완료 저장 시도
            Assert.That(Value(director, "Finished"), Is.False); // 오답은 종료 실패가 아닌 안전한 대기
            ConfirmReadback(field, pilot, pictures, nerissa); // 같은 뜻으로 네리사의 조건 다시 확인
            var forbidden = (Collider[])Value(field, "restrictedAreas"); // 중앙 수로와 둥지의 실제 제한 공간
            pilot.position = forbidden[0].bounds.center; // 현지 합의가 허용하지 않는 공간 점유
            Invoke(field, "AdvanceTalk", false); // 실제 제한 부피 검사 경로
            yield return RequestAdvance(director); // 제한 영역에서 과거 승인만으로 완료 시도
            Assert.That(Value(director, "Finished"), Is.False); // 경계를 벗어난 경우 안전 승인 철회
            ConfirmReadback(field, pilot, pictures, nerissa); // 바깥 물길에서 동일 조건과 승인 재확인
            yield return RequestAdvance(director); // 무교전 탐사의 마지막 안전 체크포인트 저장
            Assert.That(Value(director, "Finished"), Is.True); // 두 장면을 모두 마친 첫 탐사 완료
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "SceneEvents"), "EV_C04_S02_COMPLETE"); // 네리사의 한정 합의 영구 기록
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedMissions"), "M-4-1"); // 별도 수로 호위 임무 접근의 선행 기록
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 중립 협력과 무교전 완료의 출격 ID 금지
            Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 비전투 탐사 중 전투 재화 지급 금지
        }

        private static void ConfirmEntry(Component field, Component director, Transform pilot, string point) // 실제 안정화 통로 확인 지점 접근
        {
            pilot.position = ((Transform)Value(field, point)).position; // 해당 표지의 실제 접근 좌표
            Invoke(field, "AdvanceEntry", director, true, 0f); // 정상 F 입력이 호출하는 원문 근거 처리
        }

        private static void ConfirmTalk(Component field, Transform pilot, Transform point) // 현지 신호 위치를 먼저 찾는 실제 확인
        {
            pilot.position = point.position; // 현재 현지 그림 또는 네리사의 실제 위치
            Invoke(field, "AdvanceTalk", true); // 실제 F 입력과 같은 현지 답변 처리
        }

        private static void ConfirmReadback(Component field, Transform pilot, Transform[] pictures, Transform nerissa) // 그림을 실제 순서로 되읽고 승인하는 경로
        {
            foreach (Transform picture in pictures) // 앞선 조건과 같은 뜻의 세 실제 그림
            {
                ConfirmTalk(field, pilot, picture); // 승인 요청 전에 서로 다른 조건을 각각 확인
            }
            ConfirmTalk(field, pilot, nerissa); // 바깥길만을 허용하는 중립 네리사의 응답
        }
    }
}
