using System; // 저장 재시작과 실제 임무 자료형 조회
using System.Collections; // Unity 장면과 프레임 대기
using System.IO; // 삭제한 샘플 씬의 파일 상태 검증
using System.Linq; // 현재 배치에 실제로 남은 위협 조회
using System.Reflection; // 게임 HUD와 같은 확인 진입점 호출
using NUnit.Framework; // 현장 진행과 정산 검증
using UnityEngine; // 실제 보호 대상과 프리팹의 물리 위치
using UnityEngine.SceneManagement; // 정상 출격 준비 씬 진입
using UnityEngine.UI; // 실제 준비 메뉴의 출격 버튼
using static ProjectG.Tests.FlightStoryPrologueFlowTests; // 프롤로그·1장 첫 임무의 실제 흐름과 공통 시험

namespace ProjectG.Tests // 1장 후반의 실제 엔진 회귀
{
    public sealed class FlightStoryObservatoryPlayTests // 방어와 비전투 후속 장면의 검증
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic; // 현재 Unity 시험 어셈블리의 비공개 필드 조회

        [Test] // 정상 임무 메뉴가 사용하는 프리팹 경로
        public void ObservatoryStageHasAPlayableBinding() // 관측소 출격의 실제 제작 여부
        {
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-1-2"); // 실제 출격 경로의 관측소 에셋
            Assert.That(prefab, Is.Not.Null, "관측소 출격 프리팹"); // 제1장 후반의 플레이 가능 자산
            Component binding = prefab.GetComponent("FlightStoryStageBinding"); // 원문 장면과 물리 목표의 연결
            Assert.That(binding, Is.Not.Null); // 실제 장면 제작자의 공용 출격 바인딩
            var waves = (Array)Value(binding, "waves"); // 유한 출현의 물리 경로
            Vector3[] attackPoints = waves.Cast<object>().SelectMany(wave => (Transform[])Value(wave, "combatPoints")).Select(point => point.position).ToArray(); // 동시에 보일 수 있는 별도 교전 위치
            Assert.That(attackPoints.Distinct().Count(), Is.EqualTo(10), "중첩되지 않는 관측소 교전 위치"); // 같은 위치에 겹쳐 보이는 접근 개체 방지
            Assert.That(File.Exists(Path.Combine(Application.dataPath, "Scenes", "SampleScene.unity")), Is.False); // 배포 경로와 별개로 제거한 기본 씬
        }

