using System; // Unity 실행 자료형과 임시 경로 식별
using System.Collections; // PlayMode 장면과 프레임 대기
using System.IO; // 실제 재시작에 사용할 격리 저장 파일
using System.Linq; // 명단·정산·현재 적 조회
using System.Reflection; // 게임에 연결된 실제 구성 조회
using NUnit.Framework; // 정산과 현장 흐름 확인
using UnityEngine; // 실제 시험 장면과 이동 거리
using UnityEngine.SceneManagement; // 진입 경로와 안전 재시작 시험
using UnityEngine.TestTools; // PlayMode 실행과 정리
using UnityEngine.UI; // 실제 출격 준비 메뉴 버튼

namespace ProjectG.Tests // 프롤로그 정산과 다음 장 연결 시험
{
    public sealed class FlightStoryPrologueFlowTests // 실제 프롤로그 출격의 단계별 회귀
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic; // 실제 런타임의 장면 생산자 확인
        private const BindingFlags StaticHidden = BindingFlags.Static | BindingFlags.NonPublic; // 시험용 격리 프로필 연결
        internal static Type GameType(string name) => Type.GetType("ProjectG." + name + ", Assembly-CSharp", true); // 정상 런타임 어셈블리 자료형
        internal static object Value(object value, string name) // 게임 저장과 임무의 실제 필드 또는 속성 조회
        {
            Type type = value.GetType(); // 실행 중인 자료형
            PropertyInfo property = type.GetProperty(name, BindingFlags.Public | Hidden); // 저장 API와 임무 상태 속성
            return property != null ? property.GetValue(value) : type.GetField(name, BindingFlags.Public | Hidden).GetValue(value); // 원문 진행 사본의 필드도 동일하게 조회
        }
        internal static string Scene(object director) => (string)Value(Value(director, "Attempt"), "CurrentSceneId"); // 그 출격에서 실제 진행한 장면
        internal static Component Director() => UnityEngine.Object.FindFirstObjectByType(GameType("FlightStoryDirector")) as Component; // 실제 출격에서 활성화된 진행기

