using System; // 업적 저장 비트 플래그

namespace ProjectG // 영구 진행의 로컬 업적
{
    [Flags] // 한 출격에서 달성할 여러 초기 과제
    internal enum FlightLocalAchievement // 카탈로그와 정산이 공유하는 식별값
    {
        None = 0, // 기록할 조건 없음
        AriaTask = 1 << 0, // 아리아 기본·집중 적중 과제
        RianTask = 1 << 1, // 리안 약점 적중 과제
        FirstSortie = 1 << 2, // 최초 본편 참여
        FirstCard = 1 << 3, // 최초 레벨업 카드 선택
        FirstItem = 1 << 4, // 최초 강화 아이템 획득
        FirstGraze = 1 << 5, // 최초 실제 그레이즈
        Graze25 = 1 << 6, // 한 출격 그레이즈 25회
        FirstUltimate = 1 << 7, // 최초 성공한 필살기
        FirstMidBoss = 1 << 8, // 최초 중간 보스 처치
        FirstStoryClear = 1 << 9, // 최초 본편 스테이지 완료
        BothPilotClears = 1 << 10, // 아리아·리안 각각 본편 완료
        CleanStoryClear = 1 << 11, // 유효 피격 없는 최초 본편 완료
        FirstGrowth = 1 << 12 // 최초 영구 성장 노드 해금
    }

    internal readonly struct FlightSortieAchievementEvidence // 이번 정상 출격에서 확인된 실제 판정
    {
        internal readonly bool Tracked; // 첫 웨이브를 정상 시작한 시험 여부
        internal readonly bool WasHit; // 보호막으로 막은 접촉까지 포함한 피격 여부
        internal readonly FlightLocalAchievement Flags; // 실제 카드·획득·그레이즈·필살기

        internal FlightSortieAchievementEvidence(bool tracked, bool wasHit, FlightLocalAchievement flags) // 실제 정산까지의 판정 스냅샷
        {
            Tracked = tracked; // 확인 가능한 실제 출격 참여 여부
            WasHit = wasHit; // 이전 체력 값과 독립된 피격 기록
            Flags = flags; // 이번 출격에서 충족한 초기 조건
        }
    }

    internal static class FlightLocalAchievements // 기획서 10의 표시와 공개 상태
    {
        internal const string FirstStoryStage = "Assets/Scenes/OuterIslandsStage.unity"; // 첫 스토리 스테이지의 실제 경로
        internal const FlightLocalAchievement CombatTrialFlags = FlightLocalAchievement.FirstCard | FlightLocalAchievement.FirstItem | FlightLocalAchievement.FirstGraze | FlightLocalAchievement.Graze25 | FlightLocalAchievement.FirstUltimate; // 이번 전투에서 새로 수집할 근거

        internal readonly struct Entry // 이름과 설명의 단일 기준
        {
            internal readonly FlightLocalAchievement Achievement; // 저장에서 조회할 과제
            internal readonly string Title; // 공개 가능한 기획서 표시 이름
            internal readonly string Description; // 달성 조건의 한국어 설명
            internal readonly bool Confirmed; // 아리아·리안의 확정 조건과 보상
            internal readonly bool Hidden; // 달성 전 목록 전체에서 숨기는 항목

            internal Entry(FlightLocalAchievement achievement, string title, string description, bool confirmed = false, bool hidden = false) // 기획서 확정 여부와 공개 설정
            {
                Achievement = achievement; // 동일한 저장 상태 조회
                Title = title; // 실제 화면 제목
                Description = description; // 확인할 달성 기준
                Confirmed = confirmed; // 초기 시험 조건과 구별
                Hidden = hidden; // 제목·설명의 표시 결정
            }

            internal bool IsVisible(bool complete) => complete || !Hidden; // 숨김 과제의 달성 뒤 공개
        }

        internal static readonly Entry[] All = // 확정 두 과제와 초기 시험 후보 열한 개
        {
            new Entry(FlightLocalAchievement.AriaTask, "연속 포화", "아리아로 한 출격에서 기본·집중 공격 50회 적중. 관통 시 적마다 1회. 최초 정산 보상 증표 1개.", confirmed: true), // 아리아 조건과 보상 확정
            new Entry(FlightLocalAchievement.RianTask, "약점 포착", "리안으로 한 출격에서 약점 10회 적중. 최초 정산 보상 증표 1개.", confirmed: true), // 리안 조건과 보상 확정
            new Entry(FlightLocalAchievement.FirstSortie, "첫 비행", "첫 전투 출격을 시작한다."), // 진행 초기 시험안
            new Entry(FlightLocalAchievement.FirstCard, "새로운 선택", "레벨업 카드 1개를 처음 선택한다."), // 성장 초기 시험안
            new Entry(FlightLocalAchievement.FirstItem, "첫 보급", "적이 떨어뜨린 강화 아이템 1개를 처음 획득한다."), // 아이템 초기 시험안
            new Entry(FlightLocalAchievement.FirstGraze, "탄환의 틈", "그레이즈를 처음 달성한다."), // 회피 초기 시험안
            new Entry(FlightLocalAchievement.Graze25, "아슬아슬한 비행", "한 출격에서 그레이즈 25회를 달성한다."), // 출격 누적 초기 시험안
            new Entry(FlightLocalAchievement.FirstUltimate, "하늘을 가르는 힘", "필살기를 처음 사용한다."), // 스킬 초기 시험안
            new Entry(FlightLocalAchievement.FirstMidBoss, "첫 번째 관문", "중간 보스를 처음 처치한다.", hidden: true), // 달성 전 숨김 초기 시험안
            new Entry(FlightLocalAchievement.FirstStoryClear, "하늘섬의 수호자", "첫 스토리 스테이지를 처음 클리어한다.", hidden: true), // 달성 전 숨김 초기 시험안
            new Entry(FlightLocalAchievement.BothPilotClears, "서로 다른 날개", "아리아와 리안으로 첫 스테이지를 각각 1회 클리어한다."), // 조종사별 초기 시험안
            new Entry(FlightLocalAchievement.CleanStoryClear, "완벽한 비행", "한 출격에서 피격 없이 첫 스테이지를 클리어한다. 보호막으로 막은 공격도 피격으로 센다."), // 무피격 초기 시험안
            new Entry(FlightLocalAchievement.FirstGrowth, "새로운 가능성", "영구 성장 선택지 1개를 처음 해금한다.") // 영구 성장 초기 시험안
        };
    }
}
