using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조

namespace ProjectG // 프로젝트 G 실행 영역
{
    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryCheckpoint // 체크포인트 자료형
    {
        public string MissionId; // 임무 ID 값
        public string NextSceneId; // 다음 장면 ID 값
        public string[] SeenScenes = Array.Empty<string>(); // 열람 장면 목록 값
        public string[] SceneEvents = Array.Empty<string>(); // 장면 이벤트 값
        public string[] Records = Array.Empty<string>(); // 기록 목록 값
        public string[] CompletedMissions = Array.Empty<string>(); // 완료 임무 목록 값
        public string[] CompletedChapters = Array.Empty<string>(); // 완료 값
        public string[] CompletedSegments = Array.Empty<string>(); // 완료 값
        public bool OperationClear; // 작전 클리어 값
        public bool RecollectionOnly; // 회상 값
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryCheckpointEntry // 체크포인트 진입 자료형
    {
        public string MissionId; // 임무 ID 값
        public string NextSceneId; // 다음 장면 ID 값
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryProgressData // 진행 데이터 자료형
    {
        public string[] SeenScenes = Array.Empty<string>(); // 열람 장면 목록 값
        public string[] SceneEvents = Array.Empty<string>(); // 장면 이벤트 값
        public string[] Records = Array.Empty<string>(); // 기록 목록 값
        public string[] CompletedMissions = Array.Empty<string>(); // 완료 임무 목록 값
        public string[] CompletedChapters = Array.Empty<string>(); // 완료 값
        public string[] CompletedSegments = Array.Empty<string>(); // 완료 값
        public FlightStoryCheckpointEntry[] Checkpoints = Array.Empty<FlightStoryCheckpointEntry>(); // 체크포인트 진입 값
        public bool OperationClear; // 작전 클리어 값
    }

    // 임무 진행기와 분리한 영구 거래 검증
    public static class FlightStoryProgressRules // 진행 규칙 자료형
    {
        private sealed class MissionRule // 임무 자료형
        {
            internal readonly string Id; // ID 값
            internal readonly string Chapter; // 장 값
            internal readonly string Stage; // 구간 값
            internal readonly string[] Events; // 이벤트 값

            internal MissionRule(string id, string chapter, string stage, params string[] scenes) // 장면 목록 처리
            {
                Id = id; // ID 값 갱신
                Chapter = chapter; // 장 값 갱신
                Stage = stage; // 구간 값 갱신
                Events = new string[scenes.Length]; // 이벤트 값 갱신
                for (int index = 0; index < scenes.Length; index++) // 장면 목록 순회
                    Events[index] = EventFor(scenes[index]); // 장면 목록 값 구성
            }
        }

        private sealed class StageRule // 구간 자료형
        {
            internal readonly string Id; // ID 값
            internal readonly string Mission; // 임무 값
            internal readonly string BoundaryEvent; // 이벤트 값
            internal readonly string[] CombatEvents; // 전투 이벤트 값

            internal StageRule(string id, string mission, string boundary, params string[] scenes) // 장면 목록 처리
            {
                Id = id; // ID 값 갱신
                Mission = mission; // 임무 값 갱신
                BoundaryEvent = EventFor(boundary); // 이벤트 값 갱신
                CombatEvents = new string[scenes.Length]; // 전투 이벤트 값 갱신
                for (int index = 0; index < scenes.Length; index++) // 장면 목록 순회
                    CombatEvents[index] = EventFor(scenes[index]); // 전투 이벤트 값 구성
            }
        }

        private const string OperationStage = "ST-8-OP"; // 작전 구간 값
        private static readonly string[] OperationMissions = { "M-8-1", "M-8-2", "M-8-3" }; // 작전 임무 목록 값
        private static readonly string[] OperationEvents = // 작전 이벤트 값
        {
            "EV_C08_S01_COMPLETE", "EV_C08_S02_COMPLETE", "EV_C08_S03_COMPLETE", "EV_C08_S04_COMPLETE", // 영구 진행 처리
            "EV_C08_S05_COMPLETE", "EV_C08_S06_COMPLETE", "EV_C08_S07_COMPLETE" // 영구 진행 처리
        };

        // 전투 정산과 임무 전체 완료의 독립 경계
        private static readonly StageRule[] Stages = // 구간 목록 값
        {
            new StageRule("ST-P-1", "M-P-1", "P-S04", "P-S02", "P-S03", "P-S04"), // 구간 처리
            new StageRule("ST-1-1", "M-1-1", "C01-S03", "C01-S03"), // 구간 처리
            new StageRule("ST-1-2", "M-1-2", "C01-S04", "C01-S04"), // 구간 처리
            new StageRule("ST-2-2", "M-2-2", "C02-S03", "C02-S02", "C02-S03"), // 구간 처리
            new StageRule("ST-3-1", "M-3-1", "C03-S04", "C03-S04"), // 구간 처리
            new StageRule("ST-3-2", "M-3-2", "C03-S06", "C03-S06"), // 구간 처리
            new StageRule("ST-4-2", "M-4-2", "C04-S03", "C04-S03"), // 구간 처리
            new StageRule("ST-5-1", "M-5-1", "C05-S02", "C05-S02"), // 구간 처리
            new StageRule("ST-5-3", "M-5-3", "C05-S06", "C05-S06"), // 구간 처리
            new StageRule("ST-6-1", "M-6-1", "C06-S02", "C06-S02"), // 구간 처리
            new StageRule("ST-7-1", "M-7-1", "C07-S02", "C07-S02"), // 구간 처리
            new StageRule("ST-7-2", "M-7-2", "C07-S06", "C07-S05", "C07-S06"), // 구간 처리
            new StageRule(OperationStage, "M-8-3", "C08-S07", "C08-S01", "C08-S02", "C08-S03", "C08-S04", "C08-S05", "C08-S06", "C08-S07") // 작전 구간 처리
        };

        private static readonly MissionRule[] Missions = CreateMissions(); // 임무 목록 값

        public static bool IsCombatStage(string stageId) => FindStage(stageId) != null; // 구간 ID 결과 선택

        public static bool QualifiesFinalClear(bool cleared, bool finalBoss) => cleared && finalBoss; // 최종 클리어 결과 선택

        public static FlightStoryProgressData Copy(FlightStoryProgressData source) // 진행 데이터 처리
        {
            source ??= new FlightStoryProgressData(); // 진행 데이터 값 구성
            var checkpoints = new List<FlightStoryCheckpointEntry>(); // 체크포인트 진입 값 구성
            foreach (FlightStoryCheckpointEntry entry in source.Checkpoints ?? Array.Empty<FlightStoryCheckpointEntry>()) // 체크포인트 진입 순회
            {
                if (entry != null) // 진입 조건 확인
                    checkpoints.Add(new FlightStoryCheckpointEntry { MissionId = entry.MissionId, NextSceneId = entry.NextSceneId }); // 다음 장면 ID 값 구성
            }
            return new FlightStoryProgressData // 진행 데이터 결과 반환
            {
                SeenScenes = Union(source.SeenScenes, null), // 열람 장면 목록 값 갱신
                SceneEvents = Union(source.SceneEvents, null), // 장면 이벤트 값 갱신
                Records = Union(source.Records, null), // 기록 목록 값 갱신
                CompletedMissions = Union(source.CompletedMissions, null), // 완료 임무 목록 값 갱신
                CompletedChapters = Union(source.CompletedChapters, null), // 완료 값 갱신
                CompletedSegments = Union(source.CompletedSegments, null), // 완료 값 갱신
                Checkpoints = checkpoints.ToArray(), // 영구 진행 값 갱신
                OperationClear = source.OperationClear // 작전 클리어 값 갱신
            };
        }

        public static bool TryCheckpoint(FlightStoryProgressData current, FlightStoryCheckpoint patch, bool hasPendingCombat, out FlightStoryProgressData next) // 존재 대기 전투 처리
        {
            next = null; // 다음 값 갱신
            if (patch == null || !IsValid(current)) // 현재 조건 확인
                return false; // 현재 조건 불충족
            FlightStoryProgressData before = Copy(current); // 진행 데이터 값 구성
            if (patch.RecollectionOnly) // 회상 조건 확인
            {
                if (!ValidStrings(patch.SeenScenes)) // 열람 장면 목록 조건 확인
                    return false; // 현재 조건 불충족
                before.SeenScenes = Union(before.SeenScenes, patch.SeenScenes); // 열람 장면 목록 값 갱신
                next = before; // 다음 값 갱신
                return true; // 현재 조건 충족
            }
            if (hasPendingCombat || HasOperationProposal(patch) || IsOperationCheckpoint(patch.MissionId, patch.NextSceneId)) // 다음 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            foreach (string segment in patch.CompletedSegments ?? Array.Empty<string>()) // 완료 순회
            {
                if (!Contains(before.CompletedSegments, segment)) // 구간 조건 확인
                    return false; // 현재 조건 불충족
            }
            return TryMerge(before, patch, out next); // 다음 결과 반환
        }

        public static bool TrySettlement(FlightStoryProgressData current, FlightStoryCheckpoint patch, string stageId, bool cleared, bool recovered, out FlightStoryProgressData next) // 진행 데이터 처리
        {
            next = null; // 다음 값 갱신
            StageRule stage = FindStage(stageId); // 구간 ID 값 구성
            if (stage == null || !IsValid(current)) // 현재 조건 확인
                return false; // 현재 조건 불충족
            FlightStoryProgressData before = Copy(current); // 진행 데이터 값 구성
            if (recovered || !cleared) // 클리어 조건 확인
            {
                next = before; // 다음 값 갱신
                return true; // 현재 조건 충족
            }
            if (patch == null || patch.RecollectionOnly || patch.MissionId != stage.Mission // 임무 ID 조건 확인
                || !Contains(patch.CompletedSegments, stage.Id) || !Contains(patch.SceneEvents, stage.BoundaryEvent)) // 장면 이벤트 처리
                return false; // 현재 조건 불충족
            foreach (string segment in patch.CompletedSegments ?? Array.Empty<string>()) // 완료 순회
            {
                if (segment != stage.Id && !Contains(before.CompletedSegments, segment)) // 구간 조건 확인
                    return false; // 현재 조건 불충족
            }
            if (stageId == OperationStage) // 작전 구간 조건 확인
            {
                // 이전 성공과 구분한 현재 시도의 전체 증거
                if (!patch.OperationClear || !All(patch.SceneEvents, OperationEvents) || !All(patch.CompletedMissions, OperationMissions) // 작전 임무 목록 조건 확인
                    || !Contains(patch.CompletedChapters, "C08") || IsC8Scene(patch.NextSceneId)) // 다음 장면 ID 처리
                    return false; // 현재 조건 불충족
            }
            else if (HasOperationProposal(patch) || IsOperationCheckpoint(patch.MissionId, patch.NextSceneId)) // 다음 장면 ID 조건 확인
                return false; // 현재 조건 불충족
            return TryMerge(before, patch, out next); // 다음 결과 반환
        }

        public static bool IsValid(FlightStoryProgressData state) // 진행 데이터 처리
        {
            if (state == null) // 상태 조건 확인
                return true; // 현재 조건 충족
            if (!ValidStrings(state.SeenScenes) || !ValidStrings(state.SceneEvents) || !ValidStrings(state.Records) // 장면 이벤트 조건 확인
                || !ValidStrings(state.CompletedMissions) || !ValidStrings(state.CompletedChapters) || !ValidStrings(state.CompletedSegments)) // 완료 임무 목록 처리
                return false; // 현재 조건 불충족
            var checkpointIds = new HashSet<string>(StringComparer.Ordinal); // 체크포인트 ID 목록 값 구성
            foreach (FlightStoryCheckpointEntry entry in state.Checkpoints ?? Array.Empty<FlightStoryCheckpointEntry>()) // 체크포인트 진입 순회
            {
                if (entry == null || string.IsNullOrEmpty(entry.MissionId) || string.IsNullOrEmpty(entry.NextSceneId) // 다음 장면 ID 조건 확인
                    || !checkpointIds.Add(entry.MissionId) || IsOperationCheckpoint(entry.MissionId, entry.NextSceneId) // 다음 장면 ID 처리
                    || IsUnsafeCombatCheckpoint(state, entry.NextSceneId)) // 다음 장면 ID 처리
                    return false; // 현재 조건 불충족
            }
            if (!state.OperationClear && !HasC8(state.SceneEvents, "EV_C08_") && !HasC8(state.Records, "C08-") // 장면 이벤트 조건 확인
                && !HasC8(state.CompletedMissions, "M-8-") && !Contains(state.CompletedChapters, "C08") && !Contains(state.CompletedSegments, OperationStage)) // 작전 구간 처리
                return true; // 현재 조건 충족
            return state.OperationClear && All(state.SceneEvents, OperationEvents) && All(state.CompletedMissions, OperationMissions) // 작전 임무 목록 결과 반환
                && Contains(state.CompletedChapters, "C08") && Contains(state.CompletedSegments, OperationStage); // 작전 구간 처리
        }

        private static bool TryMerge(FlightStoryProgressData before, FlightStoryCheckpoint patch, out FlightStoryProgressData next) // 진행 데이터 처리
        {
            next = null; // 다음 값 갱신
            if (!ValidStrings(patch.SeenScenes) || !ValidStrings(patch.SceneEvents) || !ValidStrings(patch.Records) // 장면 이벤트 조건 확인
                || !ValidStrings(patch.CompletedMissions) || !ValidStrings(patch.CompletedChapters) || !ValidStrings(patch.CompletedSegments)) // 완료 임무 목록 처리
                return false; // 현재 조건 불충족
            FlightStoryProgressData merged = Copy(before); // 진행 데이터 값 구성
            merged.SeenScenes = Union(before.SeenScenes, patch.SeenScenes); // 열람 장면 목록 값 갱신
            merged.SceneEvents = Union(before.SceneEvents, patch.SceneEvents); // 장면 이벤트 값 갱신
            merged.Records = Union(before.Records, patch.Records); // 기록 목록 값 갱신
            merged.CompletedMissions = Union(before.CompletedMissions, patch.CompletedMissions); // 완료 임무 목록 값 갱신
            merged.CompletedChapters = Union(before.CompletedChapters, patch.CompletedChapters); // 완료 값 갱신
            merged.CompletedSegments = Union(before.CompletedSegments, patch.CompletedSegments); // 완료 값 갱신
            merged.OperationClear |= patch.OperationClear; // 작전 클리어 값 갱신
            foreach (StageRule stage in Stages) // 구간 목록 순회
            {
                foreach (string sceneEvent in stage.CombatEvents) // 전투 이벤트 순회
                {
                    if (Contains(patch.SceneEvents, sceneEvent) && !Contains(merged.CompletedSegments, stage.Id)) // 장면 이벤트 조건 확인
                        return false; // 현재 조건 불충족
                }
            }
            foreach (string id in patch.CompletedMissions ?? Array.Empty<string>()) // 완료 임무 목록 순회
            {
                if (Contains(before.CompletedMissions, id)) // 완료 임무 목록 조건 확인
                    continue; // 다음 항목 진행
                MissionRule mission = FindMission(id); // ID 값 구성
                if (mission == null || !All(merged.SceneEvents, mission.Events) // 장면 이벤트 조건 확인
                    || (mission.Stage != null && !Contains(merged.CompletedSegments, mission.Stage))) // 구간 값 구성
                    return false; // 현재 조건 불충족
            }
            foreach (string chapter in patch.CompletedChapters ?? Array.Empty<string>()) // 완료 순회
            {
                if (Contains(before.CompletedChapters, chapter)) // 장 조건 확인
                    continue; // 다음 항목 진행
                bool known = false; // 영구 진행 값 구성
                foreach (MissionRule mission in Missions) // 임무 목록 순회
                {
                    if (mission.Chapter != chapter) // 장 조건 확인
                        continue; // 다음 항목 진행
                    known = true; // 영구 진행 값 갱신
                    if (!Contains(merged.CompletedMissions, mission.Id)) // 완료 임무 목록 조건 확인
                        return false; // 현재 조건 불충족
                }
                if (!known) // 영구 진행 조건 확인
                    return false; // 현재 조건 불충족
            }
            var checkpoints = new List<FlightStoryCheckpointEntry>(); // 체크포인트 진입 값 구성
            foreach (FlightStoryCheckpointEntry entry in merged.Checkpoints) // 체크포인트 진입 순회
            {
                if (Contains(merged.CompletedMissions, entry.MissionId)) // 임무 ID 조건 확인
                    continue; // 다음 항목 진행
                if (!string.IsNullOrEmpty(patch.NextSceneId) && entry.MissionId == patch.MissionId) // 다음 장면 ID 조건 확인
                    continue; // 다음 항목 진행
                checkpoints.Add(entry); // 진입 처리
            }
            if (!string.IsNullOrEmpty(patch.NextSceneId) && !Contains(merged.CompletedMissions, patch.MissionId)) // 다음 장면 ID 조건 확인
            {
                if (FindMission(patch.MissionId) == null || IsUnsafeCombatCheckpoint(merged, patch.NextSceneId)) // 다음 장면 ID 조건 확인
                    return false; // 현재 조건 불충족
                checkpoints.Add(new FlightStoryCheckpointEntry { MissionId = patch.MissionId, NextSceneId = patch.NextSceneId }); // 다음 장면 ID 값 구성
            }
            merged.Checkpoints = checkpoints.ToArray(); // 영구 진행 값 갱신
            if (!IsValid(merged)) // 유효 조건 확인
                return false; // 현재 조건 불충족
            next = merged; // 다음 값 갱신
            return true; // 현재 조건 충족
        }

        private static bool HasOperationProposal(FlightStoryCheckpoint patch) // 존재 작전 처리
        {
            bool operationRecord = patch.MissionId?.StartsWith("M-8-", StringComparison.Ordinal) == true // 임무 ID 값 구성
                && ((patch.SceneEvents?.Length ?? 0) != 0 || (patch.Records?.Length ?? 0) != 0); // 장면 이벤트 값 구성
            return operationRecord || patch.OperationClear || HasC8(patch.SceneEvents, "EV_C08_") || HasC8(patch.Records, "C08-") // 장면 이벤트 결과 반환
                || HasC8(patch.CompletedMissions, "M-8-") || Contains(patch.CompletedChapters, "C08") || Contains(patch.CompletedSegments, OperationStage); // 작전 구간 처리
        }

        private static bool IsUnsafeCombatCheckpoint(FlightStoryProgressData state, string nextScene) // 다음 장면 처리
        {
            if (string.IsNullOrEmpty(nextScene)) // 다음 장면 조건 확인
                return false; // 현재 조건 불충족
            string nextEvent = EventFor(nextScene); // 다음 장면 값 구성
            foreach (StageRule stage in Stages) // 구간 목록 순회
            {
                if (Array.IndexOf(stage.CombatEvents, nextEvent) > 0 && !Contains(state.CompletedSegments, stage.Id)) // 다음 이벤트 조건 확인
                    return true; // 현재 조건 충족
            }
            return false; // 현재 조건 불충족
        }

        private static bool IsOperationCheckpoint(string mission, string scene) // 작전 체크포인트 처리
        {
            return !string.IsNullOrEmpty(scene) && ((mission?.StartsWith("M-8-", StringComparison.Ordinal) ?? false) || IsC8Scene(scene)); // 장면 결과 반환
        }

        private static bool IsC8Scene(string scene) => scene?.StartsWith("C08-", StringComparison.Ordinal) == true; // 장면 결과 선택
        private static string EventFor(string scene) => "EV_" + scene.Replace('-', '_') + "_COMPLETE"; // 장면 결과 선택
        private static StageRule FindStage(string id) => Array.Find(Stages, stage => stage.Id == id); // ID 결과 선택
        private static MissionRule FindMission(string id) => Array.Find(Missions, mission => mission.Id == id); // ID 결과 선택
        private static bool Contains(string[] values, string value) => values != null && Array.IndexOf(values, value) >= 0; // 값 결과 선택
        private static bool HasC8(string[] values, string prefix) => values != null && Array.Exists(values, value => value?.StartsWith(prefix, StringComparison.Ordinal) == true); // 존재 결과 선택
        private static bool ValidStrings(string[] values) => values == null || !Array.Exists(values, string.IsNullOrWhiteSpace); // 유효 결과 선택

        private static bool All(string[] values, string[] required) // 필수 처리
        {
            foreach (string value in required) // 필수 순회
            if (!Contains(values, value)) // 값 조건 확인
                return false; // 현재 조건 불충족
            return true; // 현재 조건 충족
        }

        private static string[] Union(string[] existing, string[] added) // 영구 진행 처리
        {
            var seen = new HashSet<string>(StringComparer.Ordinal); // 열람 값 구성
            var result = new List<string>(); // 결과 값 구성
            foreach (string[] values in new[] { existing, added }) // 영구 진행 순회
            {
                foreach (string value in values ?? Array.Empty<string>()) // 값 순회
                {
                    if (!string.IsNullOrEmpty(value) && seen.Add(value)) // 값 조건 확인
                        result.Add(value); // 값 처리
                }
            }
            return result.ToArray(); // 결과 결과 반환
        }

        private static MissionRule[] CreateMissions() // 임무 목록 처리
        {
            var result = new List<MissionRule> // 임무 값 구성
            {
                new MissionRule("M-P-1", "P", "ST-P-1", "P-S01", "P-S02", "P-S03", "P-S04", "P-S05", "P-S06", "P-S07"), // 임무 처리
                new MissionRule("M-1-1", "C01", "ST-1-1", "C01-S01", "C01-S02", "C01-S03"), // 임무 처리
                new MissionRule("M-1-2", "C01", "ST-1-2", "C01-S04", "C01-S05", "C01-S06"), // 임무 처리
                new MissionRule("M-2-1", "C02", null, "C02-S01"), // 임무 처리
                new MissionRule("M-2-2", "C02", "ST-2-2", "C02-S02", "C02-S03", "C02-S04", "C02-S05", "C02-S06", "C02-S07"), // 임무 처리
                new MissionRule("M-3-1", "C03", "ST-3-1", "C03-S01", "C03-S02", "C03-S03", "C03-S04"), // 임무 처리
                new MissionRule("M-3-2", "C03", "ST-3-2", "C03-S05", "C03-S06", "C03-S07"), // 임무 처리
                new MissionRule("M-4-1", "C04", null, "C04-S01", "C04-S02"), // 임무 처리
                new MissionRule("M-4-2", "C04", "ST-4-2", "C04-S03", "C04-S04", "C04-S05", "C04-S06", "C04-S07"), // 임무 처리
                new MissionRule("M-5-1", "C05", "ST-5-1", "C05-S01", "C05-S02"), // 임무 처리
                new MissionRule("M-5-2", "C05", null, "C05-S03", "C05-S04"), // 임무 처리
                new MissionRule("M-5-3", "C05", "ST-5-3", "C05-S05", "C05-S06", "C05-S07"), // 임무 처리
                new MissionRule("M-6-1", "C06", "ST-6-1", "C06-S01", "C06-S02"), // 임무 처리
                new MissionRule("M-6-2", "C06", null, "C06-S03", "C06-S04", "C06-S05", "C06-S06", "C06-S07"), // 임무 처리
                new MissionRule("M-7-1", "C07", "ST-7-1", "C07-S01", "C07-S02", "C07-S03", "C07-S04"), // 임무 처리
                new MissionRule("M-7-2", "C07", "ST-7-2", "C07-S05", "C07-S06"), // 임무 처리
                new MissionRule("M-7-3", "C07", null, "C07-S07"), // 임무 처리
                new MissionRule("M-8-1", "C08", OperationStage, "C08-S01", "C08-S03"), // 작전 구간 처리
                new MissionRule("M-8-2", "C08", OperationStage, "C08-S02"), // 작전 구간 처리
                new MissionRule("M-8-3", "C08", OperationStage, "C08-S04", "C08-S05", "C08-S06", "C08-S07"), // 작전 구간 처리
                new MissionRule("M-E-1", "E", null, "E-S01", "E-S02", "E-S03", "E-S04") // 임무 처리
            };
            foreach (string prefix in new[] { "SC", "SR" }) // 영구 진행 순회
            {
                int count = prefix == "SC" ? 7 : 4; // 개수 값 구성
                for (int number = 1; number <= count; number++) // 개수 순회
                {
                    string id = prefix + number.ToString("00", System.Globalization.CultureInfo.InvariantCulture); // ID 값 구성
                    result.Add(new MissionRule("M-" + id, id, null, id + "-S01", id + "-S02", id + "-S03")); // ID 처리
                }
            }
            return result.ToArray(); // 결과 결과 반환
        }
    }
}
