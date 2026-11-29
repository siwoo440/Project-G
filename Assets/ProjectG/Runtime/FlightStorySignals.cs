using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    public static class FlightStorySignals // 스토리 씬 연결 자료형
    {
        public static string[] ValidateHierarchy(Transform root) // 스토리 씬 연결 처리
        {
            if (root == null) // 스토리 씬 연결 조건 확인
                return new[] { "A story authoring root is required." }; // 스토리 씬 연결 결과 반환
            var errors = new List<string>(); // 스토리 씬 연결 값 구성
            var evidence = new HashSet<string>(StringComparer.Ordinal); // 근거 값 구성
            var identities = new HashSet<string>(StringComparer.Ordinal); // 스토리 씬 연결 값 구성
            var targets = new HashSet<string>(StringComparer.Ordinal); // 스토리 씬 연결 값 구성
            foreach (FlightStoryEvidenceSignal signal in root.GetComponentsInChildren<FlightStoryEvidenceSignal>(true)) // 근거 신호 순회
            {
                Add(errors, signal.ValidateConfiguration()); // 신호 처리
                if (!evidence.Add(signal.SceneId + "\n" + signal.FactId)) // 장면 ID 조건 확인
                    errors.Add("Duplicate scene evidence: " + signal.SceneId + " / " + signal.FactId); // 장면 ID 처리
            }
            foreach (FlightStoryRosterMember member in root.GetComponentsInChildren<FlightStoryRosterMember>(true)) // 인원 순회
            {
                Add(errors, member.ValidateConfiguration()); // 인원 처리
                if (!identities.Add(member.EntityId)) // ID 조건 확인
                    errors.Add("Duplicate roster identity: " + member.EntityId); // ID 처리
            }
            foreach (FlightStoryArrivalGate gate in root.GetComponentsInChildren<FlightStoryArrivalGate>(true)) // 도착 통과 조건 순회
                Add(errors, gate.ValidateConfiguration()); // 통과 조건 처리
            foreach (FlightStoryProtectedBody body in root.GetComponentsInChildren<FlightStoryProtectedBody>(true)) // 보호 몸체 순회
            {
                Add(errors, body.ValidateConfiguration()); // 몸체 처리
                if (!targets.Add(body.TargetId)) // 대상 ID 조건 확인
                    errors.Add("Duplicate protected-target identity: " + body.TargetId); // 대상 ID 처리
            }
            return errors.ToArray(); // 스토리 씬 연결 결과 반환
        }

        internal static bool Current(FlightStoryDirector director, string runId) // 시도 ID 처리
        {
            if (director == null || director.Attempt == null || string.IsNullOrEmpty(runId) || director.Attempt.RunId != runId) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            return director.Attempt.Status == FlightStoryRunStatus.Prepared || director.Attempt.Status == FlightStoryRunStatus.Active; // 시도 상태 결과 반환
        }

        internal static bool Finite(Vector3 value) => FlightStoryValue.Finite(value.x) && FlightStoryValue.Finite(value.y) && FlightStoryValue.Finite(value.z); // 값 결과 선택
        private static void Add(List<string> errors, string issue) // 스토리 씬 연결 처리
        {
            if (!string.IsNullOrEmpty(issue)) // 스토리 씬 연결 조건 확인
                errors.Add(issue); // 스토리 씬 연결 처리
        }
    }
}
