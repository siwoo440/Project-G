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
        [SerializeField] private FieldStep[] escort = Array.Empty<FieldStep>(); // P-S04 선장 응답과 부상자 인계
        [SerializeField] private FieldStep[] glyph = Array.Empty<FieldStep>(); // P-S05 안전선 밖 관측
        [SerializeField] private FieldStep[] reunion = Array.Empty<FieldStep>(); // P-S06 대피소 재회와 기록 대조
        [SerializeField] private FieldStep[] departure = Array.Empty<FieldStep>(); // P-S07 귀환 계획과 실제 출발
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
        [SerializeField] private GameObject[] laterMarkers; // P-S04~S07의 장면별 표지
        [SerializeField] private Transform escapeTurn; // 구조선의 24wu 선회 지점
        [SerializeField] private Transform escapeEnd; // 선회 후 36wu의 안전 도착 지점
        [SerializeField] private FlightStoryProtectedBody shipBody; // 지형 충돌과 실제 선체 내구의 공통 중심
        [SerializeField] private Collider rift; // P-S05의 관측 금지 구역
        [SerializeField] private FlightStoryEvidenceSignal bossReady; // 현재 승선 완료 뒤 시작하는 대형 위협
        [SerializeField] private FlightStoryEvidenceSignal bossGone; // 승인된 외곽 공역에 실제 도달한 대형 위협
        [SerializeField] private FlightStoryEvidenceSignal escapeReady; // 구조선의 안전 도착 근거
        [SerializeField] private FlightStoryEvidenceSignal permitExit; // 구조선 도착 뒤에만 허용하는 마물 이탈
        private const float Reach = 4f; // 실제 시험 조작의 상호작용 반경
        private const float TravelSpeed = 3f; // 시트의 구조선 및 주민 이동 속도
        private FlightPilotVitals pilot; // 현재 출격의 실제 비행체
        private string runId; // 과거 장면 증거로 진행하지 않도록 하는 시도 ID
        private string sceneId; // 현재 흐름의 장면 ID
        private int step; // 현재 장면에서 확인할 다음 대상
        private bool armed; // 현장 F 입력이 들어온 상태
        private float held; // 연속하여 확인된 실제 유지 시간
        private float quiet; // 구조선 접근 전 적이 없는 연속 경과 시간
        private bool atTurn; // 선체가 첫 선회 위치에 도달한 상태
        private bool escortCleared; // 선체와 마물의 실제 안전 공간 분리

        internal string CurrentTask { get; private set; } // 현재 지역 활동과 진행 안내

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

        public void ConfigureEnding(FieldStep[] fourth, FieldStep[] fifth, FieldStep[] sixth, FieldStep[] seventh, Transform firstTurn, Transform safePoint, FlightStoryProtectedBody body, Collider riftArea, FlightStoryEvidenceSignal activates, FlightStoryEvidenceSignal cleared, FlightStoryEvidenceSignal arrived, FlightStoryEvidenceSignal canRetreat, GameObject[] markers) // 후반 프롤로그의 안전 경로와 신호
        {
            escort = fourth; // 원문의 선장 응답과 의료 인계
            glyph = fifth; // 후속 안전 관측의 실제 현장
            reunion = sixth; // 대피소의 주민 확인과 공동 조사
            departure = seventh; // 새 조사와 귀환 연락 계획
            escapeTurn = firstTurn; // 두 구간의 물리적 연결점
            escapeEnd = safePoint; // 실제 구조선 도착 위치
            shipBody = body; // 구조선의 동일 물리 보호 몸체
            rift = riftArea; // 접근이 금지된 불안정 균열
            bossReady = activates; // 선행 구조가 완료된 실제 교전 시작
            bossGone = cleared; // 생존한 마물의 실제 안전 이탈
            escapeReady = arrived; // 구조선의 안전 구역 도착
            permitExit = canRetreat; // 선체 도착 후 마물 이탈 허용
            laterMarkers = markers; // 후속 장면에서만 보이는 작업 표지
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
            FieldStep[] sequence = Sequence(); // 현재 장면에 등록된 실제 상호작용
            if (sceneId == "P-S04" && !Escort(director, Time.deltaTime)) // 대형 위협과 선체의 안전 분리 대기
            {
                return; // 물리적 분리가 끝나기 전 인계 차단
            }
            if (sceneId == "P-S02" && step == response.Length) // 첫 교신과 주민 위치 전달 이후
            {
                CurrentTask = "창고 주변 위협을 정리하고 구조선 접근 확인"; // 정리와 접근의 남은 전장 확인
                Approach(director, Time.deltaTime); // 두 유한 배치와 실제 접근 확인
                if (ship.position == shipDock.position) // 구조선의 실제 접근을 확인한 상태
                {
                    CurrentTask = null; // 다음 장면 진행 안내
                }
                return; // 같은 입력을 다음 장면에서 재사용하지 않음
            }
            if (sequence == null || step >= sequence.Length || pilot == null) // 현재 남은 작업과 조종자 확인
            {
                CurrentTask = null; // 현장 작업 완료 상태
                return; // 다음 장면 요청 대기
            }
            FieldStep field = sequence[step]; // 현재 실제 확인 지점
            Transform focus = field.person != null ? field.person : field.focus; // 현재 움직이는 사람 또는 고정 지점
            CurrentTask = focus == null ? null : focus.name + " · F 확인"; // 기존 한글 HUD에 현재 실제 작업 표시
            Advance(field, pilot.transform.position, Keyboard.current?.fKey.wasPressedThisFrame ?? false, Time.deltaTime); // 비행 위치와 연속 시간에 근거한 작업
        }

        private FieldStep[] Sequence() // 장면마다 이어지는 현재 현장 작업
        {
            return sceneId switch // 현재 출격의 장면 ID
            {
                "P-S01" => observation, // 관측과 접안교
                "P-S02" => response, // 구조 협력과 무전
                "P-S03" => handoff, // 창고 주민 이동과 인계
                "P-S04" => escort, // 선장 응답과 부상자 의료 인계
                "P-S05" => glyph, // 안전선 바깥 문양 관측
                "P-S06" => reunion, // 대피소 재회와 기록
                "P-S07" => departure, // 출발 보고와 연락 시각
                _ => null // 나머지 임무 또는 종료한 상태
            };
        }

        private void ResetRun(string id) // 새 출격의 현장 상태 복원
        {
            runId = id; // 이번 출격의 증거 ID
            sceneId = null; // 첫 장면의 진입 과정 재실행
            quiet = 0f; // 이전 출격의 안전 시간 제거
            atTurn = false; // 이전 선회 상태 제거
            escortCleared = false; // 이전 마물 이탈과 인계 해제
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
            CurrentTask = null; // 이전 장면의 작업 문구 제거
            bool duringRescue = sceneId == "P-S02" || sceneId == "P-S03" || sceneId == "P-S04"; // 구조선과 주민의 현장 표시 범위
            ship.gameObject.SetActive(duringRescue); // 관측과 대피소에서 구조선 숨김
            child.gameObject.SetActive(duringRescue); // 창고·갑판의 동일 아이 표시
            caretaker.gameObject.SetActive(duringRescue); // 창고·갑판의 동일 관리인 표시
            for (int index = 0; index < sceneMarkers.Length; index++) // 전반 세 장면의 표지
            {
                sceneMarkers[index].SetActive(sceneId == $"P-S{index + 1:00}"); // 해당 장면에서만 안내 표시
            }
            for (int index = 0; laterMarkers != null && index < laterMarkers.Length; index++) // 후반 네 장면의 표지
            {
                laterMarkers[index].SetActive(sceneId == $"P-S{index + 4:00}"); // 현재 구조·관측·보고에 필요한 안내
            }
        }

        private void Advance(FieldStep current, Vector3 playerPosition, bool pressed, float seconds) // 실제 위치와 연속 상호작용 확인
        {
            Transform focus = current.person != null ? current.person : current.focus; // 이동하는 사람 또는 고정 시설
            if (focus == null || (focus.position - playerPosition).sqrMagnitude > Reach * Reach || sceneId == "P-S05" && FlightStorySpatial.OverlapsSphere(rift, playerPosition, .65f)) // 실제 접근 반경과 균열의 안전선 확인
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
            MoveShip(shipDock.position, seconds); // 경로가 비어 있을 때 지역 기준 24wu 접근
            if (ship.position == shipDock.position) // 실제로 접근을 마친 구조선
            {
                shipReady.SetPresent(runId, true); // P-S02의 이동 완료 신호
            }
        }

        private bool Escort(FlightStoryDirector director, float seconds) // 선체의 60wu 항로와 마물 이탈을 검증
        {
            if (escortCleared) // 이탈 이후 선장과 의료진 확인 단계
            {
                return true; // 안전 구역 안의 물리 확인 진행
            }
            bossReady.SetPresent(runId, true); // P-S03 인계 뒤에만 현재 웨이브 신호
            CurrentTask = "구조 항로의 대형 마물 저지"; // 비살상 교전에서 남은 작업
            if (!director.IsCurrentWaveSuppressed("W_P_03")) // 게이지가 남은 동안 구조선 대기
            {
                return false; // 발사와 접촉의 위협 구역 유지
            }
            CurrentTask = "구조선의 안전 구역 도착을 엄호"; // 보스 저지 후에도 필요한 물리적 호위
            MoveShip(atTurn ? escapeEnd.position : escapeTurn.position, seconds); // 두 구간을 원문의 속도로 이동
            atTurn |= ship.position == escapeTurn.position; // 첫 24wu 선회의 실제 완료
            if (ship.position != escapeEnd.position) // 실제 선체가 60wu 항로에서 아직 이동 중
            {
                return false; // 조기 정산과 조기 마물 이탈 차단
            }
            escapeReady.SetPresent(runId, true); // 안전 지점에 닿은 실제 구조선
            permitExit.SetPresent(runId, true); // 마물 이탈 허용의 그 시도 교신
            CurrentTask = "대형 마물이 항로 밖으로 이탈할 때까지 대기"; // 도착 후에도 남은 실제 이탈
            if (!director.IsCurrentWaveResolved("W_P_03")) // 실제 외곽 공역에 도착했는지 확인
            {
                return false; // 저지 완료만으로 증거 발행 차단
            }
            escortCleared = bossGone.SetPresent(runId, true); // 실제 이탈 후 선내 확인을 여는 결과
            return escortCleared; // 물리적 호위가 끝난 경우만 응답 확인
        }

        private void MoveShip(Vector3 destination, float seconds) // 선체와 주민이 실제 안전한 경로에서 진행
        {
            Vector3 previous = ship.position; // 이동 전 선체 기준 위치
            Vector3 next = Vector3.MoveTowards(previous, destination, TravelSpeed * seconds); // 원문 속도의 다음 선체 위치
            Vector3 center = shipBody.transform.TransformPoint(shipBody.LocalCenter) + next - previous; // 이동한 실제 선체의 물리 중심
            if (Physics.CheckSphere(center, shipBody.Radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 씬 지형으로 막힌 항로 확인
            {
                return; // 장애물이 있는 동안 배를 현재 안전 위치에 유지
            }
            ship.position = next; // 실제 지형 내 여유가 확보된 이동
            if (sceneId == "P-S04") // 인계를 완료한 두 주민이 선상에 있는 장면
            {
                child.position += next - previous; // 아동 인계 위치의 승계
                caretaker.position += next - previous; // 관리인 인계 위치의 승계
            }
        }
    }
}
