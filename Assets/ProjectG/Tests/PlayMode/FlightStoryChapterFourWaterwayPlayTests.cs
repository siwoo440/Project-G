using System; // 실제 의무 명단과 저장 재개
using System.Collections; // 실제 씬 이동과 프레임 대기
using System.Linq; // 지정 개체와 안전 경로 확인
using NUnit.Framework; // 제4장 호위 및 정산 결과 판정
using UnityEngine; // 조종사와 물리 바인딩 조회
using UnityEngine.SceneManagement; // 전투 정산 뒤 실제 씬 닫기
using static ProjectG.Tests.FlightStoryChapterThreeConvoyPlayTests; // 정상 출격과 현장 조작 공통 경로
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // 실제 스토리 실행 자료형과 대기

namespace ProjectG.Tests // 제4장 유리수로 실제 플레이 검증
{
    public sealed class FlightStoryChapterFourWaterwayPlayTests // 장어 격리와 통행 개체의 실제 호위
    {
        [Test] // 정상 출격 메뉴의 실제 시험 바인딩 조회
        public void WaterwayBindsOneEelAndTheApprovedThreeTravellers() // 원문 단일 교전과 사용자 승인 명단
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-4-2"); // 실제 유리수로 출격 리소스
            Assert.That(prefab, Is.Not.Null); // 검수한 시험 프리팹
            Assert.That(prefab.GetComponentsInChildren(GameType("FlightStoryRosterMember"), true), Has.Length.EqualTo(3)); // 승인한 세 비공격 통행 개체
            Component binding = prefab.GetComponent("FlightStoryStageBinding"); // 실제 카탈로그와 연결한 출격 루트
            Assert.That((Array)Value(binding, "waves"), Has.Length.EqualTo(1)); // 독립된 한 장어 배치
        }

