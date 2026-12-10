using System; // 실제 장면 제작 오류와 배열 처리
using System.Collections.Generic; // 원문 배치와 현장 명단 수집
using System.IO; // 기존 프리팹의 덮어쓰기 차단
using System.Linq; // 같은 원문 장면의 필수 증거 연결
using UnityEditor; // 실제 비전투 프리팹 저장
using UnityEngine; // 시험 표지와 통행 공간의 실제 배치

namespace ProjectG.EditorTools // 프로젝트 G 스토리 제작 영역
{
    public sealed partial class FlightStoryAuthoringTools // 첫 이세계 탐사의 제작 진입점
    {
        public static void CreateChapterFourEntryInBatch() // C04-S01~S02의 실제 무교전 프리팹 생성
        {
            const string path = BindingFolder + "/M-4-1.prefab"; // 실제 출격 메뉴에서 가져오는 첫 탐사 에셋
            if (!Application.isBatchMode || File.Exists(path) || File.Exists(path + ".meta")) // 기존 제작 자료를 보호하는 배치 경계
            {
                throw new InvalidOperationException("첫 이세계 탐사 시험 배치는 기존 에셋과 분리한 배치에서 생성합니다."); // 기존 프리팹 덮어쓰기 방지
            }
            var tool = CreateInstance<FlightStoryAuthoringTools>(); // 스토리 카탈로그를 불러오는 기존 제작기
            var root = new GameObject("M-4-1"); // 첫 통로와 현지 합의의 실제 프리팹 루트
            try // 제작용 임시 에셋과 씬 객체 정리 범위
            {
                tool.LoadCatalog(); // 정상 출격에서 읽는 스토리 원문
                FlightStoryStage stage = tool.catalog?.Stage("M-4-1"); // 전투가 없는 첫 이세계 탐사 구간
                Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/ProjectG/Fonts/NanumGothic-Regular.ttf"); // 허가와 그림 표지의 기존 한글 글꼴
                if (stage == null || stage.hasCombat || font == null) // 실제 비전투 유형과 표지 에셋의 존재 확인
                {
                    throw new InvalidOperationException("첫 탐사의 비전투 카탈로그와 표지 글꼴을 확인합니다."); // 다른 임무 또는 불완전한 배치 생성 차단
                }
                FlightStoryStageBinding binding = tool.BuildDraft(root, stage, new List<string>()); // 두 장면의 정확한 원문 근거 자리 제작
                PopulateChapterFourEntry(binding, font); // 실제 통로와 그림 협의 위치 배치
                string[] issues = binding.Validate(tool.catalog); // 정상 출격이 사용하는 유효성 조건
                if (issues.Length != 0) // 실제 증거나 명단 연결의 검증 오류
                {
                    throw new InvalidOperationException(string.Join("\n", issues)); // 검증되지 않은 프리팹 저장 방지
                }
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) // 실제 Unity 프리팹 기록 결과 확인
                {
                    throw new InvalidOperationException("첫 이세계 탐사 시험 배치를 저장하지 못했습니다."); // 실제 저장 실패 전달
                }
                AssetDatabase.SaveAssets(); // 정상 출격 메뉴에서 읽을 비전투 시험 에셋 저장
                Debug.Log("[제4장 첫 탐사 시험 배치] 실제 통로, 여섯 인원과 네리사의 세 그림 저장"); // 시험 장면 생성 범위의 출력
            }
            finally // 프리팹 저장 대상과 제작 중 임시 씬 객체의 수명 구분
            {
                DestroyImmediate(root); // 임시 제작 통로와 표지 정리
                DestroyImmediate(tool); // 카탈로그 조회 도구 정리
            }
        }