        [UnityTest] // 실제 준비 메뉴부터 새 스토리 출격과 재시작 검증
        public IEnumerator PrologueTrialResumesWithoutCombatAndUnlocksChapterOne() // 저지·인계·정산·안전 서사 뒤 1장 진입
        {
            string folder = Path.Combine(Path.GetTempPath(), "project-g-prologue-" + Guid.NewGuid().ToString("N")); // 사용자 저장과 분리된 시험 폴더
            string file = Path.Combine(folder, "progress.json"); // 정상 저장 계층이 작성하는 파일
            Directory.CreateDirectory(folder); // 이 시험의 고유한 디렉터리
            FieldInfo current = GameType("FlightProgress").GetField("current", StaticHidden); // 이전 프로필의 소유 상태
            object original = current.GetValue(null); // 전체 시험 뒤 되돌릴 기존 프로필
            IDisposable isolated = (IDisposable)Activator.CreateInstance(GameType("FlightProgressStore"), file); // 실제 파일을 쓰는 격리 프로필
            float previousCapture = Time.captureDeltaTime; // 기존 PlayMode 공통 시계
            try // 씬 재시작과 저장 소유권의 정리 보장
            {
                current.SetValue(null, isolated); // 정상 게임이 현재 시험 프로필을 사용
                Time.captureDeltaTime = .05f; // 독립 시험의 고정 20Hz 시뮬레이션
                yield return LaunchPrologue(); // 실제 준비 메뉴에서 Unity 출격 클릭
                Component director = Director(); // 실제 시작된 프롤로그 진행기
                Assert.That(Scene(director), Is.EqualTo("P-S01")); // 첫 관측 체크포인트 진입
                Component field = UnityEngine.Object.FindFirstObjectByType(GameType("FlightStoryPrologueTrial")) as Component; // 실제 프리팹의 현장 생산자
                var pilot = UnityEngine.Object.FindFirstObjectByType(GameType("FlightPilotVitals")) as Component; // 실제 비행체의 현장 위치
                ((Behaviour)pilot.GetComponent("FirstFlightController")).enabled = false; // 시험이 지정한 지역 좌표 유지
                Transform Find(string name) => field.GetComponentsInChildren<Transform>(true).Single(item => item.name == name); // 실제 시험 오브젝트의 명시한 이름
                Transform ship = Find("구조선"); // 프롤로그 전체에서 승계하는 선박
                Transform dock = Find("구조선 접근 지점"); // 원문의 24wu 접근 종점
                Transform safe = Find("구조선 안전 도착 지점"); // 원문의 60wu 안전 도착 위치
                yield return RequestAdvance(director); // 현장 확인 전 진행 시도
                Assert.That(Scene(director), Is.EqualTo("P-S01")); // 관측 없이 다음 장면 진입 차단
                yield return CompleteFields(field, pilot.transform, "observation"); // 실제 거리와 단계에서 관측 증거 발행
                yield return RequestAdvance(director); // 준비된 다음 장면 요청
                Assert.That(Scene(director), Is.EqualTo("P-S02")); // 실제 관측 장면 저장 후 진입
                Assert.That(Value(isolated, "PendingId"), Is.Null.Or.Empty); // 안전 관측의 보상 없음
                yield return CompleteFields(field, pilot.transform, "response"); // 위치 전달과 첫 유한 웨이브 시작
                pilot.transform.position = Find("구조선 대기 지점").position + Vector3.back * 8f; // 적의 출현 거리 확보
                for (int wave = 1; wave <= 2; wave++) // 두 번만 등장하는 실제 웨이브
                {
                    Component[] foes = Array.Empty<Component>(); // 이번 배치에 아직 위협이 유지된 적
                    yield return Until(() => { foes = Enemies("E-AIM").Where(enemy => (bool)Value(enemy, "CanThreaten")).ToArray(); return foes.Length == 2; }, $"E-AIM 웨이브 {wave}"); // 실제 출사와 유한 개체 수 검증
                    yield return new WaitForSeconds(2.1f); // 진입 중 무적 시간 경과
                    foreach (Component foe in foes) // 배치된 적만 실제 피해 처리
                    {
                        Hit(foe, 10000); // 배치를 고정한 시험용 정상 피해 진입점
                    }
                }
                yield return Until(() => ship.position == dock.position, "구조선 24wu 접근"); // 구조선의 실제 이동과 안전 대기
                string id = (string)Value(isolated, "PendingId"); // 첫 교전에서 발급한 동일 출격 번호
                Assert.That(id, Is.Not.Null.And.Not.Empty); // 실제 전투 참여 저장
                yield return RequestAdvance(director); // 프롤로그 내부 구조 단계 진행
                Assert.That(Scene(director), Is.EqualTo("P-S03")); // 창고 위협 정리 뒤 실제 구조
                yield return CompleteFields(field, pilot.transform, "handoff"); // 아동과 관리인의 실제 개별 이동과 인계
                yield return RequestAdvance(director); // 같은 출격의 연속 호위 구간
                Assert.That(Scene(director), Is.EqualTo("P-S04")); // 인계 이후 대형 위협 진입
                Assert.That(Value(isolated, "PendingId"), Is.EqualTo(id)); // 인계가 새 출격으로 분리되지 않는 조건
                pilot.transform.position = dock.position + Vector3.back * 17f; // 보스 출현 간격과 실제 구조선 경로 확보
                Component boss = null; // 실제로 배치될 비살상 대형 적
                yield return Until(() => (boss = Enemies("B-PROLOGUE").SingleOrDefault()) != null, "대형 마물 출현"); // 원문의 지정 좌표가 실제로 사용 가능한 상태
                yield return new WaitForSeconds(1.6f); // 대형 마물의 초기 피해 보호 기간
                foreach (int limit in new[] { 1000, 500, 0 }) // 정해진 비살상 저지 경계
                {
                    Hit(boss, 10000); // 정상 피해가 단계 경계를 넘지 않는지 검사
                    Assert.That(Value(boss, "GaugeHealth"), Is.EqualTo(limit)); // 그 단계의 실제 저지 게이지
                    yield return new WaitForSeconds(1f); // 원문의 단계 전환 보호 시간
                }
                Assert.That(Value(boss, "IsSuppressed"), Is.True); // 마물 저지 상태
                Assert.That(Value(boss, "HasExited"), Is.False); // 아직 선체 안전 도착 전인 마물
                yield return RequestAdvance(director); // 게이지 0만으로 조기 정산 시도
                Assert.That(Scene(director), Is.EqualTo("P-S04")); // 물리 도착과 응답 전 정산 차단
                Assert.That(Value(isolated, "PendingId"), Is.EqualTo(id)); // 기존 미정산 출격의 유지
                yield return Until(() => ship.position == safe.position, "구조선 실제 60wu 이동"); // 측정된 선박 안전 도착 검증
                yield return Until(() => (bool)Value(boss, "HasExited"), "선체 도착 뒤 마물 이탈"); // 영향 없이 생존 이탈
                Assert.That(Value(boss, "IsSuppressed"), Is.True); // 안전 공역 진입 뒤에도 비살상 상태 유지
                Assert.That(Value(Value(director, "Attempt"), "FinalCount"), Is.Zero); // 선장과 의료 인계 전에 정산 계수 없음
                yield return Until(() => ((string)Value(field, "CurrentTask") ?? string.Empty).Contains("선장"), "이탈 이후 선장 응답 개방"); // 실제 이탈 근거 발행을 확인
                yield return CompleteFields(field, pilot.transform, "escort"); // 실제 선장의 답과 의료 인계
                yield return RequestAdvance(director); // 원문 P-S04의 정산 경계
                Assert.That(Scene(director), Is.EqualTo("P-S05")); // 전투 성공 뒤 안전 조사 진입
                Assert.That(Value(isolated, "PendingId"), Is.Null.Or.Empty); // 같은 출격의 원자 정산 완료
                int gold = (int)Value(isolated, "Gold"); // 안전 구간 재시작 전 이미 지급된 재화
                Assert.That(gold, Is.GreaterThanOrEqualTo(600)); // 실제 파일에 저장된 기초 성공 보상
                yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 실제 출격 종료의 준비 화면
                isolated.Dispose(); // 재실행처럼 기존 파일 소유권 해제
                isolated = (IDisposable)Activator.CreateInstance(GameType("FlightProgressStore"), file); // 디스크에서 정산과 체크포인트 실제 재읽기
                current.SetValue(null, isolated); // 다음 출격은 다시 읽은 값 사용
                yield return LaunchPrologue(); // 기존 체크포인트에서 안전 서사만 재진입
                director = Director(); // 새 Unity 씬의 독립 진행기
                Assert.That(Scene(director), Is.EqualTo("P-S05")); // 마물 재생성과 전투 재복구 방지
                Assert.That(Enemies("B-PROLOGUE"), Is.Empty); // 대형 위협의 중복 생성 방지
                field = UnityEngine.Object.FindFirstObjectByType(GameType("FlightStoryPrologueTrial")) as Component; // 복구된 후속 현장
                pilot = UnityEngine.Object.FindFirstObjectByType(GameType("FlightPilotVitals")) as Component; // 복구한 실제 조종사
                ((Behaviour)pilot.GetComponent("FirstFlightController")).enabled = false; // 시험 지점의 직접 선택 허용
                foreach (string sequence in new[] { "glyph", "reunion", "departure" }) // 문양 관측과 대피소, 실제 조사 출발
                {
                    yield return CompleteFields(field, pilot.transform, sequence); // 원문 현장의 실제 접근과 확인
                    yield return RequestAdvance(director); // 다음 안전 체크포인트 처리
                }
                object progress = Value(isolated, "StoryProgress"); // 스토리 진행 사본
                CollectionAssert.Contains((string[])Value(progress, "CompletedMissions"), "M-P-1"); // P-S07에서만 끝난 전체 임무
                Assert.That(Value(isolated, "Gold"), Is.EqualTo(gold)); // 안전 조사와 출발의 중복 보상 없음
                yield return FlightStoryChapterOnePlayTests.PlayUnlockedChapterAndSettle(isolated, gold); // 실제 프롤로그 저장으로 해금된 1장 임무 검증
                yield return FlightStoryObservatoryPlayTests.PlayUnlockedAndSettle(isolated, ReloadStore); // 관측소 정산 뒤 안전 장면 재진입과 2장 해금
                yield return FlightStoryChapterTwoPlayTests.PlayUnlockedAndSettle(isolated, ReloadStore); // 제2장 비전투 조사와 저지·분리 대피·안전 재개
                yield return FlightStoryChapterThreeConvoyPlayTests.PlayAndSettle(isolated, ReloadStore); // 제3장 실제 보급선과 구조선의 편도·귀환 호위
                yield return FlightStoryChapterThreeStabilizationTests.PlayAndSettle(isolated, ReloadStore); // 별도 안정화 방어와 안전 저장 재개
                yield return FlightStoryChapterFourEntryPlayTests.PlayAndComplete(isolated); // 실제 첫 이세계 방문과 네리사 통행 허가
                yield return FlightStoryChapterFourWaterwayPlayTests.PlayAndSettle(isolated, ReloadStore); // 유리수로 안전 격리와 독립 정산·현지 조사

                object ReloadStore() // 실제 저장 파일을 닫았다 다시 읽는 동일 시험 경로
                {
                    isolated.Dispose(); // 현재 게임 프로필의 파일 닫기
                    isolated = (IDisposable)Activator.CreateInstance(GameType("FlightProgressStore"), file); // 같은 파일에서 복원한 실제 저장
                    current.SetValue(null, isolated); // 정상 게임이 참조할 복원된 프로필
                    return isolated; // 새 게임 화면에서 읽을 사이의 동일 프로필
                }
            }
            finally // 사용자 프로필과 가상 장치 원상 복구
            {
                Time.captureDeltaTime = previousCapture; // PlayMode 공통 시계 반환
                current.SetValue(null, original); // 이전 저장의 소유권 보존
                isolated.Dispose(); // 시험 저장 파일 핸들 정리
                File.Delete(file); // 이 시험에서 만든 격리 저장 삭제
                File.Delete(file + ".lock"); // 이 시험 파일의 잠금 파일 정리
            }
        }

