using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    /// <summary>An authored source publishes a measured/action outcome explicitly; enabling it publishes nothing.</summary>
    public sealed class FlightStoryEvidenceSignal : MonoBehaviour // 근거 신호 자료형
    {
        [SerializeField] private string sceneId; // 데이터 변환 및 형식 선언
        [SerializeField] private string factId; // 데이터 변환 및 형식 선언
        private FlightStoryDirector director; // 진행 제어 값
        private string runId; // 시도 ID 값

        public string SceneId => sceneId; // 장면 ID 결과 선택
        public string FactId => factId; // ID 결과 선택
        public string BoundRunId => runId; // 시도 ID 결과 선택

        public void Configure(string scene, string fact) // 장면 처리
        {
            sceneId = scene; // 장면 ID 값 갱신
            factId = fact; // ID 값 갱신
            director = null; // 진행 제어 값 갱신
            runId = null; // 시도 ID 값 갱신
        }

        public string ValidateConfiguration() // 스토리 씬 연결 처리
        {
            if (!FlightStoryValue.Id(sceneId)) // 장면 ID 조건 확인
                return "An evidence source needs an approved scene ID."; // 스토리 씬 연결 결과 반환
            if (!FlightStoryValue.Id(factId)) // ID 조건 확인
                return "An evidence source needs an approved fact ID."; // 스토리 씬 연결 결과 반환
            return string.Empty; // 스토리 씬 연결 결과 반환
        }

        public bool Bind(FlightStoryDirector owner) // 진행 제어 처리
        {
            director = null; // 진행 제어 값 갱신
            runId = null; // 시도 ID 값 갱신
            if (owner == null || owner.Attempt == null || ValidateConfiguration().Length != 0) // 스토리 씬 연결 조건 확인
                return false; // 현재 조건 불충족
            director = owner; // 진행 제어 값 갱신
            runId = owner.Attempt.RunId; // 시도 ID 값 갱신
            return true; // 현재 조건 충족
        }

        public bool SetPresent(string capturedRunId, bool present) // 시도 ID 처리
        {
            if (capturedRunId != runId || !isActiveAndEnabled || !FlightStorySignals.Current(director, capturedRunId)) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            return director.ReportEvidence(runId, sceneId, factId, present); // 장면 ID 결과 반환
        }
    }
}
