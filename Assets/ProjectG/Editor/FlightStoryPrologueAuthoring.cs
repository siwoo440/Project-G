using System; // 시험 제작의 경계와 오류 전달
using System.Collections.Generic; // 원문 좌표의 제작 기록
using System.IO; // 기존 프리팹 보호
using System.Linq; // 장면 증거와 보호 목표 조회
using UnityEditor; // Unity 프리팹 저장과 리소스 조회
using UnityEngine; // 현장 시험 오브젝트 구성

namespace ProjectG.EditorTools // 프로젝트 G 제작 영역
{
    public sealed partial class FlightStoryAuthoringTools // 기존 임무 초안 제작 도구 확장
    {
        public static void CreatePrologueTrialInBatch() // 승인된 프롤로그 현장 초안의 배치 제작
        {
            SavePrologueTrial(BindingFolder + "/ST-P-1.prefab"); // 기존 자산을 보존하는 새 프롤로그 제작
        }

        public static void ExportPrologueTrialReplacementInBatch() // 기존 프리팹을 지우지 않는 검증용 재제작
        {
            string output = Environment.GetEnvironmentVariable("PROJECT_G_PROLOGUE_TRIAL_OUTPUT"); // 생성한 프리팹의 작업 폴더 출력
            if (!Application.isBatchMode || string.IsNullOrWhiteSpace(output) || !Path.IsPathFullyQualified(output)) // 명시한 배치 출력 위치 확인
            {
                throw new InvalidOperationException("프롤로그 시험 프리팹의 절대 출력 경로를 지정합니다."); // 검증 결과의 정확한 저장 위치
            }
            string folder = "Assets/__StoryPrologueTrial_" + Guid.NewGuid().ToString("N"); // 기존 에셋과 분리된 제작 임시 폴더
            string path = folder + "/ST-P-1.prefab"; // 원래 프리팹과 같은 이름의 검증 자산
            try // 임시 에셋의 생성과 정리
            {
                SavePrologueTrial(path); // 신호와 좌표가 연결된 실제 Unity 프리팹
                using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write); // 작업 폴더 파일의 기존 내용 보호
                using var prefab = File.OpenRead(path); // Unity가 실제 저장한 프리팹 데이터
                prefab.CopyTo(file); // 사용자 원본을 보존한 교체본 출력
            }
            finally // 이 제작에서 생성한 임시 폴더만 회수
            {
                if (AssetDatabase.IsValidFolder(folder)) // 다른 경로의 자산 보존
                {
                    AssetDatabase.DeleteAsset(folder); // 이번 검증용 에셋 제거
                }
            }
        }

