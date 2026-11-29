using System; // 기본 자료형과 예외
using System.Reflection; // 기본 코드 참조
using NUnit.Framework; // 기본 코드 참조
using UnityEngine; // 기본 코드 참조

namespace ProjectG.Tests // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryMissionTests // 임무 자료형
    {
        private static Type Runtime(string name) // 유형 처리
        {
            Type type = Type.GetType("ProjectG." + name + ", Assembly-CSharp"); // 유형 값 구성
            Assert.That(type, Is.Not.Null, "The game must use the production story runtime: " + name); // 유형 처리
            return type; // 유형 결과 반환
        }

        private static object Create(string name, params object[] args) => Activator.CreateInstance(Runtime(name), args); // 스토리 씬 연결 결과 선택
        private static object EnumValue(string name, string value) => Enum.Parse(Runtime(name), value); // 값 결과 선택
        private static object Property(object target, string name) => target.GetType().GetProperty(name).GetValue(target); // 대상 결과 선택
        private static void Field(object target, string name, object value) => target.GetType().GetField(name).SetValue(target, value); // 값 결과 선택
        private static object Call(object target, string name, params object[] args) // 대상 처리
        {
            MethodInfo method = target.GetType().GetMethod(name); // 유형 값 구성
            ParameterInfo[] parameters = method.GetParameters(); // 스토리 씬 연결 값 구성
            var complete = new object[parameters.Length]; // 완료 값 구성
            for (int i = 0; i < complete.Length; i++) // 완료 순회
                complete[i] = i < args.Length ? args[i] : parameters[i].DefaultValue; // 값 값 구성
            return method.Invoke(target, complete); // 완료 결과 반환
        }

        [Test] // 데이터 변환 및 형식 선언
        public void SceneProgressRejectsStaleAndUnregisteredDialogueEvidence() // 장면 진행 근거 처리
        {
            object attempt = Create("FlightStoryAttempt", "current", "ST-X", new[] { "A" }, EnumValue("FlightStoryPlayMode", "Story")); // 값 값 구성
            object required = Create("FlightStorySceneRequirements"); // 필수 값 구성
            Field(required, "Facts", new[] { "actual-rescue" }); // 필수 처리
            Assert.That(Call(attempt, "DefineScene", "A", required), Is.True); // 필수 처리
            Assert.That(Call(attempt, "SetFact", "old", "A", "actual-rescue", true), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "SetFact", "current", "A", "dialogue-skipped", true), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "TryAdvance"), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "SetFact", "current", "A", "actual-rescue", true), Is.True); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "TryAdvance"), Is.True); // 스토리 씬 연결 처리
            Assert.That(Property(attempt, "Status").ToString(), Is.EqualTo("Success")); // 스토리 씬 연결 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void EmptyRosterAndWrongDestinationCannotSatisfyEvacuation() // 목적지 처리
        {
            Array empty = Array.CreateInstance(Runtime("FlightStoryManifestEntry"), 0); // 스토리 씬 연결 값 구성
            object invalid = Create("FlightStoryManifest", "current", empty); // 스토리 씬 연결 값 구성
            Assert.That(Call(invalid, "Seal"), Is.False); // 스토리 씬 연결 처리
            Assert.That(Property(invalid, "AllArrived"), Is.False); // 스토리 씬 연결 처리
            object person = Create("FlightStoryManifestEntry"); // 스토리 씬 연결 값 구성
            Field(person, "Id", "worker-1"); // 스토리 씬 연결 처리
            Field(person, "GroupId", "operations"); // 스토리 씬 연결 처리
            Field(person, "DestinationId", "safe-platform"); // 스토리 씬 연결 처리
            Assert.That(Call(invalid, "AddDiscovered", person), Is.True); // 스토리 씬 연결 처리
            Assert.That(Call(invalid, "Seal"), Is.True); // 스토리 씬 연결 처리
            Assert.That(Call(invalid, "ConfirmArrival", "current", "worker-1", "safe-platform"), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(invalid, "ConfirmDeparture", "current", "worker-1"), Is.True); // 스토리 씬 연결 처리
            Assert.That(Call(invalid, "ConfirmArrival", "current", "worker-1", "wrong-platform"), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(invalid, "ConfirmArrival", "current", "worker-1", "safe-platform"), Is.True); // 스토리 씬 연결 처리
            Assert.That(Property(invalid, "AllArrived"), Is.True); // 스토리 씬 연결 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void NonlethalBossNeedsSafetyAndKeepsExactlyOneRewardClassification() // 비살상 안전 보상 처리
        {
            object attempt = Create("FlightStoryAttempt", "current", "ST-2-2", new[] { "C02-S02", "C02-S03" }, EnumValue("FlightStoryPlayMode", "Story")); // 값 값 구성
            Assert.That(Call(attempt, "BeginCombat", "current"), Is.True); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "RegisterEncounter", "karden", EnumValue("FlightStoryRewardClass", "Mid"), true), Is.True); // 값 처리
            Assert.That(Call(attempt, "RegisterEncounter", "karden", EnumValue("FlightStoryRewardClass", "Final"), true), Is.False); // 값 처리
            Assert.That(Call(attempt, "TryResolveEncounter", "current", "karden", false), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "TryResolveEncounter", "current", "karden", true), Is.True); // 스토리 씬 연결 처리
            Assert.That(Call(attempt, "TryResolveEncounter", "current", "karden", true), Is.False); // 스토리 씬 연결 처리
            Assert.That(Property(attempt, "MidCount"), Is.EqualTo(1)); // 스토리 씬 연결 처리
            Assert.That(Property(attempt, "FinalCount"), Is.Zero); // 스토리 씬 연결 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void IndividualProtectionCannotHealOrTransferItsLossToAnotherTarget() // 보호 대상 처리
        {
            object ship = Create("FlightStoryProtectedTarget", "current", "ship", 240d); // 스토리 씬 연결 값 구성
            object platform = Create("FlightStoryProtectedTarget", "current", "platform", 240d); // 스토리 씬 연결 값 구성
            Assert.That(Call(ship, "TryHit", "current", "shot-1", 239d, 0d), Is.True); // 스토리 씬 연결 처리
            Assert.That(Property(ship, "Durability"), Is.EqualTo(1d)); // 스토리 씬 연결 처리
            Assert.That(Call(ship, "TryHit", "current", "shot-1", 239d, 2d), Is.False); // 스토리 씬 연결 처리
            Assert.That(Call(ship, "TryHit", "current", "shot-2", 1d, 2d), Is.True); // 스토리 씬 연결 처리
            Assert.That(Property(ship, "IsFailed"), Is.True); // 스토리 씬 연결 처리
            Assert.That(Property(platform, "Durability"), Is.EqualTo(240d)); // 스토리 씬 연결 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void CumulativeWorkAndContinuousHoldHaveDifferentRecovery() // 작업 처리
        {
            object work = Create("FlightStoryProgress", 60d, false); // 작업 값 구성
            object hold = Create("FlightStoryProgress", 5d, true); // 스토리 씬 연결 값 구성
            Call(work, "Step", 20d, true); // 작업 처리
            Call(hold, "Step", 4d, true); // 스토리 씬 연결 처리
            Call(work, "Step", 1d, false); // 작업 처리
            Call(hold, "Step", 1d, false); // 스토리 씬 연결 처리
            Assert.That(Property(work, "Seconds"), Is.EqualTo(20d)); // 작업 처리
            Assert.That(Property(hold, "Seconds"), Is.EqualTo(0d)); // 스토리 씬 연결 처리
            Call(work, "Step", 100d, true, true); // 작업 처리
            Assert.That(Property(work, "Seconds"), Is.EqualTo(20d)); // 작업 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void EvidenceComponentDoesNotCompleteAnythingOnEnableOrWithoutBinding() // 근거 완료 처리
        {
            var gameObject = new GameObject("Story evidence test"); // 스토리 씬 연결 값 구성
            try // 스토리 씬 연결 처리
            {
                Component signal = gameObject.AddComponent(Runtime("FlightStoryEvidenceSignal")); // 신호 값 구성
                Call(signal, "Configure", "C08-S07", "commander_approved"); // 신호 처리
                gameObject.SetActive(false); // 활성 처리
                gameObject.SetActive(true); // 활성 처리
                Assert.That(Call(signal, "SetPresent", "unbound-run", true), Is.False); // 신호 처리
                Assert.That(Call(signal, "Bind", new object[] { null }), Is.False); // 신호 처리
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); } // 스토리 씬 연결 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void DuplicateRosterIdentityIsAnAuthoringError() // 스토리 씬 연결 처리
        {
            var root = new GameObject("Story roster test"); // 스토리 씬 연결 값 구성
            try // 스토리 씬 연결 처리
            {
                var first = new GameObject("First display name"); // 스토리 씬 연결 값 구성
                first.transform.SetParent(root.transform); // 스토리 씬 연결 처리
                var second = new GameObject("Different display name"); // 스토리 씬 연결 값 구성
                second.transform.SetParent(root.transform); // 스토리 씬 연결 처리
                Call(first.AddComponent(Runtime("FlightStoryRosterMember")), "Configure", "same-stable-id"); // 스토리 씬 연결 처리
                Call(second.AddComponent(Runtime("FlightStoryRosterMember")), "Configure", "same-stable-id"); // 스토리 씬 연결 처리
                var errors = (string[])Runtime("FlightStorySignals").GetMethod("ValidateHierarchy").Invoke(null, new object[] { root.transform }); // 스토리 씬 연결 값 구성
                Assert.That(errors.Length, Is.GreaterThan(0)); // 스토리 씬 연결 처리
            }
            finally { UnityEngine.Object.DestroyImmediate(root); } // 스토리 씬 연결 처리
        }

        [Test] // 데이터 변환 및 형식 선언
        public void ArrivalGateNeedsABoundExplicitRosterIdentity() // 도착 통과 조건 처리
        {
            var root = new GameObject("Story arrival test"); // 스토리 씬 연결 값 구성
            try // 스토리 씬 연결 처리
            {
                Component gate = root.AddComponent(Runtime("FlightStoryArrivalGate")); // 통과 조건 값 구성
                Call(gate, "Configure", "safe-platform"); // 통과 조건 처리
                Component member = root.AddComponent(Runtime("FlightStoryRosterMember")); // 인원 값 구성
                Call(member, "Configure", "worker-1"); // 인원 처리
                Assert.That(Call(gate, "TryArrive", member), Is.False); // 인원 처리
                Assert.That(Call(gate, "TryArrive", new object[] { null }), Is.False); // 통과 조건 처리
            }
            finally { UnityEngine.Object.DestroyImmediate(root); } // 스토리 씬 연결 처리
        }
    }
}
