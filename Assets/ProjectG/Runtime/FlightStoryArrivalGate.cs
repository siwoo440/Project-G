using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    /// <summary>Only an explicitly identified, bound roster actor can confirm this authored destination.</summary>
    public sealed class FlightStoryArrivalGate : MonoBehaviour // 도착 통과 조건 자료형
    {
        [SerializeField] private string destinationId; // 데이터 변환 및 형식 선언
        private FlightStoryDirector director; // 진행 제어 값
        private string runId; // 시도 ID 값

        public string DestinationId => destinationId; // 목적지 ID 결과 선택
        public string BoundRunId => runId; // 시도 ID 결과 선택

        public void Configure(string destination) // 목적지 처리
        {
            destinationId = destination; // 목적지 ID 값 갱신
            director = null; // 진행 제어 값 갱신
            runId = null; // 시도 ID 값 갱신
        }

        public string ValidateConfiguration() => FlightStoryValue.Id(destinationId) ? string.Empty : "An arrival gate needs an approved safe destination ID."; // 스토리 씬 연결 결과 선택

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

        public bool TryArrive(FlightStoryRosterMember member) // 인원 처리
        {
            if (!isActiveAndEnabled || !FlightStorySignals.Current(director, runId) || member == null || !member.BoundTo(director, runId)) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            return director.ReportArrival(runId, member.EntityId, destinationId); // 목적지 ID 결과 반환
        }

        private void OnTriggerEnter(Collider other) // 발동 조건 처리
        {
            if (other != null) // 스토리 씬 연결 조건 확인
                TryArrive(other.GetComponentInParent<FlightStoryRosterMember>()); // 인원 처리
        }
    }
}
