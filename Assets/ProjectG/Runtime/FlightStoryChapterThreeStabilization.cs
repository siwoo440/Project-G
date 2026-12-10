using System; // 관측 시각과 장면 배치 자료형
using UnityEngine; // 현장 설비, 인력과 계측 위치
using UnityEngine.InputSystem; // 현장 확인과 재연결 입력

namespace ProjectG // 프로젝트 G 스토리 실행 영역
{
    [DefaultExecutionOrder(50)] // 실제 피격과 이동 뒤 현장 결과 확인
    public sealed class FlightStoryChapterThreeStabilization : MonoBehaviour // 제3장 통로 방어와 안전 준비
    {
        private const string DefenseScene = "C03-S06"; // 유일한 통로 방어 장면
        private const string DepartureScene = "C03-S07"; // 전투 정산 뒤 조사 준비 장면
        private const float Tolerance = .50f; // 각 가장자리의 허용 편차
        private const float ConfirmDistanceSquared = 16f; // 실제 표지 확인 반경의 제곱

        [Serializable] // 원문 장면과 실제 확인 순서의 저장
        public sealed class SafeScene // 방어 전후의 비전투 자료 확인
        {
            public string sceneId; // 원문의 안전 장면 ID
            public GameObject markers; // 현재 장면에 표시할 물리 표지
            public FlightStoryChapterTwoEntry.Checkpoint[] points; // 자료·운용 인력·귀환 계획 확인 위치
        }

        [Serializable] // 지역 관측 anchor와 실제 가장자리의 연결
        public sealed class ObservationPoint // 한 관측대가 읽는 독립 물리 가장자리
        {
            public Transform meter; // 떨어진 관측대의 계측 위치
            public Transform baseline; // 해당 지역의 기준 가장자리
            public Transform edge; // 설비 출력에 반응하는 실제 가장자리
            public Vector3 direction; // 해당 가장자리의 흔들림 방향
            public float heldOffset; // 실제 설비 가동 중 지역별 시험 편차
            public float driftOffset; // 출력이 끊긴 상태의 지역별 시험 편차
            public float response; // 해당 가장자리의 물리 변화 속도

            internal float ReadDeviation() // 작동 중인 계측대가 읽는 현재 가장자리 편차
            {
                if (meter == null || baseline == null || edge == null || !meter.gameObject.activeInHierarchy || !baseline.gameObject.activeInHierarchy || !edge.gameObject.activeInHierarchy) // 계측기 또는 측정 대상 누락
                {
                    return float.PositiveInfinity; // 기준을 충족할 수 없는 관측 결과
                }
                return Vector3.Distance(baseline.position, edge.position); // 지역 기준과 실제 가장자리 사이의 물리 거리
            }

            internal void MoveEdge(bool supplied, float seconds) // 운용 출력이 실제 가장자리에 미치는 영향
            {
                float offset = supplied ? heldOffset : driftOffset; // 출력 상태에 따른 지역별 목표 편차
                Vector3 equilibrium = baseline.position + baseline.TransformDirection(direction) * offset; // 기준 위치에서 계산한 물리 이동 목표
                edge.position = Vector3.MoveTowards(edge.position, equilibrium, response * seconds); // 각 가장자리의 독립 이동
            }
        }

        internal sealed class ObservationWindow // 동일 연속 관측 안에서 필요한 시험 시간
        {
            private readonly FlightStoryProgress stable = new FlightStoryProgress(20d, true); // 세 관측점이 같이 유지되는 20초
            private readonly FlightStoryProgress handoff = new FlightStoryProgress(3d, true); // 두 인력이 동시에 영창하는 3초
            private readonly FlightStoryProgress backup = new FlightStoryProgress(5d, true); // 끊김 없이 예비 동력이 공급되는 5초
            private double lastSample = double.NaN; // 앞선 실제 관측의 시각
            private bool wasOverlapping; // 이전 표본의 영창 겹침 확인
            private bool wasBackup; // 이전 표본의 예비 공급 확인

            internal double StableSeconds => stable.Seconds; // 화면에 표시할 연속 안정 시간
            internal bool HandoffComplete => handoff.Complete; // 유효 구간 안의 교대 확인 결과
            internal bool BackupComplete => backup.Complete; // 유효 구간 안의 예비 공급 결과
            internal bool Qualified => stable.Complete && HandoffComplete && BackupComplete; // 같은 구간에서 충족한 세 연속 조건

