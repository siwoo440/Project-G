using System; // 배치 제작 오류와 장면 확인 항목
using System.Collections.Generic; // 시트의 배치 메모
using System.IO; // 기존 프리팹 파일 보호
using System.Linq; // 원문의 안전 근거와 웨이브 조회
using UnityEditor; // 실제 Unity 프리팹 저장
using UnityEngine; // 분리된 항로와 영역 표지

namespace ProjectG.EditorTools // 프로젝트 G 시나리오 제작 영역
{
    public sealed partial class FlightStoryAuthoringTools // 제2장 장면 제작 도구
    {
        public static void CreateChapterTwoEntryInBatch() // 대피 전 비전투 조사 구역 시험 배치
        {
            const string path = BindingFolder + "/M-2-1.prefab"; // 실제 출격 메뉴에서 사용하는 임무 경로
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta")) // 이미 작성한 사용자 에셋의 유무
            {
                throw new InvalidOperationException("제2장 진입 시험 프리팹은 기존 파일과 분리한 배치에서만 생성합니다."); // 기존 파일 덮어쓰기 방지
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 카탈로그와 현장 좌표의 실제 제작기
            var root = new GameObject("M-2-1"); // 제2장 비전투 진입 프리팹 루트
            try // 제작 도중 생성한 임시 객체 정리 범위
            {
                tool.LoadCatalog(); // 실제 본편에서 조회하는 스토리 원문
                FlightStoryStage stage = tool.catalog?.Stage("M-2-1"); // 비전투 탐사 출격의 원문 구간
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 기존 한글 표지 글꼴
                if (stage == null || stage.hasCombat || font == null) // 원문 임무 유형과 표시 자료 확인
                {
                    throw new InvalidOperationException("제2장 비전투 임무와 표지 글꼴을 확인합니다."); // 잘못된 임무 배치 차단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 원문의 목표 근거를 담은 실제 연결
                PopulateChapterTwoEntry(binding, font); // 임시 영역 전의 실제 분리 항로와 안전 지점
                string[] issues = binding.Validate(tool.catalog); // 정상 출격과 동일한 프리팹 검증
                if (issues.Length != 0) // 현장 근거와 연결의 검증 결과
                {
                    throw new InvalidOperationException(string.Join("\n", issues)); // 검증하지 못한 에셋 저장 방지
                }
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제 Unity 에셋 생성 결과
                {
                    throw new InvalidOperationException("제2장 진입 시험 배치를 저장하지 못했습니다."); // 파일 생성 실패 보고
                }
                AssetDatabase.SaveAssets(); // 정상 출격 메뉴가 읽는 프리팹 기록
                Debug.Log("[제2장 진입 시험 배치] C02-S01 비전투 안전 관측과 구조 확인 저장"); // 실제 제작 결과 보고
            }
            finally // 유효한 에셋과 임시 씬 객체의 수명 분리
            {
                DestroyImmediate(root); // 제작에 쓴 임시 루트 정리
                DestroyImmediate(tool); // 카탈로그를 읽은 도구 정리
            }
        }

        public static void CreateChapterTwoEvacuationInBatch() // 카르덴 저지와 양측 대피 시험 프리팹 제작
        {
            const string path = BindingFolder + "/ST-2-2.prefab"; // 실제 카르덴 출격 프리팹의 고유 경로
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta")) // 기존에 작성된 에셋의 보호
            {
                throw new InvalidOperationException("제2장 대피 시험 프리팹은 기존 파일과 분리한 배치에서만 생성합니다."); // 사용자 파일과 배치 출력 분리
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 원문 구간을 읽을 제작 도구
            var root = new GameObject("ST-2-2"); // 전투와 후속 안전 장면을 공유하는 루트
            try // 실제 프리팹 검증과 임시 객체 정리 범위
            {
                tool.LoadCatalog(); // 스토리 시트와 동일한 런타임 자료
                FlightStoryStage stage = tool.catalog?.Stage("ST-2-2"); // 카르덴 저지 및 대피 원문 구간
                GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 기존 스토리 전투 프리팹
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 실제 한국어 현장 표지 글꼴
                tool.enemyTemplate = enemy == null ? null : enemy.GetComponent<FlightEnemy>(); // 기존 적 판정과 탄막 실행 연결
                if (stage == null || tool.enemyTemplate == null || font == null) // 실제 전투에 필요한 원문과 에셋 검증
                {
                    throw new InvalidOperationException("제2장 대피의 카탈로그, 전투 프리팹과 표지 글꼴을 확인합니다."); // 불완전한 검증 에셋 생성 방지
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 시트의 보스·잔해·낙석 좌표와 보호 예산
                PopulateChapterTwoEvacuation(binding, font); // 분리 경로에 실제 승인 명단 배치
                string[] issues = binding.Validate(tool.catalog); // 정상 출격과 동일한 필수 근거 검증
                if (issues.Length != 0) // 현장 안전 배치의 연결 오류
                {
                    throw new InvalidOperationException(string.Join("\n", issues)); // 검수되지 않은 연결 저장 방지
                }
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제 Unity 프리팹 저장 확인
                {
                    throw new InvalidOperationException("제2장 대피 시험 배치를 저장하지 못했습니다."); // 파일 저장 오류 전달
                }
                AssetDatabase.SaveAssets(); // 실제 출격에서 사용할 Unity 에셋 기록
                Debug.Log("[제2장 대피 시험 배치] 카르덴과 분리 구조 명단 4개체 저장"); // 검증에 사용할 배치 로그
            }
            finally // 제작 도중 만든 임시 Unity 객체 정리
            {
                DestroyImmediate(root); // 현재 구간의 임시 루트 정리
                DestroyImmediate(tool); // 카탈로그 제작기 수명 정리
            }
        }

        private static void PopulateChapterTwoEvacuation(FlightStoryStageBinding binding, Font font) // 전투부터 대피 이후까지의 실제 시험 배치
        {
            Transform anchor = binding.stageAnchor; // 시트의 상대 좌표 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 기존 암초와 겹치지 않는 시험 높이
            FlightStoryProtectedBody support = binding.protections.Single().body; // 두 교전 장면이 공유하는 보호 대상
            BindObservatoryBody(support, "대피로 남은 지지부", new Vector3(0f, 4f, 17f), new Vector3(4f, 2f, 2f), 1.5f); // 카르덴의 실제 압박이 닿는 대피로 지지부
            Transform collapseSupport = Child(anchor, "붕괴 뒤 남은 지지부", new Vector3(0f, 0f, 28f)); // 하부 낙석에 피해를 받을 실제 지점
            FlightStoryWavePlacement karden = binding.Wave("W_C02_01"); // 단계별 압박을 저지할 카르덴
            karden.safetySceneId = "C02-S03"; // 저지 직후 대신 양측 구조 완료 장면
            karden.safetyFacts = new[] { "O-C02-S03.C01", "O-C02-S03.C02", "O-C02-S03.C03", "O-C02-S03.C04" }; // 네 구조 근거 뒤에만 중간 보스 완료

            var combat = Route("C02-S02"); // 경고와 주민 보호 교전
            combat.points = new[] // 실제 대화와 확인 순서
            {
                Point(combat, "카르덴의 영역 경고", new Vector3(-10f, 4f, 8f)), // 영역 침범 전 경고 전달
                Point(combat, "조사대 구조 목적과 주민 대기 위치", new Vector3(0f, 4f, 11f), 1) // 주민 위치 확인 전 실제 교전 차단
            };
            var rescue = Route("C02-S03"); // 지지대 붕괴와 즉시 구조
            Transform debris = TrialMarker(rescue.markers.transform, "안전 거리에서 붕괴 확인", new Vector3(-14f, 4f, 2f), Vector3.one, font); // 잔해 고정 출현 위치와 떨어진 확인 지점
            Transform rescueSignal = TrialMarker(rescue.markers.transform, "부상 개체 접근 공간 확보", new Vector3(18f, 11f, 27f), Vector3.one, font); // 위험 해소 후 카르덴에게 주는 구조 신호
            rescue.points = new[] { Point(rescue, "서로 무기를 낮추고 구조 완료 확인", new Vector3(-8f, 4f, 39f), 4) }; // 양측이 떨어진 대화 거리
            var refuge = Route("C02-S04"); // 정산 뒤 안전한 피난 사정 확인
            refuge.points = new[] // 조건별 실제 확인 장소
            {
                Point(refuge, "이동과 휴식의 흔적", new Vector3(24f, 8f, 44f), 1), // 피난 사정을 확인할 실제 흔적
                Point(refuge, "서식지 붕괴와 피난 기록", new Vector3(18f, 9f, 45f), 2), // 카르덴의 제한된 피난 기록
                Point(refuge, "주민 구조 목적 설명", new Vector3(7f, 4f, 45f), 3), // 대피 장소의 주민 구조 설명
                Point(refuge, "지도 위 통행 논의 동의", new Vector3(12f, 6f, 48f), 4) // 실제 장소에서 카르덴 응답 확인
            };
            var truce = Route("C02-S05"); // 대피에 한정된 통행 협상
            truce.points = new[] // 분리된 통로와 합의 범위의 실제 확인
            {
                Point(truce, "지도와 양쪽 통로 비교", new Vector3(12f, 6f, 48f), 1), // 사람과 마물의 서로 다른 이동 구간
                Point(truce, "이번 대피에 한정된 휴전", new Vector3(18f, 8f, 48f), 2), // 영구 휴전 없이 당일 대피 합의
                Point(truce, "구조 인력 철수 구간", new Vector3(0f, 3f, 51f), 3), // 주민 쪽 구조 인력 동선 표시
                Point(truce, "좁은 구간의 대기와 통과 순서", new Vector3(8f, 4f, 54f), 4), // 실제 공간에서 정한 한쪽 대기 순서
                Point(truce, "카르덴의 멈춤과 후퇴 신호 응답", new Vector3(16f, 7f, 53f), 5) // 양방향 확인의 현장 지점
            };
            var withdrawal = Route("C02-S06"); // 합의 뒤 실제 분리 대피
            withdrawal.points = new[] // 양측의 물리 이동을 시작하는 교신 위치
            {
                Point(withdrawal, "양쪽 경로와 정지 신호 확인", new Vector3(8f, 4f, 53f), 1), // 멈춤 신호 뒤 지정 경로 유지
                Point(withdrawal, "카르덴 재개 신호 되확인", new Vector3(15f, 7f, 54f), 2) // 서로 확인한 뒤 주민 쪽 이동 시작
            };
            var port = Route("C02-S07"); // 항구 지원과 제3장 진입 연결
            port.points = new[] // 실제 항구 구역의 구조 기록 확인
            {
                Point(port, "항구 담당자와 당일 구조 공간", new Vector3(-12f, 4f, 69f), 1), // 부상자와 가족의 공간 확인
                Point(port, "다음 배의 연료와 수용 지원", new Vector3(-6f, 4f, 72f), 2), // 후속 보급 요청 근거
                Point(port, "공동 회의 요청과 구조·관측 기록", new Vector3(0f, 4f, 74f), 3), // 에테르폴리스 회의 자료 확인
                Point(port, "에테르폴리스 공동 접안장 연락", new Vector3(8f, 5f, 76f), 4) // 제2장 종료와 다음 출격 개방
            };

            Transform residentStart = Child(anchor, "주민 하부 경로 출발", new Vector3(0f, 0f, 12f)); // 하부 30wu 경로의 시작점
            Transform residentShelter = Child(anchor, "주민 임시 안전 지점", new Vector3(0f, 0f, 42f)); // 아래쪽 30wu 이동의 종점
            Transform residentFinal = Child(anchor, "항구 쪽 최종 주민 대피", new Vector3(0f, 0f, 69f)); // 휴전 뒤 사람 쪽 최종 대피점
            Transform creatureStart = Child(anchor, "마물 상부 경로 출발", new Vector3(24f, 8f, 18f)); // 위쪽 24wu 경로 시작점
            Transform creatureShelter = Child(anchor, "마물 임시 안전 지점", new Vector3(24f, 8f, 42f)); // 상부 24wu 이동의 종점
            Transform creatureFinal = Child(anchor, "마물 쪽 최종 대피", new Vector3(24f, 8f, 66f)); // 휴전 뒤 위쪽 별도 대피점
            Transform injuredSite = Child(anchor, "돌 사이 부상 마물 위치", new Vector3(25f, 11f, 25f)); // 카르덴이 실제 접근할 부상 개체
            Transform injuryAccess = Child(anchor, "카르덴 구조 접근 공간", new Vector3(25f, 11f, 24f)); // 4초 인계가 시작되는 구조 지점
            FlightStoryArrivalGate residentGate = Gate("resident_safe", residentShelter); // 주민 신원만 기록할 실제 도착 공간
            FlightStoryArrivalGate creatureGate = Gate("creature_safe", creatureShelter); // 마물 신원만 기록할 별도 도착 공간
            binding.arrivalGates = new[] { residentGate, creatureGate }; // 조사대 명단의 실제 구획 연결
            var manifest = new List<FlightStoryManifestEntry>(4); // 사용자가 승인한 시험 명단
            var roster = new[] // 두 주민과 부상·동행 마물의 별도 실체
            {
                Member("resident_01", "주민 1", "residents", residentStart, residentShelter, residentFinal, residentGate, -.85f, 2.5f), // 주민 경로의 첫 구조 대상
                Member("resident_02", "주민 2", "residents", residentStart, residentShelter, residentFinal, residentGate, .85f, 2.5f), // 주민 경로의 두 번째 구조 대상
                Member("creature_injured", "부상 마물", "creatures", creatureStart, creatureShelter, creatureFinal, creatureGate, -.85f, 3f), // 카르덴이 인수하는 명시된 부상 개체
                Member("creature_companion", "동행 마물", "creatures", creatureStart, creatureShelter, creatureFinal, creatureGate, .85f, 3f) // 별도 상부 경로의 동행 개체
            };
            roster[2].member.transform.position = injuredSite.position; // 부상 개체가 실제로 돌 사이에서 기다리는 시작 위치
            binding.expectedRoster = manifest.ToArray(); // 두 진영에 속한 네 신원의 명단
            binding.rosterReviewed = true; // 사용자 승인 시험 명단의 확인
            binding.Scene("C02-S03").allArrivals = true; // 즉시 구조의 마지막 개체까지 정산 조건
            binding.Scene("C02-S06").allArrivals = true; // 최종 분리 대피의 도착 조건
            var trial = binding.gameObject.AddComponent<FlightStoryChapterTwoEvacuation>(); // 실제 보스 저지와 구조 제어기
            trial.Configure(new[] { combat, rescue, refuge, truce, withdrawal, port }, roster, injuredSite, injuryAccess, rescueSignal, debris, support, collapseSupport, // 실제 구조와 보호 위치 연결
                binding.waves.Select(wave => TrialSignal(binding, wave.waveId == "W_C02_01" ? "C02-S02" : "C02-S03", wave.activationFact)).ToArray(), // 실제 배치의 순차 실행
                Clauses("C02-S03", 1, 2, 3), Clauses("C02-S06", 3, 4, 5), Clauses("C02-S02", 2, 3, 4)); // 원문의 단계별 완료 근거
            foreach (FlightStorySceneBinding sceneBinding in binding.scenes) // 열린 모든 장면의 실제 증거 생산자
            {
                Array.Fill(sceneBinding.evidenceProducers, trial); // 현장 로직을 통해서만 달성하는 장면 근거
            }
            binding.spatialSafetyReviewed = true; // 분리된 안전 경로와 카르덴 시험 배치 검증

            FlightStoryChapterTwoEvacuation.SceneRoute Route(string id) // 원문 장면에 해당하는 시험 표지 묶음
            {
                GameObject group = Child(anchor, id + " 현장 표지", Vector3.zero).gameObject; // 장면에서만 표시할 실제 위치 그룹
                group.SetActive(id == "C02-S02"); // 첫 경고 장면 외의 중복 표지 감춤
                return new FlightStoryChapterTwoEvacuation.SceneRoute { sceneId = id, markers = group }; // 원문 ID와 실제 표시 연결
            }

            FlightStoryChapterTwoEntry.Checkpoint Point(FlightStoryChapterTwoEvacuation.SceneRoute route, string label, Vector3 position, int clause = 0) // 현장 확인과 원문 근거의 연결
            {
                Transform focus = TrialMarker(route.markers.transform, label, position, Vector3.one, font); // 실제 플레이에서 확인할 접근 위치
                FlightStoryEvidenceSignal evidence = clause == 0 ? null : TrialSignal(binding, route.sceneId, $"O-{route.sceneId}.C{clause:00}"); // 확인 완료를 저장할 근거
                return new FlightStoryChapterTwoEntry.Checkpoint { focus = focus, evidence = evidence }; // 현재 단계의 위치와 확인 결과
            }

            FlightStoryEvidenceSignal[] Clauses(string id, params int[] numbers) // 현재 장면에서 조건으로 처리하는 근거
            {
                return numbers.Select(number => TrialSignal(binding, id, $"O-{id}.C{number:00}")).ToArray(); // 보호·인계·도착의 실제 출격 신호
            }

            FlightStoryArrivalGate Gate(string id, Transform shelter) // 서로 구분된 명단 도착 공간
            {
                BoxCollider volume = TrialVolume(anchor, shelter.name + " 확인", shelter.localPosition, new Vector3(6f, 4f, 6f)); // 두 대상이 간격을 유지해 도착할 실제 부피
                FlightStoryArrivalGate gate = volume.gameObject.AddComponent<FlightStoryArrivalGate>(); // 비행 경로에 연결할 도착 지점
                gate.Configure(id); // 올바른 명단만 받는 도착 ID
                return gate; // 검증된 별도 도착 공간
            }

            FlightStoryChapterTwoEvacuation.Evacuee Member(string id, string label, string group, Transform start, Transform shelter, Transform final, FlightStoryArrivalGate gate, float offset, float speed) // 승인한 구조 대상의 독립 이동 차선
            {
                Vector3 lane = Vector3.right * offset; // 같은 무리 안의 개별 간격
                Transform origin = Child(start, label + " 출발", lane); // 각 신원을 추적할 실제 대기 위치
                Transform shelterPoint = Child(shelter, label + " 집결", lane); // 첫 안전 도착의 개별 위치
                Transform finalPoint = Child(final, label + " 도착", lane); // 협상 이후 최종 도착 위치
                Transform marker = TrialMarker(anchor, label, origin.localPosition + start.localPosition, new Vector3(.7f, 1.3f, .7f), font); // 정식 모델 전의 실제 이동 시험 표지
                FlightStoryRosterMember member = marker.gameObject.AddComponent<FlightStoryRosterMember>(); // 실제 물리 표지와 영속 신원 연결
                member.Configure(id); // 명단 내에서 바뀌지 않는 신원
                manifest.Add(new FlightStoryManifestEntry { Id = id, GroupId = group, DestinationId = gate.DestinationId }); // 승인한 진영과 도착지의 연결
                return new FlightStoryChapterTwoEvacuation.Evacuee { member = member, start = origin, shelter = shelterPoint, final = finalPoint, gate = gate, speed = speed }; // 실제 움직일 대상과 경로
            }
        }

        private static void PopulateChapterTwoEntry(FlightStoryStageBinding binding, Font font) // 임시 영역 밖의 실제 접근 경로 구성
        {
            Transform anchor = binding.stageAnchor; // 제2장 시험 구역의 지역 좌표 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 외곽 암초를 피하는 관측 기준 높이
            BoxCollider boundary = TrialVolume(anchor, "임시 영역 안쪽", new Vector3(0f, 8f, 58f), new Vector3(28f, 18f, 30f)); // 현장에서 실제로 넘지 않는 표지선
            TrialMarker(anchor, "검은 깃과 붉은 천", new Vector3(0f, 5f, 43f), new Vector3(1f, 3f, 1f), font); // 장면 원문의 임시 영역 표지
            var points = new[] // 현장에서 먼저 확인하는 주민 위치와 별도의 항로
            {
                EntryPoint("창고의 고립 주민 표지", new Vector3(-8f, 0f, 12f)), // 아래 창고 구역의 주민 위치 확인
                EntryPoint("옛 관측소 주민 위치", new Vector3(8f, 4f, 17f), 1), // 두 주민 위치 묶음의 완료 근거
                EntryPoint("주민의 낮은 경로", new Vector3(0f, 0f, 23f)), // 아래쪽의 실제 사람 항로 확인
                EntryPoint("부상 마물의 높은 경로", new Vector3(12f, 11f, 24f)), // 주민과 갈라지는 위쪽 항로 확인
                EntryPoint("미확인 붕괴 구간", new Vector3(-13f, 4f, 29f), 2), // 두 항로와 붕괴 구간의 분리 확인
                EntryPoint("세라의 구조 역할과 신호", new Vector3(0f, 4f, 32f), 3), // 사전 구조 역할과 합류 신호
                EntryPoint("표지 밖 안전 지점에서 구조 목적 전달", new Vector3(0f, 4f, 38f), 4), // 무기를 낮춘 상태에서 임시 구역 밖 교신
                EntryPoint("조사 기록 확인", new Vector3(6f, 4f, 37f), 5) // 구조 목적 전달 뒤 영구 저장 준비
            };
            var entry = binding.gameObject.AddComponent<FlightStoryChapterTwoEntry>(); // 실제 거리와 경계를 검사하는 현장 실행기
            entry.Configure(points, boundary); // 확인 가능한 지점과 물리 제한 연결
            Array.Fill(binding.Scene("C02-S01").evidenceProducers, entry); // 모든 필수 근거의 실제 실행기 연결
            binding.spatialSafetyReviewed = true; // 장면 안전 지점의 시험 배치 완료

            FlightStoryChapterTwoEntry.Checkpoint EntryPoint(string label, Vector3 position, int clause = 0) // 현장 표지와 묶음 근거 생성
            {
                Transform focus = TrialMarker(anchor, label, position, Vector3.one, font); // 조종사가 찾을 위치와 화면 표시
                FlightStoryEvidenceSignal evidence = clause == 0 ? null : TrialSignal(binding, "C02-S01", $"O-C02-S01.C{clause:00}"); // 다음 조사 경계를 여는 실제 장면 근거
                return new FlightStoryChapterTwoEntry.Checkpoint { focus = focus, evidence = evidence }; // 런타임에 저장할 위치와 선택 근거
            }
        }
    }
}
