using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조

namespace ProjectG // 프로젝트 G 실행 영역
{
    [Serializable] // 데이터 변환 및 형식 선언
    public struct FlightStoryPoint // 좌표 자료형
    {
        public double X; // 대피와 보호 값
        public double Y; // 대피와 보호 값
        public double Z; // 대피와 보호 값

        public FlightStoryPoint(double x, double y, double z) // 좌표 처리
        {
            X = x; // 대피와 보호 값 갱신
            Y = y; // 대피와 보호 값 갱신
            Z = z; // 대피와 보호 값 갱신
        }
        internal bool IsFinite => FlightStoryValue.Finite(X) && FlightStoryValue.Finite(Y) && FlightStoryValue.Finite(Z); // 대피와 보호 결과 선택
    }

    public static class FlightStorySweep // 대피와 보호 자료형
    {
        /// <summary>확장 보호 범위와 유한 경로의 최초 접촉</summary>
        public static bool TrySphere(FlightStoryPoint start, FlightStoryPoint end, FlightStoryPoint center, double radius, out double fraction) // 거리 비율 처리
        {
            fraction = 0d; // 거리 비율 값 갱신
            if (!start.IsFinite || !end.IsFinite || !center.IsFinite || !FlightStoryValue.Finite(radius) || radius < 0d) // 반경 조건 확인
                return false; // 현재 조건 불충족
            double x = start.X - center.X, y = start.Y - center.Y, z = start.Z - center.Z; // 시작 값 구성
            double dx = end.X - start.X, dy = end.Y - start.Y, dz = end.Z - start.Z; // 시작 값 구성
            double c = x * x + y * y + z * z - radius * radius; // 반경 값 구성
            double a = dx * dx + dy * dy + dz * dz; // 대피와 보호 값 구성
            if (!FlightStoryValue.Finite(c) || !FlightStoryValue.Finite(a)) // 값 조건 확인
                return false; // 현재 조건 불충족
            if (c <= 0d) // 대피와 보호 조건 확인
                return true; // 현재 조건 충족
            if (a <= 0d) // 대피와 보호 조건 확인
                return false; // 현재 조건 불충족
            double b = x * dx + y * dy + z * dz; // 대피와 보호 값 구성
            double discriminant = b * b - a * c; // 대피와 보호 값 구성
            if (!FlightStoryValue.Finite(discriminant) || discriminant < 0d) // 값 조건 확인
                return false; // 현재 조건 불충족
            double entry = (-b - Math.Sqrt(discriminant)) / a; // 진입 값 구성
            if (!FlightStoryValue.Finite(entry) || entry < 0d || entry > 1d) // 진입 조건 확인
                return false; // 현재 조건 불충족
            fraction = entry; // 거리 비율 값 갱신
            return true; // 현재 조건 충족
        }
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public struct FlightStoryManifestEntry // 명단 진입 자료형
    {
        public string Id; // ID 값
        public string GroupId; // 그룹 ID 값
        public string DestinationId; // 목적지 ID 값
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public struct FlightStoryManifestState // 명단 상태 자료형
    {
        public FlightStoryManifestEntry Entry; // 명단 진입 값
        public bool Departed; // 대피와 보호 값
        public bool Arrived; // 대피와 보호 값
    }

    /// <summary>기존 도착 기록과 승인 인원을 보존하는 명단 재확인</summary>
    public sealed class FlightStoryManifest // 명단 자료형
    {
        private readonly Dictionary<string, FlightStoryManifestState> people = new Dictionary<string, FlightStoryManifestState>(StringComparer.Ordinal); // 명단 상태 값
        private readonly List<string> order = new List<string>(); // 대피와 보호 값

        public FlightStoryManifest(string runId, IEnumerable<FlightStoryManifestEntry> expected) // 명단 진입 처리
        {
            if (!FlightStoryValue.Id(runId)) // 시도 ID 조건 확인
                throw new ArgumentException("A sortie ID is required.", nameof(runId)); // 유효하지 않은 입력의 예외
            RunId = runId; // 시도 ID 값 갱신
            if (expected == null) // 예상 조건 확인
                return; // 현재 처리 종료
            foreach (FlightStoryManifestEntry entry in expected) // 명단 진입 순회
                if (!AddDiscovered(entry)) // 진입 조건 확인
                    throw new ArgumentException("Manifest identities, groups and destinations must be valid and unique.", nameof(expected)); // 유효하지 않은 입력의 예외
        }

        public string RunId // 시도 ID 값
        {
            get; // 대피와 보호 처리
        }
        public bool IsSealed // 대피와 보호 값
        {
            get; private set; // 대피와 보호 처리
        }
        public int ExpectedCount => people.Count; // 예상 개수 결과 선택
        public int UnconfirmedCount // 개수 값
        {
            get // 대피와 보호 처리
            {
                int result = 0; // 결과 값 구성
                foreach (FlightStoryManifestState state in people.Values) // 명단 상태 순회
                if (!state.Arrived) // 상태 조건 확인
                    result++; // 결과 처리
                return result; // 결과 결과 반환
            }
        }
        public bool AllArrived => IsSealed && people.Count > 0 && UnconfirmedCount == 0; // 대피와 보호 결과 선택

        public bool AddDiscovered(FlightStoryManifestEntry entry) // 명단 진입 처리
        {
            if (!FlightStoryValue.Id(entry.Id) || !FlightStoryValue.Id(entry.GroupId) || !FlightStoryValue.Id(entry.DestinationId) || people.ContainsKey(entry.Id)) // 목적지 ID 조건 확인
                return false; // 현재 조건 불충족
            people.Add(entry.Id, new FlightStoryManifestState { Entry = entry }); // 명단 상태 값 구성
            order.Add(entry.Id); // ID 처리
            IsSealed = false; // 대피와 보호 값 갱신
            return true; // 현재 조건 충족
        }

        public bool Seal() // 대피와 보호 처리
        {
            if (people.Count == 0) // 개수 조건 확인
                return false; // 현재 조건 불충족
            IsSealed = true; // 대피와 보호 값 갱신
            return true; // 현재 조건 충족
        }

        public bool ConfirmDeparture(string runId, string identity) // 시도 ID 처리
        {
            if (runId != RunId || !FlightStoryValue.Id(identity) || !people.TryGetValue(identity, out FlightStoryManifestState state)) // 명단 상태 조건 확인
                return false; // 현재 조건 불충족
            state.Departed = true; // 상태 값 갱신
            people[identity] = state; // 상태 값 구성
            return true; // 현재 조건 충족
        }

        public bool ConfirmArrival(string runId, string identity, string destinationId) // 목적지 ID 처리
        {
            if (runId != RunId || !FlightStoryValue.Id(identity) || !people.TryGetValue(identity, out FlightStoryManifestState state) || !state.Departed || state.Entry.DestinationId != destinationId) // 목적지 ID 조건 확인
                return false; // 현재 조건 불충족
            state.Arrived = true; // 상태 값 갱신
            people[identity] = state; // 상태 값 구성
            return true; // 현재 조건 충족
        }

        public bool HasArrived(string identity) => FlightStoryValue.Id(identity) && people.TryGetValue(identity, out FlightStoryManifestState state) && state.Arrived; // 존재 결과 선택

        public FlightStoryManifestState[] Snapshot() // 명단 상태 처리
        {
            var result = new FlightStoryManifestState[order.Count]; // 명단 상태 값 구성
            for (int i = 0; i < order.Count; i++) // 개수 순회
                result[i] = people[order[i]]; // 결과 값 구성
            return result; // 결과 결과 반환
        }
    }

    public sealed class FlightStoryProtectedTarget // 보호 대상 자료형
    {
        private readonly HashSet<string> seenHits = new HashSet<string>(StringComparer.Ordinal); // 열람 값
        private double lastHit = double.NegativeInfinity; // 직전 피격 값
        private double lastObservedTime; // 직전 관측 시각 값

        public FlightStoryProtectedTarget(string runId, string id, double maximum) // 시도 ID 처리
        {
            if (!FlightStoryValue.Id(runId)) // 시도 ID 조건 확인
                throw new ArgumentException("A sortie ID is required.", nameof(runId)); // 유효하지 않은 입력의 예외
            if (!FlightStoryValue.Id(id)) // ID 조건 확인
                throw new ArgumentException("A protected-target ID is required.", nameof(id)); // 유효하지 않은 입력의 예외
            if (!FlightStoryValue.Finite(maximum) || maximum <= 0d) // 최대값 조건 확인
                throw new ArgumentOutOfRangeException(nameof(maximum)); // 유효하지 않은 입력의 예외
            RunId = runId; // 시도 ID 값 갱신
            Id = id; // ID 값 갱신
            Maximum = maximum; // 최대값 값 갱신
            Durability = maximum; // 내구 값 갱신
        }

        public string RunId // 시도 ID 값
        {
            get; // 대피와 보호 처리
        }
        public string Id // ID 값
        {
            get; // 대피와 보호 처리
        }
        public double Maximum // 최대값 값
        {
            get; // 대피와 보호 처리
        }
        public double Durability // 내구 값
        {
            get; private set; // 대피와 보호 처리
        }
        public bool IsFailed => Durability <= 0d; // 실패 결과 선택

        public bool TryHit(string runId, string eventId, double damage, double now, bool paused = false) // 이벤트 ID 처리
        {
            if (paused || runId != RunId || !FlightStoryValue.Id(eventId) || !FlightStoryValue.Finite(damage) || damage <= 0d || !FlightStoryValue.Finite(now) || now < lastObservedTime || IsFailed) // 직전 관측 시각 조건 확인
                return false; // 현재 조건 불충족
            lastObservedTime = now; // 직전 관측 시각 값 갱신
            if (!seenHits.Add(eventId) || now - lastHit < 1d) // 직전 피격 조건 확인
                return false; // 현재 조건 불충족
            lastHit = now; // 직전 피격 값 갱신
            Durability = Math.Max(0d, Durability - damage); // 내구 값 갱신
            return true; // 현재 조건 충족
        }
    }

    /// <summary>누적 작업량과 연속 유지 시간의 별도 처리</summary>
    public sealed class FlightStoryProgress // 진행 자료형
    {
        private readonly bool continuous; // 대피와 보호 값

        public FlightStoryProgress(double requiredSeconds, bool continuous) // 필수 초 처리
        {
            if (!FlightStoryValue.Finite(requiredSeconds) || requiredSeconds <= 0d) // 필수 초 조건 확인
                throw new ArgumentOutOfRangeException(nameof(requiredSeconds)); // 유효하지 않은 입력의 예외
            RequiredSeconds = requiredSeconds; // 필수 초 값 갱신
            this.continuous = continuous; // 대피와 보호 값 갱신
        }

        public double RequiredSeconds // 필수 초 값
        {
            get; // 대피와 보호 처리
        }
        public double Seconds // 초 값
        {
            get; private set; // 대피와 보호 처리
        }
        public bool Complete => Seconds >= RequiredSeconds; // 완료 결과 선택

        public bool Step(double delta, bool conditionsMet, bool paused = false) // 경과량 처리
        {
            if (paused || !FlightStoryValue.Finite(delta) || delta < 0d) // 경과량 조건 확인
                return false; // 현재 조건 불충족
            if (!conditionsMet) // 대피와 보호 조건 확인
            {
                if (continuous) // 대피와 보호 조건 확인
                    Seconds = 0d; // 초 값 갱신
                return false; // 현재 조건 불충족
            }
            Seconds = Math.Min(RequiredSeconds, Seconds + delta); // 초 값 갱신
            return true; // 현재 조건 충족
        }
    }
}
