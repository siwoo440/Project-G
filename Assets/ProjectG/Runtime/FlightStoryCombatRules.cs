using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조

namespace ProjectG // 프로젝트 G 실행 영역
{
    public readonly struct FlightStoryHitResult // 피격 결과 자료형
    {
        public readonly bool Changed, PhaseChanged, Ended; // 단계 값
        public FlightStoryHitResult(bool changed, bool phaseChanged, bool ended) // 피격 결과 처리
        {
            Changed = changed; // 스토리 조우 값 갱신
            PhaseChanged = phaseChanged; // 단계 값 갱신
            Ended = ended; // 스토리 조우 값 갱신
        }
    }

    public sealed class FlightStoryGauge // 게이지 자료형
    {
        public const double TransitionSeconds = 0.9d; // 전환 초 값
        public int Maximum // 최대값 값
        {
            get; // 스토리 조우 처리
        }
        public int PhaseCount // 단계 개수 값
        {
            get; // 스토리 조우 처리
        }
        public int Health // 체력 값
        {
            get; private set; // 스토리 조우 처리
        }
        public int Phase { get; private set; } = 1; // 단계 값
        public double ProtectedUntil // 보호 값
        {
            get; private set; // 스토리 조우 처리
        }
        public bool IsSuppressed => nonlethal && Health == 0; // 스토리 조우 결과 선택
        private readonly bool nonlethal; // 비살상 값

        public FlightStoryGauge(int maximum, int phaseCount, bool isNonlethal) // 단계 개수 처리
        {
            if (maximum <= 0 || phaseCount < 1 || phaseCount > maximum) // 단계 개수 조건 확인
                throw new ArgumentOutOfRangeException(nameof(maximum)); // 유효하지 않은 입력의 예외
            Maximum = Health = maximum; // 최대값 값 갱신
            PhaseCount = phaseCount; // 단계 개수 값 갱신
            nonlethal = isNonlethal; // 비살상 값 갱신
        }

        public void ProtectUntil(double time) // 시각 처리
        {
            if (!double.IsNaN(time) && !double.IsInfinity(time)) // 시각 조건 확인
                ProtectedUntil = Math.Max(ProtectedUntil, time); // 보호 값 갱신
        }

        public FlightStoryHitResult Apply(int damage, double time, float multiplier = 1f) // 피격 결과 처리
        {
            if (Health == 0 || damage <= 0 || double.IsNaN(time) || double.IsInfinity(time) || time + 0.0000001d < ProtectedUntil || float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0f) // 보호 조건 확인
                return default; // 스토리 조우 결과 반환
            int amount = (int)Math.Min(int.MaxValue, Math.Round(damage * (double)multiplier, MidpointRounding.ToEven)); // 최대 값 값 구성
            if (amount <= 0) // 스토리 조우 조건 확인
                return default; // 스토리 조우 결과 반환
            int next = Math.Max(0, Health - amount); // 체력 값 구성
            bool transition = false; // 전환 값 구성
            if (Phase < PhaseCount) // 단계 개수 조건 확인
            {
                int floor = (int)((long)Maximum * (PhaseCount - Phase) / PhaseCount); // 단계 개수 값 구성
                if (next <= floor) // 다음 조건 확인
                {
                    next = floor; // 다음 값 갱신
                    Phase++; // 단계 처리
                    ProtectUntil(time + TransitionSeconds); // 전환 초 처리
                    transition = true; // 전환 값 갱신
                }
            }
            bool changed = next != Health; // 체력 값 구성
            Health = next; // 체력 값 갱신
            return new FlightStoryHitResult(changed, transition, changed && next == 0); // 피격 결과 결과 반환
        }
    }

    public sealed class FlightStoryReservation // 예약 자료형
    {
        internal readonly FlightStoryBurstBudget Owner; // 발사 묶음 예산 값
        public int Epoch // 세대 값
        {
            get; // 스토리 조우 처리
        }
        public int Remaining // 잔여 값
        {
            get; internal set; // 스토리 조우 처리
        }
        internal FlightStoryReservation(FlightStoryBurstBudget owner, int epoch, int count) // 발사 묶음 예산 처리
        {
            Owner = owner; // 스토리 조우 값 갱신
            Epoch = epoch; // 세대 값 갱신
            Remaining = count; // 잔여 값 갱신
        }
    }