        private static void SavePrologueTrial(string path) // 같은 제작 절차로 새 프리팹과 교체본 생성
        {
            if (!Application.isBatchMode) // 현장 편집에 영향을 주지 않는 작업 경계
            {
                throw new InvalidOperationException("프롤로그 시험 프리팹은 Unity 배치 모드로 제작합니다."); // 화면 입력 없는 실행 요구
            }
            if (File.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null) // 사용자 파일과 식별자 보호
            {
                throw new InvalidOperationException("기존 프롤로그 프리팹 파일을 보존합니다."); // 같은 위치의 기존 자산 보호
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 원문 초안을 만드는 실제 제작 인스턴스
            var root = new GameObject("ST-P-1"); // 시험 배치 전용 제작 루트
            try // 임시 오브젝트 정리 보장
            {
                tool.LoadCatalog(); // 실제 게임 카탈로그의 프롤로그 설정 로드
                FlightStoryStage stage = tool.catalog?.Stage("ST-P-1"); // 프롤로그 일곱 장면의 동일 구간
                GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 기존 시험 적 자산
                tool.enemyTemplate = template == null ? null : template.GetComponent<FlightEnemy>(); // 유한 웨이브의 실제 적 형식
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 관측 표지의 기존 한국어 글꼴
                if (stage == null || tool.enemyTemplate == null || font == null) // 기존 자산과 원문 확인
                {
                    throw new InvalidOperationException("프롤로그 원문, 시험 적 프리팹 및 한국어 글꼴을 확인합니다."); // 불완전한 배치의 저장 차단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 원문의 보호 예산과 웨이브 적용
                PopulatePrologue(binding, font); // 시트에서 확인된 인물과 현장 이동 연결
                string[] errors = binding.Validate(tool.catalog); // 프롤로그 전체 필수 증거와 보스 이탈 검증
                if (errors.Length != 0) // 연결이 미완료된 시나리오 확인
                {
                    throw new InvalidOperationException(string.Join("\n", errors)); // 준비되지 않은 프롤로그의 출력 차단
                }
                EnsureFolder(path.Substring(0, path.LastIndexOf('/'))); // 기존 에셋 경로에 시험 폴더 준비
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제 프리팹 저장 성공 여부
                {
                    throw new InvalidOperationException("프롤로그 시험 프리팹 저장에 실패했습니다."); // 남은 제작 오류의 정확한 보고
                }
                AssetDatabase.SaveAssets(); // 시험 의존 관계를 디스크에 기록
                Debug.Log("[프롤로그 시험 배치] P-S01~P-S07 현장 장면 저장"); // 배치 산출물의 완료 기록
            }
            finally // 제작 중 임시 객체 정리
            {
                DestroyImmediate(root); // 프리팹 원본의 임시 루트 정리
                DestroyImmediate(tool); // 제작 도구의 임시 데이터 정리
            }
        }

        private static void PopulatePrologue(FlightStoryStageBinding binding, Font font) // 원문 기반 현장 시험 배치
        {
            Transform anchor = binding.stageAnchor; // 원문 지역 좌표의 공통 기준
            anchor.localPosition = new Vector3(0f, 10f, 0f); // 시험 전장에 사용하는 임시 높이
            Transform one = Child(anchor, "P-S01 관측", Vector3.zero); // 관측 작업의 표시 묶음
            Transform two = Child(anchor, "P-S02 접근", Vector3.zero); // 교신 작업의 표시 묶음
            Transform three = Child(anchor, "P-S03 인계", Vector3.zero); // 인계 작업의 표시 묶음
            Transform wait = Child(anchor, "구조선 대기 지점", Vector3.zero); // 시트의 선체 지역 원점
            Transform dock = Child(anchor, "구조선 접근 지점", new Vector3(0f, 0f, 24f)); // 24wu 접근 목표
            Transform childOrigin = Child(anchor, "창고 아동 대기 지점", new Vector3(-1.2f, 0f, 36f)); // 아동의 창고 측 경로 시작
            Transform caretakerOrigin = Child(anchor, "창고 관리인 대기 지점", new Vector3(1.2f, 0f, 36f)); // 관리인의 창고 측 경로 시작
            Transform ship = TrialMarker(anchor, "구조선", wait.localPosition, new Vector3(4f, .7f, 3.6f), font); // 지역 원점의 시험 구조선
            Transform child = TrialMarker(anchor, "아이", childOrigin.localPosition, new Vector3(.65f, 1.3f, .65f), font); // 원문 첫 주민의 이동 표식
            Transform caretaker = TrialMarker(anchor, "부상한 창고 관리인", caretakerOrigin.localPosition, new Vector3(.75f, 1.45f, .75f), font); // 원문 두 번째 주민의 이동 표식
            Transform childDeck = Child(ship, "아동 인계 지점", new Vector3(-1.2f, 0f, 0f)); // 접근 후 정확히 12wu 거리의 갑판 지점
            Transform caretakerDeck = Child(ship, "관리인 인계 지점", new Vector3(1.2f, 0f, 0f)); // 두 번째 사람의 분리된 인계 위치
            FlightStoryProtectionBinding protection = binding.protections.Single(item => item.maximum == 180d); // 원문의 공용 선체 보호 예산
            protection.body.transform.SetParent(ship, false); // 배와 함께 이동하는 보호형 몸체
            Vector3 hullCenter = new Vector3(0f, 0f, -3f); // 갑판 기점에서 선미 쪽 선체 중심
            ship.Find("시험 표식").localPosition = hullCenter; // 보호 부피와 일치하는 실제 선체 형상
            protection.body.Configure(protection.id, 3f, hullCenter); // 갑판 좌표를 유지한 선체 보호 반경
            var trial = binding.gameObject.AddComponent<FlightStoryPrologueTrial>(); // 실제 관측과 구조 이동의 증거 생산자
            var observation = new[] // P-S01 관측과 구조 현장 이동
            {
                TrialStep(binding, "P-S01", TrialMarker(one, "풍향 관측", new Vector3(-6f, 0f, 13f), Vector3.one, font)), // 시각과 풍향을 비교할 첫 관측 위치
                TrialStep(binding, "P-S01", TrialMarker(one, "파편 관측", new Vector3(-1f, 0f, 15f), Vector3.one, font), 1), // 파편 이동 차이 확인
                TrialStep(binding, "P-S01", TrialMarker(one, "접안장 경보", new Vector3(4f, 0f, 17f), Vector3.one, font)), // 접안장 실제 경보 위치
                TrialStep(binding, "P-S01", TrialMarker(one, "관측소 연락원", new Vector3(7f, 0f, 21f), Vector3.one, font), 2), // 주민 잔류 보고 위치
                TrialStep(binding, "P-S01", TrialMarker(one, "주민 잔류 지점", new Vector3(5f, 0f, 26f), Vector3.one, font)), // 주민 위치 확인
                TrialStep(binding, "P-S01", TrialMarker(one, "파손 지지대", new Vector3(-5f, 0f, 26f), Vector3.one, font)), // 구조물 파손을 확인할 시험 지지대
                TrialStep(binding, "P-S01", TrialMarker(one, "접안교 안전 접근 지점", new Vector3(-5f, 0f, 31f), Vector3.one, font), 3) // 지정한 접근 위치 완료
            };
            var response = new[] // P-S02 협력과 창고 주변 구조선 접근
            {
                TrialStep(binding, "P-S02", TrialMarker(two, "리안", new Vector3(-5f, 0f, 31f), Vector3.one, font), 1), // 원문의 구조 역할 분담
                TrialStep(binding, "P-S02", TrialMarker(two, "보호자", new Vector3(-4f, 0f, 35f), Vector3.one, font)), // 아동 인상착의 보고
                TrialStep(binding, "P-S02", TrialMarker(two, "창고 지붕 아래", childOrigin.localPosition, Vector3.one, font), 2), // 보고와 실제 창고 위치 대조
                TrialStep(binding, "P-S02", TrialMarker(two, "구조선 무전기", new Vector3(-5f, 0f, 28f), Vector3.one, font), 3, ready: "READY.W_P_01") // 위치 전달과 첫 유한 웨이브 진입 신호
            };
            var handoff = new[] // P-S03 창고 쪽에서 갑판으로 이어지는 인계 순서
            {
                TrialStep(binding, "P-S03", TrialMarker(three, "구조 장치 고정", new Vector3(2f, 0f, 27f), Vector3.one, font), hold: 2f), // 구조 장치의 연속 고정 시간
                TrialStep(binding, "P-S03", TrialMarker(three, "선내 인수 담당자", new Vector3(4f, 0f, 24f), Vector3.one, font), 1), // 원문 선내 담당자의 인수 확인
                TrialStep(binding, "P-S03", child, hold: 4f, person: child, destination: childDeck), // 아동의 갑판 이동과 독립적인 인계
                TrialStep(binding, "P-S03", caretaker, 2, 4f, caretaker, caretakerDeck), // 관리인의 갑판 이동과 독립적인 인계
                TrialStep(binding, "P-S03", child, 3), // 첫 주민에게 보호자 위치를 전달
                TrialStep(binding, "P-S03", TrialMarker(three, "구조대원", new Vector3(3f, 0f, 29f), Vector3.one, font)), // 남은 장면 인원 확인
                TrialStep(binding, "P-S03", TrialMarker(three, "구조선 옆 안전 위치", new Vector3(7f, 0f, 24f), Vector3.one, font), 4) // 조종사의 실제 복귀 위치
            };
            trial.Configure(observation, response, handoff, ship, wait, dock, child, caretaker, childOrigin, caretakerOrigin, TrialSignal(binding, "P-S02", "READY.W_P_02"), TrialSignal(binding, "P-S02", "O-P-S02.C04"), new[] { one.gameObject, two.gameObject, three.gameObject }); // 시험 현장의 실제 신호 및 이동 연결
            foreach (FlightStorySceneBinding scene in binding.scenes.Take(3)) // 89일차 범위의 세 장면
            {
                Array.Fill(scene.evidenceProducers, trial); // 각 근거의 발행 컴포넌트 연결
            }
            TrialRetreat(binding.Wave("W_P_01"), anchor, -34f); // 원문 좌우 이탈 좌표 중 첫 웨이브의 왼쪽
            TrialRetreat(binding.Wave("W_P_02"), anchor, 34f); // 원문 좌우 이탈 좌표 중 두 번째 웨이브의 오른쪽
            PopulateEnding(binding, trial, protection.body, font); // 대형 마물의 이탈과 프롤로그 결말
            binding.spatialSafetyReviewed = true; // 이 시험 프리팹의 배치 검증 완료 표시
            two.gameObject.SetActive(false); // 처음에는 관측 표지로 안내
            three.gameObject.SetActive(false); // 인계 전까지 인계 표지 숨김
        }

        private static void PopulateEnding(FlightStoryStageBinding binding, FlightStoryPrologueTrial trial, FlightStoryProtectedBody body, Font font) // 승인 시험 배치의 후반 경로와 주요 역할
        {
            Transform anchor = binding.stageAnchor; // 프롤로그 항로의 동일 지역 기준
            Transform four = Child(anchor, "P-S04 호위", Vector3.zero); // 구조선 선장과 의료 인계
            Transform five = Child(anchor, "P-S05 문양 관측", Vector3.zero); // 균열 안전선 밖 관측 위치
            Transform six = Child(anchor, "P-S06 대피소", Vector3.zero); // 가족 확인과 기록 대조
            Transform seven = Child(anchor, "P-S07 출발 보고", Vector3.zero); // 연락 시각과 실바리아 출발
            Transform turn = Child(anchor, "구조선 선회 지점", new Vector3(-24f, 0f, 24f)); // 선체가 옆 항로로 24wu 진행하는 지점
            Transform safe = Child(anchor, "구조선 안전 도착 지점", new Vector3(-24f, 0f, -12f)); // 선회 이후의 36wu 도착점
            BoxCollider rift = TrialVolume(five, "불안정 균열 안전선", new Vector3(10f, 0f, 48f), new Vector3(16f, 12f, 15f)); // 관측 지점과 분리된 진입 금지 부피
            FlightStoryWavePlacement boss = binding.Wave("W_P_03"); // 한 마리 대형 위협의 유한 배치
            Vector3 exit = new Vector3(24f, 16f, 76f); // 원문 대형 마물의 외곽 이탈점
            boss.retreatTarget = Child(anchor, "대형 마물 이탈 지점", exit); // 실제 보스의 이탈 목표 좌표
            boss.retreatSeconds = 5f; // 저지 뒤에 이어지는 원문 이탈 시간
            boss.automaticExitSeconds = 0f; // 선체의 안전 도착과 저지를 모두 기다리는 이탈 규칙
            boss.approvedExitAirspace = TrialVolume(anchor, "대형 마물 외곽 이탈 공역", exit, new Vector3(16f, 12f, 12f)); // 마물의 전체 반경을 수용하는 실제 공역
            boss.forbiddenExitVolumes = new Collider[] { TrialVolume(anchor, "대형 마물 이탈 금지 구조 항로", new Vector3(-12f, 0f, 10f), new Vector3(34f, 14f, 52f)) }; // 구조선의 진행 범위와 분리된 이탈 판정
            boss.safetySceneId = "P-S04"; // 해당 출격에서 증거를 확인할 장면
            boss.safetyFacts = new[] { "O-P-S04.C01", "O-P-S04.C02", "O-P-S04.C03" }; // 이탈·선체·승선 확인이 모두 끝난 정산 조건
            boss.retreatPermissionFact = "READY.PROLOGUE_SHIP_SAFE"; // 선체 도착 이후에만 마물 이탈 허용
            FlightStoryEvidenceSignal permission = Child(binding.transform, boss.retreatPermissionFact, Vector3.zero).gameObject.AddComponent<FlightStoryEvidenceSignal>(); // 실제 선체 도착이 발행하는 같은 시도의 증거
            permission.Configure("P-S04", boss.retreatPermissionFact); // P-S04 한정 별도 이탈 조건
            FlightStorySceneBinding fourth = binding.Scene("P-S04"); // 해당 신호의 실제 장면 연결
            fourth.evidence = fourth.evidence.Append(permission).ToArray(); // 실제 근거의 기존 유한 목록 갱신
            fourth.evidenceProducers = fourth.evidenceProducers.Append(trial).ToArray(); // 새 조건과 같은 실제 제작자
            fourth.readinessFacts = fourth.readinessFacts.Append(boss.retreatPermissionFact).ToArray(); // 출격 준비 검증의 추가 이탈 신호
            var escort = new[] // 안전 도착과 마물 이탈 뒤에만 열리는 응답
            {
                TrialStep(binding, "P-S04", TrialMarker(four, "구조선 선장", new Vector3(-24f, 0f, -13f), Vector3.one, font)), // 승선 인원 전원 확인
                TrialStep(binding, "P-S04", TrialMarker(four, "의료팀 인계", new Vector3(-27f, 0f, -10f), Vector3.one, font), 3) // 실제 부상자 의료 인계
            };
            var glyph = new[] // 안전선 밖의 위치 기반 관측 작업
            {
                TrialStep(binding, "P-S05", TrialMarker(five, "문양 안전 관측", new Vector3(-8f, 0f, 40f), Vector3.one, font), 1), // 안전선 밖 관측 대상 확인
                TrialStep(binding, "P-S05", TrialMarker(five, "파편 안팎과 관측 시각", new Vector3(-4f, 0f, 40f), Vector3.one, font), 2), // 관측 시각과 문양 안팎의 현상
                TrialStep(binding, "P-S05", TrialMarker(five, "보이지 않는 구간 기록", new Vector3(-4f, 0f, 34f), Vector3.one, font), 3), // 관측 불가 구간의 원문 표기
                TrialStep(binding, "P-S05", TrialMarker(five, "원인 미확정 · 대피소 보고", new Vector3(-18f, 0f, -5f), Vector3.one, font), 4) // 시전자와 목적의 미확정 보고
            };
            var reunion = new[] // 대피소의 실제 주민과 기록
            {
                TrialStep(binding, "P-S06", TrialMarker(six, "보호자와 아이의 재회", new Vector3(-18f, 0f, -5f), Vector3.one, font)), // 대피를 끝낸 원문의 가족
                TrialStep(binding, "P-S06", TrialMarker(six, "의료팀 후속 안내", new Vector3(-22f, 0f, -5f), Vector3.one, font), 1), // 실제 후속 지원 확인
                TrialStep(binding, "P-S06", TrialMarker(six, "관측 수첩과 대피 명단", new Vector3(-18f, 0f, -10f), Vector3.one, font), 2), // 두 자료의 같은 현장 시각
                TrialStep(binding, "P-S06", TrialMarker(six, "리안의 공동 조사 제안", new Vector3(-16f, 0f, -12f), Vector3.one, font), 3) // 공동 조사 합의 확인
            };
            var departure = new[] // 실바리아 현지 연락과 물리적 출발
            {
                TrialStep(binding, "P-S07", TrialMarker(seven, "아르벨과 실바리아 스케치", new Vector3(-16f, 0f, -12f), Vector3.one, font), 1), // 닮은 점과 차이의 관측 기록
                TrialStep(binding, "P-S07", TrialMarker(seven, "현지 상황과 루미·이리스 연락", new Vector3(-11f, 0f, -11f), Vector3.one, font), 2), // 주민과 수송선, 현지 합류 확인
                TrialStep(binding, "P-S07", TrialMarker(seven, "출발·귀환 연락 시각", new Vector3(-7f, 0f, -10f), Vector3.one, font), 3), // 왕복 연락 담당의 응답
                TrialStep(binding, "P-S07", TrialMarker(seven, "실바리아 조사 항로 출발", new Vector3(10f, 0f, -12f), Vector3.one, font), 4) // 실제 조사 항로 이동 확인
            };
            GameObject[] markers = { four.gameObject, five.gameObject, six.gameObject, seven.gameObject }; // 필요 장면에만 보이는 후속 표지
            trial.ConfigureEnding(escort, glyph, reunion, departure, turn, safe, body, rift, TrialSignal(binding, "P-S04", boss.activationFact), TrialSignal(binding, "P-S04", "O-P-S04.C01"), TrialSignal(binding, "P-S04", "O-P-S04.C02"), permission, markers); // 배와 대형 위협의 순서 및 안전한 후속 기록
            foreach (FlightStorySceneBinding scene in binding.scenes.Skip(3)) // 프롤로그 후반의 전체 장면
            {
                Array.Fill(scene.evidenceProducers, trial); // 실제 현장 근거의 제작 연결
            }
            foreach (GameObject marker in markers) // 출격 직후에는 전반 표지만 활성화
            {
                marker.SetActive(false); // 해당 장면의 시작에만 개별 작업 표시
            }
        }

        private static FlightStoryPrologueTrial.FieldStep TrialStep(FlightStoryStageBinding binding, string scene, Transform target, int clause = 0, float hold = 0f, Transform person = null, Transform destination = null, string ready = null) // 실제 동작을 해당 장면의 원문 증거에 연결
        {
            var output = new List<FlightStoryEvidenceSignal>(); // 현장 작업이 완성한 증거 목록
            if (clause > 0) // 개별 근거 완료 여부
            {
                output.Add(TrialSignal(binding, scene, $"O-{scene}.C{clause:00}")); // 원문 일련번호의 필수 확인 근거
            }
            if (ready != null) // 추가 유한 전투 시작 신호
            {
                output.Add(TrialSignal(binding, scene, ready)); // 현재 장면에서만 유효한 웨이브 조건
            }
            return new FlightStoryPrologueTrial.FieldStep { focus = target, hold = hold, person = person, destination = destination, output = output.ToArray() }; // 고정 관측 또는 사람의 실제 이동 작업
        }

        private static FlightStoryEvidenceSignal TrialSignal(FlightStoryStageBinding binding, string scene, string fact) // 원문에 존재하는 증거의 정확한 연결
        {
            return binding.Scene(scene).evidence.Single(signal => signal.FactId == fact); // 같은 장면의 단일 실제 증거
        }

        private static Transform TrialMarker(Transform parent, string label, Vector3 position, Vector3 size, Font font) // 배치용 3D 표식과 한국어 이름 표시
        {
            Transform marker = Child(parent, label, position); // 실제 상호작용 중심
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Cube); // 범위를 눈으로 구분하는 임시 형상
            shape.name = "시험 표식"; // 정식 모델과 구분하는 에셋 이름
            shape.transform.SetParent(marker, false); // 움직이는 주민과 구조선을 따라가는 형상
            shape.transform.localScale = size; // 해당 대상을 구분하는 기하 크기
            DestroyImmediate(shape.GetComponent<Collider>()); // 시험 표식에 따른 비행 충돌 방지
            TextMesh title = Child(marker, "이름", Vector3.up * (size.y * .5f + .4f)).gameObject.AddComponent<TextMesh>(); // 형상 위의 읽기 위치
            title.font = font; // 동일한 한국어 지원 글꼴
            title.GetComponent<MeshRenderer>().sharedMaterial = font.material; // 한국어 글리프의 실제 렌더링 재질
            title.fontSize = 48; // 시험 표식 글리프의 원본 해상도
            title.characterSize = .11f; // 3D 공간에서 구분 가능한 이름 크기
            title.anchor = TextAnchor.LowerCenter; // 기하 중심 위에 고정되는 이름
            title.text = label; // 시트에 확인된 이름 또는 관측 대상
            return marker; // 상호작용에 사용하는 실제 위치
        }

        private static void TrialRetreat(FlightStoryWavePlacement wave, Transform anchor, float x) // 원문의 임시 이탈 좌표와 공역 연결
        {
            Vector3 origin = new Vector3(x, 20f, 76f); // 위협 배치 시트의 좌우 이탈 지점
            wave.retreatTarget = Child(anchor, wave.waveId + " 이탈 지점", origin); // 실제 무리가 향할 물리 위치
            wave.approvedExitAirspace = TrialVolume(anchor, wave.waveId + " 이탈 공역", origin, new Vector3(12f, 12f, 12f)); // 목표 근처 시험 이탈을 확인할 물리 부피
            wave.retreatSeconds = 2f; // 원문의 이탈 이동 시간
            wave.automaticExitSeconds = 30f; // 원문의 자동 이탈 시작 시간
        }

        private static BoxCollider TrialVolume(Transform parent, string name, Vector3 center, Vector3 size) // 실제 시험 공역의 위치와 크기
        {
            BoxCollider volume = Child(parent, name, center).gameObject.AddComponent<BoxCollider>(); // 현재 전장의 닫힌 판정 부피
            volume.isTrigger = true; // 실체 충돌 없이 관측하거나 판정하는 부피
            volume.size = size; // 원문 경로에 맞춘 시험 크기
            return volume; // 현재 구역의 실제 콜라이더
        }
    }
}
