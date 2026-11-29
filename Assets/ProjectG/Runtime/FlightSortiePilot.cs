using UnityEngine; // 새 출격의 실제 캐릭터 적용

namespace ProjectG // 프로젝트 게임 영역
{
    internal enum FlightSortieMode // 같은 항로 씬에서 선택한 출격 방식
    {
        Story, // 하늘섬 외곽 항로의 본편 진행
        BossRush, // 두 보스 연속 도전
        Expedition, // 탐험에서 고른 현재 전투
        ChapterRecon, // 제1장 항로 흔적 조사
        ChapterDefense, // 제1장 관측소 방어
        PracticeMidBoss, // 점수 기록과 분리한 중간 보스 훈련
        PracticeFinalBoss // 점수 기록과 분리한 최종 보스 훈련
    }

    internal static class FlightSortieChoice // 메인·준비·전투 사이의 캐릭터 선택
    {
        internal const string BriefingScene = "FlightSortieBriefing"; // 배포 출격 준비 씬
        internal const string StageScene = "OuterIslandsStage"; // 정식 하늘섬 전투
        private static FlightBroomPilot preparing; // 타이틀에서 선택 화면으로 가져갈 캐릭터
        private static FlightBroomPilot? pending; // 출발 승인 후 다음 항로에서 읽을 조종사

        internal static FlightBroomPilot Initial => preparing; // 출격 준비의 시작 선택
        internal static FlightSortieMode PendingMode { get; private set; } // 같은 항로 씬으로 전달할 모드
        internal static bool ViaVillage { get; private set; } // 준비에서 돌아갈 실제 입장 경로

        internal static void RememberPilot(FlightBroomPilot selected) // 연습과 마을을 오가는 임시 조종사 선택
        {
            preparing = selected; // 저장과 실제 전투 시작 없이 이전 선택 복원
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] // 도메인 재시작이 없는 플레이도 정리
        private static void Reset() // 이전 플레이의 임시 씬 전달값 삭제
        {
            preparing = FlightBroomPilot.Aria; // 최초 캐릭터의 기본값
            pending = null; // 승인된 출격 없음
            PendingMode = FlightSortieMode.Story; // 새 실행에서는 일반 항로
            ViaVillage = false; // 시작하지 않은 마을 동선
        }

        internal static void Open(bool resume) // 새 게임 또는 이어서하기 버튼
        {
            var previous = (FlightBroomPilot)(resume && FlightTitleSettings.CanStore ? PlayerPrefs.GetInt(FlightTitleSettings.Key("Pilot"), 0) : 0); // 마지막으로 출발한 조종사 값
            preparing = FlightPilotRoster.CanSelect(previous) ? previous : FlightBroomPilot.Aria; // 현재 선택할 수 있는 조종사 복원
            pending = null; // 새로운 시작 선택의 이전 값 제거
            PendingMode = FlightSortieMode.Story; // 타이틀에서 이전 모드 요청 제거
            ViaVillage = false; // 착륙장에서 출격소를 찾아가는 새 진입
        }

        internal static void EnterViaVillage() // 그 출격소에서 편성 화면을 연 경우
        {
            ViaVillage = true; // 준비 화면의 뒤로가기를 같은 시설에 연결
        }

        internal static void Launch(FlightBroomPilot selected) // 출발 확정에서만 저장
        {
            pending = selected; // 실제 출격 시작점까지 전달
            PendingMode = FlightSortieMode.Story; // 일반 출격 버튼에 맞는 모드
            ViaVillage = false; // 마을과 준비의 임시 방문이 끝난 상태
            if (FlightTitleSettings.CanStore) // 플레이어 또는 독립 시험의 저장 환경
            {
                PlayerPrefs.SetString(FlightTitleSettings.Key("Resume"), StageScene); // 실제 출발 이후 이어서하기 상태
                PlayerPrefs.SetInt(FlightTitleSettings.Key("Pilot"), (int)selected); // 다음에 이어서 선택할 조종사
                PlayerPrefs.Save(); // 게임 재실행 후에도 출격 준비 복원
            }
        }

        internal static bool LaunchChapter(FlightBroomPilot selected, int mission) // 제1장 임무 해금과 출격 요청
        {
            if (!FlightProgress.Current.CanStartChapter(mission)) // 저장된 임무 순서를 확인
            {
                return false; // 잘못된 직접 진입 차단
            }
            pending = selected; // 정식 출격과 같은 캐릭터
            PendingMode = mission == 1 ? FlightSortieMode.ChapterRecon : FlightSortieMode.ChapterDefense; // 조사 또는 방어 장면 조건
            ViaVillage = false; // 임무 요청 후 마을 임시 상태 종료
            return true; // 다음 씬에서 소비할 요청 완료
        }