            internal void Record(double now, bool valid, bool overlapping, bool onBackup) // 실제 0.25초 관측 표본 반영
            {
                if (!valid || now - lastSample != .25d) // 허용 범위 이탈 또는 누락 표본
                {
                    Interrupt(); // 이전 연속 구간과 부가 확인의 폐기
                }
                if (!valid) // 안정 및 실제 공급 확인 누락
                {
                    return; // 무효 표본의 작업량 적립 금지
                }
                double interval = double.IsNaN(lastSample) ? 0d : now - lastSample; // 유효한 두 실측 표본 사이 시간
                stable.Step(interval, true); // 세 지점의 연속 안정 유지
                if (!HandoffComplete) // 현재 관측 구간의 교대 완료 전
                {
                    handoff.Step(interval, overlapping && wasOverlapping); // 양쪽 표본에 영창 겹침이 있는 구간만 인정
                }
                if (!BackupComplete) // 현재 관측 구간의 예비 공급 확인 전
                {
                    backup.Step(interval, onBackup && wasBackup); // 양쪽 표본에 예비 공급이 있는 구간만 인정
                }
                lastSample = now; // 다음 연속 표본의 실제 기준 시각
                wasOverlapping = overlapping; // 다음 표본에서 확인할 교대 상태
                wasBackup = onBackup; // 다음 표본에서 확인할 예비 공급 상태
            }

            internal void Interrupt() // 끊긴 시전·출력·표본으로 관측 구간 재시작
            {
                lastSample = double.NaN; // 이전 시각과의 연속 계산 중단
                wasOverlapping = false; // 이전 교대 상태의 폐기
                wasBackup = false; // 이전 예비 공급 상태의 폐기
                stable.Step(0d, false); // 이전 20초 확인의 초기화
                handoff.Step(0d, false); // 이전 3초 교대 확인의 초기화
                backup.Step(0d, false); // 이전 5초 예비 공급 확인의 초기화
            }
        }

        [SerializeField] private SafeScene[] safeScenes; // 관측 보정과 공적 조사 준비 경로
        [SerializeField] private GameObject worksite; // 방어와 조사 준비에서 공유하는 실제 현장
        [SerializeField] private FlightStoryProtectedBody connection; // 주·예비 동력이 공유하는 단일 내구 몸체
        [SerializeField] private Transform workbench; // 문양·영창·동력 운용을 시작할 작업대
        [SerializeField] private GameObject glyph; // 실제 가동 여부가 보이는 문양 표지
        [SerializeField] private Transform handoffPoint; // 다른 인력을 시전대로 부르는 안전 위치
        [SerializeField] private Transform backupPoint; // 공통 연결부로 예비 동력을 보내는 설비 위치
        [SerializeField] private Transform reconnectPoint; // 필수 연결부에서 떨어진 안전한 재연결 지점
        [SerializeField] private Transform returnPoint; // 유지 인력과 귀환 지원을 확인하는 외부 지점
        [SerializeField] private GameObject primaryPower; // 주 전원에서 나오는 실제 출력 표시
        [SerializeField] private GameObject backupPower; // 예비 전원에서 나오는 실제 출력 표시
        [SerializeField] private Transform[] casters; // 실제 운용 인력과 교대 인력의 물리 표식
        [SerializeField] private Transform[] casterPosts; // 두 운용 인력이 각각 영창하는 자리
        [SerializeField] private Transform[] standbyPosts; // 교대 전과 후의 별도 안전 대기 자리
        [SerializeField] private GameObject[] chants; // 두 인력의 실제 영창 상태 표시
        [SerializeField] private BoxCollider closedGate; // 제4장 이전에 닫힌 물리 통과 경계
        [SerializeField] private ObservationPoint[] observations; // 독립적인 세 지역 계측기
        [SerializeField] private FlightStoryEvidenceSignal[] waves; // 현재 출격의 세 유한 배치 승인 근거
        [SerializeField] private FlightStoryEvidenceSignal[] defenseFacts; // 실제 C03-S06 완료의 현장 근거
        [SerializeField] private FlightStoryEvidenceSignal departureGathered; // 현재 안정 확인 뒤의 외부 집결 근거
        [SerializeField] private FlightStoryEvidenceSignal departureConfirmed; // 외부 집결 뒤의 안전한 완료 요청 근거

