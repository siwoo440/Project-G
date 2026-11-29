using System; // 기본 자료형과 예외
using System.Collections.Generic; // 목록과 사전 자료구조

namespace ProjectG // 프로젝트 G 실행 영역
{
    [Serializable] // 데이터 변환 및 형식 선언
    public struct FlightStorySiteReport // 지점 보고 자료형
    {
        public FlightStoryPhase Phase; // 단계 값
        public string SiteId; // 지점 ID 값
        public long ReportSequence; // 보고 순번 값
        public double ObservedAt; // 관측 값
        public bool HumanAcknowledged; // 균열 안정화 값
        public bool LocalAcknowledged; // 현지 값
    }

    [Serializable] // 데이터 변환 및 형식 선언
    public struct FlightStorySiteSample // 지점 표본 자료형
    {
        public FlightStoryPhase Phase; // 단계 값
        public string SiteId; // 지점 ID 값
        public double At; // 균열 안정화 값
        public double[] Deviations; // 균열 안정화 값
        public bool Equipment; // 균열 안정화 값
        public bool Power; // 균열 안정화 값
        public bool Personnel; // 균열 안정화 값
        public bool Chant; // 균열 안정화 값
        public bool Glyph; // 균열 안정화 값
        public bool OutgoingMaintainer; // 균열 안정화 값
        public bool IncomingMaintainer; // 균열 안정화 값
    }

    /// <summary>활성 임무 시계에 따른 현지 관측과 인계 자격</summary>
    public sealed class FlightStoryStability // 안정화 자료형
    {
        private sealed class Site // 지점 자료형
        {
            internal bool HasReport; // 존재 보고 값
            internal bool HasReportHistory; // 존재 보고 값
            internal FlightStorySiteReport Report; // 지점 보고 값
            internal double LastSample = double.NaN; // 직전 표본 값
            internal double SustainedStart = double.NaN; // 시작 값
            internal double BackupStart = double.NaN; // 예비 시작 값
            internal bool HandoffRequested; // 인계 값
            internal double OverlapStart = double.NaN; // 시작 값
            internal bool HandoffComplete; // 인계 완료 값
            internal double HandoffAt = double.NaN; // 인계 값
        }

        // 예약 계산에만 적용하는 미세 허용 오차
        private const double SamplePeriod = 0.25d; // 표본 값
        private const double ClockTolerance = 0.000001d; // 임무 시계 값
        private readonly Dictionary<string, Site> sites = new Dictionary<string, Site>(StringComparer.Ordinal); // 지점 값
        private readonly string[] requiredSiteIds; // 필수 지점 ID 목록 값
        private double now; // 현재 시각 값
        private bool hasPhase; // 존재 단계 값
        private FlightStoryPhase phase; // 단계 값

        public FlightStoryStability(string runId, IEnumerable<string> requiredSiteIds) // 필수 지점 ID 목록 처리
        {
            if (!FlightStoryValue.Id(runId)) // 시도 ID 조건 확인
                throw new ArgumentException("A sortie ID is required.", nameof(runId)); // 유효하지 않은 입력의 예외
            RunId = runId; // 시도 ID 값 갱신
            this.requiredSiteIds = FlightStoryValue.RequiredIds(requiredSiteIds, nameof(requiredSiteIds)); // 필수 지점 ID 목록 값 갱신
            foreach (string id in this.requiredSiteIds) // 필수 지점 ID 목록 순회
                sites.Add(id, new Site()); // 지점 처리
        }

        public string RunId // 시도 ID 값
        {
            get; // 균열 안정화 처리
        }
        public IReadOnlyList<string> RequiredSiteIds => Array.AsReadOnly(requiredSiteIds); // 필수 지점 ID 목록 결과 선택
        public FlightStoryPhase CurrentPhase => phase; // 현재 단계 결과 선택

        public bool BeginPhase(FlightStoryPhase next, double at) // 시작 단계 처리
        {
            if (!next.IsValid || next.RunId != RunId || !Time(at)) // 시도 ID 조건 확인
                return false; // 현재 조건 불충족
            if (hasPhase && (next.Equals(phase) || next.Sequence <= phase.Sequence)) // 존재 단계 조건 확인
                return false; // 현재 조건 불충족
            hasPhase = true; // 존재 단계 값 갱신
            phase = next; // 단계 값 갱신
            foreach (string id in requiredSiteIds) // 필수 지점 ID 목록 순회
                sites[id] = new Site(); // 지점 값 구성
            return true; // 현재 조건 충족
        }

