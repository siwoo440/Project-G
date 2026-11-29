using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using System.Globalization; // 기본 코드 참조
using System.Linq; // 컬렉션 조건 검사와 변환
using System.Text.RegularExpressions; // 기본 코드 참조
using UnityEditor; // 기본 코드 참조
using UnityEngine; // 기본 코드 참조

namespace ProjectG.EditorTools // 프로젝트 G 실행 영역
{
    /// <summary>Creates an intentionally incomplete scene-authoring handoff from the approved catalog.</summary>
    public sealed partial class FlightStoryAuthoringTools : EditorWindow // 유효 구간 자료형
    {
        private const string ResourcePath = "Story/ProjectGStory"; // 스토리 씬 연결 값
        private const string BindingFolder = "Assets/ProjectG/Resources/StoryBindings"; // 스토리 씬 연결 값
        private const string Number = @"[+-]?(?:\d+(?:\.\d+)?|\.\d+)"; // 스토리 씬 연결 값
        private static readonly Regex PointPattern = new Regex(@"\(\s*(?<x>" + Number + @")\s*,\s*(?<y>" + Number + @")\s*,\s*(?<z>" + Number + @")\s*\)", RegexOptions.CultureInvariant); // 좌표 패턴 값
        private static readonly Regex EntryPattern = new Regex(@"(?<seconds>\d+(?:\.\d+)?)\s*초\s*(?:진입\s*후|동안)", RegexOptions.CultureInvariant); // 진입 패턴 값
        private static readonly string[] C8Protection = { "evacuation_ship", "local_group", "work_platform" }; // 보호 값
        private static readonly string[] C8FinalFacts = { "management_route_open", "local_closure_verified", "crosscheck_complete", "commander_approved" }; // 최종 값

        [SerializeField] private int selectedStage; // 데이터 변환 및 형식 선언
        [SerializeField] private FlightEnemy enemyTemplate; // 데이터 변환 및 형식 선언
        private FlightStoryCatalog catalog; // 카탈로그 값
        private string[] catalogErrors = Array.Empty<string>(); // 카탈로그 값
        private string[] report = Array.Empty<string>(); // 보고 값
        private Vector2 scroll; // 스토리 씬 연결 값
        private bool showSource = true; // 원본 값

        [MenuItem("Project G/Story/Authoring")] // 데이터 변환 및 형식 선언
        public static void Open() => GetWindow<FlightStoryAuthoringTools>("Story Authoring"); // 스토리 씬 연결 결과 선택

        private void OnEnable() => LoadCatalog(); // 스토리 씬 연결 결과 선택

        private void LoadCatalog() // 카탈로그 처리
        {
            catalog = null; // 카탈로그 값 갱신
            try // 스토리 씬 연결 처리
            {
                TextAsset asset = Resources.Load<TextAsset>(ResourcePath); // 스토리 씬 연결 값 구성
                if (asset == null) // 스토리 씬 연결 조건 확인
                {
                    catalogErrors = new[] { "Missing Resources/Story/ProjectGStory.json." }; // 카탈로그 값 갱신
                    return; // 현재 처리 종료
                }
                catalog = JsonUtility.FromJson<FlightStoryCatalog>(asset.text); // 카탈로그 값 갱신
                catalogErrors = catalog == null ? new[] { "The catalog could not be decoded." } : catalog.Validate(); // 카탈로그 값 갱신
                selectedStage = Mathf.Clamp(selectedStage, 0, Math.Max(0, (catalog?.stages?.Length ?? 0) - 1)); // 구간 값 갱신
            }
            catch (Exception exception) { catalogErrors = new[] { "Catalog load failed: " + exception.Message }; } // 카탈로그 값 구성
        }

