using System; // 배치 검증과 오류 전달
using System.Collections.Generic; // 카탈로그 좌표 추적
using System.IO; // 기존 에셋 보존
using System.Linq; // 실제 보호 내구와 항로 조회
using UnityEditor; // Unity 프리팹 저장
using UnityEngine; // 비공격 모델과 현장 지점 배치

namespace ProjectG.EditorTools // 프로젝트 G 제작 영역
{
    public sealed partial class FlightStoryAuthoringTools // 공통 시나리오 제작 도구
    {
        public static void CreateChapterOneTrialInBatch() // 1장 첫 조사와 무리 우회 시험 프리팹 조립
        {
            SaveChapterOneTrial(BindingFolder + "/ST-1-1.prefab"); // 정상 출격 메뉴가 사용하는 새 구간 경로
        }

        public static void ExportChapterOneTrialReplacementInBatch() // 사용자 파일과 분리한 현장 프리팹 교체본
        {
            string output = Environment.GetEnvironmentVariable("PROJECT_G_CHAPTER_TRIAL_OUTPUT"); // 작업 폴더의 별도 출력 경로
            if (!Application.isBatchMode || string.IsNullOrWhiteSpace(output) || !Path.IsPathFullyQualified(output)) // 실제로 주어진 출력 위치 확인
            {
                throw new InvalidOperationException("1장 시험 프리팹의 절대 출력 경로를 지정합니다."); // 기존 자산과 분리된 출력만 허용
            }
            string folder = "Assets/__StoryChapterTrial_" + Guid.NewGuid().ToString("N"); // 원래 씬과 분리된 임시 Unity 폴더
            string path = folder + "/ST-1-1.prefab"; // 정상 프리팹 이름의 별도 검증 자산
            try // 실제 프리팹 저장과 임시 자산 회수
            {
                SaveChapterOneTrial(path); // 동일한 제작 경로의 실제 에셋 저장
                using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write); // 기존 출력 파일 보존
                using var prefab = File.OpenRead(path); // Unity가 생성한 실제 교체본
                prefab.CopyTo(file); // 원래 프리팹은 그대로 두고 교체본만 출력
            }
            finally // 이번에 만든 임시 Unity 자산의 정리
            {
                if (AssetDatabase.IsValidFolder(folder)) // 작업 중 실제 생성한 경로 확인
                {
                    AssetDatabase.DeleteAsset(folder); // 임시 제작 폴더만 회수
                }
            }
        }

