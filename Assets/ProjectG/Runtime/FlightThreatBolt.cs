using UnityEngine; // 빠른 적탄의 월드 이동

namespace ProjectG // 프로젝트 게임 영역
{
    public sealed class FlightThreatBolt : MonoBehaviour // 3차원 적탄 프리팹
    {
        [System.Serializable] // 재사용 탄에 입힐 패턴별 에셋
        private struct Appearance // 프리팹에서 조정하는 형태와 표면
        {
            public Mesh mesh; // 미리 만든 삼각형 메시
            public Material material; // 위협을 구분하는 색과 발광
            public Vector3 scale; // 판정 반경과 분리된 표시 크기
        }

        [SerializeField] private MeshFilter renderMesh; // 씬에서 보이는 탄의 메시
        [SerializeField] private MeshRenderer renderSurface; // 탄의 공유 재질
        [SerializeField] private Appearance[] appearances = System.Array.Empty<Appearance>(); // 패턴 열거 순서의 에셋
        private MaterialPropertyBlock contrastProperties; // 적탄만의 표시 색과 발광
        private bool contrasting; // 이전 프레임의 실제 대비 설정
        private FlightThreatPattern? lastAppearance; // 이전 발사에 적용한 외형
        [SerializeField, Min(0.01f)] private float radius = 0.10f; // 시험 적탄의 실제 반경
        [SerializeField, Min(1)] private int damage = 20; // 시험 적탄의 피해
        [SerializeField, Min(0.01f)] private float range = 130f; // 적탄의 최대 진행 거리
        [SerializeField, Min(0.01f)] private float lifetime = 8f; // 적탄의 최대 활성 시간
        private Transform visual; // 외형을 편집하는 자식의 위치와 크기
        private Vector3 previousPilot; // 이전 프레임의 판정 중심
        private float speed; // 초당 이동 거리
        private int impactDamage; // 현재 이 탄환의 실제 피해량
        private float remaining; // 사용 중 남은 월드 거리
        private float secondsLeft; // 사용 중 남은 프레임 시간
        private bool nearCandidate; // 현재까지 근접 구간 진입 여부
        private bool grazeAwarded; // 상대 기체에 대한 중복 그레이즈 방지
        private static long nextStoryShot; // 다음 값
        private long storyShot; // 스토리 실행 값
        private FlightThreatPool owningPool; // 스토리 실행 값

        internal Transform Location
        {
            get; private set;
        } // 프리팹의 실제 위치와 방향
        internal GameObject View
        {
            get; private set;
        } // 풀에서 켜고 끄는 표시 오브젝트
        internal float Radius => radius; // 적탄 소거의 실제 반경
        internal bool CanCancel
        {
            get; private set;
        } // 제작 마법 상쇄 허용 여부
        internal bool CanAbsorb
        {
            get; private set;
        } // 제작 마법 흡수 허용 여부

        internal void CacheView() // 탄환을 생성할 때만 오브젝트 참조 조회
        {
            Location = transform; // 월드 이동과 경로 회수에서 쓰는 좌표
            View = gameObject; // 활성화 상태가 필요할 때 쓰는 표시
            visual = renderMesh != null ? renderMesh.transform : null; // 패턴이 바뀔 때만 사용하는 자식 위치
            owningPool = GetComponentInParent<FlightThreatPool>(); // 스토리 실행 값 갱신
        }

        internal void Begin(Vector3 startPilot, float travelSpeed, int shotDamage, FlightThreatPattern pattern, bool canCancel, bool canAbsorb) // 실제 발사된 적탄 초기화
        {
            CanCancel = canCancel; // 재사용 탄의 상쇄 허용 초기화
            storyShot = System.Threading.Interlocked.Increment(ref nextStoryShot); // 스토리 실행 값 갱신
            CanAbsorb = canAbsorb; // 재사용 탄의 독립 흡수 허용 초기화
            remaining = range; // 이전 사용에서 소진한 거리 복구
            secondsLeft = lifetime; // 새 탄의 사용 시간 초기화
            nearCandidate = false; // 이전 탄의 근접 후보 초기화
            grazeAwarded = false; // 재사용 탄의 새 그레이즈 가능 상태
            previousPilot = startPilot; // 탄환 출발 때 기체 좌표
            speed = travelSpeed; // 발사 시 지정한 시험 속도
            impactDamage = shotDamage > 0 ? shotDamage : damage; // 새 발사의 지정 피해 또는 원본 피해
            UpdateAppearance(pattern); // 재사용 탄을 지금 발사한 패턴에 맞게 갱신
        }

        private void UpdateAppearance(FlightThreatPattern pattern) // 실제 판정과 분리된 공유 외형 적용
        {
            int index = (int)pattern; // 프리팹 배열에 대응하는 패턴 순서
            if (lastAppearance == pattern || (uint)index >= appearances.Length || renderMesh == null || renderSurface == null) // 같은 상태 또는 구형 편집 원본 확인
            {
                return; // 재질을 복제하거나 판정을 바꾸지 않는 경로
            }
            Appearance look = appearances[index]; // 시각 자식에 적용할 세 속성
            renderMesh.sharedMesh = look.mesh; // 원본 에셋 참조 그대로 사용
            renderSurface.sharedMaterial = look.material; // 새 재질 인스턴스 생성 방지
            visual.localScale = look.scale; // 3D 화면에서 패턴별 다른 폭과 길이
            lastAppearance = pattern; // 같은 종류로 회수한 탄의 중복 작업 제거
            ApplyContrast(contrasting); // 재사용한 탄의 새 공유 재질 기준
        }