        public bool Report(FlightStorySiteReport report, double at) // 지점 보고 처리
        {
            if (!hasPhase || report.Phase.RunId != RunId || !FlightStoryValue.Id(report.SiteId) || !sites.TryGetValue(report.SiteId, out Site site)) // 지점 ID 조건 확인
                return false; // 현재 조건 불충족
            if (!Time(at) || !report.Phase.Equals(phase) || !FlightStoryValue.Finite(report.ObservedAt) || report.ObservedAt < 0d || report.ObservedAt > at || at - report.ObservedAt > 6d || report.ReportSequence < 0 || !report.HumanAcknowledged || !report.LocalAcknowledged) // 보고 순번 조건 확인
            {
                Invalidate(site, true); // 지점 처리
                return false; // 현재 조건 불충족
            }
            if (site.HasReportHistory) // 존재 보고 조건 확인
            {
                if (report.ReportSequence == site.Report.ReportSequence && report.ObservedAt == site.Report.ObservedAt) // 보고 순번 조건 확인
                    return false; // 현재 조건 불충족
                if (report.ReportSequence <= site.Report.ReportSequence || report.ObservedAt <= site.Report.ObservedAt) // 보고 순번 조건 확인
                {
                    Invalidate(site, true); // 지점 처리
                    return false; // 현재 조건 불충족
                }
                if (report.ObservedAt - site.Report.ObservedAt > 6d) // 관측 조건 확인
                    Invalidate(site, false); // 지점 처리
            }
            site.Report = report; // 보고 값 갱신
            site.HasReport = true; // 존재 보고 값 갱신
            site.HasReportHistory = true; // 존재 보고 값 갱신
            return true; // 현재 조건 충족
        }

        public bool Sample(FlightStorySiteSample sample) // 지점 표본 처리
        {
            if (!hasPhase || sample.Phase.RunId != RunId || !FlightStoryValue.Id(sample.SiteId) || !sites.TryGetValue(sample.SiteId, out Site site)) // 지점 ID 조건 확인
                return false; // 현재 조건 불충족
            if (!Time(sample.At) || !sample.Phase.Equals(phase) || !ReportCurrent(site, sample.At) || !sample.Equipment || !sample.Power || !sample.Personnel || !sample.Chant || !sample.Glyph || sample.Deviations == null || sample.Deviations.Length != 3) // 보고 현재 조건 확인
            {
                Invalidate(site, false); // 지점 처리
                return false; // 현재 조건 불충족
            }
            double maximum = 0d; // 최대값 값 구성
            foreach (double deviation in sample.Deviations) // 표본 순회
            {
                if (!FlightStoryValue.Finite(deviation) || deviation < 0d) // 값 조건 확인
                {
                    Invalidate(site, false); // 지점 처리
                    return false; // 현재 조건 불충족
                }
                maximum = Math.Max(maximum, deviation); // 최대값 값 갱신
            }
            if (!double.IsNaN(site.LastSample)) // 직전 표본 조건 확인
            {
                double gap = sample.At - site.LastSample; // 직전 표본 값 구성
                if (gap < -ClockTolerance) // 임무 시계 조건 확인
                {
                    Invalidate(site, false); // 지점 처리
                    return false; // 현재 조건 불충족
                }
                if (gap < SamplePeriod - ClockTolerance) // 임무 시계 조건 확인
                {
                    // 중복 관측 시간 제외와 실제 위험 즉시 반영
                    if (maximum > 0.30d) // 최대값 조건 확인
                        site.SustainedStart = double.NaN; // 시작 값 갱신
                    if (maximum > 0.40d) // 최대값 조건 확인
                        site.BackupStart = double.NaN; // 예비 시작 값 갱신
                    if (!site.HandoffComplete && (maximum > 0.30d || !sample.OutgoingMaintainer || !sample.IncomingMaintainer)) // 인계 완료 조건 확인
                        site.OverlapStart = double.NaN; // 시작 값 갱신
                    return false; // 현재 조건 불충족
                }
                if (gap > SamplePeriod + ClockTolerance) // 임무 시계 조건 확인
                    Invalidate(site, false); // 지점 처리
            }
            site.LastSample = sample.At; // 직전 표본 값 갱신
            if (maximum <= 0.30d) // 최대값 조건 확인
            {
                if (double.IsNaN(site.SustainedStart)) // 시작 조건 확인
                    site.SustainedStart = sample.At; // 시작 값 갱신
            }
            else // 기본 조건 분기
                site.SustainedStart = double.NaN; // 시작 값 갱신
            if (maximum <= 0.40d) // 최대값 조건 확인
            {
                if (double.IsNaN(site.BackupStart)) // 예비 시작 조건 확인
                    site.BackupStart = sample.At; // 예비 시작 값 갱신
            }
            else // 기본 조건 분기
                site.BackupStart = double.NaN; // 예비 시작 값 갱신
            if (site.HandoffRequested && !site.HandoffComplete && maximum <= 0.30d && sample.OutgoingMaintainer && sample.IncomingMaintainer) // 인계 완료 조건 확인
            {
                if (double.IsNaN(site.OverlapStart)) // 시작 조건 확인
                    site.OverlapStart = sample.At; // 시작 값 갱신
            }
            else if (!site.HandoffComplete) // 인계 완료 조건 확인
                site.OverlapStart = double.NaN; // 시작 값 갱신
            return true; // 현재 조건 충족
        }

