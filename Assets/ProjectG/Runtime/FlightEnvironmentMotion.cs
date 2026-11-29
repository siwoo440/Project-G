using UnityEngine; // 배경의 저속 움직임과 가시 거리

namespace ProjectG // 하늘섬 환경 영역
{
    [DisallowMultipleComponent] // 배경 소품별 동작 관리자 하나
    public sealed class FlightEnvironmentMotion : MonoBehaviour // 씬에 배치한 환경 소품의 움직임과 LOD
    {
        [SerializeField] private Vector3 drift; // 원점을 중심으로 한 왕복 거리
        [SerializeField, Min(0f)] private float driftSpeed = .12f; // 자연광 아래의 느린 이동 주기
        [SerializeField] private float yawPerSecond; // 균열 조각의 낮은 회전 속도
        [SerializeField] private FlightEnemyEncounter firstIncident; // 첫 사건에만 표시하는 선택 참조
        [SerializeField] private Transform nearDetails; // 가까이 볼 때의 유적과 암반 메시
        [SerializeField] private Transform farSilhouette; // 먼 거리의 단순 실루엣 메시
        [SerializeField, Range(.001f, .9f)] private float detailHeight = .085f; // 화면에서 근접 외형을 사용할 높이 비율
        [SerializeField, Range(.0001f, .5f)] private float cullHeight = .006f; // 멀리서 사라지는 화면 높이 비율
        private Vector3 origin; // 하이러키의 로컬 기준 좌표
        private Quaternion rotation; // 작성한 기본 방향
        private float started; // 처음 표시할 때의 움직임 기준 시각

        private void Awake() // 프리팹이나 씬에 배치한 상태를 보관
        {
            origin = transform.localPosition; // 위치가 누적되지 않는 원점
            rotation = transform.localRotation; // 저장된 방향 기준
            started = Time.time; // 현재 씬의 시작 시각
            if (nearDetails != null && farSilhouette != null) // 두 수준이 실제로 배치된 지형
            {
                LODGroup group = gameObject.GetComponent<LODGroup>(); // 별도로 편집한 그룹의 재사용
                if (group == null) // 씬에 움직임만 작성한 신규 지형
                {
                    group = gameObject.AddComponent<LODGroup>(); // 카메라별 화면 크기 기준 전환
                }
                float farHeight = Mathf.Min(cullHeight, detailHeight * .5f); // 두 수준의 순서 보장
                group.SetLODs(new[] // 가까운 디테일과 먼 실루엣의 메시 목록
                {
                    new LOD(detailHeight, nearDetails.GetComponentsInChildren<Renderer>(true)), // 근거리의 암반 장식
                    new LOD(farHeight, farSilhouette.GetComponentsInChildren<Renderer>(true)) // 원거리의 암반 한 겹
                }); // 두 외형을 카메라별 가시 범위에 등록
                group.RecalculateBounds(); // 두 외형 전체의 실제 크기 반영
            }
        }

        private void Start() // 실전 항로의 기존 임무 모드 확인
        {
            if (firstIncident != null && (firstIncident.Mode != FlightSortieMode.Story || firstIncident.ChapterMission != 0)) // 탐험·보스 도전·다른 임무의 균열 제외
            {
                gameObject.SetActive(false); // 첫 사건 범위 밖의 배경 표시 차단
            }
            enabled = drift.sqrMagnitude > 0f || yawPerSecond != 0f; // 고정 지형의 프레임 호출 제외
        }

        private void Update() // 구름 이동과 아지랑이 회전
        {
            float elapsed = Time.time - started; // 일시정지에 맞춘 편집 경과 시간
            transform.localPosition = origin + drift * Mathf.Sin(elapsed * driftSpeed); // 중심 위치에서 천천히 움직이는 입체 배경
            transform.localRotation = rotation * Quaternion.Euler(0f, elapsed * yawPerSecond, 0f); // 기본 방향 기준의 회전
        }
    }
}
