using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using System.Collections.ObjectModel; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    public enum FlightStoryPlayMode // 모드 자료형
    {
        Story, StoryReplay, Side, Recollection, Practice // 회상 처리
    }
    public enum FlightStoryRunStatus // 시도 상태 자료형
    {
        Prepared, Active, Success, Failure, Settled // 정산 처리
    }
    public enum FlightStoryFailureOrigin // 실패 출처 자료형
    {
        None, Normal, Retry, Abandon, Crash // 일반 처리
    }
    public enum FlightStoryRewardClass // 보상 자료형
    {
        None, Normal, Elite, Mid, Final // 최종 처리
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public struct FlightStoryPhase : IEquatable<FlightStoryPhase> // 단계 자료형
    {
        public string RunId; // 시도 ID 값
        public string PhaseId; // 단계 ID 값
        public int Sequence; // 순번 값
        public string RouteId; // 경로 ID 값

        public FlightStoryPhase(string runId, string phaseId, int sequence, string routeId) // 경로 ID 처리
        {
            RunId = runId; // 시도 ID 값 갱신
            PhaseId = phaseId; // 단계 ID 값 갱신
            Sequence = sequence; // 순번 값 갱신
            RouteId = routeId; // 경로 ID 값 갱신
        }

        public bool IsValid => FlightStoryValue.Id(RunId) && FlightStoryValue.Id(PhaseId) && Sequence >= 0 && FlightStoryValue.Id(RouteId); // 유효 결과 선택
        public bool Equals(FlightStoryPhase other) => RunId == other.RunId && PhaseId == other.PhaseId && Sequence == other.Sequence && RouteId == other.RouteId; // 단계 결과 선택
        public override bool Equals(object other) => other is FlightStoryPhase phase && Equals(phase); // 현재 임무 진행 결과 선택
        public override int GetHashCode() // 현재 임무 진행 처리
        {
            unchecked // 현재 임무 진행 처리
            {
                int hash = RunId == null ? 0 : StringComparer.Ordinal.GetHashCode(RunId); // 시도 ID 값 구성
                hash = hash * 397 ^ (PhaseId == null ? 0 : StringComparer.Ordinal.GetHashCode(PhaseId)); // 현재 임무 진행 값 갱신
                hash = hash * 397 ^ Sequence; // 현재 임무 진행 값 갱신
                return hash * 397 ^ (RouteId == null ? 0 : StringComparer.Ordinal.GetHashCode(RouteId)); // 경로 ID 결과 반환
            }
        }
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStorySceneRequirements // 장면 자료형
    {
        public string[] Facts = Array.Empty<string>(); // 현재 임무 진행 값
        public string[] Encounters = Array.Empty<string>(); // 현재 임무 진행 값
        public string[] ProtectedTargets = Array.Empty<string>(); // 보호 값
        public bool AllArrivals; // 현재 임무 진행 값
        public bool SustainedStability; // 안정화 값
        public bool BackupStability; // 예비 안정화 값
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStorySettlementProposal // 정산 자료형
    {
        public string RunId; // 시도 ID 값
        public string StageId; // 구간 ID 값
        public bool Success; // 성공 값
        public bool CombatStarted; // 전투 값
        public bool ParticipationEligible; // 현재 임무 진행 값
        public bool AwardEarnedRewards; // 현재 임무 진행 값
        public bool FinalClear; // 최종 클리어 값
        public FlightStoryFailureOrigin FailureOrigin; // 실패 출처 값
        public int NormalCount; // 일반 개수 값
        public int EliteCount; // 개수 값
        public int MidCount; // 중간 개수 값
        public int FinalCount; // 최종 개수 값
        public string[] CompletedSceneIds = Array.Empty<string>(); // 완료 장면 ID 목록 값
        public string[] ProposedMissionIds = Array.Empty<string>(); // 임무 ID 목록 값
        public string[] ResolvedEncounterIds = Array.Empty<string>(); // ID 목록 값

        internal FlightStorySettlementProposal Copy() // 정산 처리
        {
            var copy = (FlightStorySettlementProposal)MemberwiseClone(); // 정산 값 구성
            copy.CompletedSceneIds = (string[])CompletedSceneIds.Clone(); // 완료 장면 ID 목록 값 갱신
            copy.ProposedMissionIds = (string[])ProposedMissionIds.Clone(); // 임무 ID 목록 값 갱신
            copy.ResolvedEncounterIds = (string[])ResolvedEncounterIds.Clone(); // ID 목록 값 갱신
            return copy; // 현재 임무 진행 결과 반환
        }
    }

    /// <summary>현재 출격 규칙과 진행·영수증의 원자 저장 계약</summary>
    public sealed class FlightStoryAttempt // 현재 임무 진행 자료형
    {
        private sealed class Encounter // 현재 임무 진행 자료형
        {
            internal FlightStoryRewardClass RewardClass; // 보상 값
            internal bool Eligible; // 현재 임무 진행 값
            internal bool Resolved; // 현재 임무 진행 값
        }

        private sealed class Wave // 웨이브 자료형
        {
            internal string SceneId; // 장면 ID 값
            internal bool[] Claimed; // 현재 임무 진행 값
        }

        private static readonly ReadOnlyCollection<string> finalFacts = Array.AsReadOnly(new[] // 최종 값
        {
            "backup_verified", "management_route_open", "local_closure_verified", // 현재 임무 진행 처리
            "maintenance_handoff", "crosscheck_complete", "commander_approved" // 현재 임무 진행 처리
        });
        private static readonly string[] c8Scenes = { "C08-S01", "C08-S02", "C08-S03", "C08-S04", "C08-S05", "C08-S06", "C08-S07" }; // 장면 목록 값
        private readonly string[] scenes; // 장면 목록 값
        private readonly HashSet<string> sceneIds; // 장면 ID 목록 값
        private readonly Dictionary<string, FlightStorySceneRequirements> requirements = new Dictionary<string, FlightStorySceneRequirements>(StringComparer.Ordinal); // 장면 값
        private readonly Dictionary<string, HashSet<string>> facts = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal); // 현재 임무 진행 값
        private readonly Dictionary<string, Encounter> encounters = new Dictionary<string, Encounter>(StringComparer.Ordinal); // 현재 임무 진행 값
        private readonly Dictionary<string, Wave> waves = new Dictionary<string, Wave>(StringComparer.Ordinal); // 웨이브 목록 값
        private readonly HashSet<string> satisfied = new HashSet<string>(StringComparer.Ordinal); // 현재 임무 진행 값
        private readonly List<string> completedOrder = new List<string>(); // 완료 값
        private readonly List<string> proposedMissions = new List<string>(); // 임무 목록 값
        private readonly List<string> resolvedOrder = new List<string>(); // 현재 임무 진행 값
        private readonly FlightStoryPlayMode mode; // 모드 값
        private int sceneIndex; // 장면 값
        private FlightStorySettlementProposal settledProposal; // 정산 값

        public FlightStoryAttempt(string runId, string stageId, IEnumerable<string> orderedSceneIds, FlightStoryPlayMode mode = FlightStoryPlayMode.Story) // 장면 ID 목록 처리
        {
            if (!FlightStoryValue.Id(runId)) // 시도 ID 조건 확인
                throw new ArgumentException("A sortie ID is required.", nameof(runId)); // 유효하지 않은 입력의 예외
            if (!FlightStoryValue.Id(stageId)) // 구간 ID 조건 확인
                throw new ArgumentException("A stage ID is required.", nameof(stageId)); // 유효하지 않은 입력의 예외
            if (!Enum.IsDefined(typeof(FlightStoryPlayMode), mode)) // 모드 조건 확인
                throw new ArgumentOutOfRangeException(nameof(mode)); // 유효하지 않은 입력의 예외
            scenes = FlightStoryValue.RequiredIds(orderedSceneIds, nameof(orderedSceneIds)); // 장면 목록 값 갱신
            if (stageId == "ST-8-OP") // 구간 ID 조건 확인
            {
                if (scenes.Length != c8Scenes.Length) // 장면 목록 조건 확인
                    throw new ArgumentException("ST-8-OP requires all seven ordered scenes.", nameof(orderedSceneIds)); // 유효하지 않은 입력의 예외
                for (int i = 0; i < scenes.Length; i++) // 장면 목록 순회
                    if (scenes[i] != c8Scenes[i]) // 장면 목록 조건 확인
                        throw new ArgumentException("ST-8-OP scene order must be S01 through S07.", nameof(orderedSceneIds)); // 유효하지 않은 입력의 예외
            }
            sceneIds = new HashSet<string>(scenes, StringComparer.Ordinal); // 장면 ID 목록 값 갱신
            RunId = runId; // 시도 ID 값 갱신
            StageId = stageId; // 구간 ID 값 갱신
            this.mode = mode; // 모드 값 갱신
        }

        public static IReadOnlyList<string> FinalFacts => finalFacts; // 최종 결과 선택
        public string RunId // 시도 ID 값
        {
            get; // 현재 임무 진행 처리
        }
        public string StageId // 구간 ID 값
        {
            get; // 현재 임무 진행 처리
        }
        public string CurrentSceneId => scenes[sceneIndex]; // 현재 장면 ID 결과 선택
        public double Now // 현재 시각 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public FlightStoryRunStatus Status { get; private set; } = FlightStoryRunStatus.Prepared; // 시도 상태 값
        public FlightStoryFailureOrigin FailureOrigin // 실패 출처 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public bool CombatStarted // 전투 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public int NormalCount // 일반 개수 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public int EliteCount // 개수 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public int MidCount // 중간 개수 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public int FinalCount // 최종 개수 값
        {
            get; private set; // 현재 임무 진행 처리
        }
        public IReadOnlyList<string> SatisfiedSceneIds => completedOrder.AsReadOnly(); // 장면 ID 목록 결과 선택
        public IReadOnlyList<string> ProposedMissionIds => proposedMissions.AsReadOnly(); // 임무 ID 목록 결과 선택
        public bool CanCommitMissionCompletions => Status == FlightStoryRunStatus.Success; // 임무 결과 선택
        private bool Mutable => Status == FlightStoryRunStatus.Prepared || Status == FlightStoryRunStatus.Active; // 현재 임무 진행 결과 선택
        private bool RewardMode => mode == FlightStoryPlayMode.Story || mode == FlightStoryPlayMode.StoryReplay; // 보상 모드 결과 선택

        public bool DefineScene(string sceneId, FlightStorySceneRequirements definition) // 장면 ID 처리
        {
            if (!Mutable || !FlightStoryValue.Id(sceneId) || !sceneIds.Contains(sceneId) || requirements.ContainsKey(sceneId) || definition == null) // 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            if (!FlightStoryValue.TryIds(definition.Facts, out string[] factIds) || !FlightStoryValue.TryIds(definition.Encounters, out string[] encounterIds) || !FlightStoryValue.TryIds(definition.ProtectedTargets, out string[] targetIds)) // 대상 ID 목록 조건 확인
                return false; // 현재 조건 불충족
            if (StageId == "ST-8-OP" && sceneId == "C08-S07") // 장면 ID 조건 확인
            {
                var mandatory = new List<string>(factIds); // ID 목록 값 구성
                foreach (string fact in finalFacts) // 최종 순회
                if (!mandatory.Contains(fact)) // 현재 임무 진행 조건 확인
                    mandatory.Add(fact); // 현재 임무 진행 처리
                factIds = mandatory.ToArray(); // ID 목록 값 갱신
            }
            if (factIds.Length + encounterIds.Length + targetIds.Length == 0 && !definition.AllArrivals && !definition.SustainedStability && !definition.BackupStability) // 예비 안정화 조건 확인
                return false; // 현재 조건 불충족
            requirements.Add(sceneId, new FlightStorySceneRequirements // 장면 ID 처리
            {
                Facts = factIds, // 현재 임무 진행 값 갱신
                Encounters = encounterIds, // 현재 임무 진행 값 갱신
                ProtectedTargets = targetIds, // 보호 값 갱신
                AllArrivals = definition.AllArrivals, // 현재 임무 진행 값 갱신
                SustainedStability = definition.SustainedStability, // 안정화 값 갱신
                BackupStability = definition.BackupStability // 예비 안정화 값 갱신
            });
            facts.Add(sceneId, new HashSet<string>(StringComparer.Ordinal)); // 장면 ID 처리
            return true; // 현재 조건 충족
        }

        public bool SetFact(string runId, string sceneId, string factId, bool value) // 장면 ID 처리
        {
            if (!Mutable || runId != RunId || sceneId != CurrentSceneId || !requirements.TryGetValue(sceneId, out FlightStorySceneRequirements required) || Array.IndexOf(required.Facts, factId) < 0) // 현재 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            if (value) // 값 조건 확인
                facts[sceneId].Add(factId); // 장면 ID 처리
            else // 기본 조건 분기
                facts[sceneId].Remove(factId); // 장면 ID 처리
            return true; // 현재 조건 충족
        }

        public bool HasFact(string sceneId, string factId) => FlightStoryValue.Id(sceneId) && FlightStoryValue.Id(factId) && facts.TryGetValue(sceneId, out HashSet<string> values) && values.Contains(factId); // 장면 ID 결과 선택
        public bool IsSceneSatisfied(string sceneId) => FlightStoryValue.Id(sceneId) && satisfied.Contains(sceneId); // 장면 ID 결과 선택

        public bool BeginCombat(string runId) // 시도 ID 처리
        {
            if (!Mutable || runId != RunId || CombatStarted) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            CombatStarted = true; // 전투 값 갱신
            Status = FlightStoryRunStatus.Active; // 상태 값 갱신
            return true; // 현재 조건 충족
        }

        public bool AdvanceTime(double delta, bool paused = false) // 경과량 처리
        {
            if (!Mutable || paused || !FlightStoryValue.Finite(delta) || delta <= 0d || !FlightStoryValue.Finite(Now + delta)) // 경과량 조건 확인
                return false; // 현재 조건 불충족
            Now += delta; // 현재 시각 값 갱신
            return true; // 현재 조건 충족
        }

        public bool TryAdvance(FlightStoryManifest manifest = null, FlightStoryStability stability = null, IEnumerable<FlightStoryProtectedTarget> protectedTargets = null) // 명단 처리
        {
            if (!Mutable || !requirements.TryGetValue(CurrentSceneId, out FlightStorySceneRequirements required)) // 현재 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            foreach (string fact in required.Facts) // 필수 순회
            if (!facts[CurrentSceneId].Contains(fact)) // 현재 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            foreach (string id in required.Encounters) // 필수 순회
            if (!encounters.TryGetValue(id, out Encounter encounter) || !encounter.Resolved) // ID 조건 확인
                return false; // 현재 조건 불충족
            if (required.ProtectedTargets.Length != 0) // 보호 조건 확인
            {
                if (protectedTargets == null) // 보호 조건 확인
                    return false; // 현재 조건 불충족
                var targets = new Dictionary<string, FlightStoryProtectedTarget>(StringComparer.Ordinal); // 보호 대상 값 구성
                foreach (FlightStoryProtectedTarget target in protectedTargets) // 보호 대상 순회
                {
                    if (target == null || target.RunId != RunId || targets.ContainsKey(target.Id)) // 시도 ID 조건 확인
                        return false; // 현재 조건 불충족
                    targets.Add(target.Id, target); // 대상 처리
                }
                foreach (string id in required.ProtectedTargets) // 보호 순회
                if (!targets.TryGetValue(id, out FlightStoryProtectedTarget target) || target.IsFailed) // 보호 대상 조건 확인
                    return false; // 현재 조건 불충족
            }
            bool c8Final = StageId == "ST-8-OP" && CurrentSceneId == "C08-S07"; // 현재 장면 ID 값 구성
            if ((required.AllArrivals || c8Final) && (manifest == null || manifest.RunId != RunId || !manifest.AllArrived)) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            if ((required.SustainedStability || c8Final) && (stability == null || stability.RunId != RunId || !stability.IsSustainedQualified(Now))) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            if (required.BackupStability && (stability == null || stability.RunId != RunId || !stability.IsBackupQualified(Now))) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            if (c8Final && completedOrder.Count != 6) // 개수 조건 확인
                return false; // 현재 조건 불충족
            satisfied.Add(CurrentSceneId); // 현재 장면 ID 처리
            completedOrder.Add(CurrentSceneId); // 현재 장면 ID 처리
            if (sceneIndex + 1 < scenes.Length) // 장면 목록 조건 확인
            {
                sceneIndex++; // 장면 처리
                Status = FlightStoryRunStatus.Active; // 상태 값 갱신
            }
            else // 기본 조건 분기
                Status = FlightStoryRunStatus.Success; // 상태 값 갱신
            return true; // 현재 조건 충족
        }

        public bool RegisterWave(string sceneId, string waveId, int slotCount) // 슬롯 개수 처리
        {
            if (!Mutable || !FlightStoryValue.Id(sceneId) || !sceneIds.Contains(sceneId) || !FlightStoryValue.Id(waveId) || slotCount <= 0 || waves.ContainsKey(waveId)) // 웨이브 ID 조건 확인
                return false; // 현재 조건 불충족
            waves.Add(waveId, new Wave { SceneId = sceneId, Claimed = new bool[slotCount] }); // 슬롯 개수 값 구성
            return true; // 현재 조건 충족
        }

        public bool TryClaimWaveSlot(string runId, string sceneId, string waveId, int slotIndex) // 웨이브 ID 처리
        {
            if (!Mutable || !CombatStarted || runId != RunId || sceneId != CurrentSceneId || !FlightStoryValue.Id(waveId) || !waves.TryGetValue(waveId, out Wave wave) || wave.SceneId != sceneId || slotIndex < 0 || slotIndex >= wave.Claimed.Length || wave.Claimed[slotIndex]) // 현재 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            wave.Claimed[slotIndex] = true; // 슬롯 값 구성
            return true; // 현재 조건 충족
        }

        public bool RegisterEncounter(string encounterInstanceId, FlightStoryRewardClass rewardClass, bool eligible = true) // 보상 처리
        {
            if (!Mutable || !FlightStoryValue.Id(encounterInstanceId) || encounters.ContainsKey(encounterInstanceId) || !Enum.IsDefined(typeof(FlightStoryRewardClass), rewardClass)) // 보상 조건 확인
                return false; // 현재 조건 불충족
            encounters.Add(encounterInstanceId, new Encounter { RewardClass = rewardClass, Eligible = eligible && rewardClass != FlightStoryRewardClass.None }); // 보상 값 구성
            return true; // 현재 조건 충족
        }

        public bool TryResolveEncounter(string runId, string encounterInstanceId, bool safetyConfirmed) // 시도 ID 처리
        {
            if (!Mutable || runId != RunId || !safetyConfirmed || !FlightStoryValue.Id(encounterInstanceId) || !encounters.TryGetValue(encounterInstanceId, out Encounter encounter) || encounter.Resolved || (encounter.RewardClass != FlightStoryRewardClass.None && !CombatStarted)) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            encounter.Resolved = true; // 현재 임무 진행 값 갱신
            resolvedOrder.Add(encounterInstanceId); // ID 처리
            if (encounter.Eligible && RewardMode) // 보상 모드 조건 확인
            {
                switch (encounter.RewardClass) // 보상 유형 분기
                {
                    case FlightStoryRewardClass.Normal: // 일반 해당 분기
                        NormalCount++; // 일반 개수 처리
                        break; // 현재 분기 종료
                    case FlightStoryRewardClass.Elite: // 보상 해당 분기
                        EliteCount++; // 개수 처리
                        break; // 현재 분기 종료
                    case FlightStoryRewardClass.Mid: // 중간 해당 분기
                        MidCount++; // 중간 개수 처리
                        break; // 현재 분기 종료
                    case FlightStoryRewardClass.Final: // 최종 해당 분기
                        FinalCount++; // 최종 개수 처리
                        break; // 현재 분기 종료
                }
            }
            return true; // 현재 조건 충족
        }

        public bool TryProposeMissionCompletion(string missionId, IEnumerable<string> requiredSceneIds) // 필수 장면 ID 목록 처리
        {
            if ((!Mutable && Status != FlightStoryRunStatus.Success) || !FlightStoryValue.Id(missionId) || !FlightStoryValue.TryIds(requiredSceneIds, out string[] needed) || needed.Length == 0) // 필수 장면 ID 목록 조건 확인
                return false; // 현재 조건 불충족
            foreach (string id in needed) // ID 순회
            if (!satisfied.Contains(id)) // ID 조건 확인
                return false; // 현재 조건 불충족
            if (!proposedMissions.Contains(missionId)) // 임무 ID 조건 확인
                proposedMissions.Add(missionId); // 임무 ID 처리
            return true; // 현재 조건 충족
        }

        public bool Fail(FlightStoryFailureOrigin origin) // 실패 출처 처리
        {
            if (!Mutable || origin == FlightStoryFailureOrigin.None || !Enum.IsDefined(typeof(FlightStoryFailureOrigin), origin)) // 실패 출처 조건 확인
                return false; // 현재 조건 불충족
            FailureOrigin = origin; // 실패 출처 값 갱신
            Status = FlightStoryRunStatus.Failure; // 상태 값 갱신
            return true; // 현재 조건 충족
        }

        public FlightStorySettlementProposal CreateSettlementProposal() // 정산 처리
        {
            if (settledProposal != null) // 정산 조건 확인
                return settledProposal.Copy(); // 정산 결과 반환
            if (Status != FlightStoryRunStatus.Success && Status != FlightStoryRunStatus.Failure) // 시도 상태 조건 확인
                return null; // 사용 가능한 결과 없음
            bool success = Status == FlightStoryRunStatus.Success; // 시도 상태 값 구성
            bool participation = CombatStarted && RewardMode; // 보상 모드 값 구성
            bool earned = participation && FailureOrigin != FlightStoryFailureOrigin.Crash; // 실패 출처 값 구성
            return new FlightStorySettlementProposal // 정산 결과 반환
            {
                RunId = RunId, // 시도 ID 값 갱신
                StageId = StageId, // 구간 ID 값 갱신
                Success = success, // 성공 값 갱신
                CombatStarted = CombatStarted, // 전투 값 갱신
                ParticipationEligible = participation, // 현재 임무 진행 값 갱신
                AwardEarnedRewards = earned, // 현재 임무 진행 값 갱신
                FinalClear = success && earned && FinalCount > 0, // 최종 클리어 값 갱신
                FailureOrigin = FailureOrigin, // 실패 출처 값 갱신
                NormalCount = earned ? NormalCount : 0, // 일반 개수 값 갱신
                EliteCount = earned ? EliteCount : 0, // 개수 값 갱신
                MidCount = earned ? MidCount : 0, // 중간 개수 값 갱신
                FinalCount = earned ? FinalCount : 0, // 최종 개수 값 갱신
                CompletedSceneIds = success ? completedOrder.ToArray() : Array.Empty<string>(), // 완료 장면 ID 목록 값 갱신
                ProposedMissionIds = success ? proposedMissions.ToArray() : Array.Empty<string>(), // 임무 ID 목록 값 갱신
                ResolvedEncounterIds = earned ? resolvedOrder.ToArray() : Array.Empty<string>() // ID 목록 값 갱신
            };
        }

        /// <summary>출격 영수증의 영구 저장 뒤 정산 확정</summary>
        public bool MarkSettled() // 정산 처리
        {
            if (Status == FlightStoryRunStatus.Settled) // 시도 상태 조건 확인
                return true; // 현재 조건 충족
            FlightStorySettlementProposal proposal = CreateSettlementProposal(); // 정산 값 구성
            if (proposal == null) // 현재 임무 진행 조건 확인
                return false; // 현재 조건 불충족
            settledProposal = proposal.Copy(); // 정산 값 갱신
            Status = FlightStoryRunStatus.Settled; // 상태 값 갱신
            if (!proposal.Success) // 성공 조건 확인
            {
                facts.Clear(); // 클리어 처리
                satisfied.Clear(); // 클리어 처리
                completedOrder.Clear(); // 클리어 처리
                proposedMissions.Clear(); // 클리어 처리
                encounters.Clear(); // 클리어 처리
                resolvedOrder.Clear(); // 클리어 처리
                waves.Clear(); // 클리어 처리
            }
            return true; // 현재 조건 충족
        }
    }

    internal static class FlightStoryValue // 값 자료형
    {
        internal static bool Id(string value) => !string.IsNullOrWhiteSpace(value); // 값 결과 선택
        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value); // 값 결과 선택

        internal static string[] RequiredIds(IEnumerable<string> values, string parameter) // 필수 ID 목록 처리
        {
            if (!TryIds(values, out string[] result) || result.Length == 0) // 결과 조건 확인
                throw new ArgumentException("A nonempty set of unique IDs is required.", parameter); // 유효하지 않은 입력의 예외
            return result; // 결과 결과 반환
        }

        internal static bool TryIds(IEnumerable<string> values, out string[] result) // 결과 처리
        {
            var items = new List<string>(); // 현재 임무 진행 값 구성
            var unique = new HashSet<string>(StringComparer.Ordinal); // 현재 임무 진행 값 구성
            if (values != null) // 현재 임무 진행 조건 확인
            {
                foreach (string value in values) // 값 순회
                {
                    if (!Id(value) || !unique.Add(value)) // 값 조건 확인
                    {
                        result = Array.Empty<string>(); // 결과 값 갱신
                        return false; // 현재 조건 불충족
                    }
                    items.Add(value); // 값 처리
                }
            }
            result = items.ToArray(); // 결과 값 갱신
            return true; // 현재 조건 충족
        }
    }
}
