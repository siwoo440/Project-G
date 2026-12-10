using System; // 프리팹 생성 오류와 현장 참조
using System.Collections.Generic; // 원문의 배치 검토 기록
using System.IO; // 기존 프리팹 덮어쓰기 방지
using System.Linq; // 원문 장면 근거와 보호 예산 조회
using UnityEditor; // Unity의 실제 에셋 저장
using UnityEngine; // 실제 시험 설비와 관측 위치

namespace ProjectG.EditorTools // 프로젝트 G 스토리 제작 영역
{
    public sealed partial class FlightStoryAuthoringTools // 제3장 안정화 통로 시험 배치
    {
        public static void CreateChapterThreeStabilizationInBatch() // 통로 방어와 후속 조사 준비 프리팹 생성
        {
            const string path = BindingFolder + "/ST-3-2.prefab"; // 실제 출격 메뉴의 통로 방어 프리팹
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta")) // 기존 사용자 에셋과 배치 작업 확인
            {
                throw new InvalidOperationException("안정화 통로 시험 배치는 기존 프리팹과 분리한 배치에서 생성합니다."); // 사용자 에셋 덮어쓰기 차단
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 카탈로그를 읽는 장면 제작기
            var root = new GameObject("ST-3-2"); // 실제 조종사 출격 루트
            try // 프리팹 생성과 임시 객체 정리 범위
            {
                tool.LoadCatalog(); // 본편에서 사용하는 스토리 원문
                FlightStoryStage stage = tool.catalog?.Stage("ST-3-2"); // 방어와 안전 후속 장면의 원문 구간
                GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 현재 전투 시스템의 기존 적 틀
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 현장 한글 표지 글꼴
                tool.enemyTemplate = enemy == null ? null : enemy.GetComponent<FlightEnemy>(); // 실제 캐릭터 전투 판정
                if (stage == null || tool.enemyTemplate == null || font == null) // 원문과 배치에 필요한 실제 에셋 확인
                {
                    throw new InvalidOperationException("통로 방어 카탈로그와 전투 프리팹, 표지 글꼴을 확인합니다."); // 불완전한 시험 에셋 생성 차단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 원문 보호 예산과 유한 웨이브 초안
                PopulateChapterThreeStabilization(binding, font); // 실제 설비·인력·관측 위치 연결
                string[] issues = binding.Validate(tool.catalog); // 정상 플레이 시작과 동일한 필수 배치 검증
                if (issues.Length != 0) // 미확정 계측 위치나 위험 배치 확인
                {
                    throw new InvalidOperationException(string.Join("\n", issues)); // 오류가 남은 프리팹 저장 방지
                }
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제 Unity 프리팹 생성 결과
                {
                    throw new InvalidOperationException("안정화 통로 시험 배치를 저장하지 못했습니다."); // 실제 에셋 생성 실패 보고
                }
                AssetDatabase.SaveAssets(); // 출격 메뉴가 읽는 시험 프리팹 기록
                Debug.Log("[제3장 안정화 통로 시험 배치] C03-S05~S07, 공통 연결부와 세 관측점 저장"); // 배치 검증 대상 기록
            }
            finally // 실제 에셋과 제작 씬 임시 객체의 수명 분리
            {
                DestroyImmediate(root); // 임시 통로 현장 정리
                DestroyImmediate(tool); // 임시 카탈로그 제작기 정리
            }
        }

        private static void PopulateChapterThreeStabilization(FlightStoryStageBinding binding, Font font) // 원문 기준의 물리 설비와 현장 지점 구성
        {
            Transform anchor = binding.stageAnchor; // AR-06 좌표의 지역 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 기존 비행 지형과 분리할 시험 높이
            Transform site = Child(anchor, "안정화 설비 시험 배치", Vector3.zero); // 작업대·외부 통로·관측대의 물리 묶음
            FlightStoryProtectedBody connection = binding.protections.Single().body; // 주·예비 전력의 공통 내구 200
            BindObservatoryBody(connection, "필수 동력 연결부", new Vector3(0f, 0f, 18f), new Vector3(3f, .7f, 1.6f), 1.6f); // 작업대의 보호 중심과 실제 시험 외형
            Transform start = TrialMarker(site, "동력·문양·영창 가동", new Vector3(0f, 0f, 15f), new Vector3(1.6f, .8f, .7f), font); // 시전대 앞 안전한 가동 확인 지점
            Transform glyph = TrialMarker(site, "문양", new Vector3(0f, .8f, 19f), new Vector3(2.5f, .15f, 1.2f), font); // 출력에 쓰이는 작업대의 실제 문양 표지
            Transform handoff = TrialMarker(site, "운용 인력 교대", new Vector3(-5f, 0f, 12f), Vector3.one, font); // 두 시전 자리와 구분되는 교대 확인 위치
            Transform backup = TrialMarker(site, "예비 동력 설비", new Vector3(5f, 0f, 12f), Vector3.one, font); // 주 동력과 분리한 실제 예비 공급원
            Transform reconnect = TrialMarker(site, "외부 재연결 지점", new Vector3(-10f, 0f, 9f), Vector3.one, font); // 중앙 보호 구역 밖의 안전한 수리 위치
            Transform returnSupport = TrialMarker(site, "왕복 유지 인력과 귀환 지원 확인", new Vector3(0f, 0f, 21f), Vector3.one, font); // 사람이 통과하기 전의 실제 지원 확인 위치
            Transform primaryPower = TrialMarker(site, "주 동력 공급", new Vector3(0f, .2f, 16.6f), new Vector3(.18f, .18f, 2.4f), font); // 주 장치에서 공통 연결부로 가는 공급 표시
            Transform backupPower = TrialMarker(site, "예비 동력 공급", new Vector3(2.5f, .2f, 15f), new Vector3(.18f, .18f, 7.8f), font); // 예비 장치에서 같은 연결부로 가는 공급 표시
            backupPower.localRotation = Quaternion.Euler(0f, -40f, 0f); // 기존 공통 연결부 쪽으로 보이는 시험 공급 경로
            glyph.gameObject.SetActive(false); // 현장 가동 전 꺼진 문양 표시
            primaryPower.gameObject.SetActive(false); // 가동 전 꺼진 주 공급 표시
            backupPower.gameObject.SetActive(false); // 전환 전 꺼진 예비 공급 표시

            Transform[] posts = // 교대 중 두 사람이 동시에 영창할 물리 위치
            {
                Child(site, "운용 인력 시전 자리", new Vector3(-2f, 0f, 18f)), // 실제 문양을 유지하는 첫 시전 자리
                Child(site, "교대 인력 시전 자리", new Vector3(2f, 0f, 18f)) // 독립된 두 번째 시전 자리
            };
            Transform[] standby = // 가동 중인 사람과 갈라지는 안전 대기 위치
            {
                Child(site, "운용 인력 대기 위치", new Vector3(-4f, 0f, 17f)), // 첫 인력이 교대 뒤 물러날 자리
                Child(site, "교대 인력 대기 위치", new Vector3(4f, 0f, 17f)) // 둘째 인력이 교대 전 기다리는 자리
            };
            Transform[] casters = // 원문에 있는 두 운용 역할의 실제 시험 표식
            {
                TrialMarker(site, "운용 인력", posts[0].localPosition, new Vector3(.6f, 1.6f, .6f), font), // 현재 시전 자리에서 시작하는 인력
                TrialMarker(site, "교대 인력", standby[1].localPosition, new Vector3(.6f, 1.6f, .6f), font) // 독립된 대기 위치에서 시작하는 인력
            };
            GameObject[] chants = casters.Select(caster => TrialMarker(caster, "영창", new Vector3(0f, .75f, .6f), new Vector3(.3f, .3f, .3f), font).gameObject).ToArray(); // 각 인력의 실제 시전 상태 표시
            Array.ForEach(chants, chant => chant.SetActive(false)); // 가동 전 두 영창 표시의 초기 상태

            BoxCollider gate = TrialVolume(site, "인간 측 통과 경계", new Vector3(0f, 2f, 28f), new Vector3(8f, 8f, 1f)); // 외부 집결과 실제 통로를 나누는 닫힌 경계
            gate.isTrigger = false; // 방어와 준비 장면에서 실제 조종사 통과 차단
            gate.gameObject.layer = 8; // 기존 비행 충돌에서 쓰는 지형 레이어
            Collider protectedArea = TrialVolume(anchor, "중앙 시전·연결부 보호 구역", connection.transform.localPosition, new Vector3(16f, 16f, 16f)); // 이탈 공역과 구분되는 중앙 8wu
            FlightStoryChapterThreeStabilization.ObservationPoint[] observations = // 원문의 지역 관측대와 분리된 세 가장자리
            {
                Observation("왼쪽 관측대", new Vector3(-10f, 0f, 16f), new Vector3(-4f, 1f, 28f), Vector3.left, .16f, 1.12f, .82f), // 왼쪽 지역의 독립 물리 관측
                Observation("높은 관측대", new Vector3(0f, 10f, 20f), new Vector3(0f, 6f, 28f), Vector3.up, .24f, 1.24f, .74f), // 상부 지역의 독립 물리 관측
                Observation("오른쪽 관측대", new Vector3(10f, 0f, 16f), new Vector3(4f, 1f, 28f), Vector3.right, .34f, 1.38f, .65f) // 먼저 더 흔들리는 오른쪽의 독립 관측
            };

            FlightStoryWavePlacement[] waves = { binding.Wave("W_C03_04"), binding.Wave("W_C03_05"), binding.Wave("W_C03_06") }; // 실제 교전의 세 원문 웨이브
            foreach (FlightStoryWavePlacement wave in waves) // 모든 생존 위협의 지정 외곽 이탈
            {
                TrialRetreat(wave, anchor, 34f); // 두 초 동안 우측 외곽으로 이동하는 원문 경로
                wave.forbiddenExitVolumes = new[] { protectedArea }; // 중앙 작업 구역을 안전 이탈로 오인하지 않는 검사
            }
            if (waves.Any(wave => wave.spawnPoints.Any(point => point == null) || wave.combatPoints.Length != wave.spawnPoints.Length)) // 원문 출현·접근의 슬롯별 해석 검증
            {
                throw new InvalidOperationException("안정화 통로의 원문 출현점과 교전점을 슬롯별로 확인합니다."); // 위치 누락을 숨긴 시험 에셋 생성 방지
            }

            FlightStoryChapterThreeStabilization.SafeScene preparation = Route("C03-S05"); // 무보상 관측 보정과 공동 시험 준비
            preparation.points = new[] // 실제 위치에 놓을 다섯 관측·승인 근거
            {
                Point(preparation, "관측소 시각·계측 오차 원본과 보정본", new Vector3(-8f, 0f, -4f), 1), // 원본과 보정본의 실제 비교 자리
                Point(preparation, "세 관측점 변화 시점 기록", new Vector3(-3f, 0f, -1f), 2), // 변동 시점 겹침의 제한된 근거
                Point(preparation, "발생 순서와 다음 위험 지역 미확정 기록", new Vector3(3f, 0f, 1f), 3), // 원인과 다음 위험을 미확정으로 보존
                Point(preparation, "비용 분담·공동 관측 승인 문서", new Vector3(8f, 0f, 4f), 4), // 원문에서 승인한 공동 시험 자료
                Point(preparation, "동력·문양·운용 인력과 별도 계측 위치", new Vector3(0f, 0f, 11f), 5) // 실제 설비 앞 시험 준비 확인
            };
            FlightStoryChapterThreeStabilization.SafeScene departure = Route("C03-S07"); // 공적 조사 계획과 통로 밖 집결
            departure.points = new[] // 준비실에서 닫힌 통로 앞까지의 실제 확인 순서
            {
                Point(departure, "승인된 조사 범위와 현장 역할", new Vector3(-7f, 0f, -3f), 1), // 리안·아리아·루미의 원문 역할 확인
                Point(departure, "출입 인원판·귀환 시각·구조 지원대", new Vector3(0f, 0f, 2f), 2), // 귀환 지원과 지원대 대기 확인
                Point(departure, "베라의 인간 측 운용팀 배치", new Vector3(6f, 0f, 7f), 3), // 인간 쪽에 남는 원문 운용 인력 확인
                Point(departure, "진입 중지·회수·현지 신호 방침", new Vector3(9f, 0f, 16f), 4), // 이상 시 행동과 현지 경고의 대응 계획
                Point(departure, "현재 안정 재확인과 통로 앞 집결", new Vector3(0f, 0f, 24f), 5) // 닫힌 통로 앞에서 현재 안정 상태 확인
            };
            var stabilization = binding.gameObject.AddComponent<FlightStoryChapterThreeStabilization>(); // 실제 장면 확인과 방어 운영 로직
            stabilization.Configure(new[] { preparation, departure }, site.gameObject, connection, start, glyph.gameObject, handoff, backup, reconnect, returnSupport, // 자료 확인과 물리 설비 연결
                primaryPower.gameObject, backupPower.gameObject, casters, posts, standby, chants, gate, observations, // 주·예비 공급과 영창·지역 관측의 실제 참조
                waves.Select(wave => TrialSignal(binding, "C03-S06", wave.activationFact)).ToArray(), // 실제 웨이브별 승인 신호
                Enumerable.Range(1, 5).Select(number => Clause("C03-S06", number)).ToArray(), Clause("C03-S07", 5), Clause("C03-S07", 6)); // 교전 정산 전 현장 근거와 후속 안전 완료
            foreach (FlightStorySceneBinding scene in binding.scenes) // 모든 장면에 사진이나 대화 아닌 실제 근거 생산자 연결
            {
                Array.Fill(scene.evidenceProducers, stabilization); // 원문 조건을 확인하는 물리 현장 실행기
            }
            binding.spatialSafetyReviewed = true; // 현장 표지와 실제 이탈 공역의 제작 연결

            FlightStoryChapterThreeStabilization.SafeScene Route(string id) // 안전 장면의 독립된 실제 표지 보관
            {
                GameObject markers = Child(anchor, id + " 현장 표지", Vector3.zero).gameObject; // 해당 장면의 물리 확인 지점 묶음
                markers.SetActive(id == "C03-S05"); // 첫 장면의 확인 표지만 최초 표시
                return new FlightStoryChapterThreeStabilization.SafeScene { sceneId = id, markers = markers }; // 원문 장면과 표지 연결
            }

            FlightStoryChapterTwoEntry.Checkpoint Point(FlightStoryChapterThreeStabilization.SafeScene route, string label, Vector3 location, int clause) // 안전 확인 위치와 장면 원문 근거
            {
                Transform focus = TrialMarker(route.markers.transform, label, location, Vector3.one, font); // 실제 조작자가 도달할 확인 지점
                return new FlightStoryChapterTwoEntry.Checkpoint { focus = focus, evidence = Clause(route.sceneId, clause) }; // 해당 지점에서만 확인되는 장면 근거
            }

            FlightStoryEvidenceSignal Clause(string scene, int number) // 정확한 시트 장면의 근거 번호 연결
            {
                return TrialSignal(binding, scene, $"O-{scene}.C{number:00}"); // 원문의 기존 완료 조건 신호
            }

            FlightStoryChapterThreeStabilization.ObservationPoint Observation(string label, Vector3 meterPosition, Vector3 edgePosition, Vector3 direction, float held, float drift, float speed) // 설비 주변 독립 지역 관측점 제작
            {
                Transform meter = TrialMarker(site, label, meterPosition, new Vector3(.8f, 1.1f, .8f), font); // 기존 수치의 독립 계측 anchor
                Transform baseline = Child(site, label + " 기준 가장자리", edgePosition); // 작동 중에도 고정된 지역 기준
                Transform edge = TrialMarker(site, "통로 가장자리", edgePosition + direction * drift, new Vector3(.2f, 1.5f, .2f), font); // 설비가 실제로 붙드는 지역별 물리 가장자리
                return new FlightStoryChapterThreeStabilization.ObservationPoint // 현장의 별도 관측대와 가장자리 참조
                {
                    meter = meter, // 계측 가능 여부를 확인할 위치
                    baseline = baseline, // 실측 거리를 재는 해당 지역 기준
                    edge = edge, // 움직이는 가장자리의 실제 위치
                    direction = direction, // 각 가장자리의 독립 흔들림 방향
                    heldOffset = held, // 설비 가동 중 시제품의 수렴 편차
                    driftOffset = drift, // 설비 중단 시 시제품의 지역별 흔들림
                    response = speed // 지역별 실제 변화의 시험 속도
                };
            }
        }
    }
}
