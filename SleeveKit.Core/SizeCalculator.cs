using System;
using System.Linq;

namespace SleeveKit.Core
{
    public enum MepKind { Pipe, RoundDuct, RectDuct, OvalDuct, CableTray }
    public enum HostKind { Wall, Floor }
    public enum OpeningShape { Round, Rect }

    /// <summary>산정된 개구부/슬리브 크기 결과</summary>
    public class SizeResult
    {
        public OpeningShape Shape { get; set; }

        // 원형
        public int NominalDn { get; set; }          // 선정된 슬리브 호칭경 (원형만)
        public double SleeveOuterDiaMm { get; set; }
        public double SleeveInnerDiaMm { get; set; }
        public double RequiredClearDiaMm { get; set; } // 필요 유효 개구 직경

        // 사각
        public double OpeningWidthMm { get; set; }
        public double OpeningHeightMm { get; set; }

        // 공통
        public double SleeveLengthMm { get; set; }
        public bool SeriesExceeded { get; set; }    // 시리즈 최대 규격 초과 → 사각 개구로 대체 권고
        public string Label { get; set; }           // 도면 표기용 문자열
    }

    public static class SizeCalculator
    {
        /// <summary>
        /// 원형(배관·원형덕트) 슬리브 산정.
        /// 확정 규칙 ①: IncludePipeInsulation 이 true일 때만 보온 두께 반영.
        /// </summary>
        public static SizeResult CalcRound(
            double elementOuterDiaMm,
            double insulationThkMm,
            MepKind kind,
            SleeveSettings s)
        {
            double clearance = kind == MepKind.Pipe ? s.PipeClearanceMm : s.DuctClearanceMm;

            double effectiveOd = elementOuterDiaMm;
            if (kind == MepKind.Pipe && s.IncludePipeInsulation && insulationThkMm > 0)
                effectiveOd += 2.0 * insulationThkMm;

            double required = effectiveOd + 2.0 * clearance;

            var entry = s.SeriesByInnerDia()
                         .FirstOrDefault(e => e.InnerDiaMm >= required - 1e-9);

            var r = new SizeResult
            {
                Shape = OpeningShape.Round,
                RequiredClearDiaMm = required,
            };

            if (entry == null)
            {
                // 시리즈 초과 → 원형 표준 슬리브 불가, 사각 개구로 대체
                r.SeriesExceeded = true;
                double grid = s.RectRoundingGridMm;
                r.Shape = OpeningShape.Rect;
                r.OpeningWidthMm = RoundUpToGrid(required, grid);
                r.OpeningHeightMm = r.OpeningWidthMm;
                r.Label = $"OPN {r.OpeningWidthMm:0}x{r.OpeningHeightMm:0}";
                return r;
            }

            r.NominalDn = entry.NominalDn;
            r.SleeveOuterDiaMm = entry.OuterDiaMm;
            r.SleeveInnerDiaMm = entry.InnerDiaMm;
            r.Label = $"SLV {entry.NominalDn}A";
            return r;
        }

        /// <summary>사각(각덕트·트레이) 개구/슬리브 산정 — 그리드 단위 올림</summary>
        public static SizeResult CalcRect(
            double widthMm, double heightMm,
            MepKind kind,
            SleeveSettings s)
        {
            double clearance = kind == MepKind.CableTray ? s.TrayClearanceMm : s.DuctClearanceMm;
            double grid = s.RectRoundingGridMm;

            double w = RoundUpToGrid(widthMm + 2.0 * clearance, grid);
            double h = RoundUpToGrid(heightMm + 2.0 * clearance, grid);

            return new SizeResult
            {
                Shape = OpeningShape.Rect,
                OpeningWidthMm = w,
                OpeningHeightMm = h,
                Label = $"OPN {w:0}x{h:0}",
            };
        }

        /// <summary>
        /// 슬리브 길이 산정.
        /// 확정 규칙 ②: 바닥은 상/하부 돌출량을 사용자 설정값으로 가산. 벽은 벽두께와 동일(면일치).
        /// </summary>
        public static double CalcSleeveLength(double hostThicknessMm, HostKind host, SleeveSettings s)
        {
            if (hostThicknessMm <= 0) throw new ArgumentOutOfRangeException(nameof(hostThicknessMm));
            return host == HostKind.Floor
                ? hostThicknessMm + s.FloorTopProtrusionMm + s.FloorBottomProtrusionMm
                : hostThicknessMm;
        }

        /// <summary>바닥 슬리브 배치 시, 슬래브 두께 중심 대비 슬리브 길이 중심의 Z 오프셋(mm).
        /// 상/하 돌출량이 다르면 슬리브 중심이 이동한다.</summary>
        public static double FloorCenterOffsetMm(SleeveSettings s)
            => (s.FloorTopProtrusionMm - s.FloorBottomProtrusionMm) / 2.0;

        public static double RoundUpToGrid(double value, double grid)
        {
            if (grid <= 0) return value;
            return Math.Ceiling(value / grid - 1e-9) * grid;
        }
    }
}
