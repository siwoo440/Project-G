using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using System.Linq; // 컬렉션 조건 검사와 변환
using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryWavePlacement // 웨이브 자료형
    {
        public string waveId; // 웨이브 ID 값
        public Transform[] spawnPoints = Array.Empty<Transform>(); // 출현 값
        public Transform[] combatPoints = Array.Empty<Transform>(); // 전투 값
        public float entrySeconds = 2f; // 진입 초 값
        public string activationFact; // 스토리 씬 연결 값
        public string safetySceneId; // 안전 장면 ID 값
        public string[] safetyFacts = Array.Empty<string>(); // 안전 값
        public string retreatPermissionFact; // 퇴각 값
        public Transform retreatTarget; // 퇴각 대상 값
        public float retreatSeconds = 2f; // 퇴각 초 값
        public float automaticExitSeconds; // 이탈 초 값
        public float outsideHoldSeconds; // 초 값
        public Collider[] forbiddenExitVolumes = Array.Empty<Collider>(); // 이탈 값
        public Collider approvedExitAirspace; // 이탈 값
        public Transform[] slotRetreatTargets = Array.Empty<Transform>(); // 개체별로 지정한 이탈 좌표
        public Collider[] slotExitAirspaces = Array.Empty<Collider>(); // 개체별로 검사할 외곽 공역

        internal Transform RetreatFor(int slot) => slotRetreatTargets.Length == 0 ? retreatTarget : slotRetreatTargets[slot]; // 기존 공용 지점 또는 개체의 실제 이탈 위치
        internal Collider AirspaceFor(int slot) => slotExitAirspaces.Length == 0 ? approvedExitAirspace : slotExitAirspaces[slot]; // 기존 공용 공역 또는 개체의 실제 도착 범위
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryProtectionBinding // 보호 자료형
    {
        public string id; // ID 값
        public double maximum; // 최대값 값
        public string[] sceneIds = Array.Empty<string>(); // 장면 ID 목록 값
        public FlightStoryProtectedBody body; // 보호 몸체 값
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStorySceneBinding // 장면 자료형
    {
        public string sceneId; // 장면 ID 값
        public FlightStoryEvidenceSignal[] evidence = Array.Empty<FlightStoryEvidenceSignal>(); // 근거 신호 값
        // Each source is the actual quest/cutscene/inspection producer for its corresponding signal.
        public MonoBehaviour[] evidenceProducers = Array.Empty<MonoBehaviour>(); // 근거 값
        public string[] protectedTargetIds = Array.Empty<string>(); // 보호 대상 ID 목록 값
        public string[] readinessFacts = Array.Empty<string>(); // 스토리 씬 연결 값
        public bool allArrivals, sustainedStability, backupStability; // 예비 안정화 값
    }

    /// <summary>Scene-owned physical bindings. Empty population, sensors or geometry never imply success.</summary>
    [DisallowMultipleComponent] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryStageBinding : MonoBehaviour // 구간 자료형
    {
        public string stageId; // 구간 ID 값
        public Transform stageAnchor; // 구간 값
        public FlightEnemy enemyTemplate; // 적 값
        public FlightStorySceneBinding[] scenes = Array.Empty<FlightStorySceneBinding>(); // 장면 목록 값
        public FlightStoryWavePlacement[] waves = Array.Empty<FlightStoryWavePlacement>(); // 웨이브 목록 값
        public FlightStoryProtectionBinding[] protections = Array.Empty<FlightStoryProtectionBinding>(); // 보호 값
        public FlightStoryManifestEntry[] expectedRoster = Array.Empty<FlightStoryManifestEntry>(); // 명단 진입 값
        public FlightStoryArrivalGate[] arrivalGates = Array.Empty<FlightStoryArrivalGate>(); // 도착 통과 조건 값
        public string[] requiredSites = Array.Empty<string>(), backupSites = Array.Empty<string>(); // 필수 값
        public string ariaRosterId, rianRosterId; // ID 값
        public bool rosterReviewed, spatialSafetyReviewed; // 안전 값

        public FlightStorySceneBinding Scene(string id) => Array.Find(scenes, x => x.sceneId == id); // ID 결과 선택
        public FlightStoryWavePlacement Wave(string id) => Array.Find(waves, x => x.waveId == id); // ID 결과 선택

        public string[] Validate(FlightStoryCatalog catalog) // 카탈로그 처리
        {
            var errors = new List<string>(); // 스토리 씬 연결 값 구성
            FlightStoryStage stage = catalog?.Stage(stageId); // 구간 ID 값 구성
            if (stage == null) // 구간 조건 확인
                return new[] { "Unknown stage binding: " + stageId }; // 구간 ID 결과 반환
            errors.AddRange(FlightStorySignals.ValidateHierarchy(transform)); // 스토리 씬 연결 처리
            if (stageAnchor == null) // 구간 조건 확인
                errors.Add("A scene anchor is required."); // 스토리 씬 연결 처리
            else if (Vector3.Distance(stageAnchor.lossyScale, Vector3.one) > 0.001f || Mathf.Abs(Mathf.DeltaAngle(stageAnchor.eulerAngles.x, 0)) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(stageAnchor.eulerAngles.z, 0)) > 0.01f) // 경과량 각도 조건 확인
                errors.Add("The approved arena transform allows translation and yaw, with unit scale."); // 스토리 씬 연결 처리
            if (!spatialSafetyReviewed) // 안전 조건 확인
                errors.Add("Flight corridors, terrain clearance and retreat space await scene review."); // 스토리 씬 연결 처리
            if (stage.hasCombat && enemyTemplate == null) // 존재 전투 조건 확인
                errors.Add("No enemy template is bound."); // 스토리 씬 연결 처리
            foreach (string sceneId in FlightStoryRunPlan.RequiredScenes(stage)) // 필수 장면 목록 순회
            {
                FlightStorySceneBinding item = Scene(sceneId); // 장면 ID 값 구성
                if (item == null || scenes.Count(x => x != null && x.sceneId == sceneId) != 1) // 장면 ID 조건 확인
                {
                    errors.Add("Missing or duplicate scene binding: " + sceneId); // 장면 ID 처리
                    continue; // 다음 항목 진행
                }
                FlightStoryObjective objective = catalog.Objective(sceneId); // 장면 ID 값 구성
                foreach (string fact in objective.RequiredEvidence) // 필수 근거 순회
                {
                    int index = Array.FindIndex(item.evidence, x => x != null && x.SceneId == sceneId && x.FactId == fact); // 근거 결과 선택
                    if (index < 0 || index >= item.evidenceProducers.Length || item.evidenceProducers[index] == null) // 근거 조건 확인
                        errors.Add("Missing actual evidence producer: " + fact); // 스토리 씬 연결 처리
                }
                foreach (string fact in item.readinessFacts) // 스토리 씬 연결 순회
                {
                    int index = Array.FindIndex(item.evidence, x => x != null && x.SceneId == sceneId && x.FactId == fact); // 근거 결과 선택
                    if (string.IsNullOrWhiteSpace(fact) || index < 0 || index >= item.evidenceProducers.Length || item.evidenceProducers[index] == null) // 근거 조건 확인
                        errors.Add("Missing current-scene readiness producer: " + fact); // 스토리 씬 연결 처리
                }
                foreach (string id in item.protectedTargetIds) // 보호 대상 ID 목록 순회
                    if (!protections.Any(x => x != null && x.id == id && x.sceneIds.Contains(sceneId))) // 장면 ID 조건 확인
                        errors.Add("Unbound protection: " + id); // ID 처리
                FlightStoryNumericGoal numeric = catalog.NumericGoal(sceneId); // 장면 ID 값 구성
                if (numeric != null && numeric.hasDurability && !protections.Any(p => p != null && p.maximum == numeric.durability && p.sceneIds.Contains(sceneId) && item.protectedTargetIds.Contains(p.id))) // 보호 대상 ID 목록 조건 확인
                    errors.Add("The scene needs its approved physical protection budget: " + sceneId); // 장면 ID 처리
            }
            foreach (FlightStoryWave wave in catalog.waves.Where(x => x.stageId == stageId)) // 구간 ID 순회
            {
                FlightStoryWavePlacement item = Wave(wave.id); // ID 값 구성
                if (item == null || waves.Count(x => x != null && x.waveId == wave.id) != 1) // 웨이브 ID 조건 확인
                {
                    errors.Add("Missing finite wave placement: " + wave.id); // ID 처리
                    continue; // 다음 항목 진행
                }
                if (item.spawnPoints.Length != wave.SlotCount || item.spawnPoints.Any(x => x == null)) // 슬롯 개수 조건 확인
                    errors.Add("Each wave slot needs one real spawn point: " + wave.id); // ID 처리
                if (string.IsNullOrWhiteSpace(item.activationFact) || !(Scene(wave.sceneId)?.readinessFacts.Contains(item.activationFact) ?? false)) // 장면 ID 조건 확인
                    errors.Add("Wave activation must use a current-scene evidence signal: " + wave.id); // ID 처리
                bool nonlethal = wave.composition.Any(x => FlightStoryCombatProfiles.FindEnemy(x.enemy)?.IsNonlethal == true && x.enemy != "H-ROCK"); // 웨이브 결과 선택
                bool perSlot = item.slotRetreatTargets.Length != 0 || item.slotExitAirspaces.Length != 0; // 개체별 이탈 경로의 제작 여부
                bool validSlotExit = item.slotRetreatTargets.Length == wave.SlotCount && item.slotExitAirspaces.Length == wave.SlotCount
                    && item.slotRetreatTargets.All(point => point != null) && item.slotExitAirspaces.All(volume => volume is BoxCollider || volume is SphereCollider); // 모든 개체의 물리 이탈 참조
                bool hasExit = perSlot ? validSlotExit : item.retreatTarget != null && item.approvedExitAirspace != null; // 개체별 또는 공용 이탈의 유효성
                if (perSlot && !validSlotExit) // 일부 슬롯이 비어 있는 개체별 이탈 경로
                {
                    errors.Add("Every slot needs an authored retreat point and airspace: " + wave.id); // 불완전한 개체별 이탈의 출격 차단
                }
                if (nonlethal && (item.safetyFacts.Length == 0 || string.IsNullOrWhiteSpace(item.safetySceneId))) // 안전 장면 ID 조건 확인
                    errors.Add("Nonlethal encounter needs a separate safety confirmation: " + wave.id); // ID 처리
                if (nonlethal && wave.composition[0].enemy != "B-KARDEN" && !hasExit) // 비살상 개체의 실제 안전 이탈 조건
                    errors.Add("Nonlethal exit must have reviewed geometry: " + wave.id); // ID 처리
                if (item.automaticExitSeconds > 0 && !hasExit) // 시간에 따른 개체의 실제 안전 이탈 조건
                    errors.Add("Timed survivors need reviewed safe exit geometry: " + wave.id); // ID 처리
                if (item.approvedExitAirspace != null && !(item.approvedExitAirspace is BoxCollider) && !(item.approvedExitAirspace is SphereCollider)) // 이탈 조건 확인
                    errors.Add("Safe airspace must use a supported box or sphere volume: " + wave.id); // ID 처리
                if (item.safetyFacts.Any(f => !(catalog.Objective(item.safetySceneId)?.RequiredEvidence.Contains(f) ?? false))) // 안전 장면 ID 조건 확인
                    errors.Add("Unknown safety evidence: " + wave.id); // ID 처리
                if (wave.composition.Any(x => x.enemy == "B-VARKAN" || x.enemy == "B-RESONANCE") && (item.outsideHoldSeconds < 2f || item.forbiddenExitVolumes.Length == 0)) // 이탈 조건 확인
                    errors.Add("Final retreat requires all evacuation volumes and a two-second outside hold: " + wave.id); // ID 처리
            }
            foreach (FlightStoryProtectionBinding p in protections) // 보호 순회
                if (p == null || string.IsNullOrWhiteSpace(p.id) || p.maximum <= 0 || double.IsNaN(p.maximum) || double.IsInfinity(p.maximum) || p.body == null || p.body.TargetId != p.id || p.sceneIds.Length == 0 || p.body.ValidateConfiguration().Length != 0) // 장면 ID 목록 조건 확인
                    errors.Add("Invalid physical protected target."); // 스토리 씬 연결 처리
            if (protections.Where(x => x != null).GroupBy(x => x.id).Any(x => x.Count() != 1)) // 개수 조건 확인
                errors.Add("Protection IDs must be unique."); // 스토리 씬 연결 처리
            if (stageId == "ST-7-1" && (!rosterReviewed || expectedRoster.Length == 0)) // 구간 ID 조건 확인
                errors.Add("The conditional boarding wave requires an approved manifest."); // 스토리 씬 연결 처리
            FlightStoryRosterMember[] members = GetComponentsInChildren<FlightStoryRosterMember>(true); // 인원 값 구성
            foreach (FlightStoryManifestEntry expected in expectedRoster) // 명단 진입 순회
                if (members.Count(m => m.EntityId == expected.Id) != 1) // ID 조건 확인
                    errors.Add("Each approved identity needs one bound scene actor: " + expected.Id); // ID 처리
            foreach (FlightStoryArrivalGate gate in arrivalGates) // 도착 통과 조건 순회
                if (gate == null || gate.GetComponent<Collider>() == null || !gate.GetComponent<Collider>().isTrigger) // 발동 조건 조건 확인
                    errors.Add("Arrival gates require real trigger geometry."); // 스토리 씬 연결 처리
            if (stageId == "ST-8-OP") // 구간 ID 조건 확인
            {
                if (!rosterReviewed || expectedRoster.Length == 0 || expectedRoster.Any(x => string.IsNullOrWhiteSpace(x.Id) || string.IsNullOrWhiteSpace(x.GroupId) || string.IsNullOrWhiteSpace(x.DestinationId))) // 목적지 ID 조건 확인
                    errors.Add("C8 requires an approved, nonempty identity manifest."); // 스토리 씬 연결 처리
                if (expectedRoster.Select(x => x.Id).Distinct().Count() != expectedRoster.Length || string.IsNullOrWhiteSpace(ariaRosterId) || string.IsNullOrWhiteSpace(rianRosterId) || ariaRosterId == rianRosterId || !expectedRoster.Any(x => x.Id == ariaRosterId) || !expectedRoster.Any(x => x.Id == rianRosterId)) // ID 조건 확인
                    errors.Add("C8 must include distinct Aria and Rian identities in the complete manifest."); // 스토리 씬 연결 처리
                if (requiredSites.Length == 0 || backupSites.Length == 0 || requiredSites.Any(string.IsNullOrWhiteSpace) || backupSites.Any(string.IsNullOrWhiteSpace) || requiredSites.Distinct().Count() != requiredSites.Length || backupSites.Distinct().Count() != backupSites.Length) // 예비 조건 확인
                    errors.Add("Main and backup site sets must be explicitly authored and immutable during an attempt."); // 스토리 씬 연결 처리
                string[] c8Protection = { "evacuation_ship", "local_group", "work_platform" }; // 보호 값 구성
                foreach (string id in c8Protection) // 보호 순회
                    if (!protections.Any(x => x.id == id && x.maximum == 240 && x.sceneIds.Contains("C08-S01") && x.sceneIds.Contains("C08-S02"))) // 장면 ID 목록 조건 확인
                        errors.Add("C8 needs its own carried 240-point budget: " + id); // ID 처리
                foreach (string destination in expectedRoster.Select(x => x.DestinationId).Distinct()) // 목적지 ID 순회
                    if (!arrivalGates.Any(g => g != null && g.DestinationId == destination)) // 목적지 ID 조건 확인
                        errors.Add("Missing actual arrival gate: " + destination); // 목적지 처리
                foreach (string fact in new[] { "management_route_open", "local_closure_verified", "crosscheck_complete", "commander_approved" }) // 스토리 씬 연결 순회
                    if (!(Scene("C08-S07")?.readinessFacts.Contains(fact) ?? false)) // 장면 조건 확인
                        errors.Add("Final operation evidence producer required: " + fact); // 스토리 씬 연결 처리
            }
            return errors.ToArray(); // 스토리 씬 연결 결과 반환
        }
    }
}
