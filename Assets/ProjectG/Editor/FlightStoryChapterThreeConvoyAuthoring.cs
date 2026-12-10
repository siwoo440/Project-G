using System; // 제작 오류와 본편 근거 배열
using System.Collections.Generic; // 기존 제작기의 좌표 메모
using System.IO; // 기존 Unity 프리팹 보호
using System.Linq; // 두 선박의 별도 내구 연결
using UnityEditor; // 실제 Unity 프리팹 생성
using UnityEngine; // 보급 항로와 탑승 위치 배치

namespace ProjectG.EditorTools // 프로젝트 G 제작 도구
{
    public sealed partial class FlightStoryAuthoringTools // 제3장 호위 에셋 제작
    {
        public static void CreateChapterThreeConvoyInBatch() // 비상 보급 호위의 실제 시험 프리팹 제작
        {
            const string path = BindingFolder + "/ST-3-1.prefab"; // 정상 출격의 제3장 첫 바인딩 경로
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta")) // 실제 사용자 파일과 배치 작업 구분
            {
                throw new InvalidOperationException("기존 제3장 보급 호위 에셋과 분리된 Unity 배치가 필요합니다."); // 기존 에셋의 덮어쓰기 방지
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 실제 스토리 카탈로그 제작 루트
            var root = new GameObject("ST-3-1"); // 보급 호위의 독립 출격 프리팹
            try // 시험 작업의 생성과 정리 범위
            {
                tool.LoadCatalog(); // 사용자 원문에 연결된 게임 데이터
                FlightStoryStage stage = tool.catalog?.Stage("ST-3-1"); // 제3장의 보급 호위 구간
                GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 기존 스토리 공용 마물
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 선명한 한글 시험 표지의 실제 폰트
                tool.enemyTemplate = enemy == null ? null : enemy.GetComponent<FlightEnemy>(); // 지정 접근 개체의 전투 에셋
                Transform schoolModel = enemy == null ? null : enemy.transform.Find("Model"); // 비공격 무리에 쓰는 기존 소형 외형
                if (stage == null || tool.enemyTemplate == null || schoolModel == null || font == null) // 검증할 실제 원문과 에셋 준비 확인
                {
                    throw new InvalidOperationException("보급 호위의 데이터, 마물 모델과 한글 글꼴을 확인합니다."); // 누락 자료로 출격 제작 차단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 시트의 원문 웨이브와 선박 보호 예산
                PopulateConvoy(binding, font, schoolModel); // 실제 보급 항로와 승인한 탑승 명단
                string[] issues = binding.Validate(tool.catalog); // 정상 임무 메뉴의 실제 연결 검사
                if (issues.Length != 0 || PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 바인딩 검증과 파일 생성 결과
                {
                    throw new InvalidOperationException("보급 호위 프리팹 저장 실패\n" + string.Join("\n", issues)); // 구체적인 배치 검증 오류
                }
                AssetDatabase.SaveAssets(); // 정상 출격에 쓰는 프리팹 기록
                Debug.Log("[제3장 보급 시험 배치] 북쪽 80wu 항로, 선박 2대, 의료 명단 2명"); // 저장한 실제 호위 시험 범위
            }
            finally // 현재 제작에서 만든 임시 객체 정리
            {
                DestroyImmediate(root); // 임시 Unity 루트 삭제
                DestroyImmediate(tool); // 현재 제작 도구의 객체 해제
            }
        }

        private static void PopulateConvoy(FlightStoryStageBinding binding, Font font, Transform model) // 보급 호위의 실제 안전 경로와 장면 배치
        {
            Transform anchor = binding.stageAnchor; // 시트 전장의 좌표 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 외곽 하늘섬 지형과의 시험 간격
            var briefing = new[] // 장면 순서에 맞춘 비전투 작업과 약속
            {
                Prepare("C03-S01", new[] { "대피소와 연료 배정 지도", "의무팀 접근과 환자 승선", "서쪽 보급섬 출력 하락 보고", "베라의 정비 구역 연락" }), // 대피소·출력과 정비 구역 진입
                Prepare("C03-S02", new[] { "보정 계측기와 관리실 기록", "기관사의 보급 지연 기록", "소비량과 안전 여유분 계산", "관리실 계산표 송신", "베라의 현장 기술 지원" }), // 독립 기록 대조와 실제 유지량 계산
                Prepare("C03-S03", new[] { "유지 연료와 지연 여유분 확보", "관리실 봉인과 연료 적재", "구조선과 의료 동승 명단", "세 지역의 보급 분담 확인", "임시 분담 기록과 출발 준비" }) // 선박별 화물과 승인
            };
            Transform field = Child(anchor, "C03-S04 비상 보급 호위 현장", Vector3.zero); // 다른 서사 장면과 분리한 실제 호위 공간
            var route = new[] // 시트의 북쪽 80wu 접안 항로
            {
                Child(field, "공동 접안장", new Vector3(0f, 0f, 0f)), // 보급선의 출발과 구조선의 도착
                Child(field, "40wu 북쪽 우회 합류", new Vector3(0f, 0f, 40f)), // 기울어진 접안대 회피 시점
                Child(field, "북쪽 외곽 대기점", new Vector3(-20f, 0f, 40f)), // 두 선박의 실제 우회 꼭짓점
                Child(field, "북쪽 하역 접안장", new Vector3(-20f, 0f, 60f)) // 지정 북쪽 하역 위치
            };
            FlightStoryProtectedBody supply = binding.protections.Single(p => p.id == "supply_ship").body; // 보급선의 240 보호 예산
            FlightStoryProtectedBody rescue = binding.protections.Single(p => p.id == "rescue_ship").body; // 별도 구조선의 240 보호 예산
            supply.transform.SetParent(field, false); // 교전 장면에서만 보이는 보급선
            rescue.transform.SetParent(field, false); // 교전 장면에서만 보이는 구조선
            BindObservatoryBody(supply, "유지 연료 보급선", route[0].localPosition, new Vector3(3f, 2f, 6f), 2f); // 봉인된 화물과 실제 선체 보호 반경
            BindObservatoryBody(rescue, "의료 구조선", route[2].localPosition + Vector3.up * 5f, new Vector3(2.6f, 1.6f, 5f), 1.8f); // 같은 대기점에서 시각적으로 분리된 실제 선박
            var controls = new[] // 운항마다 서로 구별되는 교신 위치
            {
                TrialMarker(field, "봉인 화물과 승선 명단 출발 확인", new Vector3(-6f, 3f, -6f), Vector3.one, font), // 실제 보급 호위 시작 교신
                TrialMarker(field, "북쪽 진입 표지", new Vector3(-8f, 4f, 39f), Vector3.one, font), // 40wu 첫 합류 뒤 우회 확인
                TrialMarker(field, "보급선 접안과 하역 시작", new Vector3(-25f, 3f, 57f), Vector3.one, font), // 선박 반경과 떨어진 하역 위치
                TrialMarker(field, "관리실의 연료 인수와 공급 연결", new Vector3(-29f, 4f, 62f), Vector3.one, font), // 장치와 독립된 인수 담당자 위치
                TrialMarker(field, "의무팀 환자·보호자 승선 확인", new Vector3(-14f, 4f, 62f), Vector3.one, font), // 구조선의 별도 의료 승선 위치
                TrialMarker(field, "귀환 인원과 화물 인계", new Vector3(-6f, 3f, -3f), Vector3.one, font), // 공동 접안장 인수 담당자
                Child(field, "보급선 접안 공간 양보 위치", new Vector3(-28f, 0f, 60f)) // 두 선박의 실제 접안 공간 분리
            };

            Transform[] school = new Transform[2]; // 출현 위협 수에 포함하지 않는 시험 무리
            Transform[] exits = new Transform[school.Length]; // 선박과 분리되는 저고도 이탈 지점
            for (int index = 0; index < school.Length; index++) // 실제 두 시각 개체의 독립 경로
            {
                float side = index == 0 ? -1f : 1f; // 보급선 중앙과 분리한 좌우 방향
                school[index] = Child(field, $"비공격 마물 {index + 1}", new Vector3(side * 10f, -4f, 18f)); // 먹이 무리의 실제 시험 출발 좌표
                Transform art = Instantiate(model, school[index]); // 공격 컴포넌트가 없는 기존 외형
                foreach (Collider collider in art.GetComponentsInChildren<Collider>(true)) // 외형에 들어 있는 실제 충돌 판정 확인
                {
                    DestroyImmediate(collider); // 비공격 무리의 피격과 비행 충돌 제거
                }
                exits[index] = Child(field, $"비공격 무리 이탈 {index + 1}", new Vector3(side * 33f, -6f, 31f)); // 현재 선박 항로와 겹치지 않는 안전 출구
            }

            BoxCollider home = TrialVolume(field, "공동 접안장 인원 인수", Vector3.zero, new Vector3(7f, 5f, 8f)); // 귀환 명단을 확인하는 실제 공역
            var arrival = home.gameObject.AddComponent<FlightStoryArrivalGate>(); // 사람마다 지정한 안전 도착 확인
            arrival.Configure("convoy_home"); // 귀환 인원만 받는 공동 접안장 ID
            binding.arrivalGates = new[] { arrival }; // 명단의 유일한 실제 귀환 장소
            FlightStoryChapterThreeConvoy.Passenger[] passengers = new[] // 사용자 확인을 받은 의료 명단
            {
                CreatePassenger("convoy_patient", "환자", new Vector3(-15f, 0f, 58f), -.65f), // 실제 승선할 환자 한 명
                CreatePassenger("convoy_guardian", "보호자", new Vector3(-15f, 0f, 62f), .65f) // 실제 승선할 보호자 한 명
            };
            binding.expectedRoster = passengers.Select(p => new FlightStoryManifestEntry { Id = p.member.EntityId, GroupId = "convoy_medical", DestinationId = arrival.DestinationId }).ToArray(); // 두 신원의 지정 귀환 장소
            binding.rosterReviewed = true; // 시험 배치 명단에 대한 사용자 승인
            SetupConvoyWaves(binding, field); // 정해진 세 배치의 개체별 비행과 이탈 공역
            var flow = binding.gameObject.AddComponent<FlightStoryChapterThreeConvoy>(); // 실제 80wu 운항과 독립 하역·출력 시간
            flow.Configure(briefing, field.gameObject, supply, rescue, route, controls, school, exits, passengers, arrival, // 호위에 필요한 실제 위치와 구조 신원
                binding.waves.Select(w => TrialSignal(binding, "C03-S04", w.activationFact)).ToArray(), // 갑판 위협의 실제 유한 배치
                Enumerable.Range(1, 5).Select(n => TrialSignal(binding, "C03-S04", $"O-C03-S04.C{n:00}")).ToArray()); // 정산으로 이어지는 다섯 실제 근거
            foreach (FlightStorySceneBinding scene in binding.scenes) // 전체 안전·전투 장면의 실제 근거 연결
            {
                Array.Fill(scene.evidenceProducers, flow); // 관련 시간·위치·명단 확인에서만 증거 발행
            }
            binding.Scene("C03-S04").allArrivals = true; // 마지막 의료 인원까지 실제 귀환 조건
            field.gameObject.SetActive(false); // 사전 조사 장면에서 전투 선박과 표지 감춤
            binding.spatialSafetyReviewed = true; // 지정 항로와 이탈 공역의 시험 배치 검증

            FlightStoryChapterThreeConvoy.BriefingRoute Prepare(string scene, string[] labels) // 장면별 실제 사전 확인 위치
            {
                Transform group = Child(anchor, scene + " 보급 조사", Vector3.zero); // 해당 장면의 독립 표지 루트
                group.gameObject.SetActive(scene == "C03-S01"); // 현재 장면에 필요한 표지만 표시
                var points = new FlightStoryChapterTwoEntry.Checkpoint[labels.Length]; // 현장에 표시할 시트의 확인 개수
                for (int index = 0; index < points.Length; index++) // 여러 장면의 순차적인 위치 배치
                {
                    Vector3 position = new Vector3((index % 2 == 0 ? -1f : 1f) * 7f, 4f, 4f + index * 6f); // 배치한 별도 접근 위치와 간격
                    Transform focus = TrialMarker(group, labels[index], position, Vector3.one, font); // 사용자가 실제 접근할 표지
                    FlightStoryEvidenceSignal evidence = TrialSignal(binding, scene, $"O-{scene}.C{index + 1:00}"); // 시트의 확인 근거
                    points[index] = new FlightStoryChapterTwoEntry.Checkpoint { focus = focus, evidence = evidence }; // 다음 현장 확인을 여는 배치
                }
                return new FlightStoryChapterThreeConvoy.BriefingRoute { markers = group.gameObject, points = points }; // 독립적인 현장 근거 묶음
            }

            FlightStoryChapterThreeConvoy.Passenger CreatePassenger(string id, string label, Vector3 waiting, float deckOffset) // 다른 신원과 실제 승선 위치
            {
                Transform marker = TrialMarker(field, label, waiting, new Vector3(.65f, 1.1f, .65f), font); // 기존 게임의 시험용 구조 표지
                var member = marker.gameObject.AddComponent<FlightStoryRosterMember>(); // 탑승 전후 같은 의료 명단 신원
                member.Configure(id); // 사용자 승인 대상의 안정 ID
                Transform berth = Child(rescue.transform, label + " 탑승 위치", new Vector3(deckOffset, 1f, 0f)); // 실제 움직이는 구조선 안의 개별 좌표
                return new FlightStoryChapterThreeConvoy.Passenger { member = member, berth = berth }; // 보호와 도착 확인에 사용할 승인 신원
            }
        }

        private static void SetupConvoyWaves(FlightStoryStageBinding binding, Transform field) // 원문의 좌·우·상단 접근과 이탈 공간
        {
            Transform left = Child(field, "왼쪽 외곽 이탈", new Vector3(-34f, 20f, 76f)); // 위협이 떠나는 실제 왼쪽 공역
            Transform right = Child(field, "오른쪽 외곽 이탈", new Vector3(34f, 20f, 76f)); // 실제 오른쪽 공역의 목표
            Collider leftVolume = TrialVolume(field, "왼쪽 이탈 확인", left.localPosition, new Vector3(8f, 8f, 8f)); // 왼쪽 개체의 도착 검사
            Collider rightVolume = TrialVolume(field, "오른쪽 이탈 확인", right.localPosition, new Vector3(8f, 8f, 8f)); // 오른쪽 개체의 도착 검사
            Collider[] forbidden = new Collider[] // 위협으로부터 분리된 실제 보호 항로
            {
                TrialVolume(field, "중앙 보급선 보호 항로", new Vector3(0f, 0f, 20f), new Vector3(10f, 8f, 46f)), // 보급선의 처음 40wu
                TrialVolume(field, "북쪽 우회 보호 항로", new Vector3(-12f, 0f, 40f), new Vector3(30f, 8f, 10f)), // 좌우 우회 구간
                TrialVolume(field, "북쪽 접안 보호 항로", new Vector3(-20f, 0f, 52f), new Vector3(13f, 8f, 25f)) // 하역과 구조선 접근 구역
            };
            Vector3[][] combat = // 각 배치의 원문 접근 끝점
            {
                new[] { new Vector3(-12f, 4f, 24f), new Vector3(12f, 4f, 24f) }, // 갑판 양쪽의 첫 공격 경로
                new[] { new Vector3(12f, 8f, 44f), new Vector3(0f, 12f, 52f) }, // 북쪽 우회에서 떨어진 두 경로
                new[] { new Vector3(-4f, 10f, 60f), new Vector3(8f, 6f, 56f) } // 하역 구역 밖의 마지막 접근
            };
            for (int batch = 0; batch < binding.waves.Length; batch++) // 세 번의 지정 접근 배치
            {
                FlightStoryWavePlacement wave = binding.waves[batch]; // 현재 유한 웨이브의 실제 배치 결합
                wave.combatPoints = new Transform[2]; // 두 공격 개체의 개별 이동 종점
                wave.slotRetreatTargets = new Transform[2]; // 두 개체의 실제 이탈 위치
                wave.slotExitAirspaces = new Collider[2]; // 두 개체의 실제 도착 공역
                wave.entrySeconds = 3f; // 갑판 쪽으로 실제 접근하는 시간
                wave.automaticExitSeconds = 30f; // 살아남은 개체의 외곽 이탈 시작까지
                wave.retreatSeconds = 2f; // 안전 공역까지 실제 움직이는 시간
                wave.forbiddenExitVolumes = forbidden; // 호위 항로 안쪽을 안전 이탈로 세지 않는 조건
                for (int slot = 0; slot < wave.spawnPoints.Length; slot++) // 같은 웨이브의 양쪽 접근
                {
                    bool leavesLeft = combat[batch][slot].x < 0f; // 실제 공격 위치에 가까운 출구
                    wave.combatPoints[slot] = Child(wave.spawnPoints[slot].parent, $"갑판 외곽 접근 {slot + 1}", combat[batch][slot]); // 원문의 실제 접근 좌표
                    wave.slotRetreatTargets[slot] = leavesLeft ? left : right; // 배치된 개체의 지정 이탈 위치
                    wave.slotExitAirspaces[slot] = leavesLeft ? leftVolume : rightVolume; // 개체가 실제 들어가야 하는 공역
                }
            }
        }
    }
}