    public sealed class FlightStoryBurstBudget // 발사 묶음 예산 자료형
    {
        private readonly HashSet<FlightStoryReservation> reservations = new HashSet<FlightStoryReservation>(); // 예약 값
        public int Capacity // 용량 값
        {
            get; // 스토리 조우 처리
        }
        public int Limit // 한도 값
        {
            get; // 스토리 조우 처리
        }
        public int Pending // 대기 값
        {
            get; private set; // 스토리 조우 처리
        }
        public int Epoch // 세대 값
        {
            get; private set; // 스토리 조우 처리
        }

        public FlightStoryBurstBudget(int capacity, int limit) // 발사 묶음 예산 처리
        {
            if (capacity <= 0 || limit <= 0 || limit > capacity) // 용량 조건 확인
                throw new ArgumentOutOfRangeException(nameof(limit)); // 유효하지 않은 입력의 예외
            Capacity = capacity; // 용량 값 갱신
            Limit = limit; // 한도 값 갱신
        }

        public FlightStoryReservation TryReserve(int count, int activeCount) // 활성 개수 처리
        {
            if (count <= 0 || activeCount < 0 || (long)activeCount + Pending + count > Limit || (long)activeCount + Pending + count > Capacity) // 활성 개수 조건 확인
                return null; // 사용 가능한 결과 없음
            var reservation = new FlightStoryReservation(this, Epoch, count); // 개수 값 구성
            reservations.Add(reservation); // 예약 처리
            Pending += count; // 대기 값 갱신
            return reservation; // 예약 결과 반환
        }

        public bool Commit(FlightStoryReservation reservation, int count) => Release(reservation, count); // 개수 결과 선택

        public bool Release(FlightStoryReservation reservation, int count) // 개수 처리
        {
            if (reservation == null || reservation.Owner != this || reservation.Epoch != Epoch || count <= 0 || reservation.Remaining < count || !reservations.Contains(reservation)) // 예약 조건 확인
                return false; // 현재 조건 불충족
            reservation.Remaining -= count; // 잔여 값 갱신
            Pending -= count; // 대기 값 갱신
            if (reservation.Remaining == 0) // 잔여 조건 확인
                reservations.Remove(reservation); // 예약 처리
            return true; // 현재 조건 충족
        }

        public void Clear() // 클리어 처리
        {
            foreach (FlightStoryReservation reservation in reservations) // 예약 순회
                reservation.Remaining = 0; // 잔여 값 갱신
            reservations.Clear(); // 클리어 처리
            Pending = 0; // 대기 값 갱신
            unchecked // 스토리 조우 처리
            {
                Epoch++; // 세대 처리
            }
        }
    }

    public enum FlightStoryAimAxis // 스토리 조우 자료형
    {
        Locked, ForwardCrossing, LocalCrossing // 현지 처리
    }

    public enum FlightStoryAttackStage // 공격 구간 자료형
    {
        Idle, Telegraph, Active, Recovery // 활성 처리
    }

    public sealed class FlightStoryAttackClock // 공격 임무 시계 자료형
    {
        public FlightStoryAttackStage Stage // 공격 구간 값
        {
            get; private set; // 스토리 조우 처리
        }
        public int Burst // 발사 묶음 값
        {
            get; private set; // 스토리 조우 처리
        }
        public double AttackStarted // 공격 값
        {
            get; private set; // 스토리 조우 처리
        }
        public double RecoveryStarted // 스토리 조우 값
        {
            get; private set; // 스토리 조우 처리
        }
        private double readyAt, activeUntil; // 활성 값
        private FlightStoryPatternProfile pattern; // 패턴 설정 값

        public void Start(FlightStoryPatternProfile profile, double now) // 패턴 설정 처리
        {
            if (profile == null || double.IsNaN(now) || double.IsInfinity(now)) // 현재 시각 조건 확인
                throw new ArgumentException(nameof(profile)); // 유효하지 않은 입력의 예외
            pattern = profile; // 패턴 값 갱신
            Burst = 0; // 발사 묶음 값 갱신
            AttackStarted = RecoveryStarted = 0d; // 공격 값 갱신
            readyAt = now + profile.Telegraph; // 스토리 조우 값 갱신
            activeUntil = 0d; // 활성 값 갱신
            Stage = FlightStoryAttackStage.Telegraph; // 구간 값 갱신
        }

