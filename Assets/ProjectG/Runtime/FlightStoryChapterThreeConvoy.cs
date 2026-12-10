using System; // 보급 호위 배치의 직렬화
using UnityEngine; // 현장 위치와 선박 이동
using UnityEngine.InputSystem; // 교신과 의료 인계 입력

namespace ProjectG // 프로젝트 G 스토리 영역
{
    public sealed class FlightStoryChapterThreeConvoy : MonoBehaviour // 제3장 비상 보급과 귀환 호위
    {
        [Serializable] // 안전 장면의 위치별 확인 배치
        public sealed class BriefingRoute // 현장 표지와 원문 장면의 연결
        {
            public GameObject markers; // 장면에 맞는 현장 표시
            public FlightStoryChapterTwoEntry.Checkpoint[] points; // 위치별 사전 조사와 협의
        }

        [Serializable] // 의료 명단의 두 승선 대상
        public sealed class Passenger // 승선과 실제 귀환으로 확인할 대상
        {
            public FlightStoryRosterMember member; // 환자와 보호자의 독립 신원
            public Transform berth; // 구조선 안의 지정 위치
        }

        private enum Leg // 보급과 구조 출격의 순차 단계
        {
            Approach, Unload, RestoreOutput, Board, Return, Handoff // 보호·출력·승선·귀환의 승인 경계
        }

        [SerializeField] private BriefingRoute[] briefing; // C03-S01~S03의 안전 작업
        [SerializeField] private GameObject fieldMarkers; // C03-S04에만 표시하는 보급 호위 현장
        [SerializeField] private FlightStoryProtectedBody supply, rescue; // 서로 다른 내구를 가진 두 선박
        [SerializeField] private Transform[] route; // 북쪽 80wu 왕복 경로의 네 꼭짓점
        [SerializeField] private Transform launch, north, unload, transfer, board, handoff, supplyParking; // 실제 위치의 신호와 인계
        [SerializeField] private Transform[] neutralSchool, neutralExit; // 지정 위협과 분리된 비공격 무리의 이탈
        [SerializeField] private Passenger[] passengers; // 승인한 환자와 보호자
        [SerializeField] private FlightStoryArrivalGate arrival; // 공동 접안장의 실제 인계 범위
        [SerializeField] private FlightStoryEvidenceSignal[] waveReady, facts; // 유한 접근 신호와 다섯 현장 근거
        [SerializeField, Min(.01f)] private float coreLoad = .5f; // 시험 동력 설비의 초당 소비량

        private Transform pilot; // 현재 출격 조종사의 실제 위치
        private string runId, sceneId; // 현재 근거와 장면의 식별자
        private int step, routeIndex = 1, nextWave; // 조사 위치와 선박 항로의 단계
        private bool northApproved, unloading, supplied, boarding, handoffConfirmed, sealedFuel; // 서로 독립적인 현장 승인
        private float measuredRate, unloadSeconds, outputSeconds; // 소비 측정과 연속 작업 시계
        private double reserve; // 관리실 출력 확인 구간의 실제 연료 잔량
        private float sampleReserve = CalibrationStart, sampleTime; // 실제 프레임의 보정용 탱크 상태와 경과 시간
        private Leg leg; // 현재 실제 호위 단계
        private const float ShipSpeed = 4f; // 시트의 보급선과 구조선 이동 속도
        private const float SafetyRadius = 8f; // 선체 전방과 하역장의 위협 확인 반경
        private const float CalibrationStart = 2f; // 격리된 보정 탱크의 시작량
        private const float CalibrationSeconds = 1f; // 실제 소비를 읽는 표본 간격

        internal string CurrentTask { get; private set; } // 스토리 HUD의 현재 보급 목표
        internal bool RescueProtectionActive => leg == Leg.Board || leg == Leg.Return || leg == Leg.Handoff; // 실제 진입 이후부터 적용하는 구조선 보호
        internal bool ThreatsCleared => leg != Leg.Approach; // 보급선 접안과 모든 유한 접근 종료
        internal float MeasuredRate => measuredRate; // 설비의 실제 소비 표본
        internal float UnloadSeconds => unloadSeconds; // 안전하게 진행한 실제 하역 시간
        internal float OutputSeconds => outputSeconds; // 관리실이 확인한 연속 유지 출력 시간
        internal float AllocatedReserve { get; private set; } // 출발 전에 측정 소비량으로 정한 봉인 연료
        internal float DeliveredReserve { get; private set; } // 섬에 전달한 유지량과 안전 여유분의 합