        private void OnGUI() // 스토리 씬 연결 처리
        {
            EditorGUILayout.HelpBox("Authoring draft only. Generated signals have no producers; geometry, manifests and site sets require real scene authoring. Generation never approves a playable stage.", MessageType.Info); // 유형 처리
            if (GUILayout.Button("Reload and validate catalog")) // 스토리 씬 연결 조건 확인
                LoadCatalog(); // 카탈로그 처리
            foreach (string error in catalogErrors) // 카탈로그 순회
                EditorGUILayout.HelpBox(error, MessageType.Error); // 유형 처리
            if (catalog == null || catalogErrors.Length != 0) // 카탈로그 조건 확인
                return; // 현재 처리 종료

            selectedStage = EditorGUILayout.Popup("Flow group (30)", selectedStage, catalog.stages.Select(x => x.id + " — " + x.title).ToArray()); // 구간 목록 결과 선택
            FlightStoryStage stage = catalog.stages[selectedStage]; // 구간 값 구성
            enemyTemplate = (FlightEnemy)EditorGUILayout.ObjectField("Enemy template (prefab)", enemyTemplate, typeof(FlightEnemy), false); // 적 값 갱신
            if (stage.hasCombat && enemyTemplate == null) // 존재 전투 조건 확인
                EditorGUILayout.HelpBox("Select an existing FlightEnemy prefab asset, or bind a real template later. No enemy template is synthesized.", MessageType.Warning); // 예고 처리
            string path = BindingFolder + "/" + stage.id + ".prefab"; // ID 값 구성
            EditorGUILayout.SelectableLabel(path, GUILayout.Height(EditorGUIUtility.singleLineHeight)); // 스토리 씬 연결 처리
            bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null || System.IO.File.Exists(path); // 스토리 씬 연결 값 구성
            using (new EditorGUI.DisabledScope(exists || EditorApplication.isPlayingOrWillChangePlaymode)) // 기본 코드 참조
                if (GUILayout.Button("Create new authoring root and prefab")) // 스토리 씬 연결 조건 확인
                    Create(stage, false); // 구간 처리
            if (exists) // 스토리 씬 연결 조건 확인
            {
                EditorGUILayout.HelpBox("This prefab already exists. Creation will not replace it. Select it for validation, or explicitly choose the overwrite action below.", MessageType.Warning); // 예고 처리
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode)) // 기본 코드 참조
                    if (GUILayout.Button("Overwrite existing prefab with a fresh authoring draft…") && EditorUtility.DisplayDialog("Overwrite story authoring prefab?", path + "\nExisting authored bindings will be replaced with an incomplete generated draft.", "Overwrite this prefab", "Cancel")) // 스토리 씬 연결 조건 확인
                        Create(stage, true); // 구간 처리
            }
            if (GUILayout.Button("Validate Selected")) // 스토리 씬 연결 조건 확인
                ValidateSelected(); // 스토리 씬 연결 처리
            scroll = EditorGUILayout.BeginScrollView(scroll); // 스토리 씬 연결 값 갱신
            foreach (string item in report) // 보고 순회
                EditorGUILayout.HelpBox(item, MessageType.Warning); // 예고 처리
            showSource = EditorGUILayout.Foldout(showSource, "Approved source coordinates, exits and authoring requirements", true); // 원본 값 갱신
            if (showSource) // 원본 조건 확인
                DrawSource(stage); // 구간 처리
            EditorGUILayout.EndScrollView(); // 종료 처리
        }

        private void DrawSource(FlightStoryStage stage) // 구간 처리
        {
            EditorGUILayout.LabelField("Catalog source", EditorStyles.boldLabel); // 스토리 씬 연결 처리
            EditorGUILayout.SelectableLabel(catalog.sourceUrl ?? string.Empty, EditorStyles.wordWrappedLabel, GUILayout.Height(36)); // 원본 처리
            foreach (FlightStoryArena arena in catalog.arenas.Where(x => x.stageId == stage.id)) // 구간 ID 순회
                SourceText(arena.id + " — " + arena.title, "Scenes: " + arena.scenes + "\nVolume: " + arena.volume + "\nEntry: " + arena.entryPoints + "\nProtected targets: " + arena.protectedTargets + "\nPlacement: " + arena.placement + "\nTransform: " + arena.transformRules + "\nSafety: " + arena.safety + "\nCompletion: " + arena.completionNotes); // 완료 처리
            foreach (FlightStoryWave wave in catalog.waves.Where(x => x.stageId == stage.id)) // 구간 ID 순회
            {
                var todos = new List<string>(); // 스토리 씬 연결 값 구성
                ReadCoordinates(wave, todos); // 웨이브 처리
                SourceText(wave.id + " — " + wave.sceneId, "Slots: " + string.Join(", ", wave.composition.Select(x => x.enemy + " × " + x.count)) + "\nTrigger: " + wave.trigger + "\nSpawn / approach:\n" + wave.spawn + "\nExit:\n" + wave.exit + "\nGoal:\n" + wave.goal + "\nNotes:\n" + wave.notes); // 장면 ID 결과 선택
                foreach (string todo in todos) // 스토리 씬 연결 순회
                    EditorGUILayout.HelpBox(todo, MessageType.Warning); // 예고 처리
            }
            foreach (FlightStoryNumericGoal goal in catalog.numericGoals.Where(x => x.stageId == stage.id)) // 구간 ID 순회
                SourceText(goal.id + " — " + goal.sceneId, "Protection: " + goal.protectedTarget + "\nBudget: " + (goal.hasDurability ? goal.durability.ToString(CultureInfo.InvariantCulture) : "No new budget") + "\nSuccess:\n" + goal.success + "\nWait:\n" + goal.wait + "\nNotes:\n" + goal.notes); // 존재 내구 처리
        }

        private static void SourceText(string title, string text) // 제목 처리
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel); // 제목 처리
            float height = EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(text), Math.Max(240, EditorGUIUtility.currentViewWidth - 50)); // 현재 값 구성
            EditorGUILayout.SelectableLabel(text, EditorStyles.wordWrappedLabel, GUILayout.Height(height + 8)); // 스토리 씬 연결 처리
        }

        private void Create(FlightStoryStage stage, bool overwrite) // 구간 처리
        {
            string path = BindingFolder + "/" + stage.id + ".prefab"; // ID 값 구성
            if (!overwrite && (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null || System.IO.File.Exists(path))) // 스토리 씬 연결 조건 확인
            {
                report = new[] { "Creation stopped: the prefab already exists. Use the explicit overwrite button." }; // 보고 값 갱신
                return; // 현재 처리 종료
            }
            if (catalog.Validate().Length != 0) // 카탈로그 조건 확인
            {
                report = catalog.Validate(); // 보고 값 갱신
                return; // 현재 처리 종료
            }
            var notes = new List<string>(); // 스토리 씬 연결 값 구성
            var root = new GameObject(stage.id + "_AUTHORING_REQUIRED"); // ID 값 구성
            Undo.RegisterCreatedObjectUndo(root, "Create story authoring draft"); // 스토리 씬 연결 처리
            try // 스토리 씬 연결 처리
            {
                FlightStoryStageBinding binding = BuildDraft(root, stage, notes); // 제작 도구와 배치가 공유하는 초안
                EnsureFolder(BindingFolder); // 스토리 씬 연결 처리
                GameObject saved = PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.UserAction); // 모드 값 구성
                if (saved == null) // 스토리 씬 연결 조건 확인
                    throw new InvalidOperationException("Unity did not save the authoring prefab."); // 유효하지 않은 입력의 예외
                Selection.activeGameObject = root; // 활성 값 갱신
                EditorGUIUtility.PingObject(saved); // 스토리 씬 연결 처리
                EditorUtility.SetDirty(binding); // 스토리 씬 연결 처리
                report = new[] { "Saved authoring draft: " + path + ". The selected scene root is editable; apply later changes to the prefab explicitly." } // 보고 값 갱신
                    .Concat(notes).Concat(ValidationReport(binding)).Distinct().ToArray(); // 보고 처리
            }
            catch (Exception exception) // 스토리 씬 연결 처리
            {
                report = new[] { "Generation failed: " + exception.Message + ". The scene draft remains selected for inspection; no readiness was granted." }; // 보고 값 갱신
                Selection.activeGameObject = root; // 활성 값 갱신
            }
        }

        private FlightStoryStageBinding BuildDraft(GameObject root, FlightStoryStage stage, List<string> notes) // 실제 제작과 배치의 공통 조립
        {
            FlightStoryStageBinding binding = root.AddComponent<FlightStoryStageBinding>(); // 씬 연결 루트의 실제 구성
            binding.stageId = stage.id; // 현재 제작하는 구간 ID
            binding.stageAnchor = Child(root.transform, "StageAnchor", Vector3.zero); // 전장 좌표의 지역 기준
            binding.enemyTemplate = enemyTemplate; // 제작자가 지정한 지속 에셋
            binding.spatialSafetyReviewed = false; // 배치 검수 전 출격 제한
            binding.rosterReviewed = false; // 인원 검수 전 출격 제한
            binding.expectedRoster = Array.Empty<FlightStoryManifestEntry>(); // 승인된 인원 배치 자리
            binding.arrivalGates = Array.Empty<FlightStoryArrivalGate>(); // 실제 인원 도착 지점 자리
            binding.requiredSites = Array.Empty<string>(); // 주 안정화 지점 자리
            binding.backupSites = Array.Empty<string>(); // 예비 안정화 지점 자리
            binding.protections = CreateProtections(binding, stage); // 씬별 보호 예산과 몸체 자리
            binding.scenes = stage.sceneIds.Select(id => CreateScene(binding, id)).ToArray(); // 실제 순서의 장면과 증거 자리
            binding.waves = catalog.waves.Where(x => x.stageId == stage.id).Select(wave => CreateWave(binding, wave, notes)).ToArray(); // 해당 구간의 유한 웨이브
            return binding; // 생성한 씬 연결 초안
        }

        public static void VerifyDraftsInBatch() // 화면 입력 없이 대표 프리팹을 생성하고 재검증
        {
            if (!Application.isBatchMode) // Unity CLI에서만 실행
            {
                throw new InvalidOperationException("이 검증은 Unity 배치 모드에서 실행합니다."); // 일반 편집 모드와 분리
            }

            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 실제 제작 도구의 검증 인스턴스
            string folderName = "__StoryAuthoringAudit_" + Guid.NewGuid().ToString("N"); // 다른 파일과 겹치지 않는 전용 폴더
            string folder = "Assets/" + folderName; // 현재 프로젝트의 임시 에셋 경로
            var assets = new List<string>(); // 이 검증에서 만든 프리팹만 정리
            try // 통과 여부와 무관한 임시 리소스 정리
            {
                tool.LoadCatalog(); // 실제 Unity 리소스 로딩
                if (tool.catalog == null || tool.catalogErrors.Length != 0 || tool.catalog.stages.Length != 30) // 출격·비출격 전체 흐름 수와 검증 결과
                {
                    throw new InvalidOperationException("스토리 카탈로그 검사 실패: " + string.Join("; ", tool.catalogErrors)); // 불완전한 흐름 검증 차단
                }
                var template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 저장소의 실제 적 프리팹
                tool.enemyTemplate = template == null ? null : template.GetComponent<FlightEnemy>(); // 출격 초안의 지속 참조
                if (tool.enemyTemplate == null || string.IsNullOrEmpty(AssetDatabase.CreateFolder("Assets", folderName))) // 참조 자산과 임시 폴더 확인
                {
                    throw new InvalidOperationException("대표 적 프리팹 또는 임시 에셋 폴더 확인 실패"); // 검증 입력의 명시적 오류
                }
                string[] stages = { "M-2-1", "ST-P-1", "ST-2-2", "ST-7-2", "ST-8-OP" }; // 탐사·일반 구조·카르덴·바르칸·최종 작전
                foreach (string id in stages) // 대표 제작 유형별 검사
                {
                    GameObject root = new GameObject(id + "_AUDIT"); // 저장 전 씬 인스턴스
                    try // 씬에 남기지 않는 프리팹 직렬화 검사
                    {
                        FlightStoryStage stage = tool.catalog.Stage(id); // 카탈로그의 실제 제작 구간
                        tool.BuildDraft(root, stage, new List<string>()); // 일반 제작과 동일한 조립 경로
                        string path = folder + "/" + id + ".prefab"; // 시험에서만 쓰는 고유 프리팹
                        assets.Add(path); // 실패 중생성 파일의 정리 대상
                        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path); // 실제 Unity 프리팹 직렬화
                        var binding = prefab == null ? null : prefab.GetComponent<FlightStoryStageBinding>(); // 저장된 직렬화 값 검증
                        if (binding == null || binding.scenes.Length != stage.sceneIds.Length || binding.spatialSafetyReviewed || binding.rosterReviewed) // 미검수 초안의 완전한 장면 목록
                        {
                            throw new InvalidOperationException("프리팹 직렬화 결과 불일치: " + id); // 잘못된 초안 성공 차단
                        }
                        string[] problems = tool.ValidationReport(binding).ToArray(); // 실제 연결·명단·공간 검수
                        if (problems.Length == 0 || binding.scenes.Any(scene => scene.evidenceProducers.Any(producer => producer != null))) // 자동 승격과 임의 증거 연결 차단
                        {
                            throw new InvalidOperationException("미검수 초안이 출격 가능 상태로 검사됨: " + id); // 씬 진입 안전 경계
                        }
                        Debug.Log($"[스토리 초안 검증] {id}: 장면 {binding.scenes.Length}, 준비 미완료 {problems.Length}건"); // 실제 배치 증거
                    }
                    finally // 씬 인스턴스와 생성 에셋의 수명 분리
                    {
                        DestroyImmediate(root); // 이번 반복의 임시 오브젝트 정리
                    }
                }
                Debug.Log("[스토리 초안 검증] 흐름 30개, 대표 프리팹 5개 저장 및 출격 제한 통과"); // 완료 조건의 로그 기록
            }
            finally // 사용자가 만든 기존 에셋 보존
            {
                foreach (string asset in assets) // 이 실행에서 지정한 프리팹 경로
                {
                    AssetDatabase.DeleteAsset(asset); // 임시 프리팹과 메타 정리
                }
                string directory = System.IO.Path.Combine(Application.dataPath, folderName); // 이번에 만든 실제 폴더 경로
                if (System.IO.Directory.Exists(directory) && !System.IO.Directory.EnumerateFileSystemEntries(directory).Any()) // 확인된 빈 폴더만 대상
                {
                    AssetDatabase.DeleteAsset(folder); // 비어 있는 검증 폴더 정리
                }
                DestroyImmediate(tool); // 배치의 제작 도구 인스턴스 정리
            }
        }

        private FlightStorySceneBinding CreateScene(FlightStoryStageBinding binding, string sceneId) // 장면 ID 처리
        {
            string[] ready = catalog.waves.Where(x => x.stageId == binding.stageId && x.sceneId == sceneId).Select(x => "READY." + x.id).ToArray(); // 웨이브 목록 결과 선택
            if (binding.stageId == "ST-8-OP" && sceneId == "C08-S07") // 장면 ID 조건 확인
                ready = ready.Concat(C8FinalFacts).ToArray(); // 스토리 씬 연결 값 갱신
            string[] facts = catalog.Objective(sceneId).RequiredEvidence.Concat(ready).Distinct(StringComparer.Ordinal).ToArray(); // 필수 근거 값 구성
            Transform group = Child(binding.transform, sceneId + "_Evidence", Vector3.zero); // 장면 ID 값 구성
            var signals = new List<FlightStoryEvidenceSignal>(); // 근거 신호 값 구성
            foreach (string fact in facts) // 스토리 씬 연결 순회
            {
                FlightStoryEvidenceSignal signal = Child(group, fact, Vector3.zero).gameObject.AddComponent<FlightStoryEvidenceSignal>(); // 근거 신호 값 구성
                signal.Configure(sceneId, fact); // 장면 ID 처리
                signals.Add(signal); // 신호 처리
            }
            bool c8 = binding.stageId == "ST-8-OP"; // 구간 ID 값 구성
            return new FlightStorySceneBinding // 장면 결과 반환
            {
                sceneId = sceneId, // 장면 ID 값 갱신
                evidence = signals.ToArray(), // 근거 값 갱신
                evidenceProducers = new MonoBehaviour[facts.Length], // 근거 값 갱신
                readinessFacts = ready, // 스토리 씬 연결 값 갱신
                protectedTargetIds = binding.protections.Where(x => x.sceneIds.Contains(sceneId)).Select(x => x.id).ToArray(), // 보호 대상 ID 목록 결과 선택
                allArrivals = c8 && (sceneId == "C08-S06" || sceneId == "C08-S07"), // 스토리 씬 연결 값 갱신
                sustainedStability = c8 && (sceneId == "C08-S05" || sceneId == "C08-S06" || sceneId == "C08-S07"), // 안정화 값 갱신
                backupStability = c8 && (sceneId == "C08-S04" || sceneId == "C08-S05" || sceneId == "C08-S06" || sceneId == "C08-S07") // 예비 안정화 값 갱신
            };
        }

        private FlightStoryProtectionBinding[] CreateProtections(FlightStoryStageBinding binding, FlightStoryStage stage) // 구간 처리
        {
            FlightStoryNumericGoal[] goals = catalog.numericGoals.Where(x => x.stageId == stage.id && x.hasDurability).ToArray(); // 수치 결과 선택
            var result = new List<FlightStoryProtectionBinding>(); // 보호 값 구성
            foreach (IGrouping<double, FlightStoryNumericGoal> budget in goals.GroupBy(x => x.durability)) // 내구 순회
            {
                // These are implementation binding IDs, not new characters, populations or world locations.
                string[] ids = stage.id == "ST-8-OP" ? C8Protection // 보호 값 구성
                    : stage.id == "ST-1-2" ? new[] { "transport_ship", "observation_base" } // ID 값 구성
                    : stage.id == "ST-3-1" ? new[] { "supply_ship", "rescue_ship" } // ID 값 구성
                    : new[] { "budget_" + budget.First().id }; // ID 처리
                foreach (string id in ids) // ID 목록 순회
                {
                    FlightStoryProtectedBody body = Child(binding.stageAnchor, id + "_GEOMETRY_REQUIRED", Vector3.zero).gameObject.AddComponent<FlightStoryProtectedBody>(); // 보호 몸체 값 구성
                    // Zero radius deliberately fails runtime validation: no approved shape or physical actor is invented.
                    body.Configure(id, 0f, Vector3.zero); // ID 처리
                    result.Add(new FlightStoryProtectionBinding { id = id, maximum = budget.Key, sceneIds = budget.Select(x => x.sceneId).ToArray(), body = body }); // 장면 ID 목록 결과 선택
                }
            }
            return result.ToArray(); // 결과 결과 반환
        }

        private FlightStoryWavePlacement CreateWave(FlightStoryStageBinding binding, FlightStoryWave wave, List<string> notes) // 웨이브 처리
        {
            Coordinates coordinates = ReadCoordinates(wave, notes); // 웨이브 값 구성
            Transform group = Child(binding.stageAnchor, wave.id, Vector3.zero); // ID 값 구성
            var placement = new FlightStoryWavePlacement // 웨이브 값 구성
            {
                waveId = wave.id, // 웨이브 ID 값 갱신
                spawnPoints = new Transform[wave.SlotCount], // 출현 값 갱신
                combatPoints = coordinates.Combat.Length == wave.SlotCount ? new Transform[wave.SlotCount] : Array.Empty<Transform>(), // 전투 값 갱신
                activationFact = "READY." + wave.id, // 스토리 씬 연결 값 갱신
                entrySeconds = coordinates.EntrySeconds, // 진입 초 값 갱신
                retreatSeconds = coordinates.RetreatSeconds, // 퇴각 초 값 갱신
                automaticExitSeconds = coordinates.AutomaticExitSeconds, // 이탈 초 값 갱신
                outsideHoldSeconds = wave.composition.Any(x => x.enemy == "B-VARKAN" || x.enemy == "B-RESONANCE") ? 2f : 0f // 웨이브 결과 선택
            };
            for (int slot = 0; slot < coordinates.Spawn.Length && slot < placement.spawnPoints.Length; slot++) // 슬롯 순회
                placement.spawnPoints[slot] = Child(group, "Spawn_" + (slot + 1).ToString("00"), coordinates.Spawn[slot]); // 슬롯 값 구성
            for (int slot = 0; slot < placement.combatPoints.Length; slot++) // 슬롯 순회
                placement.combatPoints[slot] = Child(group, "Combat_" + (slot + 1).ToString("00"), coordinates.Combat[slot]); // 슬롯 값 구성
            if (coordinates.Retreat.HasValue) // 존재 값 조건 확인
                placement.retreatTarget = Child(group, "Retreat_GEOMETRY_REVIEW", coordinates.Retreat.Value); // 퇴각 대상 값 갱신
            // Safety facts, permission, volumes and airspace must be matched to real authored sensors.
            return placement; // 스토리 씬 연결 결과 반환
        }

        private sealed class Coordinates // 스토리 씬 연결 자료형
        {
            public Vector3[] Spawn = Array.Empty<Vector3>(), Combat = Array.Empty<Vector3>(); // 출현 값
            public Vector3? Retreat; // 퇴각 값
            public float EntrySeconds = 2f, RetreatSeconds = 2f, AutomaticExitSeconds; // 진입 초 값
        }

        private static Coordinates ReadCoordinates(FlightStoryWave wave, List<string> notes) // 웨이브 처리
        {
            var result = new Coordinates(); // 결과 값 구성
            string sourceCoordinates = (wave.spawn ?? string.Empty).Replace('\u2212', '-'); // 출현 값 구성
            string firstLine = sourceCoordinates.Split('\n')[0]; // 원본 값 구성
            Match entry = EntryPattern.Match(sourceCoordinates); // 진입 패턴 값 구성
            string originText = entry.Success && entry.Index < firstLine.Length ? firstLine.Substring(0, entry.Index) : firstLine; // 진입 값 구성
            Vector3[] origins = Points(originText); // 출처 값 구성
            if (origins.Length == wave.SlotCount) // 슬롯 개수 조건 확인
                result.Spawn = origins; // 출현 값 갱신
            else if (wave.SlotCount == 1 && origins.Length > 0 && originText.StartsWith("보스", StringComparison.Ordinal)) // 슬롯 개수 조건 확인
                result.Spawn = new[] { origins[0] }; // A separately labelled rescue ship is not a boss spawn slot.
            else // 기본 조건 분기
                notes.Add(wave.id + ": REVIEW spawn coordinates; the source does not identify exactly one unambiguous position per slot."); // ID 처리
            if (entry.Success) // 성공 조건 확인
            {
                result.EntrySeconds = Parse(entry.Groups["seconds"].Value); // 진입 초 값 갱신
                string destinationLine = sourceCoordinates.Substring(entry.Index + entry.Length).Split('\n')[0]; // 진입 값 구성
                Vector3[] destinations = Points(destinationLine); // 목적지 값 구성
                if (destinations.Length == wave.SlotCount) // 슬롯 개수 조건 확인
                    result.Combat = destinations; // 전투 값 갱신
                else // 기본 조건 분기
                    notes.Add(wave.id + ": REVIEW combat/approach endpoints; the source describes a region without one numeric point per slot."); // ID 처리
            }

            string exit = (wave.exit ?? string.Empty).Replace('\u2212', '-'); // 이탈 값 구성
            Vector3[] exits = Points(exit); // 이탈 값 구성
            bool alternatives = exit.Contains("±") || exit.Contains("또는"); // 이탈 값 구성
            if (!alternatives && exits.Length == 1) // 스토리 씬 연결 조건 확인
                result.Retreat = exits[0]; // 퇴각 값 갱신
            else if (wave.id == "W_C07_03" && exits.Length == 2 && exit.Contains("뒤쪽")) // 이탈 조건 확인
                result.Retreat = exits[1]; // The first triple is the explicitly labelled origin, not an alternate exit.
            else if (wave.composition.Any(x => x.enemy != "H-ROCK" && x.enemy != "B-KARDEN")) // 적 조건 확인
                notes.Add(wave.id + ": REVIEW retreat endpoint; alternatives, relative directions or unspecified empty airspace remain unbound."); // ID 처리
            Match automatic = Regex.Match(exit, @"등장\s*(?<s>\d+(?:\.\d+)?)\s*초\s*후"); // 이탈 값 구성
            if (automatic.Success) // 성공 조건 확인
                result.AutomaticExitSeconds = Parse(automatic.Groups["s"].Value); // 이탈 초 값 갱신
            Match travel = Regex.Match(exit, @"(?<s>\d+(?:\.\d+)?)\s*초\s*(?:동안\s*외곽|간\s*이탈|이탈)"); // 이탈 값 구성
            if (travel.Success) // 성공 조건 확인
                result.RetreatSeconds = Parse(travel.Groups["s"].Value); // 퇴각 초 값 갱신
            else if (wave.id == "W_C07_03" && exit.Contains("24wu") && exit.Contains("4wu/s")) // 이탈 조건 확인
                result.RetreatSeconds = 24f / 4f; // 퇴각 초 값 갱신
            else if (result.Retreat.HasValue) // 존재 값 조건 확인
                notes.Add(wave.id + ": REVIEW retreat duration; the binding's two-second default is not an approved movement duration. Door-closing and outside-hold times are not travel times."); // ID 처리
            return result; // 결과 결과 반환
        }

        private static Vector3[] Points(string text) // 스토리 씬 연결 처리
        {
            var points = new List<Vector3>(); // 스토리 씬 연결 값 구성
            foreach (Match match in PointPattern.Matches(text)) // 좌표 패턴 순회
            {
                float x = Parse(match.Groups["x"].Value), y = Parse(match.Groups["y"].Value), z = Parse(match.Groups["z"].Value); // 값 값 구성
                if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y) || float.IsNaN(z) || float.IsInfinity(z)) // 스토리 씬 연결 조건 확인
                    continue; // 다음 항목 진행
                points.Add(new Vector3(x, y, z)); // 스토리 씬 연결 처리
            }
            return points.ToArray(); // 스토리 씬 연결 결과 반환
        }

        private static float Parse(string value) => float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture); // 값 결과 선택

        private static Transform Child(Transform parent, string name, Vector3 localPosition) // 현지 처리
        {
            var child = new GameObject(name); // 스토리 씬 연결 값 구성
            child.transform.SetParent(parent, false); // 스토리 씬 연결 처리
            child.transform.localPosition = localPosition; // 현지 값 갱신
            child.transform.localRotation = Quaternion.identity; // 현지 값 갱신
            child.transform.localScale = Vector3.one; // 현지 값 갱신
            return child.transform; // 스토리 씬 연결 결과 반환
        }

        private static void EnsureFolder(string folder) // 스토리 씬 연결 처리
        {
            if (AssetDatabase.IsValidFolder(folder)) // 유효 조건 확인
                return; // 현재 처리 종료
            int slash = folder.LastIndexOf('/'); // 직전 값 구성
            string parent = folder.Substring(0, slash); // 스토리 씬 연결 값 구성
            EnsureFolder(parent); // 스토리 씬 연결 처리
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1)); // 스토리 씬 연결 처리
        }

        private void ValidateSelected() // 스토리 씬 연결 처리
        {
            GameObject selected = Selection.activeGameObject; // 활성 값 구성
            FlightStoryStageBinding binding = selected == null ? null : selected.GetComponentInParent<FlightStoryStageBinding>(); // 구간 값 구성
            if (binding == null && selected != null) // 스토리 씬 연결 조건 확인
                binding = selected.GetComponentInChildren<FlightStoryStageBinding>(true); // 스토리 씬 연결 값 갱신
            if (binding == null) // 스토리 씬 연결 조건 확인
            {
                report = new[] { "Select a story authoring root or prefab with FlightStoryStageBinding." }; // 보고 값 갱신
                return; // 현재 처리 종료
            }
            int index = Array.FindIndex(catalog.stages, x => x.id == binding.stageId); // 구간 목록 결과 선택
            if (index >= 0) // 스토리 씬 연결 조건 확인
                selectedStage = index; // 구간 값 갱신
            report = ValidationReport(binding).ToArray(); // 보고 값 갱신
            if (report.Length == 0) // 보고 조건 확인
                report = new[] { "Binding checks passed. This is not Unity play verification; complete the documented native scene and gameplay gates before marking the stage ready." }; // 보고 값 갱신
        }

        private IEnumerable<string> ValidationReport(FlightStoryStageBinding binding) // 구간 처리
        {
            var errors = new List<string>(catalog.Validate()); // 카탈로그 값 구성
            try // 스토리 씬 연결 처리
            {
                errors.AddRange(binding.Validate(catalog)); // 카탈로그 처리
            }
            catch (Exception exception) { errors.Add("Malformed binding requires Inspector repair: " + exception.Message); } // 스토리 씬 연결 처리
            foreach (FlightStorySceneBinding scene in binding.scenes ?? Array.Empty<FlightStorySceneBinding>()) // 장면 순회
            {
                if (scene == null) // 장면 조건 확인
                    continue; // 다음 항목 진행
                string[] facts = (catalog.Objective(scene.sceneId)?.RequiredEvidence ?? Array.Empty<string>()).Concat(scene.readinessFacts ?? Array.Empty<string>()).Distinct().ToArray(); // 필수 근거 값 구성
                foreach (string fact in facts) // 스토리 씬 연결 순회
                {
                    int index = Array.FindIndex(scene.evidence ?? Array.Empty<FlightStoryEvidenceSignal>(), x => x != null && x.SceneId == scene.sceneId && x.FactId == fact); // 근거 신호 결과 선택
                    MonoBehaviour producer = index >= 0 && index < (scene.evidenceProducers?.Length ?? 0) ? scene.evidenceProducers[index] : null; // 근거 값 구성
                    if (producer == null) // 스토리 씬 연결 조건 확인
                        errors.Add(scene.sceneId + " / " + fact + ": bind a real quest, cutscene or inspection producer; an empty signal cannot supply evidence."); // 장면 ID 처리
                    else if (producer is FlightStoryEvidenceSignal) // 근거 신호 조건 확인
                        errors.Add(scene.sceneId + " / " + fact + ": the signal itself is not an independent evidence producer."); // 장면 ID 처리
                }
            }
            foreach (FlightStoryProtectionBinding protection in binding.protections ?? Array.Empty<FlightStoryProtectionBinding>()) // 보호 순회
                if (protection != null && (protection.body == null || protection.body.ValidateConfiguration().Length != 0)) // 몸체 조건 확인
                    errors.Add(protection.id + ": bind the real protected actor/area, its measured center and positive body radius. Zero-radius generated placeholders are intentionally invalid."); // ID 처리
            foreach (FlightStoryWave wave in catalog.waves.Where(x => x.stageId == binding.stageId)) // 구간 ID 순회
            {
                FlightStoryWavePlacement placement = binding.Wave(wave.id); // ID 값 구성
                var sourceTodos = new List<string>(); // 원본 값 구성
                Coordinates coordinates = ReadCoordinates(wave, sourceTodos); // 원본 값 구성
                if (placement == null) // 스토리 씬 연결 조건 확인
                    continue; // 다음 항목 진행
                if (EntryPattern.IsMatch(wave.spawn ?? string.Empty) && (placement.combatPoints == null || placement.combatPoints.Length != wave.SlotCount || placement.combatPoints.Any(x => x == null))) // 슬롯 개수 조건 확인
                    errors.Add(wave.id + ": author one approach endpoint per slot from the source region and review the complete entry path."); // ID 처리
                if (!binding.spatialSafetyReviewed && placement.retreatTarget != null && coordinates.Retreat.HasValue && sourceTodos.Any(x => x.Contains("retreat duration"))) // 존재 값 조건 확인
                    errors.Add(wave.id + ": retreat travel time needs an explicit scene-authoring decision; the catalog has no exact travel duration."); // ID 처리
                bool needsExit = wave.composition.Any(x => x.enemy != "H-ROCK" && x.enemy != "B-KARDEN"); // 웨이브 결과 선택
                if (needsExit && (placement.retreatTarget == null || placement.approvedExitAirspace == null)) // 퇴각 대상 조건 확인
                    errors.Add(wave.id + ": bind the retreat destination and reviewed empty-airspace volume; inspect the original exit text below."); // ID 처리
                if (wave.composition.Any(x => x.enemy == "B-VARKAN" || x.enemy == "B-RESONANCE") && (placement.forbiddenExitVolumes == null || placement.forbiddenExitVolumes.Length == 0 || placement.forbiddenExitVolumes.Any(x => x == null))) // 이탈 조건 확인
                    errors.Add(wave.id + ": bind every actual evacuation volume for the two-second outside check."); // ID 처리
            }
            if (binding.stageId == "ST-7-1" || binding.stageId == "ST-8-OP") // 구간 ID 조건 확인
                if (!binding.rosterReviewed || binding.expectedRoster == null || binding.expectedRoster.Length == 0) // 예상 조건 확인
                    errors.Add(binding.stageId + ": supply the approved identity manifest, matching scene actors and real arrival gates; no population is generated."); // 구간 ID 처리
            if (binding.stageId == "ST-8-OP") // 구간 ID 조건 확인
            {
                if (binding.requiredSites == null || binding.requiredSites.Length == 0) // 필수 조건 확인
                    errors.Add("C8: bind the complete approved main-site set and real measurement/report sources."); // 스토리 씬 연결 처리
                if (binding.backupSites == null || binding.backupSites.Length == 0) // 예비 조건 확인
                    errors.Add("C8: bind the complete approved backup-site set and real measurement/report sources."); // 스토리 씬 연결 처리
                if (string.IsNullOrWhiteSpace(binding.ariaRosterId) || string.IsNullOrWhiteSpace(binding.rianRosterId)) // ID 조건 확인
                    errors.Add("C8: assign the actual Aria and Rian manifest identities; generated drafts invent neither identity nor destination."); // 스토리 씬 연결 처리
            }
            return errors.Distinct(StringComparer.Ordinal); // 스토리 씬 연결 결과 반환
        }
    }
}
