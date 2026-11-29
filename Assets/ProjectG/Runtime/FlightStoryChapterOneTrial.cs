using System; // 장면별 현장 상태의 직렬화
using UnityEngine; // 전장의 위치와 이동
using UnityEngine.InputSystem; // 실제 현장 확인 입력

namespace ProjectG // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryChapterOneTrial : MonoBehaviour // 1장 주민 항로와 비공격 무리 시험
    {
        [Serializable] // 현장에서 확인하는 실제 지점과 증거
        public sealed class Checkpoint // 장면을 진행하는 관측·보고 작업
        {
            public Transform focus; // 조종사가 접근하는 실제 확인 지점
            public FlightStoryEvidenceSignal[] evidence; // 이 지점이 확정하는 현재 장면 근거
            public bool needsFlockObservation; // 무리가 속도를 바꾼 뒤 관측 가능한 조건
        }

        [SerializeField] private Checkpoint[] survey; // C01-S01 항로와 무리 관측
        [SerializeField] private Checkpoint[] preparation; // C01-S02 운송업자와 예비 항로
        [SerializeField] private Checkpoint engagement; // C01-S03 공격 개체의 구분
        [SerializeField] private GameObject[] markers; // 해당 장면에서만 표시하는 장소
        [SerializeField] private Transform[] flock; // 사용자가 승인한 비공격 소형 마물 세 개체
        [SerializeField] private Transform[] flockStart; // 각 개체의 별도 출발 위치
        [SerializeField] private Transform[] flockExit; // 각 개체가 도달할 실제 우회 경로
        [SerializeField] private Collider exitVolume; // 마지막 개체까지 확인하는 우회 도착 부피
        [SerializeField] private Collider bypassVolume; // 비행체가 침범하면 무리가 멈추는 분리 항로
        [SerializeField] private FlightStoryProtectedBody transport; // 180 내구의 주민 수송선
        [SerializeField] private Transform shipStart; // 안전 구역에서 대기하는 수송선
        [SerializeField] private Transform shipEnd; // 24wu 안전 항로의 통과 지점
        [SerializeField] private FlightStoryEvidenceSignal safelyRouted; // 비공격 무리의 개별 이탈 근거
        [SerializeField] private FlightStoryEvidenceSignal safelyEscorted; // 저지와 수송선 실제 통과 증거
        [SerializeField] private FlightStoryEvidenceSignal attackObserved; // 현재 적의 실제 공격 예고를 확인한 증거
        private const string WaveId = "W_C01_01"; // 시트에 지정된 한 공격 개체
        private const float Reach = 4f; // 현장 확인 반경
        private FlightPilotVitals pilot; // 현재 출격의 실제 조종사
        private string runId; // 이전 시도에서 발행한 근거와 분리
        private string sceneId; // 현재 실행 장면
        private int step; // 해당 장면의 다음 관측
        private float quiet; // 항로가 연속해 안전했던 시간
        private bool flockSlowed; // 무리가 실제로 같은 구간에서 감속한 상태
        private bool observed; // 이번 시도의 실제 공격 방향 확인 완료
        private bool escortComplete; // 무리와 주민이 모두 안전하게 항로를 벗어난 상태

        internal string CurrentTask { get; private set; } // 전장 목표 HUD에 보여줄 실제 조작

        public void Configure(Checkpoint[] first, Checkpoint[] second, Checkpoint combat, GameObject[] sceneMarkers, Transform[] actors, Transform[] origins, Transform[] destinations, Collider arrival, Collider corridor, FlightStoryProtectedBody ship, Transform waiting, Transform passed, FlightStoryEvidenceSignal bypass, FlightStoryEvidenceSignal escort, FlightStoryEvidenceSignal preview) // 실제 1장 경로와 모든 장면 확인 지점 연결
        {
            survey = first; // 무리와 항로 관측 순서
            preparation = second; // 실제 예비 항로 확인 순서
            engagement = combat; // 공격 개체를 확인한 뒤 교전 허용
            markers = sceneMarkers; // 장면별 시각 표식
            flock = actors; // 전투 기능을 제거한 소형 마물 모델
            flockStart = origins; // 각 개체의 별도 현장 위치
            flockExit = destinations; // 각 개체의 실제 도착 위치
            exitVolume = arrival; // 전원 이탈을 검사할 우회 공역
            bypassVolume = corridor; // 사람이 들어오면 어긋나는 무리 전용 항로
            transport = ship; // 동일 출격에서 승계하는 선체
            shipStart = waiting; // 주민 수송선 대기 목표
            shipEnd = passed; // 지정된 24wu 통과 지점
            safelyRouted = bypass; // 이탈을 완료한 전체 무리 확인
            safelyEscorted = escort; // 저지와 안전 수송의 완료 근거
            attackObserved = preview; // 실제 공격 예고와 같은 시도의 별도 관측 근거
        }

        private void Update() // 현재 장면의 현장 입력과 실제 두 항로 진행
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 전장에 붙은 출격
            if (director == null || !director.CanDriveFieldObjectives || director.Stage.id != "ST-1-1" || Time.timeScale <= 0f) // 1장 조사 중 실제 시뮬레이션에서만 동작
            {
                return; // 다른 임무와 일시정지 상태 보존
            }
            if (runId != director.Attempt.RunId) // 같은 저장에서 시작한 새 실제 시도
            {
                runId = director.Attempt.RunId; // 이번 현장 근거의 시도 ID
                pilot = FindFirstObjectByType<FlightPilotVitals>(); // 실제 플레이어 비행체
                sceneId = null; // 시작할 장면의 초기화 요청
                transport.transform.position = shipStart.position; // 전투 전에 수송선을 대기 부피에 복귀
                ResetFlock(); // 원문의 비공격 무리의 출발 상태 초기화
            }
            string scene = director.Attempt.CurrentSceneId; // 현재 증거가 속할 장면
            if (scene != sceneId) // 새로운 장면의 실제 진입
            {
                Enter(scene); // 이전 장면 입력과 안전 측정 초기화
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 현재 프레임의 정상 확인 입력
            if (sceneId == "C01-S03") // 실제 교전과 독립된 우회 항로
            {
                RunEncounter(director, pressed); // 마물과 수송선의 안전한 통과
                return; // 관측 경로 자동 실행 방지
            }
            Checkpoint[] queue = sceneId == "C01-S01" ? survey : preparation; // 현재 장면에 배치한 실제 지점
            if (step < queue.Length && queue[step].needsFlockObservation && At(queue[step].focus)) // 실제 무리 관측 지점에 접근했을 때만 이동
            {
                ObserveFlock(Time.deltaTime); // 속도가 바뀌는 실제 물리 좌표
            }
            CurrentTask = step < queue.Length ? queue[step].focus.name + " · F 확인" : null; // 현재 상호작용 위치 또는 장면 완료
            if (step < queue.Length) // 실제 다음 현장 확인이 남은 상태
            {
                ConfirmCheckpoint(queue[step], pressed); // 현재 작업 뒤에 다음 관측 지점 해제
            }
        }

        private void Enter(string scene) // 각 장면에서 보이는 현장과 초기 진행
        {
            sceneId = scene; // 지금 실행 중인 원문의 장면
            step = 0; // 새 장면의 첫 확인
            quiet = 0f; // 이전 장면이나 출격의 안전 측정 제거
            observed = false; // 현재 공격 개체의 사격 방향만 확인 가능
            escortComplete = false; // 새 출격의 실제 항로 통과가 필요한 상태
            for (int index = 0; index < markers.Length; index++) // 각 장면의 독립 안내
            {
                markers[index].SetActive(sceneId == $"C01-S{index + 1:00}"); // 현재 작업의 시각 표지
            }
            if (sceneId == "C01-S03") // 공격 개체와 비공격 무리의 실제 이탈 시작
            {
                ResetFlock(); // 현 관측부터 마지막 개체 이탈까지 다시 검증
            }
        }

        private void ResetFlock() // 비공격 무리의 위치와 이전 관측 기록 초기화
        {
            flockSlowed = false; // 이번 시도의 실제 감속 대기
            for (int index = 0; index < flock.Length; index++) // 확정한 시험 무리의 각 개체
            {
                if (flock[index] != null) // 현재 프리팹에 남은 개체만 위치 조정
                {
                    flock[index].position = flockStart[index].position; // 각자의 실제 출발 지점
                }
            }
        }

        private void ObserveFlock(float seconds) // 무리의 화면상 실제 이동과 감속
        {
            if (flock[0] == null) // 선두의 관측을 확인할 수 없는 상태
            {
                return; // 임의 감속 증거 발행 방지
            }
            Vector3 delta = flock[0].position - flockStart[0].position; // 선두의 실제 이동 거리
            flockSlowed |= delta.sqrMagnitude >= 36f; // 전 개체가 같은 구간에서 속도를 바꾸는 기준
            MoveFlock(flockSlowed ? 4f : 8f, seconds); // 관측에서 구분하는 두 시험 이동 속도
        }

        private void MoveFlock(float speed, float seconds) // 사람 항로와 섞이지 않는 세 개체의 우회
        {
            for (int index = 0; index < flock.Length; index++) // 하나의 무리에 속한 각 실제 모델
            {
                Transform actor = flock[index]; // 현재 이동을 검증할 개체
                if (actor == null) // 현재 이탈 조건을 확인할 수 없는 개체
                {
                    continue; // 남은 개체까지 비정상 정지하는 상황 방지
                }
                Vector3 next = Vector3.MoveTowards(actor.position, flockExit[index].position, speed * seconds); // 해당 개체의 실제 목적지 접근
                if (!Physics.CheckSphere(next, .65f, 1 << 8, QueryTriggerInteraction.Ignore)) // 실제 지형과 개체의 충돌 여유
                {
                    actor.position = next; // 기존 항로 안에서만 움직이는 물리 위치
                }
            }
        }

        private void RunEncounter(FlightStoryDirector director, bool pressed) // 수송선·비공격 무리·공격 개체의 분리 검증
        {
            if (escortComplete) // 실제 대상이 모두 벗어나 안전 목표가 이미 확정된 상태
            {
                return; // 완료 이후 새로운 경고로 바뀌지 않는 정산 대기
            }
            if (step == 0) // 적 출현 전에 현재 시도에서 필요한 현장 식별
            {
                CurrentTask = engagement.focus.name + " · F 확인"; // 현재 시도의 공격 개체 구분과 우회로 확인
                ConfirmCheckpoint(engagement, pressed); // 실제 위치를 확인한 뒤 시트의 유한 웨이브 허용
                return; // 식별 전에 수송선 진행 금지
            }
            if (!observed) // 실제 배치가 사격 방향을 표시해야 얻는 별도 근거
            {
                CurrentTask = "중갑 비늘가오리의 실제 공격 예고 확인 · F"; // 현재 전투에서 표시한 공격 방향 확인
                RecordPreview(director, pressed); // 실제 배치가 표시한 방향을 두 번째로 확인
                return; // 적 예고를 확인한 뒤에 무리와 수송선의 이동 개방
            }
            if (pilot == null || FlightStorySpatial.OverlapsSphere(bypassVolume, pilot.transform.position, .65f)) // 조종사가 아직 무리의 우회 공간을 점유하는 상태
            {
                quiet = 0f; // 항로가 다시 비워질 때 판정 시간 재시작
                CurrentTask = "비공격 무리 우회로에서 벗어나기"; // 필요한 회피 위치 안내
                return; // 비공격 무리의 실제 이동과 수송선 진행 대기
            }
            MoveFlock(4f, Time.deltaTime); // 교전과 독립된 비공격 무리의 실제 우회
            CurrentTask = "중갑 비늘가오리 저지와 우회로 확보"; // 정상 전투 중 선박 대기 이유
            if (!director.IsCurrentWaveSuppressed(WaveId) || !director.IsCurrentWaveResolved(WaveId) || !AllFlockArrived()) // 물리적으로 모든 위협과 무리가 안전한 상태인지 확인
            {
                quiet = 0f; // 한 개체라도 남았으면 연속 안전 시간 초기화
                return; // 상호작용이나 타격으로 도착 결과 대체 방지
            }
            safelyRouted.SetPresent(runId, true); // 무리의 마지막 개체까지 확인한 현재 증거
            quiet += Time.deltaTime; // 실시간 5초 동안 이어지는 분리 상태
            CurrentTask = "수송선의 24wu 안전 통과 확인"; // 실제 운송을 완료하는 목표
            if (quiet < 5f) // 원문의 안전 확인 시간
            {
                return; // 잠깐 경로가 빈 상태에서 즉시 출발 방지
            }
            Transform ship = transport.transform; // 현재 출격에서 승계하는 수송선
            Vector3 next = Vector3.MoveTowards(ship.position, shipEnd.position, 3f * Time.deltaTime); // 실제 수송선의 원문 운항 속도
            Vector3 center = ship.TransformPoint(transport.LocalCenter) + next - ship.position; // 보호 충돌과 같은 실제 선체 중심
            if (Physics.CheckSphere(center, transport.Radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 물리적으로 막힌 주민 항로
            {
                quiet = 0f; // 항로 회복 뒤 원문 시간부터 다시 확인
                return; // 선체를 마지막 안전 위치에 유지
            }
            ship.position = next; // 현재 실제 수송선 위치 갱신
            if (ship.position == shipEnd.position && safelyEscorted.SetPresent(runId, true)) // 마지막 실제 운송 완료
            {
                escortComplete = true; // 물리적인 이탈과 운항이 끝난 상태를 고정
                CurrentTask = null; // F8 정산과 임무 완료가 가능한 상태
            }
        }

        private void RecordPreview(FlightStoryDirector director, bool pressed) // 실제 공격 예고 뒤 같은 시도의 관측 확인
        {
            if (pressed && At(engagement.focus) && director.HasCurrentWavePreview(WaveId)) // 실제 표시한 방향과 현재 위치의 확인
            {
                observed = attackObserved.SetPresent(runId, true); // 공격 예고를 실행한 현재 적의 증거
            }
        }

        private bool BypassOpen() // 교전 전에 실제로 비어 있는 하단 경로 확인
        {
            if (pilot == null || FlightStorySpatial.OverlapsSphere(bypassVolume, pilot.transform.position, .65f)) // 조종사가 점유한 우회로와 분리
            {
                return false; // 조종자의 실제 경로 이탈 대기
            }
            for (int index = 0; index < flock.Length; index++) // 세 개체의 실제 전용 동선
            {
                if (Physics.CheckCapsule(flockStart[index].position, flockExit[index].position, .65f, 1 << 8, QueryTriggerInteraction.Ignore)) // 전용 동선을 막는 물리 지형 확인
                {
                    return false; // 지형이 있는 동안 유한 교전의 시작 대기
                }
            }
            return true; // 세 개체의 독립 우회로가 비어 있는 상태
        }

        private bool AllFlockArrived() // 비어 있는 명단으로 완료할 수 없는 세 개체 판정
        {
            if (flock.Length != 3) // 사용자 승인 시험 무리의 실제 규모
            {
                return false; // 예상 개체가 없으면 정산 대기
            }
            for (int index = 0; index < flock.Length; index++) // 개체별 실제 우회 도착 확인
            {
                Transform actor = flock[index]; // 현재 이탈을 확인할 실제 소형 마물
                if (actor == null || (actor.position - flockExit[index].position).sqrMagnitude > .01f || !FlightStorySpatial.ContainsSphere(exitVolume, actor.position, .65f)) // 지정 출구와 공역을 모두 통과한 개체
                {
                    return false; // 한 개체라도 도착하지 않은 상태
                }
            }
            return true; // 실제 세 개체의 우회 이탈
        }

        private void ConfirmCheckpoint(Checkpoint point, bool pressed) // F 입력의 실제 접근과 관측 근거 발행
        {
            if (!pressed || !At(point.focus) || point.needsFlockObservation && !flockSlowed || point == engagement && !BypassOpen()) // 실제 거리·관측·입력과 우회로의 동시 확인
            {
                return; // 현장 접근이나 실제 관측 대기
            }
            foreach (FlightStoryEvidenceSignal signal in point.evidence) // 현재 확인에서 발행하는 각 원문 사실
            {
                if (!signal.SetPresent(runId, true)) // 이전 시도 또는 다른 장면의 입력 거부
                {
                    return; // 다음 관측으로 건너뛰지 않는 실패
                }
            }
            step++; // 해당 현장 근거 확인 뒤 다음 순서 개방
        }

        private bool At(Transform point) // 현재 조종사의 실제 확인 위치
        {
            return pilot != null && (pilot.transform.position - point.position).sqrMagnitude <= Reach * Reach; // 올바른 현장 확인 반경
        }
    }
}