        public void Configure(BriefingRoute[] preparation, GameObject field, FlightStoryProtectedBody supplyShip, FlightStoryProtectedBody rescueShip, Transform[] sailing, Transform[] controls, Transform[] school, Transform[] exits, Passenger[] roster, FlightStoryArrivalGate destination, FlightStoryEvidenceSignal[] waves, FlightStoryEvidenceSignal[] objectives) // 시트의 사전 확인·두 선박·명단 배치 연결
        {
            briefing = preparation; // 조사와 약속의 안전 확인 위치
            fieldMarkers = field; // 출격 동안의 호위 작업 표지
            supply = supplyShip; // 봉인된 섬 연료를 운송하는 선박
            rescue = rescueShip; // 승인 명단으로 환자를 구조하는 선박
            route = sailing; // 북쪽 접안로의 지정 우회 경로
            launch = controls[0]; // 교전의 출발 허가 지점
            north = controls[1]; // 기존 접안대 대신 쓰는 북쪽 진입 표지
            unload = controls[2]; // 안전 접안 뒤 실제 하역 시작
            transfer = controls[3]; // 관리실의 독립 연료 인수 확인
            board = controls[4]; // 연료 공급이 안정된 뒤 승선 확인
            handoff = controls[5]; // 귀환 후 인원·화물 인계 확인
            supplyParking = controls[6]; // 구조선에 접안 공간을 내줄 보급선 대기 위치
            neutralSchool = school; // 위협으로 분류하지 않는 비공격 무리
            neutralExit = exits; // 선박과 떨어진 이탈 위치
            passengers = roster; // 사용자가 승인한 시험 명단
            arrival = destination; // 실제 사람 인수 위치와 목적지 ID
            waveReady = waves; // 최대 두 마리씩 세 차례의 웨이브
            facts = objectives; // 보호·하역·출력·승선·귀환 근거
        }

        private void Update() // 실제 출격의 안전 작업과 보급선 운항
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 스토리 출격 실행기
            if (director == null || !director.CanDriveFieldObjectives || director.Stage.id != "ST-3-1" || Time.timeScale <= 0f) // 다른 출격과 저장·일시 정지 제외
            {
                return; // 실제 운항과 측정 시간 정지
            }
            if (runId != director.Attempt.RunId) // 이번 출격의 실제 조종사 조회
            {
                runId = director.Attempt.RunId; // 이전 출격과 구분하는 현장 증거
                pilot = FindFirstObjectByType<FlightPilotVitals>()?.transform; // 현장 신호를 보낼 조종사의 위치
            }
            string current = director.Attempt.CurrentSceneId; // 현재 진행 중인 원문 장면
            if (sceneId != current) // 안전 체크포인트와 전투 장면 전환
            {
                sceneId = current; // 실제 장면 식별자 갱신
                step = 0; // 현재 장면의 첫 확인 항목
                for (int index = 0; index < briefing.Length; index++) // 해당 장면의 표지로 교체
                {
                    briefing[index].markers.SetActive(sceneId == $"C03-S0{index + 1}"); // 다른 장면의 표지 숨김
                }
                fieldMarkers.SetActive(sceneId == "C03-S04"); // 호위 전투에서만 선박과 현장 표시
                if ((sceneId == "C03-S03" || sceneId == "C03-S04") && measuredRate <= 0f) // 이전 안전 단계 완료 기록에서 시작한 경우
                {
                    measuredRate = (CalibrationStart - Consume(CalibrationStart, CalibrationSeconds)) / CalibrationSeconds; // 안전 저장에서 같은 고정 부하의 표본 재현
                }
                if (sceneId == "C03-S04" && !sealedFuel && Array.Exists(FlightProgress.Current.StoryProgress.SceneEvents, value => value == "EV_C03_S03_COMPLETE")) // 봉인 완료 기록에서 실제 보급 출격을 재개
                {
                    AssignFuel(); // 같은 보정 부하와 운항 창으로 확정한 배정량 복구
                    sealedFuel = true; // 영구 저장한 출발 계획의 봉인 상태 복원
                }
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 실제 현장 확인 키
            if (sceneId != "C03-S04") // 군수 협의와 보급 계산의 안전 장면
            {
                int index = sceneId[sceneId.Length - 1] - '1'; // 해당 시트의 안전 장면 번호
                if (index == 1 && step >= 1 && measuredRate <= 0f) // 계측기 보정 확인 뒤 실제 소비량 측정 시작
                {
                    MeasureConsumption(Time.deltaTime); // 격리 탱크에서 일정 시간 진행한 실제 소비
                }
                AdvanceBriefing(briefing[index], index, pressed); // 보호 전투가 없는 조사 과정
                return; // 실제 호위 전의 무기·웨이브 차단
            }
            AdvanceConvoy(director, pressed, Time.deltaTime); // 실제 항로와 하역·출력·귀환
        }

