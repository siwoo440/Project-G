using UnityEngine; // 3D 이동 경로와 회전

namespace ProjectG // 프로젝트 게임 영역
{
    [DisallowMultipleComponent] // 마물마다 독립된 이동 경로
    public sealed class FlightEnemyRoute : MonoBehaviour // 적의 출현·공격·이탈
    {
        [SerializeField] private Vector3 entry; // 출현의 월드 좌표
        [SerializeField] private Vector3 attackPoint; // 실제 공중 공격 위치
        [SerializeField] private Vector3 exit; // 이탈 방향을 드러내는 월드 좌표
        [SerializeField] private Transform entryMarker; // 씬에서 편집하는 실제 출현점
        [SerializeField] private Transform attackMarker; // 씬에서 편집하는 공격 위치
        [SerializeField] private Transform exitMarker; // 씬에서 편집하는 실제 이탈점
        [SerializeField, Min(0.1f)] private float entrySeconds = 1f; // 첫 공격까지의 출현 시간
        [SerializeField, Min(0.1f)] private float attackSeconds = 1f; // 두 패턴을 섞는 공격 시간
        [SerializeField, Min(0.1f)] private float exitSeconds = 2f; // 이탈 이동 시간
        [SerializeField] private FlightThreatPattern opening; // 첫 번째 탄막
        [SerializeField] private FlightThreatPattern following; // 두 번째 탄막
        private FlightEnemy enemy; // 경로와 연결한 적의 렌더 동작
        private FlightThreatPool pool; // 적들이 공유하는 풀
        private Transform pilot; // 현재 비행체의 위치
        private float elapsed; // 해당 출현의 경과 시간
        private float rootedUntil; // 이동을 재개할 전투 시각
        private int attempts; // 시도한 발사 단계
        private Vector3 runEntry; // 현재 출현의 시작 위치
        private Vector3 runAttack; // 현재 출현의 공격 위치
        private Vector3 runExit; // 현재 출현의 이탈 위치

        public int PatternsFired { get; private set; } // 발사한 유효 패턴 수
        internal FlightThreatPattern OpeningPattern => opening; // 일반 적 날갯짓의 기본 유형

        public void Begin(FlightThreatPool sharedPool, Transform target) // 씬에 편집된 경로 시작
        {
            enemy = GetComponent<FlightEnemy>(); // 같은 적의 외형과 실제 판정 연결
            pool = sharedPool; // 기존 적탄 풀 참조
            pilot = target; // 실제 조준 기준
            elapsed = 0f; // 첫 등장 프레임
            rootedUntil = 0f; // 이전 출현의 속박 제거
            attempts = 0; // 첫 탄막 시도 대기
            PatternsFired = 0; // 이전 출격의 패턴 수 제거
            runEntry = entryMarker != null ? entryMarker.position : entry; // 씬 출현점 또는 시험 좌표
            runAttack = attackMarker != null ? attackMarker.position : attackPoint; // 씬 공격점 또는 시험 좌표
            runExit = exitMarker != null ? exitMarker.position : exit; // 씬 이탈점 또는 시험 좌표
            transform.position = runEntry; // 설정된 진입 위치
            Face(pilot.position - runEntry); // 등장 즉시 비행체 쪽 시각 방향
            gameObject.SetActive(true); // 마물의 상태와 날개 활성
        }