        private readonly ObservationWindow window = new ObservationWindow(); // 현재 출격의 한 유효 관측 구간
        private FlightStoryDirector owner; // 관측 틱과 실제 출격을 제공하는 실행기
        private Transform pilot; // 현재 조종사의 실제 접근 위치
        private SafeScene safeScene; // 목적에 맞는 현재 자료 확인 경로
        private string runId; // 증거를 발행하는 현재 출격 식별자
        private string sceneId; // 지금 현장에 표시하는 원문 장면
        private int step; // 안전 장면의 다음 실제 확인 항목
        private int activeCaster; // 현장에서 현재 영창을 주도하는 사람
        private double lastDurability; // 연결 손상을 감지할 직전 내구
        private float reconnectSeconds; // 안전한 지점의 연속 재연결 상호작용
        private bool operating; // 작업대에서 문양과 실제 운용을 시작한 상태
        private bool linked; // 손상 없이 전력을 전달하는 공통 연결 상태
        private bool relieving; // 시전대에 들어가 교대를 준비하는 다른 인력
        private bool supplyingBackup; // 실제로 예비 쪽에서 공급 중인 상태
        private bool returningReady; // 현재 안정 상태에서 귀환 지원을 확인한 결과
        private bool gathered; // 아직 통로 밖인 상태로 집결을 확인한 결과

        internal string CurrentTask { get; private set; } // 현장 HUD의 다음 확인 목표

        public void Configure(SafeScene[] safety, GameObject site, FlightStoryProtectedBody protectedConnection, Transform start, GameObject sigil, // 준비 경로와 공통 연결 몸체
            Transform handoff, Transform backup, Transform reconnect, Transform returnSupport, GameObject mainOutput, GameObject backupOutput, // 실제 교대·예비 동력·재연결 지점
            Transform[] people, Transform[] activePosts, Transform[] waitingPosts, GameObject[] chantMarks, BoxCollider passage, ObservationPoint[] meters, // 운용 인력 자리와 물리 통과 경계
            FlightStoryEvidenceSignal[] waveSignals, FlightStoryEvidenceSignal[] foundations, FlightStoryEvidenceSignal atGathering, FlightStoryEvidenceSignal finalConfirmation) // 원문 방어와 안전 확인 근거
        {
            safeScenes = safety; // 비전투 장면별 자료 위치
            worksite = site; // 방어 전후에 실제로 보이는 설비 구역
            connection = protectedConnection; // 단일 필수 연결의 내구 몸체
            workbench = start; // 실제 가동 확인 위치
            glyph = sigil; // 현장 문양 운영 상태
            handoffPoint = handoff; // 대기 인력에게 교대를 요청할 위치
            backupPoint = backup; // 예비 동력 전환 위치
            reconnectPoint = reconnect; // 손상 뒤 실제 재연결 위치
            returnPoint = returnSupport; // 안정 상태에서 귀환 지원 확인 위치
            primaryPower = mainOutput; // 주 공급원 출력 표시
            backupPower = backupOutput; // 예비 공급원 출력 표시
            casters = people; // 현장 운용 담당자 표식
            casterPosts = activePosts; // 두 사람이 영창하는 각각의 자리
            standbyPosts = waitingPosts; // 시전에서 벗어난 안전 대기 자리
            chants = chantMarks; // 영창 가동의 시각 표시
            closedGate = passage; // 앞에 집결할 실제 통과 경계
            observations = meters; // 지역마다 따로 측정하는 현장 계측기
            waves = waveSignals; // 세 유한 접근 배치의 순서
            defenseFacts = foundations; // 교전과 관측의 실측 신호
            departureGathered = atGathering; // 현재 안정 상태의 집결 신호
            departureConfirmed = finalConfirmation; // 통로 밖 완료 확인 신호
        }

        private void OnDisable() // 출격이 닫힐 때 현장 관측 연결 해제
        {
            if (owner != null) // 연결한 관측 실행기 확인
            {
                owner.ObservationTick -= Observe; // 같은 출격의 관측 구독 해제
            }
            owner = null; // 종료한 출격 참조 정리
        }