        internal static IEnumerator PlayUnlockedAndSettle(object store, Func<object> reload) // 첫 임무의 실제 저장 기록에서 이어지는 관측소 전체 흐름
        {
            yield return Launch(); // 정상 준비 화면에서 관측소를 선택
            Component director = Director(); // 관측소 임무의 실제 출격 제어기
            Component trial = Trial(); // 실제 프리팹의 현장 확인과 작업 시계
            Transform pilot = Pilot(); // 시험 중 조작을 입력할 실제 조종사
            Assert.That(Scene(director), Is.EqualTo("C01-S04")); // 첫 출격은 방어부터 진입
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 교신 전 전투 참여 기록 없음
            var ship = (Component)trial.GetType().GetField("transport", Fields).GetValue(trial); // 같은 출격의 선박 보호 몸체
            var platform = (Component)trial.GetType().GetField("platform", Fields).GetValue(trial); // 선박과 분리된 보호 몸체
            var radio = (Transform)trial.GetType().GetField("radio", Fields).GetValue(trial); // 실제 수송선 접근 허가 지점
            var dock = (Transform)trial.GetType().GetField("berth", Fields).GetValue(trial); // 24wu 운항 끝점
            Assert.That(Vector3.Distance(ship.transform.position, dock.position), Is.EqualTo(24f).Within(.01f)); // 시트의 수송선 거리
            Vector3 course = dock.position - ship.transform.position; // 현재 시험 배치의 실제 중앙 항로
            Physics.SyncTransforms(); // 현재 플레이 씬의 모든 물리 좌표 반영
            Assert.That(Physics.CheckCapsule(ship.transform.position, dock.position, (float)Value(ship, "Radius"), 1 << 8, QueryTriggerInteraction.Ignore), Is.False); // 하늘섬 씬에서 선체의 실제 운항 여유
            Assert.That(course.z, Is.GreaterThan(0f)); // 시트의 진행 방향과 설치 지점 관계
            MethodInfo target = director.GetType().GetMethod("Protection"); // 현재 출격의 독립 보호 모델 조회
            object shipBudget = target.Invoke(director, new[] { Value(ship, "TargetId") }); // 수송선 내구 모델
            object platformBudget = target.Invoke(director, new[] { Value(platform, "TargetId") }); // 설치 기반 내구 모델
            Assert.That(Value(shipBudget, "Durability"), Is.EqualTo(180d)); // 수송선의 원문 초기 최대 내구
            Assert.That(Value(platformBudget, "Durability"), Is.EqualTo(180d)); // 설치 기반의 독립 초기 최대 내구
            Assert.That(ReferenceEquals(shipBudget, platformBudget), Is.False); // 단일 내구로 합쳐지는 회귀 차단
            pilot.position = radio.position; // 교신을 확인할 실제 거리로 이동
            Vector3 waiting = ship.transform.position; // 참여 기록이 쓰이기 전의 대기 위치
            trial.GetType().GetMethod("AdvanceDefense", Fields).Invoke(trial, new object[] { director, true, .5f }); // F 입력과 같은 실제 교신 진입점
            Assert.That(ship.transform.position, Is.EqualTo(waiting), "실제 교전 전 수송선 대기"); // 참여 기록이 지연될 때 선박의 조기 이동 방지
            string run = null; // 관측소 방어 출격의 단일 저장 ID
            var seen = new System.Collections.Generic.HashSet<Component>(); // 이전 배치와 새 배치의 실제 개체 구분
            Component[] firstWave = null; // 이탈까지 살아 있는 첫 배치
            Component[] secondWave = null; // 첫 배치와 함께 남아 있는 두 번째 배치
            for (int wave = 1; wave <= 5; wave++) // 지정된 두 개체의 유한 배치 다섯 회
            {
                int waveNumber = wave; // 현재 배치를 검증할 안정된 반복 번호
                Component[] foes = Array.Empty<Component>(); // 실제 살아 있는 현재 배치
                yield return Until(() =>
                {
                    foes = Enemies("E-OBS").Where(unit => (bool)Value(unit, "CanThreaten") && !seen.Contains(unit)).ToArray(); // 이번 배치의 새 접근 개체
                    Assert.That((int)Value(director, "ActiveCount"), Is.LessThanOrEqualTo(4)); // 이탈 중인 개체까지 포함한 동시 생존 상한
                    return (int)Value(director, "WaveCount") == waveNumber && foes.Length == 2; // 현재 배치의 두 실제 개체 확인
                }, $"관측소 배치 {wave}"); // 원문 유한 배치가 실제로 실행되는 조건
                seen.UnionWith(foes); // 다음 배치의 신규 개체에서 제외
                run ??= (string)Value(store, "PendingId"); // 첫 실제 조우에서 시작한 새 출격
                Assert.That(run, Is.Not.Null.And.Not.Empty); // 전투 참여 기록이 실제로 생긴 상태
                Assert.That(Value(store, "PendingId"), Is.EqualTo(run)); // 다섯 배치가 같은 출격에 속하는 조건
                yield return new WaitForSeconds(2.2f); // 실제 진입과 초기 보호 시간 경과
                if (wave == 1) // 첫 배치에서 설치 작업의 일시 중지와 재개 확인
                {
                    firstWave = foes; // 처치 없이 출현 위치를 벗어날 첫 배치
                    yield return Until(() => (float)Value(trial, "InstallationSeconds") > 1f, "수송선 도착 뒤 실제 설치 작업"); // 보호된 접근 이후에만 시작하는 설치 시계
                    float first = (float)Value(trial, "InstallationSeconds"); // 위협 구역 진입 전의 보존 작업량
                    Vector3 initial = foes[0].transform.position; // 적의 정상 시나리오 배치 위치
                    foes[0].transform.position = platform.transform.position + Vector3.right * 3f; // 설치 반경에 들어온 실제 접근 개체
                    yield return new WaitForSeconds(.5f); // 위험이 남아 있는 동안의 작업 시간
                    Assert.That((float)Value(trial, "InstallationSeconds"), Is.LessThanOrEqualTo(first + .05f)); // 구역 점유 중 작업 일시 중지
                    foes[0].transform.position = initial; // 같은 개체가 설치 구역 밖으로 복귀
                    yield return Until(() => (float)Value(trial, "InstallationSeconds") > first + .2f, "설치 작업 보존 후 재개"); // 누적값의 지속과 안전 확보 뒤 재개
                }
                else if (wave == 2) // 첫 배치가 살아 있는 동안 도착하는 두 번째 배치
                {
                    secondWave = foes; // 첫 배치와 동시에 살아 있는 시나리오 유지
                    Assert.That((int)Value(director, "ActiveCount"), Is.EqualTo(4)); // 두 배치가 살아 있는 상한 상태
                }
                else // 이탈이 확인된 뒤 들어오는 나머지 배치
                {
                    if (wave == 3) // 동시 개체가 포화된 뒤 최초로 열린 새 배치
                    {
                        Assert.That(firstWave.All(unit => (bool)Value(unit, "HasExited")), Is.True); // 이탈 이동 중에 세 번째 배치의 조기 진입 차단
                        foreach (Component foe in secondWave) // 실제로 살아 있는 두 번째 배치의 전투
                        {
                            Hit(foe, 10000); // 기존 전투가 사용하는 동일 피해 진입점
                        }
                    }
                    foreach (Component foe in foes) // 실제 배치 중 현재 지정 목표만 처리
                    {
                        Hit(foe, 10000); // 기존 전투가 사용하는 동일 피해 진입점
                    }
                }
            }
            yield return RequestAdvance(director); // 설치 담당자와 마지막 배치를 확인하기 전 조기 진행
            Assert.That(Scene(director), Is.EqualTo("C01-S04")); // 방어·설치 전 다음 장면 진입 차단
            Assert.That(Value(store, "PendingId"), Is.EqualTo(run)); // 같은 미정산 출격 유지
            yield return Until(() => ((string)Value(trial, "CurrentTask") ?? string.Empty).Contains("설치 담당자 완료"), "설치 60초와 다섯 배치의 처치 또는 안전 이탈"); // 실제 조우가 모두 해결된 뒤에만 열리는 설치 확인
            Assert.That(Value(trial, "InstallationSeconds"), Is.EqualTo(60f)); // 안전하게 일한 60초 수치
            Assert.That(Value(Value(director, "Attempt"), "NormalCount"), Is.EqualTo(8)); // 생존 이탈한 두 개체는 처치 보상에서 제외
            ConfirmSequence(trial, pilot, "installation"); // 설치 완료 응답과 당일 항로 기록
            yield return RequestAdvance(director); // 실제 C01-S04의 방어 정산 경계
            Assert.That(Scene(director), Is.EqualTo("C01-S05")); // 정산 뒤 후속 장치 확인
            Assert.That(Value(store, "PendingId"), Is.Null.Or.Empty); // 실제 방어전의 확정 영수증
            var progress = Value(store, "StoryProgress"); // 정산 직후 실제 영구 스토리 진행
            CollectionAssert.Contains((string[])Value(progress, "SceneEvents"), "EV_C01_S04_COMPLETE"); // 방어와 설치가 영구 저장된 상태
            CollectionAssert.DoesNotContain((string[])Value(progress, "CompletedMissions"), "M-1-2"); // 정찰이 남은 임무에서 조기 2장 해금 방지
            AssertChapterTwoUnlocked(store, false); // C01-S06 전 2장 잠금
            int gold = (int)Value(store, "Gold"); // 이미 확정된 방어 보상
            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 전투 씬을 실제 닫기
            store = reload(); // 동일한 격리 저장 파일을 실제로 다시 열기
            yield return Launch(); // 저장 후 정상 출격 메뉴에서 해당 임무 다시 선택
            director = Director(); // 새 씬의 독립적인 실제 출격 진행기
            trial = Trial(); // 재시작한 관측소 후속 장면
            pilot = Pilot(); // 복구한 안전 경로의 실제 조종사
            Assert.That(Scene(director), Is.EqualTo("C01-S05")); // 안전 체크포인트부터 재개
            Assert.That(Enemies("E-OBS"), Is.Empty); // 정산한 방어전의 중복 웨이브 금지
            Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 저장 재시작의 중복 보상 없음
            ConfirmSequence(trial, pilot, "calibration"); // 실제 장치 확인과 관측값 대조
            yield return RequestAdvance(director); // 안전 체크포인트에 외곽 섬 정찰 기록
            Assert.That(Scene(director), Is.EqualTo("C01-S06")); // 외곽 섬 정찰의 실제 시작
            ConfirmSequence(trial, pilot, "survey"); // 경계 밖에서 실행하는 정찰과 합류 요청
            var boundary = (Collider)trial.GetType().GetField("restrictedIsland", Fields).GetValue(trial); // 무단 진입을 확인하는 실제 경계
            pilot.position = boundary.bounds.center; // 확인을 마친 뒤 금지 영역에 침입한 상황
            yield return new WaitForSeconds(.1f); // 실제 비행 프레임에서 경계 점유 갱신
            yield return RequestAdvance(director); // 안전과 무관한 이전 증거만으로 최종 진행 시도
            Assert.That(Value(director, "Finished"), Is.False, "금지 영역 침범 뒤 정찰 증거 재확인"); // 정찰과 2장 해금의 경계 유지
            ConfirmSequence(trial, pilot, "survey"); // 경계 밖에서 새로 확인한 실제 정찰
            yield return RequestAdvance(director); // 임무 마지막 장면의 실제 저장
            Assert.That(Value(director, "Finished"), Is.True); // C01-S06에서만 임무 전체 완료
            CollectionAssert.Contains((string[])Value(Value(store, "StoryProgress"), "CompletedMissions"), "M-1-2"); // 스토리 임무 전체 완료의 영구 기록
            AssertChapterTwoUnlocked(store, true); // 1장 전체 완료로 2장 접근 조건 충족
            Assert.That(Value(store, "Gold"), Is.EqualTo(gold)); // 안전 후속 장면의 중복 보상 금지
        }

