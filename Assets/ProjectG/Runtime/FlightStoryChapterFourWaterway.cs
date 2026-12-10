using System; // 장면별 수로 시험 배치
using UnityEngine; // 비행 위치와 공역 판정
using UnityEngine.InputSystem; // 현장의 F 확인 입력

namespace ProjectG // 프로젝트 G 스토리 영역
{
    public sealed class FlightStoryChapterFourWaterway : MonoBehaviour // 유리수로 호위와 경계 문양 조사
    {
        [Serializable] // 승인한 통행 개체의 물리 경로
        public sealed class Traveller // 마지막 개체까지 확인하는 통행 신원
        {
            public FlightStoryRosterMember member; // 사용자 승인 시험 명단의 개별 대상
            public Transform destination; // 36wu 분리 경로의 지정 도착 위치
        }

        [Serializable] // 호위 뒤 안전 장면의 위치별 확인
        public sealed class Investigation // 문양과 현지 기록의 장면 묶음
        {
            public string sceneId; // 원문의 장면 ID
            public GameObject markers; // 현재 장면 안에서 쓰는 조사 위치
            public FlightStoryChapterTwoEntry.Checkpoint[] points; // 확인할 근거와 실제 위치
        }

        [SerializeField] private GameObject escortMarkers; // 실제 호위 사이에만 보이는 현장 표지
        [SerializeField] private Transform entrance, lure, returnMarker, gathering, uruSpace, permissionMarker; // 허용 진입과 유인·귀환 신호
        [SerializeField] private Transform eelDestination; // 장어를 유인할 빈 바위 지점
        [SerializeField] private Collider isolation; // 둥지와 실제로 떨어진 장어 격리 공간
        [SerializeField] private Collider arrivalVolume; // 마지막 개체의 실제 안전 도착을 판정하는 부피
        [SerializeField] private FlightStoryArrivalGate arrivalGate; // 현재 시도와 연결한 승인 명단 도착
        [SerializeField] private Traveller[] travellers; // 시험용 비공격 소형 마물 세 개체
        [SerializeField] private Transform[] crew; // 원문에 지정된 조사대 여섯 명
        [SerializeField] private Transform returnHome; // 허용된 복귀 방향에 있는 조사대 귀환 지점
        [SerializeField] private Transform[] returnRoute; // 조종사가 실제로 통과할 승인 복귀 경로
        [SerializeField] private Investigation[] investigations; // 호위 정산 이후의 안전 대화와 문양 확인
        [SerializeField] private FlightStoryEvidenceSignal launch; // 실제 허용 진입에서 발행하는 단일 웨이브
        [SerializeField] private FlightStoryEvidenceSignal[] escortFacts; // 격리, 전원 도착, 귀환 표시와 접근 공간 근거

        private string runId, sceneId; // 현재 출격과 장면의 식별자
        private Transform pilot; // 실제 비행체의 위치
        private FlightStoryCombatant eel; // 이번 시도에서 등장한 유일한 장어
        private Investigation investigation; // 현재 진행하는 안전 장면
        private int step, returnStep; // 현재 장면의 확인 위치와 복귀 경로 순번
        private bool permitConfirmed, permitted, luring, isolated, returnRestored, gathered, spaceCleared; // 현재 표지부터 현지 연락까지의 사실 상태

        internal string CurrentTask { get; private set; } // 스토리 HUD에 표시할 현장 목표
        internal bool ThreatPresent => !isolated; // 실제 격리 뒤 추가 공격 중단

        public void Configure(GameObject escort, Transform[] controls, Transform emptyRock, Collider rock, Traveller[] roster, Collider safeVolume, FlightStoryArrivalGate gate, Transform[] investigators, Transform home, Transform[] route, Investigation[] safeScenes, FlightStoryEvidenceSignal start, FlightStoryEvidenceSignal[] facts) // 실제 수로 배치와 원문의 별도 목표 연결
        {
            escortMarkers = escort; // 전투 현장에서만 표시하는 오브젝트
            entrance = controls[0]; // 허용된 통행 경계 확인
            lure = controls[1]; // 둥지 반대쪽 빈 바위 유인점
            returnMarker = controls[2]; // 현장에서 다시 세워야 하는 귀환 표지
            gathering = controls[3]; // 조사대의 약속된 무기 정지 지점
            uruSpace = controls[4]; // 현지 연락 담당자의 안전 접근 부피 앞
            permissionMarker = controls[5]; // 현재 조작으로 확인할 실제 바깥 통행 표지
            eelDestination = emptyRock; // 실제 장어가 도달할 격리 종점
            isolation = rock; // 위험 개체 조건의 물리 관측 공간
            travellers = roster; // 승인된 세 개체의 별도 실제 위치
            arrivalVolume = safeVolume; // 통행로 밖 집결의 참조 부피
            arrivalGate = gate; // 올바른 명단으로만 등록하는 귀환 지점
            crew = investigators; // 원문에 등장하는 동일한 여섯 조사 인력
            returnHome = home; // 복귀 장면에서 실제 이동할 지정 지점
            returnRoute = route; // 조종사가 순서대로 지나가는 실제 복귀 표지
            investigations = safeScenes; // 영구 전투 정산 이후의 비전투 확인
            launch = start; // 실제 허용 통행로에서의 첫 교전 신호
            escortFacts = facts; // 전투와 호위 종료의 원문 확인
        }