        public bool IsReady(double now) => pattern != null && Burst < pattern.Bursts && (Stage == FlightStoryAttackStage.Telegraph || Stage == FlightStoryAttackStage.Active) && now + 0.0000001d >= readyAt; // 현재 시각 결과 선택

        public bool AcceptBurst(double now) // 현재 시각 처리
        {
            if (!IsReady(now)) // 현재 시각 조건 확인
                return false; // 현재 조건 불충족
            if (Burst == 0) // 발사 묶음 조건 확인
                AttackStarted = now; // 공격 값 갱신
            activeUntil = Math.Max(activeUntil, now + Math.Max(0d, pattern.ActiveSeconds - Burst * (double)pattern.Interval)); // 활성 값 갱신
            Burst++; // 발사 묶음 처리
            readyAt = now + pattern.Interval; // 스토리 조우 값 갱신
            Stage = FlightStoryAttackStage.Active; // 구간 값 갱신
            return true; // 현재 조건 충족
        }

        public void RefuseBurst(double now) // 현재 시각 처리
        {
            if (!IsReady(now)) // 현재 시각 조건 확인
                return; // 현재 처리 종료
            if (Burst > 0) // 발사 묶음 조건 확인
            {
                double delay = now + pattern.Telegraph - readyAt; // 패턴 값 구성
                AttackStarted += delay; // 공격 값 갱신
                activeUntil += delay; // 활성 값 갱신
            }
            readyAt = now + pattern.Telegraph; // 스토리 조우 값 갱신
            Stage = FlightStoryAttackStage.Telegraph; // 구간 값 갱신
        }

        public void Advance(double now) // 현재 시각 처리
        {
            if (pattern == null) // 패턴 조건 확인
                return; // 현재 처리 종료
            if (Stage == FlightStoryAttackStage.Active && Burst == pattern.Bursts && now + 0.0000001d >= activeUntil) // 공격 구간 조건 확인
            {
                Stage = FlightStoryAttackStage.Recovery; // 구간 값 갱신
                RecoveryStarted = activeUntil; // 스토리 조우 값 갱신
            }
            if (Stage == FlightStoryAttackStage.Recovery && now + 0.0000001d >= RecoveryStarted + pattern.RecoverySeconds) // 공격 구간 조건 확인
                Stage = FlightStoryAttackStage.Idle; // 구간 값 갱신
        }

        public bool IsWeak(double now) => Stage == FlightStoryAttackStage.Recovery && now + 0.0000001d < RecoveryStarted + 1d; // 현재 시각 결과 선택

        public void Delay(double seconds) // 초 처리
        {
            if (pattern == null || double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0d) // 초 조건 확인
                return; // 현재 처리 종료
            readyAt += seconds; // 스토리 조우 값 갱신
            activeUntil += seconds; // 활성 값 갱신
            AttackStarted += seconds; // 공격 값 갱신
            RecoveryStarted += seconds; // 스토리 조우 값 갱신
        }

        public void Stop() // 스토리 조우 처리
        {
            Stage = FlightStoryAttackStage.Idle; // 구간 값 갱신
            pattern = null; // 패턴 값 갱신
            Burst = 0; // 발사 묶음 값 갱신
        }
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public sealed class FlightStoryShotPlan // 계획 자료형
    {
        public float MuzzleX, Yaw, Pitch, Roll, Cone, Speed, LaunchDelay, TurnDegrees, TurnSeconds, SplitAfter; // 초 값
        public int Damage, Visual; // 피해 값
        public float ChildSpeed = 12f; // 스토리 조우 값
        public float[] ChildYaw = Array.Empty<float>(); // 스토리 조우 값
        public FlightStoryAimAxis Axis; // 스토리 조우 값
        public int ReservationCount => 1 + ChildYaw.Length; // 예약 개수 결과 선택
    }

