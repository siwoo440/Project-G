using System; // 배치 모드의 정확한 제작 오류
using System.Collections.Generic; // 시나리오 원문 제작 메모
using System.IO; // 사용자 시험 에셋 보호
using System.Linq; // 관측소 보호 대상과 배치 조회
using UnityEditor; // 실제 Unity 프리팹 생성과 검증
using UnityEngine; // 관측소·항로·원거리 정찰의 물리 배치

namespace ProjectG.EditorTools // 프로젝트 G 씬 제작 도구
{
    public sealed partial class FlightStoryAuthoringTools // 시나리오 제작 도구의 관측소 단계
    {
        public static void CreateObservatoryTrialInBatch() // 사용자 편집기를 열지 않는 관측소 제작
        {
            const string path = BindingFolder + "/ST-1-2.prefab"; // 정상 임무 진입에 사용하는 실제 에셋
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null) // 같은 이름의 기존 사용자 작업 확인
            {
                throw new InvalidOperationException("관측소 시험 프리팹은 기존 파일과 분리한 Unity 배치에서만 생성합니다."); // 이미 작성된 에셋과 사용자 변경 보호
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 기존 시나리오 제작 도구의 임시 객체
            var root = new GameObject("ST-1-2"); // 관측소 세 장면의 독립 재시작 단위
            try // 임시 제작 객체의 정리를 보장하는 범위
            {
                tool.LoadCatalog(); // 실제 출격 메뉴가 읽는 원문 카탈로그
                FlightStoryStage stage = tool.catalog?.Stage("ST-1-2"); // 1장 후반 관측소 임무
                GameObject enemy = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProjectG/FlightPrototype/Enemies/GlassfinEnemy.prefab"); // 이전 임무의 검증된 일반 적 에셋
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 현장 안내에 사용하는 기존 한글 글꼴
                tool.enemyTemplate = enemy == null ? null : enemy.GetComponent<FlightEnemy>(); // 실제 유한 웨이브의 출현 템플릿
                if (stage == null || tool.enemyTemplate == null || font == null) // 카탈로그와 사전 승인된 기존 에셋 확인
                {
                    throw new InvalidOperationException("관측소 카탈로그, 적 템플릿, 한글 글꼴을 확인합니다."); // 불완전한 제작의 명시적 중단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 원문 좌표·내구·웨이브를 읽은 초안
                PopulateObservatory(binding, font); // 물리 보호 대상과 각 장면의 실제 확인 위치 연결
                string[] issues = binding.Validate(tool.catalog); // 정상 출격에 쓰는 동일한 에셋 검증
                if (issues.Length > 0) // 허용되는 보호 대상과 배치 조건의 재검사
                {
                    throw new InvalidOperationException(string.Join("\n", issues)); // 잘못된 배치가 저장되는 상황 차단
                }
                EnsureFolder(BindingFolder); // 스토리 제작의 기존 리소스 폴더 사용
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제 파일로 저장된 프리팹 확인
                {
                    throw new InvalidOperationException("관측소 시험 프리팹을 저장하지 못했습니다."); // Unity 제작 실패의 정확한 전달
                }
                AssetDatabase.SaveAssets(); // 확인된 씬 바인딩의 파일 반영
                Debug.Log("[관측소 시험 배치] C01-S04~C01-S06 및 보호 대상 2개, 유한 배치 5회 저장"); // 배치 제작 결과의 확인 로그
            }
            finally // 작업 중 필요했던 임시 객체만 정리
            {
                DestroyImmediate(root); // 프리팹 생성에 쓰인 이번 루트 제거
                DestroyImmediate(tool); // 임시 제작 도구 제거
            }
        }

        private static void PopulateObservatory(FlightStoryStageBinding binding, Font font) // 관측소 방어와 안전 장면의 실제 배치
        {
            Transform anchor = binding.stageAnchor; // 시트의 상대 좌표 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 기존 하늘섬 암초를 피하는 시험 기준 높이
            Transform defense = Child(anchor, "C01-S04 관측소 방어", Vector3.zero); // 접근 교신과 설치 담당자 그룹
            Transform calibration = Child(anchor, "C01-S05 관측 장치 점검", Vector3.zero); // 전투 뒤 안전한 관측값 대조 그룹
            Transform survey = Child(anchor, "C01-S06 외곽 섬 정찰", Vector3.zero); // 영역 경계 밖의 정찰 그룹
            Transform radio = TrialMarker(defense, "수송선 접근 허가 교신", new Vector3(-5f, 4f, -6f), Vector3.one, font); // 실제 전투와 호위를 시작할 확인 지점
            var ship = binding.protections.Single(body => body.id == "transport_ship").body; // 설치 기반과 분리된 수송선 보호 대상
            var platform = binding.protections.Single(body => body.id == "observation_base").body; // 관측 장치의 독립 보호 대상
            BindObservatoryBody(ship, "관측소 수송선", new Vector3(0f, 4f, 0f), new Vector3(4f, 1f, 3.8f), 3f); // 시트의 수송선 출발 좌표와 몸체
            BindObservatoryBody(platform, "관측 장치 설치 기반", new Vector3(0f, 0f, 18f), new Vector3(3.7f, 1f, 3.7f), 3f); // 시트의 플랫폼과 별도 피격 범위
            Transform berth = Child(anchor, "수송선 안전 통과 지점", new Vector3(0f, 4f, 24f)); // 24wu 운항의 실제 끝
            Transform leftExit = Child(anchor, "좌측 외곽 이탈", new Vector3(-34f, 20f, 76f)); // 시트의 좌측 2초 이탈 좌표
            Transform rightExit = Child(anchor, "우측 외곽 이탈", new Vector3(34f, 20f, 76f)); // 시트의 우측 2초 이탈 좌표
            BoxCollider leftAirspace = TrialVolume(anchor, "좌측 이탈 공역", leftExit.localPosition, new Vector3(8f, 8f, 8f)); // 좌측 도착의 실제 반경 판정
            BoxCollider rightAirspace = TrialVolume(anchor, "우측 이탈 공역", rightExit.localPosition, new Vector3(8f, 8f, 8f)); // 우측 도착의 실제 반경 판정
            Collider shipRoute = TrialVolume(anchor, "중앙 수송선 보호 항로", new Vector3(0f, 4f, 12f), new Vector3(12f, 8f, 32f)); // 외곽 이탈과 분리되는 주민 항로
            SphereCollider workArea = Child(anchor, "설치 작업 반경", platform.transform.localPosition).gameObject.AddComponent<SphereCollider>(); // 설치장과 같은 실제 보호 부피
            workArea.isTrigger = true; // 비행을 가로막지 않는 작업 구역
            workArea.radius = 8f; // 시트의 실제 설치 작업 반경
            for (int batch = 0; batch < binding.waves.Length; batch++) // 다섯 배치에 독립 외곽 경로 연결
            {
                FlightStoryWavePlacement wave = binding.waves[batch]; // 현재 관측소 유한 배치
                wave.combatPoints = new Transform[wave.spawnPoints.Length]; // 각 접근 개체의 최종 공격 위치
                wave.slotRetreatTargets = new Transform[wave.spawnPoints.Length]; // 배치 슬롯별 실제 이탈 위치
                wave.slotExitAirspaces = new Collider[wave.spawnPoints.Length]; // 배치 슬롯별 이탈 공간
                wave.forbiddenExitVolumes = new Collider[] { shipRoute, workArea }; // 이탈 성공으로 볼 수 없는 보호 구역
                wave.entrySeconds = 2f; // 실제 공격 지점으로 이어지는 출현 이동 시간
                wave.retreatSeconds = 2f; // 외곽 이탈에 드는 실제 시간
                wave.automaticExitSeconds = 30f; // 살아남은 개체의 이탈 시작 시간
                for (int slot = 0; slot < wave.spawnPoints.Length; slot++) // 좌·우·상단 진입점의 고유 경로
                {
                    Transform spawn = wave.spawnPoints[slot]; // 카탈로그에서 읽은 실제 출발점
                    Vector3 position = spawn.localPosition; // 시트 좌표계의 출현 위치
                    Vector3 shift = new Vector3(-Mathf.Sign(position.x) * 4f, (batch - 2) * 1.2f, -4f - batch * 2f); // 출현 좌표를 유지한 배치별 분리 간격
                    wave.combatPoints[slot] = Child(spawn.parent, $"관측소 외곽 교전 {slot + 1}", position + shift); // 보호 구역 밖의 배치별 공격 위치
                    bool left = position.x < 0f; // 왼쪽 개체의 별도 외곽 이탈
                    wave.slotRetreatTargets[slot] = left ? leftExit : rightExit; // 같은 시도의 개체별 이탈 목표
                    wave.slotExitAirspaces[slot] = left ? leftAirspace : rightAirspace; // 같은 쪽 이탈이 확인되는 물리 공역
                }
            }
            BoxCollider island = TrialVolume(anchor, "외곽 섬 임시 피난 경계", new Vector3(24f, 0f, 67f), new Vector3(16f, 14f, 14f)); // 안전 정찰이 구분하는 무단 접근 구획
            TrialMarker(survey, "검은 깃과 붉은 천 영역 표지", new Vector3(21f, 1f, 62f), new Vector3(1f, 2f, 1f), font); // 원거리에서 확인할 원문의 지역 표지
            TrialMarker(survey, "임시 피난 영역", new Vector3(27f, 1f, 68f), new Vector3(2f, 1f, 2f), font); // 공격 판정이 없는 실제 정찰 표식
            var install = new[] // 방어 작업을 마친 뒤 확인하는 두 가지 임무 기록
            {
                ObservatoryPoint(binding, defense, "C01-S04", "설치 담당자 완료 확인", new Vector3(-4f, 3f, 18f), 3, font), // 설치 후 담당자의 확인
                ObservatoryPoint(binding, defense, "C01-S04", "당일 항로와 확인 시각 기록", new Vector3(5f, 4f, 24f), 4, font) // 설치와 분리된 당일 항로 기록
            };
            var check = new[] // 전투를 재실행하지 않는 안전 관측 지점
            {
                ObservatoryPoint(binding, calibration, "C01-S05", "관측소 직원의 오차 점검", new Vector3(-4f, 3f, 18f), 1, font), // 다음 점검 시각과 장치 검사
                ObservatoryPoint(binding, calibration, "C01-S05", "아르벨 수첩과 관측값 대조", new Vector3(3f, 4f, 21f), 2, font), // 이전 수첩과 현재 값의 차이 확인
                ObservatoryPoint(binding, calibration, "C01-S05", "공통 관측과 미확정 원인 기록", new Vector3(-5f, 4f, 25f), 3, font), // 관측과 원인의 구분
                ObservatoryPoint(binding, calibration, "C01-S05", "분실 장치의 빈 고정대 확인", new Vector3(-2f, 2f, 28f), 4, font), // 기존 장치 위치와 분실 확인
                ObservatoryPoint(binding, calibration, "C01-S05", "외곽 섬 장치와 대피로 원거리 관측", new Vector3(3f, 4f, 39f), 5, font) // 금지 영역 밖에서만 인정하는 정찰
            };
            var recon = new[] // 인원 확인과 다음 장으로 이어지는 비전투 정찰
            {
                ObservatoryPoint(binding, survey, "C01-S06", "파손 장치와 영역 표지 관측", new Vector3(11f, 4f, 46f), 1, font), // 피해와 영역 표식의 안전 관측
                ObservatoryPoint(binding, survey, "C01-S06", "작은 개체와 부상 개체의 피난 흔적", new Vector3(13f, 5f, 52f), 2, font), // 영역을 넘지 않는 원거리 확인
                ObservatoryPoint(binding, survey, "C01-S06", "반대편 창고의 주민과 교차로 확인", new Vector3(3f, 3f, 48f), 3, font), // 주민 보고와 동선 교차 지점
                ObservatoryPoint(binding, survey, "C01-S06", "정찰 결과 전달과 세라 합류 요청", new Vector3(-6f, 4f, 42f), 4, font), // 구조 인력의 현장 합류 요청
                ObservatoryPoint(binding, survey, "C01-S06", "다음 진입 준비 확인", new Vector3(-9f, 4f, 35f), 5, font) // 정찰 결과와 다음 장 해금 근거
            };
            var trial = binding.gameObject.AddComponent<FlightStoryObservatoryTrial>(); // 현장과 직접 연결된 실제 진행 제어기
            FlightStoryEvidenceSignal[] readiness = binding.waves.Select(wave => TrialSignal(binding, "C01-S04", wave.activationFact)).ToArray(); // 원문 순서의 다섯 실제 웨이브 신호
            trial.Configure(radio, ship, platform, berth, TrialSignal(binding, "C01-S04", "O-C01-S04.C01"), TrialSignal(binding, "C01-S04", "O-C01-S04.C02"), readiness, install, check, recon, new[] { defense.gameObject, calibration.gameObject, survey.gameObject }, island); // 관측소의 방어·설치·정찰 현장 연결
            foreach (FlightStorySceneBinding scene in binding.scenes) // 현재 임무의 현장 검증 대상
            {
                Array.Fill(scene.evidenceProducers, trial); // 실제 확인이 발행하는 장면별 근거
            }
            calibration.gameObject.SetActive(false); // 첫 전투에 겹치지 않는 안전 장면 표지
            survey.gameObject.SetActive(false); // 실제 정찰에서만 표시하는 영역 표지
            binding.spatialSafetyReviewed = true; // 이 시험 프리팹에 연결한 물리 경로와 각 장면
        }

        private static void BindObservatoryBody(FlightStoryProtectedBody body, string name, Vector3 position, Vector3 size, float radius) // 실제 보호 부피와 함께 움직이는 시험 외형
        {
            body.name = name; // 시험에서 구분되는 각 보호 대상
            body.transform.localPosition = position; // 시트 좌표의 보호 중심
            body.Configure(body.TargetId, radius, Vector3.zero); // 기본 보호 ID의 독립 물리 판정
            GameObject art = GameObject.CreatePrimitive(PrimitiveType.Cube); // 기존 1장 시험 배치의 단순 외형
            art.name = "시험 외형"; // 정식 리소스 전의 보호 대상 표시
            art.transform.SetParent(body.transform, false); // 보호 대상과 함께 움직이는 외형
            art.transform.localScale = size; // 서로 다른 선체와 설치 기반 크기
            DestroyImmediate(art.GetComponent<Collider>()); // 전투의 보호 판정과 표지 충돌 분리
        }

        private static FlightStoryObservatoryTrial.Checkpoint ObservatoryPoint(FlightStoryStageBinding binding, Transform parent, string scene, string name, Vector3 position, int number, Font font) // 원문의 관측 근거와 실제 접근 지점 연결
        {
            Transform focus = TrialMarker(parent, name, position, Vector3.one, font); // 현재 플레이어가 이동할 실제 표지
            FlightStoryEvidenceSignal evidence = TrialSignal(binding, scene, $"O-{scene}.C{number:00}"); // 카탈로그가 요구하는 같은 장면 근거
            return new FlightStoryObservatoryTrial.Checkpoint { focus = focus, evidence = evidence }; // 확인을 보상·저장과 연결하기 위한 배치
        }
    }
}
