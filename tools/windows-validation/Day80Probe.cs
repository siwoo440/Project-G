using System; // 실행 인수와 시험 오류
using System.Collections; // Unity 프레임 대기
using System.Globalization; // CSV 소수점 표준화
using System.IO; // 검증 결과를 별도 위치에 저장
using System.Text; // 프레임 CSV 배치 저장
using Unity.Profiling; // 지원 런타임의 GC 할당 관측
using UnityEngine; // 씬과 프레임 시간
using UnityEngine.Profiling; // Unity 내부 할당량 조회
using UnityEngine.Rendering; // 그래픽 없는 실행 구분
using UnityEngine.SceneManagement; // 기존 제품 씬 진입

namespace ProjectG // 기존 런타임 검증 훅 접근 범위
{
    public sealed class ProjectGDay80Probe : MonoBehaviour // 별도 플레이어에만 포함되는 자동 경로
    {
        private const int WarmFrames = 60; // 표본 전에 버리는 프레임 수
        private const int SampleFrames = 180; // 조건별 기록 프레임 수
        private const int ThreatCount = 128; // 기준 부하의 활성 적탄 수
        private string phase; // 부팅·저장·복구·성능 중 지정 단계
        private string destination; // 이번 단계의 결과 파일

        [Serializable] // 구조화된 실행 결과
        private sealed class Result // 각 단계의 기동과 저장 상태
        {
            public bool passed; // 확인된 단계 결과
            public string phase; // 적용한 검증 단계
            public string error; // 실패의 정확한 원인
            public string scene; // 관측한 실제 제품 씬
            public string unity; // Unity 버전
            public string graphics; // 실제 그래픽 API
            public string gpu; // 실제 그래픽 장치
            public string cpu; // 실제 프로세서
            public string os; // 실행 OS
            public int ramMb; // 시스템 RAM
            public int width; // 실제 화면 너비
            public int height; // 실제 화면 높이
            public int targetFps; // 현재 프레임 상한
            public int vsync; // 현재 VSync 설정
            public string pending; // 아직 복구하지 않은 실제 출격 ID
            public int gold; // 계정 골드
            public int crystals; // 공용 결정 개수
            public int rianMastery; // 리안 숙련도
            public int samples; // 프레임 응답 행 개수
            public int cpuGpuTimingSamples; // 고유한 프레임 타이밍 개수
            public bool gcCounterAvailable; // 실제 GC 프레임 카운터 지원 여부
            public int qualityIndex; // 실제 Unity 품질 인덱스
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] // 첫 제품 씬보다 먼저 설치
        private static void Install() // 격리 프로세스에서만 검증기를 올림
        {
            string mode = Environment.GetEnvironmentVariable("PROJECTG_DAY80_PHASE"); // 런 단계
            string path = Environment.GetEnvironmentVariable("PROJECTG_DAY80_PLAYER_REPORT"); // 전용 결과 위치
            if (string.IsNullOrEmpty(mode) || string.IsNullOrEmpty(path) || !Path.IsPathRooted(path)) // 격리 실행 환경 지정 여부
            {
                return; // 제품 동작에 추가 처리 없음
            }
            var runner = new GameObject("ProjectGDay80Probe").AddComponent<ProjectGDay80Probe>(); // 씬을 오가는 검증기
            runner.phase = mode; // 선택한 검증 단계 보관
            runner.destination = path; // 결과 파일 보관
            DontDestroyOnLoad(runner.gameObject); // 제품 씬과 수명을 분리
        }