    public static class FlightStoryPatternRules // 패턴 규칙 자료형
    {
        public static IReadOnlyList<FlightStoryShotPlan> Build(FlightStoryPatternProfile pattern, int burst) // 패턴 설정 처리
        {
            var shots = new List<FlightStoryShotPlan>(); // 계획 값 구성
            if (pattern == null || burst < 0 || burst >= pattern.Bursts) // 패턴 조건 확인
                return shots; // 스토리 조우 결과 반환
            switch (pattern.Geometry) // 패턴 유형 분기
            {
                case FlightStoryGeometry.Aimed: // 스토리 조우 해당 분기
                    shots.Add(Shot(pattern.Speed, pattern.Damage)); // 피해 처리
                    break; // 현재 분기 종료
                case FlightStoryGeometry.Fan: // 스토리 조우 해당 분기
                case FlightStoryGeometry.FanCharge: // 스토리 조우 해당 분기
                    Fan(shots, pattern, 0f); // 패턴 처리
                    break; // 현재 분기 종료
                case FlightStoryGeometry.AlternatingFan: // 스토리 조우 해당 분기
                    Fan(shots, pattern, burst % 2 == 0 ? -3f : 3f); // 발사 묶음 값 구성
                    break; // 현재 분기 종료
                case FlightStoryGeometry.Ring: // 스토리 조우 해당 분기
                    Ring(shots, pattern); // 패턴 처리
                    break; // 현재 분기 종료
                case FlightStoryGeometry.CrossSpiral: // 스토리 조우 해당 분기
                    for (int side = 0; side < 2; side++) // 스토리 조우 순회
                    {
                        for (int index = 0; index < 4; index++) // 스토리 조우 순회
                        {
                            var shot = Shot(pattern.Speed, pattern.Damage); // 피해 값 구성
                            shot.MuzzleX = side == 0 ? -6f : 6f; // 스토리 조우 값 갱신
                            shot.Cone = 8f; // 스토리 조우 값 갱신
                            shot.Roll = index * 90f + (side == 0 ? burst * 26f : 45f - burst * 26f); // 스토리 조우 값 갱신
                            shot.Axis = FlightStoryAimAxis.ForwardCrossing; // 스토리 조우 값 갱신
                            shot.Visual = 3; // 스토리 조우 값 갱신
                            shots.Add(shot); // 스토리 조우 처리
                        }
                    }
                    break; // 현재 분기 종료
                case FlightStoryGeometry.SplitPair: // 스토리 조우 해당 분기
                case FlightStoryGeometry.SplitTriple: // 스토리 조우 해당 분기
                case FlightStoryGeometry.SplitWide: // 스토리 조우 해당 분기
                    int parents = pattern.Geometry == FlightStoryGeometry.SplitTriple ? 3 : 2; // 패턴 값 구성
                    for (int index = 0; index < parents; index++) // 스토리 조우 순회
                    {
                        var shot = Shot(8f, pattern.Damage); // 피해 값 구성
                        shot.SplitAfter = 0.8f; // 스토리 조우 값 갱신
                        shot.Visual = 1; // 스토리 조우 값 갱신
                        if (pattern.Geometry == FlightStoryGeometry.SplitPair) // 패턴 조건 확인
                        {
                            shot.MuzzleX = -6f; // 스토리 조우 값 갱신
                            shot.ChildYaw = new[] { -16f, 0f, 16f }; // 스토리 조우 값 갱신
                        }
                        else if (pattern.Geometry == FlightStoryGeometry.SplitTriple) // 패턴 조건 확인
                        {
                            shot.Yaw = (index - 1) * 16f; // 스토리 조우 값 갱신
                            shot.ChildYaw = new[] { -12f, 0f, 12f }; // 스토리 조우 값 갱신
                        }
                        else // 기본 조건 분기
                        {
                            shot.MuzzleX = index == 0 ? -6f : 6f; // 스토리 조우 값 갱신
                            shot.ChildYaw = new[] { -24f, -12f, 0f, 12f, 24f }; // 스토리 조우 값 갱신
                        }
                        shots.Add(shot); // 스토리 조우 처리
                    }
                    break; // 현재 분기 종료
                case FlightStoryGeometry.CrossLines: // 대본 행 해당 분기
                    Cross(shots, pattern, false); // 패턴 처리
                    break; // 현재 분기 종료
                case FlightStoryGeometry.RingCrossSequence: // 순번 해당 분기
                    if (burst == 1) // 발사 묶음 조건 확인
                        Cross(shots, pattern, true); // 패턴 처리
                    else // 기본 조건 분기
                        Ring(shots, pattern); // 패턴 처리
                    break; // 현재 분기 종료
            }
            return shots; // 스토리 조우 결과 반환
        }

