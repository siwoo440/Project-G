using System; // 실제 저장 타입과 증거 호출
using System.Collections; // 전투 씬 전환과 실행 코루틴
using System.Reflection; // 게임 어셈블리의 내부 업적 경계
using NUnit.Framework; // 실제 상태와 보상 단언
using UnityEngine; // 실제 체력 컴포넌트와 물리 좌표
using UnityEngine.SceneManagement; // 카탈로그가 있는 게임 씬 읽기
using UnityEngine.TestTools; // 실제 실행 프레임에서의 씬 시험

namespace ProjectG.Tests // 로컬 업적 회귀 검증
{
    public sealed class FlightLocalAchievementTests // 기존 저장과 신규 시험 조건의 실제 경계
    {
        private const BindingFlags InternalInstance = BindingFlags.Instance | BindingFlags.NonPublic; // 어셈블리 경계의 진입점
        private const string Stage = "Assets/Scenes/OuterIslandsStage.unity"; // 첫 스토리 스테이지의 실제 진행

        [Test] // 과제 공개 전후의 실제 목록 필터
        public void HiddenTitlesRequireUnlock() // 두 과제의 제목 노출 경계
        {
            Type catalog = RuntimeType("FlightLocalAchievements"); // 실제 화면의 업적 목록
            var entries = (Array)catalog.GetField("All", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null); // 패널이 사용하는 전체 후보
            Assert.That(entries.Length, Is.EqualTo(13)); // 확정과 시험안의 기획 수
            int hiddenCount = 0; // 달성 전 가려지는 실제 행 수
            foreach (object entry in entries) // 기획서의 공개 상태 확인
            {
                Type type = entry.GetType(); // 각 업적 행의 실제 표시 정보
                var visible = type.GetMethod("IsVisible", InternalInstance); // 타이틀이 사용하는 공개 판정
                string name = (string)type.GetField("Title", InternalInstance).GetValue(entry); // 실제 문서의 표시 이름
                bool expectedHidden = name == "첫 번째 관문" || name == "하늘섬의 수호자"; // 별도로 지정된 숨김 제목
                Assert.That(visible.Invoke(entry, new object[] { false }), Is.EqualTo(!expectedHidden), name); // 잠긴 이름이 공개 화면에 들어가는지 확인
                Assert.That(visible.Invoke(entry, new object[] { true }), Is.True, name); // 달성 이후의 전체 이름 노출
                hiddenCount += expectedHidden ? 1 : 0; // 지정한 두 행 존재 확인
            }
            Assert.That(hiddenCount, Is.EqualTo(2)); // 실제 숨김 과제 개수
        }

