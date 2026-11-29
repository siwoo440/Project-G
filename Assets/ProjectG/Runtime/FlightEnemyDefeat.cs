using UnityEngine; // 파편 모델과 파티클 설정
using UnityEngine.Rendering; // 파편의 그림자 설정
using UnityEngine.SceneManagement; // 전투 씬에 파편 배치

namespace ProjectG // 프로젝트 게임 영역
{
    internal static class FlightEnemyDefeat // 처치 순간의 시각 전용 파편
    {
        internal static void Play(Renderer core, FlightLootTier tier) // 실제로 격파한 적의 파편 생성
        {
            if (!core.TryGetComponent(out MeshFilter source) || source.sharedMesh == null) // 파편에 쓸 렌더 메시 확인
            {
                return; // 메시가 없는 외형의 처치 처리 계속
            }
            GameObject effect = new("EnemyDefeatShards"); // 원본 적이 꺼져도 표시할 독립 파편
            effect.SetActive(false); // 구성 전 기본 파티클 자동 재생 차단
            if (effect.scene != core.gameObject.scene) // 여러 씬을 함께 연 전투
            {
                SceneManager.MoveGameObjectToScene(effect, core.gameObject.scene); // 실제 적과 같은 전투 씬에 배치
            }
            effect.transform.SetPositionAndRotation(core.transform.position, core.transform.rotation); // 파편의 세계 위치와 시작 방향
            float scale = tier == FlightLootTier.FinalBoss ? 2.8f : tier == FlightLootTier.MidBoss ? 2f : 1f; // 적 크기에 따른 연출 범위
            ParticleSystem particles = effect.AddComponent<ParticleSystem>(); // 충돌 없는 시각 파티클
            ParticleSystem.MainModule main = particles.main; // 파편의 크기·수명·속도
            main.loop = false; // 한 번만 진행되는 연출
            main.playOnAwake = false; // 설정을 마친 뒤 수동 재생
            main.stopAction = ParticleSystemStopAction.Destroy; // 파편이 사라진 뒤 표시 오브젝트 정리
            main.duration = 0.55f; // 파편 연출의 전체 길이
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.54f); // 파편별로 다른 유지 시간
            main.startSpeed = new ParticleSystem.MinMaxCurve(scale * 0.9f, scale * 2.2f); // 핵에서 흩어지는 파편 속도
            main.startSize = new ParticleSystem.MinMaxCurve(scale * 0.09f, scale * 0.24f); // 화면에서 보이는 파편 크기
            main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI); // 파편마다 다른 각도
            main.gravityModifier = 0.25f; // 사라지기 전 가벼운 낙하
            main.simulationSpace = ParticleSystemSimulationSpace.World; // 처치 당시 세계 좌표 사용
            ParticleSystem.ShapeModule shape = particles.shape; // 파편 방출 방향 설정
            shape.shapeType = ParticleSystemShapeType.Sphere; // 핵에서 모든 방향으로 확산
            shape.radius = scale * 0.06f; // 파편 발생 범위
            ParticleSystem.EmissionModule emission = particles.emission; // 자동 발사 대신 한 번만 방출
            emission.enabled = false; // 기본 연속 방출 비활성
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime; // 파편이 사라지는 크기 변화
            size.enabled = true; // 끝에 가까워지며 파편 축소
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f)); // 자연스러운 축소 곡선
            ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>(); // 파편의 시각 렌더러
            renderer.renderMode = ParticleSystemRenderMode.Mesh; // 실제 3D 파편 표시
            renderer.mesh = source.sharedMesh; // 적의 핵 조각과 같은 표면 윤곽
            renderer.sharedMaterial = core.sharedMaterial; // 해당 적의 기존 핵 재질
            renderer.shadowCastingMode = ShadowCastingMode.Off; // 짧은 파편의 그림자 비활성
            renderer.receiveShadows = false; // 파편의 그림자 수신 비활성
            effect.SetActive(true); // 구성한 파편 렌더러 표시
            particles.Play(); // 파편 연출 시작
            particles.Emit(tier == FlightLootTier.FinalBoss ? 18 : tier == FlightLootTier.MidBoss ? 12 : 7); // 처치한 적 크기에 맞춘 파편 수
        }
    }
}