        private void Update() // 현재 장면의 현장 조우와 안전 작업
        {
            FlightStoryDirector director = FlightStoryDirector.Active; // 현재 출격을 실행하는 실제 감독자
            if (director == null || !director.CanDriveFieldObjectives || director.Stage.id != "ST-4-2" || Time.timeScale <= 0f) // 보상 저장과 메뉴에서 현장 진행 정지
            {
                return; // 현재 시도에 속하지 않는 입력 제거
            }
            if (runId != director.Attempt.RunId) // 새로운 출격의 실제 비행체 조회
            {
                runId = director.Attempt.RunId; // 이 출격에서만 인정하는 격리와 도착
                pilot = FindFirstObjectByType<FlightPilotVitals>()?.transform; // 조종사가 실제로 있는 위치
            }
            string current = director.Attempt.CurrentSceneId; // 원문의 실제 진행 장면
            if (sceneId != current) // 정산과 안전 체크포인트 뒤 현장 교체
            {
                bool resumed = sceneId == null; // 실제 저장에서 안전 장면으로 첫 진입
                sceneId = current; // 현재 확인할 장면의 식별자
                step = 0; // 순서대로 실제 위치를 방문하는 첫 항목
                returnStep = 0; // 승인된 복귀 경로의 첫 표지
                escortMarkers.SetActive(current == "C04-S03"); // 안전 재개에서 교전 표지와 무리 이동 감춤
                investigation = Array.Find(investigations, item => item.sceneId == current); // 현재 출격에서 열리는 문양 조사
                foreach (Investigation item in investigations) // 안전 장면의 표지 가시 상태
                {
                    item.markers.SetActive(item == investigation); // 현재 자료 위치만 표시
                }
                for (int index = 0; index < crew.Length; index++) // 실제 저장 단계에 맞는 조사 인력 위치
                {
                    if (current != "C04-S03") // 교전 전에 있는 기존 현장 배치 보존
                    {
                        crew[index].position = CrewPosition(current == "C04-S07" ? returnHome : gathering, index); // 집결 또는 복귀를 완료한 위치에서 안전 재개
                    }
                    crew[index].gameObject.SetActive(current != "C04-S05"); // 문양 증언 중 지나치게 겹치는 인력 표지 감춤
                }
                if (resumed && pilot != null && (current == "C04-S04" || current == "C04-S07")) // 안전 기록의 실제 집결 또는 귀환 위치
                {
                    pilot.position = (current == "C04-S07" ? returnHome : gathering).position; // 이전 전장이 아닌 해당 장면의 안전 위치 복원
                }
            }
            bool pressed = Keyboard.current?.fKey.wasPressedThisFrame == true; // 이번 프레임의 실제 확인 입력
            if (sceneId == "C04-S03") // 유리수로 실제 호위 구간
            {
                AdvanceEscort(director, pressed, Time.deltaTime); // 교전과 이탈·무리 보호 확인
            }
            else // 단일 정산 뒤 안전 대화와 기록
            {
                AdvanceInvestigation(pressed, Time.deltaTime); // 현재 장면의 근거와 F8 승인
            }
        }