        private IEnumerator Start() // 실제 제품 씬의 초기화 뒤 단계 진행
        {
            yield return null; // 제품 타이틀 Start 호출 대기
            yield return null; // 첫 메뉴 프레임 대기
            if (SceneManager.GetActiveScene().name != FlightTitleMenu.SceneName) // 실제 첫 씬 확인
            {
                Finish(false, "Expected FlightMainMenu"); // 부팅 실패 기록
                yield break; // 뒤이어 게임 상태 변경 방지
            }
            if (phase == "boot") // 제품 최초 부팅만 검증
            {
                Finish(true); // 타이틀 씬 시작 결과
                yield break; // 검증 플레이어 정상 종료
            }
            if (phase == "recovery" || phase == "recovery-repeat") // 두 번의 인디펜던트 타이틀 부팅
            {
                FlightProgressStore store = FlightProgress.Current; // 실제 타이틀에서 이미 복구한 저장
                bool valid = store.Error == null && string.IsNullOrEmpty(store.PendingId) && store.Gold == 150 && store.SharedCrystals == 3 && store.GetMastery(FlightBroomPilot.Rian) == 10; // 정확히 한 번의 참여 보상
                Finish(valid, valid ? null : "Unexpected recovered profile totals"); // 실제 누적 결과 기록
                yield break; // 새 타이틀 프로세스 종료
            }
            if (phase != "seed" && phase != "perf") // 지원 단계만 실행
            {
                Finish(false, "Unknown probe phase"); // 지원하지 않는 검증 명시
                yield break; // 제품 씬 조작 없이 종료
            }
            FlightSortieChoice.Launch(FlightBroomPilot.Rian); // 입력 장치를 건드리지 않고 제품 출격 경로 사용
            yield return SceneManager.LoadSceneAsync(FlightSortieChoice.StageScene); // 등록된 외곽 항로 열기
            yield return null; // 첫 전투 프레임과 구성 초기화
            if (phase == "seed") // 실제 첫 웨이브의 지급 대기 기록
            {
                float until = Time.realtimeSinceStartup + 45f; // 무한 대기 방지
                FlightProgressStore store = FlightProgress.Current; // 실제 내구성 있는 참여 기록 읽기
                while (string.IsNullOrEmpty(store.PendingId) && store.Error == null && Time.realtimeSinceStartup < until) // 첫 웨이브의 Begin 대기
                {
                    yield return null; // 제품 웨이브 스케줄러 실행
                }
                bool ready = !string.IsNullOrEmpty(store.PendingId) && store.Error == null && File.Exists(Environment.GetEnvironmentVariable("PROJECTG_FLIGHT_PROGRESS_TEST")); // 파일과 참여 ID 확인
                Finish(ready, ready ? null : "First wave did not persist a pending sortie", keepAlive: ready); // 준비 시 부모 프로세스가 중단할 때까지 실행
                yield break; // 중단 대기 중 다른 자동 조작 없음
            }
            yield return Measure(); // 실제 플레이어의 프레임 성능 표본
        }