        private void Update() // 시간에 따른 출현·공격·이탈 이동
        {
            if (Time.timeScale == 0f || pilot == null || pool == null) // 조작 정지·등장 전·씬이 교체되는 프레임
            {
                return; // 실제 대상과 탄막 풀이 있을 때만 이동·조준
            }
            if (Time.time < rootedUntil && (elapsed < entrySeconds || elapsed >= entrySeconds + attackSeconds)) // 실제 이동 구간의 속박
            {
                return; // 이동 경로 시간만 멈추어 순간 이동 방지
            }
            elapsed += Time.deltaTime; // 해당 출격의 경로 시간
            if (enemy != null && attempts < 2) // 다음 탄막이 있는 일반 적
            {
                float shotAt = attempts == 0 ? entrySeconds : entrySeconds + attackSeconds * 0.52f; // 경로에 예정된 발사 시각
                enemy.ShowWindup(attempts == 0 ? opening : following, shotAt - elapsed); // 다음 실발사의 준비 자세
            }
            if (elapsed < entrySeconds) // 등장 중인 구간
            {
                transform.position = Vector3.Lerp(runEntry, runAttack, elapsed / entrySeconds); // 진입 위치에서 공격 위치로 이동
                return; // 등장 중 발사하지 않음
            }

            float attackAge = elapsed - entrySeconds; // 공격 단계의 경과 시간
            if (attackAge < attackSeconds) // 서로 다른 두 탄막을 발사할 구간
            {
                transform.position = runAttack; // 공격 위치 유지
                Vector3 aim = pilot.position - runAttack; // 현재 비행체를 기준으로 조준
                Face(aim); // 위와 아래를 향하는 마물 방향
                if (attempts == 0 || (attempts == 1 && attackAge >= attackSeconds * 0.52f)) // 두 탄막을 서로 다른 순간에 발사
                {
                    FlightThreatPattern pattern = attempts == 0 ? opening : following; // 이번 마물의 공격 배열
                    attempts++; // 처리한 공격 단계 수
                    bool absorb = enemy != null && enemy.LootTier == FlightLootTier.Normal; // 일반 적탄만 기본 흡수 허용
                    int fired = FlightThreatPatterns.FireWithPermissions(pool, pattern, runAttack, aim, 0f, 0, absorb); // 실제 풀에서 활성화한 탄 수
                    enemy?.ShowShot(pattern, fired); // 발사 수에 따른 준비 종료와 몸체 반동
                    if (fired > 0) // 실제 풀에서 발사 확인
                    {
                        PatternsFired++; // 성공한 패턴 수
                    }
                }
                return; // 공격 구간의 진입 처리 종료
            }

            float exitProgress = (attackAge - attackSeconds) / exitSeconds; // 이탈 경로 이동 비율
            transform.position = Vector3.Lerp(runAttack, runExit, exitProgress); // 하강·측면·전방으로 정해진 움직임
            Face(runExit - runAttack); // 나가는 방향이 보이는 마물 회전
            if (exitProgress >= 1f) // 편집된 경로의 종료 위치 도달
            {
                gameObject.SetActive(false); // 화면 밖의 마물을 다음 연습까지 숨김
            }
        }

        internal void ApplyCraftedKnockback(Vector3 delta) // 장애물과 출현 경로를 고려한 넉백
        {
            if (delta.sqrMagnitude < 0.0001f) // 이동할 거리가 없는 경우
            {
                return; // 기존 경로 유지
            }
            if (Physics.SphereCast(transform.position, 0.12f, delta.normalized, out RaycastHit hit, delta.magnitude, 1 << 8, QueryTriggerInteraction.Ignore)) // 지형에 막히는 거리 확인
            {
                delta = delta.normalized * Mathf.Max(0f, hit.distance - 0.12f); // 장애물 앞에서 이동 제한
            }
            runEntry += delta; // 진입 경로의 새 기준점
            runAttack += delta; // 공격 경로의 새 기준점
            runExit += delta; // 이탈 경로의 새 기준점
            transform.position += delta; // 현재 위치에 넉백 적용
        }

        internal void ApplyCraftedRoot(float duration) // 실제 이동 경로의 속박 적용
        {
            rootedUntil = Mathf.Max(rootedUntil, Time.time + duration); // 남아 있는 제어 시간 유지
        }

        private void Face(Vector3 forward) // 높이 변화에도 안정적인 마물 방향
        {
            if (forward.sqrMagnitude > 0.0001f) // 조준 방향의 최소 길이
            {
                Vector3 up = Mathf.Abs(Vector3.Dot(forward.normalized, Vector3.up)) > 0.95f ? Vector3.right : Vector3.up; // 수직 이동의 보조 축
                transform.rotation = Quaternion.LookRotation(forward, up); // 실제 룩 방향 갱신
            }
        }
    }
}