        private static IEnumerator Launch() // 관측소의 일반적인 사용자 출격 경로
        {
            if (SceneManager.GetActiveScene().name != "FlightSortieBriefing") // 실제 출격 준비 화면을 열어야 하는 경우
            {
                yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 기존 정상 씬 전환
            }
            yield return null; // 실제 메뉴가 준비되는 프레임
            Transform briefing = GameObject.Find("SortieBriefing").transform; // 정상 출격 준비 메뉴
            briefing.Find("Ready/OpenStory").GetComponent<Button>().onClick.Invoke(); // 기존 본편 메뉴 열기
            briefing.Find("StoryMissionMenu/Mission3").GetComponent<Button>().onClick.Invoke(); // 카탈로그의 관측소 임무 선택
            Button start = briefing.Find("StoryMissionMenu/Launch").GetComponent<Button>(); // 실제 관측소 출격 버튼
            Assert.That(start.interactable, Is.True, "1장 첫 임무 완료로 해금된 관측소 출격"); // 사용자와 같은 임무 해금 경계
            start.onClick.Invoke(); // 정상 사용자 출격 입력
            yield return Until(() => Director() != null && (bool)Value(Director(), "Ready"), "관측소 실제 출격"); // Unity 씬의 바인딩 초기화 대기
            yield return null; // 작업 위치가 해당 장면에 표시되는 프레임
        }

