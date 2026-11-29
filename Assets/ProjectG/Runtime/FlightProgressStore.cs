using System; // 저장 수명과 출격 고유 ID
using System.Collections.Generic; // 보류 중인 연구 보상 목록
using System.IO; // 파일 교체와 배타 저장
using System.Text; // JSON 저장 문자 인코딩
using UnityEngine; // JSON 변환과 독립 시험 분리

namespace ProjectG // 프로젝트 영구 성장 영역
{
    [Serializable] // 저장 파일의 최근 출격 영수증
    public sealed class FlightProgressReceipt // 결과 화면과 중단 복구의 확정 보상
    {
        public string RunId; // 한 번만 정산하는 출격 ID
        public FlightBroomPilot Pilot; // 실제 첫 전투에 참가한 조종사
        public bool Cleared; // 실패와 정상 최종 격파 구분
        public bool Recovered; // 강제 종료 뒤 실패로 복원한 출격
        public int Mastery; // 이번 출격의 숙련도 증가
        public int Crystals; // 이번 출격의 공통 천공 결정 증가
        public int Gold; // 이번 출격의 골드 지급량
        public int Marks; // 이번 출격의 조종사 조율의 증표 증가
        public bool FirstTask; // 이번 정상 결과에서 최초 과제 지급
        public FlightBroomReward[] BroomRewards = Array.Empty<FlightBroomReward>(); // 같은 출격에서 확정한 개별 부품
        public string SourceStageId; // 스토리 출격의 참여 시점에 고정한 구간
        public string Termination; // 스토리 출격의 Succeeded·Failed·Recovered 종료 출처
    }

    public sealed class FlightProgressStore : IDisposable // 출격당 원자 정산과 재실행 복구
    {
        [Serializable] // 캐릭터별 숙련도와 전용 재료
        private sealed class PilotProgress // 전투 임시 성장과 독립된 누적값
        {
            public int mastery; // 경계 보상 산정에 쓰는 누적 숙련도
            public int marks; // 보유한 해당 캐릭터 전용 재료
            public bool commonFan; // 마을에서 장착한 산탄 공용 스킬
            public bool completedFirstTask; // 해당 조종사의 과제 보상 지급 이력
            public bool clearedFirstStory; // 해당 조종사의 첫 스토리 스테이지 완료 이력
            public bool researchNormal; // 한 출격의 지정 일반 적 처치 과제
            public bool researchAdvanced; // 해당 조종사의 중간 보스 격파 과제
            public bool researchSpecial; // 해당 조종사의 최종 보스 클리어 과제
        }

        [Serializable] // 상점에서 구매하거나 공방에서 강화한 개별 부품
        private sealed class BroomProgress // 기존 보유 ID와 결합한 영구 데이터
        {
            public string id; // 같은 종류에서도 고정된 개별 ID
            public bool purchased; // 상점에서 구입한 보유 권한
            public int upgrade; // 실제 공방에서 강화한 단계
            public string definitionId; // 세트 부품 종류의 안정적인 카탈로그 ID
            public int grade; // 실제 획득한 부품의 개별 희귀도
            public string name; // 정산 당시의 기획 부품 이름
            public string source; // 지정 처치의 실제 지급 유형
            public bool locked; // 분해를 막는 개별 부품 잠금
            public bool removed; // 원래 지급된 세트 사본의 영구 분해 표시
        }

        [Serializable] // 부품을 처분해도 유지하는 제작 이력
        private sealed class BroomRecipe // 세트 부품 종류별 최고 해금 등급
        {
            public string id; // 카탈로그의 안정적인 부품 종류
            public int grade; // 획득한 등급과 하위 등급 해금
        }

        [Serializable] // 출격 또는 스테이지 최초 격파의 영구 선택권
        private sealed class ResearchReward // 자격과 선행 조건을 기다리는 보상 건
        {
            public string id; // 중복 지급을 막는 원래 보상 식별자
            public int tier; // 선택할 수 있는 일반·심화·특수 단계
            public bool claimed; // 수령 또는 해당 단계 소진 처리 여부
        }

        [Serializable] // 한 번에 교체하는 단일 저장 스냅샷
        private sealed class Save // 진행 중인 출격과 보유 재화
        {
            public int version = 1; // 첫 3D 영구 성장 저장 형식
            public int crystals; // 모든 조종사의 공용 천공 결정
            public int gold; // 모든 조종사의 공용 골드
            public PilotProgress[] pilots = new PilotProgress[Enum.GetValues(typeof(FlightBroomPilot)).Length]; // 열거형 순서의 캐릭터별 성장
            public bool clearedStory; // 프롤로그의 실제 완료 상태
            public int chapterStep; // 제1장 완료 임무 수
            public int localAchievementSchema; // 저장된 업적 증거 범위의 형식 번호
            public FlightLocalAchievement localTrials; // 실제 출격에서 확인된 초기 시험 업적
            public string pendingId; // 실제 참여 후 정산 전인 출격 ID
            public FlightBroomPilot pendingPilot; // 중단 출격을 복구할 캐릭터
            public FlightProgressReceipt recent; // 마지막 지급의 중복 요청 확인
            public string[] unlocks = { "pilot.aria", "pilot.rian" }; // 기존 출격 선택에서 제공하는 기본 해금
            public BroomProgress[] brooms = Array.Empty<BroomProgress>(); // 시작 부품 이후 추가한 개별 보유와 강화 내역
            public BroomRecipe[] broomRecipes = Array.Empty<BroomRecipe>(); // 종류별 영구 제작법 해금
            public ResearchReward[] researchRewards = Array.Empty<ResearchReward>(); // 출격·스테이지별 무료 선택권
            public string pendingStoryStageId; // 실제 전투 시작과 함께 저장하는 스토리 구간
            public FlightStoryProgressData storyProgress = new FlightStoryProgressData(); // 보상과 같은 파일에 확정하는 서사 경계
            public FlightProgressReceipt[] storyReceipts = Array.Empty<FlightProgressReceipt>(); // 이후 출격 중에도 재조회할 스토리 정산 이력
        }

        private const int MarkInterval = 60; // 전용 재료의 시험 숙련도 간격
        private static readonly int[] ShopPrices = { 900, 1800, 3000 }; // 일반·고급·희귀 부품의 기획 상점가
        private static readonly (int Crystals, int Gold)[] ForgePrices = { (3, 300), (4, 450), (5, 600), (7, 800), (9, 1100) }; // +1부터 +5까지 목표 단계 비용
        private static readonly (int Crystals, int Gold)[] CraftPrices = { (6, 600), (10, 1200), (16, 2000), (24, 3000), (36, 4500) }; // 일반부터 전설까지 확정 제작 비용
        private readonly string path; // 단일 영구 저장 원본
        private FileStream ownership; // 같은 프로필에서 다른 실행의 쓰기 차단
        private bool primaryUnreadable; // 복구용 사본을 그대로 보호할 상태
        private Save state = Empty(); // 저장된 확정 상태와 메모리 시험 기본값
        public string Error { get; private set; } // 결과와 타이틀에 표시할 저장 오류
        public int SharedCrystals => state.crystals; // 프로필의 공통 재료
        public int Gold => state.gold; // 공방과 장비 상점에 쓰는 실제 골드
        public string PendingId => state.pendingId; // 아직 보상 지급이 없는 출격
        internal FlightStoryProgressData StoryProgress => FlightStoryProgressRules.Copy(state.storyProgress); // 호출자가 영구 권한을 바꾸지 못하는 사본