        private static void SaveChapterOneTrial(string path) // 새 에셋과 교체용 시험 에셋의 공통 저장
        {
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null) // 기존 작업 파일을 보존하는 CLI 전용 경계
            {
                throw new InvalidOperationException("기존 1장 시험 프리팹을 보존합니다. 새 파일을 배치로 제작합니다."); // 승인된 새 에셋만 생성
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 실제 시트 좌표를 해석하는 기존 제작기
            var root = new GameObject("ST-1-1"); // 1장 첫 출격의 현장 배치 루트
            try // 기존 편집 상태와 분리된 임시 제작
            {
                tool.LoadCatalog(); // 게임이 실제로 읽는 시나리오 확인
                FlightStoryStage stage = tool.catalog?.Stage("ST-1-1"); // 수송선과 공격 개체 분리 구간
                GameObject template = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 기존 소형 마물의 원본 에셋
                tool.enemyTemplate = template == null ? null : template.GetComponent<FlightEnemy>(); // 전투에 쓰는 지정 단일 적 템플릿
                Transform model = template == null ? null : template.transform.Find("Model"); // 비공격 무리의 전투 기능을 제외한 모델
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 기존 한글 표지 글꼴
                if (stage == null || tool.enemyTemplate == null || model == null || font == null) // 승인한 기존 자산과 원문 확인
                {
                    throw new InvalidOperationException("1장 카탈로그, 기존 소형 마물 모델 또는 표시 글꼴을 확인합니다."); // 참조 없는 에셋의 제작 중단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 원문의 장면·보호·유한 웨이브 조립
                PopulateChapterOne(binding, model, font); // 실제 수송선과 비공격 무리 배치
                string[] issues = binding.Validate(tool.catalog); // 선택 메뉴와 같은 출격 요건
                if (issues.Length != 0) // 각 장면과 이탈 공간의 연결 오류 검출
                {
                    throw new InvalidOperationException(string.Join("\n", issues)); // 정확한 연결 오류의 배치 출력
                }
                EnsureFolder(path.Substring(0, path.LastIndexOf('/'))); // 새 구간 또는 임시 교체 폴더 준비
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제에 저장된 프리팹 검사
                {
                    throw new InvalidOperationException("1장 시험 프리팹 저장에 실패했습니다."); // 생성되지 않은 임무의 출격 차단
                }
                AssetDatabase.SaveAssets(); // 기존 카탈로그 참조를 포함한 프리팹 기록
                Debug.Log("[1장 시험 배치] C01-S01~C01-S03 관측·수송선·비공격 무리 3개체 저장"); // 실제 생성된 시험 범위 기록
            }
            finally // 화면을 열지 않은 임시 제작 객체 정리
            {
                DestroyImmediate(root); // 현재 제작에서 만든 루트만 삭제
                DestroyImmediate(tool); // 실제 제작기의 임시 인스턴스 해제
            }
        }

        private static void PopulateChapterOne(FlightStoryStageBinding binding, Transform model, Font font) // 1장 물리 항로와 관측 근거 구성
        {
            Transform anchor = binding.stageAnchor; // 시트의 지역 좌표 원점
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 기존 외곽 암초와 분리되는 시험 항로의 기준 높이
            Transform one = Child(anchor, "C01-S01 항로 관측", Vector3.zero); // 첫 장면의 실제 표지 묶음
            Transform two = Child(anchor, "C01-S02 예비 항로", Vector3.zero); // 운송업자 확인 지점
            Transform three = Child(anchor, "C01-S03 공격 개체 식별", Vector3.zero); // 단일 전투 시작 관측
            Transform shipStart = Child(anchor, "수송선 대기", new Vector3(0f, 4f, 0f)); // 시트의 주민 항로 출발
            Transform shipEnd = Child(anchor, "수송선 안전 통과", new Vector3(0f, 4f, 24f)); // 같은 고도의 24wu 항로 종점
            Transform ship = TrialMarker(anchor, "주민 수송선", shipStart.localPosition, new Vector3(4f, 1f, 3.8f), font); // 주민 항로의 시험 선체
            FlightStoryProtectionBinding body = binding.protections.Single(); // 180의 단일 수송선 내구
            body.body.transform.position = ship.position; // 외형과 같은 위치의 보호 중심
            ship.SetParent(body.body.transform, true); // 물리 중심을 따라가는 수송선 외형
            body.body.Configure(body.id, 3f, Vector3.zero); // 선체 크기에 맞는 시험 충돌 중심
            Vector3 bypass = new Vector3(24f, -4f, 65f); // 사람의 항로와 분리한 하단 마물 우회 지점
            BoxCollider arrivals = TrialVolume(anchor, "비공격 무리 이탈 공역", bypass, new Vector3(12f, 5f, 14f)); // 전원 실제 도착을 확인할 부피
            BoxCollider corridor = TrialVolume(anchor, "비공격 무리의 하단 우회로", new Vector3(23f, -4f, 43f), new Vector3(10f, 6f, 58f)); // 주민과 마물이 겹치지 않는 시트의 x18~28 통로
            var flock = new Transform[3]; // 사용자 확인을 받은 기존 소형 마물 세 개체
            var origins = new Transform[flock.Length]; // 각 개체가 처음 움직일 지점
            var exits = new Transform[flock.Length]; // 각 개체가 도달할 물리 위치
            for (int index = 0; index < flock.Length; index++) // 모델을 개별 등록하여 마지막 개체 도착까지 확인
            {
                float cross = (index - 1) * 1.6f; // x18~28 안에서 서로 겹치지 않는 가로 간격
                Vector3 start = new Vector3(24f + cross, -4f, 16f + index * 2f); // 하단 우회로에 있는 초기 위치
                origins[index] = Child(anchor, $"비공격 출발 {index + 1}", start); // 개별 초기 경로
                exits[index] = Child(anchor, $"비공격 이탈 {index + 1}", bypass + new Vector3(cross, 0f, index * 2f - 2f)); // 도착 부피 안의 개별 지점
                flock[index] = Instantiate(model.gameObject, anchor).transform; // 기존 소형 마물의 시각 모델만 사용
                flock[index].name = $"비공격 소형 마물 {index + 1}"; // 무리에서 구별되는 시험 모델
                flock[index].localPosition = start; // 현재 개체의 실제 이동 시작점
                flock[index].localScale = Vector3.one * .65f; // 소형 비공격 무리의 시험 표시 크기
            }
            FlightStoryWavePlacement wave = binding.Wave("W_C01_01"); // 항로를 공격하는 유일한 웨이브
            Vector3 rayExit = new Vector3(-24f, 14f, 76f); // 시트의 비살상 마물 이탈 위치
            wave.retreatTarget = Child(anchor, "중갑 비늘가오리 이탈 지점", rayExit); // 4초 물리 이탈의 실제 목표
            wave.retreatSeconds = 4f; // 출처의 저지 후 이탈 시간
            wave.approvedExitAirspace = TrialVolume(anchor, "중갑 비늘가오리 이탈 공역", rayExit, new Vector3(12f, 12f, 12f)); // 수송로와 다른 방향의 종료 볼륨
            wave.forbiddenExitVolumes = new Collider[] { TrialVolume(anchor, "수송선 보호 항로", new Vector3(0f, 4f, 12f), new Vector3(12f, 8f, 30f)), corridor, arrivals }; // 주민과 비공격 마물 양쪽 경로 보호
            wave.safetySceneId = "C01-S03"; // 정예 해결 계수를 확정할 장면
            wave.safetyFacts = new[] { "O-C01-S03.C01", "O-C01-S03.C02", "O-C01-S03.C03" }; // 식별·저지·안전 이탈의 공동 요건
            var trail = binding.gameObject.AddComponent<FlightStoryChapterOneTrial>(); // 현재 장면의 실제 현장 작업
            var survey = new[] // 실제 이동하고 조사하는 첫 장면
            {
                ChapterPoint(binding, "C01-S01", TrialMarker(one, "기존 항로와 오늘의 우회 지도", new Vector3(-5f, 4f, 4f), Vector3.one, font), 1), // 주민 항로와 우회 구간의 대조
                ChapterPoint(binding, "C01-S01", TrialMarker(one, "풍향과 무리의 진행 방향", new Vector3(3f, 4f, 10f), Vector3.one, font), 2), // 풍향과 독립적으로 보는 무리
                ChapterPoint(binding, "C01-S01", TrialMarker(one, "작은 무리 감속 관측", new Vector3(13f, 4f, 18f), Vector3.one, font), 3, needsFlock: true), // 실제 감속을 확인하는 안전 지점
                ChapterPoint(binding, "C01-S01", TrialMarker(one, "교차 위치와 현재 관측 시각", new Vector3(6f, 4f, 22f), Vector3.one, font), 4) // 주민 항로와의 교차 관측
            };
            var preparation = new[] // 공격 지점과 실제 고도별 예비 경로
            {
                ChapterPoint(binding, "C01-S02", TrialMarker(two, "운송업자 피해 보고", new Vector3(-4f, 4f, 7f), Vector3.one, font), 1), // 공격 지점과 화물 목적지 확인
                ChapterPoint(binding, "C01-S02", TrialMarker(two, "공격 개체와 통과 무리 분류", new Vector3(7f, 4f, 17f), Vector3.one, font), 2), // 행동 근거에 따른 개체 구분
                ChapterPoint(binding, "C01-S02", TrialMarker(two, "예비 항로의 실제 통과 지점", new Vector3(-16f, 4f, 31f), Vector3.one, font), 3), // 표시된 경로 중 직접 확인한 지점
                ChapterPoint(binding, "C01-S02", TrialMarker(two, "운송업자 대기와 다음 연락", new Vector3(-4f, 4f, 13f), Vector3.one, font), 4) // 현지 대기와 연락 시간 보고
            };
            Transform watch = TrialMarker(three, "중갑 비늘가오리 접근·우회로 확인", new Vector3(-4f, 4f, 17f), Vector3.one, font); // 실제 조우가 표시될 확인 위치
            var engagement = new FlightStoryChapterOneTrial.Checkpoint { focus = watch, evidence = new[] { TrialSignal(binding, "C01-S03", wave.activationFact) } }; // 안전한 우회 확인 이후의 첫 웨이브 시작
            trail.Configure(survey, preparation, engagement, new[] { one.gameObject, two.gameObject, three.gameObject }, flock, origins, exits, arrivals, corridor, body.body, shipStart, shipEnd, TrialSignal(binding, "C01-S03", "O-C01-S03.C03"), TrialSignal(binding, "C01-S03", "O-C01-S03.C02"), TrialSignal(binding, "C01-S03", "O-C01-S03.C01")); // 공격 예고·무리 이탈·운항의 각 실제 근거
            foreach (FlightStorySceneBinding scene in binding.scenes) // 1장 첫 임무의 세 장면
            {
                Array.Fill(scene.evidenceProducers, trail); // 실제 배치와 센서에 기반한 확인 작업
            }
            two.gameObject.SetActive(false); // 첫 장면과 겹치는 안내 숨김
            three.gameObject.SetActive(false); // 교전 전까지 적 관측 표지 숨김
            binding.spatialSafetyReviewed = true; // 이 시험 프리팹의 실제 검증 기준
        }

        private static FlightStoryChapterOneTrial.Checkpoint ChapterPoint(FlightStoryStageBinding binding, string scene, Transform focus, int clause, bool needsFlock = false) // 원문 증거와 실제 접근 위치의 연결
        {
            FlightStoryEvidenceSignal fact = TrialSignal(binding, scene, $"O-{scene}.C{clause:00}"); // 현재 장면의 원문 근거
            return new FlightStoryChapterOneTrial.Checkpoint { focus = focus, evidence = new[] { fact }, needsFlockObservation = needsFlock }; // 실제 작업 지점의 장면 생산자
        }
    }
}
