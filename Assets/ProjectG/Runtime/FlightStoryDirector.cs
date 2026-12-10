using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using System.Linq; // 컬렉션 조건 검사와 변환
using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    /// <summary>Connects authored world evidence to the pure attempt rules and the existing atomic save.</summary>
    [DefaultExecutionOrder(200)] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryDirector : MonoBehaviour // 진행 제어 자료형
    {
        private sealed class Actor // 스토리 씬 연결 자료형
        {
            internal FlightStoryCombatant Unit; // 스토리 씬 연결 값
            internal FlightStoryWave Wave; // 웨이브 값
            internal FlightStoryWavePlacement Placement; // 웨이브 값
            internal Collider ExitAirspace; // 현재 개체에 지정된 실제 이탈 공역
            internal double SpawnedAt, OutsideSince = double.NaN; // 스토리 씬 연결 값
            internal bool Defeated, Resolved, RetreatStarted; // 퇴각 값
        }

        public static FlightStoryDirector Active // 활성 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryAttempt Attempt // 스토리 씬 연결 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryManifest Manifest // 명단 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryStability Stability // 안정화 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryStability Backup // 예비 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryCatalog Catalog // 카탈로그 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryStage Stage // 구간 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightStoryPlayMode PlayMode => playMode; // 모드 결과 선택
        public string Error // 스토리 씬 연결 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public bool Ready // 스토리 씬 연결 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public double DamageTime => Math.Max(0d, Time.timeAsDouble - damageEpoch); // 피해 시각 결과 선택
        public bool Finished // 스토리 씬 연결 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public bool Failed => failed; // 실패 결과 선택
        public bool CombatSettled => receipt != null; // 전투 정산 결과 선택
        public bool NeedsReceipt => RewardEligibleMode && Attempt != null && Attempt.CombatStarted && receipt == null; // 영수증 결과 선택
        public bool FinalBossActive => actors.Any(x => x.Unit != null && x.Unit.CanThreaten && FlightStoryCombatProfiles.FindEnemy(x.Unit.ProfileId).RewardClass == "FINAL"); // 최종 활성 결과 선택
        public bool MidBossActive => actors.Any(x => x.Unit != null && x.Unit.CanThreaten && FlightStoryCombatProfiles.FindEnemy(x.Unit.ProfileId).RewardClass == "MID"); // 중간 활성 결과 선택
        public int ActiveCount => actors.Count(x => x.Unit != null && !x.Defeated && !x.Unit.HasExited); // 활성 개수 결과 선택
        public int WaveCount // 웨이브 개수 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public event Action<double> ObservationTick; // 관측 값
        public event Action<string> SceneEntered; // 장면 값

        private FlightStoryStageBinding binding; // 구간 값
        private FlightStoryStageBinding authoredTemplate; // 구간 값
        private bool usedBinding; // 스토리 씬 연결 값
        private FlightEnemyEncounter encounter; // 적 값
        private FlightPilotVitals pilot; // 조종사 값
        private FlightThreatPool pool; // 스토리 씬 연결 값
        private FlightWeapon weapon; // 스토리 씬 연결 값
        private FlightStoryPlayMode playMode; // 모드 값
        private readonly Dictionary<string, FlightStoryProtectedTarget> protections = new Dictionary<string, FlightStoryProtectedTarget>(StringComparer.Ordinal); // 보호 대상 값
        private readonly Dictionary<string, int> spawned = new Dictionary<string, int>(StringComparer.Ordinal); // 스토리 씬 연결 값
        private readonly List<Actor> actors = new List<Actor>(); // 스토리 씬 연결 값
        private readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal); // 열람 값
        private readonly HashSet<string> savedScenes = new HashSet<string>(StringComparer.Ordinal); // 장면 목록 값
        private readonly HashSet<string> cancelledWaves = new HashSet<string>(StringComparer.Ordinal); // 웨이브 목록 값
        private readonly List<string> attemptScenes = new List<string>(); // 장면 목록 값
        private FlightProgressReceipt receipt; // 진행 영수증 값
        private FlightStoryCheckpoint pendingPatch; // 대기 변경안 값
        private string pendingAdvanceScene; // 대기 장면 값
        private bool pendingSettlement, advanceRequested, stopping, failed; // 대기 정산 값
        private bool RewardEligibleMode => playMode == FlightStoryPlayMode.Story || playMode == FlightStoryPlayMode.StoryReplay; // 보상 모드 결과 선택
        private double sceneStartedAt, remainder; // 장면 값
        private double damageEpoch; // 피해 세대 값
        private bool savePaused; // 저장 값
        private float beforeSaveScale; // 저장 값
        private bool recoveryPending; // 대기 값
        private float nextRecoveryAt; // 다음 값

        internal bool Initialize(FlightStoryCatalog catalog, FlightStoryStageBinding sceneBinding, FlightEnemyEncounter owner, FlightPilotVitals pilotVitals, FlightThreatPool threatPool, FlightStoryPlayMode mode, FlightStoryStageBinding sourceTemplate = null) // 원본 처리
        {
            Catalog = catalog; // 카탈로그 값 갱신
            binding = sceneBinding; // 스토리 씬 연결 값 갱신
            authoredTemplate = sourceTemplate; // 스토리 씬 연결 값 갱신
            encounter = owner; // 스토리 씬 연결 값 갱신
            pilot = pilotVitals; // 조종사 값 갱신
            pool = threatPool; // 스토리 씬 연결 값 갱신
            playMode = mode; // 모드 값 갱신
            weapon = pilot != null ? pilot.GetComponent<FlightWeapon>() : null; // 스토리 씬 연결 값 갱신
            Error = null; // 스토리 씬 연결 값 갱신
            string[] problems = catalog?.Validate() ?? new[] { "The approved story catalog is unavailable." }; // 카탈로그 값 구성
            if (problems.Length == 0 && binding != null) // 스토리 씬 연결 조건 확인
                problems = binding.Validate(catalog); // 스토리 씬 연결 값 갱신
            if (binding == null || owner == null || pilot == null || pool == null || weapon == null || problems.Length != 0) // 조종사 조건 확인
            {
                Error = problems.Length != 0 ? string.Join("\n", problems) : "The story scene is missing required runtime references."; // 스토리 씬 연결 값 갱신
                Debug.LogError(Error, this); // 스토리 씬 연결 처리
                return false; // 현재 조건 불충족
            }
            Stage = catalog.Stage(binding.stageId); // 구간 값 갱신
            Active = this; // 활성 값 갱신
            if (!RecoverPrevious()) // 스토리 씬 연결 조건 확인
            {
                recoveryPending = true; // 대기 값 갱신
                return true; // 현재 조건 충족
            }
            RestartAttempt(); // 스토리 씬 연결 처리
            return true; // 현재 조건 충족
        }

        private void RestartAttempt() // 스토리 씬 연결 처리
        {
            ReleaseSavePause(); // 저장 처리
            ClearActors(); // 클리어 처리
            if (usedBinding) // 스토리 씬 연결 조건 확인
            {
                if (authoredTemplate == null) // 스토리 씬 연결 조건 확인
                {
                    Ready = false; // 스토리 씬 연결 값 갱신
                    Error = "재시작할 원본 장면 연결을 확인하지 못했습니다."; // 스토리 씬 연결 값 갱신
                    return; // 현재 처리 종료
                }
                binding.gameObject.SetActive(false); // 활성 처리
                Destroy(binding.gameObject); // 스토리 씬 연결 처리
                binding = Instantiate(authoredTemplate); // 스토리 씬 연결 값 갱신
            }
            usedBinding = true; // 스토리 씬 연결 값 갱신
            protections.Clear(); // 클리어 처리
            spawned.Clear(); // 클리어 처리
            savedScenes.Clear(); // 클리어 처리
            attemptScenes.Clear(); // 클리어 처리
            seen.Clear(); // 클리어 처리
            cancelledWaves.Clear(); // 클리어 처리
            receipt = null; // 영수증 값 갱신
            pendingPatch = null; // 대기 변경안 값 갱신
            pendingAdvanceScene = null; // 대기 장면 값 갱신
            pendingSettlement = false; // 대기 정산 값 갱신
            Finished = false; // 스토리 씬 연결 값 갱신
            stopping = false; // 스토리 씬 연결 값 갱신
            failed = false; // 실패 값 갱신
            advanceRequested = false; // 스토리 씬 연결 값 갱신
            WaveCount = 0; // 웨이브 개수 값 갱신
            remainder = 0; // 스토리 씬 연결 값 갱신
            damageEpoch = Time.timeAsDouble; // 피해 세대 값 갱신
            string[] ordered = FlightStoryRunPlan.RequiredScenes(Stage); // 필수 장면 목록 값 구성
            FlightStoryProgressData progress = FlightProgress.Current.StoryProgress; // 진행 데이터 값 구성
            // C8 is always rebuilt at S01. Other groups may resume only from the durable safe checkpoint.
            if (Stage.id != "ST-8-OP" && playMode != FlightStoryPlayMode.StoryReplay) // 모드 조건 확인
            {
                foreach (string missionId in Stage.missionIds) // 임무 ID 목록 순회
                {
                    FlightStoryCheckpointEntry checkpoint = progress.Checkpoints.FirstOrDefault(x => x.MissionId == missionId); // 체크포인트 진입 결과 선택
                    int index = checkpoint == null ? -1 : Array.IndexOf(ordered, checkpoint.NextSceneId); // 다음 장면 ID 값 구성
                    if (index >= 0) // 스토리 씬 연결 조건 확인
                    {
                        ordered = ordered.Skip(index).ToArray(); // 스토리 씬 연결 값 갱신
                        break; // 현재 분기 종료
                    }
                }
            }
            string runId = Guid.NewGuid().ToString("N"); // 시도 ID 값 구성
            Attempt = new FlightStoryAttempt(runId, Stage.id, ordered, playMode); // 스토리 씬 연결 값 갱신
            foreach (FlightStoryProtectionBinding p in binding.protections) // 보호 순회
                protections.Add(p.id, new FlightStoryProtectedTarget(runId, p.id, p.maximum)); // 시도 ID 처리
            PrepareManifest(); // 이번 출격의 승인 명단과 도착 상태 초기화
            if (Stage.id == "ST-8-OP") // ID 조건 확인
            {
                Stability = new FlightStoryStability(runId, binding.requiredSites); // 안정화 값 갱신
                Backup = new FlightStoryStability(runId, binding.backupSites); // 예비 값 갱신
                Stability.BeginPhase(new FlightStoryPhase(runId, "maintenance", 0, "main_route"), 0); // 시도 ID 처리
                Backup.BeginPhase(new FlightStoryPhase(runId, "backup", 0, "backup_route"), 0); // 시도 ID 처리
            }
            else // 기본 조건 분기
            {
                Stability = null; // 안정화 값 갱신
                Backup = null; // 예비 값 갱신
            }
            foreach (string sceneId in ordered) // 장면 ID 순회
            {
                FlightStorySceneBinding source = binding.Scene(sceneId); // 장면 ID 값 구성
                var facts = new List<string>(Catalog.Objective(sceneId).RequiredEvidence); // 필수 근거 값 구성
                facts.AddRange(source.readinessFacts); // 원본 처리
                if (SceneHasThreatGate(sceneId)) // 장면 존재 통과 조건 조건 확인
                    facts.Add("__threats_safe"); // 스토리 씬 연결 처리
                if (Stage.id == "ST-8-OP" && sceneId == "C08-S07") // 장면 ID 조건 확인
                    facts.AddRange(FlightStoryAttempt.FinalFacts); // 최종 처리
                Attempt.DefineScene(sceneId, new FlightStorySceneRequirements // 장면 ID 처리
                {
                    Facts = facts.Distinct().ToArray(), // 스토리 씬 연결 값 갱신
                    ProtectedTargets = Stage.id == "ST-8-OP" ? protections.Keys.ToArray() : source.protectedTargetIds, // 보호 값 갱신
                    AllArrivals = source.allArrivals || sceneId == "C08-S06" || sceneId == "C08-S07", // 스토리 씬 연결 값 갱신
                    SustainedStability = source.sustainedStability || sceneId == "C08-S05" || sceneId == "C08-S06" || sceneId == "C08-S07", // 안정화 값 갱신
                    BackupStability = sceneId == "C08-S04" // 예비 안정화 값 갱신
                });
            }
            foreach (FlightStoryWave w in Catalog.waves.Where(w => w.stageId == Stage.id && ordered.Contains(w.sceneId))) // 장면 ID 순회
            {
                Attempt.RegisterWave(w.sceneId, w.id, w.SlotCount); // 슬롯 개수 처리
                spawned.Add(w.id, 0); // ID 처리
            }
            foreach (FlightStorySceneBinding source in binding.scenes) // 장면 목록 순회
                foreach (FlightStoryEvidenceSignal signal in source.evidence) // 근거 신호 순회
                    signal?.Bind(this); // 신호 처리
            foreach (FlightStoryProtectionBinding p in binding.protections) // 보호 순회
                if (!p.body.Bind(this)) // 몸체 조건 확인
                {
                    Error = "보호 대상의 실제 판정 연결을 확인하지 못했습니다."; // 스토리 씬 연결 값 갱신
                    Ready = false; // 스토리 씬 연결 값 갱신
                    return; // 현재 처리 종료
                }
            foreach (FlightStoryArrivalGate gate in binding.arrivalGates) // 도착 통과 조건 순회
                gate?.Bind(this); // 통과 조건 처리
            foreach (FlightStoryRosterMember member in binding.GetComponentsInChildren<FlightStoryRosterMember>(true)) // 인원 순회
                member.Bind(this); // 인원 처리
            Ready = true; // 스토리 씬 연결 값 갱신
            EnterScene(); // 장면 처리
        }

        public FlightStoryProtectedTarget Protection(string id) => id != null && protections.TryGetValue(id, out FlightStoryProtectedTarget value) ? value : null; // 보호 대상 결과 선택
        public bool IsProtectionActive(string id) => Attempt != null && binding != null // 현재 출격의 보호 연결 확인
            && (Stage.id != "ST-3-1" || id != "rescue_ship" || ChapterThreeConvoy?.RescueProtectionActive == true) // 출항이 허가된 실제 구조선의 보호 활성
            && binding.protections.Any(p => p.id == id && (Stage.id == "ST-8-OP" || p.sceneIds.Contains(Attempt.CurrentSceneId))); // 현재 장면에 연결된 보호 대상
        internal FlightStoryPrologueTrial Prologue => binding == null ? null : binding.GetComponent<FlightStoryPrologueTrial>(); // 실제 프롤로그 현장과 화면 안내의 공통 참조
        internal FlightStoryChapterOneTrial ChapterOne => binding == null ? null : binding.GetComponent<FlightStoryChapterOneTrial>(); // 실제 1장 현장과 화면 안내의 공통 참조
        internal FlightStoryObservatoryTrial Observatory => binding == null ? null : binding.GetComponent<FlightStoryObservatoryTrial>(); // 관측소의 실제 방어와 후속 정찰 제어기
        internal FlightStoryChapterTwoEntry ChapterTwoEntry => binding == null ? null : binding.GetComponent<FlightStoryChapterTwoEntry>(); // 제2장 비전투 현장 목표
        internal FlightStoryChapterTwoEvacuation ChapterTwoEvacuation => binding == null ? null : binding.GetComponent<FlightStoryChapterTwoEvacuation>(); // 카르덴 저지와 양측 대피 현장
        internal FlightStoryChapterThreeConvoy ChapterThreeConvoy => binding == null ? null : binding.GetComponent<FlightStoryChapterThreeConvoy>(); // 제3장의 보급과 귀환 호위
        internal FlightStoryChapterThreeStabilization ChapterThreeStabilization => binding == null ? null : binding.GetComponent<FlightStoryChapterThreeStabilization>(); // 제3장의 안정화 설비와 관측
        internal FlightStoryChapterFourWaterway ChapterFourWaterway => binding == null ? null : binding.GetComponent<FlightStoryChapterFourWaterway>(); // 제4장의 수로 호위와 문양 조사
        internal FlightStoryChapterFourEntry ChapterFourEntry => binding == null ? null : binding.GetComponent<FlightStoryChapterFourEntry>(); // 제4장의 비전투 통과와 최초 교신
        internal static bool PlayerCombatAllowed => Active == null || Active.Stage == null || Active.AllowsPlayerCombat(); // 일반 전투와 스토리 임무의 실제 교전 허용
        internal bool CanDriveFieldObjectives => Ready && !Finished && !stopping && pendingPatch == null; // 종료와 저장 대기에 멈추는 실제 현장 작업

        private void PrepareManifest() // 승인한 명단과 빈 도착 상태 구성
        {
            Manifest = binding.expectedRoster.Length == 0 ? null : new FlightStoryManifest(Attempt.RunId, binding.expectedRoster); // 이번 출격의 동일한 대상과 목적지
            if (binding.rosterReviewed) // 제작 시 명단 검수 상태 확인
            {
                Manifest?.Seal(); // 사용자가 확인한 명단 확정
            }
        }

        internal void BeginFinalWithdrawal() // 즉시 구조와 최종 철수의 도착 기록 분리
        {
            if (CanDriveFieldObjectives && Stage.id == "ST-2-2" && Attempt.CurrentSceneId == "C02-S06") // 합의 뒤 별도 실제 대피 장면만 확인
            {
                PrepareManifest(); // 새 철수 과정에 필요한 실제 전원 도착 기록
            }
        }

        private bool AllowsPlayerCombat() // 현장 위험과 교전 여부에 따른 무기 사용 조건
        {
            if (Stage.id == "ST-4-2") // 물길 격리와 안전 조사의 사격 경계
            {
                return Attempt?.CombatStarted == true && Attempt.CurrentSceneId == "C04-S03" && ChapterFourWaterway?.ThreatPresent == true; // 실제 장어 위협이 남아 있는 호위에서만 사격 가능
            }
            if (Stage.id == "ST-3-1") // 비전투 사전 조사와 교전 이후 구조 복귀의 별도 구간
            {
                return Attempt?.CombatStarted == true && Attempt.CurrentSceneId == "C03-S04" && ChapterThreeConvoy?.ThreatsCleared != true; // 유한 갑판 위협 처리 중에만 공격 허용
            }
            if (Stage.id == "ST-3-2") // 안정화 시험의 실제 방어 구간 확인
            {
                return Attempt?.CombatStarted == true && Attempt.CurrentSceneId == "C03-S06"; // 교전 전 운용 준비와 승인 장면의 사격 차단
            }
            if (Stage.id != "ST-2-2") // 별도 사격 중단 규칙이 없는 출격
            {
                return Stage.hasCombat; // 카탈로그의 비전투 임무 유형 반영
            }
            if (Attempt?.CombatStarted != true) // 경고를 듣기 전 또는 안전 체크포인트에서 재개
            {
                return false; // 교전이 실제로 시작되기 전 공격 차단
            }
            return Attempt.CurrentSceneId == "C02-S02" // 카르덴의 압박 저지 중 무기 사용
                || Attempt.CurrentSceneId == "C02-S03" && ChapterTwoEvacuation?.RocksSecured != true; // 낙석 대응이 남은 때만 추가 무기 사용
        }

        public bool ReportEvidence(string runId, string sceneId, string factId, bool present) // 장면 ID 처리
        {
            if (!Ready || stopping || pendingPatch != null || factId == null || factId.StartsWith("__", StringComparison.Ordinal) || factId == "backup_verified" || factId == "maintenance_handoff") // 대기 변경안 조건 확인
                return false; // 현재 조건 불충족
            return Attempt.SetFact(runId, sceneId, factId, present); // 장면 ID 결과 반환
        }

        public bool ReportDeparture(string runId, string identity) => Ready && !stopping && Manifest != null && runId == Attempt.RunId && Manifest.ConfirmDeparture(runId, identity); // 시도 ID 결과 선택
        public bool ReportArrival(string runId, string identity, string destination) => Ready && !stopping && Manifest != null && runId == Attempt.RunId && Manifest.ConfirmArrival(runId, identity, destination); // 시도 ID 결과 선택
        public bool ReportSite(FlightStorySiteReport report, bool backup = false) => CanObserve(backup) && (backup ? Backup : Stability)?.Report(report, Attempt.Now) == true; // 지점 보고 결과 선택
        public bool ObserveSite(FlightStorySiteSample sample, bool backup = false) => CanObserve(backup) && Math.Abs(sample.At - Attempt.Now) < 0.000001 && (backup ? Backup : Stability)?.Sample(sample) == true; // 지점 표본 결과 선택
        public bool BeginHandoff(FlightStoryPhase capturedPhase, string site) => CanObserve(false) && Stability != null && capturedPhase.Equals(Stability.CurrentPhase) && Stability.BeginHandoff(site, Attempt.Now); // 시작 인계 결과 선택
        public bool CompleteHandoff(FlightStoryPhase capturedPhase, string site) => CanObserve(false) && Stability != null && capturedPhase.Equals(Stability.CurrentPhase) && Stability.CompleteHandoff(site, Attempt.Now); // 완료 인계 결과 선택

        private bool CanObserve(bool backup) // 예비 처리
        {
            if (!Ready || stopping || pendingPatch != null || Stage.id != "ST-8-OP") // 대기 변경안 조건 확인
                return false; // 현재 조건 불충족
            string scene = Attempt.CurrentSceneId; // 현재 장면 ID 값 구성
            return scene == "C08-S05" || scene == "C08-S06" || scene == "C08-S07" || backup && scene == "C08-S04"; // 장면 결과 반환
        }

        public bool MarkDialogueSeen(string sceneId) // 장면 ID 처리
        {
            if (!Ready || sceneId != Attempt.CurrentSceneId) // 현재 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            seen.Add(sceneId); // 장면 ID 처리
            // A read/skip flag changes no physical evidence or world state.
            return FlightProgress.Current.SaveStoryCheckpoint(new FlightStoryCheckpoint { MissionId = Catalog.Scene(sceneId).missionId, SeenScenes = new[] { sceneId }, RecollectionOnly = true }); // 장면 ID 결과 반환
        }

        public void RequestAdvance() // 스토리 씬 연결 처리
        {
            if (Ready && !Finished && !stopping) // 스토리 씬 연결 조건 확인
                advanceRequested = true; // 스토리 씬 연결 값 갱신
        }

        private void LateUpdate() // 스토리 씬 연결 처리
        {
            if (recoveryPending) // 대기 조건 확인
            {
                if (Time.unscaledTime >= nextRecoveryAt) // 다음 조건 확인
                {
                    nextRecoveryAt = Time.unscaledTime + 1f; // 다음 값 갱신
                    if (RecoverPrevious()) // 스토리 씬 연결 조건 확인
                    {
                        recoveryPending = false; // 대기 값 갱신
                        RestartAttempt(); // 스토리 씬 연결 처리
                    }
                }
                return; // 현재 처리 종료
            }
            if (!Ready || Finished || stopping) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            if (pendingPatch != null) // 대기 변경안 조건 확인
            {
                CommitPending(); // 대기 처리
                return; // 현재 처리 종료
            }
            if (Time.timeScale <= 0f) // 시각 조건 확인
                return; // 현재 처리 종료
            // All projectile/contact Updates have run before this gate. Damage wins a same-frame tie.
            if (pilot.IsDefeated || protections.Values.Any(x => x.IsFailed)) // 실패 조건 확인
            {
                Fail(FlightStoryFailureOrigin.Normal); // 실패 출처 처리
                return; // 현재 처리 종료
            }
            remainder += Time.deltaTime; // 스토리 씬 연결 값 갱신
            if (remainder >= 0.25d) // 스토리 씬 연결 조건 확인
            {
                double ticks = Math.Floor(remainder / 0.25d); // 스토리 씬 연결 값 구성
                remainder -= ticks * 0.25d; // 스토리 씬 연결 값 갱신
                Attempt.AdvanceTime(ticks * 0.25d); // 시각 처리
                // A long frame samples once; it never invents missing intermediate observations.
                ObservationTick?.Invoke(Attempt.Now); // 현재 시각 처리
            }
            SpawnDueWaves(); // 출현 웨이브 목록 처리
            UpdateActors(); // 스토리 씬 연결 처리
            string scene = Attempt.CurrentSceneId; // 현재 장면 ID 값 구성
            if (SceneHasThreatGate(scene)) // 장면 존재 통과 조건 조건 확인
                Attempt.SetFact(Attempt.RunId, scene, "__threats_safe", ThreatsSafe(scene)); // 시도 ID 처리
            if (scene == "C08-S07") // 장면 조건 확인
            {
                Attempt.SetFact(Attempt.RunId, scene, "backup_verified", Backup != null && Backup.IsBackupQualified(Attempt.Now)); // 시도 ID 값 구성
                Attempt.SetFact(Attempt.RunId, scene, "maintenance_handoff", Stability != null && Stability.IsSustainedQualified(Attempt.Now)); // 시도 ID 값 구성
            }
            if (!advanceRequested) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            advanceRequested = false; // 스토리 씬 연결 값 갱신
            if ((binding.Scene(scene).backupStability || scene == "C08-S04" || scene == "C08-S07") && (Backup == null || Backup.RunId != Attempt.RunId || !Backup.IsBackupQualified(Attempt.Now))) // 시도 ID 조건 확인
                return; // 현재 처리 종료
            FlightStoryStability check = scene == "C08-S04" ? Backup : Stability; // 안정화 값 구성
            if (!Attempt.TryAdvance(Manifest, check, protections.Values)) // 명단 조건 확인
                return; // 현재 처리 종료
            attemptScenes.Add(scene); // 장면 처리
            pendingAdvanceScene = scene; // 대기 장면 값 갱신
            bool boundary = scene == Stage.settlementScene; // 정산 장면 값 구성
            if (Stage.id == "ST-8-OP" && !boundary) // ID 조건 확인
            {
                EnterScene(); // 장면 처리
                return; // 현재 처리 종료
            }
            bool safeWrite = !Attempt.CombatStarted || receipt != null || boundary; // 영수증 값 구성
            if (!safeWrite) // 안전 조건 확인
            {
                EnterScene(); // 장면 처리
                return; // 현재 처리 종료
            }
            pendingPatch = BuildPatch(scene, boundary); // 대기 변경안 값 갱신
            pendingSettlement = boundary && Attempt.CombatStarted && receipt == null && RewardEligibleMode; // 대기 정산 값 갱신
            CommitPending(); // 대기 처리
        }

        private void SpawnDueWaves() // 출현 웨이브 목록 처리
        {
            if (receipt != null || Attempt.Status == FlightStoryRunStatus.Failure) // 시도 상태 조건 확인
                return; // 현재 처리 종료
            string scene = Attempt.CurrentSceneId; // 현재 장면 ID 값 구성
            foreach (FlightStoryWave wave in Catalog.waves.Where(x => x.stageId == Stage.id && x.sceneId == scene)) // 장면 ID 순회
            {
                if (!spawned.TryGetValue(wave.id, out int next) || next >= wave.SlotCount || Attempt.Now - sceneStartedAt < wave.offset) // 슬롯 개수 조건 확인
                    continue; // 다음 항목 진행
                if (cancelledWaves.Contains(wave.id)) // ID 조건 확인
                    continue; // 다음 항목 진행
                if (wave.id == "W_C07_02") // ID 조건 확인
                {
                    if (Manifest != null && Manifest.AllArrived) // 명단 조건 확인
                    {
                        cancelledWaves.Add(wave.id); // ID 처리
                        continue; // 다음 항목 진행
                    }
                    if (!actors.Where(x => x.Wave.id == "W_C07_01").Any() || actors.Any(x => x.Wave.id == "W_C07_01" && !x.Defeated && !HasSafeExit(x))) // 존재 안전 이탈 조건 확인
                        continue; // 다음 항목 진행
                }
                FlightStoryWavePlacement place = binding.Wave(wave.id); // ID 값 구성
                if (!Attempt.HasFact(scene, place.activationFact)) // 장면 조건 확인
                    continue; // 다음 항목 진행
                int active = actors.Count(x => x.Unit != null && x.Unit.CanThreaten); // 개수 결과 선택
                if (active >= wave.maxAlive) // 최대 생존 조건 확인
                    continue; // 다음 항목 진행
                string profileId = Expand(wave).ElementAt(next); // 설정 ID 값 구성
                FlightStoryEnemyProfile profile = FlightStoryCombatProfiles.FindEnemy(profileId); // 출현 개체의 반경과 보상 설정
                bool boss = profileId.StartsWith("B-", StringComparison.Ordinal); // 설정 ID 값 구성
                if (boss && active != 0 || !boss && actors.Any(x => x.Unit != null && x.Unit.CanThreaten && x.Unit.ProfileId.StartsWith("B-", StringComparison.Ordinal))) // 설정 ID 조건 확인
                    continue; // 다음 항목 진행
                Vector3 position = place.spawnPoints[next].position; // 실제 출현 공간의 중심
                bool separatedWave = profileId == "E-OBS" && Stage.id == "ST-1-2" || profileId == "E-SWALLOW" && Stage.id == "ST-3-1"; // 출현 위치를 공유하는 서로 다른 유한 배치
                if (separatedWave && actors.Any(actor => actor.Unit != null && !actor.Defeated && !actor.Unit.HasExited && (actor.Unit.transform.position - position).sqrMagnitude < 4f * profile.Radius * profile.Radius)) // 실제 개체 두 마리의 출현 반경 중첩 확인
                    continue; // 직전 개체가 출현 위치를 벗어날 때까지 대기
                if (wave.id != "W_C02_02" && binding.protections.Any(p => IsProtectionActive(p.id) && p.body != null && Vector3.Distance(position, p.body.transform.TransformPoint(p.body.LocalCenter)) < 20f + p.body.Radius)) // 개체 출현 보호 거리와 비공격 고정 잔해 예외
                    continue; // 다음 항목 진행
                Vector3 local = binding.stageAnchor.InverseTransformPoint(position); // 카탈로그 기준점의 상대 출현 좌표
                FlightStoryCombatant unit = FlightStoryCombatant.Create(binding.enemyTemplate, profileId, pool, pilot, binding.stageAnchor, local); // 설정 ID 값 구성
                if (unit == null) // 스토리 씬 연결 조건 확인
                    continue; // 다음 항목 진행
                unit.NeedsAttackPreview = wave.id == "W_C01_01" || wave.id == "W_C02_01"; // 저지 전에 실제 공격 방향 확인
                unit.GuardRightLane = wave.id == "W_C03_05"; // 중앙 시전 구역을 피하는 오른쪽 돌진 경로
                unit.UseSpatialAim = profileId == "E-SWALLOW" && Stage.id == "ST-3-1" // 갑판까지 내려올 수 있는 보급 호위 지상 조준
                    || (wave.id == "W_C03_04" || wave.id == "W_C03_06") && profileId == "E-AIM" // 연결부에 닿을 수 있는 고도 차의 실제 조준
                    || wave.id == "W_C04_01" && profileId == "E-EEL"; // 수로의 보호 구획에 닿을 수 있는 장어의 곡선탄 조준
                if (!Attempt.CombatStarted) // 전투 조건 확인
                {
                    string started = RewardEligibleMode ? FlightProgress.Current.BeginStory(Attempt.RunId, weapon.ActivePilot, Stage.id) : Attempt.RunId; // 시도 ID 값 구성
                    if (started != Attempt.RunId) // 시도 ID 조건 확인
                    {
                        unit.StopCombat(); // 전투 처리
                        Destroy(unit.gameObject); // 스토리 씬 연결 처리
                        Error = "참여 기록 저장을 기다리고 있습니다."; // 스토리 씬 연결 값 갱신
                        return; // 현재 처리 종료
                    }
                    Attempt.BeginCombat(Attempt.RunId); // 시도 ID 처리
                    weapon.StartFirstTask(); // 시작 처리
                }
                if (!Attempt.TryClaimWaveSlot(Attempt.RunId, scene, wave.id, next)) // 시도 ID 조건 확인
                {
                    unit.StopCombat(); // 전투 처리
                    Destroy(unit.gameObject); // 스토리 씬 연결 처리
                    continue; // 다음 항목 진행
                }
                if (next == 0) // 다음 조건 확인
                    WaveCount++; // 웨이브 개수 처리
                spawned[wave.id] = next + 1; // 다음 값 구성
                if (next < place.combatPoints.Length && place.combatPoints[next] != null) // 다음 조건 확인
                    unit.SetEntryRoute(binding.stageAnchor.InverseTransformPoint(place.combatPoints[next].position), place.entrySeconds); // 진입 초 처리
                Transform retreat = place.RetreatFor(next); // 해당 배치에서 개체가 떠날 실제 목적지
                if (retreat != null) // 현장에 연결한 이탈 위치 확인
                {
                    unit.SetRetreatRoute(binding.stageAnchor.InverseTransformPoint(retreat.position), place.retreatSeconds); // 배치의 실제 이탈 경로와 시간 적용
                }
                if (profileId == "H-ROCK") // 설정 ID 조건 확인
                    unit.ConfigureRock(wave.id == "W_C02_03", next == 0 ? 0f : 8f); // 다음 값 구성
                var actor = new Actor { Unit = unit, Wave = wave, Placement = place, ExitAirspace = place.AirspaceFor(next), SpawnedAt = Attempt.Now }; // 출현 시각과 개체별 실제 이탈 공역 등록
                actors.Add(actor); // 스토리 씬 연결 처리
                Attempt.RegisterEncounter(unit.InstanceId, RewardClass(profile.RewardClass)); // 보상 처리
                unit.Defeated += OnDefeated; // 스토리 씬 연결 값 갱신
                unit.ContactSweep += OnContact; // 스토리 씬 연결 값 갱신
                if (profile.RewardClass == "NORMAL" && RewardEligibleMode) // 보상 모드 조건 확인
                    encounter.RegisterStoryRewardSource(unit.Enemy); // 보상 원본 처리
                else // 기본 조건 분기
                    encounter.RegisterStoryCombatTarget(unit.Enemy); // 전투 대상 처리
                LimitAttackers(); // 한도 처리
            }
        }

        private void UpdateActors() // 스토리 씬 연결 처리
        {
            LimitAttackers(); // 한도 처리
            foreach (Actor actor in actors) // 스토리 씬 연결 순회
            {
                FlightStoryCombatant unit = actor.Unit; // 스토리 씬 연결 값 구성
                if (unit == null || actor.Defeated || actor.Resolved) // 스토리 씬 연결 조건 확인
                    continue; // 다음 항목 진행
                FlightStoryWavePlacement place = actor.Placement; // 웨이브 값 구성
                bool safety = place.safetyFacts.Length > 0 && place.safetyFacts.All(f => Attempt.HasFact(place.safetySceneId, f)); // 안전 결과 선택
                bool permission = string.IsNullOrWhiteSpace(place.retreatPermissionFact) || Attempt.HasFact(Attempt.CurrentSceneId, place.retreatPermissionFact); // 현재 장면 ID 값 구성
                bool timedExit = place.automaticExitSeconds > 0 && Attempt.Now - actor.SpawnedAt >= place.automaticExitSeconds; // 이탈 초 값 구성
                if (!actor.RetreatStarted && permission && (timedExit || unit.IsSuppressed && unit.ProfileId != "B-KARDEN")) // 설정 ID 조건 확인
                {
                    actor.RetreatStarted = true; // 퇴각 값 갱신
                    unit.BeginRetreat(); // 시작 퇴각 처리
                }
                bool karden = unit.ProfileId == "B-KARDEN"; // 설정 ID 값 구성
                bool outside = HasSafeExit(actor); // 존재 안전 이탈 값 구성
                if (outside) // 스토리 씬 연결 조건 확인
                {
                    if (double.IsNaN(actor.OutsideSince)) // 스토리 씬 연결 조건 확인
                        actor.OutsideSince = Attempt.Now; // 스토리 씬 연결 값 갱신
                }
                else // 기본 조건 분기
                    actor.OutsideSince = double.NaN; // 스토리 씬 연결 값 갱신
                bool safeExit = outside && Attempt.Now - actor.OutsideSince >= place.outsideHoldSeconds; // 안전 이탈 값 구성
                bool nonlethal = FlightStoryCombatProfiles.FindEnemy(unit.ProfileId).IsNonlethal; // 설정 ID 값 구성
                if (nonlethal && safety && (karden ? unit.IsSuppressed : safeExit) && protections.Values.All(x => !x.IsFailed)) // 안전 이탈 조건 확인
                    actor.Resolved = Attempt.TryResolveEncounter(Attempt.RunId, unit.InstanceId, true); // 스토리 씬 연결 값 갱신
            }
        }

        private bool HasSafeExit(Actor actor) // 존재 안전 이탈 처리
        {
            FlightStoryWavePlacement place = actor.Placement; // 웨이브 값 구성
            if (actor.Unit == null || !actor.Unit.HasExited) // 존재 조건 확인
                return false; // 현재 조건 불충족
            float radius = actor.Unit.Profile.Radius; // 반경 값 구성
            return FlightStorySpatial.ContainsSphere(actor.ExitAirspace, actor.Unit.transform.position, radius) // 실제 개체의 지정 공역 안에 전체 반경이 도착한 상태
                && place.forbiddenExitVolumes.All(x => !FlightStorySpatial.OverlapsSphere(x, actor.Unit.transform.position, radius)); // 이탈 결과 선택
        }

        private void LimitAttackers() // 한도 처리
        {
            Actor boss = actors.FirstOrDefault(x => x.Unit != null && x.Unit.CanThreaten && x.Unit.ProfileId.StartsWith("B-", StringComparison.Ordinal)); // 스토리 씬 연결 결과 선택
            int ordinary = 0; // 스토리 씬 연결 값 구성
            foreach (Actor actor in actors) // 스토리 씬 연결 순회
            {
                if (actor.Unit == null || !actor.Unit.CanThreaten) // 스토리 씬 연결 조건 확인
                    continue; // 다음 항목 진행
                bool enabled = boss != null ? actor == boss : actor.Unit.ProfileId == "H-ROCK" || ordinary++ < 2; // 설정 ID 값 구성
                actor.Unit.SetAttackEnabled(enabled); // 공격 처리
            }
        }

        private void OnDefeated(FlightStoryCombatant unit) // 스토리 씬 연결 처리
        {
            Actor actor = actors.Find(x => x.Unit == unit); // 스토리 씬 연결 결과 선택
            if (!Ready || stopping || actor == null || actor.Defeated) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            actor.Defeated = true; // 스토리 씬 연결 값 갱신
            actor.Resolved = Attempt.TryResolveEncounter(Attempt.RunId, unit.InstanceId, true); // 스토리 씬 연결 값 갱신
        }

        private void OnContact(FlightStoryCombatant source, Vector3 start, Vector3 end, float radius, int damage) // 피해 처리
        {
            if (Ready && source.CanThreaten) // 원본 조건 확인
            {
                string contactId = source.ProfileId == "H-ROCK" ? source.InstanceId + ":fall" : source.InstanceId + ":contact:" + Time.frameCount; // 후속 낙석 한 개당 한 번의 지지부 피해
                FlightStoryProtectedBody.TryIntercept(this, start, end, radius, damage, contactId); // 실제 보호 몸체와의 접촉 판정
            }
        }

        private bool SceneHasThreatGate(string scene) // 장면 존재 통과 조건 처리
        {
            return Catalog.waves.Any(w => w.stageId == Stage.id && w.sceneId == scene && scene != "C07-S05") || scene == "C07-S06"; // 장면 ID 결과 반환
        }

        internal bool IsCurrentWaveResolved(string waveId) // 실제 현장 목표에서 사용하는 웨이브 종료 판정
        {
            if (!Ready || Finished || stopping) // 유효한 현재 출격 상태
            {
                return false; // 미확정 웨이브 조건
            }
            FlightStoryWave wave = Catalog.waves.FirstOrDefault(item => item.id == waveId && item.stageId == Stage.id && item.sceneId == Attempt.CurrentSceneId); // 현재 구간과 장면의 유한 배치
            return wave != null && spawned.TryGetValue(wave.id, out int count) && count == wave.SlotCount // 모든 실제 슬롯이 만들어진 상태
                && actors.Where(actor => actor.Wave.id == wave.id).All(actor => actor.Unit != null && (actor.Defeated || actor.Resolved || actor.Unit.ProfileId == "H-ROCK" && actor.Unit.IsSuppressed || HasSafeExit(actor))); // 처치·낙석 제거·검증한 안전 이탈
        }

        internal bool HasCurrentWaveSpawned(string waveId) // 실제 유한 배치의 전체 출현 확인
        {
            FlightStoryWave wave = Catalog.waves.FirstOrDefault(item => item.id == waveId && item.stageId == Stage.id && item.sceneId == Attempt.CurrentSceneId); // 현재 장면에 속한 유한 웨이브
            return CanDriveFieldObjectives && wave != null && spawned.TryGetValue(waveId, out int count) && count == wave.SlotCount; // 현재 시도에 개체가 실제 모두 출현한 결과
        }

        internal FlightStoryCombatant CurrentCombatant(string profileId) // 현재 출격에 남아 있는 지정 개체
        {
            return actors.FirstOrDefault(actor => actor.Unit != null && !actor.Defeated && !actor.Unit.HasExited && actor.Unit.ProfileId == profileId)?.Unit; // 실제 저지 뒤에도 남은 몸체
        }

        internal bool IsCurrentWaveSuppressed(string waveId) // 실제 교전에서 비살상 저지가 끝난 상태
        {
            return Ready && !Finished && !stopping && actors.Any(actor => actor.Wave.id == waveId && actor.Wave.sceneId == Attempt.CurrentSceneId && actor.Unit != null && actor.Unit.IsSuppressed); // 현재 장면의 실제 저지 게이지 결과
        }

        internal bool HasCurrentWavePreview(string waveId) // 현재 배치가 실제 사격 방향을 표시한 상태
        {
            return Ready && !Finished && !stopping && actors.Any(actor => actor.Wave.id == waveId && actor.Wave.sceneId == Attempt.CurrentSceneId && actor.Unit != null && actor.Unit.HasAttackPreview); // 다른 구간이나 이전 개체의 예고 제외
        }

        internal bool CanReleaseNextWave(string previousFact, string nextFact, int maxAlive) // 현재 교전의 다음 유한 배치 조건
        {
            if (!CanDriveFieldObjectives || actors.Count == 0) // 실제로 시작하지 않은 교전이나 정산 확인
            {
                return false; // 유한 배치의 사전 진행 차단
            }
            string scene = Attempt.CurrentSceneId; // 실제 교전이 이어지는 장면
            FlightStoryWave previous = Catalog.waves.FirstOrDefault(w => w.stageId == Stage.id && w.sceneId == scene && binding.Wave(w.id).activationFact == previousFact); // 실제로 모두 발행돼야 하는 직전 배치
            FlightStoryWave next = Catalog.waves.FirstOrDefault(w => w.stageId == Stage.id && w.sceneId == scene && binding.Wave(w.id).activationFact == nextFact); // 해당 출격의 최소 경과 시간을 가진 다음 배치
            return previous != null && next != null && spawned.TryGetValue(previous.id, out int count) && count == previous.SlotCount // 직전 배치 슬롯 전원의 실제 출현
                && Attempt.Now - actors[0].SpawnedAt >= next.offset // 실제 첫 교전 기준의 지정 경과 시간
                && ActiveCount <= maxAlive; // 이탈 중인 개체까지 포함한 실제 출현 한도
        }

        internal bool AreCurrentWavesSafe() => CanDriveFieldObjectives && SceneHasThreatGate(Attempt.CurrentSceneId) && ThreatsSafe(Attempt.CurrentSceneId); // 현재 유한 웨이브의 실제 처치 또는 외곽 이탈

        internal bool HasThreatNear(Vector3 center, float radius, Vector3 forward) // 보호 구역에 들어온 개체와 실제 비행 중 적탄 확인
        {
            foreach (Actor actor in actors) // 현재 출격에 등록된 실제 접근 개체
            {
                if (actor.Unit != null && actor.Unit.CanThreaten && FlightStorySpatial.OverlapsDefenseArea(center, radius, forward, actor.Unit.transform.position, actor.Unit.Profile.Radius)) // 접근 개체의 실제 반경과 위치
                {
                    return true; // 보호 작업을 일시 중지할 현재 위협
                }
            }
            return pool.HasStoryThreatNear(center, radius, forward); // 이미 발사된 현재 임무 탄도 확인
        }

        private bool ThreatsSafe(string scene) // 장면 처리
        {
            FlightStoryWave[] required = Catalog.waves.Where(w => w.stageId == Stage.id && w.sceneId == scene).ToArray(); // 웨이브 목록 결과 선택
            if (required.Any(w => !cancelledWaves.Contains(w.id) && (!spawned.TryGetValue(w.id, out int n) || n != w.SlotCount))) // 슬롯 개수 조건 확인
                return false; // 현재 조건 불충족
            IEnumerable<Actor> relevant = actors.Where(x => x.Wave.sceneId == scene || x.Placement.safetySceneId == scene); // 스토리 씬 연결 결과 선택
            foreach (Actor actor in relevant) // 스토리 씬 연결 순회
            {
                if (actor.Unit == null) // 스토리 씬 연결 조건 확인
                    return false; // 현재 조건 불충족
                if (scene == "C02-S02" && actor.Unit.ProfileId == "B-KARDEN") // 설정 ID 조건 확인
                {
                    if (!actor.Unit.IsSuppressed) // 스토리 씬 연결 조건 확인
                        return false; // 현재 조건 불충족
                    continue; // 다음 항목 진행
                }
                if (actor.Unit.ProfileId == "H-ROCK") // 설정 ID 조건 확인
                {
                    if (!actor.Unit.IsSuppressed && !actor.Defeated) // 스토리 씬 연결 조건 확인
                        return false; // 현재 조건 불충족
                    continue; // 다음 항목 진행
                }
                if (FlightStoryCombatProfiles.FindEnemy(actor.Unit.ProfileId).IsNonlethal) // 설정 ID 조건 확인
                {
                    if (!actor.Resolved) // 스토리 씬 연결 조건 확인
                        return false; // 현재 조건 불충족
                }
                else if (!actor.Defeated && !HasSafeExit(actor)) // 존재 안전 이탈 조건 확인
                    return false; // 현재 조건 불충족
            }
            return true; // 현재 조건 충족
        }

        private FlightStoryCheckpoint BuildPatch(string completedScene, bool segment) // 완료 장면 처리
        {
            FlightStoryProgressData old = FlightProgress.Current.StoryProgress; // 진행 데이터 값 구성
            var completed = new HashSet<string>(old.SceneEvents, StringComparer.Ordinal); // 장면 이벤트 값 구성
            foreach (string scene in attemptScenes) // 장면 목록 순회
                completed.Add(Catalog.Objective(scene).completionEvent); // 완료 이벤트 처리
            var missions = new HashSet<string>(old.CompletedMissions, StringComparer.Ordinal); // 완료 임무 목록 값 구성
            foreach (string id in Stage.missionIds) // 임무 ID 목록 순회
                if (Catalog.Mission(id).sceneIds.Where(s => s != "E-S05").All(s => completed.Contains(Catalog.Objective(s).completionEvent))) // 완료 이벤트 조건 확인
                    missions.Add(id); // ID 처리
            string[] newMissions = missions.Where(x => !old.CompletedMissions.Contains(x)).ToArray(); // 임무 목록 결과 선택
            bool chapterComplete = Catalog.missions.Where(m => m.chapter == Stage.chapter).All(m => missions.Contains(m.id)); // 장 완료 결과 선택
            bool done = Attempt.Status == FlightStoryRunStatus.Success; // 시도 상태 값 구성
            return new FlightStoryCheckpoint // 체크포인트 결과 반환
            {
                MissionId = Catalog.Scene(completedScene).missionId, // 임무 ID 값 갱신
                NextSceneId = done ? null : Attempt.CurrentSceneId, // 다음 장면 ID 값 갱신
                SeenScenes = seen.ToArray(), // 열람 장면 목록 값 갱신
                SceneEvents = attemptScenes.Select(s => Catalog.Objective(s).completionEvent).ToArray(), // 장면 이벤트 결과 선택
                Records = attemptScenes.Select(s => Catalog.Objective(s).record).ToArray(), // 장면 목록 결과 선택
                CompletedMissions = Stage.id == "ST-8-OP" && segment ? Stage.missionIds : newMissions, // 완료 임무 목록 값 갱신
                CompletedChapters = chapterComplete ? new[] { Stage.chapter } : Array.Empty<string>(), // 완료 값 갱신
                CompletedSegments = segment ? new[] { Stage.id } : Array.Empty<string>(), // 완료 값 갱신
                OperationClear = Stage.id == "ST-8-OP" && segment, // 작전 클리어 값 갱신
                RecollectionOnly = playMode == FlightStoryPlayMode.Recollection || playMode == FlightStoryPlayMode.Practice // 회상 값 갱신
            };
        }

        private void CommitPending() // 대기 처리
        {
            if (pendingPatch == null) // 대기 변경안 조건 확인
                return; // 현재 처리 종료
            bool committed; // 스토리 씬 연결 처리
            if (pendingSettlement) // 대기 정산 조건 확인
            {
                FlightBroomCatalog equipment = weapon.GetComponent<FlightBroomEquipment>()?.Catalog; // 카탈로그 값 구성
                receipt = FlightProgress.Current.CompleteStory(Attempt.RunId, true, weapon.FirstTaskReady, Attempt.NormalCount, Attempt.EliteCount, Attempt.MidCount > 0, Attempt.FinalCount > 0, equipment, pendingPatch); // 영수증 값 갱신
                committed = receipt != null; // 스토리 씬 연결 값 갱신
            }
            else // 기본 조건 분기
                committed = FlightProgress.Current.SaveStoryCheckpoint(pendingPatch); // 스토리 씬 연결 값 갱신
            if (!committed) // 스토리 씬 연결 조건 확인
            {
                Error = "진행 기록을 저장하지 못했습니다. 같은 결과로 다시 저장을 시도합니다."; // 스토리 씬 연결 값 갱신
                PauseActors(); // 스토리 씬 연결 처리
                if (!savePaused) // 저장 조건 확인
                {
                    beforeSaveScale = Time.timeScale; // 저장 값 갱신
                    Time.timeScale = 0f; // 시각 값 갱신
                    savePaused = true; // 저장 값 갱신
                }
                return; // 현재 처리 종료
            }
            ReleaseSavePause(); // 저장 처리
            foreach (string scene in attemptScenes) // 장면 목록 순회
                savedScenes.Add(scene); // 장면 처리
            pendingPatch = null; // 대기 변경안 값 갱신
            pendingSettlement = false; // 대기 정산 값 갱신
            Error = null; // 스토리 씬 연결 값 갱신
            if (receipt != null) // 영수증 조건 확인
            {
                PauseActors(); // 스토리 씬 연결 처리
                weapon.StopFirstTask(); // 스토리 씬 연결 처리
            }
            if (Attempt.Status == FlightStoryRunStatus.Success) // 시도 상태 조건 확인
            {
                Finished = true; // 스토리 씬 연결 값 갱신
                Attempt.MarkSettled(); // 정산 처리
                encounter.StoryFinished(); // 스토리 씬 연결 처리
            }
            else // 기본 조건 분기
                EnterScene(); // 장면 처리
        }

        private void EnterScene() // 장면 처리
        {
            if (Attempt.Status == FlightStoryRunStatus.Success) // 시도 상태 조건 확인
                return; // 현재 처리 종료
            sceneStartedAt = Attempt.Now; // 장면 값 갱신
            pendingAdvanceScene = null; // 대기 장면 값 갱신
            if (Attempt.CurrentSceneId == "C08-S04") // 현재 장면 ID 조건 확인
                Backup.BeginPhase(new FlightStoryPhase(Attempt.RunId, "backup_transition", 1, "backup_route"), Attempt.Now); // 시도 ID 처리
            if (Attempt.CurrentSceneId == "C08-S05") // 현재 장면 ID 조건 확인
                Stability.BeginPhase(new FlightStoryPhase(Attempt.RunId, "maintenance_handoff", 1, "main_route"), Attempt.Now); // 시도 ID 처리
            SceneEntered?.Invoke(Attempt.CurrentSceneId); // 현재 장면 ID 처리
        }

        internal FlightProgressReceipt Conclude(bool success, FlightStoryFailureOrigin origin = FlightStoryFailureOrigin.Abandon) // 실패 출처 처리
        {
            if (receipt != null) // 영수증 조건 확인
                return receipt; // 영수증 결과 반환
            if (Attempt == null) // 스토리 씬 연결 조건 확인
                return null; // 사용 가능한 결과 없음
            if (origin == FlightStoryFailureOrigin.Crash) // 실패 출처 조건 확인
            {
                Fail(origin); // 출처 처리
                pendingPatch = null; // 대기 변경안 값 갱신
                pendingSettlement = false; // 대기 정산 값 갱신
                if (RewardEligibleMode && Attempt.CombatStarted && FlightProgress.Current.PendingId == Attempt.RunId) // 시도 ID 조건 확인
                    receipt = FlightProgress.Current.Recover(); // 영수증 값 갱신
                if (receipt != null) // 영수증 조건 확인
                    Attempt.MarkSettled(); // 정산 처리
                ReleaseSavePause(); // 저장 처리
                return receipt; // 영수증 결과 반환
            }
            if (pendingPatch != null && pendingSettlement) // 대기 정산 조건 확인
            {
                CommitPending(); // 대기 처리
                return receipt; // 영수증 결과 반환
            }
            if (success) // 성공 조건 확인
            {
                if (pendingPatch != null) // 대기 변경안 조건 확인
                    CommitPending(); // 대기 처리
                return receipt; // 영수증 결과 반환
            }
            Fail(origin); // 출처 처리
            if (!Attempt.CombatStarted || !RewardEligibleMode) // 보상 모드 조건 확인
                return null; // 사용 가능한 결과 없음
            FlightBroomCatalog equipment = weapon.GetComponent<FlightBroomEquipment>()?.Catalog; // 카탈로그 값 구성
            receipt = FlightProgress.Current.CompleteStory(Attempt.RunId, false, weapon.FirstTaskReady, Attempt.NormalCount, Attempt.EliteCount, Attempt.MidCount > 0, Attempt.FinalCount > 0, equipment, null); // 영수증 값 갱신
            if (receipt != null) // 영수증 조건 확인
            {
                Attempt.MarkSettled(); // 정산 처리
                weapon.StopFirstTask(); // 스토리 씬 연결 처리
                pendingPatch = null; // 대기 변경안 값 갱신
                ReleaseSavePause(); // 저장 처리
            }
            else // 기본 조건 분기
                Error = "정산 저장을 기다리고 있습니다. 재시도 전에 저장 상태를 확인하세요."; // 스토리 씬 연결 값 갱신
            return receipt; // 영수증 결과 반환
        }

        internal bool RestartStory() // 스토리 씬 연결 처리
        {
            if (recoveryPending) // 대기 조건 확인
                return false; // 현재 조건 불충족
            Conclude(false, FlightStoryFailureOrigin.Retry); // 실패 출처 처리
            if (NeedsReceipt) // 영수증 조건 확인
                return false; // 현재 조건 불충족
            RestartAttempt(); // 스토리 씬 연결 처리
            return true; // 현재 조건 충족
        }

        private void Fail(FlightStoryFailureOrigin origin) // 실패 출처 처리
        {
            if (receipt == null) // 영수증 조건 확인
                Attempt.Fail(origin); // 출처 처리
            failed = true; // 실패 값 갱신
            stopping = true; // 스토리 씬 연결 값 갱신
            StopActors(); // 스토리 씬 연결 처리
            encounter.StoryStopped(); // 스토리 씬 연결 처리
        }

        internal void StopStory() // 스토리 씬 연결 처리
        {
            stopping = true; // 스토리 씬 연결 값 갱신
            StopActors(); // 스토리 씬 연결 처리
        }

        private void StopActors() // 스토리 씬 연결 처리
        {
            foreach (Actor actor in actors) // 스토리 씬 연결 순회
            if (actor.Unit != null) // 스토리 씬 연결 조건 확인
                actor.Unit.StopCombat(); // 전투 처리
            pool.ReturnAll(); // 스토리 씬 연결 처리
        }

        private void PauseActors() // 스토리 씬 연결 처리
        {
            foreach (Actor actor in actors) // 스토리 씬 연결 순회
            if (actor.Unit != null) // 스토리 씬 연결 조건 확인
                actor.Unit.SetAttackEnabled(false); // 공격 처리
            pool.ReturnAll(); // 스토리 씬 연결 처리
        }

        private void ClearActors() // 클리어 처리
        {
            foreach (Actor actor in actors) // 스토리 씬 연결 순회
            {
                if (actor.Unit == null) // 스토리 씬 연결 조건 확인
                    continue; // 다음 항목 진행
                actor.Unit.Defeated -= OnDefeated; // 스토리 씬 연결 값 갱신
                actor.Unit.ContactSweep -= OnContact; // 스토리 씬 연결 값 갱신
                if (encounter != null) // 스토리 씬 연결 조건 확인
                    encounter.UnregisterStoryRewardSource(actor.Unit.Enemy); // 보상 원본 처리
                actor.Unit.StopCombat(); // 전투 처리
                Destroy(actor.Unit.gameObject); // 스토리 씬 연결 처리
            }
            actors.Clear(); // 클리어 처리
        }

        public void CopyPositions(List<Vector3> destination) // 목적지 처리
        {
            destination.Clear(); // 클리어 처리
            foreach (Actor actor in actors) // 스토리 씬 연결 순회
            if (actor.Unit != null && !actor.Defeated && !actor.Unit.HasExited) // 존재 조건 확인
                destination.Add(actor.Unit.transform.position); // 목적지 처리
        }

        private void OnDestroy() // 스토리 씬 연결 처리
        {
            ReleaseSavePause(); // 저장 처리
            if (Active == this) // 활성 조건 확인
                Active = null; // 활성 값 갱신
            ClearActors(); // 클리어 처리
            if (binding != null) // 스토리 씬 연결 조건 확인
            {
                binding.gameObject.SetActive(false); // 활성 처리
                Destroy(binding.gameObject); // 스토리 씬 연결 처리
            }
        }

        private void ReleaseSavePause() // 저장 처리
        {
            if (!savePaused) // 저장 조건 확인
                return; // 현재 처리 종료
            Time.timeScale = beforeSaveScale; // 시각 값 갱신
            savePaused = false; // 저장 값 갱신
        }

        private bool RecoverPrevious() // 스토리 씬 연결 처리
        {
            if (string.IsNullOrEmpty(FlightProgress.Current.PendingId)) // 대기 ID 조건 확인
            {
                Error = null; // 스토리 씬 연결 값 갱신
                return true; // 현재 조건 충족
            }
            if (FlightProgress.Current.Recover() != null) // 현재 조건 확인
            {
                Error = null; // 스토리 씬 연결 값 갱신
                return true; // 현재 조건 충족
            }
            Error = "이전 출격 기록 복구를 기다리고 있습니다."; // 스토리 씬 연결 값 갱신
            return false; // 현재 조건 불충족
        }

        private static IEnumerable<string> Expand(FlightStoryWave wave) // 웨이브 처리
        {
            foreach (FlightStoryEnemySlot slot in wave.composition) // 적 슬롯 순회
            for (int n = 0; n < slot.count; n++) // 개수 순회
                yield return slot.enemy; // 적 처리
        }

        private static FlightStoryRewardClass RewardClass(string value) // 값 처리
        {
            switch (value) // 값 유형 분기
            {
                case "NORMAL": // 스토리 씬 연결 해당 분기
                    return FlightStoryRewardClass.Normal; // 일반 결과 반환
                case "ELITE": // 스토리 씬 연결 해당 분기
                    return FlightStoryRewardClass.Elite; // 보상 결과 반환
                case "MID": // 스토리 씬 연결 해당 분기
                    return FlightStoryRewardClass.Mid; // 중간 결과 반환
                case "FINAL": // 스토리 씬 연결 해당 분기
                    return FlightStoryRewardClass.Final; // 최종 결과 반환
                default: // 스토리 씬 연결 해당 분기
                    return FlightStoryRewardClass.None; // 보상 결과 반환
            }
        }
    }
}
