using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    public sealed class FlightStoryProtectedBody : MonoBehaviour // 보호 몸체 자료형
    {
        [SerializeField] private string targetId; // 데이터 변환 및 형식 선언
        [SerializeField] private float radius; // 데이터 변환 및 형식 선언
        [SerializeField] private Vector3 localCenter; // 데이터 변환 및 형식 선언
        private static readonly HashSet<FlightStoryProtectedBody> activeBodies = new HashSet<FlightStoryProtectedBody>(); // 보호 몸체 값
        private FlightStoryDirector director; // 진행 제어 값
        private FlightStoryProtectedTarget model; // 보호 대상 값
        private string runId; // 시도 ID 값

        public string TargetId => targetId; // 대상 ID 결과 선택
        public float Radius => radius; // 반경 결과 선택
        public Vector3 LocalCenter => localCenter; // 현지 결과 선택
        public string BoundRunId => runId; // 시도 ID 결과 선택

        public void Configure(string identity, float bodyRadius, Vector3 center) // 몸체 반경 처리
        {
            targetId = identity; // 대상 ID 값 갱신
            radius = bodyRadius; // 반경 값 갱신
            localCenter = center; // 현지 값 갱신
            director = null; // 진행 제어 값 갱신
            model = null; // 스토리 씬 연결 값 갱신
            runId = null; // 시도 ID 값 갱신
        }

        public string ValidateConfiguration() // 스토리 씬 연결 처리
        {
            if (!FlightStoryValue.Id(targetId)) // 대상 ID 조건 확인
                return "A protected body needs an approved target ID."; // 스토리 씬 연결 결과 반환
            if (!FlightStoryValue.Finite(radius) || radius <= 0f || !FlightStorySignals.Finite(localCenter)) // 현지 조건 확인
                return "A protected body needs finite authored geometry and a positive radius."; // 스토리 씬 연결 결과 반환
            return string.Empty; // 스토리 씬 연결 결과 반환
        }

        public bool Bind(FlightStoryDirector owner) // 진행 제어 처리
        {
            director = null; // 진행 제어 값 갱신
            model = null; // 스토리 씬 연결 값 갱신
            runId = null; // 시도 ID 값 갱신
            if (owner == null || owner.Attempt == null || ValidateConfiguration().Length != 0) // 스토리 씬 연결 조건 확인
                return false; // 현재 조건 불충족
            FlightStoryProtectedTarget target = owner.Protection(targetId); // 대상 ID 값 구성
            if (target == null || target.RunId != owner.Attempt.RunId) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            director = owner; // 진행 제어 값 갱신
            model = target; // 스토리 씬 연결 값 갱신
            runId = owner.Attempt.RunId; // 시도 ID 값 갱신
            return true; // 현재 조건 충족
        }

        public bool TryDamage(float damage, string eventId, bool paused = false) // 이벤트 ID 처리
        {
            if (paused || Time.timeScale <= 0f || !BoundCurrent(director)) // 진행 제어 조건 확인
                return false; // 현재 조건 불충족
            return model.TryHit(runId, eventId, damage, director.DamageTime); // 피해 시각 결과 반환
        }

        /// <summary>A geometric hit consumes a shot even when this target's one-second damage interval is active.</summary>
        public static bool TryIntercept(FlightStoryDirector owner, Vector3 start, Vector3 end, float shotRadius, float damage, string eventId, bool paused = false) // 이벤트 ID 처리
        {
            if (paused || Time.timeScale <= 0f || owner == null || owner.Attempt == null || !owner.Attempt.CombatStarted || !FlightStorySignals.Current(owner, owner.Attempt.RunId) || !FlightStorySignals.Finite(start) || !FlightStorySignals.Finite(end) || !FlightStoryValue.Finite(shotRadius) || shotRadius < 0f || !FlightStoryValue.Finite(damage) || damage <= 0f || !FlightStoryValue.Id(eventId)) // 이벤트 ID 조건 확인
                return false; // 현재 조건 불충족
            FlightStoryProtectedBody nearest = null; // 보호 몸체 값 구성
            double first = double.PositiveInfinity; // 스토리 씬 연결 값 구성
            var a = new FlightStoryPoint(start.x, start.y, start.z); // 시작 값 구성
            var b = new FlightStoryPoint(end.x, end.y, end.z); // 종료 값 구성
            foreach (FlightStoryProtectedBody body in activeBodies) // 보호 몸체 순회
            {
                if (body == null || !body.BoundCurrent(owner)) // 현재 조건 확인
                    continue; // 다음 항목 진행
                Vector3 center = body.transform.TransformPoint(body.localCenter); // 현지 값 구성
                Vector3 scale = body.transform.lossyScale; // 몸체 값 구성
                double expanded = body.radius * Math.Max(Math.Abs(scale.x), Math.Max(Math.Abs(scale.y), Math.Abs(scale.z))) + shotRadius; // 반경 값 구성
                if (!FlightStorySignals.Finite(center) || !FlightStoryValue.Finite(expanded) || expanded <= 0d) // 값 조건 확인
                    continue; // 다음 항목 진행
                if (!FlightStorySweep.TrySphere(a, b, new FlightStoryPoint(center.x, center.y, center.z), expanded, out double entry)) // 진입 조건 확인
                    continue; // 다음 항목 진행
                if (entry < first || (entry == first && nearest != null && StringComparer.Ordinal.Compare(body.TargetId, nearest.TargetId) < 0)) // 대상 ID 조건 확인
                {
                    first = entry; // 스토리 씬 연결 값 갱신
                    nearest = body; // 스토리 씬 연결 값 갱신
                }
            }
            if (nearest == null) // 스토리 씬 연결 조건 확인
                return false; // 현재 조건 불충족
            nearest.TryDamage(damage, eventId); // 이벤트 ID 처리
            return true; // 현재 조건 충족
        }

        private bool BoundCurrent(FlightStoryDirector owner) // 진행 제어 처리
            => isActiveAndEnabled && director == owner && model != null && model.RunId == runId && FlightStorySignals.Current(owner, runId) && owner.IsProtectionActive(targetId); // 스토리 씬 연결 결과 선택

        private void OnEnable() // 스토리 씬 연결 처리
        {
            activeBodies.Add(this); // 활성 처리
        }
        private void OnDisable() // 스토리 씬 연결 처리
        {
            activeBodies.Remove(this); // 활성 처리
        }
        private void OnDestroy() // 스토리 씬 연결 처리
        {
            activeBodies.Remove(this); // 활성 처리
        }
    }
}
