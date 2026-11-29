using System; // 기본 자료형과 예외
using System.Collections; // 기본 코드 참조
using System.Reflection; // 기본 코드 참조
using NUnit.Framework; // 기본 코드 참조
using UnityEngine; // 기본 코드 참조
using UnityEngine.SceneManagement; // 기본 코드 참조
using UnityEngine.TestTools; // 기본 코드 참조

namespace ProjectG.Tests // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryCombatPlayTests // 전투 자료형
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic; // 표시 값

        [UnityTest] // 데이터 변환 및 형식 선언
        public IEnumerator NonlethalGaugeSuppressesWithoutAnyDefeatedEvent() // 비살상 게이지 이벤트 처리
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/FlightPrototype.unity"); // 장면 처리
            yield return null; // 스토리 씬 연결 처리
            GameObject pilot = GameObject.Find("Player"); // 조종사 값 구성
            if (pilot == null) // 조종사 조건 확인
                pilot = UnityEngine.Object.FindFirstObjectByType(Type.GetType("ProjectG.FlightPilotVitals, Assembly-CSharp", true)) is Component found ? found.gameObject : null; // 조종사 값 갱신
            Component vitals = pilot.GetComponent("FlightPilotVitals"); // 조종사 값 구성
            ((Behaviour)pilot.GetComponent("FlightWeapon")).enabled = false; // 조종사 값 구성
            ((Behaviour)GameObject.Find("EnemyEncounter").GetComponent("FlightEnemyEncounter")).enabled = false; // 스토리 씬 연결 값 구성
            Component template = GameObject.Find("GlassfinEnemy").GetComponent("FlightEnemy"); // 스토리 씬 연결 값 구성
            Component pool = FindThreatPool(); // 실제 씬의 공유 적탄 풀
            Type adapter = Type.GetType("ProjectG.FlightStoryCombatant, Assembly-CSharp", true); // 유형 값 구성
            var anchor = new GameObject("StoryTestAnchor"); // 스토리 씬 연결 값 구성
            anchor.transform.position = new Vector3(0, 30, 0); // 스토리 씬 연결 값 갱신
            Component actor = (Component)adapter.GetMethod("Create").Invoke(null, new object[] { template, "B-KARDEN", pool, vitals, anchor.transform, new Vector3(0, 4, 44) }); // 스토리 씬 연결 값 구성
            try // 스토리 씬 연결 처리
            {
                Component enemy = (Component)adapter.GetProperty("Enemy").GetValue(actor); // 값 값 구성
                object gauge = adapter.GetField("gauge", Hidden).GetValue(actor); // 값 값 구성
                int defeats = 0; // 스토리 씬 연결 값 구성
                Action increment = () => defeats++; // 스토리 씬 연결 결과 선택
                EventInfo defeated = enemy.GetType().GetEvent("Defeated"); // 이벤트 값 구성
                Delegate callback = MakeCallback(defeated.EventHandlerType, increment); // 이벤트 유형 값 구성
                defeated.AddEventHandler(enemy, callback); // 적 처리
                for (int phase = 0; phase < 3; phase++) // 단계 순회
                {
                    gauge.GetType().GetProperty("ProtectedUntil").GetSetMethod(true).Invoke(gauge, new object[] { 0d }); // 게이지 처리
                    enemy.GetType().GetMethod("ReceiveHit").Invoke(enemy, new object[] { 100000 }); // 적 처리
                }
                Assert.That(adapter.GetProperty("IsSuppressed").GetValue(actor), Is.True); // 값 처리
                Assert.That(enemy.GetType().GetProperty("Health").GetValue(enemy), Is.EqualTo(0)); // 적 처리
                Assert.That(enemy.GetType().GetProperty("IsCombatTarget").GetValue(enemy), Is.False); // 적 처리
                Assert.That(actor.gameObject.activeSelf, Is.True, "Karden remains alive for the rescue scene"); // 활성 처리
                Assert.That(defeats, Is.Zero, "XP/drop/energy/score consumers must remain silent"); // 스토리 씬 연결 처리
                enemy.GetType().GetMethod("ReceiveHit").Invoke(enemy, new object[] { 100000 }); // 적 처리
                actor.gameObject.SetActive(false); // 활성 처리
                actor.gameObject.SetActive(true); // 활성 처리
                Assert.That(enemy.GetType().GetProperty("Health").GetValue(enemy), Is.EqualTo(0), "same instance must not refill its gauge"); // 적 처리
                Assert.That(defeats, Is.Zero); // 스토리 씬 연결 처리
            }
            finally { UnityEngine.Object.Destroy(actor.gameObject); UnityEngine.Object.Destroy(anchor); } // 스토리 씬 연결 처리
        }

        [UnityTest] // 데이터 변환 및 형식 선언
        public IEnumerator StoryBatchRefusesPartialFansAndClearCancelsSplitChildren() // 클리어 처리
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/FlightPrototype.unity"); // 장면 처리
            yield return null; // 스토리 씬 연결 처리
            Component pool = FindThreatPool(); // 실제 씬의 공유 적탄 풀
            Type assemblyType = Type.GetType("ProjectG.FlightStoryCombatProfiles, Assembly-CSharp", true); // 유형 값 구성
            Type patternRules = assemblyType.Assembly.GetType("ProjectG.FlightStoryPatternRules"); // 패턴 규칙 값 구성
            Type shotType = assemblyType.Assembly.GetType("ProjectG.FlightStoryThreatShot"); // 유형 값 구성
            Component pilot = UnityEngine.Object.FindFirstObjectByType(assemblyType.Assembly.GetType("ProjectG.FlightPilotVitals")) as Component; // 유형 값 구성
            ((Behaviour)pilot.GetComponent("FlightWeapon")).enabled = false; // 조종사 값 구성
            ((Behaviour)GameObject.Find("EnemyEncounter").GetComponent("FlightEnemyEncounter")).enabled = false; // 스토리 씬 연결 값 구성
            pool.GetType().GetMethod("ReturnAll").Invoke(pool, null); // 유형 처리
            var fire = pool.GetType().GetMethod("TryFire", new[] { typeof(Vector3), typeof(Vector3), typeof(float), typeof(int) }); // 유형 값 구성
            for (int i = 0; i < 90; i++) // 스토리 씬 연결 순회
                fire.Invoke(pool, new object[] { new Vector3(25, 30, 0), Vector3.forward, 1f, 10 }); // 스토리 씬 연결 처리
            var ray = (IList)assemblyType.GetMethod("PatternsFor").Invoke(null, new object[] { "B-RAY" }); // 유형 값 구성
            var plans = (IEnumerable)patternRules.GetMethod("Build").Invoke(null, new[] { ray[0], (object)0 }); // 패턴 규칙 값 구성
            object shots = MakeShots(shotType, plans); // 유형 값 구성
            Assert.That(pool.GetType().GetMethod("TryFireStoryBurst", Hidden).Invoke(pool, new[] { shots }), Is.False); // 유형 처리
            Assert.That(pool.GetType().GetProperty("ActiveCount").GetValue(pool), Is.EqualTo(90)); // 값 처리
            pool.GetType().GetMethod("ReturnAll").Invoke(pool, null); // 유형 처리
            Array invalid = (Array)MakeShots(shotType, plans); // 유형 값 구성
            shotType.GetField("Direction").SetValue(invalid.GetValue(invalid.Length - 1), Vector3.zero); // 값 처리
            Assert.That(pool.GetType().GetMethod("TryFireStoryBurst", Hidden).Invoke(pool, new object[] { invalid }), Is.False); // 유형 처리
            Assert.That(pool.GetType().GetProperty("ActiveCount").GetValue(pool), Is.EqualTo(0), "invalid last shot must not leave the earlier six alive"); // 값 처리
            var varkan = (IList)assemblyType.GetMethod("PatternsFor").Invoke(null, new object[] { "B-VARKAN" }); // 유형 값 구성
            plans = (IEnumerable)patternRules.GetMethod("Build").Invoke(null, new[] { varkan[1], (object)0 }); // 스토리 씬 연결 값 갱신
            Assert.That(pool.GetType().GetMethod("TryFireStoryBurst", Hidden).Invoke(pool, new[] { MakeShots(shotType, plans) }), Is.True); // 유형 처리
            Assert.That(pool.GetType().GetProperty("ReservedStoryCount").GetValue(pool), Is.EqualTo(9)); // 값 처리
            pool.GetType().GetMethod("ReturnAll").Invoke(pool, null); // 유형 처리
            yield return new WaitForSeconds(1f); // 대기 초 처리
            Assert.That(pool.GetType().GetProperty("ActiveCount").GetValue(pool), Is.EqualTo(0)); // 값 처리
            Assert.That(pool.GetType().GetProperty("ReservedStoryCount").GetValue(pool), Is.EqualTo(0)); // 값 처리
        }

        [UnityTest] // 데이터 변환 및 형식 선언
        public IEnumerator StoryRayUsesHalfControlAndStoppedLivingTargetsCannotBeSelected() // 스토리 씬 연결 처리
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/FlightPrototype.unity"); // 장면 처리
            yield return null; // 스토리 씬 연결 처리
            Type adapter = Type.GetType("ProjectG.FlightStoryCombatant, Assembly-CSharp", true); // 유형 값 구성
            Component pilot = UnityEngine.Object.FindFirstObjectByType(adapter.Assembly.GetType("ProjectG.FlightPilotVitals")) as Component; // 유형 값 구성
            ((Behaviour)pilot.GetComponent("FlightWeapon")).enabled = false; // 조종사 값 구성
            ((Behaviour)GameObject.Find("EnemyEncounter").GetComponent("FlightEnemyEncounter")).enabled = false; // 스토리 씬 연결 값 구성
            Component template = GameObject.Find("GlassfinEnemy").GetComponent("FlightEnemy"); // 스토리 씬 연결 값 구성
            Component pool = FindThreatPool(); // 실제 씬의 공유 적탄 풀
            var anchor = new GameObject("StoryControlAnchor"); // 스토리 씬 연결 값 구성
            anchor.transform.position = Vector3.up * 30f; // 스토리 씬 연결 값 갱신
            Component ray = (Component)adapter.GetMethod("Create").Invoke(null, new object[] { template, "B-RAY", pool, pilot, anchor.transform, new Vector3(0, 4, 44) }); // 조종사 값 구성
            Component karden = (Component)adapter.GetMethod("Create").Invoke(null, new object[] { template, "B-KARDEN", pool, pilot, anchor.transform, new Vector3(24, 4, 44) }); // 조종사 값 구성
            try // 스토리 씬 연결 처리
            {
                Type statusType = adapter.Assembly.GetType("ProjectG.FlightCraftedStatus"); // 상태 유형 값 구성
                Component status = ray.gameObject.AddComponent(statusType); // 상태 유형 값 구성
                Vector3 before = ray.transform.position; // 스토리 씬 연결 값 구성
                Assert.That(statusType.GetMethod("TryKnockback", Hidden).Invoke(status, new object[] { Vector3.right, 2f }), Is.True); // 상태 유형 처리
                Assert.That(Vector3.Distance(ray.transform.position, before), Is.EqualTo(1f).Within(0.01f)); // 스토리 씬 연결 처리
                Assert.That(statusType.GetMethod("TryRoot", Hidden).Invoke(status, new object[] { 1.2f }), Is.True); // 상태 유형 처리
                Assert.That((float)adapter.GetField("rootedUntil", Hidden).GetValue(ray) - Time.time, Is.EqualTo(0.6f).Within(0.01f)); // 시각 처리
                Component bossStatus = karden.gameObject.AddComponent(statusType); // 상태 유형 값 구성
                Assert.That(statusType.GetMethod("TryRoot", Hidden).Invoke(bossStatus, new object[] { 1.2f }), Is.False); // 상태 유형 처리
                Assert.That(statusType.GetMethod("TryKnockback", Hidden).Invoke(bossStatus, new object[] { Vector3.right, 2f }), Is.False); // 상태 유형 처리
                Component enemy = (Component)adapter.GetProperty("Enemy").GetValue(ray); // 값 값 구성
                adapter.GetMethod("StopCombat").Invoke(ray, null); // 스토리 씬 연결 처리
                Assert.That(enemy.GetType().GetProperty("Health").GetValue(enemy), Is.EqualTo(600)); // 적 처리
                Assert.That(enemy.GetType().GetProperty("IsCombatTarget").GetValue(enemy), Is.False, "retreat need not fake a zero gauge to stop targeting"); // 적 처리
            }
            finally { UnityEngine.Object.Destroy(ray.gameObject); UnityEngine.Object.Destroy(karden.gameObject); UnityEngine.Object.Destroy(anchor); } // 스토리 씬 연결 처리
        }

        [UnityTest] // 데이터 변환 및 형식 선언
        public IEnumerator FixedDebrisNeverFallsUntilTheAuthoredFallingWaveConfiguresIt() // 웨이브 처리
        {
            yield return SceneManager.LoadSceneAsync("Assets/Scenes/FlightPrototype.unity"); // 장면 처리
            yield return null; // 스토리 씬 연결 처리
            Type adapter = Type.GetType("ProjectG.FlightStoryCombatant, Assembly-CSharp", true); // 유형 값 구성
            Component pilot = UnityEngine.Object.FindFirstObjectByType(adapter.Assembly.GetType("ProjectG.FlightPilotVitals")) as Component; // 유형 값 구성
            ((Behaviour)pilot.GetComponent("FlightWeapon")).enabled = false; // 조종사 값 구성
            ((Behaviour)GameObject.Find("EnemyEncounter").GetComponent("FlightEnemyEncounter")).enabled = false; // 스토리 씬 연결 값 구성
            Component template = GameObject.Find("GlassfinEnemy").GetComponent("FlightEnemy"); // 스토리 씬 연결 값 구성
            Component pool = FindThreatPool(); // 실제 씬의 공유 적탄 풀
            var anchor = new GameObject("StoryRockAnchor"); // 스토리 씬 연결 값 구성
            anchor.transform.position = Vector3.up * 30f; // 스토리 씬 연결 값 갱신
            Component rock = (Component)adapter.GetMethod("Create").Invoke(null, new object[] { template, "H-ROCK", pool, pilot, anchor.transform, new Vector3(0, 18, 44) }); // 조종사 값 구성
            try // 스토리 씬 연결 처리
            {
                adapter.GetMethod("SetAttackEnabled").Invoke(rock, new object[] { true }); // 스토리 씬 연결 처리
                Vector3 start = rock.transform.position; // 시작 값 구성
                yield return new WaitForSeconds(2.2f); // 대기 초 처리
                Assert.That(rock.transform.position, Is.EqualTo(start), "fixed initial debris has no fall/contact timer"); // 시작 처리
                adapter.GetMethod("ConfigureRock").Invoke(rock, new object[] { true, 8f }); // 스토리 씬 연결 처리
                yield return new WaitForSeconds(1.8f); // 대기 초 처리
                Assert.That(rock.transform.position, Is.EqualTo(start), "full two-second falling warning"); // 시작 처리
                yield return new WaitForSeconds(1.6f); // 대기 초 처리
                Assert.That(rock.transform.position.y, Is.EqualTo(38f).Within(0.05f), "the authored upper landing height is preserved"); // 스토리 씬 연결 처리
                Vector3 landed = rock.transform.position; // 스토리 씬 연결 값 구성
                yield return new WaitForSeconds(0.4f); // 대기 초 처리
                Assert.That(rock.transform.position, Is.EqualTo(landed), "landed debris stays inert until cleared"); // 스토리 씬 연결 처리
            }
            finally { UnityEngine.Object.Destroy(rock.gameObject); UnityEngine.Object.Destroy(anchor); } // 스토리 씬 연결 처리
        }

        private static Component FindThreatPool() // 오브젝트 이름과 무관한 실제 적탄 풀 조회
        {
            Type type = Type.GetType("ProjectG.FlightThreatPool, Assembly-CSharp", true); // 운영 적탄 풀 타입
            var pool = UnityEngine.Object.FindFirstObjectByType(type) as Component; // 현재 씬의 실제 적탄 구성
            Assert.That(pool, Is.Not.Null, "전투 시험 씬의 실제 적탄 풀"); // 씬 참조 누락의 명시적 결과
            return pool; // 검증할 실제 적탄 풀
        }

        private static object MakeShots(Type shotType, IEnumerable plans) // 유형 처리
        {
            var values = new System.Collections.Generic.List<object>(); // 스토리 씬 연결 값 구성
            foreach (object plan in plans) // 계획 순회
            {
                object shot = Activator.CreateInstance(shotType); // 유형 값 구성
                shotType.GetField("Position").SetValue(shot, new Vector3(25, 30, 0)); // 값 처리
                shotType.GetField("Direction").SetValue(shot, Vector3.forward); // 값 처리
                shotType.GetField("Plan").SetValue(shot, plan); // 계획 처리
                values.Add(shot); // 스토리 씬 연결 처리
            }
            Array array = Array.CreateInstance(shotType, values.Count); // 개수 값 구성
            for (int i = 0; i < values.Count; i++) // 개수 순회
                array.SetValue(values[i], i); // 값 처리
            return array; // 스토리 씬 연결 결과 반환
        }

        private static Delegate MakeCallback(Type eventType, Action action) // 이벤트 유형 처리
        {
            Type argument = eventType.GetGenericArguments()[0]; // 이벤트 유형 값 구성
            MethodInfo method = typeof(FlightStoryCombatPlayTests).GetMethod(nameof(Callback), BindingFlags.Static | BindingFlags.NonPublic).MakeGenericMethod(argument); // 표시 값 구성
            return (Delegate)method.Invoke(null, new object[] { action }); // 스토리 씬 연결 결과 반환
        }

        private static Action<T> Callback<T>(Action action) => _ => action(); // 스토리 씬 연결 결과 선택
    }
}