        private static void PopulateChapterFourEntry(FlightStoryStageBinding binding, Font font) // 첫 통로·왕복 표지·현지 협의의 실제 시험 위치
        {
            Transform anchor = binding.stageAnchor; // 첫 탐사 지역의 시험 좌표 기준
            anchor.localPosition = new Vector3(0f, 24f, 0f); // 기존 하늘섬 높이와 분리한 시험 허공
            Transform crossing = Child(anchor, "안정화 통로 입구와 반대편 안전 대기", Vector3.zero); // 첫 진입 장면에 표시할 별도 표지
            Transform contact = Child(anchor, "유리수로 바깥 물길", Vector3.zero); // 경계 바깥 현지 협의 영역
            contact.gameObject.SetActive(false); // 실제 첫 통과 이전 현지 접촉 표지 숨김
            Transform veraStation = Child(anchor, "인간 측 운용 위치", new Vector3(-6f, 0f, 12f)); // 원문의 베라가 남는 인간 쪽 위치
            Transform vera = TrialMarker(anchor, "베라", veraStation.localPosition, new Vector3(.65f, 1.5f, .65f), font); // 실제 양측 인원 확인에 쓰는 역할 표지
            Transform stability = TrialMarker(crossing, "현재 통로 안정", new Vector3(-4f, .5f, 16f), new Vector3(.6f, .5f, .6f), font); // 현장 운용 인력과 함께 재확인할 상태 표지
            Transform permit = TrialMarker(crossing, "베라의 현재 안정·진입 허가", new Vector3(-4f, 0f, 13f), Vector3.one, font); // 실제 입구 앞 허가 수신 위치
            Transform returnMarker = TrialMarker(crossing, "녹스의 귀환 표지와 루미의 왕복 경로", new Vector3(4f, 0f, 19f), Vector3.one, font); // 첫 이세계 진입 전에 기록할 물리 표지
            Transform reception = TrialMarker(crossing, "녹스의 귀환 지점·양쪽 인원 확인", new Vector3(0f, 1f, 43f), Vector3.one, font); // 여섯 명이 안전하게 도착한 뒤의 연락 위치
            BoxCollider blocker = TrialVolume(crossing, "진입 허가 전 통로 경계", new Vector3(0f, 2f, 23.5f), new Vector3(8f, 7f, .7f)); // 확인 전에 막혀 있는 통로 입구
            blocker.isTrigger = false; // 무단 진입을 실제로 막는 충돌 형상
            blocker.gameObject.layer = 8; // 기존 비행이 사용하는 지형 충돌 레이어
            BoxCollider corridor = TrialVolume(crossing, "안정화 왕복 통로", new Vector3(0f, 1f, 29f), new Vector3(9f, 8f, 22f)); // 순서를 건너뛰면 완료하지 않는 실제 통로 부피
            BoxCollider[] passage = // 입구에서 반대편으로 이어지는 실제 순서별 비행 위치
            {
                PassagePoint("안정화 통로 입구를 통과", 25f), // 귀환 표지 다음에 도달하는 실제 입구
                PassagePoint("안정화 통로 안쪽을 통과", 30f), // 우회로를 통과로 세지 않는 내부 점검
                PassagePoint("반대편 통로를 통과", 35f) // 첫 이세계 진입을 확인하는 실제 출구
            };
            BoxCollider arrival = TrialVolume(anchor, "조사대 여섯 인원의 안전 대기", new Vector3(0f, 1f, 43f), new Vector3(9f, 6f, 9f)); // 반대편의 실제 개별 도착 확인 공간
            var gate = arrival.gameObject.AddComponent<FlightStoryArrivalGate>(); // 현재 시도에서 인원을 식별할 도착 판정
            gate.Configure("first_crossing_wait"); // 첫 통로 반대편의 고정된 안전 대기 ID
            binding.arrivalGates = new[] { gate }; // 정상 출격의 도착 지점 등록
            var manifest = new List<FlightStoryManifestEntry>(); // 원문에 직접 명시된 조사대 신원만 연결할 명단
            FlightStoryChapterFourEntry.Traveler[] travelers = // 현장 역할 표식의 각 출발과 실제 개별 도착
            {
                Member("rian", "리안", -2.5f, 21f, 45.3f), // 원문의 첫 선두 인원
                Member("aria", "아리아", -1.5f, 20f, 44.4f), // 리안 뒤에 대기하는 실제 인원
                Member("sera", "세라", -.5f, 20f, 43.5f), // 가운데를 확인하는 조사대 인원
                Member("lumi", "루미", .5f, 19f, 43f), // 왕복 경로를 지도에 남기는 인원
                Member("iris", "이리스", 1.5f, 19f, 42.4f), // 현지 생물과 신호를 관측하는 인원
                Member("nox", "녹스", 2.5f, 18f, 41.3f) // 귀환 표지를 우선 확인하는 후미 인원
            };
            binding.expectedRoster = manifest.ToArray(); // 원문에서 확인한 여섯 조사대의 시험 도착 명단
            binding.rosterReviewed = true; // 원문에 있는 인원 구성과 별도 베라 역할 확인
            binding.Scene("C04-S01").allArrivals = true; // 첫 통과를 저장하기 전 여섯 신원 전부 확인

            Transform resume = Child(contact, "바깥 물길 안전 대기", new Vector3(-11f, 0f, 45f)); // C04-S01 저장 뒤 현지 협의를 다시 시작할 물리 위치
            BoxCollider outside = TrialVolume(contact, "바깥 물길 안전 협의 구역", new Vector3(-12f, 3f, 56f), new Vector3(10f, 14f, 32f)); // 네리사와 그림을 확인할 실제 바깥 공간
            Collider[] restricted = // 현지에서 정한 경로에 포함되지 않은 실제 부피
            {
                TrialVolume(contact, "중앙 수로의 통행 제한", new Vector3(4f, 4f, 61f), new Vector3(18f, 20f, 27f)), // 바깥길과 실제로 분리한 중앙 물길
                TrialVolume(contact, "둥지 쪽 통행 제한", new Vector3(17f, 6f, 66f), new Vector3(10f, 18f, 16f)) // 한정된 허가를 확대할 수 없는 둥지 방향
            };
            Transform nerissa = TrialMarker(contact, "네리사", new Vector3(-12f, 0f, 48f), new Vector3(.65f, 1.45f, .65f), font); // 공격 대상으로 등록하지 않는 중립 협의 표지
            BoxCollider shelter = TrialVolume(contact, "높은 대기 바위", new Vector3(-8f, 4f, 66f), new Vector3(2f, 5f, 5f)); // 세 번째 신호를 확인할 지점을 가려 주는 물리 시험 부피
            shelter.isTrigger = false; // 중앙 수로 쪽에 둔 실제 차폐 형태
            shelter.gameObject.layer = 8; // 기존 비행체와 부딪히는 바위 시험 형상
            GameObject rockMark = GameObject.CreatePrimitive(PrimitiveType.Cube); // 덮개 외형을 보여 주는 단순 시험 표식
            rockMark.name = "높은 대기 바위 시험 외형"; // 정식 배경 에셋과 구분할 단순 형태 이름
            rockMark.transform.SetParent(shelter.transform, false); // 실제 차폐 부피와 같은 위치의 가시 형태
            rockMark.transform.localScale = shelter.size; // 옆으로 노출되지 않는 실제 시험 크기
            DestroyImmediate(rockMark.GetComponent<Collider>()); // 부모의 실제 지형 충돌 형태만 사용

            Transform boards = Child(contact, "네리사의 통행 그림", Vector3.zero); // 공용어로 뜻이 부족할 때 돌려 놓는 그림 묶음
            Transform[] pictures = // 서로 다른 세 조건의 실제 그림 확인 위치
            {
                TrialMarker(boards, "바깥 물길만 왕복 · 둥지와 중앙 수로는 통행 제한", new Vector3(-13f, 0f, 54f), new Vector3(2f, .25f, .3f), font), // 원문 바깥길과 회귀 조건
                TrialMarker(boards, "표지가 드러난 뒤 출발 · 다음 무리 전에 귀환", new Vector3(-13f, 0f, 60f), new Vector3(2f, .25f, .3f), font), // 원문의 같은 날 출발·귀환 시각 조건
                TrialMarker(boards, "높은 대기 바위 · 정지 선이 보이면 멈춤", new Vector3(-12f, 5f, 66f), new Vector3(2f, .25f, .3f), font) // 바위 뒤 낮은 노출 위치의 대기와 실제 정지 조건
            };
            DrawPicture(pictures[0], new[] { new Vector2(-.8f, .4f), new Vector2(.7f, .4f), new Vector2(.4f, .65f) }); // 바깥 이동 방향을 나타내는 시험 선
            DrawPicture(pictures[0], new[] { new Vector2(.8f, .1f), new Vector2(-.7f, .1f), new Vector2(-.4f, -.15f) }); // 같은 바깥길로 되돌아가는 시험 선
            DrawPicture(pictures[1], new[] { new Vector2(-.8f, .15f), new Vector2(-.4f, .05f), new Vector2(0f, .15f), new Vector2(.4f, .05f), new Vector2(.8f, .15f) }); // 물에 잠겼다 드러나는 높이의 시험 선
            DrawPicture(pictures[1], new[] { new Vector2(0f, -.12f), new Vector2(0f, .58f), new Vector2(.32f, .58f) }); // 물 위에 드러나는 출발 표지 시험 선
            DrawPicture(pictures[2], new[] { new Vector2(-.8f, -.1f), new Vector2(-.4f, .45f), new Vector2(.3f, .45f), new Vector2(.7f, .05f) }); // 통행이 불가하면 기다리는 높은 바위 시험 선
            DrawPicture(pictures[2], new[] { new Vector2(-.45f, .68f), new Vector2(.45f, .68f) }); // 원문에서 멈추라는 신호의 시험 선
            boards.gameObject.SetActive(false); // 네리사에게서 그림이 열리기 전 비표시

            var entry = binding.gameObject.AddComponent<FlightStoryChapterFourEntry>(); // 실제 무보상 통로와 협의 단계의 실행기
            entry.Configure(crossing.gameObject, contact.gameObject, permit, returnMarker, stability, vera, veraStation, blocker, corridor, passage, arrival, gate, travelers, reception, // 허가·실제 통로·도착과 양쪽 인원 위치 연결
                resume, outside, restricted, nerissa, boards.gameObject, pictures, Facts("C04-S01", 3), Facts("C04-S02", 4)); // 외부 안전 조건·현지 그림·장면 증거 연결
            foreach (FlightStorySceneBinding scene in binding.scenes) // 두 비전투 장면에 실제 근거 생산자 연결
            {
                Array.Fill(scene.evidenceProducers, entry); // 현장 통행과 협의 조건의 실행기
            }
            binding.spatialSafetyReviewed = true; // 각 통로와 부피를 실제 시험 프리팹에 배치한 상태

            BoxCollider PassagePoint(string label, float z) // 실제 통로의 순서별로 분리된 비행 공간
            {
                Vector3 position = new Vector3(0f, 1f, z); // 통로의 현재 단계에 해당하는 지역 위치
                TrialMarker(crossing, label, position + Vector3.up * 2.5f, new Vector3(.8f, .3f, .35f), font); // 조종사를 안내하는 통로 위쪽 시험 표지
                return TrialVolume(crossing, label, position, new Vector3(8f, 6f, 3.5f)); // 표지 아래 실제 비행체 확인 부피
            }

            FlightStoryChapterFourEntry.Traveler Member(string id, string name, float x, float startZ, float endZ) // 원문 신원에 연결한 개별 표식과 안전 도착점
            {
                Transform start = Child(anchor, name + " 출발 위치", new Vector3(x, 0f, startZ)); // 인간 쪽 실제 출발 대기 좌표
                Transform end = Child(anchor, name + " 안전 대기 위치", new Vector3(x, 0f, endZ)); // 반대편의 서로 다른 실제 도착 좌표
                Transform marker = TrialMarker(anchor, name, start.localPosition, new Vector3(.6f, 1.4f, .6f), font); // 정식 인물 모델 없이 실제 움직이는 역할 표식
                var person = marker.gameObject.AddComponent<FlightStoryRosterMember>(); // 동일한 이름만 확인할 실제 명단 배우
                person.Configure(id); // 출격 내부에서 바뀌지 않는 원문 신원 ID
                manifest.Add(new FlightStoryManifestEntry { Id = id, GroupId = "first_crossing_party", DestinationId = gate.DestinationId }); // 확인된 조사대에 한정된 실제 도착 명단
                return new FlightStoryChapterFourEntry.Traveler { member = person, start = start, end = end }; // 역할의 물리 출발과 반대편 안전 도착 연결
            }

            FlightStoryEvidenceSignal[] Facts(string scene, int count) // 해당 장면의 정확한 원문 조건 번호
            {
                return Enumerable.Range(1, count).Select(number => TrialSignal(binding, scene, $"O-{scene}.C{number:00}")).ToArray(); // 현재 두 무교전 장면의 실제 근거
            }
        }

