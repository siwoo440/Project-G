using System; // 기본 자료형과 예외
using System.Linq; // 컬렉션 조건 검사와 변환
using UnityEngine; // 기본 코드 참조
using UnityEngine.SceneManagement; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    internal sealed class FlightStoryRequest // 스토리 씬 연결 자료형
    {
        internal string StageId; // 구간 ID 값
        internal FlightStoryPlayMode Mode; // 모드 값
    }

    internal static class FlightStorySelection // 스토리 씬 연결 자료형
    {
        internal static FlightStoryRequest Pending // 대기 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        private static FlightStoryCatalog catalog; // 카탈로그 값
        internal static FlightStoryCatalog Catalog // 카탈로그 값
        {
            get // 스토리 씬 연결 처리
            {
                if (catalog != null) // 카탈로그 조건 확인
                    return catalog; // 카탈로그 결과 반환
                TextAsset asset = Resources.Load<TextAsset>("Story/ProjectGStory"); // 스토리 씬 연결 값 구성
                if (asset == null) // 스토리 씬 연결 조건 확인
                    return null; // 사용 가능한 결과 없음
                FlightStoryCatalog candidate = JsonUtility.FromJson<FlightStoryCatalog>(asset.text); // 카탈로그 값 구성
                if (candidate == null || candidate.Validate().Length != 0) // 스토리 씬 연결 조건 확인
                    return null; // 사용 가능한 결과 없음
                catalog = candidate; // 카탈로그 값 갱신
                return catalog; // 카탈로그 결과 반환
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] // 데이터 변환 및 형식 선언
        private static void Reset() // 스토리 씬 연결 처리
        {
            Pending = null; // 대기 값 갱신
            catalog = null; // 카탈로그 값 갱신
        }

        internal static bool IsUnlocked(FlightStoryStage stage, FlightStoryProgressData progress) // 진행 데이터 처리
        {
            if (stage == null || progress == null || Catalog == null) // 카탈로그 조건 확인
                return false; // 현재 조건 불충족
            if (stage.optional) // 선택 조건 확인
            {
                int chapter = SideChapter(stage.id); // ID 값 구성
                return chapter != 0 && progress.CompletedChapters.Contains("C" + chapter.ToString("00")) // 장 결과 반환
                    && progress.SceneEvents.Contains("EV_C" + chapter.ToString("00") + "_S07_COMPLETE"); // 장면 이벤트 처리
            }
            FlightStoryStage[] main = Catalog.stages.Where(x => !x.optional).ToArray(); // 구간 목록 결과 선택
            int index = Array.FindIndex(main, x => x.id == stage.id); // 주 결과 선택
            if (index < 0) // 스토리 씬 연결 조건 확인
                return false; // 현재 조건 불충족
            if (index == 0) // 스토리 씬 연결 조건 확인
                return true; // 현재 조건 충족
            return main[index - 1].missionIds.All(id => progress.CompletedMissions.Contains(id)); // 완료 임무 목록 결과 반환
        }

        internal static bool IsUrgent(FlightStoryProgressData progress) // 진행 데이터 처리
            => !progress.OperationClear && progress.SceneEvents.Any(x => x.StartsWith("EV_C07_", StringComparison.Ordinal) || x.StartsWith("EV_C08_", StringComparison.Ordinal)); // 스토리 씬 연결 결과 선택

        internal static bool Request(string stageId, FlightBroomPilot pilot, FlightStoryPlayMode mode) // 구간 ID 처리
        {
            FlightStoryStage stage = Catalog?.Stage(stageId); // 실제 등록한 스토리 임무
            FlightStoryProgressData progress = FlightProgress.Current.StoryProgress; // 현재 저장된 선행 임무
            if (Pending != null || !FlightPilotRoster.CanSelect(pilot) || !IsUnlocked(stage, progress) || stage.optional || !IsAuthored(stage)) // 중복 입력과 검수 완료 및 사용 가능 조종사 확인
            {
                return false; // 준비되지 않은 출격 차단
            }
            Pending = new FlightStoryRequest { StageId = stageId, Mode = mode }; // 씬 이동 뒤 읽을 출격 요청
            FlightSortieChoice.Launch(pilot); // 현행 조종사와 장비의 출격 선택
            SceneManager.LoadSceneAsync(FlightSortieChoice.StageScene); // 스토리 바인딩을 읽는 실제 전장
            return true; // 새 씬 이동 요청 확정
        }

        internal static bool IsAuthored(FlightStoryStage stage) // 메뉴와 실제 출격이 공유하는 바인딩 유효성
        {
            if (stage == null) // 등록하지 않은 임무
            {
                return false; // 불완전한 진입 차단
            }
            FlightStoryStageBinding binding = Resources.Load<GameObject>("StoryBindings/" + stage.id)?.GetComponent<FlightStoryStageBinding>(); // 검수할 상태와 실제 구성
            return binding != null && binding.stageId == stage.id && binding.Validate(Catalog).Length == 0; // 검수된 동일 구간만 사용
        }

        internal static void StartInScene(FlightEnemyEncounter encounter, FlightPilotVitals pilot, FlightThreatPool pool) // 시작 장면 처리
        {
            FlightStoryRequest request = Pending; // 대기 값 구성
            Pending = null; // 대기 값 갱신
            if (request == null) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            FlightStoryStageBinding prefab = Resources.Load<GameObject>("StoryBindings/" + request.StageId)?.GetComponent<FlightStoryStageBinding>(); // 구간 ID 값 구성
            if (prefab == null) // 스토리 씬 연결 조건 확인
            {
                Debug.LogError("Story binding was not available at scene entry.", encounter); // 스토리 씬 연결 처리
                return; // 현재 처리 종료
            }
            FlightStoryStageBinding binding = UnityEngine.Object.Instantiate(prefab); // 구간 값 구성
            FlightStoryDirector director = encounter.gameObject.AddComponent<FlightStoryDirector>(); // 진행 제어 값 구성
            encounter.AttachStory(director); // 진행 제어 처리
            director.Initialize(Catalog, binding, encounter, pilot, pool, request.Mode, prefab); // 모드 처리
            FlightStoryHud hud = encounter.gameObject.AddComponent<FlightStoryHud>(); // 스토리 씬 연결 값 구성
            hud.Bind(director); // 진행 제어 처리
        }

        internal static int SideChapter(string id) // ID 처리
        {
            switch (id) // ID 유형 분기
            {
                case "M-SC01": // 스토리 씬 연결 해당 분기
                    return 6; // 스토리 씬 연결 결과 반환
                case "M-SC02": // 스토리 씬 연결 해당 분기
                case "M-SR01": // 스토리 씬 연결 해당 분기
                    return 2; // 스토리 씬 연결 결과 반환
                case "M-SC03": // 스토리 씬 연결 해당 분기
                case "M-SC04": // 스토리 씬 연결 해당 분기
                case "M-SC06": // 스토리 씬 연결 해당 분기
                case "M-SR02": // 스토리 씬 연결 해당 분기
                    return 3; // 스토리 씬 연결 결과 반환
                case "M-SC05": // 스토리 씬 연결 해당 분기
                case "M-SR04": // 스토리 씬 연결 해당 분기
                    return 5; // 스토리 씬 연결 결과 반환
                case "M-SC07": // 스토리 씬 연결 해당 분기
                case "M-SR03": // 스토리 씬 연결 해당 분기
                    return 4; // 스토리 씬 연결 결과 반환
                default: // 스토리 씬 연결 해당 분기
                    return 0; // 스토리 씬 연결 결과 반환
            }
        }
    }
}