        internal static void LaunchBossRush(FlightBroomPilot selected) // 일반 이어서하기에 영향 없는 보스 연속 모드
        {
            pending = selected; // 전투에서 사용하는 조종사
            PendingMode = FlightSortieMode.BossRush; // 씬의 별도 웨이브 묶음 사용
            ViaVillage = false; // 현재 조합을 실전에 전달하고 준비는 닫음
        }

        internal static bool IsBossPractice(FlightSortieMode mode) // 보스별 연습 모드 확인
        {
            return mode == FlightSortieMode.PracticeMidBoss || mode == FlightSortieMode.PracticeFinalBoss; // 훈련 버튼으로 선택할 두 상대
        }

        internal static string BossPracticeName(FlightSortieMode mode) // 선택한 보스 훈련의 결과 제목
        {
            return mode == FlightSortieMode.PracticeMidBoss ? "중간 보스 연습" : "최종 보스 연습"; // 해당 상대 이름과 훈련 상태
        }

        internal static void LaunchBossPractice(FlightBroomPilot selected, FlightSortieMode mode) // 선택한 보스의 독립 훈련 시작
        {
            pending = selected; // 전투와 훈련 복귀에서 유지할 조종사
            PendingMode = mode; // 실제 장면에서 사용할 보스와 기록 범위
        }

        internal static void LaunchExpedition(FlightBroomPilot selected) // 탐험의 저장된 조합으로 전투
        {
            pending = selected; // 조종사를 새로운 전투에 전달
            PendingMode = FlightSortieMode.Expedition; // 지도에서 고른 항로 구간
            ViaVillage = false; // 전투 복귀는 탐험 지도
        }

        internal static FlightBroomPilot Consume() // 다음 실제 전투가 선택을 한 번 읽기
        {
            FlightBroomPilot selected = pending ?? FlightBroomPilot.Aria; // 선택 없이 씬을 열면 기존 기본값
            pending = null; // 다음 독립 테스트로 조종사가 넘어가지 않게 제거
            PendingMode = FlightSortieMode.Story; // 씬의 Awake에서 읽은 임시 모드 비우기
            return selected; // 이번 씬의 시작 조종사
        }
    }

    [DefaultExecutionOrder(-80)] // 기존 무기의 Awake가 끝난 뒤 첫 전투 프레임 전에 적용
    public sealed class FlightSortiePilot : MonoBehaviour // 출격 준비에서 고른 조종사를 전투에 반영
    {
        [SerializeField] private FlightWeapon weapons; // 실제 자동탄·고유기 프로필
        [SerializeField] private FlightEnemyEncounter encounter; // 현재 씬에 배치된 항로 도전 모드
        [SerializeField] private FlightCombatHud hud; // 선택 캐릭터의 스킬 이미지와 패시브

        private void Start() // 실제 하늘섬 전투 진입
        {
            FlightBroomPilot selected = FlightSortieChoice.Consume(); // 준비에서 출발을 확정한 조종사
            weapons.SelectPilot(selected); // 캐릭터 능력과 장비에 실제 선택 연결
            if (encounter != null && encounter.IsExpedition) // 본편 외 탐험 지점의 진행
            {
                FlightExpedition.Checkpoint checkpoint = FlightExpedition.Current; // 이번 탐험의 출항 장착과 기존 강화
                FlightBroomEquipment gear = weapons.GetComponent<FlightBroomEquipment>(); // 실제 활성 조종사의 장비
                FlightCraftedSpellBook book = hud.GetComponent<FlightCraftedSpellBook>(); // 현재 조종사의 두 마법 편성
                if (checkpoint.parts != null && gear.CanApplyPreset((int)selected, checkpoint.parts, out float attack, out _) && book.ApplyExpeditionMagic(checkpoint.spells, checkpoint.priorities, attack)) // 두 편성을 먼저 실제로 검증
                {
                    gear.ApplyExpeditionParts((int)selected, checkpoint.parts); // 영구 장착을 수정하지 않는 이번 부위 선택
                }
                weapons.ExpeditionDamageScale = 1f + 0.2f * checkpoint.power; // 임시 성장의 실제 자동탄 피해
            }
            hud.SetPilot(weapons); // 처음부터 선택한 캐릭터의 전투 HUD
        }
    }
}
