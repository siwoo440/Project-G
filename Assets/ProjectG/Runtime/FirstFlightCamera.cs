using UnityEngine; // 원근 추적 카메라와 지형 검사

namespace ProjectG // 프로젝트 게임 영역
{
    [DisallowMultipleComponent] // 카메라 중복 추적 방지
    [RequireComponent(typeof(Camera))] // 추적을 적용할 카메라
    public sealed class FirstFlightCamera : MonoBehaviour // 시점과 가림을 반영한 추적 카메라
    {
        [SerializeField] private Transform target; // 씬의 비행체 루트 참조
        [SerializeField] private Vector3 offset = new Vector3(1.7f, 2.85f, -7.4f); // 오른쪽 뒤에서 내려다보는 위치
        [SerializeField] private Vector3 viewPoint = new Vector3(1.7f, 0.5f, 7f); // 화면 중앙의 앞쪽 초점
        [SerializeField] private LayerMask environmentLayer = 1 << 8; // 시야를 가리는 지형 레이어
        private FirstFlightController pilot; // 비행 방향과 독립 카메라 시점
        private float distance; // 현재 장애물을 반영한 추적 거리
        private Camera viewCamera; // 씬에서 지정한 3D 원근 카메라
        private float defaultFov; // 기존 화면 기준 각도
        private FlightPilotVitals vitals; // 실제 피격 반경의 출처
        private LineRenderer hitRing; // 화면에서 읽는 피격점의 원형 테두리
        private Material hitRingMaterial; // 해당 카메라가 만드는 독립 재질

        private void Awake() // 씬에 연결된 비행체 참조 확인
        {
            pilot = target != null ? target.GetComponent<FirstFlightController>() : null; // 시점 입력 컴포넌트 저장
            vitals = target != null ? target.GetComponent<FlightPilotVitals>() : null; // 현재 화면의 피격 반경
            viewCamera = GetComponent<Camera>(); // 확정된 기존 카메라 참조
            defaultFov = viewCamera.fieldOfView; // 씬의 원래 시야각 보존
        }

        public Ray GetAttackRay() // 자유 시점과 독립된 공격 방향
        {
            if (pilot == null || pilot.IsAimView) // 실제 중앙 시점 상태
            {
                return viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f)); // 화면 조준점 광선
            }
            Quaternion aim = pilot.AimRotation; // 둘러보기 이전의 방향
            Vector3 eye = target.position + aim * offset; // 원래 추적 카메라 위치
            Vector3 look = target.position + aim * viewPoint; // 본래 공격 지점
            return new Ray(eye, (look - eye).normalized); // 원래 방향으로 자동탄 유지
        }
        private void LateUpdate() // 비행 이동이 끝난 후 추적
        {
            if (target == null) // 편집 중 연결 여부
            {
                return; // 카메라의 현재 배치 보존
            }

            Quaternion view = pilot != null ? pilot.ViewRotation : target.rotation; // 추적 및 자유 시점 회전
            Vector3 pivot = target.position + Vector3.up * 0.65f; // 비행체 상체의 가림 검사 중심
            Vector3 preferred = target.position + view * offset; // 지형이 없을 때 위치
            Vector3 arm = preferred - pivot; // 가림 검사 방향과 길이
            float desired = arm.magnitude; // 기본 추적 거리
            if (desired < 0.001f) // 오프셋을 잘못 편집한 경우
            {
                return; // 회전 계산 오류 방지
            }

            Vector3 direction = arm / desired; // 피벗에서 카메라로 향하는 방향
            float visible = desired; // 가림이 없는 최대 거리
            if (Physics.SphereCast(pivot, 0.24f, direction, out RaycastHit hit, desired, environmentLayer, QueryTriggerInteraction.Ignore)) // 실제 지형의 시야 가림
            {
                visible = Mathf.Max(0.28f, hit.distance - 0.04f); // 지형의 바로 앞에 카메라 배치
            }
            distance = distance <= 0f || visible < distance ? visible : Mathf.MoveTowards(distance, visible, 12f * Time.deltaTime); // 즉시 당기고 서서히 복귀
            Vector3 position = pivot + direction * distance; // 가려지지 않는 카메라 좌표
            Vector3 focus = Vector3.Lerp(pivot, target.position + view * viewPoint, Mathf.Clamp01(distance / desired)); // 가까운 상태에서 아리아 쪽으로 시선 보정
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, Vector3.up)); // 실제 추적과 시야 반영
            viewCamera.fieldOfView = Mathf.Clamp(defaultFov * FlightAccessibility.FovScale, 20f, 120f); // 시야는 판정과 별도 설정
            ShowHitRing(); // 보이는 피격점과 실제 반경 연결
        }

        private void ShowHitRing() // 카메라를 향하는 실제 피격 범위 표시
        {
            bool visible = pilot != null && vitals != null && pilot.CanFly && FlightAccessibility.ShowMarker(pilot.IsFocusHeld); // 일반·집중 표시의 독립 설정
            if (hitRing == null && visible) // 표시가 필요할 때만 생성
            {
                Shader shader = Shader.Find("Sprites/Default"); // 대상 표면과 독립된 선 셰이더
                if (shader == null) // 스트리핑된 빌드의 예외
                {
                    return; // 피격 판정과 비행에 영향을 주지 않음
                }
                var marker = new GameObject("PilotHitRing"); // 실제 중심을 따라가는 장식
                marker.transform.SetParent(transform, false); // 씬 종료 시 카메라와 같이 제거
                hitRing = marker.AddComponent<LineRenderer>(); // 비행체 충돌이 없는 표시
                hitRing.useWorldSpace = false; // 원형 꼭짓점의 로컬 좌표
                hitRing.loop = true; // 완전히 닫힌 원형
                hitRing.positionCount = 40; // 낮은 화면 크기에서도 자연스러운 테두리
                hitRing.widthMultiplier = .058f; // 실제 범위를 가리지 않는 선 두께
                hitRingMaterial = new Material(shader) { color = new Color(0.15f, 1f, 0.92f, 0.95f) }; // 화면에서 읽을 피격점 색
                hitRing.sharedMaterial = hitRingMaterial; // 고유 재질의 한 번 할당
                for (int i = 0; i < hitRing.positionCount; i++) // 실제 반경의 테두리 정점
                {
                    float angle = Mathf.PI * 2f * i / hitRing.positionCount; // 중심으로부터 같은 각도 간격
                    hitRing.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * vitals.HitRadius); // 피격 반경과 같은 원
                }
            }
            if (hitRing == null) // 해당 카메라가 표시를 만들지 않은 경우
            {
                return; // 현재 설정 유지
            }
            hitRing.enabled = visible; // 두 상태에 맞게 즉시 반영
            hitRing.transform.SetPositionAndRotation(target.position, transform.rotation); // 참고용 실제 피격 중심과 카메라 정렬
        }

        private void OnDestroy() // 카메라 고유 재질 정리
        {
            if (hitRingMaterial != null) // 실제 피격점을 표시한 카메라
            {
                Destroy(hitRingMaterial); // 씬 전환 뒤 재질 누적 방지
            }
        }
    }
}
