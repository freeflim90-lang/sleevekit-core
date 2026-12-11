using System;
using System.IO;
using System.Linq;
using SleeveKit.Core;
using Xunit;

namespace SleeveKit.Core.Tests
{
    // ═══════════ 확정 규칙 ① — 배관 보온 포함 토글 ═══════════
    public class InsulationToggleTests
    {
        [Fact]
        public void Pipe100A_WithInsulation25_Selects250A()
        {
            // 100A(OD 114.3) + 보온 25 포함 + 여유 25
            // 필요 개구 = 114.3 + 50 + 50 = 214.3 → 내경 ≥ 214.3 최소 규격
            var s = new SleeveSettings { IncludePipeInsulation = true, PipeClearanceMm = 25 };
            var r = SizeCalculator.CalcRound(114.3, 25.0, MepKind.Pipe, s);
            Assert.Equal(250, r.NominalDn); // 200A ID=204.6 부족, 250A ID=254.6 OK
            Assert.False(r.SeriesExceeded);
        }

        [Fact]
        public void Pipe100A_InsulationExcluded_Selects200A()
        {
            // 동일 배관, 보온 제외 → 필요 개구 = 114.3 + 50 = 164.3 → 200A(ID 204.6)
            var s = new SleeveSettings { IncludePipeInsulation = false, PipeClearanceMm = 25 };
            var r = SizeCalculator.CalcRound(114.3, 25.0, MepKind.Pipe, s);
            Assert.Equal(200, r.NominalDn);
        }

        [Fact]
        public void Pipe_NoInsulationData_ToggleIrrelevant()
        {
            var sOn = new SleeveSettings { IncludePipeInsulation = true };
            var sOff = new SleeveSettings { IncludePipeInsulation = false };
            var rOn = SizeCalculator.CalcRound(60.5, 0.0, MepKind.Pipe, sOn);
            var rOff = SizeCalculator.CalcRound(60.5, 0.0, MepKind.Pipe, sOff);
            Assert.Equal(rOn.NominalDn, rOff.NominalDn);
        }

        [Fact]
        public void RoundDuct_InsulationToggleDoesNotApply_UsesDuctClearance()
        {
            // 원형덕트는 보온 토글 대상 아님(배관 전용 규칙), 여유치는 덕트값 사용
            var s = new SleeveSettings { IncludePipeInsulation = true, DuctClearanceMm = 50 };
            var r = SizeCalculator.CalcRound(200.0, 25.0, MepKind.RoundDuct, s);
            // 필요 개구 = 200 + 100 = 300 (보온 미가산) → 300A(ID 305.7)
            Assert.Equal(300.0, r.RequiredClearDiaMm, 3);
            Assert.Equal(300, r.NominalDn);
        }
    }

    // ═══════════ 확정 규칙 ② — 바닥 슬리브 돌출량 ═══════════
    public class ProtrusionTests
    {
        [Fact]
        public void FloorSleeve_Length_IncludesUserProtrusions()
        {
            var s = new SleeveSettings { FloorTopProtrusionMm = 30, FloorBottomProtrusionMm = 10 };
            double len = SizeCalculator.CalcSleeveLength(200, HostKind.Floor, s);
            Assert.Equal(240, len, 6);
        }

        [Fact]
        public void WallSleeve_Length_EqualsWallThickness_NoProtrusion()
        {
            var s = new SleeveSettings { FloorTopProtrusionMm = 999, FloorBottomProtrusionMm = 999 };
            double len = SizeCalculator.CalcSleeveLength(250, HostKind.Wall, s);
            Assert.Equal(250, len, 6); // 벽은 돌출량 무시
        }

        [Fact]
        public void FloorCenterOffset_AsymmetricProtrusion_ShiftsCenter()
        {
            var s = new SleeveSettings { FloorTopProtrusionMm = 50, FloorBottomProtrusionMm = 0 };
            Assert.Equal(25, SizeCalculator.FloorCenterOffsetMm(s), 6);

            var sym = new SleeveSettings { FloorTopProtrusionMm = 25, FloorBottomProtrusionMm = 25 };
            Assert.Equal(0, SizeCalculator.FloorCenterOffsetMm(sym), 6);
        }

