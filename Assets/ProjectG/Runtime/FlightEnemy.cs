using UnityEngine; // 마물 모델과 3차원 위치
using UnityEngine.UI; // 제작 체력 이미지의 현재 길이

namespace ProjectG // 프로젝트 게임 영역
{
    [DisallowMultipleComponent] // 마물당 하나의 피격·표현 상태
    public sealed class FlightEnemy : MonoBehaviour // 시험 마물의 체력과 비행 표현
    {
        [SerializeField, Min(1)] private int maxHealth = 80; // 일반 마물의 시험 체력
        [SerializeField, Min(0)] private int experienceReward = 12; // 처치 때 드롭할 경험치
        [SerializeField] private FlightLootTier lootTier; // 일반·중간·최종 보스의 강화 드롭 규칙
        [SerializeField] private bool elite; // 일반 마물 중 제어 저항이 있는 정예 여부
        [SerializeField, Min(0.05f)] private float displaySeconds = 2f; // 피격 후 체력 표시 시간
        [SerializeField] private Transform model; // 판정과 분리된 렌더 하이러키
        [SerializeField] private Transform leftWing; // 왼쪽 날개의 회전축
        [SerializeField] private Transform rightWing; // 오른쪽 날개의 회전축
        [SerializeField] private Transform tail; // 몸 뒤 꼬리의 회전축
        [SerializeField] private Renderer core; // 명중 효과가 표시되는 핵
        [SerializeField] private Canvas healthBar; // 처음에 숨겨진 월드 체력 이미지
        [SerializeField] private RawImage fill; // 제작한 붉은 체력 바
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor"); // URP 코어 발광 속성
        private const float HitPoseSeconds = 0.14f; // 피격 자세 길이
        private const float ShotPoseSeconds = 0.18f; // 발사 반동 길이
        internal const float WindupSeconds = 0.22f; // 발사 직전 준비 자세 길이
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor"); // 핵 표면색 속성
        private MaterialPropertyBlock properties; // 재질 복제 없는 피격 반응
        private Vector3 neutralPosition; // 날갯짓의 기본 높이
        private Quaternion modelRest; // 몸체 기본 방향
        private Quaternion leftRest; // 왼쪽 날개의 기준 회전
        private Quaternion rightRest; // 오른쪽 날개의 기준 회전
        private Quaternion tailRest; // 꼬리의 기준 회전
        private Color idleEmission; // 평상시 핵의 발광색
        private Color idleCoreColor; // 평상시 핵의 표면색
        private float idleWingSpeed; // 종류별 날갯짓 속도
        private float idleWingAngle; // 종류별 날갯짓 각도
        private FlightThreatPattern attackPattern; // 준비와 발사 자세의 패턴
        private FlightThreatPattern transitionPattern; // 새 페이즈 시각 신호
        private float attackCharge; // 발사 준비 자세의 진행률
        private float shotUntil; // 발사 반동의 종료 시각
        private float transitionUntil; // 페이즈 효과의 종료 시각
        private float transitionDuration; // 페이즈 효과의 전체 길이
        private Camera view; // 체력바가 향하는 실제 카메라
        private FlightFinalBoss phases; // 최종 보스의 피해 경계를 처리하는 컴포넌트
        private FlightStoryCombatant storyCombatant; // 승인된 이야기 전투에만 적용하는 별도 피해 경로
        private float fullWidth; // 전체 체력 표시의 원래 너비
        private Rect fullImage; // 생성 PNG의 실제 그림 범위
        private float visibleUntil; // 마지막 피격 후 표시 종료 시점
        private float flashUntil; // 짧은 코어 강조의 종료 시점
        private bool tinted; // 핵 표면색 복원 대기

        [SerializeField] private string defenseElement; // 기획 확인 후 지정할 방어 속성
        public string DefenseElement => defenseElement; // 미지정 시 중립 상성
        public int Health
        {
            get; private set;
        } // 현재 마물의 시험 체력
        public int MaxHealth => maxHealth; // 보스 HUD가 참조하는 최대값
        public int ExperienceReward => experienceReward; // 처치한 적의 경험치 보상
        public FlightLootTier LootTier => lootTier; // 현재 적의 강화 출처
        public bool IsElite => lootTier == FlightLootTier.Normal && elite; // 보스와 구분한 정예 마물
        public bool IsCombatTarget => isActiveAndEnabled && Health > 0 && (storyCombatant == null || storyCombatant.CanThreaten); // 전투 대상 결과 선택
        public event System.Action<FlightEnemy> Defeated; // 실제 처치와 드롭 정보