        internal static IEnumerator PlayAndSettle(object store, Func<object> reload) // 실제 첫 이세계 통행 완료 이후 수로 출격
        {
            yield return Launch(9); // 실제 다음 페이지의 제4장 수로 호위
            Component director = Director(); // 정상 진입한 스토리 감독자
            Component field = Find("FlightStoryChapterFourWaterway"); // 유인·후미 도착과 안전 준비 실행기
            Transform pilot = Pilot(); // 위치 신호를 보낼 실제 조종 비행체
            Assert.That(Scene(director), Is.EqualTo("C04-S03")); // 안전 허가 뒤 처음 보이는 호위 장면
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 실제 장어 조우 전 전투 기록 없음
            Array travellers = (Array)Private(field, "travellers"); // 실제 개별 도착 위치를 가진 세 신원
            Physics.SyncTransforms(); // 현재 하늘섬 씬의 실제 물리 좌표 반영
            foreach (object traveller in travellers) // 가능한 통행 부피를 개체별로 확인
            {
                var member = (Component)Value(traveller, "member"); // 실제 비공격 개체의 시작 위치
                var destination = (Transform)Value(traveller, "destination"); // 해당 신원의 갈림길 밖 위치
                Assert.That(Vector3.Distance(member.transform.position, destination.position), Is.EqualTo(36f)); // 시트의 지정 실제 이동 거리
                Assert.That(Physics.CheckCapsule(member.transform.position, destination.position, .4f, 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 실제 외곽 지형에서 무리의 이동로
            }
            Signal(field, director, pilot, "entrance"); // 현재 통행 신호 없이 조기 진입 시도
            yield return null; // 실제 웨이브 발행 처리 프레임
            Assert.That(Enemies("E-EEL"), Is.Empty); // 과거 허가만으로 새로운 실제 교전 금지
            Signal(field, director, pilot, "permissionMarker"); // 현재 드러난 바깥 통행 표지 확인
            Signal(field, director, pilot, "entrance"); // 실제 허용 통행 위치에서 교전 발행
            Component eel = null; // 원문에서 지정한 유일한 실제 위협
            yield return Until(() => (eel = Enemies("E-EEL").SingleOrDefault()) != null, "허용된 통행로의 단일 장어"); // 실제 조우의 생성과 참여 기록
            string runId = (string)Value(store, "PendingId"); // 전투 참여 뒤 발급한 현재 출격 ID
            Assert.That(runId, Is.Not.Null.And.Not.Empty); // 방어 호위에만 있는 참가기록
            Vector3 spawned = eel.transform.position; // 격리되지 않은 출현 위치
            Signal(field, director, pilot, "lure"); // 실제 빈 바위 쪽의 유인 승인
            yield return Until(() => (bool)Value(eel, "HasExited"), "장어의 물리 유인·격리·이탈"); // 체력을 직접 줄이지 않는 안전 격리 경로
            Transform rock = (Transform)Private(field, "eelDestination"); // 시트의 실제 격리 위치
            Assert.That(eel.transform.position, Is.EqualTo(rock.position)); // 지정된 빈 바위의 실제 도착
            Assert.That(Vector3.Distance(spawned, rock.position), Is.GreaterThan(4f)); // 처음부터 격리된 것으로 처리하지 않는 배치
            yield return RequestAdvance(director); // 마지막 개체와 표지 복구 전 조기 진행 시도
            Assert.That(Scene(director), Is.EqualTo("C04-S03")); // 격리만 성공한 상태의 정산 차단
            Assert.That(Value(store, "PendingId"), Is.EqualTo(runId)); // 같은 실제 호위 출격 기록 유지
            yield return Until(() => (bool)Value(Value(director, "Manifest"), "AllArrived"), "통행 무리 후미까지 36wu 실제 도착"); // 승인된 세 신원의 물리 이동 완료
            Assert.That(Value(Value(director, "Attempt"), "NormalCount"), Is.Zero); // 장어 비살상 격리와 비공격 무리 보상 제외
            Signal(field, director, pilot, "returnMarker"); // 넘어졌던 실제 귀환 표지 복구
            Assert.That(((Transform)Private(field, "returnMarker")).localRotation, Is.EqualTo(Quaternion.identity)); // 세워진 표지의 물리 자세
            yield return Until(() => ((string)Value(field, "CurrentTask")).Contains("약속한 대기 바위 집결"), "여섯 조사 인력의 실제 집결"); // 전원 이동 뒤 열리는 귀환 확인
            Signal(field, director, pilot, "gathering"); // 조사대 집결 위치에서 확인
            Signal(field, director, pilot, "uruSpace"); // 안전한 현지 연락담당자 접근 확보
            yield return RequestAdvance(director); // 실제 호위의 한 번 정산
            Assert.That(Scene(director), Is.EqualTo("C04-S04")); // 정산 후 현지 대화만 남는 저장 경계
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 완료한 출격의 대기 기록 해제
            Assert.That(Value(director, "CombatSettled"), Is.True); // 실제 보상 영수증 저장
            int gold = (int)Value(store, "Gold"); // 안전 재개에서도 유지할 정산 재화

            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 실전 호위와 무리 이동을 끝낸 뒤 씬 닫기
            store = reload(); // 실제 저장 파일을 닫고 다시 로드
            yield return Launch(9); // 정상 준비 메뉴의 같은 구간 다시 실행
            director = Director(); // 안전 장면에 새로 연결한 출격 제어기
            field = Find("FlightStoryChapterFourWaterway"); // 안전 배치만 실행하는 문양 조사
            pilot = Pilot(); // 안전 장면의 실제 조종사 입력 위치
            Assert.That(Scene(director), Is.EqualTo("C04-S04")); // 이전 수로 교전을 반복하지 않는 저장 재개
            Assert.That(Enemies("E-EEL"), Is.Empty); // 실제 장어의 중복 재생성 금지
            foreach (string expected in new[] { "C04-S04", "C04-S05", "C04-S06", "C04-S07" }) // 안전한 문양 조사와 귀환 확인
            {
                if (expected == "C04-S07") // 실제 복귀 경로를 종료한 뒤 귀환 보고에서 파일 재개
                {
                    yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 귀환 완료 지점의 실제 씬 종료
                    store = reload(); // 같은 체크포인트 파일을 다시 읽기
                    yield return Launch(9); // 첫 교전을 반복하지 않는 현지 조사 메뉴
                    director = Director(); // 실제 귀환 체크포인트의 새 실행기
                    field = Find("FlightStoryChapterFourWaterway"); // 실제 귀환한 위치를 복원하는 현장
                    pilot = Pilot(); // 저장에서 복원한 실제 비행체
                    var humanSide = (Transform)Private(field, "returnHome"); // 승인 복귀의 인간 측 종점
                    Assert.That(Vector3.Distance(pilot.position, humanSide.position), Is.LessThan(.1f)); // 수로 건너편으로 되돌아가지 않는 위치 복원
                    Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 귀환 보고에서 새로운 교전 없음
                }
                Assert.That(Scene(director), Is.EqualTo(expected)); // 접어서 저장하지 않는 실제 진행 순서
                object investigation = Private(field, "investigation"); // 현재 안전 장면의 확인 위치 묶음
                var points = (Array)Value(investigation, "points"); // 원문의 모든 안전 확인 위치
                for (int index = 0; index < points.Length; index++) // 순서대로 실제 자료 위치의 확인
                {
                    object point = points.GetValue(index); // 현재 문양 또는 기록 지점
                    Transform focus = (Transform)Value(point, "focus"); // 현재 접근할 실제 월드 위치
                    if (expected == "C04-S06" && index == points.Length - 1) // 실제 조사 인력이 물길을 다시 빠져나오는 지점
                    {
                        var approvedReturn = (Transform[])Private(field, "returnRoute"); // 실제 복귀 순서를 지정한 안전 표지
                        pilot.position = focus.position; // 경로를 건너뛴 조기 최종 확인 시도
                        Invoke(field, "AdvanceInvestigation", true, 0f); // 실제 통행 증거 없이 목적지만 접근한 입력
                        Assert.That(Private(field, "step"), Is.EqualTo(index)); // 복귀 표지를 건너뛸 때 장면 완료 금지
                        approvedReturn[0].gameObject.SetActive(false); // 잠시 보이지 않는 실제 복귀 표지
                        pilot.position = approvedReturn[1].position; // 열린 중간 표지만 보고 복귀 시도
                        Invoke(field, "AdvanceInvestigation", true, 0f); // 현재 허가 신호의 물리 누락 검증
                        Assert.That(Private(field, "returnStep"), Is.EqualTo(0)); // 실제 표시가 누락된 동안 안전한 복귀 대기
                        approvedReturn[0].gameObject.SetActive(true); // 외부 허용 경로를 다시 안내하는 표지
                        foreach (Transform marker in approvedReturn) // 바깥 물길과 안정화 통로의 실제 순서
                        {
                            pilot.position = marker.position; // 해당 승인 복귀 지점에 실제 진입
                            yield return null; // 한 지점의 실제 위치 확인 프레임
                        }
                        yield return Until(() => ((string)Value(field, "CurrentTask")).StartsWith(focus.name, StringComparison.Ordinal), "승인된 경로의 실제 복귀"); // 여섯 인원 귀환 뒤에만 마지막 확인
                    }
                    pilot.position = focus.position; // 현장 조작의 실제 거리 조건
                    Invoke(field, "AdvanceInvestigation", true, 0f); // 사용자의 F 입력과 동일한 현장 검증
                }
                yield return RequestAdvance(director); // 다음 안전 체크포인트 또는 제4장 완료 저장
                Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 안전 조사·복귀의 중복 보상 금지
            }
            Assert.That(Value(director, "Finished"), Is.True); // 귀환 보고 뒤의 전체 임무 성공
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedChapters"), "C04"); // 제5장 개방의 영구 장 완료
        }

        private static void Signal(Component field, Component director, Transform pilot, string point) // 수로 장면의 실제 F 확인 입력 경로
        {
            pilot.position = ((Transform)Private(field, point)).position; // 지정 위치에서 근거를 발행하는 실제 비행체
            Invoke(field, "AdvanceEscort", director, true, 0f); // 게임 입력이 사용하는 위치·상태 판정
        }
    }
}