        private static Component Trial() => UnityEngine.Object.FindFirstObjectByType(GameType("FlightStoryObservatoryTrial")) as Component; // 실제 출격에 생성된 관측소 객체

        private static Transform Pilot() // 실제 비행체와 시험 입력만 분리
        {
            var pilot = UnityEngine.Object.FindFirstObjectByType(GameType("FlightPilotVitals")) as Component; // 현재 실제 비행체
            ((Behaviour)pilot.GetComponent("FirstFlightController")).enabled = false; // 시험 지점으로 지정한 비행 위치 유지
            return pilot.transform; // 현장 접근 위치를 확인할 실제 비행체 좌표
        }

        private static void ConfirmSequence(Component trial, Transform pilot, string queue) // 정상 F 확인과 같은 거리·근거 판정
        {
            Type type = trial.GetType(); // 실제 관측소 현장 작업의 실행 자료형
            var points = (Array)type.GetField(queue, Fields).GetValue(trial); // 원문에 연결된 순서의 시험 확인 지점
            MethodInfo confirm = type.GetMethod("Confirm", Fields); // 실제 F 입력이 호출하는 같은 현장 처리
            FieldInfo step = type.GetField("step", Fields); // 현장 순서의 공개되지 않는 현재 상태
            foreach (object point in points) // 해당 장면의 필수 확인을 순서대로 실행
            {
                int before = (int)step.GetValue(trial); // 현재까지 실제로 확인한 지점 수
                var focus = (Transform)point.GetType().GetField("focus").GetValue(point); // 해당 관측의 물리적 지점
                pilot.position = focus.position; // 같은 거리 조건에서 실제 확인
                confirm.Invoke(trial, new[] { point, (object)true }); // 실제 위치를 이용한 F 확인
                Assert.That(step.GetValue(trial), Is.EqualTo(before + 1), focus.name); // 현재 근거가 정확히 한 번 열린 결과
            }
        }

        private static void AssertChapterTwoUnlocked(object store, bool expected) // 정상 임무 메뉴의 제2장 선행 조건 확인
        {
            Type selection = GameType("FlightStorySelection"); // 실제 메뉴와 같은 출격 해금 자료형
            object catalog = selection.GetProperty("Catalog", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null); // 메인 스토리의 실제 시트 카탈로그
            object stage = catalog.GetType().GetMethod("Stage").Invoke(catalog, new object[] { "M-2-1" }); // 다음 장의 최초 비전투 임무
            Assert.That(stage, Is.Not.Null); // 현재 시점에 실제 등록된 제2장 구간
            object unlocked = selection.GetMethod("IsUnlocked", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new[] { stage, Value(store, "StoryProgress") }); // 동일한 실제 선행 임무 판정
            Assert.That(unlocked, Is.EqualTo(expected)); // 정찰 이전 잠금과 전체 완료 뒤 해금 상태
        }
    }
}