        private void AdvanceBriefing(BriefingRoute plan, int scene, bool pressed) // 사전 조사와 실측 유지량 승인
        {
            if (scene == 1 && step == 2 && measuredRate <= 0f) // 장치의 1초 소비 표본이 아직 끝나지 않은 상태
            {
                CurrentTask = "보정 계측기로 소비량 측정 중"; // 계산표 제출 전 실제 측정 안내
                return; // 같은 장비의 관측이 끝날 때까지 위치에서 대기
            }
            if (step < plan.points.Length && pressed && At(plan.points[step].focus)) // 실제 위치 범위의 확인 입력
            {
                if (scene == 2 && step == 0) // 의무팀 배분보다 먼저 섬에 남길 실제 연료 확인
                {
                    AssignFuel(); // 실측 소비량과 안전 여유분의 출발 전 배정
                }
                if (scene == 2 && step == 1) // 관리실 표식으로 해당 연료를 구분한 지점
                {
                    if (AllocatedReserve <= 0f) // 소비 계산을 확인하지 않고 봉인하려는 상태
                    {
                        return; // 실제 배정량이 없는 봉인 차단
                    }
                    sealedFuel = true; // 실제로 분리 배정한 유지 연료의 봉인
                }
                if (plan.points[step].evidence.SetPresent(runId, true)) // 현재 시험 시도의 진행 근거
                {
                    step++; // 다음 조사·운항 준비 위치
                }
            }
            CurrentTask = step < plan.points.Length ? plan.points[step].focus.name + " · F 확인" : null; // 현장 안내 또는 F8 승인
        }

        private void AssignFuel() // 측정 소비량을 이용한 출발 전 유지 연료 계산
        {
            float deliveryWindow = 80f / ShipSpeed + 12f; // 시험 항로 운항과 하역을 합한 공급 창
            float maintenance = measuredRate * deliveryWindow; // 기준 공급 창 동안 유지할 연료
            float margin = maintenance * .5f; // 원문의 반나절 지연을 시험 공급 창의 절반으로 환산
            AllocatedReserve = maintenance + margin; // 구조선과 분리해 보급선에 봉인할 양
        }

        private void MeasureConsumption(float seconds) // 일정한 시험 부하의 사용량을 실제 시간으로 대조
        {
            float sample = Mathf.Min(seconds, CalibrationSeconds - sampleTime); // 보정 탱크에서 쓸 남은 측정 시간
            sampleReserve = Consume(sampleReserve, sample); // 단계마다 실제로 줄어든 보정 탱크 잔량
            sampleTime += sample; // 보정 과정에서 경과한 실제 출격 시간
            if (sampleTime >= CalibrationSeconds) // 전체 표본을 얻은 보정 종료
            {
                measuredRate = (CalibrationStart - sampleReserve) / sampleTime; // 보정 시작과 끝의 차감량 기반 초당 소비량
            }
        }

        private float Consume(float available, float seconds) // 시험 설비가 실제 요구한 연료 소모
        {
            return Mathf.Max(0f, available - coreLoad * seconds); // 음수가 될 수 없는 연료 예산
        }

