using System; // 런타임 타입과 배열 확인
using NUnit.Framework; // 카탈로그 결과 시험
using UnityEngine; // 실제 Unity 리소스와 JSON 변환

namespace ProjectG.Tests // 스토리 데이터 검증 영역
{
    public sealed class FlightStoryCatalogLoadTests // 게임에 포함되는 실제 데이터의 검증
    {
        [Test] // Unity 임포터와 카탈로그 검증기 확인
        public void StoryResourceLoadsAndValidates() // 전체 임무와 장면의 참조 검증
        {
            TextAsset asset = Resources.Load<TextAsset>("Story/ProjectGStory"); // 실제 빌드가 읽는 시나리오 리소스
            Assert.That(asset, Is.Not.Null); // 리소스 경로와 임포트 확인
            Type catalogType = Type.GetType("ProjectG.FlightStoryCatalog, Assembly-CSharp", true); // 게임의 데이터 타입
            object catalog = JsonUtility.FromJson(asset.text, catalogType); // Unity의 실제 직렬화 변환
            var errors = (string[])catalogType.GetMethod("Validate").Invoke(catalog, null); // 운영 코드의 전체 검증 결과
            Assert.That(errors, Is.Empty, string.Join("\n", errors)); // 누락·중복 참조 차단
            var lines = (Array)catalogType.GetField("lines").GetValue(catalog); // 대사·지문·플레이 행
            var stages = (Array)catalogType.GetField("stages").GetValue(catalog); // 실제 장면 제작 흐름 그룹
            Assert.That(lines.Length, Is.EqualTo(1034)); // 원본 대본 행 수
            Assert.That(stages.Length, Is.EqualTo(30)); // 출격과 비전투 제작 흐름 수
        }
    }
}