        public static IReadOnlyList<FlightStoryShotPlan> BuildOrdinary(FlightStoryEnemyProfile profile) // 적 설정 처리
        {
            var shots = new List<FlightStoryShotPlan>(); // 계획 값 구성
            if (profile == null) // 설정 조건 확인
                return shots; // 스토리 조우 결과 반환
            if (profile.Id == "E-CHARGE" || profile.Id == "E-ARCHIVE" || profile.Id == "H-ROCK" || profile.Id.StartsWith("B-", StringComparison.Ordinal)) // ID 조건 확인
                return shots; // 스토리 조우 결과 반환
            if (profile.Id == "E-FAN" || profile.Id == "E-EAGLE") // ID 조건 확인
            {
                for (int index = 0; index < 3; index++) // 스토리 조우 순회
                {
                    var shot = Shot(profile.Speed, profile.Damage); // 피해 값 구성
                    shot.Yaw = profile.Id == "E-FAN" ? (index - 1) * 20f : profile.DiagonalYaw[index]; // 스토리 조우 값 갱신
                    shot.Pitch = profile.Id == "E-FAN" ? 0f : profile.DiagonalPitch[index]; // 스토리 조우 값 갱신
                    shot.Visual = 1; // 스토리 조우 값 갱신
                    shots.Add(shot); // 스토리 조우 처리
                }
            }
            else if (profile.Id == "E-EEL") // ID 조건 확인
            {
                for (int index = 0; index < 2; index++) // 스토리 조우 순회
                {
                    var shot = Shot(profile.Speed, profile.Damage); // 피해 값 구성
                    shot.TurnDegrees = index == 0 ? -18f : 18f; // 스토리 조우 값 갱신
                    shot.TurnSeconds = 1f; // 초 값 갱신
                    shots.Add(shot); // 스토리 조우 처리
                }
            }
            else // 기본 조건 분기
            {
                var shot = Shot(profile.Speed, profile.Damage); // 피해 값 구성
                if (profile.Id == "E-SWALLOW") // ID 조건 확인
                    shot.LaunchDelay = 1.2f; // 지연 값 갱신
                shots.Add(shot); // 스토리 조우 처리
            }
            return shots; // 스토리 조우 결과 반환
        }

        private static FlightStoryShotPlan Shot(float speed, int damage) => new FlightStoryShotPlan { Speed = speed, Damage = damage }; // 피해 결과 선택

        private static void Fan(List<FlightStoryShotPlan> shots, FlightStoryPatternProfile profile, float muzzle) // 패턴 설정 처리
        {
            for (int index = 0; index < 7; index++) // 스토리 조우 순회
            {
                var shot = Shot(profile.Speed, profile.Damage); // 피해 값 구성
                shot.MuzzleX = muzzle; // 스토리 조우 값 갱신
                shot.Yaw = -32f + index * (64f / 6f); // 스토리 조우 값 갱신
                shot.Pitch = index % 2 == 0 ? -6f : 6f; // 스토리 조우 값 갱신
                shot.Visual = 1; // 스토리 조우 값 갱신
                shots.Add(shot); // 스토리 조우 처리
            }
        }

        private static void Ring(List<FlightStoryShotPlan> shots, FlightStoryPatternProfile profile) // 패턴 설정 처리
        {
            for (int index = 0; index < 12; index++) // 스토리 조우 순회
            {
                var shot = Shot(profile.Speed, profile.Damage); // 피해 값 구성
                shot.Cone = 24f; // 스토리 조우 값 갱신
                shot.Roll = index * 30f; // 스토리 조우 값 갱신
                shot.Visual = 2; // 스토리 조우 값 갱신
                shots.Add(shot); // 스토리 조우 처리
            }
        }

        private static void Cross(List<FlightStoryShotPlan> shots, FlightStoryPatternProfile profile, bool spread) // 패턴 설정 처리
        {
            for (int side = 0; side < 2; side++) // 스토리 조우 순회
            {
                for (int index = 0; index < (spread ? 6 : 1); index++) // 스토리 조우 순회
                {
                    var shot = Shot(profile.Speed, profile.Damage); // 피해 값 구성
                    shot.MuzzleX = side == 0 ? -6f : 6f; // 스토리 조우 값 갱신
                    shot.Yaw = spread ? -10f + index * 4f : 0f; // 스토리 조우 값 갱신
                    shot.Axis = FlightStoryAimAxis.LocalCrossing; // 스토리 조우 값 갱신
                    shots.Add(shot); // 스토리 조우 처리
                }
            }
        }
    }
}
