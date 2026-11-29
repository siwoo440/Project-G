using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryRosterMember : MonoBehaviour // 인원 자료형
    {
        [SerializeField] private string entityId; // 데이터 변환 및 형식 선언
        private FlightStoryDirector director; // 진행 제어 값
        private string runId; // 시도 ID 값

        public string EntityId => entityId; // ID 결과 선택
        public string BoundRunId => runId; // 시도 ID 결과 선택

        public void Configure(string identity) // 스토리 씬 연결 처리
        {
            entityId = identity; // ID 값 갱신
            director = null; // 진행 제어 값 갱신
            runId = null; // 시도 ID 값 갱신
        }

        public string ValidateConfiguration() => FlightStoryValue.Id(entityId) ? string.Empty : "A roster actor needs an approved stable entity ID."; // 스토리 씬 연결 결과 선택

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

        public bool ReportDeparture(FlightStoryDirector owner, string capturedRunId) // 시도 ID 처리
        {
            if (!isActiveAndEnabled || owner == null || capturedRunId != runId) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            return BoundTo(owner, capturedRunId) && owner.ReportDeparture(capturedRunId, entityId); // 시도 ID 결과 반환
        }

        internal bool BoundTo(FlightStoryDirector owner, string currentRunId) // 현재 시도 ID 처리
            => isActiveAndEnabled && director == owner && runId == currentRunId && FlightStorySignals.Current(owner, runId) && FlightStoryValue.Id(entityId); // 스토리 씬 연결 결과 선택
    }
}