        public bool BeginHandoff(string siteId, double at) // 지점 ID 처리
        {
            if (!hasPhase || !FlightStoryValue.Id(siteId) || !sites.TryGetValue(siteId, out Site site) || !Time(at) || site.HandoffRequested || site.HandoffComplete) // 인계 완료 조건 확인
                return false; // 현재 조건 불충족
            site.HandoffRequested = true; // 인계 값 갱신
            site.OverlapStart = double.NaN; // 시작 값 갱신
            return true; // 현재 조건 충족
        }

        public bool CompleteHandoff(string siteId, double at) // 지점 ID 처리
        {
            if (!hasPhase || !FlightStoryValue.Id(siteId) || !sites.TryGetValue(siteId, out Site site) || !Time(at) || site.HandoffComplete || !site.HandoffRequested || !Current(site, at) || double.IsNaN(site.OverlapStart) || site.LastSample - site.OverlapStart < 5d) // 직전 표본 조건 확인
                return false; // 현재 조건 불충족
            site.HandoffComplete = true; // 인계 완료 값 갱신
            site.HandoffAt = at; // 인계 값 갱신
            return true; // 현재 조건 충족
        }

        public bool IsBackupQualified(double at) => Qualified(at, false); // 예비 결과 선택
        public bool IsSustainedQualified(double at) => Qualified(at, true); // 균열 안정화 결과 선택

        private bool Qualified(double at, bool sustained) // 균열 안정화 처리
        {
            if (!hasPhase || !Time(at)) // 존재 단계 조건 확인
                return false; // 현재 조건 불충족
            double commonStart = double.NegativeInfinity; // 시작 값 구성
            double commonEnd = double.PositiveInfinity; // 종료 값 구성
            double finalHandoff = double.NegativeInfinity; // 최종 인계 값 구성
            bool allCurrent = true; // 현재 값 구성
            foreach (Site site in sites.Values) // 지점 순회
            {
                if (!Current(site, at)) // 지점 조건 확인
                {
                    allCurrent = false; // 현재 값 갱신
                    continue; // 다음 항목 진행
                }
                double start = sustained ? site.SustainedStart : site.BackupStart; // 예비 시작 값 구성
                if (double.IsNaN(start)) // 시작 조건 확인
                    allCurrent = false; // 현재 값 갱신
                else // 기본 조건 분기
                    commonStart = Math.Max(commonStart, start); // 시작 값 갱신
                commonEnd = Math.Min(commonEnd, site.LastSample); // 종료 값 갱신
                if (sustained) // 균열 안정화 조건 확인
                {
                    if (!site.HandoffComplete) // 인계 완료 조건 확인
                        allCurrent = false; // 현재 값 갱신
                    else // 기본 조건 분기
                        finalHandoff = Math.Max(finalHandoff, site.HandoffAt); // 최종 인계 값 갱신
                }
            }
            if (!allCurrent || commonEnd - commonStart < (sustained ? 30d : 5d)) // 시작 조건 확인
                return false; // 현재 조건 불충족
            return !sustained || commonEnd - finalHandoff >= 10d; // 최종 인계 결과 반환
        }

        private bool Time(double at) // 시각 처리
        {
            if (!FlightStoryValue.Finite(at) || at < 0d || at < now - ClockTolerance) // 임무 시계 조건 확인
                return false; // 현재 조건 불충족
            now = Math.Max(now, at); // 현재 시각 값 갱신
            return true; // 현재 조건 충족
        }

        private bool ReportCurrent(Site site, double at) => site.HasReport && site.Report.Phase.Equals(phase) && site.Report.HumanAcknowledged && site.Report.LocalAcknowledged && at >= site.Report.ObservedAt && at - site.Report.ObservedAt <= 6d; // 보고 현재 결과 선택

        private bool Current(Site site, double at) // 지점 처리
        {
            if (!ReportCurrent(site, at) || double.IsNaN(site.LastSample) || at - site.LastSample > SamplePeriod + ClockTolerance || at < site.LastSample - ClockTolerance) // 직전 표본 조건 확인
            {
                Invalidate(site, false); // 지점 처리
                return false; // 현재 조건 불충족
            }
            return true; // 현재 조건 충족
        }

        private static void Invalidate(Site site, bool report) // 보고 처리
        {
            site.LastSample = double.NaN; // 직전 표본 값 갱신
            site.SustainedStart = double.NaN; // 시작 값 갱신
            site.BackupStart = double.NaN; // 예비 시작 값 갱신
            if (!site.HandoffComplete) // 인계 완료 조건 확인
                site.OverlapStart = double.NaN; // 시작 값 갱신
            if (report) // 보고 조건 확인
                site.HasReport = false; // 존재 보고 값 갱신
        }
    }
}
