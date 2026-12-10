using System; // 제2장 현장 배치의 직렬화
using UnityEngine; // 분리 경로, 보호 위치와 명단
using UnityEngine.InputSystem; // 현장 구조와 안전 교신 입력

namespace ProjectG // 프로젝트 G 스토리 영역
{
    public sealed class FlightStoryChapterTwoEvacuation : MonoBehaviour // 카르덴 저지와 양측 대피 현장
    {
        [Serializable] // 장면별 안전 확인 순서
        public sealed class SceneRoute // 실제 확인 지점의 장면 묶음
        {
            public string sceneId; // 시나리오의 현재 장면 ID
            public FlightStoryChapterTwoEntry.Checkpoint[] points; // 경고·신호·항구 확인 위치
            public GameObject markers; // 해당 장면에서만 표시하는 시험 표지
        }

        [Serializable] // 명단의 서로 다른 실제 이동 경로
        public sealed class Evacuee // 승인된 구조 대상 한 명의 경로
        {
            public FlightStoryRosterMember member; // 현재 출격에 바인딩하는 신원
            public Transform start; // 최초 안전 대기 위치
            public Transform shelter; // 위험 지역 밖 임시 집결 지점
            public Transform final; // 협상 뒤 실제 최종 도착 위치
            public FlightStoryArrivalGate gate; // 해당 무리만 확인하는 안전 도착지
            public float speed; // 주민과 마물의 별도 이동 속도
        }

        [SerializeField] private SceneRoute[] scenes; // 교전과 안전 후속 장면의 확인 경로
        [SerializeField] private Evacuee[] evacuees; // 주민 2명과 부상·동행 마물의 승인 명단
        [SerializeField] private Transform injurySite; // 부상 마물의 최초 구조 위치
        [SerializeField] private Transform injuryAccess; // 카르덴이 접근할 수 있는 구조 공간
        [SerializeField] private Transform rescueSignal; // 낙석 제거 뒤 구조 공간을 알리는 확인 지점
        [SerializeField] private Transform debrisSignal; // 지정 거리에서 붕괴 대응 시작을 확인할 지점
        [SerializeField] private FlightStoryProtectedBody support; // 두 장면이 공유하는 실제 대피로 지지부
        [SerializeField] private Transform collapseSupport; // 낙하 궤적 아래 남은 지지부의 물리 위치
        [SerializeField] private FlightStoryEvidenceSignal[] waveSignals; // 교전, 초기 잔해, 뒤따르는 낙석의 유한 신호
        [SerializeField] private FlightStoryEvidenceSignal[] immediateFacts; // S03 경로·인계·전원 도착의 증거
        [SerializeField] private FlightStoryEvidenceSignal[] finalFacts; // 최종 주민·마물 분리 도착 증거
        [SerializeField] private FlightStoryEvidenceSignal[] suppressionFacts; // 실제 저지와 주민 보호 뒤 발행하는 근거

        private string runId; // 현재 출격의 근거 식별자
        private SceneRoute scene; // 표시 중인 장면별 목표
        private Transform pilot; // 현재 조종사의 실제 위치
        private FlightStoryCombatant karden; // 저지 뒤에도 살아 있는 실제 카르덴
        private int step; // 현재 장면의 다음 확인 항목
        private bool debrisStarted; // 초기 잔해의 현장 확인 상태
        private bool rescuePermitted; // 낙석 제거 뒤 구조 공간 개방
        private bool handedOff; // 4초 구조 동작의 실제 인계 결과
        private float carrySeconds; // 중단 후 이어지는 구조 시간
        private double firstDebrisAt = double.NaN; // 기존 잔해가 실제 출현한 관측 시각

        internal string CurrentTask { get; private set; } // 전투 HUD의 다음 현장 목표
        internal bool RocksSecured { get; private set; } // 잔해와 낙석 네 개의 현재 정리 상태

