using System; // 조사대의 실제 역할 배치 자료형
using UnityEngine; // 통로·귀환 표지·현지 경계 위치
using UnityEngine.InputSystem; // 실제 통행 및 그림 확인 입력

namespace ProjectG // 프로젝트 G 스토리 실행 영역
{
    [DefaultExecutionOrder(50)] // 비행 위치 갱신 뒤 통행 근거 확인
    public sealed class FlightStoryChapterFourEntry : MonoBehaviour // 첫 이세계 진입과 네리사의 중립 협의
    {
        private const string CrossingScene = "C04-S01"; // 최초 안정화 통로를 사용하는 원문 장면
        private const string ContactScene = "C04-S02"; // 바깥 물길에서 조건을 협의하는 원문 장면
        private const float PilotRadius = .65f; // 안전 경계에서 검사할 실제 비행체 반경
        private const float MemberRadius = .3f; // 시험용 인원 표식의 물리 이동 반경
        private const float ConfirmDistanceSquared = 16f; // 실제 현장 지점의 확인 거리 제곱

        [Serializable] // 원문 신원의 개별 출발·도착 위치 저장
        public sealed class Traveler // 순서가 있는 첫 조사대의 물리 표식
        {
            public FlightStoryRosterMember member; // 퇴로와 도착을 확인할 명단 신원
            public Transform start; // 인간 쪽의 출발 위치
            public Transform end; // 반대쪽 안전 대기 구역의 개별 위치
        }

        [SerializeField] private GameObject crossingMarks; // 진입과 양쪽 확인의 장면별 안내
        [SerializeField] private GameObject contactMarks; // 바깥 물길의 중립 협의 현장
        [SerializeField] private Transform permit; // 베라에게서 현재 통행 허가를 받는 위치
        [SerializeField] private Transform returnMarker; // 녹스가 확인한 귀환 표지의 실제 위치
        [SerializeField] private Transform stabilityMark; // 운용 지점의 현재 안정 확인 표시
        [SerializeField] private Transform vera; // 인간 측에 남는 베라의 물리 표식
        [SerializeField] private Transform veraStation; // 움직이지 않는 인간 측 운용 자리
        [SerializeField] private BoxCollider passageBlocker; // 확인 전 통로 본체의 실제 충돌
        [SerializeField] private BoxCollider passageVolume; // 승인된 왕복 통로의 지리적 한계
        [SerializeField] private BoxCollider[] crossingPoints; // 입구·안쪽·출구의 순서 검증 부피
        [SerializeField] private BoxCollider arrivalVolume; // 반대쪽 안전 대기 구역의 실제 부피
        [SerializeField] private FlightStoryArrivalGate partyArrival; // 올바른 신원의 실제 안전 도착 확인
        [SerializeField] private Traveler[] travelers; // 베라를 제외한 여섯 명의 개별 이동 경로
        [SerializeField] private Transform reception; // 양측 인원과 녹스의 귀환 위치 확인
        [SerializeField] private Transform resumeOutside; // 저장 재개 시 확인된 바깥 대기 위치
        [SerializeField] private BoxCollider outsideCourse; // 현지와 협의하는 안전한 바깥 물길 부피
        [SerializeField] private Collider[] restrictedAreas; // 중앙 물길과 둥지의 실제 경계
        [SerializeField] private Transform nerissa; // 중립인 네리사의 승인 위치
        [SerializeField] private GameObject pictures; // 짧은 공용어 접촉 뒤 확인하는 그림 묶음
        [SerializeField] private Transform[] picturePoints; // 경로·시각·정지 신호의 독립 그림 위치
        [SerializeField] private FlightStoryEvidenceSignal[] entryFacts; // 첫 진입과 양쪽 확인의 원문 근거
        [SerializeField] private FlightStoryEvidenceSignal[] contactFacts; // 네리사의 통행 조건과 승인 근거