        private void Awake() // 편집된 모델과 이미지의 기준 상태 보관
        {
            properties = new MaterialPropertyBlock(); // 런타임 메인 스레드에서 재질 속성 생성
            TryGetComponent(out phases); // 최종 보스에서만 체력 경계 적용
            TryGetComponent(out storyCombatant); // 스토리 실행 처리
            neutralPosition = model.localPosition; // 비행 애니메이션 시작 높이
            modelRest = model.localRotation; // 몸체의 원래 회전
            FlightThreatPattern opening = TryGetComponent(out FlightEnemyRoute route) ? route.OpeningPattern : FlightThreatPattern.Aimed; // 일반 적의 기본 외형과 비행 유형
            (idleWingSpeed, idleWingAngle) = lootTier switch // 보스와 일반 적의 날갯짓 구분
            {
                FlightLootTier.FinalBoss => (3.4f, 11f), // 갑각형 보스의 느린 지느러미
                FlightLootTier.MidBoss => (5.2f, 19f), // 조류형 보스의 큰 날갯짓
                _ when opening == FlightThreatPattern.Fan => (5.8f, 17f), // 가오리형 적의 넓은 날개 움직임
                _ when opening == FlightThreatPattern.Ring => (9.5f, 10f), // 뿔형 적의 좁고 빠른 날개 움직임
                _ => (8f, 22f) // 바늘부리형 적과 연습 표적의 짧은 날갯짓
            };
            leftRest = leftWing.localRotation; // 왼쪽 날개 초기 방향
            rightRest = rightWing.localRotation; // 오른쪽 날개 초기 방향
            tailRest = tail.localRotation; // 꼬리 초기 방향
            idleEmission = core.sharedMaterial.GetColor(Emission); // 코어의 평상시 발광
            idleCoreColor = core.sharedMaterial.GetColor(BaseColor); // 코어의 평상시 표면색
            fullWidth = fill.rectTransform.rect.width; // 붉은 체력 이미지 원래 너비
            fullImage = fill.uvRect; // 투명 패딩을 제외한 실제 PNG 영역
        }

        private void OnEnable() // 새로 등장했을 때 체력과 표시 초기화
        {
            Health = storyCombatant != null ? storyCombatant.GaugeHealth : maxHealth; // 같은 비살상 조우를 재활성화해도 게이지를 복제하지 않음
            visibleUntil = 0f; // 첫 피격 전 체력바 숨김
            flashUntil = 0f; // 이전 피격 반응 제거
            attackCharge = 0f; // 재등장 시 발사 준비 해제
            shotUntil = 0f; // 이전 발사 반동 제거
            transitionUntil = 0f; // 이전 페이즈 신호 제거
            model.localPosition = neutralPosition; // 등장할 때 몸체 위치 복원
            model.localRotation = modelRest; // 등장할 때 몸체 회전 복원
            leftWing.localRotation = leftRest; // 등장할 때 왼쪽 날개 복원
            rightWing.localRotation = rightRest; // 등장할 때 오른쪽 날개 복원
            tail.localRotation = tailRest; // 등장할 때 꼬리 복원
            RestoreCoreTint(); // 재등장한 코어 표면 복원
            UpdateFill(); // 전체 체력 표시 크기 복원
            healthBar.enabled = false; // 월드 체력 오버레이 처음에 숨김
        }

        public void ReceiveHit(int damage) // 탄환의 실제 마물 피격
        {
            if (damage <= 0 || Health <= 0) // 유효한 피해인지 확인
            {
                return; // 제로 피해로 체력바를 열지 않음
            }

            int nextHealth = Mathf.Max(0, Health - damage); // 단일 타격의 남은 체력
            if (storyCombatant != null) // 스토리 실행 조건 확인
            {
                nextHealth = storyCombatant.ResolveHealth(damage); // 다음 체력 값 갱신
            }
            else if (phases != null) // 최종 보스의 현재 전투 단계
            {
                nextHealth = phases.ResolveHealth(Health, nextHealth, maxHealth); // 페이즈 경계를 넘은 초과 피해 제한
            }
            if (nextHealth == Health) // 전환 무적으로 피해가 막힌 경우
            {
                return; // 피격 반응과 피해 추가 처리 생략
            }
            Health = nextHealth; // 실제로 반영한 마물 체력
            if (Health == 0) // 처치로 마물 활동이 끝난 상태
            {
                if (storyCombatant != null && storyCombatant.Profile.IsNonlethal) // 비살상 조건 확인
                {
                    visibleUntil = 0f; // 스토리 실행 값 갱신
                    healthBar.enabled = false; // 체력 값 갱신
                    UpdateFill(); // 스토리 실행 처리
                    storyCombatant.OnSuppressed(); // 스토리 실행 처리
                    return; // 현재 처리 종료
                }
                FlightEnemyDefeat.Play(core, lootTier); // 판정 종료 시점의 분리된 파편 연출
                FlightAudio.Play(FlightSfx.EnemyDown); // 실제로 끝난 마물 전투의 소리
                gameObject.SetActive(false); // 마물 모델과 피격 오브젝트 숨김
                Defeated?.Invoke(this); // 같은 처치에만 한 번 보상 지급
                return; // 처치 뒤 체력 표시 생략
            }

            visibleUntil = Time.time + displaySeconds; // 표시 시간 연장
            flashUntil = Time.time + HitPoseSeconds; // 실제 피해 반영 뒤 피격 자세 시간
            SetCoreTint(new Color(1f, 0.75f, 0.48f), 1f); // 피격 직후 핵 표면 강조
            UpdateFill(); // 실제 체력에 따라 생성 이미지 너비 변경
            healthBar.enabled = true; // 첫 피격부터 세계 체력바 표시
        }

