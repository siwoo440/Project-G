using System; // 제작 오류와 장면 경계
using System.Collections.Generic; // 스토리 제작 좌표 메모
using System.IO; // 기존 Unity 에셋 보호
using System.Linq; // 보호 예산과 원문 장면 조회
using UnityEditor; // 실제 바인딩 프리팹 기록
using UnityEngine; // 물길과 반대쪽 격리 지점의 물리 배치

namespace ProjectG.EditorTools // 프로젝트 G 스토리 제작 도구
{
    public sealed partial class FlightStoryAuthoringTools // 제4장 수로 호위와 문양 조사 제작
    {
        public static void CreateChapterFourWaterwayInBatch() // 실제 유리수로 호위 시험 프리팹 저장
        {
            const string path = BindingFolder + "/ST-4-2.prefab"; // 제4장 두 번째 정상 출격 경로
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta")) // 사용자 편집 에셋에 대한 배치 경계
            {
                throw new InvalidOperationException("기존 유리수로 에셋과 분리한 Unity 배치가 필요합니다."); // 기존 에셋 덮어쓰기 방지
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 카탈로그와 현장 좌표를 읽는 실제 제작기
            var root = new GameObject("ST-4-2"); // 유리수로 호위 전체의 실제 프리팹 루트
            try // 제작과 임시 Unity 객체의 정리 범위
            {
                tool.LoadCatalog(); // 런타임과 같은 원문 시트의 게임 자료
                FlightStoryStage stage = tool.catalog?.Stage("ST-4-2"); // 유리수로 호위와 문양 조사 구간
                GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 기존 장어 시험의 전투 틀
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 읽을 수 있는 기존 한글 표지 글꼴
                tool.enemyTemplate = enemy == null ? null : enemy.GetComponent<FlightEnemy>(); // 실제 유한 조우의 전투 개체
                Transform school = enemy == null ? null : enemy.transform.Find("Model"); // 공격 컴포넌트와 분리할 기존 소형 외형
                if (stage == null || tool.enemyTemplate == null || school == null || font == null) // 실제 제작에 필요한 에셋과 카탈로그 확인
                {
                    throw new InvalidOperationException("유리수로 카탈로그, 마물 외형과 한글 글꼴을 확인합니다."); // 누락된 실제 에셋의 제작 차단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 원문의 조우와 보호 예산의 실제 초안
                PopulateWaterway(binding, school, font); // 격리 거점, 통행 명단과 안전 장면 배치
                string[] issues = binding.Validate(tool.catalog); // 정상 출격과 같은 프리팹의 검증
                if (issues.Length != 0 || PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 현재 프리팹의 실제 저장 가능 여부
                {
                    throw new InvalidOperationException("유리수로 호위 프리팹 저장 실패\n" + string.Join("\n", issues)); // 구체적인 배치 연결 검증 오류
                }
                AssetDatabase.SaveAssets(); // 실제 출격 메뉴가 읽는 Unity 리소스 저장
                Debug.Log("[유리수로 시험 배치] 장어 1개체, 비공격 무리 3개체와 36wu 경로"); // 실제 제작한 명단과 항로
            }
            finally // 현재 배치에 쓰인 임시 Unity 객체
            {
                DestroyImmediate(root); // 시험 제작 임시 루트 정리
                DestroyImmediate(tool); // 실제 카탈로그 제작기 정리
            }
        }

        private static void PopulateWaterway(FlightStoryStageBinding binding, Transform school, Font font) // 호위와 경계 문양 조사의 확인 위치
        {
            Transform anchor = binding.stageAnchor; // AR-07 시트의 지역 좌표 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 외곽 암초를 피하는 실제 시험 배치 높이
            Transform escort = Child(anchor, "C04-S03 유리수로 호위", Vector3.zero); // 호위에서만 보이는 세계 배치
            var controls = new[] // 통행로와 격리 지점의 순서별 실제 확인
            {
                TrialMarker(escort, "허용된 바깥 통행로 진입", new Vector3(-12f, 3f, -6f), Vector3.one, font), // 시트의 허용 통행로 첫 확인
                TrialMarker(escort, "빈 바위 쪽으로 장어 유인", new Vector3(28f, 6f, 37f), Vector3.one, font), // 둥지 반대편의 별도 유인 공간
                TrialMarker(escort, "넘어진 귀환 표지 복구", new Vector3(-9f, 2f, 45f), new Vector3(.5f, 2f, .5f), font), // 실제 자세가 바뀌는 귀환 표지
                TrialMarker(escort, "약속한 대기 바위 집결", new Vector3(-15f, 4f, 54f), Vector3.one, font), // 무기 중지 뒤 모이는 약속 구역
                TrialMarker(escort, "우루의 표지와 접근 공간", new Vector3(-6f, 4f, 59f), Vector3.one, font), // 현지 연락 담당자의 실제 안전 접근
                TrialMarker(escort, "드러난 바깥 통행 표지", new Vector3(-17f, 4f, 3f), Vector3.one, font) // 현재 허용 경로의 독립된 가시 신호
            };
            controls[2].localRotation = Quaternion.Euler(0f, 0f, 82f); // 교전 장면에서 실제로 쓰러져 있는 표지
            Transform isolationCenter = Child(escort, "빈 바위 격리 중심", new Vector3(24f, 4f, 40f)); // 시트의 지정 장어 격리 지점
            Collider isolation = TrialVolume(escort, "빈 바위 안전 이탈 공역", isolationCenter.localPosition, new Vector3(10f, 8f, 10f)); // 장어가 실제 도착할 공역
            BoxCollider path = TrialVolume(escort, "통행 무리 보호 항로", new Vector3(-12f, 0f, 29f), new Vector3(10f, 7f, 32f)); // 무리가 안전 지점에 들어가기 전의 물리 통행로
            Collider returnArea = TrialVolume(escort, "조사대 귀환 안전 구역", new Vector3(-8f, 3f, 55f), new Vector3(18f, 10f, 16f)); // 장어가 가로지르지 않는 복귀 경계
            Collider nest = TrialVolume(escort, "장어를 유인하지 않는 둥지", new Vector3(3f, 3f, 60f), new Vector3(12f, 10f, 13f)); // 원문의 둥지와 별도 격리 구역
            FlightStoryWavePlacement wave = binding.Wave("W_C04_01"); // 현재 시도에서 단 한 번 나오는 장어
            wave.retreatTarget = isolationCenter; // 실제 빈 바위로 이어지는 유일한 격리 지점
            wave.approvedExitAirspace = isolation; // 저지·이탈 조건의 실제 공역
            wave.forbiddenExitVolumes = new[] { path, returnArea, nest }; // 생존 이탈로 인정할 수 없는 보호 구역
            wave.retreatSeconds = 2f; // 격리 지점까지의 시험 이탈 시간
            wave.automaticExitSeconds = 30f; // 장어가 같은 방향으로 물러나는 시트의 시간
            wave.safetySceneId = "C04-S03"; // 정산 전에 격리를 확인할 실제 교전 장면
            wave.safetyFacts = new[] { "O-C04-S03.C01" }; // 장어가 실제 격리 공역에 들어간 근거
            FlightStoryProtectedBody barrier = binding.protections.Single().body; // 원문의 호위 구간 공유 보호 내구
            barrier.transform.SetParent(escort, false); // 안전 장면에는 중복 전장을 만들지 않는 보호 몸체
            BindObservatoryBody(barrier, "통행 무리와 귀환 표지 보호", new Vector3(-11f, 1f, 43f), new Vector3(2f, .8f, 2f), 2f); // 수로 보호 예산의 실제 피격 위치

            BoxCollider arrivalVolume = TrialVolume(escort, "무리의 통행로 밖 안전 위치", new Vector3(-12f, 0f, 49f), new Vector3(9f, 6f, 7f)); // 후미까지 통과한 위치의 물리 판정
            var gate = arrivalVolume.gameObject.AddComponent<FlightStoryArrivalGate>(); // 지정된 세 개체만 도착 기록
            gate.Configure("waterway_safe"); // 무리와 연결한 고정 도착 ID
            binding.arrivalGates = new[] { gate }; // 현재 명단의 실제 집결 공역
            var roster = new FlightStoryChapterFourWaterway.Traveller[3]; // 사용자 승인 기존 소형 마물 세 개체
            for (int index = 0; index < roster.Length; index++) // 서로 떨어져 이동하는 개체별 물리 경로
            {
                string identity = $"waterway_traveller_{index + 1}"; // 같은 종류여도 구별되는 각 개체 신원
                float x = -12f + (index - 1) * 1.6f; // 기존 로컬 경로 안의 분리된 비행 간격
                Transform body = Child(escort, $"비공격 통행 개체 {index + 1}", new Vector3(x, 0f, 13f)); // 실제 각 개체가 출발하는 위치
                Transform art = Instantiate(school, body); // 사용자가 승인한 기존 소형 외형
                foreach (Collider collider in art.GetComponentsInChildren<Collider>(true)) // 외형의 충돌 성분 조회
                {
                    DestroyImmediate(collider); // 공격 대상·충돌·보상과 분리한 시각 모델
                }
                var member = body.gameObject.AddComponent<FlightStoryRosterMember>(); // 현재 출격의 실제 개체 신원
                member.Configure(identity); // 뒤처진 마지막 개체까지 추적할 실제 ID
                Transform destination = Child(escort, $"통행 개체 {index + 1} 도착", new Vector3(x, 0f, 49f)); // 36wu 이동 뒤의 각 안전 위치
                roster[index] = new FlightStoryChapterFourWaterway.Traveller { member = member, destination = destination }; // 실제 이탈과 개별 도착 연결
            }
            binding.expectedRoster = roster.Select(item => new FlightStoryManifestEntry { Id = item.member.EntityId, GroupId = "waterway_travellers", DestinationId = gate.DestinationId }).ToArray(); // 마지막 개체까지 확인할 세 신원
            binding.rosterReviewed = true; // 사용자가 승인한 시험 명단
            string[] crewNames = { "아리아", "리안", "루미", "세라", "녹스", "이리스" }; // 원문의 여섯 조사대 인력
            var crew = new Transform[crewNames.Length]; // 실제 지정 위치로 움직이는 조작 외 인원
            for (int index = 0; index < crew.Length; index++) // 서로 겹치지 않는 시험 표지의 시작 위치
            {
                crew[index] = TrialMarker(anchor, crewNames[index], new Vector3(-17f + index % 3 * 1.5f, 4f, 40f + index / 3 * 1.4f), new Vector3(.5f, 1.5f, .5f), font); // 원문 조사대의 비전투 물리 표지
            }
            Transform returnHome = Child(anchor, "안정화 통로 조사대 귀환점", new Vector3(-14f, 4f, 12f)); // 실제 허용 복귀의 최종 위치
            var safeScenes = new[] // 장어 호위 정산 뒤 남는 안전 조사와 귀환
            {
                Investigation("C04-S04", 48f, "정지 표지와 조사대 여섯 명", "우루의 지도 화살표 되읽기", "원래 귀환 조건과 방문 허가", "경계잇기회 연락 기록"), // 연락 담당자의 제한된 통행 허가
                Investigation("C04-S05", 57f, "스케치와 문양의 비대칭 선 비교", "모렌의 기록과 보수 순서", "틸라가 새긴 접촉면 확인", "흔들림 감소 목적 대조", "틸라 표기와 출처별 기록"), // 문양의 제작 시점과 목적 기록
                Investigation("C04-S06", 43f, "높이 선과 흔들림 점의 되읽기", "정지·대기·귀환 표지 구분", "영창과 계측 역할 대조", "베라와 우루의 안정·허가 확인", "사본 보존과 승인된 복귀 통로"), // 조사 기록을 가지고 실제 허가 구역으로 복귀
                Investigation("C04-S07", 13f, "조사대 여섯 명 귀환과 부상 보고", "가시성과 왕복 시야 공동 기록", "관측 단위와 재확인 조건", "오르벨 공적 관측 신청") // 제4장 완료와 이후 조사 신청
            };
            Transform returnMarkers = safeScenes[2].markers.transform; // 실제 복귀 장면에서만 보이는 표지 루트
            Transform[] approvedReturn = // 조종사가 순서대로 건너는 실제 복귀 지점
            {
                TrialMarker(returnMarkers, "바깥 물길의 복귀 표지 통과", new Vector3(-13f, 4f, 43f), Vector3.one, font), // 허가받은 바깥 경로의 첫 복귀 표지
                TrialMarker(returnMarkers, "안정화 통로 입구 통과", new Vector3(-14f, 4f, 26f), Vector3.one, font) // 원래 왕복 방향을 유지하는 중간 확인
            };
            safeScenes[2].points[4].focus.position = returnHome.position; // 마지막 F 확인의 실제 인간 측 안전 위치
            var flow = binding.gameObject.AddComponent<FlightStoryChapterFourWaterway>(); // 실제 물리 호위와 안전 확인의 실행기
            FlightStoryEvidenceSignal[] facts = Enumerable.Range(1, 4).Select(n => TrialSignal(binding, "C04-S03", $"O-C04-S03.C{n:00}")).ToArray(); // 원문 호위의 네 물리 근거
            flow.Configure(escort.gameObject, controls, isolationCenter, isolation, roster, arrivalVolume, gate, crew, returnHome, approvedReturn, // 실제 이동과 격리에서 유지할 조사 인원
                safeScenes, TrialSignal(binding, "C04-S03", wave.activationFact), facts); // 조사 장면과 순서별 실제 근거
            foreach (FlightStorySceneBinding scene in binding.scenes) // 전투와 안전 장면의 실제 근거 생산자
            {
                Array.Fill(scene.evidenceProducers, flow); // 현장 조건을 확인하는 현재 출격의 실행기
            }
            binding.Scene("C04-S03").allArrivals = true; // 무리 후미 도착 이전 정산 차단
            binding.spatialSafetyReviewed = true; // 기존 외곽 씬에 연결한 물리 시험 위치

            FlightStoryChapterFourWaterway.Investigation Investigation(string id, float z, params string[] labels) // 확인할 문양과 안전 자료의 장면별 표지
            {
                Transform group = Child(anchor, id + " 안전 조사 위치", Vector3.zero); // 다른 조사 장면과 분리한 확인 위치
                group.gameObject.SetActive(false); // 호위가 끝난 뒤 해당 안전 장면만 표시
                var points = new FlightStoryChapterTwoEntry.Checkpoint[labels.Length]; // 원문의 순차 조사 위치
                for (int index = 0; index < points.Length; index++) // 서로 다른 지점에서 확인하는 실제 자료
                {
                    float x = index % 2 == 0 ? -8f : 5f; // 화면과 비행에서 겹치지 않는 확인 위치
                    Transform focus = TrialMarker(group, labels[index], new Vector3(x, 4f, z + index * 4f), Vector3.one, font); // 조종사가 접근할 실제 표시
                    FlightStoryEvidenceSignal evidence = TrialSignal(binding, id, $"O-{id}.C{index + 1:00}"); // 원문의 현재 절과 표시 연결
                    points[index] = new FlightStoryChapterTwoEntry.Checkpoint { focus = focus, evidence = evidence }; // 조사 한 항목의 실제 확인 위치와 근거
                }
                return new FlightStoryChapterFourWaterway.Investigation { sceneId = id, markers = group.gameObject, points = points }; // 특정 안전 장면의 실제 자료 묶음
            }
        }
    }
}