        private static IEnumerator LaunchPrologue() // 실제 출격 준비 버튼에서 프롤로그 진행
        {
            if (SceneManager.GetActiveScene().name != "FlightSortieBriefing") // 준비 씬이 필요한 초기 상태
            {
                yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 기존 Unity 편성 화면
            }
            yield return null; // 기존 화면이 버튼을 만들 때까지 대기
            Transform briefing = GameObject.Find("SortieBriefing").transform; // 현재 씬의 실제 편성 오브젝트
            briefing.Find("Ready/OpenStory").GetComponent<Button>().onClick.Invoke(); // 사용자가 여는 본편 메뉴
            briefing.Find("StoryMissionMenu/Mission1").GetComponent<Button>().onClick.Invoke(); // 이전 검증이 남긴 임무 선택에서 프롤로그로 복귀
            var launch = briefing.Find("StoryMissionMenu/Launch").GetComponent<Button>(); // 첫 임무의 실제 출격 버튼
            GameObject prefab = Resources.Load<GameObject>("StoryBindings/ST-P-1"); // 실제 출격 경로가 읽는 동일 애셋
            Component binding = prefab.GetComponent("FlightStoryStageBinding"); // 실제 저장본의 현재 연결
            object catalog = GameType("FlightStorySelection").GetProperty("Catalog", StaticHidden).GetValue(null); // 메뉴가 사용하는 원문 카탈로그
            var issues = (string[])binding.GetType().GetMethod("Validate").Invoke(binding, new[] { catalog }); // 실패 시 제작 상태의 정확한 오류 확인
            Assert.That(launch.interactable, Is.True, $"검수된 프롤로그만 실제 출격 {launch.GetComponentInChildren<Text>().text} {string.Join(" / ", issues)}"); // 잠긴 이유와 제작 결과 보고
            launch.onClick.Invoke(); // 정상 출격 씬 전환 경로 호출
            yield return Until(() => Director() != null && (bool)Value(Director(), "Ready"), "프롤로그 출격 시작"); // 카탈로그와 프리팹의 런타임 결합
            yield return null; // 해당 현장의 첫 프레임 진입
        }