        private void AdvanceConvoy(FlightStoryDirector director, bool pressed, float seconds) // 보급·구조의 독립 승인과 실제 진행
        {
            if (supplied && leg == Leg.RestoreOutput && seconds > 0f) // 관리실이 승인할 연속 출력 확인 구간
            {
                SupplyPower(seconds); // 높은 프레임률에서도 실제 출력과 연료 차감의 동시 반영
            }
            switch (leg) // 각 현장 조건의 실제 승인 순서
            {
                case Leg.Approach: // 고정된 북쪽 접안 항로
                    AdvanceApproach(director, pressed, seconds); // 유한 배치와 실제 선박 이동
                    break; // 보급선 접근 처리 종료
                case Leg.Unload: // 안전 접안 뒤 하역 시간
                    AdvanceUnload(director, pressed, seconds); // 12초 작업과 관리실 인수 준비
                    break; // 하역 처리 종료
                case Leg.RestoreOutput: // 실연료 공급과 연속 출력 복구
                    AdvanceOutput(pressed); // 관리실 인수 뒤에만 구조선 배치 허가
                    break; // 출력 확인 처리 종료
                case Leg.Board: // 구조선 접근과 두 승선 신원
                    AdvanceBoarding(director, pressed, seconds); // 실제 배의 접근과 승선 이동
                    break; // 환자와 보호자의 승선 처리 종료
                case Leg.Return: // 80wu를 되돌아가는 구조선
                    AdvanceReturn(director, seconds); // 같은 허가 항로의 실제 귀환
                    break; // 실제 귀환 처리 종료
                case Leg.Handoff: // 공동 접안장에서 실제 인계
                    AdvanceHandoff(director, pressed); // 전원 도착과 최종 성공 기록
                    break; // 인계 처리 종료
            }
        }

        private void SupplyPower(float seconds) // 남은 유지 연료가 제공하는 실제 초당 출력
        {
            double suppliedOutput = Math.Min(coreLoad, reserve / seconds); // 작은 프레임에서 잔량 차감의 정밀도와 분리한 공급량
            reserve = Math.Max(0d, reserve - suppliedOutput * seconds); // 실제 출력 확인 시간에 공급한 연료 차감
            outputSeconds = suppliedOutput >= coreLoad ? Mathf.Min(10f, outputSeconds + seconds) : 0f; // 기준 대비 1.00 이상의 연속 유지
        }

        private void AdvanceApproach(FlightStoryDirector director, bool pressed, float seconds) // 비공격 무리와 보급선의 독립 이동
        {
            if (nextWave == 0 && sealedFuel && pressed && At(launch) && waveReady[0].SetPresent(runId, true)) // 유지 연료 봉인과 승선 준비 뒤 실제 교신
            {
                nextWave = 1; // 실제 첫 공격 개체의 유한 배치
            }
            if (!director.Attempt.CombatStarted) // 교신 이후 첫 교전이나 참여 저장 대기
            {
                CurrentTask = nextWave == 0 ? launch.name + " · F 확인" : "호위 교전 시작 대기"; // 최초 교신 여부에 따른 작업 안내
                return; // 참여 저장 전 선박의 이동 차단
            }
            bool schoolClear = true; // 선체와 다른 경로로 모두 이탈한 상태
            for (int index = 0; index < neutralSchool.Length; index++) // 실제 비공격 무리의 별도 이탈
            {
                schoolClear &= Move(neutralSchool[index], neutralExit[index].position, 3f * seconds, .4f); // 공격 없이 저고도 경로로 빠지는 실제 개체
            }
            if (routeIndex == 2 && !northApproved && pressed && At(north)) // 첫 40wu에서 북쪽 접안로 확인
            {
                northApproved = true; // 기울어진 기존 접안대를 피하는 운항 승인
            }
            if ((nextWave == 1 && routeIndex >= 2 && northApproved) || (nextWave == 2 && routeIndex == route.Length)) // 지정 도달 위치에 따른 후속 유한 배치
            {
                if (director.CanReleaseNextWave(waveReady[nextWave - 1].FactId, waveReady[nextWave].FactId, 2) && waveReady[nextWave].SetPresent(runId, true)) // 실제 경과 시간과 살아 있는 개체 상한 확인
                {
                    nextWave++; // 현재 시도의 다음 승인 가능한 배치
                }
            }
            if (routeIndex < route.Length && (routeIndex != 2 || northApproved && nextWave >= 2)) // 북쪽 우회 필요 시 두 번째 배치 시작까지 대기
            {
                if (MoveShip(director, supply, route[routeIndex].position, seconds)) // 실제 접근로와 지형이 안전한 동안 이동
                {
                    routeIndex++; // 지정 꼭짓점에 도착한 뒤 다음 구간
                }
            }
            CurrentTask = routeIndex == 2 && !northApproved ? north.name + " · F 확인" : "북쪽 접안로의 보급선과 이탈하는 무리 보호"; // 현재 우회 승인 또는 호위 안내
            if (routeIndex == route.Length && schoolClear && director.AreCurrentWavesSafe() && facts[0].SetPresent(runId, true)) // 실제 접안과 공격·비공격 개체 모두 안전 확인
            {
                leg = Leg.Unload; // 승인된 접안 이후 하역 단계
            }
        }