        internal void ShowWindup(FlightThreatPattern pattern, float secondsToShot) // 예정된 발사의 준비 자세
        {
            attackPattern = pattern; // 예고할 실제 발사 종류
            attackCharge = 1f - Mathf.Clamp01(secondsToShot / WindupSeconds); // 실제 발사 시각까지의 자세 변화량
        }

        internal void ShowShot(FlightThreatPattern pattern, int fired) // 실제 발사 시도의 몸체 반동
        {
            attackCharge = 0f; // 완료한 발사의 준비 자세 해제
            if (fired > 0) // 실제로 생성한 적탄이 있는 경우
            {
                attackPattern = pattern; // 발사 반동의 색과 날개 기준
                shotUntil = Time.time + ShotPoseSeconds; // 발사 직후 자세 복원 시각
            }
        }

        internal void ShowPhaseTransition(FlightThreatPattern pattern, float endsAt, float duration) // 최종 보스의 실제 페이즈 전환 형태
        {
            attackCharge = 0f; // 이전 페이즈 발사 준비 종료
            shotUntil = 0f; // 이전 페이즈 발사 반동 제거
            transitionPattern = pattern; // 다음 패턴과 연결한 색
            transitionUntil = endsAt; // 실제 보호와 같은 종료 시각
            transitionDuration = duration; // 기존 페이즈 전환 길이
        }

        internal void ConfigureStoryCombat(FlightStoryCombatant owner, FlightStoryEnemyProfile profile) // 적 설정 처리
        {
            storyCombatant = owner; // 스토리 실행 값 갱신
            maxHealth = profile.Gauge; // 최대 체력 값 갱신
            experienceReward = profile.ExperienceReward; // 보상 값 갱신
            lootTier = profile.RewardClass == "MID" ? FlightLootTier.MidBoss : profile.RewardClass == "FINAL" ? FlightLootTier.FinalBoss : FlightLootTier.Normal; // 스토리 실행 값 갱신
            elite = profile.ControlPercent == 50; // 스토리 실행 값 갱신
        }

        private void LateUpdate() // 비행 모델과 체력바의 실제 화면 갱신
        {
            float now = Time.time; // 현재 전투 시간
            float beat = Mathf.Sin(now * idleWingSpeed); // 종류별 날갯짓 위상
            float windup = Mathf.SmoothStep(0f, 1f, attackCharge); // 공격 직전의 부드러운 준비 동작
            float shot = Mathf.Clamp01((shotUntil - now) / ShotPoseSeconds); // 발사 반동의 잔여 비율
            float hit = Mathf.Clamp01((flashUntil - now) / HitPoseSeconds); // 피격 반동의 잔여 비율
            float transition = now < transitionUntil ? 1f - (transitionUntil - now) / transitionDuration : 0f; // 실제 페이즈 전환 진행률
            float spread = Mathf.Sin(transition * Mathf.PI); // 전환 동안 한 번 크게 펼치는 날개
            float wingAngle = attackPattern == FlightThreatPattern.Fan || attackPattern == FlightThreatPattern.Ring ? 24f : 13f; // 좌우가 넓은 탄막의 날개 각도
            float flap = idleWingAngle * beat * (1f - windup * 0.6f) + wingAngle * windup - 14f * shot + 27f * spread; // 실제 날갯짓과 반동 합성
            model.localPosition = neutralPosition + new Vector3(0f, beat * 0.13f, 0.09f * windup - 0.16f * shot - 0.12f * hit); // 렌더 몸체의 발사·피격 이동
            model.localRotation = modelRest * Quaternion.Euler(11f * windup - 13f * shot - 9f * hit, 0f, 4f * hit); // 몸체의 준비·반동·피격 회전
            leftWing.localRotation = leftRest * Quaternion.Euler(0f, 0f, flap); // 왼쪽 날개의 동작
            rightWing.localRotation = rightRest * Quaternion.Euler(0f, 0f, -flap); // 오른쪽 날개의 동작
            tail.localRotation = tailRest * Quaternion.Euler(17f * shot, 12f * Mathf.Sin(now * 5f), 0f); // 꼬리의 평상시 흔들림과 발사 반동
            UpdateCoreTint(hit, windup, shot, spread); // 우선순위에 따른 핵 강조 갱신
            healthBar.enabled = now < visibleUntil; // 마지막 피격 후 일정 시간이 지나면 숨김
            if (healthBar.enabled) // 표시 중일 때 화면을 향함
            {
                view = view != null ? view : Camera.main; // 실제 비행 카메라 참조
                if (view != null) // 화면 카메라가 존재하는 씬
                {
                    healthBar.transform.rotation = view.transform.rotation; // 화면의 가로·세로 방향 유지
                }
            }
        }