        private void Update() // 현재 장면의 물리 상호작용 실행
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 스토리 출격 실행기
            if (director == null || director.Stage?.id != "ST-3-2" || !director.CanDriveFieldObjectives || Time.timeScale <= 0f) // 저장·대화·일시정지 중 현장 시계 중단
            {
                return; // 유효한 통로 시험에서만 현장 처리
            }
            if (owner != director) // 실제 관측 틱을 처음 연결하는 시점
            {
                owner = director; // 현재 출격 실행기 연결
                owner.ObservationTick += Observe; // 0.25초 실제 표본 시각 구독
            }
            if (runId != director.Attempt.RunId || sceneId != director.Attempt.CurrentSceneId) // 재시도 또는 장면 전환의 물리 배치 경계
            {
                Enter(director); // 해당 장면의 설비와 외부 자료 배치
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 현재 프레임의 실제 F 확인
            bool held = Keyboard.current?.fKey.isPressed == true; // 재연결 도중 지속해서 잡고 있는 F 입력
            if (sceneId == DefenseScene) // 실제 방어와 연속 관측
            {
                AdvanceDefense(pressed, held, Time.deltaTime); // 현재 운용과 교전 준비 처리
                return; // 안전 자료 확인과 방어 상호작용의 장면 구분
            }
            if (sceneId == DepartureScene) // 성공 정산 이후 출발 준비
            {
                MoveWorksite(Time.deltaTime, false); // 현재 운용 상태와 실제 가장자리 갱신
            }
            ConfirmSafe(pressed); // 실제 자료 또는 통로 밖 집결 확인
        }

        private void Enter(FlightStoryDirector director) // 장면마다 현장과 확인 순서 초기화
        {
            bool keepsOperating = sceneId == DefenseScene && runId == director.Attempt.RunId; // 방어 뒤 같은 현장을 잇는 경우
            runId = director.Attempt.RunId; // 현재 시도의 신호 식별자
            sceneId = director.Attempt.CurrentSceneId; // 지금 표시할 원문 장면
            safeScene = Array.Find(safeScenes, route => route.sceneId == sceneId); // 장면에 연결된 자료 위치
            pilot = FindFirstObjectByType<FlightPilotVitals>()?.transform; // 현재 플레이어 비행체의 물리 위치
            foreach (SafeScene route in safeScenes) // 현재 장면의 자료 표지만 표시
            {
                route.markers.SetActive(route == safeScene); // 이전 장면의 표지 숨김
            }
            bool safeContinuation = sceneId == DepartureScene; // 전투 정산 뒤에만 열리는 안전 장면
            worksite.SetActive(sceneId == DefenseScene || safeContinuation || sceneId == "C03-S05"); // 준비 또한 실제 설비를 확인하는 물리 구역
            step = 0; // 현재 장면의 첫 확인 항목
            window.Interrupt(); // 이전 시도 또는 장면의 임시 관측 폐기
            operating = safeContinuation; // 안전 체크포인트에서 계속 일하는 운용팀 복원
            linked = safeContinuation; // 방어 정산 후에 남은 공통 연결의 가동 복원
            activeCaster = keepsOperating ? activeCaster : 0; // 이어지는 장면에서 이미 교대한 운용 인력 유지
            relieving = false; // 이전 교대 요청 기록 정리
            supplyingBackup = safeContinuation && keepsOperating && supplyingBackup; // 이어지는 현장의 실제 공급원 유지
            lastDurability = director.Protection(connection.TargetId).Durability; // 공통 연결부의 현재 실제 내구
            reconnectSeconds = 0f; // 중단된 재연결 입력 정리
            returningReady = false; // 현재 시도의 귀환 지원 확인 초기화
            gathered = false; // 현재 안전 장면의 집결 확인 초기화
            ResetActors(); // 현장 인력과 실제 설비의 현재 가동 배치
        }

        private void ResetActors() // 체크포인트에서 물리 인력의 기본 위치 복구
        {
            casters[activeCaster].position = casterPosts[activeCaster].position; // 운용 중이거나 시작할 인력의 시전 자리
            int waiting = 1 - activeCaster; // 반대편의 대기 인력 번호
            casters[waiting].position = standbyPosts[waiting].position; // 교대를 기다리는 인력의 실제 위치
            MoveWorksite(0f, false); // 현장 표시와 출력의 즉시 반영
        }