        private Transform pilot; // 현재 실제 조작 중인 비행체
        private FirstFlightController flight; // 대기 바위 앞에서 실제 비행 정지 확인
        private string runId; // 현장 확인이 귀속되는 현재 시도 ID
        private string sceneId; // 원문의 현재 장면
        private int crossingStep; // 승인 통로의 다음 실제 경유 지점
        private int studied; // 조건을 직접 확인한 그림 수
        private int readback; // 같은 뜻으로 되읽은 그림 수
        private bool permitReviewed; // 현재 인간 측 허가 확인
        private bool returnReviewed; // 현재 왕복 귀환 표지 확인
        private bool positionAcknowledged; // 반대쪽 대기 지점과 인간 측 남은 인원 확인
        private bool metNerissa; // 경계 밖의 짧은 공용어 교환
        private bool agreed; // 되읽은 세 조건의 현재 승인

        internal string CurrentTask { get; private set; } // 공용 HUD가 표시할 실제 현장 목표

        public void Configure(GameObject crossing, GameObject contact, Transform permissionPoint, Transform returnPoint, Transform stable, Transform operatorMark, Transform station, // 인간 측 허가와 왕복 표지 배치
            BoxCollider barrier, BoxCollider corridor, BoxCollider[] waypoints, BoxCollider arrival, FlightStoryArrivalGate gate, Traveler[] party, Transform receipt, // 물리 통로와 여섯 인원의 대기 지점
            Transform resume, BoxCollider outside, Collider[] forbidden, Transform guide, GameObject boards, Transform[] boardPoints, // 유리수로 경계와 현지 통행 근거
            FlightStoryEvidenceSignal[] entrySignals, FlightStoryEvidenceSignal[] contactSignals) // 두 실제 장면의 원문 조건
        {
            crossingMarks = crossing; // 첫 진입 현장의 장면별 안내
            contactMarks = contact; // 바깥 물길에서만 보이는 협의 표지
            permit = permissionPoint; // 허가를 받을 인간 쪽 위치
            returnMarker = returnPoint; // 녹스가 확인한 실제 귀환 표지
            stabilityMark = stable; // 현재 통로 안정의 운용 확인
            vera = operatorMark; // 인간 측에 남는 베라
            veraStation = station; // 베라의 고정된 운용 위치
            passageBlocker = barrier; // 허가 여부를 따르는 실제 통과 차단
            passageVolume = corridor; // 벗어나면 현재 통과를 인정하지 않는 부피
            crossingPoints = waypoints; // 입구부터 실제 반대편까지의 순서
            arrivalVolume = arrival; // 반대편의 안전 대기 부피
            partyArrival = gate; // 확인된 각 인원이 보고할 도착 지점
            travelers = party; // 원문에 고정된 여섯 역할
            reception = receipt; // 양측 위치를 확인하는 반대편 수신 지점
            resumeOutside = resume; // 두 번째 장면에서 재개할 위치
            outsideCourse = outside; // 허용된 바깥 물길과 안전 확인 위치
            restrictedAreas = forbidden; // 당시 허용하지 않은 둥지와 중앙 수로
            nerissa = guide; // 적 배치와 분리된 현지 협의 인물
            pictures = boards; // 그림을 보여 주는 실제 현장 표지 묶음
            picturePoints = boardPoints; // 세 조건을 보여 주고 되읽는 실제 그림
            entryFacts = entrySignals; // 첫 통과를 저장할 장면 근거
            contactFacts = contactSignals; // 제한된 왕복 합의의 장면 근거
        }

        private void Update() // 현재 안전 장면의 위치와 입력 확인
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 지금 실행 중인 스토리 임무
            if (director == null || director.Stage?.id != "M-4-1" || !director.CanDriveFieldObjectives || Time.timeScale <= 0f) // 다른 임무와 저장·대화 중 확인 정지
            {
                return; // 현재 비전투 시도 외 근거 발행 차단
            }
            if (sceneId != director.Attempt.CurrentSceneId || runId != director.Attempt.RunId) // 실제 안전 장면이나 시도의 전환
            {
                Enter(director); // 현재 장면의 표지와 인원 상태 반영
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 현장에 도착한 조종사의 실제 확인 입력
            if (sceneId == CrossingScene) // 위험 전투가 없는 첫 안정화 통과
            {
                AdvanceEntry(director, pressed, Time.deltaTime); // 진입 허가·왕복 표지·실제 통과·양쪽 도착
            }
            else if (sceneId == ContactScene) // 유리수로 경계 밖의 중립 협력
            {
                AdvanceTalk(pressed); // 공용어·그림·되읽기·당일 승인 확인
            }
        }