        private static void DrawPicture(Transform parent, Vector2[] vertices) // 문서나 정식 모델 없이 현장에서 읽을 시험 그림의 실제 선
        {
            for (int index = 1; index < vertices.Length; index++) // 서로 잇는 시험 그림의 선분
            {
                Vector2 from = vertices[index - 1]; // 현재 선분의 출발 위치
                Vector2 to = vertices[index]; // 현재 선분의 끝 위치
                Vector2 delta = to - from; // 현장 표면에서 읽을 선의 방향
                GameObject stroke = GameObject.CreatePrimitive(PrimitiveType.Cube); // 실제 씬에 배치한 단순 선 형상
                stroke.name = "그림 시험 선"; // 정식 이미지와 구별한 현장 표시
                stroke.transform.SetParent(parent, false); // 각 그림 표지의 지역 좌표
                stroke.transform.localPosition = (Vector3)((from + to) * .5f) + Vector3.back * .25f; // 글자와 분리한 실제 그림 선의 중심
                stroke.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg); // 양 끝의 실제 위치를 잇는 선 방향
                stroke.transform.localScale = new Vector3(delta.magnitude, .06f, .08f); // 게임 화면에 남는 실제 그림의 선 두께
                DestroyImmediate(stroke.GetComponent<Collider>()); // 그림 조각과 물리 비행 충돌 분리
            }
        }
    }
}
