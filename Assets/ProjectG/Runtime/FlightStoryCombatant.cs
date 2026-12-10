using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조
using UnityEngine; // 기본 코드 참조

namespace ProjectG // 프로젝트 G 실행 영역
{
    [DefaultExecutionOrder(105)] // 데이터 변환 및 형식 선언
    [DisallowMultipleComponent] // 데이터 변환 및 형식 선언
    [RequireComponent(typeof(FlightEnemy))] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryCombatant : MonoBehaviour // 스토리 씬 연결 자료형
    {
        private FlightStoryEnemyProfile profile; // 적 설정 값
        private IReadOnlyList<FlightStoryPatternProfile> patterns; // 패턴 설정 값
        private FlightStoryGauge gauge; // 게이지 값
        private readonly FlightStoryAttackClock clock = new FlightStoryAttackClock(); // 공격 임무 시계 값
        private FlightStoryPatternProfile currentPattern; // 현재 패턴 값
        private FlightThreatPool pool; // 스토리 씬 연결 값
        private FlightPilotVitals pilot; // 조종사 값
        private Transform anchor; // 스토리 씬 연결 값
        private FlightEnemy enemy; // 적 값
        private Collider[] combatShapes; // 전투 값
        private GameObject weakPoint; // 좌표 값
        private LineRenderer warning; // 예고 값
        private Material warningMaterial; // 예고 값
        private Vector3 home, entryStart, previousPilot, lockedDirection, lockedOrigin, chargeOrigin; // 진입 시작 값
        private Vector3 retreatStart, retreatLocalTarget; // 퇴각 현지 대상 값
        private float enteredAt, entrySeconds = 1.5f, nextCycle, rootedUntil, chargeElapsed, retreatStarted, retreatSeconds = 2f, rockLandingY, rockTelegraphUntil; // 진입 초 값
        private bool attackEnabled, stopped, suppressed, retreating, retreatConfigured, chargeStarted, returning, rockLanded, rockHit; // 피격 값

        public string ProfileId => profile == null ? string.Empty : profile.Id; // 설정 ID 결과 선택
        public string InstanceId // ID 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public bool IsSuppressed => suppressed; // 스토리 씬 연결 결과 선택
        public bool HasExited // 존재 값
        {
            get; private set; // 스토리 씬 연결 처리
        }
        public FlightEnemy Enemy => enemy; // 적 결과 선택
        public FlightStoryEnemyProfile Profile => profile; // 적 설정 결과 선택
        public int Phase => gauge == null ? 1 : gauge.Phase; // 단계 결과 선택
        public bool CanThreaten => !stopped && !suppressed && !retreating && !HasExited && isActiveAndEnabled; // 스토리 씬 연결 결과 선택
        public bool IsAttacking => CanThreaten && attackEnabled && Time.time >= enteredAt + entrySeconds; // 스토리 씬 연결 결과 선택
        internal int GaugeHealth => gauge == null ? (profile == null ? 1 : profile.Gauge) : gauge.Health; // 게이지 체력 결과 선택
        internal bool HasAttackPreview { get; private set; } // 현재 개체가 안전하게 표시한 실제 공격 방향
        internal bool NeedsAttackPreview { get; set; } // 첫 공격 방향을 표시하기 전 보존할 저지 게이지
        internal bool GuardRightLane { get; set; } // 통로 방어에서 중앙 시전 구역을 피하는 돌진 제한
        internal bool UseSpatialAim { get; set; } // 통로의 실제 높이 차를 포함하는 직선탄 조준
        public event Action<FlightStoryCombatant> Suppressed, Exited, Defeated; // 이벤트 값
        public event Action<FlightStoryCombatant, Vector3, Vector3, float, int> ContactSweep; // 이벤트 값

        public static FlightStoryCombatant Create(FlightEnemy template, string enemyId, FlightThreatPool sharedPool, FlightPilotVitals target, Transform stageAnchor, Vector3 localSpawn) // 현지 출현 처리
        {
            FlightStoryEnemyProfile definition = FlightStoryCombatProfiles.FindEnemy(enemyId); // 적 ID 값 구성
            if (template == null || definition == null || sharedPool == null || target == null) // 대상 조건 확인
                return null; // 사용 가능한 결과 없음
            Vector3 position = World(stageAnchor, localSpawn); // 현지 출현 값 구성
            // A blocked spawn is retried by the finite-wave scheduler, never moved onto a target.
            if ((position - target.transform.position).sqrMagnitude < 400f || Physics.CheckSphere(position, definition.Radius, 1 << 8, QueryTriggerInteraction.Ignore)) // 발동 조건 조건 확인
                return null; // 사용 가능한 결과 없음
            var holder = new GameObject("StorySpawnPreparation"); // 스토리 씬 연결 값 구성
            holder.SetActive(false); // 활성 처리
            FlightEnemy clone = Instantiate(template, holder.transform); // 적 값 구성
            clone.gameObject.SetActive(false); // 활성 처리
            foreach (FlightStageBoss legacy in clone.GetComponents<FlightStageBoss>()) // 구간 순회
                legacy.enabled = false; // 스토리 씬 연결 값 갱신
            foreach (FlightEnemyRoute legacy in clone.GetComponents<FlightEnemyRoute>()) // 적 경로 순회
                legacy.enabled = false; // 스토리 씬 연결 값 갱신
            FlightStoryCombatant actor = clone.GetComponent<FlightStoryCombatant>(); // 스토리 씬 연결 값 구성
            if (actor == null) // 스토리 씬 연결 조건 확인
                actor = clone.gameObject.AddComponent<FlightStoryCombatant>(); // 스토리 씬 연결 값 갱신
            actor.Initialize(clone, definition, sharedPool, target, stageAnchor, localSpawn); // 현지 출현 처리
            clone.gameObject.name = definition.Name + " [" + actor.InstanceId + "]"; // 스토리 씬 연결 값 갱신
            clone.transform.SetParent(null, true); // 스토리 씬 연결 처리
            Destroy(holder); // 스토리 씬 연결 처리
            clone.gameObject.SetActive(true); // 활성 처리
            return actor; // 스토리 씬 연결 결과 반환
        }

        private void Initialize(FlightEnemy life, FlightStoryEnemyProfile definition, FlightThreatPool sharedPool, FlightPilotVitals target, Transform stageAnchor, Vector3 localSpawn) // 현지 출현 처리
        {
            enemy = life; // 적 값 갱신
            profile = definition; // 설정 값 갱신
            rockLanded = profile.Id == "H-ROCK"; // 스토리 씬 연결 값 갱신
            pool = sharedPool; // 스토리 씬 연결 값 갱신
            pilot = target; // 조종사 값 갱신
            anchor = stageAnchor; // 스토리 씬 연결 값 갱신
            InstanceId = Guid.NewGuid().ToString("N"); // ID 값 갱신
            patterns = FlightStoryCombatProfiles.PatternsFor(profile.Id); // 스토리 씬 연결 값 갱신
            gauge = new FlightStoryGauge(profile.Gauge, Mathf.Max(1, patterns.Count), profile.IsNonlethal); // 게이지 값 갱신
            enteredAt = Time.time; // 스토리 씬 연결 값 갱신
            gauge.ProtectUntil(enteredAt + entrySeconds); // 진입 초 처리
            home = entryStart = World(anchor, localSpawn); // 스토리 씬 연결 값 갱신
            transform.SetPositionAndRotation(home, Yaw(anchor) * Quaternion.Euler(0f, 180f, 0f)); // 스토리 씬 연결 처리
            previousPilot = pilot.transform.position; // 조종사 값 갱신
            enemy.ConfigureStoryCombat(this, definition); // 전투 처리
            enemy.Defeated += OnEnemyDefeated; // 적 값 갱신
            foreach (FlightWeakPoint old in GetComponentsInChildren<FlightWeakPoint>(true)) // 좌표 순회
                old.gameObject.SetActive(false); // 활성 처리
            combatShapes = GetComponents<Collider>(); // 전투 값 갱신
            foreach (Collider shape in combatShapes) // 전투 순회
            {
                shape.enabled = true; // 스토리 씬 연결 값 갱신
                if (shape is SphereCollider sphere) // 스토리 씬 연결 조건 확인
                {
                    sphere.radius = profile.Radius; // 반경 값 갱신
                    sphere.center = Vector3.zero; // 스토리 씬 연결 값 갱신
                }
            }
            if (combatShapes.Length == 0) // 전투 조건 확인
            {
                SphereCollider sphere = gameObject.AddComponent<SphereCollider>(); // 스토리 씬 연결 값 구성
                sphere.radius = profile.Radius; // 반경 값 갱신
                combatShapes = new Collider[] { sphere }; // 전투 값 갱신
            }
            gameObject.layer = 9; // 스토리 씬 연결 값 갱신
            CreatePresentation(); // 스토리 씬 연결 처리
            SetDefaultRetreat(localSpawn); // 현지 출현 처리
        }

        private void CreatePresentation() // 스토리 씬 연결 처리
        {
            var lineObject = new GameObject("StoryDirectionWarning"); // 스토리 씬 연결 값 구성
            lineObject.transform.SetParent(transform, false); // 스토리 씬 연결 처리
            warning = lineObject.AddComponent<LineRenderer>(); // 예고 값 갱신
            warning.useWorldSpace = true; // 예고 값 갱신
            warning.positionCount = 2; // 개수 값 갱신
            warning.startWidth = warning.endWidth = 0.12f; // 시작 값 갱신
            warning.startColor = warning.endColor = new Color(1f, 0.65f, 0.1f, 0.85f); // 시작 값 갱신
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"); // 스토리 씬 연결 값 구성
            if (shader != null) // 스토리 씬 연결 조건 확인
            {
                warningMaterial = new Material(shader); // 예고 값 갱신
                warningMaterial.SetColor("_BaseColor", new Color(1f, 0.65f, 0.1f)); // 예고 처리
                warning.sharedMaterial = warningMaterial; // 예고 값 갱신
            }
            warning.enabled = false; // 예고 값 갱신
            if (patterns.Count > 0) // 개수 조건 확인
            {
                weakPoint = GameObject.CreatePrimitive(PrimitiveType.Sphere); // 좌표 값 갱신
                weakPoint.name = "StoryWeakPoint"; // 좌표 값 갱신
                weakPoint.transform.SetParent(transform, false); // 좌표 처리
                weakPoint.transform.localPosition = Vector3.up * profile.Radius; // 현지 값 갱신
                weakPoint.transform.localScale = Vector3.one * 0.7f; // 현지 값 갱신
                weakPoint.layer = 9; // 좌표 값 갱신
                if (warningMaterial != null) // 예고 조건 확인
                    weakPoint.GetComponent<Renderer>().sharedMaterial = warningMaterial; // 예고 값 구성
                weakPoint.AddComponent<FlightWeakPoint>().Configure(enemy, 0.5f); // 적 처리
                weakPoint.SetActive(false); // 활성 처리
            }
            if (profile.Id == "H-ROCK") // ID 조건 확인
            {
                Transform model = transform.Find("Model"); // 스토리 씬 연결 값 구성
                if (model != null) // 스토리 씬 연결 조건 확인
                    model.gameObject.SetActive(false); // 활성 처리
                var rubble = GameObject.CreatePrimitive(PrimitiveType.Sphere); // 유형 값 구성
                rubble.name = "StoryRock"; // 스토리 씬 연결 값 갱신
                rubble.transform.SetParent(transform, false); // 스토리 씬 연결 처리
                rubble.transform.localScale = Vector3.one * profile.Radius * 2f; // 현지 값 갱신
                Destroy(rubble.GetComponent<Collider>()); // 스토리 씬 연결 처리
                Renderer original = enemy.GetComponentInChildren<Renderer>(true); // 적 값 구성
                if (original != null) // 스토리 씬 연결 조건 확인
                    rubble.GetComponent<Renderer>().sharedMaterial = original.sharedMaterial; // 스토리 씬 연결 값 구성
            }
        }

        public void SetAttackEnabled(bool enabled) // 공격 처리
        {
            if (attackEnabled == enabled || stopped || suppressed || HasExited || retreating) // 존재 조건 확인
                return; // 현재 처리 종료
            attackEnabled = enabled; // 공격 값 갱신
            if (!enabled) // 스토리 씬 연결 조건 확인
            {
                clock.Stop(); // 임무 시계 처리
                chargeStarted = false; // 스토리 씬 연결 값 갱신
                returning = (transform.position - home).sqrMagnitude > 0.001f; // 스토리 씬 연결 값 갱신
                ShowWeak(false); // 스토리 씬 연결 처리
                if (warning != null) // 예고 조건 확인
                    warning.enabled = false; // 예고 값 갱신
            }
        }

        public void SetEntryRoute(Vector3 localCombatPoint, float seconds) // 현지 전투 좌표 처리
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 1.5f || Time.time > enteredAt + entrySeconds) // 진입 초 조건 확인
                return; // 현재 처리 종료
            home = World(anchor, localCombatPoint); // 스토리 씬 연결 값 갱신
            entrySeconds = seconds; // 진입 초 값 갱신
            gauge.ProtectUntil(enteredAt + seconds); // 초 처리
        }

        public void SetRetreatRoute(Vector3 localTarget, float seconds) // 현지 대상 처리
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds <= 0f || !Finite(localTarget)) // 현지 대상 조건 확인
                return; // 현재 처리 종료
            retreatLocalTarget = localTarget; // 퇴각 현지 대상 값 갱신
            retreatSeconds = seconds; // 퇴각 초 값 갱신
            retreatConfigured = true; // 퇴각 값 갱신
        }

        public void ConfigureRock(bool falling, float localLandingY) // 현지 처리
        {
            if (profile == null || profile.Id != "H-ROCK" || suppressed || float.IsNaN(localLandingY) || float.IsInfinity(localLandingY)) // 현지 조건 확인
                return; // 현재 처리 종료
            rockLandingY = localLandingY; // 스토리 씬 연결 값 갱신
            rockLanded = !falling; // 스토리 씬 연결 값 갱신
            rockHit = false; // 피격 값 갱신
            rockTelegraphUntil = Mathf.Max(enteredAt + entrySeconds, Time.time + 2f); // 스토리 씬 연결 값 갱신
            if (warning != null) // 예고 조건 확인
                warning.enabled = false; // 예고 값 갱신
        }

        public void BeginRetreat() // 시작 퇴각 처리
        {
            if (HasExited || retreating || enemy == null || (!profile.IsNonlethal && enemy.Health <= 0)) // 체력 조건 확인
                return; // 현재 처리 종료
            StopCombat(); // 전투 처리
            // Karden remains on site until the director supplies the rescue route.
            if (profile.Id == "B-KARDEN" && !retreatConfigured) // 퇴각 조건 확인
                return; // 현재 처리 종료
            retreating = true; // 스토리 씬 연결 값 갱신
            retreatStart = transform.position; // 퇴각 시작 값 갱신
            retreatStarted = Time.time; // 퇴각 값 갱신
        }

        public void StopCombat() // 전투 처리
        {
            stopped = true; // 스토리 씬 연결 값 갱신
            attackEnabled = false; // 공격 값 갱신
            retreating = false; // 스토리 씬 연결 값 갱신
            chargeStarted = returning = false; // 스토리 씬 연결 값 갱신
            clock.Stop(); // 임무 시계 처리
            ShowWeak(false); // 스토리 씬 연결 처리
            if (warning != null) // 예고 조건 확인
                warning.enabled = false; // 예고 값 갱신
            if (combatShapes != null) // 전투 조건 확인
            foreach (Collider shape in combatShapes) // 전투 순회
            if (shape != null) // 스토리 씬 연결 조건 확인
                shape.enabled = false; // 스토리 씬 연결 값 갱신
            if (pool != null) // 스토리 씬 연결 조건 확인
                pool.ReturnStoryOwner(this); // 스토리 씬 연결 처리
        }

        internal int ResolveHealth(int damage) // 피해 처리
        {
            if (stopped || retreating || HasExited || gauge == null || NeedsAttackPreview && !HasAttackPreview) // 현재 전투의 공격 방향 확인 전 조기 저지 방지
                return GaugeHealth; // 게이지 체력 결과 반환
            float multiplier = profile.Id == "B-RAY" && gauge.Phase == 1 && clock.Stage != FlightStoryAttackStage.Recovery ? 0.5f : 1f; // 공격 구간 값 구성
            FlightStoryHitResult result = gauge.Apply(damage, Time.time, multiplier); // 피격 결과 값 구성
            if (result.PhaseChanged) // 단계 조건 확인
            {
                pool.ReturnStoryOwner(this); // 스토리 씬 연결 처리
                clock.Stop(); // 임무 시계 처리
                ShowWeak(false); // 스토리 씬 연결 처리
                warning.enabled = false; // 예고 값 갱신
                chargeStarted = false; // 스토리 씬 연결 값 갱신
                returning = (transform.position - home).sqrMagnitude > 0.001f; // 스토리 씬 연결 값 갱신
            }
            return gauge.Health; // 체력 결과 반환
        }

        internal void OnSuppressed() // 스토리 씬 연결 처리
        {
            if (suppressed) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            suppressed = true; // 스토리 씬 연결 값 갱신
            StopCombat(); // 전투 처리
            Suppressed?.Invoke(this); // 스토리 씬 연결 처리
            if (profile.Id == "H-ROCK") // ID 조건 확인
                gameObject.SetActive(false); // 활성 처리
        }

        private void OnEnemyDefeated(FlightEnemy value) // 값 처리
        {
            StopCombat(); // 전투 처리
            Defeated?.Invoke(this); // 스토리 씬 연결 처리
        }

        private void Update() // 스토리 씬 연결 처리
        {
            if (profile == null || Time.timeScale == 0f) // 시각 조건 확인
                return; // 현재 처리 종료
            float now = Time.time; // 시각 값 구성
            if (retreating) // 스토리 씬 연결 조건 확인
            {
                Vector3 target = World(anchor, retreatLocalTarget); // 퇴각 현지 대상 값 구성
                float progress = Mathf.Clamp01((now - retreatStarted) / retreatSeconds); // 퇴각 초 값 구성
                Vector3 next = Vector3.Lerp(retreatStart, target, progress); // 퇴각 시작 값 구성
                if (!PathClear(transform.position, next, profile.Radius)) // 반경 조건 확인
                {
                    retreatStarted += Time.deltaTime; // 퇴각 값 갱신
                    return; // 현재 처리 종료
                }
                transform.position = next; // 스토리 씬 연결 값 갱신
                // Arrival is physical evidence; the director owns the separate outside-area hold.
                if (now >= retreatStarted + retreatSeconds) // 퇴각 초 조건 확인
                {
                    HasExited = true; // 존재 값 갱신
                    retreating = false; // 스토리 씬 연결 값 갱신
                    Exited?.Invoke(this); // 스토리 씬 연결 처리
                    gameObject.SetActive(false); // 활성 처리
                }
                return; // 현재 처리 종료
            }
            if (!CanThreaten || pilot == null || pilot.IsDefeated) // 조종사 조건 확인
            {
                if (pilot != null && pilot.IsDefeated) // 조종사 조건 확인
                    StopCombat(); // 전투 처리
                return; // 현재 처리 종료
            }
            if (now < enteredAt + entrySeconds) // 진입 초 조건 확인
            {
                Vector3 next = Vector3.Lerp(entryStart, home, Mathf.Clamp01((now - enteredAt) / entrySeconds)); // 진입 초 값 구성
                if (PathClear(transform.position, next, profile.Radius)) // 반경 조건 확인
                    transform.position = next; // 스토리 씬 연결 값 갱신
                previousPilot = pilot.transform.position; // 조종사 값 갱신
                return; // 현재 처리 종료
            }
            if (returning) // 스토리 씬 연결 조건 확인
            {
                if (now >= rootedUntil) // 현재 시각 조건 확인
                {
                    Vector3 next = Vector3.MoveTowards(transform.position, home, profile.Speed * Time.deltaTime); // 경과량 시각 값 구성
                    if (PathClear(transform.position, next, profile.Radius)) // 반경 조건 확인
                        transform.position = next; // 스토리 씬 연결 값 갱신
                    returning = (transform.position - home).sqrMagnitude > 0.001f; // 스토리 씬 연결 값 갱신
                }
                previousPilot = pilot.transform.position; // 조종사 값 갱신
                return; // 현재 처리 종료
            }
            if (!attackEnabled || now + 0.00001f < gauge.ProtectedUntil) // 보호 조건 확인
            {
                previousPilot = pilot.transform.position; // 조종사 값 갱신
                return; // 현재 처리 종료
            }
            if (profile.Id == "H-ROCK") // ID 조건 확인
            {
                UpdateRock(now); // 현재 시각 처리
                previousPilot = pilot.transform.position; // 조종사 값 갱신
                return; // 현재 처리 종료
            }
            Vector3 beforeCharge = transform.position; // 스토리 씬 연결 값 구성
            bool charging = UpdateCharge(now); // 현재 시각 값 구성
            if (charging) // 스토리 씬 연결 조건 확인
                Contact(beforeCharge, transform.position, 15); // 스토리 씬 연결 처리
            if (!CanThreaten) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            clock.Advance(now); // 현재 시각 처리
            ShowWeak(patterns.Count > 0 && clock.IsWeak(now)); // 현재 시각 처리
            if (clock.Stage == FlightStoryAttackStage.Recovery && chargeStarted) // 공격 구간 조건 확인
            {
                chargeStarted = false; // 스토리 씬 연결 값 갱신
                returning = (transform.position - home).sqrMagnitude > 0.001f; // 스토리 씬 연결 값 갱신
            }
            if (clock.Stage == FlightStoryAttackStage.Idle && now >= nextCycle) // 공격 구간 조건 확인
            {
                currentPattern = patterns.Count > 0 ? patterns[gauge.Phase - 1] : OrdinaryCycle(); // 현재 패턴 값 갱신
                Vector3 targetDirection = pilot.transform.position - transform.position; // 접근 개체와 조종사 사이의 실제 조준 방향
                lockedDirection = (UseSpatialAim ? targetDirection : Vector3.ProjectOnPlane(targetDirection, Vector3.up)).normalized; // 지정 직선탄만 실제 고도를 포함한 고정 조준
                if (lockedDirection.sqrMagnitude < 0.0001f) // 스토리 씬 연결 조건 확인
                    lockedDirection = Yaw(anchor) * Vector3.back; // 스토리 씬 연결 값 갱신
                lockedOrigin = patterns.Count > 0 ? World(anchor, new Vector3(0f, 4f, 44f)) + (transform.position - home) : transform.position; // 출처 값 갱신
                if (!AttackRouteClear(currentPattern)) // 공격 경로 클리어 조건 확인
                {
                    nextCycle = now + 0.1f; // 다음 값 갱신
                    return; // 현재 처리 종료
                }
                clock.Start(currentPattern, now); // 현재 패턴 처리
                chargeOrigin = transform.position; // 출처 값 갱신
                chargeElapsed = 0f; // 경과 시간 값 갱신
                chargeStarted = false; // 스토리 씬 연결 값 갱신
                nextCycle = now + profile.Period; // 다음 값 갱신
                warning.SetPosition(0, lockedOrigin); // 출처 처리
                float warningDistance = GuardRightLane ? ChargeDistance(currentPattern) : currentPattern.Geometry == FlightStoryGeometry.Charge ? 28f : 32f; // 제한한 실제 돌진 거리의 예고 길이
                warning.SetPosition(1, lockedOrigin + lockedDirection * warningDistance); // 확정된 사격·돌진 예고 끝점
                HasAttackPreview = true; // 실제 공격 경로를 검사해 예고 방향을 표시한 개체
            }
            warning.enabled = clock.Stage == FlightStoryAttackStage.Telegraph; // 예고 값 갱신
            if (clock.IsReady(now)) // 현재 시각 조건 확인
            {
                IReadOnlyList<FlightStoryShotPlan> plans = patterns.Count > 0 ? FlightStoryPatternRules.Build(currentPattern, clock.Burst) : FlightStoryPatternRules.BuildOrdinary(profile); // 패턴 규칙 값 구성
                bool accepted = plans.Count == 0 || Fire(plans); // 개수 값 구성
                if (accepted) // 스토리 씬 연결 조건 확인
                    clock.AcceptBurst(now); // 현재 시각 처리
                else // 기본 조건 분기
                    clock.RefuseBurst(now); // 현재 시각 처리
            }
            bool ordinaryContact = patterns.Count == 0 && profile.Id != "E-CHARGE" && profile.Id != "E-ARCHIVE" && profile.Id != "E-EEL"; // 접촉 피해가 지정된 일반 개체 확인
            if (ordinaryContact || (profile.Id == "B-RAY" && clock.Stage != FlightStoryAttackStage.Telegraph)) // 공격 구간 조건 확인
                Contact(transform.position, transform.position, 15); // 스토리 씬 연결 처리
            previousPilot = pilot.transform.position; // 조종사 값 갱신
        }

        private FlightStoryPatternProfile OrdinaryCycle() // 패턴 설정 처리
        {
            bool charge = profile.Id == "E-CHARGE" || profile.Id == "E-ARCHIVE"; // ID 값 구성
            float active = charge ? 24f / profile.Speed : 0f; // 설정 값 구성
            return new FlightStoryPatternProfile // 패턴 설정 결과 반환
            {
                Id = profile.Id, // ID 값 갱신
                BossId = profile.Id, // ID 값 갱신
                Phase = 1, // 단계 값 갱신
                Telegraph = GuardRightLane && !VisibleToPilot() ? Mathf.Max(1.5f, profile.Telegraph) : profile.Telegraph, // 화면 밖 돌진의 긴 방향 예고
                Bursts = 1, // 스토리 씬 연결 값 갱신
                Count = charge ? 0 : 1, // 개수 값 갱신
                Speed = profile.Speed, // 스토리 씬 연결 값 갱신
                Damage = profile.Damage, // 피해 값 갱신
                ActiveSeconds = active, // 활성 초 값 갱신
                RecoverySeconds = charge ? 1.3f : Mathf.Max(0f, profile.Period - profile.Telegraph), // 초 값 갱신
                Geometry = charge ? FlightStoryGeometry.Charge : FlightStoryGeometry.Aimed // 스토리 씬 연결 값 갱신
            };
        }

        private bool Fire(IReadOnlyList<FlightStoryShotPlan> plans) // 계획 처리
        {
            var shots = new List<FlightStoryThreatShot>(plans.Count); // 개수 값 구성
            foreach (FlightStoryShotPlan plan in plans) // 계획 순회
            {
                Vector3 position = lockedOrigin + Yaw(anchor) * Vector3.right * plan.MuzzleX; // 계획 값 구성
                Vector3 direction = lockedDirection; // 스토리 씬 연결 값 구성
                if (plan.Axis == FlightStoryAimAxis.ForwardCrossing) // 계획 조건 확인
                    direction = (lockedOrigin + lockedDirection * 14f - position).normalized; // 스토리 씬 연결 값 갱신
                else if (plan.Axis == FlightStoryAimAxis.LocalCrossing) // 현지 조건 확인
                    direction = (World(anchor, new Vector3(0f, 4f, 30f)) - position).normalized; // 스토리 씬 연결 값 갱신
                Quaternion basis = Quaternion.LookRotation(direction, Vector3.up); // 스토리 씬 연결 값 구성
                Vector3 spread = plan.Cone > 0f // 계획 값 구성
                    ? Quaternion.AngleAxis(plan.Roll, Vector3.forward) * (Quaternion.AngleAxis(plan.Cone, Vector3.up) * Vector3.forward) // 계획 처리
                    : Quaternion.Euler(plan.Pitch, plan.Yaw, 0f) * Vector3.forward; // 계획 처리
                shots.Add(new FlightStoryThreatShot { Position = position, Direction = basis * spread, Plan = plan, Owner = this, CanAbsorb = profile.ControlPercent > 0 }); // 설정 값 구성
            }
            return pool.TryFireStoryBurst(shots); // 발사 묶음 결과 반환
        }

        private bool UpdateCharge(float now) // 현재 시각 처리
        {
            if (currentPattern == null || clock.Stage != FlightStoryAttackStage.Active || clock.Burst == 0) // 공격 구간 조건 확인
                return false; // 현재 조건 불충족
            bool charge = currentPattern.Geometry == FlightStoryGeometry.Charge; // 현재 패턴 값 구성
            bool delayed = currentPattern.Geometry == FlightStoryGeometry.FanCharge; // 현재 패턴 값 구성
            if (!charge && !delayed) // 스토리 씬 연결 조건 확인
                return false; // 현재 조건 불충족
            if (delayed && now < clock.AttackStarted + 1.1d) // 공격 조건 확인
                return false; // 현재 조건 불충족
            float distance = ChargeDistance(currentPattern); // 실제 중앙 보호 경계로 제한한 돌진 거리
            float speed = patterns.Count == 0 ? profile.Speed : 14f; // 설정 값 구성
            chargeStarted = true; // 스토리 씬 연결 값 갱신
            if (now < rootedUntil) // 현재 시각 조건 확인
            {
                clock.Delay(Time.deltaTime); // 경과량 시각 처리
                return false; // 현재 조건 불충족
            }
            if (chargeElapsed * speed >= distance) // 경과 시간 조건 확인
                return false; // 현재 조건 불충족
            chargeElapsed = Mathf.Clamp((float)(now - clock.AttackStarted) - (delayed ? 1.1f : 0f), 0f, distance / speed); // 경과 시간 값 갱신
            Vector3 next = chargeOrigin + lockedDirection * (chargeElapsed * speed); // 경과 시간 값 구성
            if (!InsideArena(next) || !PathClear(transform.position, next, profile.Radius)) // 반경 조건 확인
                return false; // 현재 조건 불충족
            transform.position = next; // 스토리 씬 연결 값 갱신
            return true; // 현재 조건 충족
        }

        private void UpdateRock(float now) // 현재 시각 처리
        {
            if (rockLanded) // 스토리 씬 연결 조건 확인
                return; // 현재 처리 종료
            Vector3 bottom = World(anchor, new Vector3(Local(transform.position).x, rockLandingY, Local(transform.position).z)); // 현지 값 구성
            warning.enabled = now < rockTelegraphUntil; // 예고 값 갱신
            warning.SetPosition(0, transform.position); // 예고 처리
            warning.SetPosition(1, bottom); // 예고 처리
            if (warning.enabled) // 예고 조건 확인
                return; // 현재 처리 종료
            Vector3 before = transform.position; // 스토리 씬 연결 값 구성
            float step = profile.Speed * Time.deltaTime; // 경과량 시각 값 구성
            if (Physics.SphereCast(before, profile.Radius, Vector3.down, out RaycastHit hit, step, 1 << 8, QueryTriggerInteraction.Ignore)) // 발동 조건 조건 확인
            {
                transform.position = before + Vector3.down * hit.distance; // 스토리 씬 연결 값 갱신
                rockLanded = true; // 스토리 씬 연결 값 갱신
            }
            else // 기본 조건 분기
            {
                Vector3 next = Vector3.MoveTowards(before, bottom, step); // 다음 값 구성
                transform.position = next; // 스토리 씬 연결 값 갱신
                rockLanded = (next - bottom).sqrMagnitude < 0.001f; // 스토리 씬 연결 값 갱신
            }
            rockHit |= Contact(before, transform.position, 10, !rockHit); // 조종사 피격과 별도로 계속 확인하는 지지부 접촉
        }

        private bool Contact(Vector3 from, Vector3 to, int damage, bool checkPilot = true) // 접촉 경로와 독립 대상의 피해
        {
            if (!CanThreaten) // 스토리 씬 연결 조건 확인
                return false; // 현재 조건 불충족
            float radius = profile.Id == "H-ROCK" ? 1.2f : profile.Radius; // 후속 낙석 위험 면적과 기존 개체 반경
            ContactSweep?.Invoke(this, from, to, radius, damage); // 보호 대상의 실제 접촉 피해
            if (!checkPilot || !CanThreaten) // 이미 피해를 준 조종사 또는 중단 상태 확인
                return false; // 현재 조건 불충족
            bool near = false, awarded = true; // 스토리 씬 연결 값 구성
            return pilot.ResolveThreat(from - previousPilot, to - pilot.transform.position, radius, damage, ref near, ref awarded); // 조종사의 해당 위험 반경 판정
        }

        internal bool TryKnockback(Vector3 direction, float distance) // 스토리 씬 연결 처리
        {
            if (!CanThreaten || profile.ControlPercent <= 0 || !Finite(direction) || float.IsNaN(distance) || float.IsInfinity(distance) || distance <= 0f || direction.sqrMagnitude < 0.0001f) // 설정 조건 확인
                return false; // 현재 조건 불충족
            Vector3 delta = direction.normalized * (distance * profile.ControlPercent / 100f); // 설정 값 구성
            if (Physics.SphereCast(transform.position, profile.Radius, delta.normalized, out RaycastHit hit, delta.magnitude, 1 << 8, QueryTriggerInteraction.Ignore)) // 발동 조건 조건 확인
                delta = delta.normalized * Mathf.Max(0f, hit.distance - 0.01f); // 경과량 값 갱신
            Vector3 local = Local(transform.position + delta); // 경과량 값 구성
            float radius = profile.Radius; // 반경 값 구성
            local = new Vector3(Mathf.Clamp(local.x, -36f + radius, 36f - radius), Mathf.Clamp(local.y, -8f + radius, 24f - radius), Mathf.Clamp(local.z, -20f + radius, 80f - radius)); // 현지 값 갱신
            delta = World(anchor, local) - transform.position; // 경과량 값 갱신
            transform.position += delta; // 스토리 씬 연결 값 갱신
            home += delta; // 스토리 씬 연결 값 갱신
            entryStart += delta; // 진입 시작 값 갱신
            chargeOrigin += delta; // 출처 값 갱신
            // Control never changes retreat targets, gauge state, or encounter resolution.
            return true; // 현재 조건 충족
        }

        internal bool TryRoot(float duration) // 지속 시간 처리
        {
            if (!CanThreaten || profile.ControlPercent <= 0 || float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0f) // 지속 시간 조건 확인
                return false; // 현재 조건 불충족
            rootedUntil = Mathf.Max(rootedUntil, Time.time + duration * profile.ControlPercent / 100f); // 스토리 씬 연결 값 갱신
            return true; // 현재 조건 충족
        }

        private bool AttackRouteClear(FlightStoryPatternProfile pattern) // 공격 경로 클리어 처리
        {
            if (pattern.Geometry == FlightStoryGeometry.Charge || pattern.Geometry == FlightStoryGeometry.FanCharge) // 패턴 조건 확인
            {
                float distance = ChargeDistance(pattern); // 지정 경계에서 멈추는 고정 돌진 길이
                Vector3 end = transform.position + lockedDirection * distance; // 종료 값 구성
                return InsideArena(end) && PathClear(transform.position, end, profile.Radius); // 반경 결과 반환
            }
            return true; // 현재 조건 충족
        }

        private float ChargeDistance(FlightStoryPatternProfile pattern) // 실제 접근 경계의 고정 직선 구간
        {
            float nominal = patterns.Count == 0 ? 24f : pattern.Geometry == FlightStoryGeometry.FanCharge ? 21f : 28f; // 카탈로그의 패턴별 기본 돌진 거리
            if (!GuardRightLane) // 제한이 없는 기존 전투의 거리
            {
                return nominal; // 기존 전투의 원문 거리 유지
            }
            float horizontal = (Quaternion.Inverse(Yaw(anchor)) * lockedDirection).x; // 중앙으로 향하는 지역 좌표 성분
            Vector3 origin = clock.Stage == FlightStoryAttackStage.Idle ? transform.position : chargeOrigin; // 예고 전과 실제 돌진의 고정 시작 위치
            float right = Local(origin).x - 12f - profile.Radius; // 시전 구역과 개체 반경을 뺀 여유 거리
            return horizontal < -.0001f ? Mathf.Clamp(right / -horizontal, 0f, nominal) : nominal; // 중앙 보호 경계 밖에서 멈추는 직선 거리
        }

        private bool VisibleToPilot() // 실제 비행 카메라의 방향 예고 가시 여부
        {
            Camera view = Camera.main; // 플레이 중인 기본 비행 카메라
            if (view == null) // 화면 방향을 얻을 수 없는 상태
            {
                return false; // 긴 방향 예고에 사용하는 안전한 화면 밖 판정
            }
            Vector3 viewport = view.WorldToViewportPoint(transform.position); // 실제 화면에서 돌진 개체가 차지하는 위치
            return viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f; // 조종사 화면 안의 가시 위치
        }

        private void SetDefaultRetreat(Vector3 spawn) // 출현 처리
        {
            retreatLocalTarget = new Vector3(spawn.x < 0f ? -34f : 34f, 20f, 76f); // 퇴각 현지 대상 값 갱신
            if (profile.Id == "B-PROLOGUE") // ID 조건 확인
            {
                retreatLocalTarget = new Vector3(24, 16, 76); // 퇴각 현지 대상 값 갱신
                retreatSeconds = 5f; // 퇴각 초 값 갱신
            }
            else if (profile.Id == "B-RAY") // ID 조건 확인
            {
                retreatLocalTarget = new Vector3(-24, 14, 76); // 퇴각 현지 대상 값 갱신
                retreatSeconds = 4f; // 퇴각 초 값 갱신
            }
            else if (profile.Id == "B-VARKAN") // ID 조건 확인
            {
                retreatLocalTarget = spawn + Vector3.forward * 24f; // 퇴각 현지 대상 값 갱신
                retreatSeconds = 6f; // 퇴각 초 값 갱신
            }
            else if (profile.Id == "B-RESONANCE") // ID 조건 확인
            {
                retreatLocalTarget = spawn + Vector3.forward * 32f; // 퇴각 현지 대상 값 갱신
                retreatSeconds = 8f; // 퇴각 초 값 갱신
            }
            else if (profile.Id == "E-EEL") // ID 조건 확인
                retreatLocalTarget = new Vector3(24, 4, 40); // 퇴각 현지 대상 값 갱신
            else if (profile.Id == "E-EAGLE") // ID 조건 확인
                retreatLocalTarget = new Vector3(-28, 12, 56); // 퇴각 현지 대상 값 갱신
            else if (profile.Id == "E-ARCHIVE") // ID 조건 확인
                retreatLocalTarget = new Vector3(24, 0, 36); // 퇴각 현지 대상 값 갱신
        }

        private void ShowWeak(bool open) // 스토리 씬 연결 처리
        {
            if (weakPoint != null) // 좌표 조건 확인
                weakPoint.SetActive(open); // 활성 처리
        }
        private static bool Finite(Vector3 value) => !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.x) && !float.IsInfinity(value.y) && !float.IsInfinity(value.z); // 값 결과 선택
        private static Quaternion Yaw(Transform value) => Quaternion.Euler(0f, value == null ? 0f : value.eulerAngles.y, 0f); // 값 결과 선택
        private static Vector3 World(Transform value, Vector3 local) => (value == null ? Vector3.zero : value.position) + Yaw(value) * local; // 현지 결과 선택
        private Vector3 Local(Vector3 world) => Quaternion.Inverse(Yaw(anchor)) * (world - (anchor == null ? Vector3.zero : anchor.position)); // 현지 결과 선택
        private bool InsideArena(Vector3 world) // 전장 처리
        {
            Vector3 value = Local(world); // 현지 값 구성
            return value.x >= -36f + profile.Radius && value.x <= 36f - profile.Radius && value.y >= -8f + profile.Radius && value.y <= 24f - profile.Radius && value.z >= -20f + profile.Radius && value.z <= 80f - profile.Radius; // 반경 결과 반환
        }
        private static bool PathClear(Vector3 start, Vector3 end, float radius) // 반경 처리
        {
            Vector3 offset = end - start; // 시작 값 구성
            return offset.sqrMagnitude < 0.000001f || !Physics.SphereCast(start, radius, offset.normalized, out _, offset.magnitude, 1 << 8, QueryTriggerInteraction.Ignore); // 발동 조건 결과 반환
        }

        private void OnDisable() // 스토리 씬 연결 처리
        {
            if (profile != null) // 설정 조건 확인
                StopCombat(); // 전투 처리
        }
        private void OnDestroy() // 스토리 씬 연결 처리
        {
            if (enemy != null) // 적 조건 확인
                enemy.Defeated -= OnEnemyDefeated; // 적 값 갱신
            if (pool != null) // 스토리 씬 연결 조건 확인
                pool.ReturnStoryOwner(this); // 스토리 씬 연결 처리
            if (warningMaterial != null) // 예고 조건 확인
                Destroy(warningMaterial); // 예고 처리
        }
    }
}
