using System;
using System.IO;
using System.Text;

namespace SleeveKit.Core
{
    /// <summary>
    /// 프로젝트별 설정 JSON 저장/로드.
    /// 경로: %AppData%\SleeveKit\{projectKey}.json
    /// (Revit 레이어에서 projectKey = 프로젝트 GUID 또는 파일명 해시)
    /// netstandard2.0 호환을 위해 외부 JSON 라이브러리 없이 수동 직렬화.
    /// </summary>
    public static class SettingsStore
    {
        public static string RootDir { get; set; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SleeveKit");

        public static string PathFor(string projectKey)
            => Path.Combine(RootDir, Sanitize(projectKey) + ".json");

        public static void Save(string projectKey, SleeveSettings s)
        {
            Directory.CreateDirectory(RootDir);
            File.WriteAllText(PathFor(projectKey), Serialize(s), Encoding.UTF8);
        }

        public static SleeveSettings Load(string projectKey)
        {
            var path = PathFor(projectKey);
            if (!File.Exists(path)) return new SleeveSettings();
            try { return Deserialize(File.ReadAllText(path, Encoding.UTF8)); }
            catch { return new SleeveSettings(); } // 손상 시 기본값 (조용히 덮어쓰지 않음)
        }

        // ── 수동 JSON (의존성 0) ──────────────────────────
        public static string Serialize(SleeveSettings s)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append($"  \"PipeClearanceMm\": {s.PipeClearanceMm.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append($"  \"DuctClearanceMm\": {s.DuctClearanceMm.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append($"  \"TrayClearanceMm\": {s.TrayClearanceMm.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append($"  \"IncludePipeInsulation\": {(s.IncludePipeInsulation ? "true" : "false")},\n");
            sb.Append($"  \"FloorTopProtrusionMm\": {s.FloorTopProtrusionMm.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append($"  \"FloorBottomProtrusionMm\": {s.FloorBottomProtrusionMm.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append($"  \"RectRoundingGridMm\": {s.RectRoundingGridMm.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append($"  \"OpeningLineStyleName\": \"{Escape(s.OpeningLineStyleName)}\",\n");
            sb.Append($"  \"AddSizeText\": {(s.AddSizeText ? "true" : "false")},\n");
            sb.Append($"  \"SkewWarningDeg\": {s.SkewWarningDeg.ToString(System.Globalization.CultureInfo.InvariantCulture)},\n");
            sb.Append("  \"RoundSeries\": [\n");
            for (int i = 0; i < s.RoundSeries.Count; i++)
            {
                var e = s.RoundSeries[i];
                sb.Append($"    {{ \"NominalDn\": {e.NominalDn}, \"OuterDiaMm\": {e.OuterDiaMm.ToString(System.Globalization.CultureInfo.InvariantCulture)}, \"WallThkMm\": {e.WallThkMm.ToString(System.Globalization.CultureInfo.InvariantCulture)} }}");
                sb.Append(i < s.RoundSeries.Count - 1 ? ",\n" : "\n");
            }
            sb.Append("  ]\n}");
            return sb.ToString();
        }

        public static SleeveSettings Deserialize(string json)
        {
            var s = new SleeveSettings();
            s.PipeClearanceMm = ReadNum(json, "PipeClearanceMm", s.PipeClearanceMm);
            s.DuctClearanceMm = ReadNum(json, "DuctClearanceMm", s.DuctClearanceMm);
            s.TrayClearanceMm = ReadNum(json, "TrayClearanceMm", s.TrayClearanceMm);
            s.IncludePipeInsulation = ReadBool(json, "IncludePipeInsulation", s.IncludePipeInsulation);
            s.FloorTopProtrusionMm = ReadNum(json, "FloorTopProtrusionMm", s.FloorTopProtrusionMm);
            s.FloorBottomProtrusionMm = ReadNum(json, "FloorBottomProtrusionMm", s.FloorBottomProtrusionMm);
            s.RectRoundingGridMm = ReadNum(json, "RectRoundingGridMm", s.RectRoundingGridMm);
            s.OpeningLineStyleName = ReadStr(json, "OpeningLineStyleName", s.OpeningLineStyleName);
            s.AddSizeText = ReadBool(json, "AddSizeText", s.AddSizeText);
            s.SkewWarningDeg = ReadNum(json, "SkewWarningDeg", s.SkewWarningDeg);

            var series = ReadSeries(json);
            if (series.Count > 0) s.RoundSeries = series;
            return s;
        }

        private static System.Collections.Generic.List<SleeveSeriesEntry> ReadSeries(string json)
        {
            var list = new System.Collections.Generic.List<SleeveSeriesEntry>();
            int arrStart = json.IndexOf("\"RoundSeries\"", StringComparison.Ordinal);
            if (arrStart < 0) return list;
            int open = json.IndexOf('[', arrStart);
            int close = json.IndexOf(']', open);
            if (open < 0 || close < 0) return list;
            string body = json.Substring(open + 1, close - open - 1);
            foreach (var chunk in body.Split('}'))
            {
                if (chunk.IndexOf("NominalDn", StringComparison.Ordinal) < 0) continue;
                var e = new SleeveSeriesEntry
                {
                    NominalDn = (int)ReadNum(chunk + "}", "NominalDn", 0),
                    OuterDiaMm = ReadNum(chunk + "}", "OuterDiaMm", 0),
                    WallThkMm = ReadNum(chunk + "}", "WallThkMm", 0),
                };
                if (e.NominalDn > 0 && e.OuterDiaMm > 0) list.Add(e);
            }
            return list;
        }

        private static double ReadNum(string json, string key, double fallback)
        {
            var m = System.Text.RegularExpressions.Regex.Match(json,
                $"\"{key}\"\\s*:\\s*(-?[0-9]+(\\.[0-9]+)?)");
            return m.Success
                ? double.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
                : fallback;
        }

        private static bool ReadBool(string json, string key, bool fallback)
        {
            var m = System.Text.RegularExpressions.Regex.Match(json, $"\"{key}\"\\s*:\\s*(true|false)");
            return m.Success ? m.Groups[1].Value == "true" : fallback;
        }

        private static string ReadStr(string json, string key, string fallback)
        {
            var m = System.Text.RegularExpressions.Regex.Match(json, $"\"{key}\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : fallback;
        }

        private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        private static string Sanitize(string s)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s;
        }
    }
}