        [UnityTest] // 실제 공격과 기존 부품 정산의 결합
        public IEnumerator ShieldedEnemyHitDisqualifiesCleanClearWithoutChangingRewards() // 보호막으로 체력 유지 중에도 달성 불가
        {
            yield return SceneManager.LoadSceneAsync(Stage); // 실제 부품 카탈로그가 붙은 본편 씬
            GameObject actor = GameObject.Find("AriaPilot"); // 전투에서 사용하는 기체
            object equipment = actor.GetComponent("FlightBroomEquipment"); // 기존 부품 보상 자료
            object catalog = equipment.GetType().GetProperty("Catalog", InternalInstance).GetValue(equipment); // 실제 정산에서 쓰는 카탈로그
            Component vitals = actor.GetComponent("FlightPilotVitals"); // 실제 3D 피격 판정
            Type vitalsType = vitals.GetType(); // 테스트 어셈블리와 실제 캐릭터 타입 연결
            Type saveType = RuntimeType("FlightProgressStore"); // 사용자 저장과 분리한 메모리 저장소
            Type pilotType = saveType.GetMethod("Begin").GetParameters()[0].ParameterType; // 실제 작품의 캐릭터 순서
            Type achievementType = RuntimeType("FlightLocalAchievement"); // 로컬 업적의 고정 식별자
            object aria = Enum.Parse(pilotType, "Aria"); // 첫 확인할 실제 캐릭터
            object rian = Enum.Parse(pilotType, "Rian"); // 별도로 완료할 두 번째 캐릭터
            object clean = Enum.Parse(achievementType, "CleanStoryClear"); // 체력이 아닌 피격을 확인할 과제
            object both = Enum.Parse(achievementType, "BothPilotClears"); // 첫 스테이지의 캐릭터별 클리어 조건
            var hit = vitalsType.GetMethod("ResolveThreat", InternalInstance); // 적탄의 실제 스윕 경로
            var beginEvidence = vitalsType.GetMethod("BeginLocalAchievementRun", InternalInstance); // 정상 본편이 호출하는 집계 시작
            var snapshot = vitalsType.GetProperty("LocalAchievementEvidence", InternalInstance); // 실제 체력 및 그레이즈에서 나온 출격 결과
            var complete = saveType.GetMethod("CompleteWithLocalAchievements", InternalInstance); // 실제 전투에서 쓰는 원자 정산
            var earned = saveType.GetMethod("HasLocalAchievement", InternalInstance); // 타이틀이 사용하는 상태 조회
            using var store = (IDisposable)Activator.CreateInstance(saveType, new object[] { null }); // 사용자 기록 미사용
            string first = (string)saveType.GetMethod("Begin").Invoke(store, new[] { aria }); // 정산할 첫 출격의 실제 ID
            beginEvidence.Invoke(vitals, null); // 본편 참여 직후 상태
            vitalsType.GetMethod("GrantSlotProtection").Invoke(vitals, new object[] { 5f }); // 체력 변화 없는 유효 방어
            int maximum = (int)vitalsType.GetProperty("Health").GetValue(vitals); // 피격 전 실제 체력
            Assert.That(hit.Invoke(vitals, new object[] { Vector3.zero, Vector3.forward, .1f, 12, false, false }), Is.True); // 몸체를 통과하는 실제 적탄 접촉
            Assert.That(vitalsType.GetProperty("Health").GetValue(vitals), Is.EqualTo(maximum)); // 보호막이 실제 피해를 막은 조건
            object shielded = complete.Invoke(store, new[] { first, (object)true, false, 0, 0, false, false, false, catalog, Stage, snapshot.GetValue(vitals) }); // 보호막 접촉 증거를 포함한 정상 클리어
            Assert.That(shielded, Is.Not.Null); // 실제 정산 성공
            Assert.That(earned.Invoke(store, new[] { clean }), Is.False); // 체력 유지로 무피격 달성 금지
            Assert.That(earned.Invoke(store, new[] { both }), Is.False); // 한 캐릭터만으로 두 클리어 금지
            string second = (string)saveType.GetMethod("Begin").Invoke(store, new[] { rian }); // 독립 출격 식별자
            vitalsType.GetMethod("ResetRun").Invoke(vitals, null); // 실제 재출격의 초기화 경로
            beginEvidence.Invoke(vitals, null); // 다음 본편의 독립 기록 시작
            object clear = complete.Invoke(store, new[] { second, (object)true, false, 0, 0, false, false, false, catalog, Stage, snapshot.GetValue(vitals) }); // 유효 피격 없는 새 본편 종료
            Assert.That(clear, Is.Not.Null); // 기존 부품과 재화 정산 성공
            Assert.That(earned.Invoke(store, new[] { clean }), Is.True); // 다음 실제 무피격 출격에 한해 공개
            Assert.That(earned.Invoke(store, new[] { both }), Is.True); // 아리아와 리안 독립 성공
            Assert.That(saveType.GetProperty("Gold").GetValue(store), Is.EqualTo(1200)); // 일반 과제의 추가 골드 금지
            Assert.That(saveType.GetMethod("GetMarks").Invoke(store, new[] { rian }), Is.Zero); // 일반 과제의 추가 증표 금지
        }

        private static Type RuntimeType(string name) => Type.GetType("ProjectG." + name + ", Assembly-CSharp", true); // 시험 대상 프로젝트 클래스 찾기
    }
}