        private static IEnumerator CompleteFields(Component field, Transform pilot, string name) // 실제 상호작용과 거리에 근거한 시험 통과
        {
            Type type = field.GetType(); // 실제 프리팹에 붙은 현장 제어기
            var items = (Array)type.GetField(name, Hidden).GetValue(field); // 해당 장면의 실제 확인 작업
            FieldInfo step = type.GetField("step", Hidden); // 정상 작업의 현재 순서
            MethodInfo advance = type.GetMethod("Advance", Hidden); // F 입력이 호출하는 같은 실행 메서드
            for (int index = 0; index < items.Length; index++) // 생략 없이 모든 실제 확인 지점 실행
            {
                object item = items.GetValue(index); // 원문에 맞춰 배치한 실제 대상
                Type itemType = item.GetType(); // 직렬화 현장 작업의 타입
                var focus = (Transform)itemType.GetField("focus").GetValue(item); // 고정 작업 기준
                var person = (Transform)itemType.GetField("person").GetValue(item); // 이동하는 주민의 실제 위치
                Transform target = person == null ? focus : person; // 실제 확인에 쓰일 대상
                for (int tick = 0; (int)step.GetValue(field) == index && tick < 54; tick++) // 각 작업의 물리 완료까지 제한된 반복
                {
                    pilot.position = target.position; // 실제 시험 입력의 해당 위치 접근
                    advance.Invoke(field, new object[] { item, pilot.position, tick == 0, .25f }); // F 입력과 실제 거리·유지 시간 전달
                }
                Assert.That(step.GetValue(field), Is.EqualTo(index + 1), target.name); // 개별 증거의 실행 확인
                yield return null; // 실제 담당자와 진행기 상태 반영
            }
        }