        public void Configure(SceneRoute[] routes, Evacuee[] roster, Transform injured, Transform access, Transform rescue, Transform debris, FlightStoryProtectedBody protectedSupport, Transform collapse, FlightStoryEvidenceSignal[] waves, FlightStoryEvidenceSignal[] immediate, FlightStoryEvidenceSignal[] final, FlightStoryEvidenceSignal[] suppression) // 원문 장면과 실제 구조 배치 연결
        {
            scenes = routes; // 현장 장면별 확인 지점
            evacuees = roster; // 지정된 사람과 마물의 서로 다른 경로
            injurySite = injured; // 최초 기다리는 부상 개체의 위치
            injuryAccess = access; // 구조 중 카르덴이 들어올 실제 위치
            rescueSignal = rescue; // 안전하게 구조 공간을 여는 상호작용
            debrisSignal = debris; // 초기 붕괴를 관측할 지정 지점
            support = protectedSupport; // 기존 피해량이 유지되는 보호 몸체
            collapseSupport = collapse; // 붕괴 이후 후속 낙석에 닿는 위치
            waveSignals = waves; // 플레이 확인으로 발행할 교전·위험 신호
            immediateFacts = immediate; // 즉시 구조 완료의 원문 근거
            finalFacts = final; // 협상 뒤 실제 분리 대피 완료 근거
            suppressionFacts = suppression; // 저지 뒤 주민 생존과 퇴로 확인
        }

        private void Update() // 현재 장면의 실제 위험과 구조 처리
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 실제 스토리 출격 실행기
            if (director == null || !director.CanDriveFieldObjectives || director.Stage.id != "ST-2-2" || Time.timeScale <= 0f) // 저장 중 및 다른 임무에서 현장 처리 정지
            {
                return; // 다른 출격에 확인을 전달하지 않는 경계
            }
            if (runId != director.Attempt.RunId) // 새로 시작하거나 다시 연 출격
            {
                runId = director.Attempt.RunId; // 현장 증거의 유효한 출격 ID
                pilot = FindFirstObjectByType<FlightPilotVitals>()?.transform; // 조종사의 실제 비행체 좌표
            }
            if (scene?.sceneId != director.Attempt.CurrentSceneId) // 카르덴 조우와 안전 대화의 전환
            {
                Enter(director, director.Attempt.CurrentSceneId); // 이번 장면의 표시와 실제 접근 번호
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 사용자 실제 F 확인 입력
            switch (scene.sceneId) // 서로 다른 현장 임무의 실행
            {
                case "C02-S02": // 카르덴 경고와 저지
                    AdvanceBattle(director, pressed); // 실제 경고 지점과 단계 저지 검증
                    break; // 조우 처리 종료
                case "C02-S03": // 낙석 정리와 양측 즉시 구조
                    AdvanceRescue(director, pressed, Time.deltaTime); // 실제 위험 해소·4초 인계·명단 도착
                    break; // 즉시 구조 처리 종료
                case "C02-S06": // 합의 뒤 최종 분리 이동
                    AdvanceWithdrawal(director, pressed, Time.deltaTime); // 신호 교환 후 두 무리의 독립 이동
                    break; // 최종 이동 처리 종료
                default: // 안전 대화·협상·지원 요청
                    ConfirmNext(pressed); // 원문의 현장 확인과 영구 진행 연결
                    break; // 안전 확인 처리 종료
            }
        }

