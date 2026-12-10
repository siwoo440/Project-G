using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    public static class FlightStorySpatial // 스토리 씬 연결 자료형
    {
        // Authoring supports actual spheres and oriented boxes, never their larger world AABBs.
        public static bool ContainsSphere(Collider volume, Vector3 center, float radius) // 반경 처리
        {
            if (volume == null || !volume.enabled || !volume.gameObject.activeInHierarchy || radius < 0 || float.IsNaN(radius) || float.IsInfinity(radius)) // 반경 조건 확인
                return false; // 현재 조건 불충족
            Vector3 scale = Abs(volume.transform.lossyScale); // 스토리 씬 연결 값 구성
            if (volume is SphereCollider sphere) // 스토리 씬 연결 조건 확인
            {
                float available = sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) - radius; // 반경 값 구성
                return available >= 0 && (center - sphere.transform.TransformPoint(sphere.center)).sqrMagnitude <= available * available; // 좌표 결과 반환
            }
            if (volume is BoxCollider box) // 스토리 씬 연결 조건 확인
            {
                Vector3 half = Vector3.Scale(box.size * 0.5f, scale) - Vector3.one * radius; // 반경 값 구성
                if (half.x < 0 || half.y < 0 || half.z < 0) // 스토리 씬 연결 조건 확인
                    return false; // 현재 조건 불충족
                Vector3 local = Quaternion.Inverse(box.transform.rotation) * (center - box.transform.TransformPoint(box.center)); // 좌표 값 구성
                return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z; // 현지 결과 반환
            }
            return false; // 현재 조건 불충족
        }

        public static bool OverlapsSphere(Collider volume, Vector3 center, float radius) // 반경 처리
        {
            if (volume == null || !volume.enabled || !volume.gameObject.activeInHierarchy) // 활성 조건 확인
                return true; // 현재 조건 충족
            return (volume.ClosestPoint(center) - center).sqrMagnitude <= radius * radius; // 반경 결과 반환
        }

        internal static bool OverlapsDefenseArea(Vector3 center, float radius, Vector3 forward, Vector3 target, float targetRadius) // 원형 작업 구역 또는 선박 전방의 위협 점유
        {
            Vector3 offset = target - center; // 보호 중심에서 본 위협의 현재 위치
            float extent = radius + targetRadius; // 위협 전체 반경을 포함한 검사 거리
            return offset.sqrMagnitude <= extent * extent && Vector3.Dot(offset, forward) >= -targetRadius; // 보호 반경과 전방 경계를 만족하는 위협
        }

        private static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z)); // 값 결과 선택
    }
}
