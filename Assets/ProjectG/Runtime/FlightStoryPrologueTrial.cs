using System; // 시험 배치의 직렬화
using UnityEngine; // 실제 비행 위치와 시험 대상 이동
using UnityEngine.InputSystem; // 현장 상호작용 키

namespace ProjectG // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryPrologueTrial : MonoBehaviour // 프롤로그 전반 현장 증거의 시험 배치
    {
        [Serializable] // 실제 씬에 지정한 대상과 발행 조건
        public sealed class FieldStep // 순서가 있는 관측·교신·인계
        {
            public Transform focus; // 상호작용을 확인할 물리적 대상
            public FlightStoryEvidenceSignal[] output = Array.Empty<FlightStoryEvidenceSignal>(); // 현재 단계가 확정할 장면 사실
            public Transform person; // 인계하는 실제 주민의 오브젝트
            public Transform destination; // 주민이 도착할 실제 지점
            public float hold; // 현장에서 유지할 연속 확인 시간
        }

        [SerializeField] private FieldStep[] observation = Array.Empty<FieldStep>(); // P-S01 관측 순서
        [SerializeField] private FieldStep[] response = Array.Empty<FieldStep>(); // P-S02 구조 협력과 무전
        [SerializeField] private FieldStep[] handoff = Array.Empty<FieldStep>(); // P-S03 주민의 순차 인계
        [SerializeField] private Transform ship; // 같은 출격에서 이동하는 구조선 선체
        [SerializeField] private Transform shipStart; // 대기 중인 구조선의 기준 위치
        [SerializeField] private Transform shipDock; // 24wu 접근의 실제 도착 위치
        [SerializeField] private Transform child; // 첫 선내 인계 대상
        [SerializeField] private Transform caretaker; // 두 번째 선내 인계 대상
        [SerializeField] private Transform warehouse; // 창고 쪽 12wu 이동 시작점
        [SerializeField] private Transform caretakerOrigin; // 관리인의 실제 창고 대기 위치
        [SerializeField] private FlightStoryEvidenceSignal secondWave; // 첫 적 무리 정리 뒤 두 번째 진입 조건
        [SerializeField] private FlightStoryEvidenceSignal shipReady; // 실제 접근 종료의 P-S02 증거
        [SerializeField] private GameObject[] sceneMarkers; // 각 장면에서만 표시할 현장 표지
        private const float Reach = 4f; // 실제 시험 조작의 상호작용 반경
        private const float TravelSpeed = 3f; // 시트의 구조선 및 주민 이동 속도
        private FlightPilotVitals pilot; // 현재 출격의 실제 비행체
        private string runId; // 과거 장면 증거로 진행하지 않도록 하는 시도 ID
        private string sceneId; // 현재 흐름의 장면 ID
        private int step; // 현재 장면에서 확인할 다음 대상
        private bool armed; // 현장 F 입력이 들어온 상태
        private float held; // 연속하여 확인된 실제 유지 시간
        private float quiet; // 구조선 접근 전 적이 없는 연속 경과 시간

        public void Configure(FieldStep[] first, FieldStep[] second, FieldStep[] third, Transform vessel, Transform waitingPoint, Transform deck, Transform childActor, Transform injured, Transform origin, Transform injuredOrigin, FlightStoryEvidenceSignal wave, FlightStoryEvidenceSignal approached, GameObject[] markers) // 승인 시험 배치의 제작 연결
        {
            observation = first; // 관측 지점의 실제 순서
            response = second; // 첫 교신과 위치 전달 순서
            handoff = third; // 구조 장치와 주민 인계 순서
            ship = vessel; // 출격 전체에서 승계할 대상
            shipStart = waitingPoint; // 구조선의 0wu 위치
            shipDock = deck; // 구조선 접근의 24wu 위치
            child = childActor; // 원문의 첫 번째 주민
            caretaker = injured; // 원문의 두 번째 주민
            warehouse = origin; // 주민의 36wu 창고 위치
            caretakerOrigin = injuredOrigin; // 같은 거리의 관리인 측 이동 기준
            secondWave = wave; // 두 번째 웨이브 준비 신호
            shipReady = approached; // 선박 도착 증거
            sceneMarkers = markers; // 장면에 맞춘 현장 안내만 표시
        }

        private void Update() // 실제 임무 시계에서만 증거와 이동 갱신
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 활성 스토리 시도
            if (director == null || !director.Ready || director.Finished || director.Stage.id != "ST-P-1" || Time.timeScale <= 0f) // 프롤로그 실제 실행과 일시정지 경계
            {
                return; // 준비 중·다른 임무·정지 상태 보존
            }
            if (runId != director.Attempt.RunId) // 출격 실패 뒤 완전히 새 시도
            {
                ResetRun(director.Attempt.RunId); // 이전 현장 위치와 작업의 분리
            }
            string current = director.Attempt.CurrentSceneId; // 실제 실행 중인 시나리오 장면
            if (sceneId != current) // 다음 장면의 첫 입력 상태
            {
                Enter(current); // 현재 장면의 표지와 작업 초기화
            }
            FieldStep[] sequence = sceneId == "P-S01" ? observation : sceneId == "P-S02" ? response : sceneId == "P-S03" ? handoff : null; // 세 초기 장면의 현장 순서
            if (sequence != null && step < sequence.Length && pilot != null) // 실제 진행할 현재 단계
            {
                Advance(sequence[step], pilot.transform.position, Keyboard.current?.fKey.wasPressedThisFrame ?? false, Time.deltaTime); // 비행 위치와 상호작용에 근거한 작업
            }
            if (sceneId == "P-S02" && step == response.Length) // 첫 교신과 주민 위치 전달 이후
            {
                Approach(director, Time.deltaTime); // 두 유한 배치와 실제 접근 확인
            }
        }

        private void ResetRun(string id) // 새 출격의 현장 상태 복원
        {
            runId = id; // 이번 출격의 증거 ID
            sceneId = null; // 첫 장면의 진입 과정 재실행
            quiet = 0f; // 이전 출격의 안전 시간 제거
            pilot = FindFirstObjectByType<FlightPilotVitals>(); // 현재 실제 출격의 조종사
            ship.position = shipStart.position; // 아직 출발하지 않은 선체 위치
            child.position = warehouse.position; // 창고 측 아이의 초기 위치
            caretaker.position = caretakerOrigin.position; // 겹침을 피하는 관리인의 창고 상태
        }

        private void Enter(string current) // 새 장면의 작업 시작과 표시
        {
            sceneId = current; // 현재 장면 입장
            step = 0; // 해당 장면의 첫 작업
            armed = false; // 이전 입력 제거
            held = 0f; // 현재 확인 시간 초기화
            sceneMarkers[0].SetActive(sceneId == "P-S01"); // 창고 앞 관측 표지
            sceneMarkers[1].SetActive(sceneId == "P-S02"); // 교신과 구조선 안내 표지
            sceneMarkers[2].SetActive(sceneId == "P-S03"); // 인계와 복귀 표지
        }

        private void Advance(FieldStep current, Vector3 playerPosition, bool pressed, float seconds) // 실제 위치와 연속 상호작용 확인
        {
            Transform focus = current.person != null ? current.person : current.focus; // 이동하는 사람 또는 고정 시설
            if (focus == null || (focus.position - playerPosition).sqrMagnitude > Reach * Reach) // 현재 목표의 실제 접근 반경
            {
                armed = false; // 현장을 벗어난 상호작용 취소
                held = 0f; // 중단된 개별 인계 시간 재시작
                return; // 임무는 실패 처리 없이 대기
            }
            armed |= pressed; // 현장에서 실제로 누른 입력만 인정
            if (!armed) // 위치만 도달한 대기 상태
            {
                return; // 확인 여부의 임의 변경 방지
            }
            if (current.person != null && current.destination != null && current.person.position != current.destination.position) // 선내 인계 전 실제 이동 여부
            {
                current.person.position = Vector3.MoveTowards(current.person.position, current.destination.position, TravelSpeed * seconds); // 창고에서 갑판까지 실제 이동
                return; // 도착 이후에 인계 시간 측정
            }
            held += seconds; // 이름별 인계 또는 장치 작업 누적
            if (held < current.hold) // 해당 작업의 연속 유지 조건
            {
                return; // 작업 완료 전에는 장면 증거 대기
            }
            foreach (FlightStoryEvidenceSignal signal in current.output) // 현재 작업이 완료한 각 증거
            {
                if (!signal.SetPresent(runId, true)) // 실제 현재 시도와 장면의 발행 성공 여부
                {
                    return; // 거부된 증거를 건너뛰지 않음
                }
            }
            step++; // 다음 현장 작업 열기
            armed = false; // 단계마다 새로운 관측 입력
            held = 0f; // 다음 작업의 별도 시간
        }

        private void Approach(FlightStoryDirector director, float seconds) // 유한 웨이브 뒤 선체 접근
        {
            if (!director.IsCurrentWaveResolved("W_P_01")) // 첫 배치가 실제로 끝났는지 확인
            {
                quiet = 0f; // 첫 위협이 남은 접근 금지
                return; // 구조선 대기
            }
            secondWave.SetPresent(runId, true); // 두 번째 배치의 실제 선행 조건
            if (!director.IsCurrentWaveResolved("W_P_02")) // 두 번째 배치가 실제로 끝났는지 확인
            {
                quiet = 0f; // 안전 연속 시간 초기화
                return; // 모든 창고 위협의 종료까지 대기
            }
            quiet += seconds; // 앞 8wu의 위협이 이미 모두 정리된 연속 시간
            if (quiet < 6f) // 시트의 안전 상태 유지 시간
            {
                return; // 선박은 확인 중 현재 위치 유지
            }
            ship.position = Vector3.MoveTowards(ship.position, shipDock.position, TravelSpeed * seconds); // 지역 기준 24wu 접근
            if (ship.position == shipDock.position) // 실제로 접근을 마친 구조선
            {
                shipReady.SetPresent(runId, true); // P-S02의 이동 완료 신호
            }
        }
    }
}