        private void AdvanceDefense(bool pressed, bool held, float seconds) // 필수 동력·인력·유한 공격의 현재 작업
        {
            double durability = owner.Protection(connection.TargetId).Durability; // 실제 피격을 받은 공통 내구
            if (durability < lastDurability) // 물리 연결부에 실제로 인정된 피해
            {
                linked = false; // 손상으로 끊긴 주·예비 전원의 공통 경로
                reconnectSeconds = 0f; // 손상 전의 재연결 시도 초기화
            }
            lastDurability = durability; // 다음 프레임의 물리 상태 확인 기준
            bool threatened = owner.HasThreatNear(connection.transform.position, 8f, Vector3.zero); // 공통 연결부 중심 8wu의 개체·위험 탄도
            if (!operating && pressed && At(workbench) && durability >= 1d && !threatened) // 실제 작업대의 가동 확인
            {
                operating = linked = true; // 주 동력 연결과 문양·영창 운용 시작
            }
            if (operating && !linked) // 물리 손상 뒤 회복 가능한 대기 상태
            {
                bool safeReconnect = durability >= 1d && At(reconnectPoint) && !owner.HasThreatNear(reconnectPoint.position, 4f, Vector3.zero); // 피해 반경 밖의 실제 재연결 위치
                reconnectSeconds = safeReconnect && held ? reconnectSeconds + seconds : 0f; // 같은 위치에서 지속한 상호작용 시간
                if (reconnectSeconds >= 4f) // 중단 없이 채운 4초의 물리 조작
                {
                    linked = true; // 기존 내구 그대로 되살린 공통 전력 경로
                }
            }
            if (operating && linked && !threatened && owner.Attempt.CombatStarted && pressed) // 보호된 실제 교전 중 작업 요청
            {
                if (!window.HandoffComplete && At(handoffPoint)) // 현재 유효 구간에서 필요한 교대 위치
                {
                    relieving = true; // 대기 인력을 실제 시전 위치로 이동
                }
                if (At(backupPoint)) // 주 전원과 떨어진 예비 공급 전환 지점
                {
                    supplyingBackup = true; // 공통 연결부를 통해 실제 공급원 전환
                }
            }
            MoveWorksite(seconds, threatened); // 인력 이동과 실제 전원 상태로 가장자리 이동
            bool channeling = PowerOn && (chants[0].activeInHierarchy || chants[1].activeInHierarchy); // 문양·영창·동력이 동시에 유지되는 상태
            if (!channeling) // 실제 시전, 공통 동력 또는 출력 중단
            {
                window.Interrupt(); // 같은 시도 안에서 연속 관측만 다시 시작
            }
            if (channeling) // 실제 가동 이후 첫 접근 교전 허용
            {
                waves[0].SetPresent(runId, true); // 한 번뿐인 첫 유한 배치 신호
            }
            for (int index = 1; index < waves.Length; index++) // 현재 교전에 남은 두 유한 접근 확인
            {
                if (owner.CanReleaseNextWave(waves[index - 1].FactId, waves[index].FactId, index == 2 ? 2 : 3)) // 직전 전체 발행·최소 경과 초·개체 상한
                {
                    waves[index].SetPresent(runId, true); // 회복 중에도 기존 실제 교전 일정만 유지
                }
            }
            bool stable = channeling && ReadsInRange(); // 현재 위치에서 다시 검증한 실제 물리 안정
            bool safe = owner.AreCurrentWavesSafe() && !threatened; // 세 유한 배치와 현장 위험 탄도 처리 결과
            if (!stable || !safe || !BeforeGate()) // 지금 통로 시험을 종료할 수 없는 대기
            {
                returningReady = false; // 이전 지원 확인의 현재 유효성 해제
            }
            if (pressed && safe && stable && window.Qualified && BeforeGate() && At(returnPoint)) // 통로 밖에서만 가능한 귀환 지원의 확인
            {
                returningReady = true; // 현장 유지 인력과 귀환 경로 준비 완료
            }
            PublishDefenseFacts(stable, safe); // 실제 관측·정리·귀환 확인 상태를 트랜잭션 앞에 전달
            SetDefenseTask(safe); // 정착되지 않은 실제 작업을 HUD에 표시
        }