        private void AdvanceUnload(FlightStoryDirector director, bool pressed, float seconds) // 안전 작업 반경의 실제 12초 하역
        {
            if (pressed && At(unload)) // 하역 담당자가 있는 실제 지점
            {
                unloading = true; // 안전 확인 뒤 시작한 하역 작업
            }
            if (unloading && !director.HasThreatNear(supply.transform.position, SafetyRadius, Vector3.zero)) // 실제 접근 위협이 없는 작업 시간
            {
                unloadSeconds = Mathf.Min(12f, unloadSeconds + seconds); // 위협이 남으면 보존하는 누적 하역량
            }
            CurrentTask = unloading ? $"유지 연료 하역 {Mathf.FloorToInt(unloadSeconds)}/12초" : unload.name + " · F 확인"; // 실제 하역 작업 또는 시작 안내
            if (unloadSeconds >= 12f && facts[1].SetPresent(runId, true)) // 지정 선박이 하역을 모두 마친 근거
            {
                leg = Leg.RestoreOutput; // 관리실 연료 인수와 출력 확인 진행
            }
        }

        private void AdvanceOutput(bool pressed) // 필수 유지량 전달과 출력 복구의 연결
        {
            if (!supplied && sealedFuel && pressed && At(transfer) && AllocatedReserve > 0f) // 인수 위치에 도착한 실제 봉인 연료
            {
                DeliveredReserve = AllocatedReserve; // 출발 전에 봉인한 유지량과 안전 여유분의 전체 인수
                reserve = DeliveredReserve; // 설비의 물리 소비에 제공한 유지 탱크
                supplied = true; // 관리실 연료 인수와 실제 공급 개시
            }
            CurrentTask = supplied ? $"출력 유지 확인 {Mathf.FloorToInt(outputSeconds)}/10초" : transfer.name + " · F 확인"; // 실제 공급과 상태 확인 시간
            if (outputSeconds >= 10f && facts[2].SetPresent(runId, true)) // 기준 대비 연속 1.00 이상의 복구 확인
            {
                leg = Leg.Board; // 출력 복구 뒤에만 보호 구조선 진입
            }
        }

        private void AdvanceBoarding(FlightStoryDirector director, bool pressed, float seconds) // 구조선 접근과 승인 시험 명단 승선
        {
            CurrentTask = "구조선 북쪽 접안 대기"; // 연료 인계 이후 실제 구조선 접근 안내
            if (!MoveShip(director, supply, supplyParking.position, seconds)) // 보급선이 구조선의 실제 접안 위치를 먼저 비우는 절차
            {
                return; // 두 선박이 같은 접안 공간을 점유하지 않는 조건
            }
            if (!MoveShip(director, rescue, route[route.Length - 1].position, seconds)) // 외곽 대기점에서 지정 접안점까지 이동
            {
                return; // 접안 전 의료 명단 승선 차단
            }
            if (pressed && At(board)) // 의무팀 위치에서 명단과 동승 확인
            {
                boarding = true; // 환자와 보호자의 실제 승선 허가
            }
            if (!boarding) // 구조선은 도착했으나 승선 확인 전
            {
                CurrentTask = board.name + " · F 확인"; // 의료 대상 인수 확인 경로
                return; // 실제 승선 승인 전 대기
            }
            bool allBoarded = true; // 승인 명단 전원의 탑승 여부
            foreach (Passenger passenger in passengers) // 환자와 보호자의 실제 각자 위치
            {
                Transform member = passenger.member.transform; // 승인 명단의 실제 배치 대상
                bool onboard = member.parent == rescue.transform || Move(member, passenger.berth.position, 2.5f * seconds, .35f); // 지정 승선 위치까지 실제 이동
                if (onboard && member.parent != rescue.transform) // 배에 올라탄 실제 대상
                {
                    member.SetParent(rescue.transform, true); // 귀환 중 구조선과 동행
                    passenger.member.ReportDeparture(director, runId); // 환자와 보호자 개별 출항 확인
                }
                allBoarded &= onboard; // 한 명이라도 미승선이면 출항 대기
            }
            CurrentTask = "환자와 보호자의 실제 승선 확인"; // 남은 명단의 작업 안내
            if (allBoarded && facts[3].SetPresent(runId, true)) // 전원 승선이 완료된 현재 시도
            {
                routeIndex = route.Length - 2; // 이미 도착한 접안점의 이전 역방향 꼭짓점
                leg = Leg.Return; // 같은 80wu 항로의 역방향 호위
            }
        }

