using System.Linq; // 컬렉션 조건 검사와 변환

namespace ProjectG // 프로젝트 G 실행 영역
{
    public static class FlightStoryRunPlan // 시도 계획 자료형
    {
        public static string[] RequiredScenes(FlightStoryStage stage) // 필수 장면 목록 처리
        {
            // 정식 결말과 분리된 선택 후일담
            return stage.sceneIds.Where(id => stage.id != "M-E-1" || id != "E-S05").ToArray(); // 장면 ID 목록 결과 반환
        }
    }
}