        private void MoveWorksite(float seconds, bool threatened) // 현장 물리 인력과 독립된 안정화 설비 갱신
        {
            glyph.SetActive(operating); // 작업대에서 가동한 실제 문양 표시
            int waiting = 1 - activeCaster; // 다음 교대 또는 쉬는 인력 번호
            MoveCaster(activeCaster, casterPosts[activeCaster], seconds); // 현재 시전 인력의 실제 근무 위치
            MoveCaster(waiting, relieving ? casterPosts[waiting] : standbyPosts[waiting], seconds); // 호출 뒤에만 자리를 옮기는 교대자
            bool canChant = operating && linked && !threatened; // 가동 상태와 물리 위협을 반영한 시전 조건
            for (int index = 0; index < casters.Length; index++) // 두 운용 인력의 서로 다른 시전 위치 확인
            {
                bool onPost = casters[index].gameObject.activeInHierarchy && (casters[index].position - casterPosts[index].position).sqrMagnitude <= .01f; // 현재 실제 시전 위치
                chants[index].SetActive(canChant && onPost && (index == activeCaster || relieving)); // 시전대에 선 사람의 실제 영창 유지
            }
            bool supplied = canChant && glyph.activeInHierarchy && (chants[0].activeInHierarchy || chants[1].activeInHierarchy); // 동력·문양·영창의 실제 출력
            primaryPower.SetActive(supplied && !supplyingBackup); // 주 전원으로 실제 가동한 결과
            backupPower.SetActive(supplied && supplyingBackup); // 같은 연결부로 예비 전원을 보내는 결과
            foreach (ObservationPoint point in observations) // 지역별 물리 가장자리의 독립 갱신
            {
                point.MoveEdge(supplied, seconds); // 계측과 별도로 작동하는 실제 안정 장치
            }
        }

        private void MoveCaster(int index, Transform destination, float seconds) // 시전 인력의 물리 교대 이동
        {
            casters[index].position = Vector3.MoveTowards(casters[index].position, destination.position, 2f * seconds); // 보호 구역 안에서 다른 인력과 분리된 이동
        }

        private void Observe(double now) // 실제 임무 시계의 독립 관측 표본
        {
            if (sceneId != DefenseScene) // 안전 준비에는 전투 관측 시간을 쌓지 않는 경계
            {
                return; // 현재 방어 장면만 관측 시간 기록
            }
            bool valid = owner.Attempt.CombatStarted && PowerOn && ReadsInRange(); // 교전 참여가 확정된 시도의 실제 출력과 독립 계측
            bool overlapping = chants[0].activeInHierarchy && chants[1].activeInHierarchy; // 두 시전대의 실제 동시 영창
            window.Record(now, valid, overlapping, backupPower.activeInHierarchy); // 현재 물리 값으로 같은 구간의 조건 기록
            if (window.HandoffComplete && relieving) // 유효 구간에서 연속 3초를 마친 실제 교대
            {
                activeCaster = 1 - activeCaster; // 실제 출력을 유지할 다음 운용 인력
                relieving = false; // 먼저 영창한 사람의 대기 자리 복귀
            }
            if (!window.Qualified) // 누락 또는 이탈로 현재 유지 조건이 뒤집힌 경우
            {
                returningReady = false; // 이전 종결 확인 전에 현장 안정 재검증
            }
            PublishDefenseFacts(valid, owner.AreCurrentWavesSafe() && PowerOn); // 진행 처리 직전 실제 관측 근거 갱신
        }

        private void PublishDefenseFacts(bool stable, bool safe) // 정산 전에 검증할 현재 방어 근거
        {
            defenseFacts[0].SetPresent(runId, PowerOn && ObserversPresent()); // 계측과 분리된 장비·문양·영창 가동
            defenseFacts[1].SetPresent(runId, safe && linked && lastDurability >= 1d); // 세 배치의 실제 종료와 공통 연결 보호
            defenseFacts[2].SetPresent(runId, stable && window.HandoffComplete); // 현재 유효 구간 안의 중단 없는 교대
            defenseFacts[3].SetPresent(runId, stable && window.Qualified); // 세 계측 관측 20초와 예비 공급 5초
            defenseFacts[4].SetPresent(runId, stable && safe && BeforeGate() && returningReady); // 통로 밖에서만 확인한 왕복 지원 준비
        }