        internal void SetContrast(bool enabled) // 화면 설정을 바꾼 순간에만 외형 갱신
        {
            if (enabled != contrasting) // 이전 표시 상태와 다른 값
            {
                contrasting = enabled; // 현재 설정의 시각 상태 기억
                ApplyContrast(enabled); // 물리와 상관없는 색·밝기 조정
            }
        }

        private void ApplyContrast(bool enabled) // 패턴별 색을 유지한 밝기 강조
        {
            Material material = renderSurface != null ? renderSurface.sharedMaterial : null; // 실제 주황·자홍·청록·보라 표면
            if (material == null) // 구형 프리팹의 표시 참조 없음
            {
                return; // 실제 탄환 판정의 독립 유지
            }
            if (!enabled) // 기본 대비로 복구
            {
                renderSurface.SetPropertyBlock(null); // 원본 재질의 색과 발광 복원
                return; // 새 렌더 인스턴스 없음
            }
            contrastProperties ??= new MaterialPropertyBlock(); // 인스턴스별 재질 복제 방지
            contrastProperties.Clear(); // 재사용한 패턴의 이전 색 제거
            if (material.HasProperty("_BaseColor")) // 기존 패턴의 표면색
            {
                Color baseColor = material.GetColor("_BaseColor"); // 기획한 탄의 고유 색상
                contrastProperties.SetColor("_BaseColor", Color.Lerp(baseColor, Color.white, .28f)); // 밝은 배경에서도 경계 읽기
            }
            if (material.HasProperty("_EmissionColor")) // 기존 패턴의 발광색
            {
                Color emission = material.GetColor("_EmissionColor"); // 원본 색상 성분 확인
                contrastProperties.SetColor("_EmissionColor", emission * 1.45f); // 원래 모양과 색군을 유지한 강조
            }
            renderSurface.SetPropertyBlock(contrastProperties); // 실제 렌더러에만 시각 설정 전달
        }

        internal bool Advance(FlightPilotVitals vitals, Vector3 currentPilot, float elapsed) // 현재 경로의 적탄이 계속 살아 있는지 판정
        {
            Vector3 start = Location.position; // 적탄의 이전 프레임 위치
            Vector3 forward = Location.forward; // 지형 충돌과 끝점에 동일한 방향
            float duration = Mathf.Min(secondsLeft, elapsed); // 현재 탄환이 진행할 유효 시간
            float step = Mathf.Min(remaining, speed * duration); // 수명·사거리 안의 실제 이동량
            bool terrain = Physics.SphereCast(start, radius, forward, out RaycastHit obstruction, step, 1 << 8, QueryTriggerInteraction.Ignore); // 하늘섬에 막히는 지점
            float travel = terrain ? obstruction.distance : step; // 지형 앞까지 실제 이동 거리
            Vector3 end = start + forward * travel; // 이번 프레임의 실제 탄환 끝점
            float portion = elapsed > 0f ? travel / (speed * elapsed) : 0f; // 이번 프레임에서 실제로 움직인 시간 비율
            Vector3 pilotAtEnd = Vector3.Lerp(previousPilot, currentPilot, portion); // 탄환이 지형에 도달한 때의 기체 위치
            FlightStoryDirector story = FlightStoryDirector.Active; // 활성 값 구성
            FlightStoryCombatant owner = owningPool != null ? owningPool.StoryOwnerOf(this) : null; // 스토리 실행 값 구성
            if (story != null && owner != null && owner.CanThreaten) // 스토리 실행 조건 확인
            {
                float pilotFraction = FirstSphereContact(start - previousPilot, end - pilotAtEnd, vitals.CollisionRadius + radius); // 조종사 종료 값 구성
                Vector3 protectedEnd = Vector3.Lerp(start, end, pilotFraction); // 조종사 거리 비율 값 구성
                if (FlightStoryProtectedBody.TryIntercept(story, start, protectedEnd, radius, impactDamage, owner.InstanceId + ":shot:" + storyShot))
                    return false; // 보호 종료 조건 확인
            }
            bool hit = vitals.ResolveThreat(start - previousPilot, end - pilotAtEnd, radius, impactDamage, ref nearCandidate, ref grazeAwarded); // 체력과 그레이즈 판정
            if (hit || terrain || remaining <= step || secondsLeft <= duration) // 접촉이나 거리·시간 만료 처리
            {
                return false; // 풀의 활성 목록에서 회수
            }

            remaining -= step; // 남은 월드 사거리
            secondsLeft -= duration; // 남은 활성 시간
            previousPilot = currentPilot; // 다음 상대 경로의 기체 출발점
            Location.position = end; // 실제 적탄 이동
            return true; // 다음 프레임의 계속 이동
        }

        private static float FirstSphereContact(Vector3 start, Vector3 end, float combinedRadius) // 반경 처리
        {
            Vector3 movement = end - start; // 시작 값 구성
            float a = movement.sqrMagnitude; // 스토리 실행 값 구성
            float c = start.sqrMagnitude - combinedRadius * combinedRadius; // 반경 값 구성
            if (c <= 0)
                return 0; // 스토리 실행 조건 확인
            if (a <= 0.000001f)
                return 1; // 스토리 실행 조건 확인
            float b = Vector3.Dot(start, movement); // 시작 값 구성
            float discriminant = b * b - a * c; // 스토리 실행 값 구성
            if (discriminant < 0)
                return 1; // 스토리 실행 조건 확인
            float t = (-b - Mathf.Sqrt(discriminant)) / a; // 스토리 실행 값 구성
            return t >= 0 && t <= 1 ? t : 1; // 스토리 실행 결과 반환
        }
    }
}