        private void AdvanceEscort(FlightStoryDirector director, bool pressed, float seconds) // 장어 격리와 마지막 통행 개체의 실제 도착
        {
            if (!permissionMarker.gameObject.activeInHierarchy) // 현재 바깥 통행 신호가 보이지 않는 상태
            {
                permitConfirmed = false; // 이전 표지 확인의 현재 유효성 해제
                if (!director.Attempt.CombatStarted && permitted) // 실제 교전 전 철회할 승인
                {
                    launch.SetPresent(runId, false); // 보이지 않는 신호의 출현 허가 제거
                    permitted = false; // 다시 표지가 보일 때까지 첫 출현 대기
                }
                CurrentTask = "바깥 통행 표지가 보일 때까지 안전 대기"; // 허가가 유효해질 때까지의 안내
                return; // 현재 타당한 표지 없이는 신규 통행 중지
            }
            if (pressed && At(permissionMarker)) // 해당 수로 출격의 현재 허가 표지 직접 확인
            {
                permitConfirmed = true; // 이전 임무에서 가져온 합의와 이번 현장의 별도 확인
            }
            if (!permitConfirmed) // 현재 허용 신호를 아직 확인하지 않은 상태
            {
                CurrentTask = permissionMarker.name + " · F 확인"; // 실제 진입 전에 읽을 통행 표시
                return; // 과거 합의만으로 초기에 출현하거나 무리 출발 금지
            }
            if (!permitted && pressed && At(entrance) && !Physics.CheckSphere(entrance.position, 1f, 1 << 8, QueryTriggerInteraction.Ignore)) // 현재 열려 있는 실제 허용 통행로의 첫 진입
            {
                permitted = launch.SetPresent(runId, true); // 한 번뿐인 장어 교전의 실제 출현 승인
            }
            if (!director.Attempt.CombatStarted) // 출현 및 저장 전까지 경로 대기
            {
                CurrentTask = permitted ? "유리수로 교전 시작 대기" : entrance.name + " · F 확인"; // 현재 접근 또는 교전 기록 안내
                return; // 실제 교전 전 무리와 장어 이동 차단
            }
            eel ??= director.CurrentCombatant("E-EEL"); // 현재 출격에서만 등장한 장어를 보존
            if (eel != null && eel.CanThreaten && pressed && At(lure)) // 빈 바위 근처의 실제 유인 입력
            {
                luring = true; // 둥지와 통행로 반대쪽 유인 시작
            }
            if (luring && eel != null && eel.CanThreaten && At(lure, 9f)) // 실제 유인 위치 근처에 있는 비행체의 지속 유도
            {
                if (Move(eel.transform, eelDestination.position, 3f * seconds, eel.Profile.Radius)) // 빈 바위 끝까지 이동한 실제 장어
                {
                    eel.BeginRetreat(); // 도착한 위험 개체의 사격과 접촉 공격 중단
                }
            }
            if (!isolated && eel != null && eel.HasExited && FlightStorySpatial.ContainsSphere(isolation, eel.transform.position, eel.Profile.Radius)) // 지정 출구의 실제 장어 안전 이탈
            {
                isolated = escortFacts[0].SetPresent(runId, true); // 둥지·통행로·귀환로와 분리된 격리 승인
            }
            foreach (Traveller traveller in travellers) // 공격 대상에 포함하지 않는 세 통행 개체
            {
                AdvanceTraveller(director, traveller, seconds); // 위협 대기 뒤 실제 위치에서 이동 재개
            }
            if (!isolated) // 장어 조우가 진행되거나 안전 이탈 중인 상태
            {
                CurrentTask = luring ? "빈 바위 격리 구역에서 장어 이탈 확인" : lure.name + " · F 확인"; // 실제 안전 격리에 필요한 현재 작업
                return; // 장어가 나가기 전 귀환 표지와 현지 연락 차단
            }
            if (director.Manifest?.AllArrived != true) // 마지막 개체가 아직 안전 위치에 없는 상태
            {
                CurrentTask = "통행 무리 후미의 안전 도착 확인"; // 일부 개체의 대기와 합류 안내
                return; // 전원 도착 전 표지 복구와 정산 금지
            }
            escortFacts[1].SetPresent(runId, true); // 보호 명단의 마지막 개체까지 실제로 도착한 근거
            if (!returnRestored && pressed && At(returnMarker)) // 넘어져 있는 실제 귀환 표지 복구
            {
                returnMarker.localRotation = Quaternion.identity; // 플레이에서 세운 귀환 표지의 실제 자세
                returnRestored = true; // 현장에서 직접 복구한 확인
            }
            bool crewReady = returnRestored && MoveCrew(gathering, seconds); // 귀환 표지를 복구한 뒤 움직이는 조사 인력
            if (crewReady && !gathered && pressed && At(gathering)) // 복구한 표지의 지정 구역에서 조사대 전원 집결 확인
            {
                gathered = escortFacts[2].SetPresent(runId, true); // 실제 귀환 표지와 약속한 대기 위치의 확인
            }
            if (gathered && !spaceCleared && pressed && At(uruSpace)) // 추격을 멈추고 우루의 안전 접근을 확인
            {
                spaceCleared = escortFacts[3].SetPresent(runId, true); // 호위 정산에 앞서 필요한 현지 접근 근거
            }
            CurrentTask = !returnRestored ? returnMarker.name + " · F 확인" : !crewReady ? "조사대 여섯 명 집결 대기" : !gathered ? gathering.name + " · F 확인" : !spaceCleared ? uruSpace.name + " · F 확인" : null; // 실제로 남은 현장 확인
        }