        private void ConfirmSafe(bool pressed) // 비전투 자료 확인과 안전한 외부 집결
        {
            if (safeScene == null) // 실제로 연결된 안전 장면 확인
            {
                return; // 다른 장면으로 확인을 보내지 않는 경계
            }
            bool needsLiveCheck = sceneId == DepartureScene && step >= safeScene.points.Length - 1; // 마지막 집결의 현재 안정 재확인
            bool live = !needsLiveCheck || PowerOn && ReadsInRange() && BeforeGate(); // 이전 기록과 분리된 현재 외부 현장 상태
            if (gathered && !live) // 집결 확인 뒤에도 안정 상태가 벗어난 상황
            {
                gathered = false; // 과거 안정만으로 진행하지 못하게 초기화
                step = safeScene.points.Length - 1; // 외부 집결부터 다시 확인
                departureGathered.SetPresent(runId, false); // 현재 집결 근거 해제
                departureConfirmed.SetPresent(runId, false); // 현재 완료 근거 해제
            }
            if (step < safeScene.points.Length && pressed && live && At(safeScene.points[step].focus)) // 현재의 실제 자료·인력·집결 위치 확인
            {
                FlightStoryEvidenceSignal signal = safeScene.points[step].evidence; // 위치의 원문 근거 신호
                if (signal.SetPresent(runId, true)) // 현재 출격과 장면에 연결된 확인만 인정
                {
                    step++; // 다음 실제 확인 위치로 이동
                    if (sceneId == DepartureScene && step == safeScene.points.Length) // 안전한 외부 집결까지 확인한 경우
                    {
                        gathered = true; // 마지막 안정 상태 확인 완료
                        departureConfirmed.SetPresent(runId, true); // 기존 체크포인트 처리에 완료 가능 상태 전달
                    }
                }
            }
            CurrentTask = step >= safeScene.points.Length ? null : !live ? "통로 밖에서 현재 안정 범위 확인 중" : safeScene.points[step].focus.name + " · F 확인"; // 현재 안전 장면의 행동 안내
        }

        private void SetDefenseTask(bool safe) // 다음 실제 가동·교대·안정 확인 안내
        {
            if (!operating) // 아직 현장 장비를 확인하지 않은 상태
            {
                CurrentTask = workbench.name + " · F 확인"; // 동력·문양·영창의 시작 위치 안내
            }
            else if (!linked) // 물리 손상 뒤 공통 연결이 끊긴 상태
            {
                CurrentTask = $"{reconnectPoint.name} · F 유지 {Mathf.Min(4f, reconnectSeconds):0.0}/4초"; // 안전한 4초 재연결과 실제 입력 진행
            }
            else if (!owner.Attempt.CombatStarted) // 첫 실제 위협이 안전하게 접근하기 전
            {
                CurrentTask = "오른쪽 접근로 확인"; // 실제 전투 참여가 성립할 때까지 대기
            }
            else if (!window.HandoffComplete && !relieving) // 실제 두 운용 인력의 교대 요청 전
            {
                CurrentTask = handoffPoint.name + " · F 확인"; // 독립 시전대로 교대 인력 호출
            }
            else if (!supplyingBackup) // 같은 연결부를 실제 예비 쪽으로 전환하기 전
            {
                CurrentTask = backupPoint.name + " · F 확인"; // 주·예비 공급 경로를 구분하는 위치
            }
            else if (!window.Qualified || !safe) // 관측 구간과 유한 접근 처리가 아직 남은 상태
            {
                CurrentTask = $"세 지점 연속 관측 {window.StableSeconds:0.0}/20초 · 접근 방어 {owner.WaveCount}/3"; // 현재 실측 시간과 실제 배치 수
            }
            else // 교대·관측·방어 이후의 최종 현장 확인
            {
                CurrentTask = returningReady ? null : returnPoint.name + " · F 확인"; // 사람 진입 전에 한 왕복 지원 확인
            }
        }

        private bool PowerOn => primaryPower.activeInHierarchy || backupPower.activeInHierarchy; // 계측기와 별개로 나오는 실제 공급 상태
        private bool BeforeGate() => pilot != null && closedGate.enabled && closedGate.transform.InverseTransformPoint(pilot.position).z < 0f; // 닫힌 통로의 인간 측 위치
        private bool At(Transform point) => pilot != null && (pilot.position - point.position).sqrMagnitude <= ConfirmDistanceSquared; // 실제 비행체와 현장 표지 사이 거리

        private bool ObserversPresent() // 세 지역 관측대의 물리 가동 여부
        {
            return Array.TrueForAll(observations, point => point.meter != null && point.meter.gameObject.activeInHierarchy); // 서로 떨어진 계측대 모두의 관측 가능 상태
        }

        private bool ReadsInRange() // 한 순간의 세 독립 물리 관측 결과
        {
            return Array.TrueForAll(observations, point => point.ReadDeviation() <= Tolerance); // 모두 허용 편차 0.50wu 이내인 조건
        }
    }
}
