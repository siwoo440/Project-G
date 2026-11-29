using System; // 빌드 실행 환경 조회
using System.IO; // 격리 경로와 결과 기록
using System.Linq; // 등록된 씬의 실제 순서 조회
using UnityEditor; // Windows 플레이어 빌드 API
using UnityEditor.Build.Reporting; // 빌드 결과 집계
using UnityEngine; // 현재 Unity 프로젝트 조회

public static class ProjectGDay80Build // 격리 프로젝트 전용 빌드 진입점
{
    [Serializable] // JSON 빌드 결과 필드
    private sealed class Summary // 빌드의 실제 옵션과 결과
    {
        public string target; // Unity 대상 플랫폼
        public string result; // Unity 최종 결과
        public string version; // 에디터 버전
        public string[] scenes; // 빌드 씬의 순서
        public int errors; // 빌드 오류 수
        public int warnings; // 빌드 경고 수
        public long bytes; // Unity 산출물 용량
        public bool probe; // 별도 런타임 계측 빌드 여부
    }

    public static void Run() // 명령줄에서 호출하는 Windows x64 빌드
    {
        string project = Directory.GetParent(Application.dataPath).FullName; // 현재 프로젝트의 루트
        Require(File.Exists(Path.Combine(project, ".projectg-day80-staging")), "Missing isolated project marker"); // 격리 복사본을 확인
        string destination = ReadPath("PROJECTG_DAY80_EXE"); // 고유한 플레이어 출력 위치
        string summaryPath = ReadPath("PROJECTG_DAY80_BUILD_REPORT"); // 고유한 빌드 요약 위치
        bool probe = Environment.GetEnvironmentVariable("PROJECTG_DAY80_BUILD_KIND") == "probe"; // 검증용 복사본의 요청 여부
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(); // 현재 커밋의 등록된 씬들
        Require(scenes.Length > 0 && scenes[0] == "Assets/Scenes/FlightMainMenu.unity", "FlightMainMenu must be first"); // 실제 게임 시작점 확인
        Require(!File.Exists(destination) && !File.Exists(summaryPath), "Build output already exists"); // 이전 산출물 덮어쓰기 방지
        if (probe) // 동일 소스의 별도 계측 빌드
        {
            PlayerSettings.companyName = "ProjectG.Validation"; // 실제 사용자 저장과 다른 회사 이름
            PlayerSettings.productName = Path.GetFileName(Path.GetDirectoryName(summaryPath)); // 이번 실행의 고유한 제품 이름
            PlayerSettings.enableFrameTimingStats = true; // CPU·GPU 프레임 계측 활성화
        }
        var options = new BuildPlayerOptions // 플레이어 빌드 정의
        {
            scenes = scenes, // 커밋에 있는 빌드 순서
            target = BuildTarget.StandaloneWindows64, // Windows 64비트
            locationPathName = destination, // 런마다 다른 EXE 경로
            options = BuildOptions.None // 일반 배포 빌드 옵션
        };
        BuildReport report = BuildPipeline.BuildPlayer(options); // 캐시가 없는 격리 프로젝트 빌드
        var summary = new Summary // 실제 결과를 파일로 남길 내용
        {
            target = options.target.ToString(), // 지정한 Windows 대상
            result = report.summary.result.ToString(), // 빌드 성공 또는 실패
            version = Application.unityVersion, // 실제로 사용한 에디터
            scenes = scenes, // 첫 씬을 포함한 등록 순서
            errors = report.summary.totalErrors, // 실제 오류 수
            warnings = report.summary.totalWarnings, // 실제 경고 수
            bytes = checked((long)report.summary.totalSize), // Unity 집계 바이트 수
            probe = probe // 배포 또는 검증 빌드 구분
        };
        File.WriteAllText(summaryPath, JsonUtility.ToJson(summary, true)); // 로그와 별도인 구조화 결과
        Require(report.summary.result == BuildResult.Succeeded && report.summary.totalErrors == 0, "Unity player build failed"); // 빌드 실패를 종료 상태로 전달
    }

    private static string ReadPath(string key) // 명령줄 설정에 지정한 절대 경로
    {
        string path = Environment.GetEnvironmentVariable(key); // 공백을 포함해 그대로 전달된 값
        Require(!string.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path), "Missing absolute path for " + key); // 모호한 상대 경로 방지
        return Path.GetFullPath(path); // 정규화된 파일 경로
    }

    private static void Require(bool condition, string message) // 실패를 Unity 배치 종료 상태로 전달
    {
        if (!condition) // 필수 조건 불충족
        {
            throw new InvalidOperationException(message); // 검증 가능한 오류 메시지
        }
    }
}
