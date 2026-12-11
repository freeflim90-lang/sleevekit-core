using System;
using System.Collections.Generic;
using System.Linq;

namespace SleeveKit.Core
{
    /// <summary>
    /// 슬리브/개구부 산정 규칙. 프로젝트별 JSON으로 저장/로드된다.
    /// 모든 치수 단위: mm
    /// </summary>
    public class SleeveSettings
    {
        // ── 여유치(clearance) ─────────────────────────────
        /// <summary>배관: 외경(+보온) 기준 편측 여유치</summary>
        public double PipeClearanceMm { get; set; } = 25.0;
        /// <summary>덕트: 외형 기준 편측 여유치</summary>
        public double DuctClearanceMm { get; set; } = 50.0;
        /// <summary>케이블트레이: 외형 기준 편측 여유치</summary>
        public double TrayClearanceMm { get; set; } = 50.0;

        // ── 확정 규칙 ① 배관 보온 포함 여부 ──────────────
        /// <summary>true면 배관 보온 두께를 슬리브 크기 산정에 포함</summary>
        public bool IncludePipeInsulation { get; set; } = true;

        // ── 확정 규칙 ② 바닥 슬리브 돌출량 ────────────────
        /// <summary>바닥 슬리브 상부(FL 위) 돌출량 — 방수턱 확보용</summary>
        public double FloorTopProtrusionMm { get; set; } = 25.0;
        /// <summary>바닥 슬리브 하부(슬래브 밑) 돌출량</summary>
        public double FloorBottomProtrusionMm { get; set; } = 0.0;

        // ── 사각 개구부 올림 단위 ─────────────────────────
        /// <summary>사각 개구부 폭/높이를 이 단위로 올림 (예: 50mm)</summary>
        public double RectRoundingGridMm { get; set; } = 50.0;

        // ── Model Line 표현 ───────────────────────────────
        /// <summary>개구부 표현용 Line Style 이름</summary>
        public string OpeningLineStyleName { get; set; } = "MEP_OPENING";
        /// <summary>개구부 옆에 규격 ModelText 표기 여부</summary>
        public bool AddSizeText { get; set; } = true;

        // ── 경사 관통 경고 임계각(도) ─────────────────────
        /// <summary>관통 방향이 면 법선과 이 각도 이상 어긋나면 경고 목록에 올림</summary>
        public double SkewWarningDeg { get; set; } = 10.0;

        // ── 원형 슬리브 규격 시리즈 (KS D 3507 배관용 탄소강관) ──
        public List<SleeveSeriesEntry> RoundSeries { get; set; } = DefaultRoundSeries();

        public static List<SleeveSeriesEntry> DefaultRoundSeries() => new List<SleeveSeriesEntry>
        {
            new SleeveSeriesEntry( 15,  21.7, 2.65),
            new SleeveSeriesEntry( 20,  27.2, 2.65),
            new SleeveSeriesEntry( 25,  34.0, 3.25),
            new SleeveSeriesEntry( 32,  42.7, 3.25),
            new SleeveSeriesEntry( 40,  48.6, 3.25),
            new SleeveSeriesEntry( 50,  60.5, 3.65),
            new SleeveSeriesEntry( 65,  76.3, 3.65),
            new SleeveSeriesEntry( 80,  89.1, 4.05),
            new SleeveSeriesEntry(100, 114.3, 4.50),
            new SleeveSeriesEntry(125, 139.8, 4.85),
            new SleeveSeriesEntry(150, 165.2, 4.85),
            new SleeveSeriesEntry(200, 216.3, 5.85),
            new SleeveSeriesEntry(250, 267.4, 6.40),
            new SleeveSeriesEntry(300, 318.5, 6.40),
            new SleeveSeriesEntry(350, 355.6, 6.00),
            new SleeveSeriesEntry(400, 406.4, 6.00),
            new SleeveSeriesEntry(450, 457.2, 6.00),
            new SleeveSeriesEntry(500, 508.0, 6.00),
            new SleeveSeriesEntry(600, 609.6, 6.00),
        };

        /// <summary>시리즈를 내경 오름차순으로 정렬해 반환</summary>
        public IEnumerable<SleeveSeriesEntry> SeriesByInnerDia()
            => RoundSeries.OrderBy(s => s.InnerDiaMm);
    }

    /// <summary>원형 슬리브 규격 한 줄: 호칭경 / 외경 / 관두께</summary>
    public class SleeveSeriesEntry
    {
        public int NominalDn { get; set; }
        public double OuterDiaMm { get; set; }
        public double WallThkMm { get; set; }

        public SleeveSeriesEntry() { }
        public SleeveSeriesEntry(int dn, double od, double thk)
        { NominalDn = dn; OuterDiaMm = od; WallThkMm = thk; }

        public double InnerDiaMm => OuterDiaMm - 2.0 * WallThkMm;
    }
}