        private void Enter(FlightStoryDirector director, string id) // 현재 장면의 표시와 구조 대상 배치
        {
            scene = Array.Find(scenes, route => route.sceneId == id); // 원문 장면에 연결된 실제 지점
            step = 0; // 장면 안의 첫 현장 확인
            foreach (SceneRoute route in scenes) // 이번 장면의 표지만 표시
            {
                route.markers.SetActive(route == scene); // 이전 교전 표지와 혼동 방지
            }
            if (id == "C02-S03") // 지지대 일부가 떨어진 직후의 구조 장면
            {
                support.transform.position = collapseSupport.position; // 같은 내구의 남은 지지부를 실제 낙하 경로 아래에 배치
            }
            if (id == "C02-S06") // 협상 뒤 양측의 새로운 실제 이동
            {
                director.BeginFinalWithdrawal(); // 집결 확인 이후의 새 도착 상태
            }
            bool awaitingWithdrawal = id == "C02-S04" || id == "C02-S05" || id == "C02-S06"; // 즉시 구조를 끝내고 최종 철수에 앞선 안전 장면
            bool finalArrival = id == "C02-S07"; // 양측 철수를 마친 항구 안전 장면
            if (awaitingWithdrawal || finalArrival) // 저장 재개 위치의 물리 명단 복원
            {
                foreach (Evacuee person in evacuees) // 확인한 네 신원의 해당 안전 위치 배치
                {
                    person.member.transform.position = (finalArrival ? person.final : person.shelter).position; // 기록한 단계의 집결 또는 최종 도착 위치
                    person.gate.transform.position = (id == "C02-S06" || finalArrival ? person.final : person.shelter).parent.position; // 다음 이동 또는 완료 단계에 맞는 실제 도착 부피
                }
            }
        }

        private void AdvanceBattle(FlightStoryDirector director, bool pressed) // 실제 경고와 압박 저지 경계
        {
            ConfirmNext(pressed); // 영역 경고와 주민 대기 위치 응답
            if (step != scene.points.Length) // 실제 경고 또는 주민 위치 확인이 남은 상태
            {
                return; // 첫 교전의 참여 기록 발급 대기
            }
            waveSignals[0].SetPresent(runId, true); // 경고 뒤 참여가 가능한 카르덴 웨이브
            bool suppressed = director.IsCurrentWaveSuppressed("W_C02_01"); // 실제 단계 게이지 0과 사격 중지
            if (!suppressed) // 돌진과 압박 사격을 저지하는 동안
            {
                CurrentTask = "카르덴의 압박 저지 · 주민 대기 위치 보호"; // 생존을 유지하는 전투 목표
                return; // 900·600·300·0 확인 전 구조 진행 금지
            }
            karden = director.CurrentCombatant("B-KARDEN"); // 저지 이후 구조에 참여할 실제 개체
            foreach (FlightStoryEvidenceSignal fact in suppressionFacts) // 저지와 주민 보호의 실제 근거
            {
                fact.SetPresent(runId, true); // 현재 시도에만 잠정 기록
            }
        }