        private void UpdateFill() // 현재 체력에 맞춘 직사각형 색상 이미지 길이
        {
            float portion = (float)Health / maxHealth; // 남은 체력 비율
            Rect cropped = fullImage; // 제작 PNG의 원래 투명 범위
            cropped.width *= portion; // 오른쪽을 잘라 체력 감소 표시
            fill.uvRect = cropped; // 원본을 늘이지 않는 실제 이미지 잘라내기
            fill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, fullWidth * portion); // 왼쪽 기준의 게이지 길이
        }

        private void UpdateCoreTint(float hit, float windup, float shot, float transition) // 피격·페이즈·공격의 핵 강조
        {
            if (hit > 0f) // 실제 피해 직후의 최우선 강조
            {
                SetCoreTint(new Color(1f, 0.75f, 0.48f), hit); // 피격으로 밝아진 핵의 색
            }
            else if (transition > 0f) // 다음 패턴으로 전환 중인 보스
            {
                SetCoreTint(PatternColor(transitionPattern), transition); // 다음 패턴 색으로 한 번 밝아지는 핵
            }
            else if (windup > 0f || shot > 0f) // 발사 준비와 실제 발사 직후
            {
                SetCoreTint(PatternColor(attackPattern), Mathf.Max(windup, shot)); // 공격 실루엣과 같은 시점의 핵 강조
            }
            else // 강조할 동작이 없는 상태
            {
                RestoreCoreTint(); // 움직임이 끝나면 원래 색 복원
            }
        }

        private static Color PatternColor(FlightThreatPattern pattern) // 적탄과 연결한 발사 준비 색
        {
            return pattern switch // 패턴별 핵의 색상
            {
                FlightThreatPattern.Fan => new Color(0.75f, 0.34f, 0.89f), // 부채탄의 보라색
                FlightThreatPattern.Ring => new Color(1f, 0.65f, 0.23f), // 고리탄의 금색
                FlightThreatPattern.Spiral => new Color(0.98f, 0.33f, 0.45f), // 나선탄의 적분홍색
                _ => new Color(0.19f, 0.85f, 0.72f) // 조준탄의 청록색
            };
        }

        private void SetCoreTint(Color tone, float strength) // 해당 마물만 강조하는 재질 속성
        {
            core.GetPropertyBlock(properties); // 현재 렌더러의 개별 속성 조회
            properties.SetColor(BaseColor, Color.Lerp(idleCoreColor, tone, strength)); // 발광 기능과 별개로 보이는 표면색
            properties.SetColor(Emission, Color.Lerp(idleEmission, tone * 1.4f, strength)); // 발광 재질용 핵 강조
            core.SetPropertyBlock(properties); // 공유 원본을 유지한 개별 렌더러 갱신
            tinted = true; // 표시 종료 뒤 원래 색 복원 예약
        }

        private void RestoreCoreTint() // 강조가 끝난 렌더러 색 복원
        {
            if (!tinted) // 이미 평상시 색인 경우
            {
                return; // 중복 렌더러 갱신 생략
            }
            core.GetPropertyBlock(properties); // 현재 렌더러의 개별 속성 조회
            properties.SetColor(BaseColor, idleCoreColor); // 핵의 원래 표면색 적용
            properties.SetColor(Emission, idleEmission); // 핵의 원래 발광색 적용
            core.SetPropertyBlock(properties); // 현재 마물의 렌더러만 복원
            tinted = false; // 복원 완료 상태
        }
    }
}