        public FlightProgressStore(string filePath) // 보존할 파일 또는 격리 메모리 모드
        {
            path = filePath; // 실제 계정 진행 저장 위치
            if (path == null) // 사용자 저장을 사용하지 않는 Unity 배치 시험
            {
                return; // 초기 자료를 메모리에서만 검증
            }

            try // 다른 실행의 프로필 접근 확인
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)); // 저장 폴더 확인
                ownership = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); // 적용 중 다른 실행의 복구 및 지급 방지
                if (File.Exists(path) || File.Exists(path + ".bak")) // 기존 저장 또는 복구 사본
                {
                    Save original = Read(path); // 마지막으로 확정된 정산
                    Save loaded = original ?? Read(path + ".bak"); // 기존 원본이 손상된 경우 이전 확정본
                    if (loaded == null) // 두 파일에서 유효 기록을 읽을 수 없음
                    {
                        Error = "영구 저장 파일을 읽을 수 없습니다."; // 손상된 원본 보존 안내
                        Dispose(); // 사용자 파일 덮어쓰기 차단
                        return; // 임의 신규 프로필 생성 방지
                    }
                    state = loaded; // 정상 확인한 누적 기록
                    primaryUnreadable = original == null; // 다음 저장에서 좋은 백업 보존
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) // 배타 잠금 또는 파일 접근 실패
            {
                Error = "영구 저장에 접근할 수 없습니다."; // 실제 저장 실패 표시
                Dispose(); // 일부만 획득한 접근 해제
            }
        }

        internal bool HasClearedStory => state.clearedStory; // 실제 확정한 본편 완료의 지속 조건
        internal int ChapterStep => state.chapterStep; // 저장된 제1장 완료 임무 수
        internal bool CanStartChapter(int mission) => state.clearedStory && mission >= 1 && mission <= 2 && mission <= state.chapterStep + 1; // 순차 해금과 기존 임무 재도전

        internal bool CompleteChapter(int mission) // 제1장 진행 기록의 원자 저장
        {
            if (!CanStartChapter(mission)) // 선행 임무 미완료 또는 범위 밖 요청
            {
                return false; // 현재 기록 유지
            }
            if (mission <= state.chapterStep) // 이미 완료한 같은 임무
            {
                return true; // 기록 재저장 없이 성공 확인
            }
            Save next = Copy(); // 사용자 재화와 기존 기록까지 포함한 사본
            next.chapterStep = mission; // 순서대로 다음 단계 기록
            return Write(next); // 정산 파일의 기존 교체 경로
        }

        internal bool HasAnyFirstTask => Array.Exists(state.pilots, value => value.completedFirstTask); // 이미 영구 기록된 한 명 이상의 첫 과제
        internal bool HasLocalAchievement(FlightLocalAchievement achievement) // 저장된 근거가 있는 업적만 조회
        {
            switch (achievement) // 이미 유지하던 상태와 새 입증 자료 조회
            {
                case FlightLocalAchievement.AriaTask: return HasCompletedFirstTask(FlightBroomPilot.Aria); // 기존 원자 정산의 아리아 증표 기록
                case FlightLocalAchievement.RianTask: return HasCompletedFirstTask(FlightBroomPilot.Rian); // 기존 원자 정산의 리안 증표 기록
                case FlightLocalAchievement.FirstSortie: return !string.IsNullOrEmpty(state.pendingId) || !string.IsNullOrEmpty(state.recent?.RunId) || Array.Exists(state.pilots, pilot => pilot.mastery > 0); // 참여 확정이나 저장된 실제 본편 숙련도
                case FlightLocalAchievement.FirstMidBoss: return Array.Exists(state.pilots, pilot => pilot.researchAdvanced); // 실제 중간 보스 연구 과제로 입증
                case FlightLocalAchievement.FirstStoryClear: return HasClearedStory; // 실제 첫 스토리 스테이지 완료 이력
                case FlightLocalAchievement.BothPilotClears: return ClearedFirstStory(FlightBroomPilot.Aria) && ClearedFirstStory(FlightBroomPilot.Rian); // 두 조종사의 독립 완료 근거
                case FlightLocalAchievement.FirstGrowth: return Array.Exists(FlightGrowthNodes.All, node => HasUnlock(node.Id)); // 이미 해금된 실제 영구 성장 선택지
                default: return (state.localTrials & achievement) != 0; // 새 판정 증거를 저장한 후보의 달성 여부
            }
        }

        private bool ClearedFirstStory(FlightBroomPilot pilot) // 기존 프로필을 읽을 때 확인 가능한 첫 스테이지 기록
        {
            PilotProgress record = state.pilots[(int)pilot]; // 해당 조종사의 독립 진행 자료
            return record.clearedFirstStory || record.researchSpecial; // 실제 완료 또는 이전 본편 최종 보스 클리어
        }

        public int GetMastery(FlightBroomPilot pilot) => state.pilots[(int)pilot].mastery; // 현재 캐릭터 누적 숙련도
        public int GetMarks(FlightBroomPilot pilot) => state.pilots[(int)pilot].marks; // 현재 캐릭터 전용 재료
        public bool HasUnlock(string id) => Array.IndexOf(state.unlocks, id) >= 0; // 실제로 저장된 영구 선택지
        internal bool GetCommonFan(FlightBroomPilot pilot) => state.pilots[(int)pilot].commonFan; // 캐릭터별 현재 공용 스킬
        internal bool OwnsBroomPart(string id) // 상점에서 산 실제 개별 보유
        {
            BroomProgress item = FindBroom(state, id); // 기존 상점의 개별 사본
            return item != null && item.purchased && !item.removed; // 분해하지 않은 실제 보유만 인정
        }
        internal int BroomUpgrade(string id, int initial) => FindBroom(state, id)?.upgrade ?? initial; // 시작 부품과 강화한 부품의 실제 단계

        internal FlightBroomReward[] RewardBrooms() // 정산으로 획득한 공용 인벤토리
        {
            var result = new List<FlightBroomReward>(); // 기존 상점·시작 부품과 구분할 신규 보유
            foreach (BroomProgress item in state.brooms) // 하나의 영구 파일에 있는 개별 부품
            {
                if (item.purchased && !string.IsNullOrEmpty(item.definitionId)) // 실제 세트 부품 지급 기록
                {
                    result.Add(new FlightBroomReward { Id = item.id, DefinitionId = item.definitionId, Name = item.name, Grade = item.grade, Source = item.source }); // 종류와 희귀도를 유지한 독립 사본
                }
            }
            return result.ToArray(); // 장착 화면이 안전하게 읽을 보유 목록
        }

        internal static (int Crystals, int Gold) BroomCraftPrice(int grade) // 실제 등급별 기획 제작 비용
        {
            return grade >= 1 && grade <= CraftPrices.Length ? CraftPrices[grade - 1] : (0, 0); // 유효하지 않은 등급은 비용 없음
        }

        internal bool HasBroomRecipe(string definitionId, int grade) // 보유 사본과 독립된 종류별 해금
        {
            if (string.IsNullOrEmpty(definitionId) || grade < 1 || grade > 5) // 잘못된 종류 또는 등급
            {
                return false; // 임의 제작법 금지
            }
            return Array.Exists(state.broomRecipes, value => value.id == definitionId && value.grade >= grade) // 영구 저장한 최고 해금 등급
                || Array.Exists(state.brooms, value => value.purchased && value.definitionId == definitionId && value.grade >= grade); // 이전 버전에서 이미 획득한 사본 호환
        }

        private static void UnlockBroomRecipe(Save profile, string definitionId, int grade) // 지급과 제작법을 하나의 저장에 기록
        {
            BroomRecipe recipe = Array.Find(profile.broomRecipes, value => value.id == definitionId); // 같은 종류의 기존 영구 이력
            if (recipe == null) // 처음 획득한 종류
            {
                recipe = new BroomRecipe { id = definitionId }; // 새로운 종류의 제작 이력
                Array.Resize(ref profile.broomRecipes, profile.broomRecipes.Length + 1); // 새 이력 한 칸 확장
                profile.broomRecipes[profile.broomRecipes.Length - 1] = recipe; // 확정할 종류 등록
            }
            recipe.grade = Math.Max(recipe.grade, grade); // 이미 해금된 상위 등급 보존
        }

        internal string CraftBroom(FlightBroomCatalog catalog, string definitionId, int grade) // 종류와 등급을 고르는 확정 제작
        {
            FlightBroomPart definition = catalog != null ? catalog.Find(definitionId) : null; // 실제 카탈로그의 해당 부품
            (int crystals, int gold) = BroomCraftPrice(grade); // 기획서의 등급별 제작비
            bool legacyRecipe = definition != null && definition.grade >= grade && (definition.ownedCopies > 0 || (definition.stocked && OwnsBroomPart(definition.id + ":1"))); // 이전 기본 보유와 기존 상점 구매의 해금
            if (definition == null || definition.starter || (string.IsNullOrEmpty(definition.setId) && !definition.stocked) || (!legacyRecipe && !HasBroomRecipe(definitionId, grade)) || crystals <= 0 || state.crystals < crystals || state.gold < gold) // 종류·해금·공용 재화 검증
            {
                return null; // 비용과 인벤토리의 부분 변경 금지
            }
            Save next = Copy(); // 기존 파일과 재화를 보존하는 새 스냅샷
            string id = "craft." + Guid.NewGuid().ToString("N"); // 같은 종류도 구분할 고유 사본 ID
            BroomProgress item = EnsureBroom(next, id); // 확정 제작할 개별 부품
            item.purchased = true; // 실제 장착 가능한 영구 소유
            item.definitionId = definitionId; // 선택한 카탈로그 종류
            item.grade = grade; // 선택한 해금 등급
            item.name = definition.displayName; // 실제 부품 이름
            item.source = "Craft"; // 확정 제작의 획득 출처
            UnlockBroomRecipe(next, definitionId, grade); // 이전 버전 사본의 제작법도 영구 보존
            next.crystals -= crystals; // 기획된 결정 비용 차감
            next.gold -= gold; // 기획된 골드 비용 차감
            return Write(next) ? id : null; // 비용과 신규 사본을 같은 파일에 확정
        }

        internal bool SetBroomLock(string id, bool locked) // 개별 보유 사본의 분해 잠금
        {
            BroomProgress item = FindBroom(state, id); // 현재 저장의 실제 부품
            if (item == null || !item.purchased || string.IsNullOrEmpty(item.definitionId)) // 세트 사본이 아닌 부품
            {
                return false; // 알 수 없는 ID의 임의 보유 생성 금지
            }
            Save next = Copy(); // 기존 잠금 상태를 보존하는 새 저장
            FindBroom(next, id).locked = locked; // 요청한 사본만 잠금 변경
            return Write(next); // 실제 잠금의 영구 확정
        }

        internal bool IsBroomLocked(string id) => FindBroom(state, id)?.locked == true; // 선택 사본의 현재 잠금 상태
        internal bool IsBroomRemoved(string id) => FindBroom(state, id)?.removed == true; // 이전 버전의 분해한 개별 사본

        internal bool SetLegacyBroomLock(string id, bool locked) // 장비에서 검증한 기존 사본의 잠금
        {
            if (string.IsNullOrEmpty(id) || IsBroomRemoved(id)) // 없는 ID 또는 이미 분해한 사본
            {
                return false; // 사라진 개체의 임의 잠금 금지
            }
            Save next = Copy(); // 기존 강화와 보유 상태를 보존할 스냅샷
            EnsureBroom(next, id).locked = locked; // 기존 개별 ID의 잠금만 변경
            return Write(next); // 강화와 함께 같은 파일에 기록
        }

        internal bool DismantleLegacyBroom(string id, FlightBroomPart definition, int grade, bool equipped) // 이전 버전의 세트 사본 분해
        {
            bool legacyOwned = definition != null && (definition.ownedCopies > 0 || (definition.stocked && id == definition.id + ":1" && OwnsBroomPart(id))); // 실제 기존 지급 또는 구매 사본
            if (equipped || definition == null || definition.starter || (string.IsNullOrEmpty(definition.setId) && !definition.stocked) || !legacyOwned || IsBroomRemoved(id) || IsBroomLocked(id)) // 장착·시작·미보유·잠금 보호
            {
                return false; // 기존 보유와 재화 변경 없음
            }
            (int crystals, int gold) = BroomCraftPrice(grade); // 보유 등급의 기준 제작비
            if (crystals <= 0) // 잘못된 희귀도
            {
                return false; // 임의 재화 지급 금지
            }
            Save next = Copy(); // 삭제 표시와 반환을 함께 기록할 스냅샷
            EnsureBroom(next, id).removed = true; // 원래 ID의 재생성만 영구 차단
            UnlockBroomRecipe(next, definition.id, grade); // 마지막 사본 분해 후에도 제작법 유지
            next.crystals += crystals / 2; // 결정 제작비의 절반 내림
            next.gold += gold / 2; // 골드 제작비의 절반 내림
            return Write(next); // 분해 표시와 반환을 원자적으로 저장
        }

        internal bool DismantleBroom(string id, bool equipped) // 장착되지 않은 개별 세트 사본 분해
        {
            BroomProgress item = FindBroom(state, id); // 실제 소유한 개별 사본
            if (equipped || item == null || !item.purchased || item.locked || string.IsNullOrEmpty(item.definitionId)) // 장착·잠금·시작 부품 보호
            {
                return false; // 보유와 재화 변경 없음
            }
            (int crystals, int gold) = BroomCraftPrice(item.grade); // 획득 경로와 무관한 기준 제작비
            if (crystals <= 0) // 손상되거나 존재하지 않는 등급
            {
                return false; // 임의 보상 금지
            }
            Save next = Copy(); // 사본 제거와 반환을 함께 기록할 스냅샷
            UnlockBroomRecipe(next, item.definitionId, item.grade); // 마지막 사본의 분해 후에도 제작법 보존
            next.brooms = Array.FindAll(next.brooms, value => value.id != id); // 분해한 정확한 개별 사본만 제거
            next.crystals += crystals / 2; // 결정 기준 비용의 절반 내림
            next.gold += gold / 2; // 골드 기준 비용의 절반 내림
            return Write(next); // 사본 제거와 두 재화 반환의 원자 저장
        }
        internal bool HasCompletedFirstTask(FlightBroomPilot pilot) => state.pilots[(int)pilot].completedFirstTask; // 각 조종사 최초 과제 정산

        internal bool HasResearchTask(FlightBroomPilot pilot, int tier) // 조종사별 정상 정산 연구 과제
        {
            if (!ValidPilot(pilot)) // 등록되지 않은 조종사
            {
                return false; // 다른 캐릭터의 기록 조회 차단
            }
            PilotProgress progress = state.pilots[(int)pilot]; // 같은 조종사의 누적 과제
            return tier switch // 연구 단계별 개별 과제
            {
                1 => progress.researchNormal, // 한 출격의 일반 적 열 마리
                2 => progress.researchAdvanced, // 중간 보스 한 번 격파
                3 => progress.researchSpecial, // 최종 보스 한 번 클리어
                _ => false // 존재하지 않는 연구 단계
            };
        }

        internal int ResearchTier() // 조건을 만족한 전체 계정의 공용 연구 자격
        {
            bool normal = Array.Exists(state.pilots, value => value.mastery >= 20 && value.researchNormal); // 같은 조종사의 일반 숙련도와 과제
            bool advanced = Array.Exists(state.pilots, value => value.mastery >= 60 && value.researchAdvanced); // 같은 조종사의 심화 숙련도와 과제
            bool special = Array.Exists(state.pilots, value => value.mastery >= 120 && value.researchSpecial); // 같은 조종사의 특수 숙련도와 과제
            return !normal ? 0 : !advanced ? 1 : !special ? 2 : 3; // 이전 단계의 공용 자격을 먼저 충족
        }

        internal bool IsResearchUnlocked(CraftedSpellGroup group, string id) // 계정 공용 제작 요소의 해금 상태
        {
            FlightCraftedResearchNode node = FlightCraftedResearchCatalog.Find(group, id); // 해당 분류의 실제 연구 항목
            return IsUnlockedNode(state, node); // 기본 지급과 선행 연동을 포함한 상태
        }

        internal bool IsRecipeResearchUnlocked(CraftedSpellRecipe recipe) // 저장 조합의 모든 구성 요소 해금 여부
        {
            return recipe != null // 빈 슬롯에는 연구 자격 없음
                && IsResearchUnlocked(CraftedSpellGroup.Element, recipe.Element) // 속성의 초기 지급 또는 해금
                && IsResearchUnlocked(CraftedSpellGroup.Shape, recipe.Shape) // 탄환 형태의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.Formation, recipe.Formation) // 배열의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.Trajectory, recipe.Trajectory) // 이동 궤적의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.FireMode, recipe.FireMode) // 발사 방식의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.Origin, recipe.Origin) // 생성 위치의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.Aim, recipe.Aim) // 조준 방식의 무료 연동 포함
                && IsResearchUnlocked(CraftedSpellGroup.Trigger, recipe.Trigger) // 발동 조건의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.Effect, recipe.FirstEffect) // 첫 효과의 공용 해금
                && IsResearchUnlocked(CraftedSpellGroup.Effect, recipe.SecondEffect); // 둘째 효과와 효과 없음
        }

        private static bool IsUnlockedNode(Save profile, FlightCraftedResearchNode node) // 저장 스냅샷의 실제 연구 해금
        {
            if (node == null) // 존재하지 않는 연구 요소
            {
                return false; // 알 수 없는 선택지는 해금하지 않음
            }
            if (node.Tier == 0) // 시작 지급과 효과 없음
            {
                return true; // 계정 생성 직후 무료 선택
            }
            if (node.Linked) // 개별 구매가 없는 무료 연동 요소
            {
                foreach (string parent in node.Parents) // 연동에 필요한 모든 선행 연구
                {
                    if (!IsUnlockedNode(profile, FlightCraftedResearchCatalog.FindKey(parent))) // 아직 닫힌 실제 선행 요소
                    {
                        return false; // 선행 연구가 열리기 전까지 잠금
                    }
                }
                return true; // 선행 연구와 함께 자동 해금
            }
            return Array.IndexOf(profile.unlocks, "research." + node.Key) >= 0; // 분류까지 포함한 계정 공용 영구 ID
        }

        internal bool BuyResearch(CraftedSpellGroup group, string id) // 동일 자격과 선행 연구를 통과한 영구 해금
        {
            FlightCraftedResearchNode node = FlightCraftedResearchCatalog.Find(group, id); // 실제 연구 표의 해당 구성
            if (!CanAcquireResearch(node)) // 연구 자격과 실제 선행 요소 확인
            {
                return false; // 비용이나 저장을 변경하지 않음
            }
            int crystals = node.Tier == 1 ? 3 : node.Tier == 2 ? 6 : 12; // 일반·심화·특수 연구의 결정 비용
            int gold = node.Tier == 1 ? 300 : node.Tier == 2 ? 600 : 1200; // 일반·심화·특수 연구의 골드 비용
            if (state.crystals < crystals || state.gold < gold) // 두 공용 재화의 실제 보유량
            {
                return false; // 재화 부족 시 영구 해금 금지
            }
            Save next = Copy(); // 실패해도 이전 파일을 보존할 새 상태
            next.crystals -= crystals; // 성공할 연구의 결정 비용
            next.gold -= gold; // 성공할 연구의 골드 비용
            UnlockResearch(next, node); // 분류별 공용 영구 해금과 소진 보상 처리
            return Write(next); // 비용과 해금을 하나의 원자 저장으로 확정
        }

        internal bool BuyResearchShop(CraftedSpellGroup group, string id) // 고정 상점의 일반·심화 요소 구매
        {
            FlightCraftedResearchNode node = FlightCraftedResearchCatalog.Find(group, id); // 실제 연구 표의 동일 구성
            if (!CanAcquireResearch(node) || node.Tier > 2) // 자격·선행·중복과 특수 판매 제외
            {
                return false; // 구매할 수 없는 요소의 재화 보존
            }
            int gold = node.Tier == 1 ? 900 : 1800; // 일반·심화 고정 상점 가격
            if (state.gold < gold) // 현재 계정의 실제 보유 골드
            {
                return false; // 부족할 때 해금과 비용 변경 금지
            }
            Save next = Copy(); // 실패 시 기존 프로필 보호
            next.gold -= gold; // 해당 상점 경로의 골드만 차감
            UnlockResearch(next, node); // 연구와 공유하는 동일 해금 ID
            return Write(next); // 골드와 해금을 한 파일에 확정
        }

        internal string[] PendingResearchRewards(int tier) // 해당 단계의 미수령 무료 보상 건
        {
            var pending = new List<string>(); // 실제로 남아 있는 보상 ID
            foreach (ResearchReward reward in state.researchRewards) // 이 계정에 확정된 보상 기록
            {
                if (reward.tier == tier && !reward.claimed) // 같은 단계의 아직 수령하지 않은 보상
                {
                    pending.Add(reward.id); // 기존 보상 건을 그대로 유지
                }
            }
            return pending.ToArray(); // 선택 화면에서 사용할 보류 ID
        }

        internal bool ClaimResearchReward(string rewardId, CraftedSpellGroup group, string id) // 보류된 보상으로 구성 요소 하나 무료 해금
        {
            ResearchReward reward = Array.Find(state.researchRewards, value => value.id == rewardId); // 실제 존재하는 원래 보상 건
            FlightCraftedResearchNode node = FlightCraftedResearchCatalog.Find(group, id); // 선택한 실제 제작 요소
            if (reward == null || reward.claimed || !CanAcquireResearch(node) || reward.tier != node.Tier) // 남은 보상과 같은 단계의 적격 요소
            {
                return false; // 미적격·중복 선택의 보상과 재화 보존
            }
            Save next = Copy(); // 같은 저장에서 선택과 수령을 확정
            ResearchReward chosen = Array.Find(next.researchRewards, value => value.id == rewardId); // 복사본의 같은 보상 건
            chosen.claimed = true; // 이 보상은 더 이상 재사용 금지
            UnlockResearch(next, node); // 다른 경로와 같은 무료 영구 해금 ID
            return Write(next); // 보상 소비와 해금을 함께 저장
        }

        private bool CanAcquireResearch(FlightCraftedResearchNode node) // 연구·상점·무료 선택의 공통 자격
        {
            if (node == null || node.Tier < 1 || node.Tier > 3 || node.Linked || IsUnlockedNode(state, node) || ResearchTier() < node.Tier) // 실제 연구 대상과 계정 자격
            {
                return false; // 기본·연동·중복·자격 부족 거절
            }
            foreach (string parent in node.Parents) // 같은 단계와 다른 분류의 모든 선행 연구
            {
                if (!IsUnlockedNode(state, FlightCraftedResearchCatalog.FindKey(parent))) // 아직 잠긴 실제 선행 요소
                {
                    return false; // 하나라도 부족하면 선택 불가
                }
            }
            return true; // 모든 경로에서 같은 적격 요소
        }

        internal bool CanSelectResearch(CraftedSpellGroup group, string id) // 화면에서 표시할 연구·보상 공통 적격 여부
        {
            return CanAcquireResearch(FlightCraftedResearchCatalog.Find(group, id)); // 실제 구매·선택과 같은 자격 검사
        }

        private static void UnlockResearch(Save profile, FlightCraftedResearchNode node) // 새 해금과 해당 단계의 보류 보상 정리
        {
            Array.Resize(ref profile.unlocks, profile.unlocks.Length + 1); // 기존 공용 해금 보존
            profile.unlocks[profile.unlocks.Length - 1] = "research." + node.Key; // 모든 획득 경로가 공유하는 ID
            CloseExhaustedRewards(profile, node.Tier); // 해당 단계에 남은 요소가 없으면 보류 건 종료
        }

        private static void CloseExhaustedRewards(Save profile, int tier) // 단계의 모든 요소 획득 이후 보류 건 종료
        {
            foreach (FlightCraftedResearchNode node in FlightCraftedResearchCatalog.All) // 해당 단계의 독립 연구 요소
            {
                if (node.Tier == tier && !node.Linked && !IsUnlockedNode(profile, node)) // 아직 획득하지 않은 실제 선택지
                {
                    return; // 당장 적격 후보가 없어도 보상 계속 보류
                }
            }
            foreach (ResearchReward reward in profile.researchRewards) // 해당 단계의 기존 미수령 보상
            {
                if (reward.tier == tier) // 소진된 단계에 해당하는 보상 건
                {
                    reward.claimed = true; // 다른 단계는 유지하고 이 단계만 종료
                }
            }
        }

        private static void QueueResearchReward(Save profile, string id, int tier) // 출격당 또는 스테이지 최초 보상 건 등록
        {
            if (string.IsNullOrEmpty(id) || Array.Exists(profile.researchRewards, value => value.id == id)) // 이미 기록했거나 잘못된 보상 건
            {
                return; // 같은 조건의 중복 발급 금지
            }
            Array.Resize(ref profile.researchRewards, profile.researchRewards.Length + 1); // 기존 보류와 수령 이력 보존
            profile.researchRewards[profile.researchRewards.Length - 1] = new ResearchReward { id = id, tier = tier }; // 원래 보상의 지속 식별자
            CloseExhaustedRewards(profile, tier); // 이미 모든 요소를 가진 단계만 즉시 종료
        }

        internal bool BuyGrowthNode(string id, FlightBroomPilot pilot) // 공통 결정과 해당 조종사의 증표로 후속 카드 자격 구매
        {
            if (!FlightGrowthNodes.BelongsTo(id, pilot) || HasUnlock(id) || state.crystals < FlightGrowthNodes.CrystalCost || GetMarks(pilot) < FlightGrowthNodes.MarkCost) // 실제 기획과 보유 재료 검증
            {
                return false; // 같은 노드 재구매·다른 캐릭터·부족 재화 제외
            }
            Save next = Copy(); // 비용과 해금을 함께 기록할 새 상태
            next.crystals -= FlightGrowthNodes.CrystalCost; // 공통 결정 18
            next.pilots[(int)pilot].marks -= FlightGrowthNodes.MarkCost; // 해당 조종사 증표 1
            Array.Resize(ref next.unlocks, next.unlocks.Length + 1); // 기존 해금 목록에 공간 추가
            next.unlocks[next.unlocks.Length - 1] = id; // 캐릭터가 앞으로 얻을 실제 선택 자격
            return Write(next); // 두 비용과 권한을 동시에 저장
        }

        internal static int ShopPrice(int grade) => grade >= 1 && grade <= ShopPrices.Length ? ShopPrices[grade - 1] : 0; // 세 판매 등급의 가격

        internal static (int Crystals, int Gold) ForgePrice(int currentLevel) // 다음 목표 단계의 실제 비용
        {
            return currentLevel >= 0 && currentLevel < ForgePrices.Length ? ForgePrices[currentLevel] : default; // +5 이후의 요청 금지
        }

        internal bool SetCommonFan(FlightBroomPilot pilot, bool fan) // 보호막과 산탄의 영구 교체
        {
            if (GetCommonFan(pilot) == fan) // 이미 현재 선택을 장착함
            {
                return true; // 같은 조작의 중복 저장 제외
            }
            Save next = Copy(); // 기존 프로필과 재화 상태 보존
            next.pilots[(int)pilot].commonFan = fan; // 선택한 조종사에만 반영
            return Write(next); // 저장 성공과 실제 적용을 함께 전달
        }

        internal bool BuyBroomPart(string id, int grade) // 마을 상점의 개인 보유 및 골드 확정
        {
            int price = ShopPrice(grade); // 현재 상점의 기획 가격
            if (price <= 0 || state.gold < price || string.IsNullOrEmpty(id) || OwnsBroomPart(id)) // 미지원 부품·재화 부족·중복 구매 금지
            {
                return false; // 재화 또는 기존 부품 상태 유지
            }
            Save next = Copy(); // 구매 전의 기존 자산 보호
            BroomProgress item = EnsureBroom(next, id); // 같은 종류에서도 실제 개별 보유 식별
            if (item.removed) // 분해한 뒤 같은 상점에서 다시 구매
            {
                item.upgrade = 0; // 새 사본의 무강화 상태
                item.locked = false; // 새 사본의 잠금 초기화
            }
            item.purchased = true; // 공용 인벤토리에서 조회할 소유권
            item.removed = false; // 정상 재구입 시 분해 기록 해제
            if (id.EndsWith(":1", StringComparison.Ordinal)) // 기존 상점의 실제 종류별 고정 사본
            {
                UnlockBroomRecipe(next, id.Substring(0, id.Length - 2), grade); // 획득한 등급과 하위 제작법 영구 해금
            }
            next.gold -= price; // 골드와 보유 권한을 한 파일로 저장
            return Write(next); // 실제 기록을 마친 지급
        }

        internal bool UpgradeBroomPart(string id, int currentLevel) // 개별 장착 부품 강화 비용과 단계 확정
        {
            var cost = ForgePrice(currentLevel); // 상한까지의 결정과 골드
            if (string.IsNullOrEmpty(id) || cost.Gold <= 0 || BroomUpgrade(id, currentLevel) != currentLevel || state.crystals < cost.Crystals || state.gold < cost.Gold) // 최신 부품의 부족 재화와 오래된 입력 차단
            {
                return false; // 기존 부품과 재화 보존
            }
            Save next = Copy(); // 두 종류 비용과 능력치가 같은 파일에 반영
            EnsureBroom(next, id).upgrade = currentLevel + 1; // 유효한 현재 부품의 다음 단계
            next.crystals -= cost.Crystals; // 결정 소모
            next.gold -= cost.Gold; // 골드 소모
            return Write(next); // 비용과 강화 단계의 실제 저장
        }

        private static BroomProgress FindBroom(Save profile, string id) => Array.Find(profile.brooms, value => value.id == id); // 저장된 동일 개별 ID

        private static BroomProgress EnsureBroom(Save profile, string id) // 처음 구매하거나 강화하는 개별 부품
        {
            BroomProgress part = FindBroom(profile, id); // 기존 부품의 현재 업그레이드 확인
            if (part == null) // 이전 저장에 변경 내역이 없었던 부품
            {
                part = new BroomProgress { id = id }; // 개별 부품의 영구 저장 항목
                Array.Resize(ref profile.brooms, profile.brooms.Length + 1); // 기존 내역이 보존되는 배열 확장
                profile.brooms[profile.brooms.Length - 1] = part; // 새로운 변경 내역 등록
            }
            return part; // 구입 또는 강화의 공용 값
        }

        public string Begin(FlightBroomPilot pilot) // 첫 전투 진입을 파일에 먼저 확정
        {
            if (!string.IsNullOrEmpty(state.pendingId) || !ValidPilot(pilot)) // 다른 출격의 참여와 데이터 범위 보호
            {
                return null; // 첫 출격 정산 전에 기존 ID 보존
            }
            Save next = Copy(); // 기존 영구 재화의 임시 복사본
            next.pendingId = Guid.NewGuid().ToString("N"); // 같은 캐릭터도 출격마다 별도 ID
            next.pendingPilot = pilot; // 시작 후 바뀌지 않는 보상 대상
            next.pendingStoryStageId = null; // 기존 출격 경로에는 스토리 정산 권한 없음
            return Write(next) ? next.pendingId : null; // 디스크 저장 성공 후 참여로 인정
        }

        internal string BeginStory(string preparedRunId, FlightBroomPilot pilot, string stageId) // 구간 ID 처리
        {
            if (!Guid.TryParseExact(preparedRunId, "N", out Guid parsed) || parsed == Guid.Empty // 새 출격의 고유 ID 검증
                || !ValidPilot(pilot) || !FlightStoryProgressRules.IsCombatStage(stageId)) // 조종사와 실제 전투 구간 검증
            {
                return null; // 미참여 상태 보존
            }
            if (!string.IsNullOrEmpty(state.pendingId)) // 대기 ID 조건 확인
            {
                return state.pendingId == preparedRunId && state.pendingPilot == pilot && state.pendingStoryStageId == stageId // 대기 구간 ID 결과 반환
                    ? preparedRunId : null; // 시도 ID 처리
            }
            if (FindStoryReceipt(state, preparedRunId) != null || state.recent?.RunId == preparedRunId) // 이미 정산된 출격 ID 확인
            {
                return null; // 확정된 ID의 재사용 차단
            }
            Save next = Copy(); // 다음 값 구성
            next.pendingId = preparedRunId; // 대기 ID 값 갱신
            next.pendingPilot = pilot; // 대기 조종사 값 갱신
            next.pendingStoryStageId = stageId; // 대기 구간 ID 값 갱신
            return Write(next) ? preparedRunId : null; // 시도 ID 결과 반환
        }

        internal bool SaveStoryCheckpoint(FlightStoryCheckpoint patch) // 저장 체크포인트 처리
        {
            if (!FlightStoryProgressRules.TryCheckpoint(state.storyProgress, patch, !string.IsNullOrEmpty(state.pendingId), out FlightStoryProgressData progress)) // 진행 데이터 조건 확인
            {
                Error = "안전한 스토리 저장 경계를 확인할 수 없습니다."; // 스토리 정산 값 갱신
                return false; // 현재 조건 불충족
            }
            Save next = Copy(); // 다음 값 구성
            next.storyProgress = progress; // 진행 값 갱신
            return Write(next); // 다음 결과 반환
        }

        internal FlightProgressReceipt CompleteStory(string runId, bool cleared, bool taskEligible, int normalKills, int eliteKills, // 시도 ID 처리
            bool midBoss, bool finalBoss, FlightBroomCatalog catalog, FlightStoryCheckpoint patch) // 변경안 처리
        {
            FlightProgressReceipt settled = FindStoryReceipt(state, runId); // 시도 ID 값 구성
            if (settled != null) // 이전 정산의 재조회
            {
                return CopyReceipt(settled); // 원본 보상을 보호하는 영수증 사본
            }
            if (state.pendingId != runId || string.IsNullOrEmpty(state.pendingStoryStageId)) // 현재 참여와 스토리 구간 확인
            {
                return null; // 관계없는 출격 정산 차단
            }
            if (catalog == null) // 카탈로그 조건 확인
            {
                Error = "부품 보상 데이터를 확인할 수 없습니다."; // 스토리 정산 값 갱신
                return null; // 사용 가능한 결과 없음
            }
            return Settle(runId, cleared, false, taskEligible, true, normalKills, midBoss, true, eliteKills, // 시도 ID 결과 반환
                state.pendingStoryStageId, catalog, finalBoss, storyContext: true, storyPatch: patch); // 동일 파일에 확정할 서사 변경안
        }

        public FlightProgressReceipt Complete(string id, bool cleared) // 정상 클리어·실패·포기·다시하기 정산
        {
            return CompleteWithTask(id, cleared, false); // 일반 참여만 확정
        }

        internal FlightProgressReceipt CompleteWithTask(string id, bool cleared, bool taskEligible) // 실제 전투 결과까지 인정한 첫 과제
        {
            return Settle(id, cleared, false, taskEligible, false, 0, false, false, 0, null); // 기존 과제와 출격을 원자적으로 기록
        }

        internal FlightProgressReceipt CompleteWithResearch(string id, bool cleared, bool taskEligible, int normalKills, bool midBoss) // 실제 정상 출격의 연구 과제 정산
        {
            return Settle(id, cleared, false, taskEligible, true, normalKills, midBoss, false, 0, null); // 기존 과제 정산 경로 유지
        }

        internal FlightProgressReceipt CompleteWithResearchRewards(string id, bool cleared, bool taskEligible, int normalKills, int eliteKills, bool midBoss, string stageId) // 지정 처치 보상까지 포함한 정상 정산
        {
            return Settle(id, cleared, false, taskEligible, true, normalKills, midBoss, true, eliteKills, stageId); // 연구 과제와 보상 건을 같은 저장에 확정
        }

        internal FlightProgressReceipt CompleteWithBroomRewards(string id, bool cleared, bool taskEligible, int normalKills, int eliteKills, bool midBoss, bool finalBoss, bool high, FlightBroomCatalog catalog, string stageId) // 실제 지정 처치와 개별 부품의 정상 정산
        {
            return CompleteWithLocalAchievements(id, cleared, taskEligible, normalKills, eliteKills, midBoss, finalBoss, high, catalog, stageId, default); // 이전 호출의 판정과 보상 계약 유지
        }

        internal FlightProgressReceipt CompleteWithLocalAchievements(string id, bool cleared, bool taskEligible, int normalKills, int eliteKills, bool midBoss, bool finalBoss, bool high, FlightBroomCatalog catalog, string stageId, FlightSortieAchievementEvidence evidence) // 실제 본편 전투의 업적 증거를 포함한 원자 정산
        {
            if (catalog == null) // 보상 후보가 없는 손상된 출격
            {
                Error = "부품 보상 데이터를 확인할 수 없습니다."; // 저장 전 오류 안내
                return null; // 보상 없는 부분 정산 방지
            }
            return Settle(id, cleared, false, taskEligible, true, normalKills, midBoss, true, eliteKills, stageId, catalog, finalBoss, high, evidence); // 기존 연구·부품과 업적을 하나의 저장으로 확정
        }

        public FlightProgressReceipt Recover() // 다음 실행에서만 중단 출격의 참여 보상 지급
        {
            bool story = !string.IsNullOrEmpty(state.pendingStoryStageId); // 대기 구간 ID 값 구성
            return Settle(state.pendingId, false, true, false, false, 0, false, false, 0, state.pendingStoryStageId, // 대기 구간 ID 결과 반환
                storyContext: story); // 중단 출격은 기본 참여분과 기존 숙련 경계만 지급
        }

        private FlightProgressReceipt Settle(string id, bool cleared, bool recovered, bool taskEligible, bool researchRecorded, int normalKills, bool midBoss, bool rewardsRecorded, int eliteKills, string stageId, FlightBroomCatalog catalog = null, bool finalBoss = false, bool high = false, FlightSortieAchievementEvidence evidence = default, bool storyContext = false, FlightStoryCheckpoint storyPatch = null) // 보상과 기록을 같은 저장에 추가
        {
            if (string.IsNullOrEmpty(id)) // 아직 전투 참여 전 또는 이미 복구됨
            {
                return null; // 정산할 출격 없음
            }
            if (state.recent?.RunId == id) // 같은 ID의 반복 진입
            {
                return string.IsNullOrEmpty(state.recent.SourceStageId) ? state.recent : null; // 일반 출격의 이전 확정 결과만 반환
            }
            if (state.pendingId != id) // 오래되었거나 다른 ID
            {
                return null; // 알려지지 않은 참여를 재정산하지 않음
            }
            if (storyContext != !string.IsNullOrEmpty(state.pendingStoryStageId)) // 실제로 시작한 출격 경로 확인
            {
                return null; // 다른 모드에서의 보상 정산 차단
            }
            FlightStoryProgressData storyProgress = null; // 진행 데이터 값 구성
            if (storyContext) // 스토리 정산 조건 확인
            {
                stageId = state.pendingStoryStageId; // 구간 ID 값 갱신
                if (!FlightStoryProgressRules.TrySettlement(state.storyProgress, storyPatch, stageId, cleared, recovered, out storyProgress)) // 구간 ID 조건 확인
                {
                    Error = "스토리 정산과 완료 경계를 확인할 수 없습니다."; // 스토리 정산 값 갱신
                    return null; // 사용 가능한 결과 없음
                }
            }
            Save next = Copy(); // 저장 실패에도 이전 자료 보존
            if (storyContext) // 정상 스토리 정산의 서사 변화
            {
                next.storyProgress = storyProgress; // 보상과 동일한 저장 단위의 진행 상태
            }
            bool finalClear = storyContext ? FlightStoryProgressRules.QualifiesFinalClear(cleared, finalBoss) : cleared; // 최종 클리어 값 구성
            PilotProgress progress = next.pilots[(int)next.pendingPilot]; // 참여한 캐릭터의 실제 누적값
            int oldSteps = progress.mastery / MarkInterval; // 직전 지급까지의 숙련도 경계
            var receipt = new FlightProgressReceipt // 실제 출격당 보상
            {
                RunId = id, // 이번에 정산할 유일한 ID
                Pilot = next.pendingPilot, // 실제 전투를 시작한 조종사
                Cleared = cleared, // 최종 보스 격파 구분
                Recovered = recovered, // 재실행 후 실패 정산 표시
                Mastery = cleared ? 20 : 10, // 참여 10과 성공 시 추가 10
                Crystals = cleared ? 6 : 3, // 성공 6 또는 기본 참여 3
                Gold = cleared ? 600 : 150, // 기획서의 기본 난이도 클리어·참여 골드
                FirstTask = taskEligible && !progress.completedFirstTask, // 같은 조종사의 첫 정상 종료에서 한 번
                SourceStageId = storyContext ? stageId : null, // 원본 구간 ID 값 갱신
                Termination = storyContext ? (recovered ? "Recovered" : cleared ? "Succeeded" : "Failed") : null // 스토리 정산 값 갱신
            };
            if (catalog != null && !recovered) // 정상 출격의 실제 부품 보상표
            {
                FlightBroomReward[] parts = FlightBroomRewardTable.Draw(catalog, id, normalKills, eliteKills, midBoss, finalBoss, high); // 지정 처치에서 나온 독립 부품
                if (parts == null) // 부품 후보 또는 처치 데이터가 유효하지 않은 경우
                {
                    Error = "부품 보상 데이터를 확인할 수 없습니다."; // 원본을 보존하고 정산 실패 안내
                    return null; // 재화와 출격 기록도 부분 지급하지 않음
                }
                receipt.BroomRewards = parts; // 실제 결과에서 보여 줄 확정 내역
                foreach (FlightBroomReward reward in parts) // 지급할 각 개별 부품
                {
                    BroomProgress item = EnsureBroom(next, reward.Id); // 출격과 지급 순서의 유일한 보유 ID
                    item.purchased = true; // 인벤토리에서 사용할 실제 보유
                    item.definitionId = reward.DefinitionId; // 카탈로그의 부품 종류
                    item.grade = reward.Grade; // 추첨한 개별 희귀도
                    item.name = reward.Name; // 정산에 표시할 실제 이름
                    item.source = reward.Source; // 실제 보상 적 유형
                    item.upgrade = 0; // 새로 획득한 부품의 무강화 상태
                    UnlockBroomRecipe(next, reward.DefinitionId, reward.Grade); // 획득 등급과 하위 등급의 영구 제작법
                }
            }
            progress.mastery += receipt.Mastery; // 이번 출격의 캐릭터별 참여 숙련도
            receipt.Marks = progress.mastery / MarkInterval - oldSteps + (receipt.FirstTask ? 1 : 0); // 숙련 경계와 최초 과제 보상 별도 합산
            progress.completedFirstTask |= receipt.FirstTask; // 이후 출격에서도 같은 과제 중복 차단
            if (evidence.Tracked && !recovered) // 실제 본편 입장을 확정한 출격의 전투 기록
            {
                next.localTrials |= evidence.Flags & FlightLocalAchievements.CombatTrialFlags; // 이번에 실제 발생한 초기 시험 조건만 저장
            }
            if (cleared && stageId == FlightLocalAchievements.FirstStoryStage) // 지정된 첫 스토리 스테이지 완료
            {
                progress.clearedFirstStory = true; // 이번에 사용한 조종사의 완료 기록
                if (evidence.Tracked && !evidence.WasHit) // 보호막을 포함해 피격 없는 실제 플레이 입증
                {
                    next.localTrials |= FlightLocalAchievement.CleanStoryClear; // 재화를 지급하지 않는 로컬 상태
                }
            }
            if (researchRecorded && !recovered) // 정상 출격에서 실제로 집계한 연구 과제
            {
                progress.researchNormal |= normalKills >= 10; // 한 출격의 지정 일반 적 열 마리
                progress.researchAdvanced |= midBoss; // 실제 중간 보스 격파
                progress.researchSpecial |= finalClear; // 스토리는 FINAL 근거와 정상 성공을 함께 요구
            }
            if (rewardsRecorded && !recovered) // 정상 클리어 또는 실패의 지정 격파 보상
            {
                if (normalKills >= 30) // 한 출격의 일반 적 서른 마리
                {
                    QueueResearchReward(next, "run:" + id + ":normal", 1); // 이 출격의 일반 무료 선택권
                }
                if (eliteKills > 0) // 한 출격의 지정 정예 첫 처치
                {
                    QueueResearchReward(next, "run:" + id + ":elite", 2); // 이 출격의 심화 무료 선택권
                }
                if (!string.IsNullOrEmpty(stageId)) // 실제 스테이지 식별자가 있는 경우
                {
                    string stage = "stage:" + stageId.Length + ":" + stageId; // 다른 스테이지와 충돌하지 않는 안정 ID
                    if (midBoss) // 해당 스테이지의 실제 중간 보스 격파
                    {
                        QueueResearchReward(next, stage + ":mid", 2); // 스테이지별 최초 심화 보상
                    }
                    if (finalClear) // 해당 스테이지의 정상 최종 보스 클리어
                    {
                        QueueResearchReward(next, stage + ":final", 3); // 스테이지별 최초 특수 보상
                    }
                }
            }
            progress.marks += receipt.Marks; // 캐릭터 전용 증표 누적
            next.crystals += receipt.Crystals; // 모든 캐릭터에서 공용 재료 증가
            next.gold += receipt.Gold; // 출격 ID당 한 번만 골드 지급
            next.clearedStory |= storyContext ? next.storyProgress.OperationClear : cleared; // 기존 완료를 보존하고 스토리는 최종 작전만 인정
            next.recent = receipt; // 중복 정산 확인용 최근 영수증
            if (storyContext) // 스토리 정산 조건 확인
            {
                Array.Resize(ref next.storyReceipts, next.storyReceipts.Length + 1); // 다음 처리
                next.storyReceipts[next.storyReceipts.Length - 1] = receipt; // 영수증 값 구성
            }
            next.pendingId = null; // 기록과 보상을 한 번에 확정
            next.pendingStoryStageId = null; // 대기 구간 ID 값 갱신
            return Write(next) ? (storyContext ? CopyReceipt(receipt) : receipt) : null; // 성공한 파일 교체에만 영수증 제공
        }

        private static FlightProgressReceipt FindStoryReceipt(Save profile, string id) // 진행 영수증 처리
        {
            return string.IsNullOrEmpty(id) ? null : Array.Find(profile.storyReceipts ?? Array.Empty<FlightProgressReceipt>(), receipt => receipt?.RunId == id); // 시도 ID 결과 반환
        }

        private static FlightProgressReceipt CopyReceipt(FlightProgressReceipt receipt) // 진행 영수증 처리
        {
            return JsonUtility.FromJson<FlightProgressReceipt>(JsonUtility.ToJson(receipt)); // 진행 영수증 결과 반환
        }

        private static bool ValidStoryReceipt(FlightProgressReceipt receipt) // 진행 영수증 처리
        {
            return receipt != null && Guid.TryParseExact(receipt.RunId, "N", out Guid parsed) && parsed != Guid.Empty // 시도 ID 결과 반환
                && ValidPilot(receipt.Pilot) && FlightStoryProgressRules.IsCombatStage(receipt.SourceStageId) // 원본 구간 ID 처리
                && receipt.Mastery >= 0 && receipt.Crystals >= 0 && receipt.Gold >= 0 && receipt.Marks >= 0 // 영수증 값 구성
                && (receipt.Termination == "Succeeded" || receipt.Termination == "Failed" || receipt.Termination == "Recovered") // 영수증 값 구성
                && receipt.Cleared == (receipt.Termination == "Succeeded") && receipt.Recovered == (receipt.Termination == "Recovered"); // 영수증 값 구성
        }

        private static Save Empty() // 유효한 첫 실행 형식
        {
            var fresh = new Save { localAchievementSchema = 1 }; // 초기 프로필의 업적 자료 범위
            for (int i = 0; i < fresh.pilots.Length; i++) // 모든 등록 캐릭터 준비
            {
                fresh.pilots[i] = new PilotProgress(); // 독립 숙련도와 재료
            }
            return fresh; // 열 수 있는 초기 기록
        }

        private Save Copy() => JsonUtility.FromJson<Save>(JsonUtility.ToJson(state)); // 기존 보유값을 보존하는 쓰기용 복사

        private static bool ValidPilot(FlightBroomPilot pilot) => Enum.IsDefined(typeof(FlightBroomPilot), pilot); // 저장된 열거형의 유효 범위

        private static Save Read(string file) // 기존 저장을 검증해 실제 사용 가능한지 확인
        {
            if (!File.Exists(file)) // 첫 실행 또는 복구 사본 미생성
            {
                return null; // 사용할 기존 파일 없음
            }
            try // 깨진 JSON과 부분 파일 검증
            {
                Save saved = JsonUtility.FromJson<Save>(File.ReadAllText(file, Encoding.UTF8)); // UTF-8 정산 내용 읽기
                if (saved == null || saved.version != 1 || saved.crystals < 0 || saved.gold < 0 || saved.unlocks == null || saved.chapterStep < 0 || saved.chapterStep > 2 // 알려진 형식과 재화 범위
                    || saved.pilots?.Length != Enum.GetValues(typeof(FlightBroomPilot)).Length // 캐릭터 배열의 예상 범위
                    || (!string.IsNullOrEmpty(saved.pendingId) && (!Guid.TryParseExact(saved.pendingId, "N", out _) || !ValidPilot(saved.pendingPilot)))) // 복구할 ID·조종사 유효성
                {
                    return null; // 내용이 손상된 저장 보호
                }
                foreach (PilotProgress profile in saved.pilots) // 실제 캐릭터별 누적값 범위
                {
                    if (profile == null || profile.mastery < 0 || profile.marks < 0) // 저장 가능 값만 허용
                    {
                        return null; // 복구 사본 확인을 요청
                    }
                }
                saved.storyProgress ??= new FlightStoryProgressData(); // 진행 데이터 값 구성
                if (!FlightStoryProgressRules.IsValid(saved.storyProgress) // 저장된 서사 상태의 유효성
                    || (!string.IsNullOrEmpty(saved.pendingStoryStageId) && (string.IsNullOrEmpty(saved.pendingId) || !FlightStoryProgressRules.IsCombatStage(saved.pendingStoryStageId)))) // 실제 전투가 있는 미정산 구간 확인
                {
                    return null; // 손상된 기록의 복구 사본 확인
                }
                saved.storyProgress = FlightStoryProgressRules.Copy(saved.storyProgress); // 진행 값 갱신
                saved.storyReceipts ??= Array.Empty<FlightProgressReceipt>(); // 진행 영수증 값 구성
                var storyIds = new HashSet<string>(StringComparer.Ordinal); // ID 목록 값 구성
                foreach (FlightProgressReceipt receipt in saved.storyReceipts) // 진행 영수증 순회
                {
                    if (!ValidStoryReceipt(receipt) || !storyIds.Add(receipt.RunId) || receipt.RunId == saved.pendingId) // 영수증 중복과 활성 출격 충돌 확인
                    {
                        return null; // 손상된 출격 기록 제외
                    }
                    receipt.BroomRewards ??= Array.Empty<FlightBroomReward>(); // 보상 값 구성
                }
                if (!string.IsNullOrEmpty(saved.recent?.SourceStageId)) // 원본 구간 ID 조건 확인
                {
                    if (!ValidStoryReceipt(saved.recent) || saved.recent.RunId == saved.pendingId) // 마지막 기록의 형식과 출격 ID 검사
                    {
                        return null; // 보상 상태 불일치 시 복구 사본 확인
                    }
                    if (storyIds.Add(saved.recent.RunId)) // 시도 ID 조건 확인
                    {
                        Array.Resize(ref saved.storyReceipts, saved.storyReceipts.Length + 1); // 스토리 정산 처리
                        saved.storyReceipts[saved.storyReceipts.Length - 1] = saved.recent; // 스토리 정산 값 구성
                    }
                }
                if (saved.storyProgress.OperationClear && !Array.Exists(saved.storyReceipts, receipt => receipt.SourceStageId == "ST-8-OP" && receipt.Cleared)) // 최종 작전 완료를 뒷받침하는 영수증 확인
                {
                    return null; // 성공 증거가 빠진 파일 제외
                }
                saved.clearedStory |= saved.storyProgress.OperationClear || (saved.recent?.Cleared == true && string.IsNullOrEmpty(saved.recent.SourceStageId)); // 기존 형식의 클리어와 최종 작전만 복원
                if (saved.localAchievementSchema == 0) // 업적의 세부 증거를 기록하기 전의 프로필
                {
                    if (saved.recent?.Cleared == true && string.IsNullOrEmpty(saved.recent.SourceStageId) && ValidPilot(saved.recent.Pilot)) // 문서에서 확인 가능한 실제 마지막 본편 완료
                    {
                        saved.pilots[(int)saved.recent.Pilot].clearedFirstStory = true; // 다음 출격에도 마지막 확정 기록 보존
                    }
                    saved.localAchievementSchema = 1; // 다음 저장에서 이전 자료 판정 반복 방지
                }
                saved.brooms ??= Array.Empty<BroomProgress>(); // 26~29일차의 골드 없는 기존 프로필을 보존
                saved.broomRecipes ??= Array.Empty<BroomRecipe>(); // 이전 저장의 제작법 항목 기본값
                var recipeIds = new HashSet<string>(); // 제작법별 중복 및 범위 확인
                foreach (BroomRecipe recipe in saved.broomRecipes) // 저장된 종류별 최고 해금 등급
                {
                    if (recipe == null || string.IsNullOrEmpty(recipe.id) || recipe.grade < 1 || recipe.grade > 5 || !recipeIds.Add(recipe.id)) // 손상된 종류·등급 또는 중복
                    {
                        return null; // 원본을 덮지 않고 유효 백업 확인
                    }
                }
                saved.researchRewards ??= Array.Empty<ResearchReward>(); // 연구 보상이 없던 이전 프로필 보존
                var rewardIds = new HashSet<string>(); // 원래 보상 건의 중복 확인
                foreach (ResearchReward reward in saved.researchRewards) // 실제 저장된 보류와 수령 이력
                {
                    if (reward == null || string.IsNullOrEmpty(reward.id) || reward.tier < 1 || reward.tier > 3 || !rewardIds.Add(reward.id)) // 유효한 단계와 유일한 보상 ID
                    {
                        return null; // 잘못된 보상 기록의 원본 보존
                    }
                }
                if (Array.Exists(saved.brooms, part => part == null || string.IsNullOrEmpty(part.id) || part.upgrade < 0 || part.upgrade > 5)) // 개별 저장의 허용 강화 범위
                {
                    return null; // 잘못된 부품 정보를 덮어쓰지 않고 이전 저장 검색
                }
                if (Array.Exists(saved.brooms, part => !string.IsNullOrEmpty(part.definitionId) && (!part.purchased || part.grade < 1 || part.grade > 5))) // 세트 부품 보유의 실제 등급과 소유권
                {
                    return null; // 손상된 신규 부품 기록의 원본 보존
                }
                return saved; // 읽을 수 있는 기존 확정본
            }
            catch (Exception error) when (error is ArgumentException || error is IOException || error is UnauthorizedAccessException) // 읽거나 해석하지 못한 원본
            {
                return null; // 이전 정상 사본 순서로 다시 확인
            }
        }

        private bool Write(Save next) // 임시 파일을 완전히 닫은 뒤 저장 교체
        {
            if (path != null && ownership == null) // 다른 실행이 독점 중이거나 저장이 손상됨
            {
                return false; // 기존 사용자의 파일 그대로 보존
            }
            try // 한 출격의 보상과 ID를 함께 저장하는 구간
            {
                if (path != null) // 실제 사용자 또는 Windows 격리 시험 파일
                {
                    string temporary = path + ".tmp"; // 같은 볼륨의 원자적 교체 위치
                    byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(next, true)); // 원본 변경 전 완전한 새 내용
                    using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None)) // 기존 임시 기록 재사용
                    {
                        output.Write(bytes, 0, bytes.Length); // 완전한 보상과 영수증
                        output.Flush(true); // 파일 교체 전 운영체제 버퍼 기록
                    }
                    if (File.Exists(path)) // 이미 정산 또는 참여 기록이 존재
                    {
                        File.Replace(temporary, path, primaryUnreadable ? null : path + ".bak"); // 원본을 교체하고 유효 사본 보호
                    }
                    else // 첫 출격의 최초 단일 저장
                    {
                        File.Move(temporary, path); // 같은 볼륨의 첫 확정 파일
                    }
                    primaryUnreadable = false; // 현재 원본 변경 완료
                }
                state = next; // 실제 확정 후에만 화면과 보상 갱신
                Error = null; // 성공한 새 기록
                return true; // 한 번 정산한 값 제공
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException) // 디스크 변경 실패
            {
                Error = "영구 저장을 완료하지 못했습니다."; // 결과에서 아직 지급되지 않은 상태 표시
                return false; // 기존 출격과 보상 상태 유지
            }
        }

        public void Dispose() // 시험 종료 및 게임 도메인의 소유권 반환
        {
            ownership?.Dispose(); // 운영체제의 배타 파일 핸들 해제
            ownership = null; // 기존 인스턴스의 쓰기 방지
        }
    }

    internal static class FlightProgress // 타이틀과 전투가 공유하는 영구 정산
    {
        private static FlightProgressStore current; // 한 실행에서의 실제 파일 소유자
        internal static FlightProgressStore Current => current ??= new FlightProgressStore(SavePath()); // 씬과 무관한 단일 사용자 프로필

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] // 도메인 유지 중에도 새 플레이 상태 초기화
        private static void Reset() // 이전 플레이의 열린 저장 핸들 정리
        {
            current?.Dispose(); // 자동 시험이나 에디터의 이전 파일 닫기
            current = null; // 새 실행에서 실제 파일 재확인
        }

        private static string SavePath() // 일반 실행과 자동 검증을 분리한 위치
        {
            string test = Environment.GetEnvironmentVariable("PROJECTG_FLIGHT_PROGRESS_TEST"); // Windows 전용 재실행 검증 파일
            if (!string.IsNullOrEmpty(test)) // 명시적으로 격리 경로를 지정한 빌드
            {
                return test; // 이전 프로세스의 같은 격리 파일 읽기
            }
            return FlightBindings.UsesPreferences ? Path.Combine(Application.persistentDataPath, "Flight", "progress-v1.json") : null; // 실제 사용자 파일 또는 메모리 시험
        }
    }
}