        private void Enter(FlightStoryDirector director) // 안전 장면의 실제 재개 위치와 현장 표시
        {
            bool newRun = runId != director.Attempt.RunId; // 같은 장면의 저장 재개와 연속 진행 구분
            runId = director.Attempt.RunId; // 이번 근거를 받을 시도 식별자
            sceneId = director.Attempt.CurrentSceneId; // 새로 활성화된 원문 장면
            pilot = FindFirstObjectByType<FlightPilotVitals>()?.transform; // 같은 선택 조종사의 실제 비행체
            flight = pilot == null ? null : pilot.GetComponent<FirstFlightController>(); // 현재 비행 입력과 자세 연결
            bool crossing = sceneId == CrossingScene; // 실제 통과 전과 뒤의 구분
            crossingMarks.SetActive(crossing); // 통로 뒤에 남길 안전 안내 구분
            contactMarks.SetActive(!crossing); // 바깥 물길 장면에서만 협의 표지 표시
            passageBlocker.enabled = crossing; // 첫 실제 허가 전에는 닫힌 입구
            pictures.SetActive(false); // 공용어 접촉까지 그림을 돌려놓지 않은 상태
            crossingStep = 0; // 이번 시도의 첫 통로 경유 지점
            studied = readback = 0; // 이번 장면의 그림 학습과 되읽기 초기화
            permitReviewed = returnReviewed = positionAcknowledged = false; // 이전 시도의 통행 확인 초기화
            metNerissa = agreed = false; // 이전 협의의 확인을 가져오지 않는 초기 상태
            if (newRun) // 새 출격 또는 확정 체크포인트의 안전 재개
            {
                foreach (Traveler traveler in travelers) // 실제 장면에 대응하는 여섯 역할 위치
                {
                    traveler.member.transform.position = (crossing ? traveler.start : traveler.end).position; // 이미 저장된 통과만 반대편 위치로 복원
                }
                if (!crossing && flight != null && !Physics.CheckSphere(resumeOutside.position, PilotRadius, 1 << 8, QueryTriggerInteraction.Ignore)) // 장애물 없는 실제 바깥 대기 위치 재개
                {
                    flight.ResetFlightPose(resumeOutside.position, resumeOutside.rotation); // 캐릭터 전환 없이 안전 체크포인트로 복귀
                }
            }
        }