        private void AdvanceRescue(FlightStoryDirector director, bool pressed, float seconds) // 잔해·낙석·실제 안전 도착의 순서
        {
            if (!debrisStarted && pressed && At(debrisSignal)) // 붕괴 지점을 실제 확인한 경우
            {
                debrisStarted = waveSignals[1].SetPresent(runId, true); // 고정 잔해 두 개의 유한 출현 허가
            }
            if (!debrisStarted) // 낙석 위험의 실제 시작 전 대기
            {
                CurrentTask = debrisSignal.name + " · F 확인"; // 안전 거리에서 붕괴 확인 안내
                return; // 확인 전 출현과 결과 차단
            }
            if (double.IsNaN(firstDebrisAt) && director.HasCurrentWaveSpawned("W_C02_02")) // 개체 둘이 실제로 현장에 등장한 시각
            {
                firstDebrisAt = director.Attempt.Now; // 낙석 최소 6초의 실제 기준
            }
            if (director.Attempt.Now - firstDebrisAt >= 6d) // 뒤따르는 낙석이 나올 수 있는 최소 간격
            {
                waveSignals[2].SetPresent(runId, true); // 예고 뒤 떨어지는 두 개의 후속 낙석
            }
            RocksSecured = director.IsCurrentWaveResolved("W_C02_02") && director.IsCurrentWaveResolved("W_C02_03"); // 고정·낙하 위험 네 개의 실제 제거
            if (!RocksSecured) // 안전하게 지나갈 수 없는 대기 상태
            {
                CurrentTask = "양쪽 대피로의 잔해와 후속 낙석 정리"; // 위험 제거가 먼저인 현장 안내
                return; // 낙석이 남은 동안 사람과 마물 이동 정지
            }
            immediateFacts[0].SetPresent(runId, true); // 현장 양쪽 경로의 낙석 위험 제거
            if (!rescuePermitted && pressed && At(rescueSignal)) // 카르덴에게 접근 틈을 실제로 내준 경우
            {
                rescuePermitted = true; // 저지 상태의 구조 요청 확인
            }
            if (!rescuePermitted) // 구조 공간을 확정하지 않은 상태
            {
                CurrentTask = rescueSignal.name + " · F 확인"; // 부상 개체의 인수 위치 안내
                return; // 수동 확인 전 카르덴 이동 금지
            }
            if (!handedOff) // 부상 개체가 아직 카르덴과 이동 중인 상태
            {
                AdvanceHandoff(seconds); // 실제 접근과 4초 구조 이동
            }
            for (int index = 0; index < evacuees.Length; index++) // 각 명단 대상의 여유 경로 이동
            {
                if (index < 2 || handedOff) // 위쪽 무리는 부상 개체 인수 뒤 함께 이동
                {
                    AdvanceEvacuee(director, evacuees[index], false, seconds); // 명단 확인과 실제 안전 지점 도착
                }
            }
            if (!handedOff || director.Manifest?.AllArrived != true) // 한쪽이라도 인계 또는 도착이 남은 상태
            {
                CurrentTask = handedOff ? "주민과 마물 전원의 안전 도착 확인" : "카르덴의 부상 개체 구조"; // 실제 대기 단계의 안내
                return; // 양측 구조 전에는 카르덴 MID와 정산 보류
            }
            immediateFacts[2].SetPresent(runId, true); // 분리된 집결지 전원의 확인
            ConfirmNext(pressed); // 카르덴과 조사대의 사격 중단 확인
        }

        private void AdvanceHandoff(float seconds) // 압박을 멈춘 카르덴의 실제 구조 동작
        {
            if (karden == null || !karden.IsSuppressed) // 해당 교전의 생존 개체 확인
            {
                return; // 다른 시도의 인계 상태 사용 금지
            }
            Transform carrier = karden.transform; // 저지 뒤 실제 현장에 남아 있는 카르덴
            Transform injured = evacuees[2].member.transform; // 명단에 고정된 부상 개체
            if (carrySeconds == 0f && !Move(carrier, injuryAccess.position, 6f * seconds, karden.Profile.Radius)) // 접근 공간을 실제 통과한 뒤 인수
            {
                return; // 실제 지형에 막혀 있으면 기존 위치에서 기다림
            }
            float nextSeconds = Mathf.Min(4f, carrySeconds + seconds); // 원문의 4초 구조 동작 시계
            Vector3 carryPoint = Vector3.Lerp(injuryAccess.position, evacuees[2].start.position, nextSeconds / 4f); // 구조 공간에서 무리 대기점으로 이동
            if (!Move(carrier, carryPoint, Vector3.Distance(carrier.position, carryPoint), karden.Profile.Radius)) // 인계 이동을 가로막는 실제 지형 확인
            {
                return; // 지형 통과가 가능한 뒤부터 구조 작업 재개
            }
            injured.position = Vector3.Lerp(injurySite.position, evacuees[2].start.position, nextSeconds / 4f); // 카르덴이 실제로 옮기는 부상 개체
            carrySeconds = nextSeconds; // 안전했던 실제 구조 시간 보존
            handedOff = carrySeconds >= 4f && immediateFacts[1].SetPresent(runId, true); // 인계 완료 뒤에만 무리의 이동 허용
        }

