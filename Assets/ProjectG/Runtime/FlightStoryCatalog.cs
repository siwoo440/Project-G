using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using System.Linq; // 컬렉션 조건 검사와 변환

namespace ProjectG // 프로젝트 G 실행 영역
{
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryCatalog // 카탈로그 자료형
    {
        public int schemaVersion; // 형식 버전 값
        public string sourceUrl, sourceCommit, sourceDate; // 원본 값
        public FlightStorySourceHash[] sourceHashes = Array.Empty<FlightStorySourceHash>(); // 원본 값
        public FlightStoryMission[] missions = Array.Empty<FlightStoryMission>(); // 임무 목록 값
        public FlightStoryStage[] stages = Array.Empty<FlightStoryStage>(); // 구간 목록 값
        public FlightStoryScene[] scenes = Array.Empty<FlightStoryScene>(); // 장면 목록 값
        public FlightStoryObjective[] objectives = Array.Empty<FlightStoryObjective>(); // 목표 목록 값
        public FlightStoryLine[] lines = Array.Empty<FlightStoryLine>(); // 대본 행 값
        public FlightStoryNumericGoal[] numericGoals = Array.Empty<FlightStoryNumericGoal>(); // 수치 값
        public FlightStoryWave[] waves = Array.Empty<FlightStoryWave>(); // 웨이브 목록 값
        public FlightStoryArena[] arenas = Array.Empty<FlightStoryArena>(); // 전장 값
        public FlightStorySourceRule[] rules = Array.Empty<FlightStorySourceRule>(); // 규칙 값

        public FlightStoryStage Stage(string id) => Array.Find(stages, x => x.id == id); // ID 결과 선택
        public FlightStoryScene Scene(string id) => Array.Find(scenes, x => x.id == id); // ID 결과 선택
        public FlightStoryMission Mission(string id) => Array.Find(missions, x => x.id == id); // ID 결과 선택
        public FlightStoryObjective Objective(string sceneId) => Array.Find(objectives, x => x.sceneId == sceneId); // 장면 ID 결과 선택
        public FlightStoryNumericGoal NumericGoal(string sceneId) => Array.Find(numericGoals, x => x.sceneId == sceneId); // 장면 ID 결과 선택

        public string[] Validate() // 시나리오 데이터 처리
        {
            var errors = new List<string>(); // 시나리오 데이터 값 구성
            if (schemaVersion != 1) // 형식 버전 조건 확인
                errors.Add("Unsupported story catalog version."); // 시나리오 데이터 처리
            CheckIds(missions?.Select(x => x?.id), 32, "missions", errors); // 임무 목록 결과 선택
            CheckIds(scenes?.Select(x => x?.id), 100, "scenes", errors); // 장면 목록 결과 선택
            CheckIds(objectives?.Select(x => x?.id), 100, "objectives", errors); // 목표 목록 결과 선택
            CheckIds(lines?.Select(x => x?.id), 1034, "script rows", errors); // 대본 행 결과 선택
            CheckIds(numericGoals?.Select(x => x?.id), 22, "numeric goals", errors); // 수치 결과 선택
            CheckIds(waves?.Select(x => x?.id), 26, "waves", errors); // 웨이브 목록 결과 선택
            CheckIds(arenas?.Select(x => x?.id), 13, "arenas", errors); // ID 목록 결과 선택
            CheckIds(stages?.Select(x => x?.id), 30, "flow groups", errors); // 구간 목록 결과 선택
            if (errors.Count != 0) // 개수 조건 확인
                return errors.ToArray(); // 시나리오 데이터 결과 반환
            var sceneIds = new HashSet<string>(scenes.Select(s => s.id), StringComparer.Ordinal); // 장면 ID 목록 결과 선택
            var ownership = missions.SelectMany(m => m.sceneIds ?? Array.Empty<string>()).ToArray(); // 임무 목록 결과 선택
            if (ownership.Length != 100 || ownership.Distinct().Count() != 100 || ownership.Any(x => !sceneIds.Contains(x))) // 장면 ID 목록 조건 확인
                errors.Add("Every scene must belong to exactly one mission."); // 시나리오 데이터 처리
            foreach (FlightStoryObjective item in objectives) // 목표 목록 순회
            {
                if (!sceneIds.Contains(item.sceneId) || Mission(item.missionId) == null || string.IsNullOrWhiteSpace(item.completionEvent)) // 완료 이벤트 조건 확인
                    errors.Add("Invalid objective reference: " + item.id); // ID 처리
                if (item.clauses == null || item.clauses.Length == 0 || item.clauses.Any(x => x == null || string.IsNullOrWhiteSpace(x.id))) // ID 조건 확인
                    errors.Add("Missing evidence requirements: " + item.id); // ID 처리
            }
            foreach (FlightStoryLine line in lines) // 대본 행 순회
                if (!sceneIds.Contains(line.sceneId)) // 장면 ID 조건 확인
                    errors.Add("Orphan script row: " + line.id); // ID 처리
            foreach (FlightStoryStage stage in stages) // 구간 목록 순회
            {
                if (stage.sceneIds == null || stage.sceneIds.Length == 0 || stage.sceneIds.Any(x => !sceneIds.Contains(x))) // 장면 ID 목록 조건 확인
                    errors.Add("Invalid ordered flow: " + stage.id); // ID 처리
                if (stage.hasCombat && !stage.sceneIds.Contains(stage.settlementScene)) // 정산 장면 조건 확인
                    errors.Add("Missing settlement boundary: " + stage.id); // ID 처리
            }
            foreach (FlightStoryWave wave in waves) // 웨이브 목록 순회
            {
                FlightStoryStage stage = Stage(wave.stageId); // 구간 ID 값 구성
                if (stage == null || !stage.hasCombat || !stage.sceneIds.Contains(wave.sceneId) || wave.maxAlive < 1 || wave.offset < 0 || double.IsNaN(wave.offset)) // 최대 생존 조건 확인
                    errors.Add("Invalid finite wave: " + wave.id); // ID 처리
                if (wave.composition == null || wave.composition.Length == 0 || wave.composition.Any(x => x == null || x.count < 1 || string.IsNullOrWhiteSpace(x.enemy))) // 적 조건 확인
                    errors.Add("Empty enemy slots: " + wave.id); // ID 처리
            }
            FlightStoryStage c8 = Stage("ST-8-OP"); // 구간 값 구성
            if (c8 == null || c8.settlementScene != "C08-S07" || !c8.sceneIds.SequenceEqual(Enumerable.Range(1, 7).Select(i => "C08-S" + i.ToString("00")))) // 장면 ID 목록 조건 확인
                errors.Add("C8 requires one ordered attempt and S07 settlement."); // 시나리오 데이터 처리
            if (waves.Count(x => x.stageId == "ST-8-OP") != 1 || waves.Any(x => x.stageId == "ST-8-OP" && x.sceneId != "C08-S02")) // 장면 ID 조건 확인
                errors.Add("C8 combat is restricted to S02."); // 시나리오 데이터 처리
            return errors.ToArray(); // 시나리오 데이터 결과 반환
        }

        private static void CheckIds(IEnumerable<string> ids, int expected, string label, List<string> errors) // 예상 처리
        {
            string[] values = ids?.ToArray() ?? Array.Empty<string>(); // ID 목록 값 구성
            if (values.Length != expected || values.Any(string.IsNullOrWhiteSpace) || values.Distinct(StringComparer.Ordinal).Count() != expected) // 예상 조건 확인
                errors.Add("Invalid count or duplicate ID in " + label + "."); // 시나리오 데이터 처리
        }
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStorySourceHash // 원본 자료형
    {
        public string name, sha256; // 시나리오 데이터 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryMission // 임무 자료형
    {
        public string id, chapter, title, kind, goal, cast, stageId, progressRules, rewardProfile, sourceStatus; // 원본 상태 값
        public string[] sceneIds = Array.Empty<string>(); // 장면 ID 목록 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryStage // 구간 자료형
    {
        public string id, title, chapter, settlementScene; // 정산 장면 값
        public string[] missionIds = Array.Empty<string>(), sceneIds = Array.Empty<string>(); // 임무 ID 목록 값
        public bool hasCombat, optional; // 존재 전투 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryScene // 장면 자료형
    {
        public string id, chapter, title, location, cast, startConditions, purpose, exitConditions, missionId, objectiveId; // 목표 ID 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryObjective // 목표 자료형
    {
        public string id, missionId, sceneId, kind, goal, startConditions, successCriteria, failureCriteria, completionEvent, record, notes; // 완료 이벤트 값
        public FlightStoryClause[] clauses = Array.Empty<FlightStoryClause>(); // 시나리오 데이터 값
        public string[] RequiredEvidence => clauses.Where(x => x.kind != "Persistence").Select(x => x.id).ToArray(); // 필수 근거 결과 선택
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryClause // 시나리오 데이터 자료형
    {
        public string id, text, kind; // ID 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryLine // 시나리오 데이터 자료형
    {
        public string id, sceneId, kind, speaker, text, action, camera; // 장면 ID 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryNumericGoal // 수치 자료형
    {
        public string id, sceneId, stageId, kind, protectedTarget, success, wait, recoverable, terminal, notes; // 보호 대상 값
        public bool hasDurability, hasProgress; // 존재 진행 값
        public double durability, progressSeconds, routeLength, speed; // 진행 초 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryWave // 웨이브 자료형
    {
        public string id, sceneId, stageId, trigger, spawn, exit, goal, notes; // 구간 ID 값
        public double offset; // 오프셋 값
        public int maxAlive; // 최대 생존 값
        public FlightStoryEnemySlot[] composition = Array.Empty<FlightStoryEnemySlot>(); // 적 슬롯 값
        public int SlotCount => composition.Sum(x => x.count); // 슬롯 개수 결과 선택
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryEnemySlot // 적 슬롯 자료형
    {
        public string enemy; public int count; // 개수 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryArena // 전장 자료형
    {
        public string id, stageId, title, scenes, volume, entryPoints, protectedTargets, placement, transformRules, safety, completionNotes, sourceStatus; // 원본 상태 값
    }
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStorySourceRule // 원본 자료형
    {
        public string table, id; public string[] values = Array.Empty<string>(); // ID 값
    }
}