        private void AdvanceEntry(FlightStoryDirector director, bool pressed, float seconds) // 허가와 실제 통로 및 양쪽 인원 위치 확인
        {
            bool stable = MarkAvailable(permit) && MarkAvailable(stabilityMark) && MarkAvailable(returnMarker) && VeraAtStation(); // 인력과 표지가 모두 남아 있는 안정 통과 조건
            if (pressed && stable && !permitReviewed && At(permit)) // 베라가 보내는 실제 진입 승인
            {
                permitReviewed = true; // 현장에서 확인한 현재 진입 허가
            }
            else if (pressed && stable && permitReviewed && !returnReviewed && At(returnMarker)) // 먼저 통행 허가를 받은 뒤 귀환 경로 대조
            {
                returnReviewed = true; // 녹스의 현장 표지와 루미의 왕복 경로 확인
            }
            bool permitted = stable && permitReviewed && returnReviewed; // 최신 허가·귀환 표시로 통과할 수 있는 상태
            bool passed = crossingStep == crossingPoints.Length; // 실제 입구·안쪽·출구를 모두 통과한 결과
            bool inPassage = PilotIn(passageVolume); // 통과가 보류됐을 때 돌아나올 수 있는 실제 위치
            passageBlocker.enabled = !permitted && !passed && !(inPassage && crossingStep > 0); // 불안정 상태에서 진행 차단과 현재 인원의 귀환 공간 보존
            entryFacts[0].SetPresent(runId, permitted); // 현재 귀환 표지와 왕복 경로 확인 결과
            if (!permitted) // 허가·안정·녹스의 표지 중 하나라도 미확인
            {
                positionAcknowledged = false; // 이전 양쪽 수신을 현재 결과로 쓰지 않는 확인
                entryFacts[1].SetPresent(runId, false); // 통과 완료 요청을 안전하게 보류
                entryFacts[2].SetPresent(runId, false); // 양쪽 인원 수신 확인을 안전하게 보류
                if (!stable && !passed) // 통과 중 현재 허가의 바탕인 안정·신호 상실
                {
                    permitReviewed = returnReviewed = false; // 조건이 복구되면 사람과 귀환 표지 재확인
                    if (!inPassage) // 통로 밖의 안전한 위치로 복귀
                    {
                        crossingStep = 0; // 승인 구간의 입구부터 다시 확인
                    }
                }
                CurrentTask = !stable ? "안전 위치에서 통로 안정·허가·귀환 신호 재확인 대기" : (permitReviewed ? returnMarker.name : permit.name) + " · F 확인"; // 실제 대기 이유 또는 필요한 현장 작업
                return; // 유효한 통행 조건이 없는 동안 신규 통과 금지
            }
            if (!passed) // 실제 순서대로 통과 중인 조종사
            {
                if (!inPassage) // 승인 통로 밖으로 벗어난 위치
                {
                    crossingStep = 0; // 통로로 들어온 순서부터 재확인
                }
                else if (PilotIn(crossingPoints[crossingStep])) // 현재 순서의 실제 입구·내부·출구 통과
                {
                    crossingStep++; // 교신만으로 건너뛸 수 없는 다음 물리 경험
                }
                CurrentTask = crossingStep < crossingPoints.Length ? crossingPoints[crossingStep].name : "안전 대기 지점에서 조사대 여섯 명 확인"; // 현재 통로 지점 또는 도착 대기
                return; // 조종사의 순서 통과 이후에만 나머지 인원 이동
            }
            bool arrived = AdvanceParty(director, seconds); // 명단의 여섯 인원과 실제 안전 위치의 교집합
            bool bothSides = arrived && PilotIn(arrivalVolume) && VeraAtStation(); // 사람과 조종사의 안전 도착 및 인간 쪽 운영 인력 위치
            if (!bothSides) // 한쪽 인원 위치가 현재 확인되지 않은 상태
            {
                positionAcknowledged = false; // 이전 양측 확인의 현장 유효성 종료
            }
            else if (pressed && At(reception)) // 녹스의 귀환 지점과 양쪽 인원을 확인하는 실제 도착
            {
                positionAcknowledged = true; // 현재 유효한 양쪽 연락의 수신 확인
            }
            entryFacts[1].SetPresent(runId, arrived); // 실제 명단 도착을 단순 방문과 구분하는 근거
            entryFacts[2].SetPresent(runId, positionAcknowledged); // 베라와 반대쪽 인원의 위치를 확인한 근거
            CurrentTask = !arrived ? "안전 대기 지점에서 조사대 여섯 명 확인" : positionAcknowledged ? null : reception.name + " · F 확인"; // 실제 도착과 되받은 연락의 다음 작업
        }