        [Fact]
        public void ZeroThickness_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => SizeCalculator.CalcSleeveLength(0, HostKind.Wall, new SleeveSettings()));
        }
    }

    // ═══════════ 원형 시리즈 선정 ═══════════
    public class RoundSeriesTests
    {
        [Fact]
        public void ExactBoundary_InnerDiaEqualsRequired_Selected()
        {
            // 50A: OD 60.5, thk 3.65 → ID 53.2. 필요 개구를 정확히 53.2로 유도
            // element OD + 2*clr = 53.2 → OD = 53.2 - 2*10 = 33.2, clr = 10
            var s = new SleeveSettings { IncludePipeInsulation = false, PipeClearanceMm = 10 };
            var r = SizeCalculator.CalcRound(33.2, 0, MepKind.Pipe, s);
            Assert.Equal(50, r.NominalDn);
        }

        [Fact]
        public void JustOverBoundary_NextSizeUp()
        {
            var s = new SleeveSettings { IncludePipeInsulation = false, PipeClearanceMm = 10 };
            var r = SizeCalculator.CalcRound(33.3, 0, MepKind.Pipe, s); // 53.3 > 53.2
            Assert.Equal(65, r.NominalDn);
        }

        [Fact]
        public void ExceedsSeries_FallsBackToRectOpening_GridRounded()
        {
            // 600A ID = 609.6-12 = 597.6 초과 → 사각 대체 + 50 그리드 올림
            var s = new SleeveSettings { IncludePipeInsulation = false, PipeClearanceMm = 25, RectRoundingGridMm = 50 };
            var r = SizeCalculator.CalcRound(600.0, 0, MepKind.Pipe, s); // 필요 650
            Assert.True(r.SeriesExceeded);
            Assert.Equal(OpeningShape.Rect, r.Shape);
            Assert.Equal(650, r.OpeningWidthMm, 6);
            Assert.Equal(650, r.OpeningHeightMm, 6);
        }

        [Fact]
        public void CustomSeries_Respected()
        {
            var s = new SleeveSettings
            {
                IncludePipeInsulation = false,
                PipeClearanceMm = 0,
                RoundSeries = new System.Collections.Generic.List<SleeveSeriesEntry>
                {
                    new SleeveSeriesEntry(999, 500, 5), // ID 490 단일 규격
                }
            };
            var r = SizeCalculator.CalcRound(400, 0, MepKind.Pipe, s);
            Assert.Equal(999, r.NominalDn);
        }

        [Fact]
        public void Label_Formats()
        {
            var s = new SleeveSettings();
            Assert.StartsWith("SLV ", SizeCalculator.CalcRound(60.5, 0, MepKind.Pipe, s).Label);
            Assert.StartsWith("OPN ", SizeCalculator.CalcRect(400, 300, MepKind.RectDuct, s).Label);
        }
    }

    // ═══════════ 사각 개구 산정 ═══════════
    public class RectOpeningTests
    {
        [Fact]
        public void Duct400x300_Clearance50_Grid50()
        {
            var s = new SleeveSettings { DuctClearanceMm = 50, RectRoundingGridMm = 50 };
            var r = SizeCalculator.CalcRect(400, 300, MepKind.RectDuct, s);
            Assert.Equal(500, r.OpeningWidthMm, 6);
            Assert.Equal(400, r.OpeningHeightMm, 6);
        }

        [Fact]
        public void GridRounding_RoundsUpNotNearest()
        {
            var s = new SleeveSettings { DuctClearanceMm = 30, RectRoundingGridMm = 50 };
            var r = SizeCalculator.CalcRect(410, 310, MepKind.RectDuct, s); // 470,370 → 500,400
            Assert.Equal(500, r.OpeningWidthMm, 6);
            Assert.Equal(400, r.OpeningHeightMm, 6);
        }

        [Fact]
        public void ExactGridMultiple_NoOverInflation()
        {
            var s = new SleeveSettings { DuctClearanceMm = 50, RectRoundingGridMm = 50 };
            var r = SizeCalculator.CalcRect(400, 300, MepKind.RectDuct, s); // 정확히 500/400
            Assert.Equal(500, r.OpeningWidthMm, 6); // 550으로 튀면 안 됨 (부동소수 방어)
        }

        [Fact]
        public void Tray_UsesTrayClearance()
        {
            var s = new SleeveSettings { TrayClearanceMm = 100, DuctClearanceMm = 50, RectRoundingGridMm = 10 };
            var r = SizeCalculator.CalcRect(300, 100, MepKind.CableTray, s);
            Assert.Equal(500, r.OpeningWidthMm, 6);
            Assert.Equal(300, r.OpeningHeightMm, 6);
        }

        [Fact]
        public void GridZero_NoRounding()
        {
            Assert.Equal(123.4, SizeCalculator.RoundUpToGrid(123.4, 0), 6);
        }
    }

    // ═══════════ 기하 연산 ═══════════
    public class GeometryTests
    {
        [Fact]
        public void VerticalPenetration_Classified()
        {
            Assert.True(OpeningGeometry.IsVerticalPenetration(new Vec3(0, 0, 1)));
            Assert.True(OpeningGeometry.IsVerticalPenetration(new Vec3(0.1, 0, -1)));
            Assert.False(OpeningGeometry.IsVerticalPenetration(new Vec3(1, 0, 0)));
            Assert.False(OpeningGeometry.IsVerticalPenetration(new Vec3(1, 1, 0.2)));
        }

        [Fact]
        public void SkewAngle_OrthogonalIsZero_45DegDetected()
        {
            Assert.Equal(0, OpeningGeometry.SkewAngleDeg(new Vec3(1, 0, 0), new Vec3(1, 0, 0)), 3);
            Assert.Equal(0, OpeningGeometry.SkewAngleDeg(new Vec3(-1, 0, 0), new Vec3(1, 0, 0)), 3); // 방향 무관
            Assert.Equal(45, OpeningGeometry.SkewAngleDeg(new Vec3(1, 1, 0), new Vec3(1, 0, 0)), 3);
        }

        [Fact]
        public void LocalAxes_WallNormal_XAxisIsHorizontal_YHasVertical()
        {
            OpeningGeometry.LocalAxes(new Vec3(1, 0, 0), out var x, out var y);
            Assert.Equal(0, x.Z, 9);                       // 폭 방향은 수평
            Assert.Equal(1, Math.Abs(y.Dot(Vec3.BasisZ)), 9); // 높이 방향은 수직
        }

        [Fact]
        public void LocalAxes_FloorNormal_BothHorizontal()
        {
            OpeningGeometry.LocalAxes(new Vec3(0, 0, 1), out var x, out var y);
            Assert.Equal(0, x.Z, 9);
            Assert.Equal(0, y.Z, 9);
            Assert.Equal(0, x.Dot(y), 9); // 직교
        }

        [Fact]
        public void RectCorners_DimensionsAndCenterCorrect()
        {
            var c = new Vec3(10, 20, 30);
            var pts = OpeningGeometry.RectCorners(c, new Vec3(1, 0, 0), new Vec3(0, 0, 1), 500, 400);
            Assert.Equal(4, pts.Length);
            // 폭 검증
            Assert.Equal(500, (pts[1] - pts[0]).Length, 6);
            // 높이 검증
            Assert.Equal(400, (pts[2] - pts[1]).Length, 6);
            // 무게중심 = center
            var cx = pts.Average(p => p.X); var cz = pts.Average(p => p.Z);
            Assert.Equal(10, cx, 6); Assert.Equal(30, cz, 6);
        }

        [Fact]
        public void PenetrationKey_SnapsNearbyPoints_SameKey()
        {
            var a = OpeningGeometry.PenetrationKey(1, 2, new Vec3(1000.0, 2000.0, 0), 5.0);
            var b = OpeningGeometry.PenetrationKey(1, 2, new Vec3(1001.5, 1998.9, 0), 5.0);
            var c = OpeningGeometry.PenetrationKey(1, 2, new Vec3(1010.0, 2000.0, 0), 5.0);
            Assert.Equal(a, b);
            Assert.NotEqual(a, c);
        }

        [Fact]
        public void ZeroVector_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new Vec3(0, 0, 0).Normalized());
        }
    }

    // ═══════════ 설정 저장/로드 ═══════════
    public class SettingsStoreTests : IDisposable
    {
        private readonly string _dir;
        public SettingsStoreTests()
        {
            _dir = Path.Combine(Path.GetTempPath(), "skt_" + Guid.NewGuid().ToString("N"));
            SettingsStore.RootDir = _dir;
        }
        public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

        [Fact]
        public void RoundTrip_AllFieldsPreserved()
        {
            var s = new SleeveSettings
            {
                PipeClearanceMm = 30,
                DuctClearanceMm = 60,
                TrayClearanceMm = 70,
                IncludePipeInsulation = false,
                FloorTopProtrusionMm = 40,
                FloorBottomProtrusionMm = 15,
                RectRoundingGridMm = 25,
                OpeningLineStyleName = "OPN_전달용",
                AddSizeText = false,
                SkewWarningDeg = 15,
            };
            SettingsStore.Save("proj-A", s);
            var t = SettingsStore.Load("proj-A");

            Assert.Equal(30, t.PipeClearanceMm);
            Assert.Equal(60, t.DuctClearanceMm);
            Assert.Equal(70, t.TrayClearanceMm);
            Assert.False(t.IncludePipeInsulation);
            Assert.Equal(40, t.FloorTopProtrusionMm);
            Assert.Equal(15, t.FloorBottomProtrusionMm);
            Assert.Equal(25, t.RectRoundingGridMm);
            Assert.Equal("OPN_전달용", t.OpeningLineStyleName);
            Assert.False(t.AddSizeText);
            Assert.Equal(15, t.SkewWarningDeg);
            Assert.Equal(19, t.RoundSeries.Count); // 기본 시리즈 보존
        }

        [Fact]
        public void CustomSeries_RoundTrip()
        {
            var s = new SleeveSettings();
            s.RoundSeries = new System.Collections.Generic.List<SleeveSeriesEntry>
            {
                new SleeveSeriesEntry(80, 89.1, 4.05),
                new SleeveSeriesEntry(100, 114.3, 4.5),
            };
            SettingsStore.Save("proj-B", s);
            var t = SettingsStore.Load("proj-B");
            Assert.Equal(2, t.RoundSeries.Count);
            Assert.Equal(89.1, t.RoundSeries[0].OuterDiaMm, 3);
        }

        [Fact]
        public void MissingFile_ReturnsDefaults()
        {
            var t = SettingsStore.Load("no-such-project");
            Assert.Equal(25, t.PipeClearanceMm);
            Assert.True(t.IncludePipeInsulation);
        }

        [Fact]
        public void CorruptFile_ReturnsDefaults_NoThrow()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(SettingsStore.PathFor("bad"), "{{{{not json");
            var t = SettingsStore.Load("bad");
            Assert.Equal(50, t.DuctClearanceMm);
        }

        [Fact]
        public void ProjectKey_InvalidChars_Sanitized()
        {
            SettingsStore.Save("A:B/C*D", new SleeveSettings());
            Assert.True(File.Exists(SettingsStore.PathFor("A:B/C*D")));
        }
    }

    // ═══════════ 파이프라인 통합 시나리오 ═══════════
    public class ScenarioTests
    {
        [Fact]
        public void Scenario_ChilledWaterPipe_ThroughFloor()
        {
            // 냉수배관 150A(OD 165.2) + 보온 40T 포함, 여유 25
            // 슬래브 300, 상부 돌출 25 / 하부 0
            var s = new SleeveSettings
            {
                IncludePipeInsulation = true,
                PipeClearanceMm = 25,
                FloorTopProtrusionMm = 25,
                FloorBottomProtrusionMm = 0,
            };
            var size = SizeCalculator.CalcRound(165.2, 40, MepKind.Pipe, s);
            // 필요 = 165.2 + 80 + 50 = 295.2 → 350A(ID 343.6). 300A ID=305.7도 충분? 305.7≥295.2 → 300A!
            Assert.Equal(300, size.NominalDn);

            double len = SizeCalculator.CalcSleeveLength(300, HostKind.Floor, s);
            Assert.Equal(325, len, 6);
            Assert.Equal(12.5, SizeCalculator.FloorCenterOffsetMm(s), 6);
        }

        [Fact]
        public void Scenario_SupplyDuct_ThroughWall()
        {
            // 급기덕트 800x500, 여유 50, 그리드 50, 벽두께 200
            var s = new SleeveSettings { DuctClearanceMm = 50, RectRoundingGridMm = 50 };
            var size = SizeCalculator.CalcRect(800, 500, MepKind.RectDuct, s);
            Assert.Equal(900, size.OpeningWidthMm, 6);
            Assert.Equal(600, size.OpeningHeightMm, 6);
            Assert.Equal(200, SizeCalculator.CalcSleeveLength(200, HostKind.Wall, s), 6);
        }
    }
}
