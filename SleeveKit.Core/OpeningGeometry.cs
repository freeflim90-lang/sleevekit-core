using System;

namespace SleeveKit.Core
{
    /// <summary>Revit XYZ 비의존 3D 벡터 (Core 단독 테스트용)</summary>
    public struct Vec3
    {
        public double X, Y, Z;
        public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, double k) => new Vec3(a.X * k, a.Y * k, a.Z * k);

        public double Dot(Vec3 o) => X * o.X + Y * o.Y + Z * o.Z;
        public Vec3 Cross(Vec3 o) => new Vec3(
            Y * o.Z - Z * o.Y,
            Z * o.X - X * o.Z,
            X * o.Y - Y * o.X);
        public double Length => Math.Sqrt(Dot(this));
        public Vec3 Normalized()
        {
            double l = Length;
            if (l < 1e-12) throw new InvalidOperationException("zero-length vector");
            return new Vec3(X / l, Y / l, Z / l);
        }
        public static readonly Vec3 BasisZ = new Vec3(0, 0, 1);
        public static readonly Vec3 BasisX = new Vec3(1, 0, 0);
    }

    public static class OpeningGeometry
    {
        /// <summary>관통 방향으로 벽/바닥 관통 여부 판정 (수직 성분 우세 → 바닥 관통)</summary>
        public static bool IsVerticalPenetration(Vec3 dir, double toleranceDeg = 45.0)
        {
            double cos = Math.Abs(dir.Normalized().Dot(Vec3.BasisZ));
            return cos >= Math.Cos(toleranceDeg * Math.PI / 180.0);
        }

        /// <summary>관통 방향과 면 법선 사이의 경사각(도) — 경사 관통 경고용</summary>
        public static double SkewAngleDeg(Vec3 dir, Vec3 faceNormal)
        {
            double cos = Math.Abs(dir.Normalized().Dot(faceNormal.Normalized()));
            cos = Math.Min(1.0, Math.Max(-1.0, cos));
            return Math.Acos(cos) * 180.0 / Math.PI;
        }

        /// <summary>
        /// 개구 평면의 로컬 축 산출.
        /// 법선이 수직(바닥)이면 X축 기준, 수평(벽)이면 수평면 투영 기준으로
        /// xAxis(개구 폭 방향), yAxis(개구 높이 방향)를 만든다.
        /// </summary>
        public static void LocalAxes(Vec3 normal, out Vec3 xAxis, out Vec3 yAxis)
        {
            var n = normal.Normalized();
            if (Math.Abs(n.Dot(Vec3.BasisZ)) > 0.999) // 바닥 관통: 평면은 수평
            {
                xAxis = Vec3.BasisX;
                yAxis = n.Cross(xAxis).Normalized();
            }
            else // 벽 관통: 폭 방향은 수평, 높이 방향은 수직 성분 포함
            {
                xAxis = Vec3.BasisZ.Cross(n).Normalized();
                yAxis = n.Cross(xAxis).Normalized();
            }
        }

        /// <summary>사각 개구 4모서리 좌표 (시계/반시계 일관 순서)</summary>
        public static Vec3[] RectCorners(Vec3 center, Vec3 xAxis, Vec3 yAxis, double width, double height)
        {
            var hx = xAxis.Normalized() * (width / 2.0);
            var hy = yAxis.Normalized() * (height / 2.0);
            return new[]
            {
                center - hx - hy,
                center + hx - hy,
                center + hx + hy,
                center - hx + hy,
            };
        }

        /// <summary>재실행 중복 방지용 키 — 좌표를 tolerance로 스냅해 문자열화</summary>
        public static string PenetrationKey(long mepId, long hostId, Vec3 center, double snapMm = 5.0)
        {
            long qx = (long)Math.Round(center.X / snapMm);
            long qy = (long)Math.Round(center.Y / snapMm);
            long qz = (long)Math.Round(center.Z / snapMm);
            return $"{mepId}|{hostId}|{qx},{qy},{qz}";
        }
    }
}