        private bool AdvanceParty(FlightStoryDirector director, float seconds) // 원문의 여섯 인원을 실제 안전 대기 위치로 이동
        {
            bool allInVolume = travelers.Length == 6; // 원문과 일치하는 여섯 신원의 물리 도착
            foreach (Traveler traveler in travelers) // 명단에 연결한 각각의 조사대 역할
            {
                Transform body = traveler.member.transform; // 현재 역할 표식의 실제 위치
                bool departed = traveler.member.ReportDeparture(director, runId); // 같은 시도의 실제 출발 확인
                Vector3 destination = Vector3.MoveTowards(body.position, traveler.end.position, 4f * seconds); // 승인 통로를 지나는 개별 물리 이동
                Vector3 movement = destination - body.position; // 실제로 이동할 이번 프레임의 거리와 방향
                if (departed && movement.sqrMagnitude > 0f && !Physics.SphereCast(body.position, MemberRadius, movement.normalized, out _, movement.magnitude, 1 << 8, QueryTriggerInteraction.Ignore)) // 지형을 가로지르지 않는 현재 이동 허용
                {
                    body.position = destination; // 물리 안전을 확인한 다음 역할 위치
                }
                bool inside = departed && (body.position - traveler.end.position).sqrMagnitude <= .04f // 안전 부피 안의 지정 대기 위치 도착
                    && FlightStorySpatial.ContainsSphere(arrivalVolume, body.position, MemberRadius); // 실제 인원 전신의 안전 경계 확인
                allInVolume &= inside && partyArrival.TryArrive(traveler.member); // 확인된 개별 도착만 이번 명단에 기록
            }
            return allInVolume && director.Manifest?.AllArrived == true; // 실제 현장과 명단이 모두 확인된 전원 도착
        }

        private void AdvanceTalk(bool pressed) // 경계 밖에서 그림과 실제 되읽기로 통행 조건 협의
        {
            bool forbidden = pilot == null || Array.Exists(restrictedAreas, area => FlightStorySpatial.OverlapsSphere(area, pilot.position, PilotRadius)); // 중앙 수로 또는 둥지의 현재 침범 여부
            if (forbidden || !PilotIn(outsideCourse)) // 허가를 대조할 수 없는 경계 안쪽 또는 다른 위치
            {
                if (forbidden || agreed) // 경계 침범 또는 승인 이후의 안전 위치 상실
                {
                    readback = 0; // 경계 밖에서 다시 제시해야 할 세 가지 조건
                    agreed = false; // 벗어나기 전의 제한된 승인 철회
                    contactFacts[3].SetPresent(runId, false); // 현재 안전 조건 없는 완료 차단
                }
                CurrentTask = "중앙 수로·둥지 밖의 바깥 물길에서 대기"; // 네리사가 정한 실제 안전 위치
                return; // 허용된 구역 외부의 대화 및 승인 보류
            }
            if (!metNerissa && pressed && At(nerissa) && MarkAvailable(nerissa)) // 경계 밖에서만 하는 짧은 공용어 접촉
            {
                metNerissa = true; // 네리사가 일행에게 그림을 보여 주는 상태
                pictures.SetActive(true); // 제한된 공용어 뒤 실제 그림 자료 표시
            }
            else if (metNerissa && pressed) // 실제 그림 확인 또는 같은 뜻의 되읽기
            {
                ConfirmCondition(); // 현재 순서와 실제 그림 위치 대조
            }
            if (agreed && (!MarkAvailable(nerissa) || !Array.TrueForAll(picturePoints, MarkAvailable))) // 현지 응답이나 되읽은 그림을 다시 확인할 수 없는 상태
            {
                readback = 0; // 협의 자료가 복구된 뒤 실제 세 조건 재확인
                agreed = false; // 현재 유효하지 않은 중립 승인 철회
                contactFacts[3].SetPresent(runId, false); // 현지 응답 없는 완료 금지
            }
            SetTalkTask(); // 다음 그림 또는 현지 승인 확인 안내
        }