        private void AdvanceReturn(FlightStoryDirector director, float seconds) // 새로운 공격 배치 없는 동일 항로 복귀
        {
            CurrentTask = "환자와 보호자가 탑승한 구조선 귀환 엄호"; // 귀환 선박의 실제 보호 작업
            if (MoveShip(director, rescue, route[routeIndex].position, seconds)) // 실제 공동 접안장까지 안전 운항
            {
                routeIndex--; // 역방향 경로의 다음 지점
                if (routeIndex < 0) // 처음 항구에 도착한 실제 경계
                {
                    leg = Leg.Handoff; // 인원과 화물의 최종 인계 허용
                }
            }
        }

        private void AdvanceHandoff(FlightStoryDirector director, bool pressed) // 공동 접안장의 실제 승선 명단 인계
        {
            CurrentTask = handoffConfirmed ? null : handoff.name + " · F 확인"; // 귀환 후 인수 담당자 안내
            if (handoffConfirmed || !pressed || !At(handoff)) // 실제 귀환 장소에서만 인정되는 인계 확인
            {
                return; // 조기 출격 성공 차단
            }
            Collider volume = arrival.GetComponent<Collider>(); // 안전 접안장과 겹치는 실제 인계 공역
            foreach (Passenger passenger in passengers) // 보호자와 환자의 서로 다른 신원 확인
            {
                if (FlightStorySpatial.ContainsSphere(volume, passenger.member.transform.position, .35f)) // 실제 운송한 대상이 접안장에 도착한 상태
                {
                    arrival.TryArrive(passenger.member); // 해당 출격의 명단에 있는 대상만 도착 완료
                }
            }
            if (director.Manifest?.AllArrived == true && facts[4].SetPresent(runId, true)) // 모든 신원과 실제 귀환의 최종 근거
            {
                handoffConfirmed = true; // 완료한 인원과 화물 인계 기록
                CurrentTask = null; // 실제 F8 정산의 준비 상태
            }
        }

        private bool MoveShip(FlightStoryDirector director, FlightStoryProtectedBody ship, Vector3 target, float seconds) // 선박의 지형과 전방 접근 안전 검사
        {
            Vector3 offset = target - ship.transform.position; // 다음 꼭짓점으로 남은 실제 이동 방향
            if (offset.sqrMagnitude < .0001f) // 실제 다음 위치에 도착한 선박
            {
                return true; // 도착 판정의 반복 소비 방지
            }
            if (director.HasThreatNear(ship.transform.position, SafetyRadius, offset.normalized)) // 현재 전방의 공격 개체와 발사체
            {
                return false; // 선체가 같은 위치에서 안전 확보 대기
            }
            return Move(ship.transform, target, ShipSpeed * seconds, ship.Radius); // 실제 비행 지형을 확인하는 선박 이동
        }

        private static bool Move(Transform body, Vector3 target, float distance, float radius) // 지형과 겹치지 않는 실제 이동
        {
            Vector3 next = Vector3.MoveTowards(body.position, target, distance); // 지정 속도로 현재 도달할 위치
            if (!Physics.CheckSphere(next, radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 실전 씬 지형의 실제 점유
            {
                body.position = next; // 통과 가능한 위치에서만 움직이는 개체
            }
            return (body.position - target).sqrMagnitude < .0001f; // 실제 지점 도달 판정
        }

        private bool At(Transform point) // 현재 조종사의 실제 현장 확인 거리
        {
            return pilot != null && (pilot.position - point.position).sqrMagnitude <= 16f; // 표지의 4wu 상호작용 범위
        }
    }
}