        private void AdvanceTraveller(FlightStoryDirector director, Traveller traveller, float seconds) // 위협과 별개로 진행하는 물리 호위 개체
        {
            Transform member = traveller.member.transform; // 현재 보호 중인 실제 개체 위치
            Vector3 target = traveller.destination.position; // 해당 개체가 도달해야 할 36wu 종점
            if (director.HasThreatNear(member.position, 8f, Vector3.zero)) // 위협이 접근하면 해당 개체가 있는 위치에서 정지
            {
                return; // 위험이 해소되면 움직일 보호 대상 대기
            }
            traveller.member.ReportDeparture(director, runId); // 같은 출격의 실제 신원 출발
            if (Move(member, target, 3f * seconds, .4f) && FlightStorySpatial.ContainsSphere(arrivalVolume, member.position, .4f)) // 외곽 통행로를 끝까지 비행한 실제 확인
            {
                arrivalGate.TryArrive(traveller.member); // 승인 명단의 개별 도착 게시
            }
        }

        private void AdvanceInvestigation(bool pressed, float seconds) // 호위 정산 이후 원문의 안전 확인
        {
            if (investigation == null) // 출격에서 아직 제작하지 않은 독립 장면
            {
                return; // 다른 장면의 안전 근거 오발행 방지
            }
            if (sceneId == "C04-S06" && step == investigation.points.Length - 1) // 현지 관측 이후 실제 승인 경로 복귀
            {
                if (Array.Exists(returnRoute, marker => !marker.gameObject.activeInHierarchy)) // 현재 숨겨지거나 끊긴 복귀 규칙 확인
                {
                    returnStep = 0; // 드러난 경로의 처음부터 다시 확인
                    CurrentTask = "승인된 복귀 표지가 보일 때까지 안전 대기"; // 같은 허용 표지를 다시 확인할 대기
                    return; // 이전 경로 승인만으로 사람을 이동시키지 않는 대기
                }
                if (returnStep < returnRoute.Length && At(returnRoute[returnStep])) // 현재 드러난 지정 복귀 표지에 도착한 조종사
                {
                    returnStep++; // 건너뛰지 않고 지나간 승인 경로
                }
                bool crewReturned = returnStep == returnRoute.Length && MoveCrew(returnHome, seconds); // 승인 경로 실측 뒤 실제로 복귀하는 조사 인력
                if (returnStep < returnRoute.Length || !crewReturned) // 조종사 또는 조사대의 실제 이동이 남은 상태
                {
                    CurrentTask = returnStep < returnRoute.Length ? returnRoute[returnStep].name : "승인된 복귀 경로에서 조사대 대기"; // 해당 귀환 표지 또는 후미 도착을 확인
                    return; // 모두 복귀하기 전에는 실제 기록 저장 대기
                }
            }
            if (step < investigation.points.Length && pressed && At(investigation.points[step].focus)) // 실제 표지를 찾아 진입한 현재 조사
            {
                if (investigation.points[step].evidence.SetPresent(runId, true)) // 원문 절과 현재 장면이 맞는 근거만 기록
                {
                    step++; // 다음 문양·기록·귀환 허가 위치
                }
            }
            CurrentTask = step < investigation.points.Length ? investigation.points[step].focus.name + " · F 확인" : null; // 현재 조작 또는 장면 저장 안내
        }

        private bool MoveCrew(Transform goal, float seconds) // 지정 구역에 조사대 여섯 명이 이동하는 동작
        {
            bool allPresent = true; // 조사 인력 전원의 실제 도착 상태
            for (int index = 0; index < crew.Length; index++) // 서로 다른 이름과 위치의 인력
            {
                allPresent &= Move(crew[index], CrewPosition(goal, index), 4f * seconds, .45f); // 목표가 같아도 분리된 실제 도착 지점
            }
            return allPresent; // 마지막 조사 인력의 물리 도착 확인
        }

        private static Vector3 CrewPosition(Transform goal, int index) // 여섯 인력이 한 곳에 겹치지 않는 좌표
        {
            return goal.TransformPoint(new Vector3(index % 3 * 1.5f - 1.5f, 0f, 2f + index / 3 * 1.4f)); // 안전 지점 후방의 두 줄 대기 간격
        }

        private static bool Move(Transform body, Vector3 destination, float distance, float radius) // 실제 수로 지형과 충돌하지 않는 이동
        {
            Vector3 next = Vector3.MoveTowards(body.position, destination, distance); // 현재 프레임의 실제 이동 가능 거리
            if (!Physics.CheckSphere(next, radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 씬에 존재하는 암초와 바위 형상 확인
            {
                body.position = next; // 실제로 비어 있는 이동 위치만 사용
            }
            return (body.position - destination).sqrMagnitude < .0001f; // 목적지까지의 물리적 실제 도달
        }

        private bool At(Transform point, float radius = 4f) // 표지 또는 유인점에서의 조종사 거리
        {
            return pilot != null && (pilot.position - point.position).sqrMagnitude <= radius * radius; // 실제 입력 위치의 유효 범위
        }
    }
}
