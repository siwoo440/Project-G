using System; // 기본 자료형과 예외
using System.Reflection; // 기본 코드 참조
using NUnit.Framework; // 기본 코드 참조
using UnityEngine; // 기본 코드 참조

public sealed class FlightStoryIntegrationTests // 스토리 씬 연결 자료형
{
    [Test] // 데이터 변환 및 형식 선언
    public void SafeSphereRejectsAabbCornerAndBodyOverlap() // 안전 몸체 처리
    {
        var go = new GameObject("ReviewedExit"); // 스토리 씬 연결 값 구성
        try // 스토리 씬 연결 처리
        {
            SphereCollider sphere = go.AddComponent<SphereCollider>(); // 스토리 씬 연결 값 구성
            sphere.radius = 5; // 반경 값 갱신
            MethodInfo method = Type.GetType("ProjectG.FlightStorySpatial, Assembly-CSharp", true).GetMethod("ContainsSphere"); // 유형 값 구성
            Assert.That((bool)method.Invoke(null, new object[] { sphere, new Vector3(4.5f, 4.5f, 0), 0f }), Is.False); // 스토리 씬 연결 처리
            Assert.That((bool)method.Invoke(null, new object[] { sphere, new Vector3(4.5f, 0, 0), 1f }), Is.False); // 스토리 씬 연결 처리
            Assert.That((bool)method.Invoke(null, new object[] { sphere, new Vector3(3, 0, 0), 1f }), Is.True); // 스토리 씬 연결 처리
        }
        finally { UnityEngine.Object.DestroyImmediate(go); } // 스토리 씬 연결 처리
    }

    [Test] // 데이터 변환 및 형식 선언
    public void SafeRotatedBoxUsesItsOrientedVolume() // 안전 처리
    {
        var go = new GameObject("ReviewedRotatedExit"); // 스토리 씬 연결 값 구성
        try // 스토리 씬 연결 처리
        {
            BoxCollider box = go.AddComponent<BoxCollider>(); // 스토리 씬 연결 값 구성
            box.size = new Vector3(2, 4, 12); // 스토리 씬 연결 값 갱신
            go.transform.rotation = Quaternion.Euler(0, 45, 0); // 스토리 씬 연결 값 갱신
            MethodInfo method = Type.GetType("ProjectG.FlightStorySpatial, Assembly-CSharp", true).GetMethod("ContainsSphere"); // 유형 값 구성
            Assert.That((bool)method.Invoke(null, new object[] { box, new Vector3(4, 0, -4), 0.1f }), Is.False); // 스토리 씬 연결 처리
            Assert.That((bool)method.Invoke(null, new object[] { box, Vector3.zero, 0.5f }), Is.True); // 스토리 씬 연결 처리
        }
        finally { UnityEngine.Object.DestroyImmediate(go); } // 스토리 씬 연결 처리
    }

    [Test] // 데이터 변환 및 형식 선언
    public void DelayedEvidenceFromAnEarlierAttemptCannotCompleteTheNewAttempt() // 근거 완료 처리
    {
        var go = new GameObject("AttemptEvidenceTest"); // 스토리 씬 연결 값 구성
        try // 스토리 씬 연결 처리
        {
            Type directorType = Type.GetType("ProjectG.FlightStoryDirector, Assembly-CSharp", true); // 진행 제어 유형 값 구성
            Type signalType = Type.GetType("ProjectG.FlightStoryEvidenceSignal, Assembly-CSharp", true); // 신호 유형 값 구성
            Type attemptType = Type.GetType("ProjectG.FlightStoryAttempt, Assembly-CSharp", true); // 유형 값 구성
            Type modeType = Type.GetType("ProjectG.FlightStoryPlayMode, Assembly-CSharp", true); // 모드 유형 값 구성
            Type requirementType = Type.GetType("ProjectG.FlightStorySceneRequirements, Assembly-CSharp", true); // 유형 값 구성
            Component director = go.AddComponent(directorType); // 진행 제어 유형 값 구성
            Component signal = go.AddComponent(signalType); // 신호 유형 값 구성
            signalType.GetMethod("Configure").Invoke(signal, new object[] { "P-S01", "observed" }); // 신호 유형 처리
            Func<string, object> makeAttempt = run => // 시도 결과 선택
            {
                object attempt = Activator.CreateInstance(attemptType, run, "ST-P-1", new[] { "P-S01" }, Enum.ToObject(modeType, 0)); // 모드 유형 값 구성
                object requirements = Activator.CreateInstance(requirementType); // 유형 값 구성
                requirementType.GetField("Facts").SetValue(requirements, new[] { "observed" }); // 값 처리
                attemptType.GetMethod("DefineScene").Invoke(attempt, new[] { (object)"P-S01", requirements }); // 유형 처리
                return attempt; // 스토리 씬 연결 결과 반환
            };
            object oldAttempt = makeAttempt("old-run"); // 스토리 씬 연결 값 구성
            directorType.GetProperty("Attempt").SetValue(director, oldAttempt); // 진행 제어 유형 처리
            directorType.GetProperty("Ready").SetValue(director, true); // 진행 제어 유형 처리
            signalType.GetMethod("Bind").Invoke(signal, new object[] { director }); // 신호 유형 처리
            object nextAttempt = makeAttempt("new-run"); // 다음 값 구성
            directorType.GetProperty("Attempt").SetValue(director, nextAttempt); // 진행 제어 유형 처리
            signalType.GetMethod("Bind").Invoke(signal, new object[] { director }); // 신호 유형 처리
            MethodInfo publish = signalType.GetMethod("SetPresent"); // 신호 유형 값 구성
            Assert.That((bool)publish.Invoke(signal, new object[] { "old-run", true }), Is.False); // 신호 처리
            Assert.That((bool)attemptType.GetMethod("HasFact").Invoke(nextAttempt, new object[] { "P-S01", "observed" }), Is.False); // 다음 처리
            Assert.That((bool)publish.Invoke(signal, new object[] { "new-run", true }), Is.True); // 신호 처리
        }
        finally { UnityEngine.Object.DestroyImmediate(go); } // 스토리 씬 연결 처리
    }
}