        private IEnumerator Measure() // 재현 가능한 카메라·적탄 조건
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) // 실제 GPU 렌더가 열리지 않은 상태
            {
                Finish(false, "Performance requires a real graphics device"); // 헤드리스 측정 오인 방지
                yield break; // 프레임 데이터 생성 중지
            }
            QualitySettings.vSyncCount = 0; // VSync 병목과 렌더 성능을 분리
            Application.targetFrameRate = -1; // 제품 상한과 별도의 계측 조건
            FlightEnemyEncounter encounter = FindFirstObjectByType<FlightEnemyEncounter>(); // 실제 웨이브 스케줄러
            FlightThreatPool pool = FindFirstObjectByType<FlightThreatPool>(); // 실제 이동·판정 적탄 풀
            Camera view = Camera.main; // 제품 전투 카메라
            if (encounter == null || pool == null || view == null || pool.Capacity < ThreatCount) // 고정 부하의 필수 씬 구성
            {
                Finish(false, "Performance scene does not have its camera, encounter or capacity"); // 성능 부하를 구성할 수 없는 이유
                yield break; // 부정확한 결과 생성 방지
            }
            encounter.enabled = false; // 이번 표본에서는 무작위 웨이브 생성 중단
            pool.ReturnAll(); // 이전 씬 초기화 탄이 있으면 회수
            for (int index = 0; index < ThreatCount; index++) // 뷰포트 안에 16×8 배열의 동일 탄 배치
            {
                float x = Mathf.Lerp(0.20f, 0.80f, (index % 16) / 15f); // 좌우 여백이 있는 배열
                float y = Mathf.Lerp(0.25f, 0.77f, (index / 16) / 7f); // 위아래 여백이 있는 배열
                Vector3 point = view.ViewportToWorldPoint(new Vector3(x, y, 24f)); // 카메라 앞 적탄 위치
                pool.TryFire(point, view.transform.forward, 0.10f, 1); // 작은 전진의 실제 탄막 갱신
            }
            for (int frame = 0; frame < WarmFrames; frame++) // 시작 비용을 제외하는 준비 표본
            {
                FrameTimingManager.CaptureFrameTimings(); // 계측 버퍼 준비
                yield return null; // 한 프레임 진행
            }
            var timings = new FrameTiming[1]; // 최신 프레임 결과용 사전 배열
            var frames = new double[SampleFrames, 3]; // 프레임·CPU·GPU 시간 배열
            var gcBytes = new long[SampleFrames]; // 프레임당 GC 할당량
            var memoryBytes = new long[SampleFrames]; // Unity 총 할당량
            ulong lastTiming = 0; // 중복 렌더 타임스탬프 방지
            int recordedTimings = 0; // 제공된 고유 타이밍 수
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1); // 카운터가 있을 때만 기록
            for (int frame = 0; frame < SampleFrames; frame++) // 측정 프레임 관찰
            {
                FrameTimingManager.CaptureFrameTimings(); // Unity 프레임 계측 요청
                yield return null; // 렌더 및 다음 프레임 대기
                if (pool.ActiveCount != ThreatCount || pool.CreatedCount != ThreatCount) // 기준 부하가 끝까지 같은지 확인
                {
                    Finish(false, "Active or created projectile count changed at sample " + frame); // 실패 시점 명시
                    yield break; // 누락 구간을 성공으로 기록하지 않음
                }
                frames[frame, 0] = Time.unscaledDeltaTime * 1000.0; // 제품 프레임 간격 밀리초
                frames[frame, 1] = frames[frame, 2] = double.NaN; // 타이밍 미지원 표본 자리
                if (FrameTimingManager.GetLatestTimings(1, timings) == 1 && timings[0].frameStartTimestamp != lastTiming) // 프레임별 새 타이밍만 사용
                {
                    lastTiming = timings[0].frameStartTimestamp; // 다음 중복 판단 기준
                    frames[frame, 1] = timings[0].cpuFrameTime > 0 ? timings[0].cpuFrameTime : double.NaN; // 지원하는 CPU 시간
                    frames[frame, 2] = timings[0].gpuFrameTime > 0 ? timings[0].gpuFrameTime : double.NaN; // 지원하는 GPU 시간
                    recordedTimings++; // 새 계측 건수
                }
                gcBytes[frame] = gc.Valid && gc.Count > 0 ? gc.LastValue : -1; // 미지원 시 빈 열로 기록
                memoryBytes[frame] = Profiler.GetTotalAllocatedMemoryLong(); // Unity가 보고한 메모리
            }
            var csv = new StringBuilder("frame,frame_ms,cpu_ms,gpu_ms,gc_alloc_bytes,unity_used_bytes,active_threats,created_threats\n"); // 측정 CSV 헤더
            for (int frame = 0; frame < SampleFrames; frame++) // 실제 계측 후에만 문자열 할당
            {
                csv.Append(frame + 1).Append(',').Append(Format(frames[frame, 0])).Append(',').Append(Format(frames[frame, 1])).Append(',').Append(Format(frames[frame, 2])).Append(','); // 시간과 프레임 번호
                if (gcBytes[frame] >= 0) // 지원하는 GC 값만 출력
                {
                    csv.Append(gcBytes[frame]); // GC 할당 수치
                }
                csv.Append(',').Append(memoryBytes[frame]).Append(',').Append(ThreatCount).Append(',').Append(ThreatCount).Append('\n'); // 메모리와 고정 적탄 수
            }
            File.WriteAllText(Path.ChangeExtension(destination, ".csv"), csv.ToString()); // 검증 결과 옆 원래 프레임 표본
            Finish(true, samples: SampleFrames, timings: recordedTimings, gcAvailable: gc.Valid && gc.Count > 0); // 상태와 실제 표본 수 기록
        }

        private static string Format(double value) // 값이나 미지원 빈 칸의 일관된 표기
        {
            return double.IsNaN(value) ? string.Empty : value.ToString("F6", CultureInfo.InvariantCulture); // 쉼표와 겹치지 않는 표기
        }

        private void Finish(bool passed, string error = null, bool keepAlive = false, int samples = 0, int timings = 0, bool gcAvailable = false) // 단계의 결과와 프로세스 종료
        {
            FlightProgressStore store = FlightProgress.Current; // 제품과 같은 계정 관측
            var result = new Result // Unity의 실제 실행 조건
            {
                passed = passed, phase = phase, scene = SceneManager.GetActiveScene().name, error = error, // 실제 실행 단계와 오류
                unity = Application.unityVersion, graphics = SystemInfo.graphicsDeviceType.ToString(), gpu = SystemInfo.graphicsDeviceName, // 렌더 장치와 버전
                cpu = SystemInfo.processorType, os = SystemInfo.operatingSystem, ramMb = SystemInfo.systemMemorySize, // 현재 PC 제원
                width = Screen.width, height = Screen.height, vsync = QualitySettings.vSyncCount, targetFps = Application.targetFrameRate, // 실제 해상도 및 프레임 설정
                qualityIndex = QualitySettings.GetQualityLevel(), // 실제 품질 설정
                pending = store.PendingId, gold = store.Gold, crystals = store.SharedCrystals, rianMastery = store.GetMastery(FlightBroomPilot.Rian), // 저장 상태와 리안 복구
                samples = samples, cpuGpuTimingSamples = timings, gcCounterAvailable = gcAvailable // 사용할 수 있는 계측 자료
            };
            string pending = destination + ".tmp"; // 부분적으로 쓴 JSON을 읽지 않도록 임시 파일
            File.WriteAllText(pending, JsonUtility.ToJson(result, true)); // 결과 파일 완성
            File.Move(pending, destination); // 완료된 결과를 한 번에 공개
            if (!keepAlive) // 외부 강제 종료 단계만 프로세스를 남김
            {
                Application.Quit(passed ? 0 : 2); // 단계 결과를 프로세스 코드로 전달
            }
        }
    }
}