        private void ConfirmCondition() // 현지 그림의 뜻과 되읽기 순서 확인
        {
            if (studied < picturePoints.Length) // 먼저 각 그림의 실제 의미 확인
            {
                if (At(picturePoints[studied]) && PictureReady(studied) && contactFacts[studied].SetPresent(runId, true)) // 실제 바깥길·시각·대기와 정지 조건
                {
                    studied++; // 뜻을 확인한 다음 그림 순서
                }
                return; // 확인하지 않은 그림이 남으면 되읽기 보류
            }
            if (readback < picturePoints.Length) // 같은 세 그림으로 경로·시각·신호를 되읽는 중
            {
                int selected = ClosestPicture(); // 조종사가 실제로 가리킨 가장 가까운 그림
                if (selected >= 0 && PictureReady(selected)) // 제작 그림에 접근한 현재 입력
                {
                    readback = selected == readback ? readback + 1 : 0; // 같은 뜻과 순서만 인정하는 안전 대기
                }
            }
            else if (!agreed && At(nerissa) && MarkAvailable(nerissa)) // 모든 조건을 되읽고 네리사에게 돌아온 응답
            {
                agreed = contactFacts[3].SetPresent(runId, true); // 이 바깥길과 정한 때에만 해당하는 중립 승인
            }
        }

        private bool PictureReady(int index) // 표시 중인 그림과 정지 지점의 실제 상태
        {
            return MarkAvailable(picturePoints[index]) && (index != 2 || flight == null || flight.VisualVelocity.sqrMagnitude <= 1f); // 세 번째 대기 바위에 도착해 실제 속도를 낮추는 조건
        }

        private int ClosestPicture() // 거리 안에서 실제 선택한 가장 가까운 그림
        {
            int nearest = -1; // 확인 거리에 그림이 없는 상태
            float distance = ConfirmDistanceSquared; // 현재 허용하는 최대 그림 거리
            for (int index = 0; index < picturePoints.Length; index++) // 세 실제 물리 그림 위치 대조
            {
                float candidate = (pilot.position - picturePoints[index].position).sqrMagnitude; // 해당 그림까지의 실제 거리
                if (candidate <= distance) // 확인 거리 안의 더 가까운 그림
                {
                    distance = candidate; // 다음 그림과 비교할 물리 거리
                    nearest = index; // 조작자가 실제로 가리킨 그림
                }
            }
            return nearest; // 현재 되읽기에 사용한 그림 결과
        }

        private void SetTalkTask() // 네리사의 현재 협의 단계 안내
        {
            if (!metNerissa) // 현지 공용어 접촉을 시작하기 전
            {
                CurrentTask = nerissa.name + "와 짧은 공용어로 접촉 · F 확인"; // 바깥 물길의 실제 첫 접촉 위치
            }
            else if (studied < picturePoints.Length) // 현지 그림의 뜻을 읽는 단계
            {
                CurrentTask = picturePoints[studied].name + (studied == 2 ? " · 정지 후 F 확인" : " · F 확인"); // 지점과 실제 멈춤 조건 안내
            }
            else if (readback < picturePoints.Length) // 같은 의미의 그림을 다시 제시하는 단계
            {
                CurrentTask = "그림 되읽기 · " + picturePoints[readback].name + (readback == 2 ? " · 정지 후 F 확인" : " · F 확인"); // 되읽을 다음 실제 근거와 정지 안내
            }
            else // 경로·시각·정지 신호의 현지 확인 단계
            {
                CurrentTask = agreed ? null : nerissa.name + "의 당일 왕복 조건 승인 · F 확인"; // 현재 한정된 허가의 응답 확인
            }
        }

        private bool VeraAtStation() => MarkAvailable(vera) && (vera.position - veraStation.position).sqrMagnitude <= 1f; // 베라가 실제 인간 측 운용 지점에 남은 상태
        private bool PilotIn(Collider volume) => pilot != null && FlightStorySpatial.ContainsSphere(volume, pilot.position, PilotRadius); // 조종사 전체 반경의 지정 공간 진입
        private bool At(Transform point) => pilot != null && (pilot.position - point.position).sqrMagnitude <= ConfirmDistanceSquared; // 실제 확인 지점에 접근한 조종사
        private static bool MarkAvailable(Transform point) => point != null && point.gameObject.activeInHierarchy; // 현재 실제로 확인할 수 있는 현장 표지
    }
}
