using System.Collections; // 실제 Unity 씬 전환
using NUnit.Framework; // 임무 메뉴 상태 검증
using UnityEngine; // 출격 준비 화면 오브젝트
using UnityEngine.SceneManagement; // 실제 출격 준비 씬
using UnityEngine.TestTools; // PlayMode 실행과 초기화 대기
using UnityEngine.UI; // 텍스트·버튼 상태 확인

namespace ProjectG.Tests // 실행 가능한 스토리 화면 검증
{
    public sealed class FlightStoryMenuPlayTests // 실제 출격 준비에서의 본편 열람 시험
    {
        [UnityTest] // 실제 씬의 클릭 흐름을 실행
        public IEnumerator StoryMenuUsesTheBriefingFontAndDoesNotLaunchAnUnauthoredStage() // 임무 읽기와 출격 제한의 경계
        {
            yield return SceneManager.LoadSceneAsync("FlightSortieBriefing"); // 기존 편성 씬 진입
            yield return null; // 준비 화면의 런타임 구성 대기
            Transform briefing = GameObject.Find("SortieBriefing").transform; // 실제 편성 화면
            Transform ready = briefing.Find("Ready"); // 조종사와 메뉴 버튼
            ready.Find("OpenStory").GetComponent<Button>().onClick.Invoke(); // 사용자와 같은 본편 버튼
            Transform menu = briefing.Find("StoryMissionMenu"); // 새로 표시된 실제 메뉴
            Assert.That(menu.gameObject.activeSelf, Is.True); // 임무 목록 열림
            Text title = menu.Find("SceneTitle").GetComponent<Text>(); // 한글 장면 제목
            Assert.That(title.font, Is.SameAs(ready.Find("EditGear").GetComponentInChildren<Text>().font)); // 기존 화면의 동일 글꼴
            Assert.That(title.text, Does.Contain("바람을 적는 사람")); // 첫 장면 원문 제목
            menu.Find("NextScene").GetComponent<Button>().onClick.Invoke(); // 임무 안의 다음 원문
            Assert.That(title.text, Does.Contain("처음 맞춘 방향")); // 두 번째 장면의 실제 제목
            menu.Find("NextPage").GetComponent<Button>().onClick.Invoke(); // 두 번째 페이지의 후속 임무
            menu.Find("Mission2").GetComponent<Button>().onClick.Invoke(); // 후속 제작 예정인 제4장 임무
            Button launch = menu.Find("Launch").GetComponent<Button>(); // 후속 장면의 실제 출격 진입 버튼
            Assert.That(launch.interactable, Is.False); // 바인딩 없는 임무 시작 제한
            launch.onClick.Invoke(); // 직접 호출에서도 준비 경계 유지
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("FlightSortieBriefing")); // 미검수 상태에서 씬 전환 금지
            menu.Find("PreviousPage").GetComponent<Button>().onClick.Invoke(); // 다음 시험에 남은 임무 목록 페이지 복원
            menu.Find("Close").GetComponent<Button>().onClick.Invoke(); // 같은 출격 준비에 복귀
            Assert.That(menu.gameObject.activeSelf, Is.False); // 모달 해제와 이전 메뉴 유지
        }
    }
}