        private void AdvanceWithdrawal(FlightStoryDirector director, bool pressed, float seconds) // 협상 이후 별도 철수와 도착 확인
        {
            ConfirmNext(pressed); // 서로 주고받은 정지·재개 신호 확인
            if (step != scene.points.Length) // 좁은 구간을 통과할 합의 확인 대기
            {
                return; // 신호가 없으면 양측 모두 유지
            }
            bool residentsArrived = AdvanceEvacuee(director, evacuees[0], true, seconds) & AdvanceEvacuee(director, evacuees[1], true, seconds); // 주민 전원의 실제 이동과 도착
            bool creaturesArrived = residentsArrived && (AdvanceEvacuee(director, evacuees[2], true, seconds) & AdvanceEvacuee(director, evacuees[3], true, seconds)); // 주민이 지난 뒤 마물 무리의 실제 이동
            if (residentsArrived) // 사람 쪽 이름과 도착 확인
            {
                finalFacts[0].SetPresent(runId, true); // 완료한 주민 철수 목록
            }
            if (creaturesArrived && director.Manifest?.AllArrived == true) // 양측 실제 이동과 최종 명단의 확인
            {
                finalFacts[1].SetPresent(runId, true); // 마물 쪽 최종 이동 완료
                finalFacts[2].SetPresent(runId, true); // 별도로 떨어진 안전 지점 도착
            }
            else // 실제 이동이 남은 상태
            {
                CurrentTask = "양측의 분리 대피로와 전원 철수 확인"; // 대기 중인 실제 목표
            }
        }

        private bool AdvanceEvacuee(FlightStoryDirector director, Evacuee evacuee, bool final, float seconds) // 개별 경로와 물리 안전 도착 확인
        {
            Vector3 destination = (final ? evacuee.final : evacuee.shelter).position; // 현재 구조 단계에서 지정된 별도 대피점
            evacuee.member.ReportDeparture(director, runId); // 이번 출격에 속한 대상의 실제 출발
            if (!Move(evacuee.member.transform, destination, evacuee.speed * seconds, .35f)) // 정해진 이동 속도와 막히지 않은 실제 경로
            {
                return false; // 아직 지정된 지점까지 이동 중인 대상
            }
            Collider volume = evacuee.gate.GetComponent<Collider>(); // 지정 도착 위치의 실제 공간
            return FlightStorySpatial.ContainsSphere(volume, evacuee.member.transform.position, .35f) && evacuee.gate.TryArrive(evacuee.member); // 범위 안에 도착한 올바른 신원만 명단 기록
        }

        private static bool Move(Transform body, Vector3 destination, float distance, float radius) // 실제 지형을 통과하지 않는 구조 이동
        {
            Vector3 next = Vector3.MoveTowards(body.position, destination, distance); // 현재 단계에서 도달 가능한 다음 위치
            if (!Physics.CheckSphere(next, radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 하늘섬 지형과 대상 반경의 간섭
            {
                body.position = next; // 지형을 확인한 실제 이동
            }
            return (body.position - destination).sqrMagnitude < .0001f; // 지점까지 실제 도달 여부
        }

        private void ConfirmNext(bool pressed) // 경고와 안전 대화의 위치 기반 확인
        {
            if (step < scene.points.Length && pressed && At(scene.points[step].focus)) // 실제 지점의 F 입력
            {
                FlightStoryEvidenceSignal evidence = scene.points[step].evidence; // 위치의 원문 근거
                if (evidence == null || evidence.SetPresent(runId, true)) // 이번 시도에 연결된 현장만 인정
                {
                    step++; // 다음 확인 지점 활성
                }
            }
            CurrentTask = step < scene.points.Length ? scene.points[step].focus.name + " · F 확인" : null; // 다음 실제 위치 또는 진행 안내
        }

        private bool At(Transform point) // 현장 목표의 실제 확인 거리
        {
            return pilot != null && (pilot.position - point.position).sqrMagnitude <= 16f; // 조종사 위치와 4wu 확인 반경
        }
    }
}
