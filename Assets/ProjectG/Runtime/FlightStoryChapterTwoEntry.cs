using System; // 시험 경로 항목의 직렬화
using UnityEngine; // 비행체와 현장 좌표
using UnityEngine.InputSystem; // 구조 위치 확인 입력

namespace ProjectG // 프로젝트 G 스토리 영역
{
    public sealed class FlightStoryChapterTwoEntry : MonoBehaviour // 제2장 임시 영역의 비전투 진입
    {
        [Serializable] // 프리팹에 저장하는 순서별 현장 목표
        public sealed class Checkpoint // 관측 대상과 연결한 통과 근거
        {
            public Transform focus; // 비행체가 접근할 실제 표지
            public FlightStoryEvidenceSignal evidence; // 현장의 묶음 확인을 마친 근거
        }

        [SerializeField] private Checkpoint[] checkpoints; // 창고·관측소·분리 항로·세라와의 구조 확인
        [SerializeField] private Collider restrictedArea; // 표지 안쪽의 진입 제한 영역
        private Transform pilot; // 이번 출격의 비행체
        private string runId; // 현장 근거의 이번 시도 식별자
        private int step; // 마지막으로 마친 확인 위치의 다음 번호

        internal string CurrentTask { get; private set; } // 공용 스토리 목표 안내

        public void Configure(Checkpoint[] route, Collider boundary) // 배치한 실제 관측 위치와 안전 경계 연결
        {
            checkpoints = route; // 시트의 정해진 확인 순서
            restrictedArea = boundary; // 비전투 조사대가 기다릴 구역의 경계
        }

        private void Update() // 비행 중 한 번의 현장 확인 처리
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 활성 스토리 임무
            if (director == null || !director.CanDriveFieldObjectives || director.Stage.id != "M-2-1" || Time.timeScale <= 0f) // 다른 임무·저장·메뉴 중 현장 정지
            {
                return; // 확인 입력의 잘못된 시도 귀속 방지
            }
            if (director.Attempt.RunId != runId) // 처음 시작하거나 다시 출격한 경우
            {
                runId = director.Attempt.RunId; // 새 출격에서 발행할 근거 ID
                pilot = FindFirstObjectByType<FlightPilotVitals>()?.transform; // 실제로 출격한 조종사의 좌표
                step = 0; // 새로운 시도의 첫 조사 위치
            }
            bool restricted = InsideRestrictedArea(); // 현재 비행체의 임시 구역 점유
            if (restricted && step == checkpoints.Length) // 구조 목적을 알린 뒤 경계를 넘어선 경우
            {
                checkpoints[--step].evidence.SetPresent(runId, false); // 안전 위치 확인 근거 철회
            }
            if (restricted) // 표지 밖의 안전 지점에서만 진행
            {
                CurrentTask = "영역 표지 밖 안전 지점으로 복귀"; // 경계 안내
                return; // 무단 진입 상태에서 조사 확인 보류
            }
            if (step < checkpoints.Length && Keyboard.current?.fKey.wasPressedThisFrame == true) // 실제 F 입력과 남은 목표 확인
            {
                Confirm(); // 현재 위치 기준의 순서별 관측
            }
            CurrentTask = step < checkpoints.Length ? checkpoints[step].focus.name + " · F 확인" : null; // 다음 관측 지점 또는 F8 진행 안내
        }

        private bool InsideRestrictedArea() // 조종사의 반경을 포함한 현재 구역 점유
        {
            return pilot != null && FlightStorySpatial.OverlapsSphere(restrictedArea, pilot.position, .65f); // 표지 안쪽의 실제 충돌 부피
        }

        private void Confirm() // 정상 F 입력의 거리와 현재 임무 확인
        {
            if (pilot == null || step >= checkpoints.Length || InsideRestrictedArea()) // 아직 접근할 수 없거나 모든 확인이 끝난 상태
            {
                return; // 비행체가 없는 상태와 잘못된 확인 차단
            }
            Checkpoint point = checkpoints[step]; // 이번에 접근할 실제 위치
            if ((pilot.position - point.focus.position).sqrMagnitude > 16f) // 관측 지점 주위 4wu 접근 조건
            {
                return; // 다른 지점이나 먼 거리에서의 확인 보류
            }
            if (point.evidence == null || point.evidence.SetPresent(runId, true)) // 묶음의 마지막 지점에서만 필요한 근거 발행
            {
                step++; // 다음 조사 위치 개방
            }
        }
    }
}
