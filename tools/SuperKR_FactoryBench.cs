using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace SuperKRFactoryBench
{
    public enum DiagnosticSeverity
    {
        Ok,
        Warn,
        Alert
    }

    public enum DataSourceMode
    {
        BaselineSuperKr,
        BaselinePureKr,
        BaselineBlackIce,
        BaselineCompareAll,
        LiveGameLog,
        PlaintextSave
    }

    public sealed class CountryBenchStats
    {
        public string Tag { get; set; }
        public string DisplayName { get; set; }
        public int OwnedStates { get; set; }
        public int Civ { get; set; }
        public int Mil { get; set; }
        public int Dock { get; set; }
        public int Cap { get; set; }
        public int Stage { get; set; }
        public int KraiActive { get; set; }
        public int TankAsm { get; set; }
        public int ArtAsm { get; set; }
        public int EngAsm { get; set; }
        public int AirAsm { get; set; }
        public int SteelRef { get; set; }
        public int AluRef { get; set; }
        public int RubRef { get; set; }

        public int Total { get { return Civ + Mil + Dock; } }
        public int TotalAsm { get { return TankAsm + ArtAsm + EngAsm + AirAsm; } }
        public int TotalRef { get { return SteelRef + AluRef + RubRef; } }

        public double MilShareOfMain
        {
            get
            {
                int main = Civ + Mil;
                return main > 0 ? (double)Mil / main : 0.0;
            }
        }

        public double MilShareOfTotal
        {
            get { return Total > 0 ? (double)Mil / Total : 0.0; }
        }

        public double CivShareOfTotal
        {
            get { return Total > 0 ? (double)Civ / Total : 0.0; }
        }

        public double CapProgress
        {
            get { return Cap > 0 ? (double)Total / Cap : 0.0; }
        }

        public CountryBenchStats Clone()
        {
            return (CountryBenchStats)MemberwiseClone();
        }
    }

    public sealed class BenchSnapshot
    {
        public int Year { get; set; }
        public string DateText { get; set; }
        public long OrderKey { get; set; }
        public Dictionary<string, CountryBenchStats> Countries { get; set; }

        public BenchSnapshot()
        {
            Countries = new Dictionary<string, CountryBenchStats>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public sealed class DiagnosticItem
    {
        public string Category { get; set; }
        public DiagnosticSeverity Severity { get; set; }
        public string Tag { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
    }

    public sealed class BenchDataset
    {
        public DataSourceMode Mode { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public List<BenchSnapshot> Snapshots { get; set; }
        public Dictionary<string, CountryBenchStats> Latest { get; set; }
        public List<DiagnosticItem> Diagnostics { get; set; }
        public Dictionary<string, DiagnosticSeverity> CountryStatus { get; set; }
        public string NoticeMessage { get; set; }
        public bool IsBinarySaveBlocked { get; set; }
        public bool HasData { get; set; }

        public BenchDataset()
        {
            Snapshots = new List<BenchSnapshot>();
            Latest = new Dictionary<string, CountryBenchStats>(StringComparer.OrdinalIgnoreCase);
            Diagnostics = new List<DiagnosticItem>();
            CountryStatus = new Dictionary<string, DiagnosticSeverity>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public sealed class BaselineCompareBundle
    {
        public BenchDataset PureKr { get; set; }
        public BenchDataset SuperKr { get; set; }
        public BenchDataset BlackIce { get; set; }
    }

    public static class BenchConfig
    {
        public static readonly string DefaultGameLog = ResolveDocsPath(@"logs\game.log", @"C:\Users\admin\Documents\Paradox Interactive\Hearts of Iron IV\logs\game.log");
        public static readonly string DefaultSaveDir = ResolveDocsPath(@"save games", @"C:\Users\admin\Documents\Paradox Interactive\Hearts of Iron IV\save games");
        public static readonly string DefaultSuperKrStates = ResolveSuperKrStates();
        public static readonly string DefaultPureKrStates = ResolveWorkshopStates("1521695605", @"E:\SteamLibrary\steamapps\workshop\content\394360\1521695605\history\states");
        public static readonly string DefaultBlackIceStates = ResolveWorkshopStates("1851181613", @"E:\SteamLibrary\steamapps\workshop\content\394360\1851181613\history\states");

        private static string GetHoi4DocsRoot()
        {
            try
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (!string.IsNullOrEmpty(docs))
                {
                    string p = Path.Combine(docs, @"Paradox Interactive\Hearts of Iron IV");
                    if (Directory.Exists(p)) return p;
                }
            }
            catch { }
            return @"C:\Users\admin\Documents\Paradox Interactive\Hearts of Iron IV";
        }

        private static string ResolveDocsPath(string subRel, string fallback)
        {
            try
            {
                string root = GetHoi4DocsRoot();
                if (!string.IsNullOrEmpty(root))
                    return Path.Combine(root, subRel);
            }
            catch { }
            return fallback;
        }

        private static string TryReadModPathFromDescriptor(string modFilePath)
        {
            try
            {
                if (!File.Exists(modFilePath)) return null;
                foreach (string line in File.ReadAllLines(modFilePath, Encoding.UTF8))
                {
                    string s = line.Trim();
                    if (s.StartsWith("path=", StringComparison.OrdinalIgnoreCase))
                    {
                        string val = s.Substring(5).Trim().Trim('"').Replace('/', '\\');
                        if (Directory.Exists(val)) return val;
                    }
                }
            }
            catch { }
            return null;
        }

        private static string ResolveSuperKrStates()
        {
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                foreach (string rel in new[] { @"history\states", @"..\history\states", @"..\..\history\states" })
                {
                    string cand = Path.GetFullPath(Path.Combine(exeDir, rel));
                    if (Directory.Exists(cand) && File.Exists(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(cand)), "descriptor.mod")))
                        return cand;
                }
                string modDir = Path.Combine(GetHoi4DocsRoot(), "mod");
                if (Directory.Exists(modDir))
                {
                    string direct = TryReadModPathFromDescriptor(Path.Combine(modDir, "super_kr.mod"));
                    if (!string.IsNullOrEmpty(direct) && Directory.Exists(Path.Combine(direct, @"history\states")))
                        return Path.Combine(direct, @"history\states");
                    foreach (string mf in Directory.GetFiles(modDir, "*.mod"))
                    {
                        string txt = File.ReadAllText(mf, Encoding.UTF8);
                        if (txt.IndexOf("Super KR", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string p = TryReadModPathFromDescriptor(mf);
                            if (!string.IsNullOrEmpty(p) && Directory.Exists(Path.Combine(p, @"history\states")))
                                return Path.Combine(p, @"history\states");
                        }
                    }
                }
            }
            catch { }
            return @"E:\SteamLibrary\mod_projects\super_kr\history\states";
        }

        private static string ResolveWorkshopStates(string workshopId, string fallback)
        {
            try
            {
                string modFile = Path.Combine(GetHoi4DocsRoot(), "mod", "ugc_" + workshopId + ".mod");
                string fromMod = TryReadModPathFromDescriptor(modFile);
                if (!string.IsNullOrEmpty(fromMod))
                {
                    string st = Path.Combine(fromMod, @"history\states");
                    if (Directory.Exists(st)) return st;
                }
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    if (!d.IsReady) continue;
                    foreach (string prefix in new[] {
                        @"SteamLibrary\steamapps\workshop\content\394360",
                        @"Program Files (x86)\Steam\steamapps\workshop\content\394360",
                        @"Steam\steamapps\workshop\content\394360"
                    })
                    {
                        string cand = Path.Combine(d.RootDirectory.FullName, prefix, workshopId, @"history\states");
                        if (Directory.Exists(cand)) return cand;
                    }
                }
            }
            catch { }
            return fallback;
        }

        public static readonly string[] TargetTags = new[] { "GER", "FRA", "RUS" };

        public static string GetCountryDisplayName(string tag)
        {
            switch (tag)
            {
                case "GER": return "德国 (GER)";
                case "FRA": return "法国公社 (FRA)";
                case "RUS": return "俄国 (RUS)";
                default: return tag;
            }
        }

        public static int CalculateScaledCap(int baseTotal)
        {
            if (baseTotal <= 0) return 0;
            // Matches zz_sk_ai_construction.txt: min(600, max(base, round(base * 600 / 134)))
            int scaled = (int)Math.Round(baseTotal * 600.0 / 134.0, MidpointRounding.AwayFromZero);
            if (scaled > 600) scaled = 600;
            if (scaled < baseTotal) scaled = baseTotal;
            return scaled;
        }

        public static int InferStageFromTotal(int total)
        {
            if (total < 150) return 1;
            if (total < 350) return 2;
            return 3;
        }
    }

    /// <summary>
    /// Streaming Clausewitz script lexer supporting # comments, quoted strings, braces, and = operators.
    /// </summary>
    public sealed class ClausewitzLexer : IDisposable
    {
        public enum TokenKind
        {
            Eof,
            LBrace,
            RBrace,
            Equals,
            Word
        }

        public struct Token
        {
            public TokenKind Kind;
            public string Text;
            public bool WasQuoted;
        }

        private readonly TextReader _reader;
        private int _peek = -2;
        private readonly StringBuilder _sb = new StringBuilder(64);

        public ClausewitzLexer(TextReader reader)
        {
            _reader = reader;
        }

        private int PeekChar()
        {
            if (_peek == -2)
                _peek = _reader.Read();
            return _peek;
        }

        private int ReadChar()
        {
            int c = PeekChar();
            _peek = -2;
            return c;
        }

        public Token NextToken()
        {
            while (true)
            {
                int c = PeekChar();
                if (c < 0)
                    return new Token { Kind = TokenKind.Eof, Text = string.Empty };

                if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '\uFEFF')
                {
                    ReadChar();
                    continue;
                }

                if (c == '#')
                {
                    ReadChar();
                    while (true)
                    {
                        int nc = ReadChar();
                        if (nc < 0 || nc == '\n') break;
                    }
                    continue;
                }

                if (c == '{')
                {
                    ReadChar();
                    return new Token { Kind = TokenKind.LBrace, Text = "{" };
                }

                if (c == '}')
                {
                    ReadChar();
                    return new Token { Kind = TokenKind.RBrace, Text = "}" };
                }

                if (c == '=')
                {
                    ReadChar();
                    return new Token { Kind = TokenKind.Equals, Text = "=" };
                }

                if (c == '"')
                {
                    ReadChar();
                    _sb.Clear();
                    while (true)
                    {
                        int sc = ReadChar();
                        if (sc < 0 || sc == '"') break;
                        if (sc == '\\')
                        {
                            int esc = ReadChar();
                            if (esc < 0) break;
                            _sb.Append((char)esc);
                        }
                        else
                        {
                            _sb.Append((char)sc);
                        }
                    }
                    return new Token { Kind = TokenKind.Word, Text = _sb.ToString(), WasQuoted = true };
                }

                _sb.Clear();
                while (true)
                {
                    int wc = PeekChar();
                    if (wc < 0 || wc == ' ' || wc == '\t' || wc == '\r' || wc == '\n' ||
                        wc == '#' || wc == '{' || wc == '}' || wc == '=' || wc == '"')
                    {
                        break;
                    }
                    _sb.Append((char)ReadChar());
                }
                return new Token { Kind = TokenKind.Word, Text = _sb.ToString(), WasQuoted = false };
            }
        }

        public void SkipBalancedBlock()
        {
            int depth = 1;
            while (depth > 0)
            {
                Token t = NextToken();
                if (t.Kind == TokenKind.Eof) break;
                if (t.Kind == TokenKind.LBrace) depth++;
                else if (t.Kind == TokenKind.RBrace) depth--;
            }
        }

        public void Dispose()
        {
            _reader.Dispose();
        }
    }

    public static class StateAndSaveScanner
    {
        private static readonly Regex DateKeyRegex = new Regex(@"^\d{1,4}\.\d{1,2}\.\d{1,2}$", RegexOptions.Compiled);

        private sealed class ParsedStateInfo
        {
            public string Owner = string.Empty;
            public int Civ;
            public int Mil;
            public int Dock;
            public int TankAsm;
            public int ArtAsm;
            public int EngAsm;
            public int AirAsm;
            public int SteelRef;
            public int AluRef;
            public int RubRef;
        }

        public static Dictionary<string, CountryBenchStats> CreateEmptyTargetMap(bool isBlackIce)
        {
            var map = new Dictionary<string, CountryBenchStats>(StringComparer.OrdinalIgnoreCase);
            foreach (string tag in BenchConfig.TargetTags)
            {
                string name = BenchConfig.GetCountryDisplayName(tag);
                if (isBlackIce && tag == "RUS")
                    name = "俄国/苏联 (SOV->RUS)";
                map[tag] = new CountryBenchStats
                {
                    Tag = tag,
                    DisplayName = name
                };
            }
            return map;
        }

        public static BenchDataset ScanStaticBaseline(
            DataSourceMode mode,
            string title,
            string baseDir,
            string overlayDir,
            bool mapSovToRus)
        {
            var dataset = new BenchDataset
            {
                Mode = mode,
                Title = title
            };

            if (!Directory.Exists(baseDir))
            {
                dataset.NoticeMessage = "未找到目录: " + baseDir;
                return dataset;
            }

            // Build merged file map by filename (overlay overrides base)
            var fileMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in Directory.GetFiles(baseDir, "*.txt", SearchOption.TopDirectoryOnly))
            {
                fileMap[Path.GetFileName(path)] = path;
            }

            int overlayCount = 0;
            if (!string.IsNullOrEmpty(overlayDir) && Directory.Exists(overlayDir))
            {
                foreach (string path in Directory.GetFiles(overlayDir, "*.txt", SearchOption.TopDirectoryOnly))
                {
                    fileMap[Path.GetFileName(path)] = path;
                    overlayCount++;
                }
            }

            var statsMap = CreateEmptyTargetMap(mapSovToRus);
            int parsedFiles = 0;

            foreach (var kv in fileMap.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            {
                ParsedStateInfo info = ParseStateHistoryFile(kv.Value);
                parsedFiles++;
                if (string.IsNullOrEmpty(info.Owner)) continue;

                string canonicalTag = info.Owner.ToUpperInvariant();
                if (mapSovToRus && canonicalTag == "SOV")
                    canonicalTag = "RUS";

                CountryBenchStats st;
                if (!statsMap.TryGetValue(canonicalTag, out st))
                    continue;

                st.OwnedStates++;
                st.Civ += info.Civ;
                st.Mil += info.Mil;
                st.Dock += info.Dock;
                st.TankAsm += info.TankAsm;
                st.ArtAsm += info.ArtAsm;
                st.EngAsm += info.EngAsm;
                st.AirAsm += info.AirAsm;
                st.SteelRef += info.SteelRef;
                st.AluRef += info.AluRef;
                st.RubRef += info.RubRef;
            }

            foreach (string tag in BenchConfig.TargetTags)
            {
                var st = statsMap[tag];
                st.Cap = BenchConfig.CalculateScaledCap(st.Total);
                st.Stage = BenchConfig.InferStageFromTotal(st.Total);
            }

            var snap = new BenchSnapshot
            {
                Year = 1936,
                DateText = "1936.1.1 (静态基线)",
                OrderKey = 19360101L,
                Countries = statsMap
            };

            dataset.Snapshots.Add(snap);
            dataset.Latest = statsMap;
            dataset.HasData = true;
            dataset.Subtitle = overlayCount > 0
                ? string.Format("共扫描 {0} 个州文件（基础 {1} + Super KR 覆盖 {2}）", parsedFiles, baseDir, overlayCount)
                : string.Format("共扫描 {0} 个州文件（目录: {1}）", parsedFiles, baseDir);

            BenchDiagnosticEngine.EvaluateDataset(dataset, isBaselineOrStatic: true);
            return dataset;
        }

        private static ParsedStateInfo ParseStateHistoryFile(string filePath)
        {
            var info = new ParsedStateInfo();
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var sr = new StreamReader(fs, Encoding.UTF8, true))
            using (var lexer = new ClausewitzLexer(sr))
            {
                // Expect top-level `state = { ... }`
                while (true)
                {
                    var t = lexer.NextToken();
                    if (t.Kind == ClausewitzLexer.TokenKind.Eof) break;
                    if (t.Kind == ClausewitzLexer.TokenKind.Word &&
                        t.Text.Equals("state", StringComparison.OrdinalIgnoreCase))
                    {
                        var eq = lexer.NextToken();
                        if (eq.Kind == ClausewitzLexer.TokenKind.Equals)
                        {
                            var lb = lexer.NextToken();
                            if (lb.Kind == ClausewitzLexer.TokenKind.LBrace)
                            {
                                ParseStateBody(lexer, info);
                                break;
                            }
                        }
                    }
                    else if (t.Kind == ClausewitzLexer.TokenKind.LBrace)
                    {
                        lexer.SkipBalancedBlock();
                    }
                }
            }
            return info;
        }

        private static void ParseStateBody(ClausewitzLexer lexer, ParsedStateInfo info)
        {
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word)
                    continue;

                var next = lexer.NextToken();
                if (next.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (next.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    if (key.Text.Equals("history", StringComparison.OrdinalIgnoreCase))
                        ParseHistoryBlock(lexer, info);
                    else
                        lexer.SkipBalancedBlock();
                }
            }
        }

        private static void ParseHistoryBlock(ClausewitzLexer lexer, ParsedStateInfo info)
        {
            // Strict top-level history scanner: skips 193x.x.x date blocks and non-building sub-blocks.
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word)
                    continue;

                var next = lexer.NextToken();
                if (next.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (next.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    if (DateKeyRegex.IsMatch(key.Text))
                    {
                        // Explicitly skip historical date sub-blocks (e.g. 1936.1.1 = { ... }, 1939.1.1 = { ... })
                        lexer.SkipBalancedBlock();
                    }
                    else if (key.Text.Equals("buildings", StringComparison.OrdinalIgnoreCase))
                    {
                        ParseBuildingsBlock(lexer, info);
                    }
                    else
                    {
                        lexer.SkipBalancedBlock();
                    }
                }
                else if (val.Kind == ClausewitzLexer.TokenKind.Word)
                {
                    if (key.Text.Equals("owner", StringComparison.OrdinalIgnoreCase))
                    {
                        info.Owner = val.Text.Trim();
                    }
                }
            }
        }

        private static void ParseBuildingsBlock(ClausewitzLexer lexer, ParsedStateInfo info)
        {
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word)
                    continue;

                var next = lexer.NextToken();
                if (next.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (next.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    // Skip province-level blocks like 6380 = { naval_base = 5 }
                    lexer.SkipBalancedBlock();
                }
                else if (val.Kind == ClausewitzLexer.TokenKind.Word)
                {
                    int amount = ParseIntSafe(val.Text);
                    if (amount > 0)
                        AddBuildingCount(info, key.Text, amount);
                }
            }
        }

        public static BenchDataset ScanHoi4SaveFile(string savePath)
        {
            var dataset = new BenchDataset
            {
                Mode = DataSourceMode.PlaintextSave,
                Title = "HOI4 存档扫描"
            };

            if (string.IsNullOrEmpty(savePath) || !File.Exists(savePath))
            {
                dataset.NoticeMessage = "请选择有效的 .hoi4 存档文件。";
                return dataset;
            }

            string header = string.Empty;
            using (var fs = new FileStream(savePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                byte[] buf = new byte[16];
                int n = fs.Read(buf, 0, buf.Length);
                int offset = (n >= 3 && buf[0] == 0xEF && buf[1] == 0xBB && buf[2] == 0xBF) ? 3 : 0;
                header = Encoding.ASCII.GetString(buf, offset, n - offset);
            }

            if (header.StartsWith("HOI4bin", StringComparison.OrdinalIgnoreCase))
            {
                dataset.IsBinarySaveBlocked = true;
                dataset.Subtitle = "文件: " + Path.GetFileName(savePath);
                dataset.NoticeMessage =
                    "检测到当前存档为二进制格式（HOI4bin，settings.txt 中 save_as_binary=yes）。\r\n" +
                    "二进制存档无法直接作为明文解析。\r\n" +
                    "建议方案：\r\n" +
                    "1. 直接切换到【对局实时追踪 (logs\\game.log)】读取 SK_BENCH 周报数据（推荐，零性能开销）；\r\n" +
                    "2. 或在 C:\\Users\\admin\\Documents\\Paradox Interactive\\Hearts of Iron IV\\settings.txt 中将 save_as_binary=yes 改为 save_as_binary=no 后重新存盘再扫描。";
                return dataset;
            }

            if (!header.StartsWith("HOI4txt", StringComparison.OrdinalIgnoreCase))
            {
                dataset.NoticeMessage = "未知存档格式（文件头不是 HOI4txt 或 HOI4bin）: " + Path.GetFileName(savePath);
                return dataset;
            }

            var statsMap = CreateEmptyTargetMap(isBlackIce: false);
            string saveDate = "存档日期未知";
            int parsedStates = 0;

            using (var fs = new FileStream(savePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var sr = new StreamReader(fs, Encoding.UTF8, true))
            using (var lexer = new ClausewitzLexer(sr))
            {
                while (true)
                {
                    var key = lexer.NextToken();
                    if (key.Kind == ClausewitzLexer.TokenKind.Eof) break;
                    if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                    {
                        lexer.SkipBalancedBlock();
                        continue;
                    }
                    if (key.Kind != ClausewitzLexer.TokenKind.Word) continue;

                    if (key.Text.Equals("HOI4txt", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var eq = lexer.NextToken();
                    if (eq.Kind != ClausewitzLexer.TokenKind.Equals)
                    {
                        if (eq.Kind == ClausewitzLexer.TokenKind.LBrace)
                            lexer.SkipBalancedBlock();
                        continue;
                    }

                    var val = lexer.NextToken();
                    if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                    {
                        if (key.Text.Equals("states", StringComparison.OrdinalIgnoreCase))
                        {
                            parsedStates = ParseSaveStatesBlock(lexer, statsMap);
                            break; // Stop immediately once states={} is parsed
                        }
                        else
                        {
                            lexer.SkipBalancedBlock();
                        }
                    }
                    else if (val.Kind == ClausewitzLexer.TokenKind.Word)
                    {
                        if (key.Text.Equals("date", StringComparison.OrdinalIgnoreCase))
                            saveDate = val.Text;
                    }
                }
            }

            foreach (string tag in BenchConfig.TargetTags)
            {
                var st = statsMap[tag];
                // Without baseline history, estimate stage from total; cap cannot be reliably known unless from 1936 baseline
                st.Stage = BenchConfig.InferStageFromTotal(st.Total);
                st.Cap = st.Tag == "GER" ? 600 : 0;
            }

            int year = ParseYearFromDateText(saveDate);
            var snap = new BenchSnapshot
            {
                Year = year > 0 ? year : 1936,
                DateText = saveDate,
                OrderKey = ParseDateOrderKey(saveDate, 0),
                Countries = statsMap
            };

            dataset.Snapshots.Add(snap);
            dataset.Latest = statsMap;
            dataset.HasData = parsedStates > 0;
            dataset.Subtitle = string.Format("明文存档 {0} | 日期: {1} | 已解析 {2} 个州",
                Path.GetFileName(savePath), saveDate, parsedStates);
            if (!dataset.HasData)
                dataset.NoticeMessage = "存档中未找到有效的 states = { ... } 区块。";
            else
                BenchDiagnosticEngine.EvaluateDataset(dataset, isBaselineOrStatic: true);

            return dataset;
        }

        private static int ParseSaveStatesBlock(ClausewitzLexer lexer, Dictionary<string, CountryBenchStats> statsMap)
        {
            int stateCount = 0;
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word) continue;

                var eq = lexer.NextToken();
                if (eq.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (eq.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    stateCount++;
                    var info = new ParsedStateInfo();
                    ParseSaveSingleState(lexer, info);
                    if (!string.IsNullOrEmpty(info.Owner))
                    {
                        CountryBenchStats st;
                        if (statsMap.TryGetValue(info.Owner.ToUpperInvariant(), out st))
                        {
                            st.OwnedStates++;
                            st.Civ += info.Civ;
                            st.Mil += info.Mil;
                            st.Dock += info.Dock;
                            st.TankAsm += info.TankAsm;
                            st.ArtAsm += info.ArtAsm;
                            st.EngAsm += info.EngAsm;
                            st.AirAsm += info.AirAsm;
                            st.SteelRef += info.SteelRef;
                            st.AluRef += info.AluRef;
                            st.RubRef += info.RubRef;
                        }
                    }
                }
            }
            return stateCount;
        }

        private static void ParseSaveSingleState(ClausewitzLexer lexer, ParsedStateInfo info)
        {
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word) continue;

                var eq = lexer.NextToken();
                if (eq.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (eq.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    if (key.Text.Equals("buildings", StringComparison.OrdinalIgnoreCase))
                        ParseSaveBuildingsBlock(lexer, info);
                    else
                        lexer.SkipBalancedBlock();
                }
                else if (val.Kind == ClausewitzLexer.TokenKind.Word)
                {
                    if (key.Text.Equals("owner", StringComparison.OrdinalIgnoreCase))
                        info.Owner = val.Text.Trim();
                }
            }
        }

        private static void ParseSaveBuildingsBlock(ClausewitzLexer lexer, ParsedStateInfo info)
        {
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word) continue;

                var eq = lexer.NextToken();
                if (eq.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (eq.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    // Plaintext HOI4 saves may store `industrial_complex = { level = 5 ... }` or array of `{ level = 1 }`
                    int lvl = SumSaveBuildingLevels(lexer);
                    if (lvl > 0)
                        AddBuildingCount(info, key.Text, lvl);
                }
                else if (val.Kind == ClausewitzLexer.TokenKind.Word)
                {
                    int lvl = ParseIntSafe(val.Text);
                    if (lvl > 0)
                        AddBuildingCount(info, key.Text, lvl);
                }
            }
        }

        private static int SumSaveBuildingLevels(ClausewitzLexer lexer)
        {
            int total = 0;
            while (true)
            {
                var key = lexer.NextToken();
                if (key.Kind == ClausewitzLexer.TokenKind.Eof || key.Kind == ClausewitzLexer.TokenKind.RBrace)
                    break;
                if (key.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    total += SumSaveBuildingLevels(lexer);
                    continue;
                }
                if (key.Kind != ClausewitzLexer.TokenKind.Word) continue;

                var eq = lexer.NextToken();
                if (eq.Kind != ClausewitzLexer.TokenKind.Equals)
                {
                    if (eq.Kind == ClausewitzLexer.TokenKind.LBrace)
                        lexer.SkipBalancedBlock();
                    continue;
                }

                var val = lexer.NextToken();
                if (val.Kind == ClausewitzLexer.TokenKind.LBrace)
                {
                    lexer.SkipBalancedBlock();
                }
                else if (val.Kind == ClausewitzLexer.TokenKind.Word)
                {
                    if (key.Text.Equals("level", StringComparison.OrdinalIgnoreCase))
                        total += ParseIntSafe(val.Text);
                }
            }
            return total;
        }

        private static void AddBuildingCount(ParsedStateInfo info, string buildingKey, int amount)
        {
            switch (buildingKey.ToLowerInvariant())
            {
                case "industrial_complex": info.Civ += amount; break;
                case "arms_factory": info.Mil += amount; break;
                case "dockyard": info.Dock += amount; break;
                case "tank_assembly": info.TankAsm += amount; break;
                case "artillery_assembly": info.ArtAsm += amount; break;
                case "engine_assembly": info.EngAsm += amount; break;
                case "air_assembly": info.AirAsm += amount; break;
                case "steel_refinery": info.SteelRef += amount; break;
                case "aluminium_refinery": info.AluRef += amount; break;
                case "synthetic_rubber_refinery": info.RubRef += amount; break;
            }
        }

        public static int ParseIntSafe(string text)
        {
            int iv;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out iv))
                return iv;
            double dv;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out dv))
                return (int)Math.Round(dv, MidpointRounding.AwayFromZero);
            return 0;
        }

        public static int ParseYearFromDateText(string dateText)
        {
            if (string.IsNullOrEmpty(dateText)) return 0;
            var m = Regex.Match(dateText, @"\b(19\d\d|20\d\d)\b");
            if (m.Success) return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var m2 = Regex.Match(dateText, @"(\d{4})");
            if (m2.Success) return int.Parse(m2.Groups[1].Value, CultureInfo.InvariantCulture);
            return 0;
        }

        public static long ParseDateOrderKey(string dateText, int fallbackSeq)
        {
            if (!string.IsNullOrEmpty(dateText))
            {
                var m = Regex.Match(dateText, @"(\d{4})\.(\d{1,2})\.(\d{1,2})");
                if (m.Success)
                {
                    int y = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    int mo = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    int d = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                    return (long)y * 10000L + mo * 100L + d;
                }
            }
            return fallbackSeq;
        }
    }

    public static class GameLogBenchParser
    {
        // Format: SK_BENCH|<year>|<date_text>|<TAG>|<civ>|<mil>|<dock>|<cap>|<stage>|<krai>|<tank_asm>|<art_asm>|<eng_asm>|<air_asm>|<steel_ref>|<alu_ref>|<rub_ref>
        public static BenchDataset ParseGameLogFile(string logPath)
        {
            var dataset = new BenchDataset
            {
                Mode = DataSourceMode.LiveGameLog,
                Title = "对局实时追踪 (game.log SK_BENCH)"
            };

            if (string.IsNullOrEmpty(logPath) || !File.Exists(logPath))
            {
                dataset.NoticeMessage = "未找到日志文件: " + logPath;
                return dataset;
            }

            var lines = new List<string>();
            using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var sr = new StreamReader(fs, Encoding.UTF8, true))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    if (line.IndexOf("SK_BENCH|", StringComparison.Ordinal) >= 0)
                        lines.Add(line);
                }
            }

            return ParseBenchLines(lines, "日志文件: " + logPath);
        }

        public static BenchDataset ParseBenchLines(IEnumerable<string> lines, string subtitleSource)
        {
            var dataset = new BenchDataset
            {
                Mode = DataSourceMode.LiveGameLog,
                Title = "对局实时追踪 (SK_BENCH)"
            };

            var snapshotsByDate = new Dictionary<string, BenchSnapshot>(StringComparer.OrdinalIgnoreCase);
            var orderedSnapshots = new List<BenchSnapshot>();
            int seq = 0;
            int recordCount = 0;

            foreach (string raw in lines)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                int idx = raw.IndexOf("SK_BENCH|", StringComparison.Ordinal);
                if (idx < 0) continue;

                string payload = raw.Substring(idx);
                string[] parts = payload.Split('|');
                if (parts.Length < 17) continue;

                int year = StateAndSaveScanner.ParseIntSafe(parts[1].Trim());
                string dateText = parts[2].Trim();
                string tag = parts[3].Trim().ToUpperInvariant();
                if (tag != "GER" && tag != "FRA" && tag != "RUS") continue;

                if (string.IsNullOrEmpty(dateText))
                    dateText = year.ToString(CultureInfo.InvariantCulture);

                string snapKey = year.ToString(CultureInfo.InvariantCulture) + "|" + dateText;
                BenchSnapshot snap;
                if (!snapshotsByDate.TryGetValue(snapKey, out snap))
                {
                    seq++;
                    snap = new BenchSnapshot
                    {
                        Year = year,
                        DateText = dateText,
                        OrderKey = StateAndSaveScanner.ParseDateOrderKey(dateText, seq)
                    };
                    snapshotsByDate[snapKey] = snap;
                    orderedSnapshots.Add(snap);
                }

                var st = new CountryBenchStats
                {
                    Tag = tag,
                    DisplayName = BenchConfig.GetCountryDisplayName(tag),
                    OwnedStates = -1, // Not emitted in SK_BENCH telemetry
                    Civ = StateAndSaveScanner.ParseIntSafe(parts[4].Trim()),
                    Mil = StateAndSaveScanner.ParseIntSafe(parts[5].Trim()),
                    Dock = StateAndSaveScanner.ParseIntSafe(parts[6].Trim()),
                    Cap = StateAndSaveScanner.ParseIntSafe(parts[7].Trim()),
                    Stage = StateAndSaveScanner.ParseIntSafe(parts[8].Trim()),
                    KraiActive = StateAndSaveScanner.ParseIntSafe(parts[9].Trim()),
                    TankAsm = StateAndSaveScanner.ParseIntSafe(parts[10].Trim()),
                    ArtAsm = StateAndSaveScanner.ParseIntSafe(parts[11].Trim()),
                    EngAsm = StateAndSaveScanner.ParseIntSafe(parts[12].Trim()),
                    AirAsm = StateAndSaveScanner.ParseIntSafe(parts[13].Trim()),
                    SteelRef = StateAndSaveScanner.ParseIntSafe(parts[14].Trim()),
                    AluRef = StateAndSaveScanner.ParseIntSafe(parts[15].Trim()),
                    RubRef = StateAndSaveScanner.ParseIntSafe(parts[16].Trim())
                };
                if (st.Stage < 1 || st.Stage > 3)
                    st.Stage = BenchConfig.InferStageFromTotal(st.Total);

                snap.Countries[tag] = st;
                recordCount++;
            }

            if (orderedSnapshots.Count == 0)
            {
                dataset.Subtitle = subtitleSource;
                dataset.NoticeMessage =
                    "日志中暂未发现 SK_BENCH| 记录。\r\n" +
                    "请确认已启用 Super KR mod 并开始对局（on_startup 与每周 on_weekly 会自动输出 SK_BENCH 到 game.log）。";
                return dataset;
            }

            // Carry forward missing country entries if a snapshot only emitted subset of tags
            var runningLatest = StateAndSaveScanner.CreateEmptyTargetMap(isBlackIce: false);
            foreach (var snap in orderedSnapshots)
            {
                foreach (string tag in BenchConfig.TargetTags)
                {
                    CountryBenchStats cur;
                    if (snap.Countries.TryGetValue(tag, out cur))
                        runningLatest[tag] = cur.Clone();
                    else if (runningLatest[tag].Total > 0)
                        snap.Countries[tag] = runningLatest[tag].Clone();
                    else
                        snap.Countries[tag] = runningLatest[tag].Clone();
                }
            }

            dataset.Snapshots = orderedSnapshots;
            dataset.Latest = orderedSnapshots[orderedSnapshots.Count - 1].Countries;
            dataset.HasData = true;
            dataset.Subtitle = string.Format("{0} | 共解析 {1} 条 SK_BENCH 记录 / {2} 个时间点 | 最新日期: {3}",
                subtitleSource, recordCount, orderedSnapshots.Count, orderedSnapshots[orderedSnapshots.Count - 1].DateText);

            BenchDiagnosticEngine.EvaluateDataset(dataset, isBaselineOrStatic: false);
            return dataset;
        }

        public static List<string> BuildSimulatedBenchSamples(bool includeStressAnomaly)
        {
            var lines = new List<string>
            {
                // 1936.1.1 startup (Stage 1)
                "[12:00:01][1936.01.01.12]: SK_BENCH|1936|1936.1.1|GER|74|37|23|600|1|0|3|3|3|3|5|2|0",
                "[12:00:01][1936.01.01.12]: SK_BENCH|1936|1936.1.1|FRA|49|23|15|390|1|0|1|2|1|1|3|2|0",
                "[12:00:01][1936.01.01.12]: SK_BENCH|1936|1936.1.1|RUS|61|27|15|461|1|0|1|1|2|1|2|1|0",

                // 1937.1.1 (Stage 1 civ build-up)
                "[12:01:05][1937.01.01.12]: SK_BENCH|1937|1937.1.1|GER|98|44|25|600|1|0|1|1|1|2|6|3|1",
                "[12:01:05][1937.01.01.12]: SK_BENCH|1937|1937.1.1|FRA|64|29|16|390|1|0|1|1|1|2|4|2|1",
                "[12:01:05][1937.01.01.12]: SK_BENCH|1937|1937.1.1|RUS|78|33|16|461|1|0|1|1|1|2|4|2|1",

                // 1938.7.1 (Stage 2 pre-war transition)
                "[12:02:10][1938.07.01.12]: SK_BENCH|1938|1938.7.1|GER|112|92|28|600|2|0|2|3|2|3|7|4|2",
                "[12:02:10][1938.07.01.12]: SK_BENCH|1938|1938.7.1|FRA|72|58|19|390|2|0|2|2|2|3|4|3|1",
                "[12:02:10][1938.07.01.12]: SK_BENCH|1938|1938.7.1|RUS|86|70|18|461|2|0|2|2|2|3|5|3|1",

                // 1939.9.1 (WK2 outbreak, Stage 2 -> Stage 3)
                "[12:03:22][1939.09.01.12]: SK_BENCH|1939|1939.9.1|GER|118|195|35|600|2|0|4|4|4|5|8|5|4",
                "[12:03:22][1939.09.01.12]: SK_BENCH|1939|1939.9.1|FRA|76|138|22|390|2|0|3|3|3|4|5|3|2",
                "[12:03:22][1939.09.01.12]: SK_BENCH|1939|1939.9.1|RUS|92|154|20|461|2|0|3|3|3|4|6|4|2",

                // 1941.6.1 (Stage 3 war economy)
                "[12:04:40][1941.06.01.12]: SK_BENCH|1941|1941.6.1|GER|132|340|48|600|3|0|6|7|5|7|8|5|4",
                "[12:04:40][1941.06.01.12]: SK_BENCH|1941|1941.6.1|FRA|82|218|28|390|3|0|5|6|4|6|5|3|2",
                "[12:04:40][1941.06.01.12]: SK_BENCH|1941|1941.6.1|RUS|98|268|24|461|3|0|5|6|5|6|6|4|2"
            };

            if (includeStressAnomaly)
            {
                // 1942.1.1 synthetic anomaly check: RUS over-industrialized + FRA cap overflow (> Cap+4)
                lines.Add("[12:05:55][1942.01.01.12]: SK_BENCH|1942|1942.1.1|GER|135|395|52|600|3|1|6|7|5|7|8|5|4");
                lines.Add("[12:05:55][1942.01.01.12]: SK_BENCH|1942|1942.1.1|FRA|95|275|28|390|3|1|6|7|5|8|5|3|2"); // Total=398 > Cap+4 (394), Asm=26 > 25
                lines.Add("[12:05:55][1942.01.01.12]: SK_BENCH|1942|1942.1.1|RUS|115|425|24|461|3|1|6|7|5|7|6|4|2"); // RUS Mil > GER Mil * 1.05 & Cap overflow
            }

            return lines;
        }
    }

    public static class BenchDiagnosticEngine
    {
        public static void EvaluateDataset(BenchDataset dataset, bool isBaselineOrStatic)
        {
            dataset.Diagnostics.Clear();
            foreach (string tag in BenchConfig.TargetTags)
                dataset.CountryStatus[tag] = DiagnosticSeverity.Ok;

            CountryBenchStats ger, fra, rus;
            dataset.Latest.TryGetValue("GER", out ger);
            dataset.Latest.TryGetValue("FRA", out fra);
            dataset.Latest.TryGetValue("RUS", out rus);

            if (ger == null || fra == null || rus == null)
                return;

            // ---- Standard A: Power Ratios & Two-Front Balance (Anchor GER = 1.00x) ----
            if (ger.Total <= 0)
            {
                dataset.Diagnostics.Add(new DiagnosticItem
                {
                    Category = "标准 A",
                    Severity = DiagnosticSeverity.Alert,
                    Tag = "GER",
                    Title = "德国锚点数据缺失",
                    Detail = "GER 总厂为 0，无法计算以德国为基准的欧陆比例。"
                });
                dataset.CountryStatus["GER"] = DiagnosticSeverity.Alert;
            }
            else
            {
                double fraRatio = (double)fra.Total / ger.Total;
                double rusRatio = (double)rus.Total / ger.Total;
                double coalitionRatio = (double)(fra.Total + rus.Total) / ger.Total;

                // 1. FRA / GER
                DiagnosticSeverity fraSev;
                string fraMsg;
                if (fraRatio < 0.45)
                {
                    fraSev = DiagnosticSeverity.Alert;
                    fraMsg = string.Format("FRA/GER = {0:F2}x (< 0.45x)：公社偏弱易速崩！健康区间 0.55x–0.80x（1936 基线 ~0.63x）。", fraRatio);
                }
                else if (fraRatio > 0.90)
                {
                    fraSev = DiagnosticSeverity.Alert;
                    fraMsg = string.Format("FRA/GER = {0:F2}x (> 0.90x)：公社过强，西线平衡可能失控！健康区间 0.55x–0.80x。", fraRatio);
                }
                else if (fraRatio < 0.55 || fraRatio > 0.80)
                {
                    fraSev = DiagnosticSeverity.Warn;
                    fraMsg = string.Format("FRA/GER = {0:F2}x（接近边界，健康区间 0.55x–0.80x，1936 基线 ~0.63x）。", fraRatio);
                }
                else
                {
                    fraSev = DiagnosticSeverity.Ok;
                    fraMsg = string.Format("FRA/GER = {0:F2}x（处于健康区间 0.55x–0.80x，1936 基线 ~0.63x）。", fraRatio);
                }
                AddDiag(dataset, "标准 A · 西线比例", fraSev, "FRA", "FRA / GER 总厂比", fraMsg);

                // 2. RUS / GER + Military redline
                DiagnosticSeverity rusSev = DiagnosticSeverity.Ok;
                var rusNotes = new List<string>();
                bool rusMilHard = rus.Mil > ger.Mil * 1.05;
                bool rusTotHard = rus.Total >= ger.Total;

                if (rusMilHard || rusTotHard)
                {
                    // 1936 initial setup has RUS 33 mil vs GER 30 mil; warn on static baseline if total is still < 0.85x, alert during runtime or when total >= GER
                    bool onlyInitialMilEdge = isBaselineOrStatic && !rusTotHard && rusRatio <= 0.85;
                    rusSev = onlyInitialMilEdge ? DiagnosticSeverity.Warn : DiagnosticSeverity.Alert;
                    rusNotes.Add(string.Format("预警「俄国工业过硬」：RUS/GER 总厂 {0:F2}x，军工 {1} vs GER {2}（触发红线：RUS 军工 > GER*1.05 或 RUS 总厂 >= GER{3}）。",
                        rusRatio, rus.Mil, ger.Mil, onlyInitialMilEdge ? "；1936 静态初始略超，需跟踪开局后德国反超" : ""));
                }
                else if (rusRatio < 0.55)
                {
                    rusSev = DiagnosticSeverity.Alert;
                    rusNotes.Add(string.Format("预警「俄国工业偏弱」：RUS/GER = {0:F2}x (< 0.55x，健康区间 0.65x–0.85x)。", rusRatio));
                }
                else if (rusRatio < 0.65 || rusRatio > 0.85)
                {
                    rusSev = DiagnosticSeverity.Warn;
                    rusNotes.Add(string.Format("RUS/GER = {0:F2}x（偏离健康区间 0.65x–0.85x，需关注东线节奏；军工 {1} vs GER {2}）。",
                        rusRatio, rus.Mil, ger.Mil));
                }
                else
                {
                    rusNotes.Add(string.Format("RUS/GER = {0:F2}x（处于健康区间 0.65x–0.85x，军工 {1} vs GER {2}）。",
                        rusRatio, rus.Mil, ger.Mil));
                }
                AddDiag(dataset, "标准 A · 东线比例", rusSev, "RUS", "RUS / GER 总厂比与军工红线", string.Join(" ", rusNotes));

                // 3. (FRA + RUS) / GER Two-front combined
                DiagnosticSeverity coSev;
                string coMsg;
                if (coalitionRatio < 1.15)
                {
                    coSev = DiagnosticSeverity.Alert;
                    coMsg = string.Format("(FRA+RUS)/GER = {0:F2}x (< 1.15x)：协约/国际两线偏弱（健康区间 1.25x–1.65x，1936 基线 ~1.38x）。", coalitionRatio);
                }
                else if (coalitionRatio > 1.80)
                {
                    coSev = DiagnosticSeverity.Alert;
                    coMsg = string.Format("(FRA+RUS)/GER = {0:F2}x (> 1.80x)：德国两线承压过重（健康区间 1.25x–1.65x）。", coalitionRatio);
                }
                else if (coalitionRatio < 1.25 || coalitionRatio > 1.65)
                {
                    coSev = DiagnosticSeverity.Warn;
                    coMsg = string.Format("(FRA+RUS)/GER = {0:F2}x（接近两线平衡边界，健康区间 1.25x–1.65x）。", coalitionRatio);
                }
                else
                {
                    coSev = DiagnosticSeverity.Ok;
                    coMsg = string.Format("(FRA+RUS)/GER = {0:F2}x（处于两线合力健康区间 1.25x–1.65x，1936 基线 ~1.38x）。", coalitionRatio);
                }
                AddDiag(dataset, "标准 A · 两线合力", coSev, "ALL", "(FRA + RUS) / GER 两线比", coMsg);
            }

            // ---- Standard B: Super KR 3-Stage Ratios, Assembly Caps & 600 Scaled Cap ----
            foreach (string tag in BenchConfig.TargetTags)
            {
                CountryBenchStats st = dataset.Latest[tag];
                int stage = st.Stage > 0 ? st.Stage : BenchConfig.InferStageFromTotal(st.Total);

                // B1. Stage ratio check
                double mainMilPct = st.MilShareOfMain * 100.0;
                double totMilPct = st.MilShareOfTotal * 100.0;
                double totCivPct = st.CivShareOfTotal * 100.0;

                DiagnosticSeverity ratioSev = DiagnosticSeverity.Ok;
                string ratioMsg;
                if (stage == 1)
                {
                    // Stage 1 (<150): target 60% civ / 20% mil build ratio (~25% mil of main)
                    if (isBaselineOrStatic)
                    {
                        ratioMsg = string.Format("Stage 1（总厂 {0} < 150）：民/军/船 = {1}/{2}/{3}（总厂民工 {4:F1}% / 军工 {5:F1}%，主厂军工 {6:F1}%）；基线期目标建厂比 民60%/军20%。",
                            st.Total, st.Civ, st.Mil, st.Dock, totCivPct, totMilPct, mainMilPct);
                    }
                    else if (mainMilPct > 45.0)
                    {
                        ratioSev = DiagnosticSeverity.Warn;
                        ratioMsg = string.Format("Stage 1 主厂军工占比 {0:F1}% 偏高（常规应先铺民工：民60%/军20%，理想主厂军工 ~25%–35%）。", mainMilPct);
                    }
                    else
                    {
                        ratioMsg = string.Format("Stage 1 工业配比健康：总厂民 {0:F1}% / 军 {1:F1}%（主厂军工 {2:F1}%）。", totCivPct, totMilPct, mainMilPct);
                    }
                }
                else if (stage == 2)
                {
                    // Stage 2 (150-349 or war): target 60% mil / 15% civ (mil share climbing toward 55%+)
                    if (mainMilPct < 45.0)
                    {
                        ratioSev = DiagnosticSeverity.Warn;
                        ratioMsg = string.Format("Stage 2 主厂军工占比仅 {0:F1}%（未向 55%+ 爬升，请检查 AI 是否仍在过度造民工）。", mainMilPct);
                    }
                    else
                    {
                        ratioMsg = string.Format("Stage 2 军工转产正常：总厂民 {0:F1}% / 军 {1:F1}%（主厂军工 {2:F1}%，目标向 55%+ 爬升）。", totCivPct, totMilPct, mainMilPct);
                    }
                }
                else
                {
                    // Stage 3 (>=350): mil sprint >= 65%
                    if (mainMilPct < 60.0)
                    {
                        ratioSev = DiagnosticSeverity.Alert;
                        ratioMsg = string.Format("Stage 3 主厂军工占比 {0:F1}% 低于冲刺目标（宜 >= 65%，总厂军工 {1:F1}%）。", mainMilPct, totMilPct);
                    }
                    else if (mainMilPct < 65.0)
                    {
                        ratioSev = DiagnosticSeverity.Warn;
                        ratioMsg = string.Format("Stage 3 主厂军工占比 {0:F1}% 接近目标下沿（宜 >= 65%）。", mainMilPct);
                    }
                    else
                    {
                        ratioMsg = string.Format("Stage 3 军工冲刺达标：主厂军工 {0:F1}%（总厂军工 {1:F1}% >= 65% 目标）。", mainMilPct, totMilPct);
                    }
                }
                AddDiag(dataset, "标准 B · 阶段配比", ratioSev, tag, tag + " Stage " + stage + " 配比", ratioMsg);

                // B2. Assembly plant quota check
                int capTank, capArt, capEng, capAir, capSum;
                if (stage == 1)
                {
                    capTank = 1; capArt = 1; capEng = 1; capAir = 2; capSum = 5;
                }
                else if (stage == 2)
                {
                    int bonus = st.Total / 100;
                    capTank = 1 + bonus; capArt = 1 + bonus; capEng = 1 + bonus; capAir = 2 + bonus;
                    capSum = capTank + capArt + capEng + capAir;
                }
                else
                {
                    capTank = 6; capArt = 7; capEng = 5; capAir = 7; capSum = 25;
                }

                bool asmOver = st.TankAsm > capTank || st.ArtAsm > capArt || st.EngAsm > capEng || st.AirAsm > capAir || st.TotalAsm > 25;
                DiagnosticSeverity asmSev = DiagnosticSeverity.Ok;
                string asmMsg;
                if (st.TotalAsm > 25)
                {
                    asmSev = DiagnosticSeverity.Alert;
                    asmMsg = string.Format("装配厂合计 {0} 超出硬上限 25！（坦{1}/{2} 炮{3}/{4} 发{5}/{6} 空{7}/{8}）",
                        st.TotalAsm, st.TankAsm, capTank, st.ArtAsm, capArt, st.EngAsm, capEng, st.AirAsm, capAir);
                }
                else if (asmOver)
                {
                    // Note: 1936 baseline states in Super KR (like GER 3/3/3/3) start above Stage 1 AI queue caps
                    asmSev = isBaselineOrStatic ? DiagnosticSeverity.Warn : DiagnosticSeverity.Warn;
                    asmMsg = string.Format("装配厂当前 {0}/{1}/{2}/{3}（合 {4}）高于 Stage {5} AI 建造上限 {6}/{7}/{8}/{9}（合 {10}）{11}。",
                        st.TankAsm, st.ArtAsm, st.EngAsm, st.AirAsm, st.TotalAsm, stage,
                        capTank, capArt, capEng, capAir, capSum,
                        isBaselineOrStatic ? "（若为 1936 初始继承属正常，AI 不会继续追加）" : "（AI 应暂停追加对应装配厂）");
                }
                else
                {
                    asmMsg = string.Format("装配厂合规：坦{0}/炮{1}/发{2}/空{3}（合计 {4} <= Stage {5} 上限 {6}，硬上限 25）。",
                        st.TankAsm, st.ArtAsm, st.EngAsm, st.AirAsm, st.TotalAsm, stage, capSum);
                }
                AddDiag(dataset, "标准 B · 装配配额", asmSev, tag, tag + " 装配厂配额", asmMsg);

                // B3. 600 Scaled Factory Cap check
                if (st.Cap > 0)
                {
                    double pct = st.CapProgress * 100.0;
                    if (st.Total > st.Cap + 4)
                    {
                        AddDiag(dataset, "标准 B · 600 封顶", DiagnosticSeverity.Alert, tag,
                            tag + " 封顶刹车异常",
                            string.Format("总厂 {0} 超出 Cap+4 ({1}+4)！达成率 {2:F1}%，请排查 zz_sk_ai_enforce_factory_cap 削减或吞并/战争工厂突增。",
                                st.Total, st.Cap, pct));
                    }
                    else if (st.Total > st.Cap)
                    {
                        AddDiag(dataset, "标准 B · 600 封顶", DiagnosticSeverity.Warn, tag,
                            tag + " 接近/微超封顶等待周削减",
                            string.Format("总厂 {0} 微超 Cap ({1})，在每周最多削减 4 厂缓冲区间内（达成率 {2:F1}%）。",
                                st.Total, st.Cap, pct));
                    }
                    else
                    {
                        AddDiag(dataset, "标准 B · 600 封顶", DiagnosticSeverity.Ok, tag,
                            tag + " 封顶合规",
                            string.Format("总厂 {0} / Cap {1}（封顶达成率 {2:F1}%）。", st.Total, st.Cap, pct));
                    }
                }
            }
        }

        private static void AddDiag(BenchDataset ds, string category, DiagnosticSeverity sev, string tag, string title, string detail)
        {
            ds.Diagnostics.Add(new DiagnosticItem
            {
                Category = category,
                Severity = sev,
                Tag = tag,
                Title = title,
                Detail = detail
            });

            if (tag == "ALL")
            {
                foreach (string t in BenchConfig.TargetTags)
                    EscalateStatus(ds, t, sev);
            }
            else
            {
                EscalateStatus(ds, tag, sev);
            }
        }

        private static void EscalateStatus(BenchDataset ds, string tag, DiagnosticSeverity sev)
        {
            DiagnosticSeverity cur;
            if (!ds.CountryStatus.TryGetValue(tag, out cur) || sev > cur)
                ds.CountryStatus[tag] = sev;
        }

        public static string SeverityBadge(DiagnosticSeverity sev)
        {
            switch (sev)
            {
                case DiagnosticSeverity.Ok: return "正常";
                case DiagnosticSeverity.Warn: return "注意";
                case DiagnosticSeverity.Alert: return "预警";
                default: return "未知";
            }
        }

        public static string BuildMarkdownReport(BenchDataset ds, BaselineCompareBundle compareBundle)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Super KR 工厂数据基准测试与平衡性诊断报告");
            sb.AppendLine();
            sb.AppendLine("- **生成时间**: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("- **当前数据源**: " + ds.Title);
            if (!string.IsNullOrEmpty(ds.Subtitle))
                sb.AppendLine("- **数据说明**: " + ds.Subtitle);
            sb.AppendLine();

            if (!string.IsNullOrEmpty(ds.NoticeMessage))
            {
                sb.AppendLine("> **提示**: " + ds.NoticeMessage.Replace("\r\n", " "));
                sb.AppendLine();
            }

            if (ds.HasData)
            {
                sb.AppendLine("## 一、三国核心工业指标快照（以 GER = 1.00x 为锚点）");
                sb.AppendLine();
                sb.AppendLine("| 国家 | 州数 | 民工 | 军工 | 船坞 | 总厂 | 对德比 | 主厂军工% | 封顶 Cap | 达成率 | Stage | 装配(坦/炮/发/空=合) | 精炼(钢/铝/橡=合) | 状态 |");
                sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: | --- | --- | :---: |");

                CountryBenchStats ger = ds.Latest.ContainsKey("GER") ? ds.Latest["GER"] : null;
                int gerTot = ger != null ? ger.Total : 0;

                foreach (string tag in BenchConfig.TargetTags)
                {
                    CountryBenchStats st = ds.Latest[tag];
                    string ratioStr = gerTot > 0 ? ((double)st.Total / gerTot).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                    string capStr = st.Cap > 0 ? st.Cap.ToString(CultureInfo.InvariantCulture) : "-";
                    string capPctStr = st.Cap > 0 ? (st.CapProgress * 100.0).ToString("F1", CultureInfo.InvariantCulture) + "%" : "-";
                    string statesStr = st.OwnedStates >= 0 ? st.OwnedStates.ToString(CultureInfo.InvariantCulture) : "-";
                    string asmStr = string.Format("{0}/{1}/{2}/{3}={4}", st.TankAsm, st.ArtAsm, st.EngAsm, st.AirAsm, st.TotalAsm);
                    string refStr = string.Format("{0}/{1}/{2}={3}", st.SteelRef, st.AluRef, st.RubRef, st.TotalRef);
                    string badge = SeverityBadge(ds.CountryStatus.ContainsKey(tag) ? ds.CountryStatus[tag] : DiagnosticSeverity.Ok);

                    sb.AppendFormat("| {0} | {1} | {2} | {3} | {4} | **{5}** | {6} | {7:F1}% | {8} | {9} | S{10} | {11} | {12} | {13} |\r\n",
                        st.DisplayName, statesStr, st.Civ, st.Mil, st.Dock, st.Total, ratioStr,
                        st.MilShareOfMain * 100.0, capStr, capPctStr, st.Stage, asmStr, refStr, badge);
                }

                if (gerTot > 0 && ds.Latest.ContainsKey("FRA") && ds.Latest.ContainsKey("RUS"))
                {
                    double coRatio = (double)(ds.Latest["FRA"].Total + ds.Latest["RUS"].Total) / gerTot;
                    sb.AppendLine();
                    sb.AppendFormat("- **法俄两线合力对德比 `(FRA + RUS) / GER`**: `{0:F2}x`（健康区间 `1.25x – 1.65x`）\r\n", coRatio);
                }

                sb.AppendLine();
                sb.AppendLine("## 二、量化比较标准与自动诊断");
                sb.AppendLine();
                foreach (var d in ds.Diagnostics)
                {
                    sb.AppendFormat("- **[{0}] {1} · {2}**: {3}\r\n",
                        SeverityBadge(d.Severity), d.Category, d.Title, d.Detail);
                }
            }

            if (compareBundle != null)
            {
                sb.AppendLine();
                sb.AppendLine("## 三、1936 静态剧本三版本横向对比（纯原版 KR vs Super KR vs BlackICE）");
                sb.AppendLine();
                sb.AppendLine("| 版本 | 国家 | 州数 | 民工 | 军工 | 船坞 | 总厂 | 对德比 | 装配总计 | 精炼总计 |");
                sb.AppendLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");

                var list = new[] { compareBundle.PureKr, compareBundle.SuperKr, compareBundle.BlackIce };
                foreach (var b in list)
                {
                    if (b == null || !b.HasData) continue;
                    int gTot = b.Latest["GER"].Total;
                    foreach (string tag in BenchConfig.TargetTags)
                    {
                        var st = b.Latest[tag];
                        double ratio = gTot > 0 ? (double)st.Total / gTot : 0.0;
                        sb.AppendFormat("| {0} | {1} | {2} | {3} | {4} | {5} | **{6}** | {7:F2}x | {8} | {9} |\r\n",
                            b.Title, st.DisplayName, st.OwnedStates, st.Civ, st.Mil, st.Dock, st.Total, ratio, st.TotalAsm, st.TotalRef);
                    }
                }
            }

            if (ds.Snapshots.Count > 1)
            {
                sb.AppendLine();
                sb.AppendLine("## 四、时间序列快照（SK_BENCH）");
                sb.AppendLine();
                sb.AppendLine("| 日期 | GER (民/军/船=总) | FRA (民/军/船=总) | RUS (民/军/船=总) | FRA/GER | RUS/GER | (FRA+RUS)/GER |");
                sb.AppendLine("| --- | --- | --- | --- | ---: | ---: | ---: |");
                foreach (var snap in ds.Snapshots)
                {
                    var g = snap.Countries["GER"];
                    var f = snap.Countries["FRA"];
                    var r = snap.Countries["RUS"];
                    string fg = g.Total > 0 ? ((double)f.Total / g.Total).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                    string rg = g.Total > 0 ? ((double)r.Total / g.Total).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                    string cg = g.Total > 0 ? ((double)(f.Total + r.Total) / g.Total).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                    sb.AppendFormat("| {0} | {1}/{2}/{3}=**{4}** | {5}/{6}/{7}=**{8}** | {9}/{10}/{11}=**{12}** | {13} | {14} | {15} |\r\n",
                        snap.DateText,
                        g.Civ, g.Mil, g.Dock, g.Total,
                        f.Civ, f.Mil, f.Dock, f.Total,
                        r.Civ, r.Mil, r.Dock, r.Total,
                        fg, rg, cg);
                }
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Double-buffered GDI+ chart panel: renders either time-series trajectories or 1936 baseline bar comparison,
    /// with 150 / 350 / 600 reference lines and interactive hover readout.
    /// </summary>
    public sealed class FactoryChartPanel : Panel
    {
        private BenchDataset _dataset;
        private BaselineCompareBundle _compareBundle;
        private int _hoverIndex = -1;

        private static readonly Color GerColor = Color.FromArgb(42, 92, 170);
        private static readonly Color FraColor = Color.FromArgb(204, 58, 66);
        private static readonly Color RusColor = Color.FromArgb(34, 139, 86);

        public FactoryChartPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            MouseMove += OnChartMouseMove;
            MouseLeave += (s, e) => { if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); } };
        }

        public void SetData(BenchDataset dataset, BaselineCompareBundle compareBundle)
        {
            _dataset = dataset;
            _compareBundle = compareBundle;
            _hoverIndex = -1;
            Invalidate();
        }

        private void OnChartMouseMove(object sender, MouseEventArgs e)
        {
            if (_dataset == null || _dataset.Snapshots == null || _dataset.Snapshots.Count <= 1)
                return;

            Rectangle plot = GetPlotRect();
            if (!plot.Contains(e.Location))
            {
                if (_hoverIndex != -1) { _hoverIndex = -1; Invalidate(); }
                return;
            }

            int count = _dataset.Snapshots.Count;
            double ratio = (double)(e.X - plot.Left) / Math.Max(1, plot.Width);
            int idx = (int)Math.Round(ratio * (count - 1));
            idx = Math.Max(0, Math.Min(count - 1, idx));
            if (idx != _hoverIndex)
            {
                _hoverIndex = idx;
                Invalidate();
            }
        }

        private Rectangle GetPlotRect()
        {
            return new Rectangle(58, 36, Math.Max(120, Width - 86), Math.Max(100, Height - 82));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            using (var borderPen = new Pen(Color.FromArgb(218, 224, 232)))
            {
                g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
            }

            if (_dataset == null || (!_dataset.HasData && _dataset.Mode != DataSourceMode.BaselineCompareAll))
            {
                using (var f = new Font("Microsoft YaHei UI", 10f))
                using (var br = new SolidBrush(Color.FromArgb(110, 120, 132)))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    string msg = (_dataset != null && !string.IsNullOrEmpty(_dataset.NoticeMessage))
                        ? _dataset.NoticeMessage
                        : "暂无可绘制的工厂数据";
                    g.DrawString(msg, f, br, new RectangleF(24, 20, Width - 48, Height - 40), sf);
                }
                return;
            }

            if (_dataset.Mode == DataSourceMode.BaselineCompareAll && _compareBundle != null)
            {
                DrawCompareBars(g);
            }
            else if (_dataset.Snapshots.Count > 1)
            {
                DrawTimeSeriesChart(g);
            }
            else
            {
                DrawSingleSnapshotBars(g);
            }
        }

        private void DrawReferenceGrid(Graphics g, Rectangle plot, int maxY)
        {
            using (var axisPen = new Pen(Color.FromArgb(165, 175, 188), 1f))
            using (var gridPen = new Pen(Color.FromArgb(238, 241, 246), 1f))
            using (var labelFont = new Font("Microsoft YaHei UI", 8f))
            using (var labelBrush = new SolidBrush(Color.FromArgb(95, 105, 118)))
            {
                int step = maxY <= 250 ? 50 : 100;
                for (int yVal = 0; yVal <= maxY; yVal += step)
                {
                    float py = plot.Bottom - (float)yVal / maxY * plot.Height;
                    g.DrawLine(gridPen, plot.Left, py, plot.Right, py);
                    var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
                    g.DrawString(yVal.ToString(CultureInfo.InvariantCulture), labelFont, labelBrush, plot.Left - 6, py, sf);
                }

                // Stage & Cap reference lines: 150, 350, 600
                DrawThresholdLine(g, plot, maxY, 150, "150 (Stage 2)", Color.FromArgb(215, 148, 30));
                DrawThresholdLine(g, plot, maxY, 350, "350 (Stage 3)", Color.FromArgb(205, 92, 42));
                DrawThresholdLine(g, plot, maxY, 600, "600 (全局上限)", Color.FromArgb(168, 45, 78));

                g.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            }
        }

        private static void DrawThresholdLine(Graphics g, Rectangle plot, int maxY, int value, string label, Color color)
        {
            if (value > maxY) return;
            float py = plot.Bottom - (float)value / maxY * plot.Height;
            using (var pen = new Pen(Color.FromArgb(180, color), 1.2f))
            using (var br = new SolidBrush(color))
            using (var f = new Font("Microsoft YaHei UI", 7.8f, FontStyle.Bold))
            {
                pen.DashStyle = DashStyle.Dash;
                g.DrawLine(pen, plot.Left, py, plot.Right, py);
                g.DrawString(label, f, br, plot.Right - 96, py - 15);
            }
        }

        private void DrawTimeSeriesChart(Graphics g)
        {
            Rectangle plot = GetPlotRect();
            int rawMax = 600;
            foreach (var s in _dataset.Snapshots)
            {
                foreach (var c in s.Countries.Values)
                {
                    if (c.Total > rawMax) rawMax = c.Total;
                }
            }
            int maxY = Math.Max(600, ((rawMax + 99) / 100) * 100);

            using (var titleFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(Color.FromArgb(35, 45, 60)))
            {
                g.DrawString("三国总厂（实线）与军工（虚线）时间走势图", titleFont, titleBrush, plot.Left, 9);
            }

            DrawTimeSeriesLegend(g, plot);
            DrawReferenceGrid(g, plot, maxY);

            int n = _dataset.Snapshots.Count;
            Func<int, float> getX = i => plot.Left + (n == 1 ? plot.Width * 0.5f : (float)i / (n - 1) * plot.Width);
            Func<int, float> getY = v => plot.Bottom - (float)v / maxY * plot.Height;

            // X-axis date ticks (up to 7 evenly spaced labels, clamped to panel bounds & collision-free)
            using (var xf = new Font("Microsoft YaHei UI", 7.8f))
            using (var xb = new SolidBrush(Color.FromArgb(95, 105, 118)))
            {
                int tickStep = Math.Max(1, n / 7);
                float lastRight = -9999f;
                float lastSnapWidth = g.MeasureString(_dataset.Snapshots[n - 1].DateText, xf).Width;
                float lastSnapLeft = Math.Min(ClientSize.Width - lastSnapWidth - 6f, getX(n - 1) - lastSnapWidth * 0.5f);

                for (int i = 0; i < n; i += tickStep)
                {
                    bool isFinal = (i == n - 1);
                    string txt = _dataset.Snapshots[i].DateText;
                    SizeF sz = g.MeasureString(txt, xf);
                    float lx = getX(i) - sz.Width * 0.5f;
                    lx = Math.Max(4f, Math.Min(ClientSize.Width - sz.Width - 6f, lx));

                    if (!isFinal && (lx + sz.Width + 10f > lastSnapLeft))
                        continue; // leave room for final latest timestamp
                    if (lx < lastRight + 8f)
                        continue;

                    g.DrawString(txt, xf, xb, lx, plot.Bottom + 6);
                    lastRight = lx + sz.Width;
                }
                if ((n - 1) % tickStep != 0 && n > 1)
                {
                    g.DrawString(_dataset.Snapshots[n - 1].DateText, xf, xb, Math.Max(4f, lastSnapLeft), plot.Bottom + 6);
                }
            }

            DrawCountrySeries(g, "GER", GerColor, getX, getY);
            DrawCountrySeries(g, "FRA", FraColor, getX, getY);
            DrawCountrySeries(g, "RUS", RusColor, getX, getY);

            // Hover crosshair & HUD
            if (_hoverIndex >= 0 && _hoverIndex < n)
            {
                float hx = getX(_hoverIndex);
                using (var hp = new Pen(Color.FromArgb(140, 80, 95, 115), 1f))
                {
                    hp.DashStyle = DashStyle.Dot;
                    g.DrawLine(hp, hx, plot.Top, hx, plot.Bottom);
                }

                var snap = _dataset.Snapshots[_hoverIndex];
                var ger = snap.Countries["GER"];
                var fra = snap.Countries["FRA"];
                var rus = snap.Countries["RUS"];
                string hud = string.Format(
                    "日期: {0}\nGER: 总 {1} (民{2}/军{3}/船{4})\nFRA: 总 {5} (军{6}) [{7:F2}x]\nRUS: 总 {8} (军{9}) [{10:F2}x]",
                    snap.DateText,
                    ger.Total, ger.Civ, ger.Mil, ger.Dock,
                    fra.Total, fra.Mil, ger.Total > 0 ? (double)fra.Total / ger.Total : 0,
                    rus.Total, rus.Mil, ger.Total > 0 ? (double)rus.Total / ger.Total : 0);

                using (var hf = new Font("Microsoft YaHei UI", 8.2f))
                using (var bg = new SolidBrush(Color.FromArgb(238, 25, 34, 48)))
                using (var fg = new SolidBrush(Color.White))
                {
                    SizeF sz = g.MeasureString(hud, hf);
                    float bx = hx + 12 + sz.Width + 14 > plot.Right ? hx - sz.Width - 26 : hx + 12;
                    float by = plot.Top + 10;
                    g.FillRectangle(bg, bx, by, sz.Width + 14, sz.Height + 10);
                    g.DrawString(hud, hf, fg, bx + 7, by + 5);
                }
            }
        }

        private void DrawTimeSeriesLegend(Graphics g, Rectangle plot)
        {
            var items = new[]
            {
                new { Label = "GER 总/军", Color = GerColor },
                new { Label = "FRA 总/军", Color = FraColor },
                new { Label = "RUS 总/军", Color = RusColor }
            };
            float x = plot.Right - 270;
            float y = 11;
            using (var f = new Font("Microsoft YaHei UI", 8.2f))
            using (var br = new SolidBrush(Color.FromArgb(55, 65, 78)))
            {
                foreach (var it in items)
                {
                    using (var p = new Pen(it.Color, 2.5f))
                        g.DrawLine(p, x, y + 7, x + 18, y + 7);
                    g.DrawString(it.Label, f, br, x + 22, y);
                    x += 90;
                }
            }
        }

        private void DrawCountrySeries(Graphics g, string tag, Color color, Func<int, float> getX, Func<int, float> getY)
        {
            int n = _dataset.Snapshots.Count;
            var totalPts = new PointF[n];
            var milPts = new PointF[n];

            for (int i = 0; i < n; i++)
            {
                CountryBenchStats st = _dataset.Snapshots[i].Countries[tag];
                float x = getX(i);
                totalPts[i] = new PointF(x, getY(st.Total));
                milPts[i] = new PointF(x, getY(st.Mil));
            }

            using (var totalPen = new Pen(color, 2.4f))
            using (var milPen = new Pen(Color.FromArgb(190, color), 1.6f))
            using (var dotBrush = new SolidBrush(color))
            {
                milPen.DashStyle = DashStyle.Dash;
                if (n >= 2)
                {
                    g.DrawLines(totalPen, totalPts);
                    g.DrawLines(milPen, milPts);
                }
                for (int i = 0; i < n; i++)
                {
                    float r = (i == _hoverIndex) ? 4.5f : 2.8f;
                    g.FillEllipse(dotBrush, totalPts[i].X - r, totalPts[i].Y - r, r * 2, r * 2);
                }
            }
        }

        private void DrawSingleSnapshotBars(Graphics g)
        {
            Rectangle plot = GetPlotRect();
            int rawMax = 200;
            foreach (string tag in BenchConfig.TargetTags)
            {
                var st = _dataset.Latest[tag];
                if (st.Total > rawMax) rawMax = st.Total;
                if (st.Cap > rawMax) rawMax = st.Cap;
            }
            int maxY = Math.Max(600, ((rawMax + 99) / 100) * 100);

            using (var titleFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(Color.FromArgb(35, 45, 60)))
            {
                g.DrawString("三国工业构成柱状图（民工 / 军工 / 船坞 vs 600 缩放封顶线）", titleFont, titleBrush, plot.Left, 9);
            }

            DrawStackLegend(g, plot);
            DrawReferenceGrid(g, plot, maxY);

            float groupWidth = plot.Width / 3.0f;
            float barWidth = Math.Min(78f, groupWidth * 0.42f);

            using (var civBrush = new SolidBrush(Color.FromArgb(72, 134, 206)))
            using (var milBrush = new SolidBrush(Color.FromArgb(208, 78, 72)))
            using (var dockBrush = new SolidBrush(Color.FromArgb(70, 165, 145)))
            using (var capPen = new Pen(Color.FromArgb(90, 95, 110), 1.6f))
            using (var lblFont = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
            using (var subFont = new Font("Microsoft YaHei UI", 8f))
            using (var textBrush = new SolidBrush(Color.FromArgb(38, 46, 58)))
            {
                capPen.DashStyle = DashStyle.Dot;
                for (int i = 0; i < BenchConfig.TargetTags.Length; i++)
                {
                    string tag = BenchConfig.TargetTags[i];
                    var st = _dataset.Latest[tag];
                    float cx = plot.Left + groupWidth * (i + 0.5f);
                    float bx = cx - barWidth / 2f;

                    float hCiv = (float)st.Civ / maxY * plot.Height;
                    float hMil = (float)st.Mil / maxY * plot.Height;
                    float hDock = (float)st.Dock / maxY * plot.Height;

                    float yCiv = plot.Bottom - hCiv;
                    float yMil = yCiv - hMil;
                    float yDock = yMil - hDock;

                    if (hCiv > 0) g.FillRectangle(civBrush, bx, yCiv, barWidth, hCiv);
                    if (hMil > 0) g.FillRectangle(milBrush, bx, yMil, barWidth, hMil);
                    if (hDock > 0) g.FillRectangle(dockBrush, bx, yDock, barWidth, hDock);

                    if (st.Cap > 0)
                    {
                        float yCap = plot.Bottom - (float)st.Cap / maxY * plot.Height;
                        g.DrawRectangle(capPen, bx - 4, yCap, barWidth + 8, plot.Bottom - yCap);
                        var sfCap = new StringFormat { Alignment = StringAlignment.Center };
                        g.DrawString("Cap " + st.Cap, subFont, textBrush, cx, yCap - 16, sfCap);
                    }

                    var sf = new StringFormat { Alignment = StringAlignment.Center };
                    string topLabel = string.Format("总 {0} ({1}/{2}/{3})", st.Total, st.Civ, st.Mil, st.Dock);
                    g.DrawString(topLabel, subFont, textBrush, cx, Math.Max(plot.Top + 2, yDock - 18), sf);
                    g.DrawString(st.DisplayName, lblFont, textBrush, cx, plot.Bottom + 8, sf);
                }
            }
        }

        private void DrawCompareBars(Graphics g)
        {
            Rectangle plot = GetPlotRect();
            int rawMax = 180;
            var sets = new[] { _compareBundle.PureKr, _compareBundle.SuperKr, _compareBundle.BlackIce };
            foreach (var ds in sets)
            {
                if (ds == null || !ds.HasData) continue;
                foreach (var st in ds.Latest.Values)
                    if (st.Total > rawMax) rawMax = st.Total;
            }
            int maxY = ((rawMax + 49) / 50) * 50;

            using (var titleFont = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold))
            using (var titleBrush = new SolidBrush(Color.FromArgb(35, 45, 60)))
            {
                g.DrawString("1936 基线三版本总厂横向对比（纯原版 KR vs Super KR vs BlackICE）", titleFont, titleBrush, plot.Left, 9);
            }

            DrawReferenceGrid(g, plot, maxY);

            var modColors = new[]
            {
                Color.FromArgb(128, 145, 165), // Pure KR
                Color.FromArgb(42, 118, 200),  // Super KR
                Color.FromArgb(196, 92, 62)    // BlackICE
            };
            var modNames = new[] { "纯原版 KR", "Super KR", "BlackICE" };

            float lx = plot.Right - 270;
            using (var lf = new Font("Microsoft YaHei UI", 8.2f))
            using (var lb = new SolidBrush(Color.FromArgb(50, 60, 72)))
            {
                for (int m = 0; m < 3; m++)
                {
                    using (var mb = new SolidBrush(modColors[m]))
                        g.FillRectangle(mb, lx, 12, 12, 12);
                    g.DrawString(modNames[m], lf, lb, lx + 16, 10);
                    lx += 90;
                }
            }

            float groupWidth = plot.Width / 3.0f;
            float barW = Math.Min(42f, groupWidth * 0.22f);
            float gap = 6f;

            using (var lblFont = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold))
            using (var valFont = new Font("Microsoft YaHei UI", 7.8f))
            using (var tb = new SolidBrush(Color.FromArgb(38, 46, 58)))
            {
                for (int i = 0; i < BenchConfig.TargetTags.Length; i++)
                {
                    string tag = BenchConfig.TargetTags[i];
                    float cx = plot.Left + groupWidth * (i + 0.5f);
                    float startX = cx - (barW * 3 + gap * 2) / 2f;

                    for (int m = 0; m < 3; m++)
                    {
                        var ds = sets[m];
                        if (ds == null || !ds.HasData) continue;
                        var st = ds.Latest[tag];
                        float h = (float)st.Total / maxY * plot.Height;
                        float bx = startX + m * (barW + gap);
                        float by = plot.Bottom - h;

                        using (var br = new SolidBrush(modColors[m]))
                            g.FillRectangle(br, bx, by, barW, h);

                        var sf = new StringFormat { Alignment = StringAlignment.Center };
                        g.DrawString(st.Total.ToString(CultureInfo.InvariantCulture), valFont, tb, bx + barW / 2f, by - 15, sf);
                    }

                    var sfTag = new StringFormat { Alignment = StringAlignment.Center };
                    g.DrawString(BenchConfig.GetCountryDisplayName(tag), lblFont, tb, cx, plot.Bottom + 8, sfTag);
                }
            }
        }

        private static void DrawStackLegend(Graphics g, Rectangle plot)
        {
            var items = new[]
            {
                new { Name = "民工", Color = Color.FromArgb(72, 134, 206) },
                new { Name = "军工", Color = Color.FromArgb(208, 78, 72) },
                new { Name = "船坞", Color = Color.FromArgb(70, 165, 145) }
            };
            float x = plot.Right - 210;
            using (var f = new Font("Microsoft YaHei UI", 8.2f))
            using (var br = new SolidBrush(Color.FromArgb(55, 65, 78)))
            {
                foreach (var it in items)
                {
                    using (var b = new SolidBrush(it.Color))
                        g.FillRectangle(b, x, 12, 12, 12);
                    g.DrawString(it.Name, f, br, x + 16, 10);
                    x += 68;
                }
            }
        }
    }

    public sealed class MainForm : Form
    {
        private ComboBox _cboSource;
        private TextBox _txtPath;
        private Button _btnBrowse;
        private Button _btnRefresh;
        private CheckBox _chkAutoRefresh;
        private Button _btnExportMd;
        private Label _lblSubtitle;
        private DataGridView _gridMetrics;
        private RichTextBox _rtbDiagnostics;
        private FactoryChartPanel _chartPanel;
        private Timer _refreshTimer;

        private string _logFilePath = BenchConfig.DefaultGameLog;
        private string _saveFilePath = string.Empty;
        private BenchDataset _currentDataset;
        private BaselineCompareBundle _compareBundle;

        public MainForm()
        {
            InitializeComponents();
            LoadCompareBundle();
            ReloadActiveSource();
        }

        private void InitializeComponents()
        {
            Text = "Super KR 工厂基准与欧陆平衡诊断台 (GER / FRA / RUS)";
            Size = new Size(1340, 880);
            MinimumSize = new Size(1060, 700);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9f);
            BackColor = Color.FromArgb(244, 246, 250);

            // Top Toolbar Panel (TableLayoutPanel prevents WinForms AnchorStyles.Right off-screen shift)
            var topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 84,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 12, 6)
            };

            var topLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 7,
                RowCount = 2,
                BackColor = Color.White,
                Margin = Padding.Empty
            };
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // 0: 数据源:
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 292f));    // 1: ComboBox
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));     // 2: Path TextBox
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // 3: 选择文件...
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // 4: ⟳ 立即刷新
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // 5: ⏱ 5秒自动刷新
            topLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));          // 6: 导出 Markdown 报告
            topLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            topLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var lblMode = new Label
            {
                Text = "数据源:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 0, 6, 0),
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold)
            };

            _cboSource = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 6, 8, 0)
            };
            _cboSource.Items.AddRange(new object[]
            {
                "1936 静态基线：Super KR (KR + 覆盖)",
                "1936 静态基线：纯原版 KR (1521695605)",
                "1936 静态基线：BlackICE (1851181613)",
                "1936 三版本基线横向对比 (KR / Super KR / BICE)",
                "对局实时追踪 (logs\\game.log - SK_BENCH)",
                "明文存档扫描 (.hoi4)"
            });
            _cboSource.SelectedIndex = 0;
            _cboSource.SelectedIndexChanged += (s, e) => OnSourceChanged();

            _txtPath = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 7, 8, 0),
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 250, 252)
            };

            _btnBrowse = new Button
            {
                Text = "选择文件...",
                Size = new Size(90, 28),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 6, 0),
                Enabled = false
            };
            _btnBrowse.Click += (s, e) => BrowseFileForCurrentMode();

            _btnRefresh = new Button
            {
                Text = "⟳ 立即刷新",
                Size = new Size(96, 28),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 8, 0),
                BackColor = Color.FromArgb(42, 110, 195),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnRefresh.FlatAppearance.BorderSize = 0;
            _btnRefresh.Click += (s, e) => ReloadActiveSource();

            _chkAutoRefresh = new CheckBox
            {
                Text = "⏱ 5秒自动刷新",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(2, 4, 10, 0),
                Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 100, 185),
                Enabled = false
            };
            _chkAutoRefresh.CheckedChanged += (s, e) => UpdateTimerState();

            _btnExportMd = new Button
            {
                Text = "导出 Markdown 报告",
                Size = new Size(154, 28),
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 4, 0, 0),
                BackColor = Color.FromArgb(34, 139, 86),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnExportMd.FlatAppearance.BorderSize = 0;
            _btnExportMd.Click += (s, e) => ExportMarkdownReport();

            _lblSubtitle = new Label
            {
                Text = "准备就绪",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Margin = new Padding(2, 2, 0, 0),
                ForeColor = Color.FromArgb(75, 88, 104)
            };

            topLayout.Controls.Add(lblMode, 0, 0);
            topLayout.Controls.Add(_cboSource, 1, 0);
            topLayout.Controls.Add(_txtPath, 2, 0);
            topLayout.Controls.Add(_btnBrowse, 3, 0);
            topLayout.Controls.Add(_btnRefresh, 4, 0);
            topLayout.Controls.Add(_chkAutoRefresh, 5, 0);
            topLayout.Controls.Add(_btnExportMd, 6, 0);
            topLayout.Controls.Add(_lblSubtitle, 0, 1);
            topLayout.SetColumnSpan(_lblSubtitle, 7);
            topPanel.Controls.Add(topLayout);

            // Main vertical SplitContainer: Top (Table + Diagnostics), Bottom (GDI+ Chart)
            var mainSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 420,
                SplitterWidth = 6,
                Padding = new Padding(10)
            };

            var upperSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 850,
                SplitterWidth = 6
            };

            // Left-Upper: Metrics DataGridView
            var gridBox = new GroupBox
            {
                Text = " ① 三国核心工业指标对比表（锚点 GER = 1.00x） ",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(6)
            };

            _gridMetrics = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 36,
                EnableHeadersVisualStyles = false
            };
            _gridMetrics.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(236, 241, 248);
            _gridMetrics.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold);
            _gridMetrics.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 8.8f);
            _gridMetrics.RowTemplate.Height = 28;
            gridBox.Controls.Add(_gridMetrics);
            upperSplit.Panel1.Controls.Add(gridBox);

            // Right-Upper: Diagnostic Panel
            var diagBox = new GroupBox
            {
                Text = " ② 标准 A（国力/两线）与标准 B（阶段配比/配额/600封顶）自动诊断 ",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(6)
            };
            _rtbDiagnostics = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 9f),
                WordWrap = true
            };
            diagBox.Controls.Add(_rtbDiagnostics);
            upperSplit.Panel2.Controls.Add(diagBox);

            // Bottom: GDI+ Chart
            var chartBox = new GroupBox
            {
                Text = " ③ 工厂规模对比与时间走势图（含 150 / 350 / 600 参考线） ",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(8)
            };
            _chartPanel = new FactoryChartPanel { Dock = DockStyle.Fill };
            chartBox.Controls.Add(_chartPanel);

            mainSplit.Panel1.Controls.Add(upperSplit);
            mainSplit.Panel2.Controls.Add(chartBox);

            Controls.Add(mainSplit);
            Controls.Add(topPanel);

            _refreshTimer = new Timer { Interval = 5000 };
            _refreshTimer.Tick += (s, e) => ReloadActiveSource();
        }

        private DataSourceMode SelectedMode
        {
            get
            {
                switch (_cboSource.SelectedIndex)
                {
                    case 0: return DataSourceMode.BaselineSuperKr;
                    case 1: return DataSourceMode.BaselinePureKr;
                    case 2: return DataSourceMode.BaselineBlackIce;
                    case 3: return DataSourceMode.BaselineCompareAll;
                    case 4: return DataSourceMode.LiveGameLog;
                    case 5: return DataSourceMode.PlaintextSave;
                    default: return DataSourceMode.BaselineSuperKr;
                }
            }
        }

        private void OnSourceChanged()
        {
            var mode = SelectedMode;
            _btnBrowse.Enabled = (mode == DataSourceMode.LiveGameLog || mode == DataSourceMode.PlaintextSave);
            _chkAutoRefresh.Enabled = (mode == DataSourceMode.LiveGameLog);
            if (mode == DataSourceMode.LiveGameLog)
            {
                // Auto-enable 5s live refresh when switching to game.log tracking
                if (!_chkAutoRefresh.Checked)
                    _chkAutoRefresh.Checked = true;
            }
            else if (_chkAutoRefresh.Checked)
            {
                _chkAutoRefresh.Checked = false;
            }

            UpdateTimerState();
            ReloadActiveSource();
        }

        private void UpdateTimerState()
        {
            _refreshTimer.Enabled = (_chkAutoRefresh.Checked && SelectedMode == DataSourceMode.LiveGameLog);
        }

        private void BrowseFileForCurrentMode()
        {
            if (SelectedMode == DataSourceMode.LiveGameLog)
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Title = "选择 HOI4 game.log 文件";
                    ofd.Filter = "Log files (*.log)|*.log|All files (*.*)|*.*";
                    if (File.Exists(_logFilePath))
                        ofd.InitialDirectory = Path.GetDirectoryName(_logFilePath);
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        _logFilePath = ofd.FileName;
                        ReloadActiveSource();
                    }
                }
            }
            else if (SelectedMode == DataSourceMode.PlaintextSave)
            {
                using (var ofd = new OpenFileDialog())
                {
                    ofd.Title = "选择 HOI4 存档文件 (.hoi4)";
                    ofd.Filter = "HOI4 saves (*.hoi4)|*.hoi4|All files (*.*)|*.*";
                    if (Directory.Exists(BenchConfig.DefaultSaveDir))
                        ofd.InitialDirectory = BenchConfig.DefaultSaveDir;
                    if (ofd.ShowDialog(this) == DialogResult.OK)
                    {
                        _saveFilePath = ofd.FileName;
                        ReloadActiveSource();
                    }
                }
            }
        }

        private void LoadCompareBundle()
        {
            _compareBundle = new BaselineCompareBundle
            {
                PureKr = StateAndSaveScanner.ScanStaticBaseline(
                    DataSourceMode.BaselinePureKr, "纯原版 KR",
                    BenchConfig.DefaultPureKrStates, null, false),
                SuperKr = StateAndSaveScanner.ScanStaticBaseline(
                    DataSourceMode.BaselineSuperKr, "Super KR",
                    BenchConfig.DefaultPureKrStates, BenchConfig.DefaultSuperKrStates, false),
                BlackIce = StateAndSaveScanner.ScanStaticBaseline(
                    DataSourceMode.BaselineBlackIce, "BlackICE",
                    BenchConfig.DefaultBlackIceStates, null, true)
            };
        }

        private void ReloadActiveSource()
        {
            var mode = SelectedMode;
            switch (mode)
            {
                case DataSourceMode.BaselineSuperKr:
                    _txtPath.Text = BenchConfig.DefaultSuperKrStates + " (覆盖 KR)";
                    _currentDataset = StateAndSaveScanner.ScanStaticBaseline(
                        mode, "1936 静态基线：Super KR",
                        BenchConfig.DefaultPureKrStates, BenchConfig.DefaultSuperKrStates, false);
                    break;

                case DataSourceMode.BaselinePureKr:
                    _txtPath.Text = BenchConfig.DefaultPureKrStates;
                    _currentDataset = StateAndSaveScanner.ScanStaticBaseline(
                        mode, "1936 静态基线：纯原版 KR",
                        BenchConfig.DefaultPureKrStates, null, false);
                    break;

                case DataSourceMode.BaselineBlackIce:
                    _txtPath.Text = BenchConfig.DefaultBlackIceStates;
                    _currentDataset = StateAndSaveScanner.ScanStaticBaseline(
                        mode, "1936 静态基线：BlackICE",
                        BenchConfig.DefaultBlackIceStates, null, true);
                    break;

                case DataSourceMode.BaselineCompareAll:
                    _txtPath.Text = "KR (1521695605) vs Super KR vs BlackICE (1851181613)";
                    LoadCompareBundle();
                    _currentDataset = new BenchDataset
                    {
                        Mode = DataSourceMode.BaselineCompareAll,
                        Title = "1936 三版本基线横向对比",
                        Subtitle = "对比 Pure KR / Super KR / BlackICE 三国 1936 开局工厂（以下诊断以 Super KR 为准）",
                        Snapshots = _compareBundle.SuperKr.Snapshots,
                        Latest = _compareBundle.SuperKr.Latest,
                        Diagnostics = _compareBundle.SuperKr.Diagnostics,
                        CountryStatus = _compareBundle.SuperKr.CountryStatus,
                        HasData = _compareBundle.SuperKr.HasData
                    };
                    break;

                case DataSourceMode.LiveGameLog:
                    _txtPath.Text = _logFilePath;
                    _currentDataset = GameLogBenchParser.ParseGameLogFile(_logFilePath);
                    break;

                case DataSourceMode.PlaintextSave:
                    _txtPath.Text = string.IsNullOrEmpty(_saveFilePath) ? "(尚未选择 .hoi4 存档)" : _saveFilePath;
                    _currentDataset = StateAndSaveScanner.ScanHoi4SaveFile(_saveFilePath);
                    break;
            }

            BindDatasetToUi();
        }

        private void BindDatasetToUi()
        {
            if (_currentDataset == null) return;

            _lblSubtitle.Text = string.IsNullOrEmpty(_currentDataset.Subtitle)
                ? _currentDataset.Title
                : _currentDataset.Subtitle;

            PopulateGrid();
            PopulateDiagnostics();
            _chartPanel.SetData(_currentDataset, _compareBundle);
        }

        private void PopulateGrid()
        {
            _gridMetrics.Columns.Clear();
            _gridMetrics.Rows.Clear();

            if (_currentDataset.Mode == DataSourceMode.BaselineCompareAll && _compareBundle != null)
            {
                string[] cols = { "版本", "国家", "州数", "民工", "军工", "船坞", "总厂", "对德比", "主厂军工%", "装配合计", "精炼合计" };
                foreach (string c in cols)
                    _gridMetrics.Columns.Add(c, c);

                var list = new[] { _compareBundle.PureKr, _compareBundle.SuperKr, _compareBundle.BlackIce };
                foreach (var b in list)
                {
                    if (b == null || !b.HasData) continue;
                    int gerTot = b.Latest["GER"].Total;
                    foreach (string tag in BenchConfig.TargetTags)
                    {
                        var st = b.Latest[tag];
                        string ratio = gerTot > 0 ? ((double)st.Total / gerTot).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                        _gridMetrics.Rows.Add(
                            b.Title, st.DisplayName, st.OwnedStates, st.Civ, st.Mil, st.Dock, st.Total,
                            ratio, string.Format("{0:F1}%", st.MilShareOfMain * 100.0), st.TotalAsm, st.TotalRef);
                    }
                }
                return;
            }

            var stdCols = new[]
            {
                new { Name = "国家", Weight = 108f },
                new { Name = "州数", Weight = 52f },
                new { Name = "民工", Weight = 56f },
                new { Name = "军工", Weight = 56f },
                new { Name = "船坞", Weight = 56f },
                new { Name = "总厂", Weight = 58f },
                new { Name = "对德比", Weight = 66f },
                new { Name = "主厂军工%", Weight = 82f },
                new { Name = "Cap/达成率", Weight = 108f },
                new { Name = "Stage", Weight = 58f },
                new { Name = "装配(坦/炮/发/空)", Weight = 132f },
                new { Name = "精炼(钢/铝/橡)", Weight = 116f },
                new { Name = "状态", Weight = 58f }
            };
            foreach (var c in stdCols)
            {
                int idx = _gridMetrics.Columns.Add(c.Name, c.Name);
                _gridMetrics.Columns[idx].FillWeight = c.Weight;
            }

            if (!_currentDataset.HasData)
                return;

            int gerTotal = _currentDataset.Latest.ContainsKey("GER") ? _currentDataset.Latest["GER"].Total : 0;
            foreach (string tag in BenchConfig.TargetTags)
            {
                CountryBenchStats st = _currentDataset.Latest[tag];
                string states = st.OwnedStates >= 0 ? st.OwnedStates.ToString(CultureInfo.InvariantCulture) : "-";
                string ratio = gerTotal > 0 ? ((double)st.Total / gerTotal).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                string capCell = st.Cap > 0
                    ? string.Format("{0} ({1:F1}%)", st.Cap, st.CapProgress * 100.0)
                    : "-";
                string asmCell = string.Format("{0}/{1}/{2}/{3} ({4})", st.TankAsm, st.ArtAsm, st.EngAsm, st.AirAsm, st.TotalAsm);
                string refCell = string.Format("{0}/{1}/{2} ({3})", st.SteelRef, st.AluRef, st.RubRef, st.TotalRef);

                DiagnosticSeverity sev = _currentDataset.CountryStatus.ContainsKey(tag)
                    ? _currentDataset.CountryStatus[tag]
                    : DiagnosticSeverity.Ok;

                int rowIdx = _gridMetrics.Rows.Add(
                    st.DisplayName, states, st.Civ, st.Mil, st.Dock, st.Total, ratio,
                    string.Format("{0:F1}%", st.MilShareOfMain * 100.0),
                    capCell, "S" + st.Stage, asmCell, refCell, BenchDiagnosticEngine.SeverityBadge(sev));

                var statusCell = _gridMetrics.Rows[rowIdx].Cells[_gridMetrics.Columns.Count - 1];
                if (sev == DiagnosticSeverity.Alert)
                {
                    statusCell.Style.BackColor = Color.FromArgb(254, 226, 226);
                    statusCell.Style.ForeColor = Color.FromArgb(185, 28, 28);
                }
                else if (sev == DiagnosticSeverity.Warn)
                {
                    statusCell.Style.BackColor = Color.FromArgb(254, 243, 199);
                    statusCell.Style.ForeColor = Color.FromArgb(161, 98, 7);
                }
                else
                {
                    statusCell.Style.BackColor = Color.FromArgb(220, 252, 231);
                    statusCell.Style.ForeColor = Color.FromArgb(21, 128, 61);
                }
                statusCell.Style.Font = new Font("Microsoft YaHei UI", 8.8f, FontStyle.Bold);
            }
        }

        private void PopulateDiagnostics()
        {
            _rtbDiagnostics.Clear();
            if (!string.IsNullOrEmpty(_currentDataset.NoticeMessage))
            {
                AppendColoredLine("【提示信息】", Color.FromArgb(185, 28, 28), bold: true);
                AppendColoredLine(_currentDataset.NoticeMessage, Color.FromArgb(55, 65, 81), bold: false);
                _rtbDiagnostics.AppendText("\r\n");
            }

            if (!_currentDataset.HasData) return;

            foreach (var d in _currentDataset.Diagnostics)
            {
                Color c = Color.FromArgb(21, 128, 61);
                if (d.Severity == DiagnosticSeverity.Warn) c = Color.FromArgb(180, 105, 10);
                else if (d.Severity == DiagnosticSeverity.Alert) c = Color.FromArgb(185, 28, 28);

                AppendColoredLine(
                    string.Format("[{0}] {1} · {2}", BenchDiagnosticEngine.SeverityBadge(d.Severity), d.Category, d.Title),
                    c, bold: true);
                AppendColoredLine("  " + d.Detail, Color.FromArgb(45, 55, 72), bold: false);
            }
        }

        private void AppendColoredLine(string text, Color color, bool bold)
        {
            int start = _rtbDiagnostics.TextLength;
            _rtbDiagnostics.AppendText(text + "\r\n");
            _rtbDiagnostics.Select(start, text.Length);
            _rtbDiagnostics.SelectionColor = color;
            _rtbDiagnostics.SelectionFont = new Font("Microsoft YaHei UI", 8.9f, bold ? FontStyle.Bold : FontStyle.Regular);
            _rtbDiagnostics.Select(_rtbDiagnostics.TextLength, 0);
        }

        private void ExportMarkdownReport()
        {
            if (_currentDataset == null) return;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Title = "导出 Markdown 对比诊断报告";
                sfd.Filter = "Markdown (*.md)|*.md";
                sfd.FileName = "SuperKR_FactoryBench_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".md";
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    string md = BenchDiagnosticEngine.BuildMarkdownReport(_currentDataset, _compareBundle);
                    File.WriteAllText(sfd.FileName, md, new UTF8Encoding(false));
                    MessageBox.Show(this, "报告已导出至:\r\n" + sfd.FileName, "导出成功",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        public string VerifyToolbarLayoutSummary()
        {
            PerformLayout();
            int w = ClientSize.Width;
            var ctrls = new Control[] { _cboSource, _txtPath, _btnBrowse, _btnRefresh, _chkAutoRefresh, _btnExportMd };
            var sb = new StringBuilder();
            sb.AppendFormat("FormClientWidth={0}", w);
            foreach (var c in ctrls)
            {
                int x = 0;
                Control cur = c;
                while (cur != null && cur != this)
                {
                    x += cur.Left;
                    cur = cur.Parent;
                }
                int right = x + c.Width;
                if (x < 0 || right > w)
                    throw new InvalidOperationException(string.Format("Toolbar control '{0}' out of bounds: X={1}, Right={2}, ClientW={3}", c.Name ?? c.GetType().Name, x, right, w));
                sb.AppendFormat(" | {0}:[{1}..{2}]", string.IsNullOrEmpty(c.Text) ? c.GetType().Name : c.Text, x, right);
            }
            return sb.ToString();
        }
    }

    public static class Program
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FreeConsole();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetConsoleProcessList(uint[] lpdwProcessList, uint dwProcessCount);

        [STAThread]
        public static int Main(string[] args)
        {
            bool cliMode = false;
            bool smokeGui = false;
            string cliLogPath = null;
            string cliSavePath = null;
            string cliOutPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a.Equals("--cli", StringComparison.OrdinalIgnoreCase))
                    cliMode = true;
                else if (a.Equals("--smoke-gui", StringComparison.OrdinalIgnoreCase))
                    smokeGui = true;
                else if (a.Equals("--log", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    cliLogPath = args[++i];
                else if (a.Equals("--save", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    cliSavePath = args[++i];
                else if (a.Equals("--out", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    cliOutPath = args[++i];
            }

            if (cliMode)
            {
                try
                {
                    Console.OutputEncoding = Encoding.UTF8;
                }
                catch
                {
                    // Ignore if stdout is redirected
                }
                return RunCli(cliLogPath, cliSavePath, cliOutPath);
            }

            if (smokeGui)
            {
                try { Console.OutputEncoding = Encoding.UTF8; } catch { }
                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var form = new MainForm())
                    {
                        form.CreateControl();
                        Console.WriteLine("LAYOUT_DEFAULT: " + form.VerifyToolbarLayoutSummary());
                        form.Size = new Size(1920, 1040);
                        Console.WriteLine("LAYOUT_1920: " + form.VerifyToolbarLayoutSummary());
                        // Render GDI+ chart offscreen in both bar and time-series modes to verify zero paint exceptions
                        using (var chart = new FactoryChartPanel { Size = new Size(1200, 360) })
                        using (var bmp = new Bitmap(1200, 360))
                        {
                            var superKr = StateAndSaveScanner.ScanStaticBaseline(
                                DataSourceMode.BaselineSuperKr, "Super KR",
                                BenchConfig.DefaultPureKrStates, BenchConfig.DefaultSuperKrStates, false);
                            chart.SetData(superKr, null);
                            chart.DrawToBitmap(bmp, new Rectangle(0, 0, 1200, 360));

                            var sim = GameLogBenchParser.ParseBenchLines(
                                GameLogBenchParser.BuildSimulatedBenchSamples(false), "smoke");
                            chart.SetData(sim, null);
                            chart.DrawToBitmap(bmp, new Rectangle(0, 0, 1200, 360));
                        }
                    }
                    Console.WriteLine("GUI_SMOKE_OK");
                    return 0;
                }
                catch (Exception ex)
                {
                    Console.WriteLine("SMOKE_ERR: " + ex.GetType().FullName + " | " + ex.Message + "\n" + ex.StackTrace);
                    return 2;
                }
            }

            // Hide auto-created console window when launched via double-click without --cli
            uint[] pids = new uint[4];
            uint count = GetConsoleProcessList(pids, 4);
            if (count <= 1)
                FreeConsole();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }

        private static int RunCli(string logPath, string savePath, string outPath)
        {
            try
            {
            var sb = new StringBuilder();
            sb.AppendLine("========================================================================");
            sb.AppendLine(" Super KR FactoryBench CLI 自测与基线对比报告");
            sb.AppendLine("========================================================================");

            // 1. 1936 Static Baseline Scans (Pure KR, Super KR, BlackICE)
            var pureKr = StateAndSaveScanner.ScanStaticBaseline(
                DataSourceMode.BaselinePureKr, "纯原版 KR (1521695605)",
                BenchConfig.DefaultPureKrStates, null, false);
            var superKr = StateAndSaveScanner.ScanStaticBaseline(
                DataSourceMode.BaselineSuperKr, "Super KR (KR + 覆盖)",
                BenchConfig.DefaultPureKrStates, BenchConfig.DefaultSuperKrStates, false);
            var blackIce = StateAndSaveScanner.ScanStaticBaseline(
                DataSourceMode.BaselineBlackIce, "BlackICE (1851181613)",
                BenchConfig.DefaultBlackIceStates, null, true);

            var bundle = new BaselineCompareBundle
            {
                PureKr = pureKr,
                SuperKr = superKr,
                BlackIce = blackIce
            };

            PrintDatasetToBuffer(sb, pureKr);
            PrintDatasetToBuffer(sb, superKr);
            PrintDatasetToBuffer(sb, blackIce);

            // 2. Simulated multi-period SK_BENCH telemetry (Normal + Anomaly)
            sb.AppendLine("\r\n------------------------------------------------------------------------");
            sb.AppendLine(" [测试 2] 内置多期 SK_BENCH 时间序列解析与诊断（含压力异常触发验证）");
            sb.AppendLine("------------------------------------------------------------------------");
            var simNormal = GameLogBenchParser.ParseBenchLines(
                GameLogBenchParser.BuildSimulatedBenchSamples(includeStressAnomaly: false),
                "内置模拟 SK_BENCH (1936-1941 正常均衡演进)");
            PrintDatasetToBuffer(sb, simNormal);

            var simStress = GameLogBenchParser.ParseBenchLines(
                GameLogBenchParser.BuildSimulatedBenchSamples(includeStressAnomaly: true),
                "内置模拟 SK_BENCH (1942 异常样本：RUS过硬 + FRA封顶与装配超限)");
            PrintDatasetToBuffer(sb, simStress);

            // 3. Optional real game.log or .hoi4 save check
            string targetLog = !string.IsNullOrEmpty(logPath) ? logPath : BenchConfig.DefaultGameLog;
            if (File.Exists(targetLog))
            {
                sb.AppendLine("\r\n------------------------------------------------------------------------");
                sb.AppendLine(" [测试 3] 当前 game.log 扫描结果");
                sb.AppendLine("------------------------------------------------------------------------");
                var realLog = GameLogBenchParser.ParseGameLogFile(targetLog);
                PrintDatasetToBuffer(sb, realLog);
            }

            if (!string.IsNullOrEmpty(savePath))
            {
                sb.AppendLine("\r\n------------------------------------------------------------------------");
                sb.AppendLine(" [测试 4] 存档扫描结果");
                sb.AppendLine("------------------------------------------------------------------------");
                var saveDs = StateAndSaveScanner.ScanHoi4SaveFile(savePath);
                PrintDatasetToBuffer(sb, saveDs);
            }

            string output = sb.ToString();
            Console.WriteLine(output);

            if (!string.IsNullOrEmpty(outPath))
            {
                string md = BenchDiagnosticEngine.BuildMarkdownReport(superKr, bundle);
                string dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(outPath, md, new UTF8Encoding(false));
                Console.WriteLine("[CLI] 已写入 Markdown 报告: " + outPath);
            }

            return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[CLI ERROR] " + ex.GetType().FullName + ": " + ex.Message);
                Console.Error.WriteLine(ex.StackTrace);
                return 1;
            }
        }

        private static void PrintDatasetToBuffer(StringBuilder sb, BenchDataset ds)
        {
            sb.AppendLine();
            sb.AppendLine(">>> " + ds.Title);
            if (!string.IsNullOrEmpty(ds.Subtitle))
                sb.AppendLine("    " + ds.Subtitle);
            if (!string.IsNullOrEmpty(ds.NoticeMessage))
                sb.AppendLine("    [Notice] " + ds.NoticeMessage.Replace("\r\n", " | "));
            if (!ds.HasData) return;

            int gerTotal = ds.Latest.ContainsKey("GER") ? ds.Latest["GER"].Total : 0;
            sb.AppendLine("    TAG | 州数 | 民工 | 军工 | 船坞 | 总厂 | 对德比 | 主厂军工% | Cap(达成率)   | Stage | 装配(坦/炮/发/空=合) | 精炼(钢/铝/橡=合) | 状态");
            foreach (string tag in BenchConfig.TargetTags)
            {
                var st = ds.Latest[tag];
                string ratio = gerTotal > 0 ? ((double)st.Total / gerTotal).ToString("F2", CultureInfo.InvariantCulture) + "x" : "-";
                string states = st.OwnedStates >= 0 ? st.OwnedStates.ToString(CultureInfo.InvariantCulture) : "-";
                string capStr = st.Cap > 0
                    ? string.Format("{0}({1:F1}%)", st.Cap, st.CapProgress * 100.0)
                    : "-";
                string asm = string.Format("{0}/{1}/{2}/{3}={4}", st.TankAsm, st.ArtAsm, st.EngAsm, st.AirAsm, st.TotalAsm);
                string refs = string.Format("{0}/{1}/{2}={3}", st.SteelRef, st.AluRef, st.RubRef, st.TotalRef);
                string sev = BenchDiagnosticEngine.SeverityBadge(ds.CountryStatus[tag]);
                sb.AppendFormat("    {0,-3} | {1,4} | {2,4} | {3,4} | {4,4} | {5,4} | {6,6} | {7,8:F1}% | {8,-13} | S{9,-4} | {10,-20} | {11,-17} | {12}\r\n",
                    tag, states, st.Civ, st.Mil, st.Dock, st.Total, ratio,
                    st.MilShareOfMain * 100.0, capStr, st.Stage, asm, refs, sev);
            }

            if (gerTotal > 0)
            {
                double co = (double)(ds.Latest["FRA"].Total + ds.Latest["RUS"].Total) / gerTotal;
                sb.AppendFormat("    [合力] (FRA+RUS)/GER = {0:F2}x\r\n", co);
            }

            foreach (var d in ds.Diagnostics)
            {
                sb.AppendFormat("    [{0}] {1} | {2}: {3}\r\n",
                    BenchDiagnosticEngine.SeverityBadge(d.Severity), d.Category, d.Title, d.Detail);
            }
        }
    }
}