        internal static IEnumerator RequestAdvance(Component director) // 게임 HUD가 호출하는 진행 요청 경로
        {
            director.GetType().GetMethod("RequestAdvance").Invoke(director, null); // 동일한 현장 증거와 체크포인트 판정
            yield return null; // 실제 진행기의 프레임 처리
            yield return null; // 다음 장면이 작업 위치를 초기화할 시간
        }

        internal static IEnumerator Until(Func<bool> condition, string activity) // 시뮬레이션이 실제 조건에 도달할 때까지 대기
        {
            for (int frame = 0; frame < 2200 && !condition(); frame++) // 요청된 외부 조건을 검사하는 유한 대기
            {
                yield return null; // 현재 Unity 프레임의 정상 이동과 저장
            }
            Assert.That(condition(), Is.True, activity); // 완료로 기록할 수 있는 정확한 Unity 결과
        }

        internal static Component[] Enemies(string id) => UnityEngine.Object.FindObjectsByType(GameType("FlightStoryCombatant"), FindObjectsSortMode.None).Cast<Component>().Where(enemy => (string)Value(enemy, "ProfileId") == id).ToArray(); // 실제 등장한 해당 위협만 조회

        internal static void Hit(Component combatant, int damage) // 실제 적 생명체의 공개 피해 경로
        {
            object enemy = Value(combatant, "Enemy"); // 현재 전투 수치가 연결된 실제 적
            enemy.GetType().GetMethod("ReceiveHit").Invoke(enemy, new object[] { damage }); // 기존 공격이 사용하는 피해 메서드
        }
    }
}
