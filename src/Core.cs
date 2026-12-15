using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace WoWLocaleSwitcher
{
    public class LocaleDef
    {
        public string Code;
        public string Name;
        public string ShortName;

        public LocaleDef(string code, string name, string shortName)
        {
            Code = code;
            Name = name;
            ShortName = shortName;
        }
    }

    public class BuildInfoEntry
    {
        public string Product;
        public string Branch;
        public string Version;
        public string Tags;
        public List<string> TextLocales = new List<string>();
        public List<string> SpeechLocales = new List<string>();
    }

    public class ProductDbInstall
    {
        public string ProductCode;
        public string Uid;
        public string InstallPath;
        public string PlayRegion;
        public string SelectedTextLocale;
        public string SelectedSpeechLocale;
        public string GameSubDir;
        public string Version;
        public List<string> InstalledLocales = new List<string>();
    }

    public class WowClientInfo
    {
        public string ProductUid;
        public string DisplayName;
        public string ShortName;
        public string RootDir;
        public string SubDir;
        public string FlavorDir;
        public string ExePath;
        public string ConfigWtfPath;
        public string Version;
        public string Branch;
        public List<string> InstalledTextLocales = new List<string>();
        public List<string> InstalledSpeechLocales = new List<string>();
        public string ConfigTextLocale;
        public string ConfigAudioLocale;
        public bool DialogSoundEnabled = true;

        public override string ToString()
        {
            return DisplayName;
        }

        public bool HasTextLocale(string locale)
        {
            for (int i = 0; i < InstalledTextLocales.Count; i++)
            {
                if (string.Equals(InstalledTextLocales[i], locale, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public bool HasSpeechLocale(string locale)
        {
            for (int i = 0; i < InstalledSpeechLocales.Count; i++)
            {
                if (string.Equals(InstalledSpeechLocales[i], locale, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

    public class AppSettings
    {
        public string LastUid = "wowf";
        public string LastExePath = "";
        public string CustomRootDir = "";
        public string LastTextLocale = "zhCN";
        public string LastAudioLocale = "zhCN";
        public bool EnsureVoice = true;
        public bool CloseAfterLaunch = false;

        private static string GetSettingsPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WoWLocaleSwitcher");
            return Path.Combine(dir, "settings.ini");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = GetSettingsPath();
                if (!File.Exists(path)) return s;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "LastUid") s.LastUid = v;
                    else if (k == "LastExePath") s.LastExePath = v;
                    else if (k == "CustomRootDir") s.CustomRootDir = v;
                    else if (k == "LastTextLocale" && !string.IsNullOrEmpty(v)) s.LastTextLocale = v;
                    else if (k == "LastAudioLocale" && !string.IsNullOrEmpty(v)) s.LastAudioLocale = v;
                    else if (k == "EnsureVoice") s.EnsureVoice = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                    else if (k == "CloseAfterLaunch") s.CloseAfterLaunch = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = GetSettingsPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("LastUid=" + (LastUid ?? ""));
                sb.AppendLine("LastExePath=" + (LastExePath ?? ""));
                sb.AppendLine("CustomRootDir=" + (CustomRootDir ?? ""));
                sb.AppendLine("LastTextLocale=" + (LastTextLocale ?? "zhCN"));
                sb.AppendLine("LastAudioLocale=" + (LastAudioLocale ?? "zhCN"));
                sb.AppendLine("EnsureVoice=" + (EnsureVoice ? "1" : "0"));
                sb.AppendLine("CloseAfterLaunch=" + (CloseAfterLaunch ? "1" : "0"));
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }
    }

    public static class WowCore
    {
        public const string GlobalProductDbPath = @"C:\ProgramData\Battle.net\Agent\product.db";
        public const string LaunchOptionsRegSubKey = @"Software\Blizzard Entertainment\Battle.net\Launch Options\WoW";

        public static readonly LocaleDef[] SupportedLocales = new LocaleDef[]
        {
            new LocaleDef("zhCN", "简体中文",       "简中"),
            new LocaleDef("enUS", "英文 (美式)",    "英文"),
            new LocaleDef("zhTW", "繁体中文",       "繁中"),
            new LocaleDef("enGB", "英文 (英式)",    "英式英文"),
            new LocaleDef("koKR", "韩语",           "韩语"),
            new LocaleDef("deDE", "德语",           "德语"),
            new LocaleDef("frFR", "法语",           "法语"),
            new LocaleDef("esES", "西班牙语 (欧)",  "西语(欧)"),
            new LocaleDef("esMX", "西班牙语 (拉美)","西语(拉美)"),
            new LocaleDef("ruRU", "俄语",           "俄语"),
            new LocaleDef("ptBR", "葡萄牙语",       "葡语"),
            new LocaleDef("itIT", "意大利语",       "意语")
        };

        private static readonly Dictionary<string, string[]> KnownFlavors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "wowf",              new string[] { "无限服 (_forever_)",         "魔兽无限服", "_forever_",       "Wow.exe",        "1" } },
            { "wow",               new string[] { "正式服 (_retail_)",          "魔兽正式服", "_retail_",        "Wow.exe",        "2" } },
            { "wow_classic_titan", new string[] { "时光服 (_classic_titan_)",   "魔兽时光服", "_classic_titan_", "WowClassic.exe", "3" } },
            { "wow_classic_era",   new string[] { "经典旧世 (_classic_era_)",   "魔兽永久60", "_classic_era_",   "WowClassic.exe", "4" } },
            { "wow_anniversary",   new string[] { "周年服 (_anniversary_)",     "魔兽周年服", "_anniversary_",   "WowClassic.exe", "5" } },
            { "wow_classic",       new string[] { "怀旧服 (_classic_)",         "魔兽怀旧服", "_classic_",       "WowClassic.exe", "6" } }
        };

        private static readonly string[] KnownSubDirs = new string[]
        {
            "_forever_", "_retail_", "_classic_titan_", "_classic_era_", "_anniversary_", "_classic_"
        };

        public static LocaleDef FindLocaleDef(string code)
        {
            if (string.IsNullOrEmpty(code)) return null;
            for (int i = 0; i < SupportedLocales.Length; i++)
            {
                if (string.Equals(SupportedLocales[i].Code, code, StringComparison.OrdinalIgnoreCase))
                    return SupportedLocales[i];
            }
            return null;
        }

        public static string NormalizeLocale(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return null;
            string s = raw.Trim().Replace("-", "").Replace("_", "").ToLowerInvariant();
            if (s == "en" || s == "enus" || s == "us") return "enUS";
            if (s == "engb" || s == "gb" || s == "uk") return "enGB";
            if (s == "zh" || s == "cn" || s == "zhcn") return "zhCN";
            if (s == "tw" || s == "zhtw") return "zhTW";
            if (s == "ko" || s == "kr" || s == "kokr") return "koKR";
            if (s == "de" || s == "dede") return "deDE";
            if (s == "fr" || s == "frfr") return "frFR";
            if (s == "es" || s == "eses") return "esES";
            if (s == "esmx" || s == "mx") return "esMX";
            if (s == "ru" || s == "ruru") return "ruRU";
            if (s == "pt" || s == "br" || s == "ptbr") return "ptBR";
            if (s == "it" || s == "itit") return "itIT";

            // 允许任意合法 4 字符语言代码（如 xxXX）
            string t = raw.Trim();
            if (Regex.IsMatch(t, @"^[a-z]{2}[A-Z]{2}$")) return t;
            return null;
        }

        public static string GetLocaleDisplayName(string locale)
        {
            LocaleDef def = FindLocaleDef(locale);
            if (def != null) return def.Name + " (" + def.Code + ")";
            return string.IsNullOrEmpty(locale) ? "未知" : locale;
        }

        public static string GetLocaleShortName(string locale)
        {
            LocaleDef def = FindLocaleDef(locale);
            if (def != null) return def.ShortName;
            return string.IsNullOrEmpty(locale) ? "未知" : locale;
        }

        public static string GetComboLabel(string textLocale, string audioLocale)
        {
            if (string.Equals(textLocale, audioLocale, StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(textLocale, "zhCN", StringComparison.OrdinalIgnoreCase)) return "全中文";
                if (string.Equals(textLocale, "enUS", StringComparison.OrdinalIgnoreCase)) return "全英文";
                if (string.Equals(textLocale, "zhTW", StringComparison.OrdinalIgnoreCase)) return "繁体中文";
                return GetLocaleShortName(textLocale);
            }
            if (string.Equals(textLocale, "zhCN", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(audioLocale, "enUS", StringComparison.OrdinalIgnoreCase))
                return "中字英配";
            if (string.Equals(textLocale, "zhTW", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(audioLocale, "enUS", StringComparison.OrdinalIgnoreCase))
                return "繁中英配";
            return GetLocaleShortName(textLocale) + "界面+" + GetLocaleShortName(audioLocale) + "语音";
        }

        public static string GetRegistryLocale()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LaunchOptionsRegSubKey, false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("LOCALE");
                        if (v != null) return v.ToString().Trim();
                    }
                }
            }
            catch { }
            return "";
        }

        public static string GetRegistryAudioLocale()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LaunchOptionsRegSubKey, false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("LOCALE_AUDIO");
                        if (v != null) return v.ToString().Trim();
                    }
                }
            }
            catch { }
            return "";
        }

        public static string GetRegistryRegion()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(LaunchOptionsRegSubKey, false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("REGION");
                        if (v != null) return v.ToString().Trim();
                    }
                }
            }
            catch { }
            return "";
        }

        public static void SetRegistryLocale(string textLocale, string audioLocale)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(LaunchOptionsRegSubKey))
            {
                if (key == null)
                    throw new InvalidOperationException("无法打开注册表项 HKCU\\" + LaunchOptionsRegSubKey);
                key.SetValue("LOCALE", textLocale, RegistryValueKind.String);
                key.SetValue("LOCALE_AUDIO", audioLocale, RegistryValueKind.String);
            }
        }

        // ------------------------------------------------------------------
        // 通用 Protobuf Wire-Format 读取器（解析 Battle.net product.db）
        // ------------------------------------------------------------------
        private static ulong ReadVarint(byte[] data, ref int pos, int end)
        {
            ulong result = 0;
            int shift = 0;
            while (pos < end)
            {
                byte b = data[pos++];
                result |= ((ulong)(b & 0x7F)) << shift;
                if ((b & 0x80) == 0) break;
                shift += 7;
                if (shift > 63) break;
            }
            return result;
        }

        private static void SkipField(byte[] data, ref int pos, int end, int wireType)
        {
            switch (wireType)
            {
                case 0:
                    ReadVarint(data, ref pos, end);
                    break;
                case 1:
                    pos = Math.Min(end, pos + 8);
                    break;
                case 2:
                    int len = (int)ReadVarint(data, ref pos, end);
                    if (len < 0) pos = end;
                    else pos = Math.Min(end, pos + len);
                    break;
                case 5:
                    pos = Math.Min(end, pos + 4);
                    break;
                default:
                    pos = end;
                    break;
            }
        }

        private static string ReadUtf8(byte[] data, int start, int len)
        {
            if (len <= 0 || start < 0 || start + len > data.Length) return "";
            return Encoding.UTF8.GetString(data, start, len);
        }

        private static void ParseLanguageEntry(byte[] data, int start, int end, List<string> target)
        {
            int pos = start;
            while (pos < end)
            {
                ulong tag = ReadVarint(data, ref pos, end);
                int field = (int)(tag >> 3);
                int wire = (int)(tag & 7);
                if (field == 1 && wire == 2)
                {
                    int len = (int)ReadVarint(data, ref pos, end);
                    if (len >= 0 && pos + len <= end)
                    {
                        string loc = ReadUtf8(data, pos, len);
                        if (!string.IsNullOrEmpty(loc) && !target.Contains(loc))
                            target.Add(loc);
                    }
                    pos += Math.Max(0, len);
                }
                else
                {
                    SkipField(data, ref pos, end, wire);
                }
            }
        }

        private static void ParseUserSettings(byte[] data, int start, int end, ProductDbInstall item)
        {
            int pos = start;
            while (pos < end)
            {
                ulong tag = ReadVarint(data, ref pos, end);
                int field = (int)(tag >> 3);
                int wire = (int)(tag & 7);
                if (wire == 2)
                {
                    int len = (int)ReadVarint(data, ref pos, end);
                    if (len < 0 || pos + len > end) break;
                    if (field == 1) item.InstallPath = ReadUtf8(data, pos, len);
                    else if (field == 2) item.PlayRegion = ReadUtf8(data, pos, len);
                    else if (field == 6) item.SelectedTextLocale = ReadUtf8(data, pos, len);
                    else if (field == 7) item.SelectedSpeechLocale = ReadUtf8(data, pos, len);
                    else if (field == 8) ParseLanguageEntry(data, pos, pos + len, item.InstalledLocales);
                    else if (field == 13) item.GameSubDir = ReadUtf8(data, pos, len);
                    pos += len;
                }
                else
                {
                    SkipField(data, ref pos, end, wire);
                }
            }
        }

        private static void ParseBaseState(byte[] data, int start, int end, ProductDbInstall item)
        {
            int pos = start;
            while (pos < end)
            {
                ulong tag = ReadVarint(data, ref pos, end);
                int field = (int)(tag >> 3);
                int wire = (int)(tag & 7);
                if (field == 7 && wire == 2)
                {
                    int len = (int)ReadVarint(data, ref pos, end);
                    if (len >= 0 && pos + len <= end)
                        item.Version = ReadUtf8(data, pos, len);
                    pos += Math.Max(0, len);
                }
                else
                {
                    SkipField(data, ref pos, end, wire);
                }
            }
        }

        private static void ParseCachedState(byte[] data, int start, int end, ProductDbInstall item)
        {
            int pos = start;
            while (pos < end)
            {
                ulong tag = ReadVarint(data, ref pos, end);
                int field = (int)(tag >> 3);
                int wire = (int)(tag & 7);
                if (field == 1 && wire == 2)
                {
                    int len = (int)ReadVarint(data, ref pos, end);
                    if (len >= 0 && pos + len <= end)
                        ParseBaseState(data, pos, pos + len, item);
                    pos += Math.Max(0, len);
                }
                else
                {
                    SkipField(data, ref pos, end, wire);
                }
            }
        }

        private static ProductDbInstall ParseProductInstall(byte[] data, int start, int end)
        {
            ProductDbInstall item = new ProductDbInstall();
            int pos = start;
            while (pos < end)
            {
                ulong tag = ReadVarint(data, ref pos, end);
                int field = (int)(tag >> 3);
                int wire = (int)(tag & 7);
                if (wire == 2)
                {
                    int len = (int)ReadVarint(data, ref pos, end);
                    if (len < 0 || pos + len > end) break;
                    if (field == 1) item.Uid = ReadUtf8(data, pos, len);
                    else if (field == 2) item.ProductCode = ReadUtf8(data, pos, len);
                    else if (field == 3) ParseUserSettings(data, pos, pos + len, item);
                    else if (field == 4) ParseCachedState(data, pos, pos + len, item);
                    pos += len;
                }
                else
                {
                    SkipField(data, ref pos, end, wire);
                }
            }
            return item;
        }

        public static List<ProductDbInstall> ReadProductDb(string dbPath)
        {
            List<ProductDbInstall> list = new List<ProductDbInstall>();
            try
            {
                if (!File.Exists(dbPath)) return list;
                byte[] data = File.ReadAllBytes(dbPath);
                int pos = 0;
                int end = data.Length;
                while (pos < end)
                {
                    ulong tag = ReadVarint(data, ref pos, end);
                    int field = (int)(tag >> 3);
                    int wire = (int)(tag & 7);
                    if (field == 1 && wire == 2)
                    {
                        int len = (int)ReadVarint(data, ref pos, end);
                        if (len < 0 || pos + len > end) break;
                        ProductDbInstall p = ParseProductInstall(data, pos, pos + len);
                        if (!string.IsNullOrEmpty(p.Uid))
                            list.Add(p);
                        pos += len;
                    }
                    else
                    {
                        SkipField(data, ref pos, end, wire);
                    }
                }
            }
            catch { }
            return list;
        }

        // ------------------------------------------------------------------
        // .build.info 解析
        // ------------------------------------------------------------------
        public static Dictionary<string, BuildInfoEntry> ParseBuildInfo(string rootDir)
        {
            Dictionary<string, BuildInfoEntry> map = new Dictionary<string, BuildInfoEntry>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string biPath = Path.Combine(rootDir, ".build.info");
                if (!File.Exists(biPath)) return map;
                string[] lines = File.ReadAllLines(biPath, Encoding.UTF8);
                if (lines.Length < 2) return map;

                string[] headers = lines[0].Split('|');
                int idxBranch = -1, idxTags = -1, idxVersion = -1, idxProduct = -1;
                for (int i = 0; i < headers.Length; i++)
                {
                    string h = headers[i].Split('!')[0].Trim();
                    if (h == "Branch") idxBranch = i;
                    else if (h == "Tags") idxTags = i;
                    else if (h == "Version") idxVersion = i;
                    else if (h == "Product") idxProduct = i;
                }
                if (idxProduct < 0) return map;

                for (int r = 1; r < lines.Length; r++)
                {
                    if (string.IsNullOrWhiteSpace(lines[r])) continue;
                    string[] cols = lines[r].Split('|');
                    if (cols.Length <= idxProduct) continue;
                    string prod = cols[idxProduct].Trim();
                    if (string.IsNullOrEmpty(prod)) continue;

                    BuildInfoEntry e = new BuildInfoEntry();
                    e.Product = prod;
                    e.Branch = (idxBranch >= 0 && cols.Length > idxBranch) ? cols[idxBranch].Trim() : "";
                    e.Version = (idxVersion >= 0 && cols.Length > idxVersion) ? cols[idxVersion].Trim() : "";
                    e.Tags = (idxTags >= 0 && cols.Length > idxTags) ? cols[idxTags] : "";

                    MatchCollection tm = Regex.Matches(e.Tags, @"\b([a-z]{2}[A-Z]{2})\s+text\?");
                    for (int k = 0; k < tm.Count; k++)
                    {
                        string loc = tm[k].Groups[1].Value;
                        if (!e.TextLocales.Contains(loc)) e.TextLocales.Add(loc);
                    }
                    MatchCollection sm = Regex.Matches(e.Tags, @"\b([a-z]{2}[A-Z]{2})\s+speech\?");
                    for (int k = 0; k < sm.Count; k++)
                    {
                        string loc = sm[k].Groups[1].Value;
                        if (!e.SpeechLocales.Contains(loc)) e.SpeechLocales.Add(loc);
                    }
                    map[prod] = e;
                }
            }
            catch { }
            return map;
        }

        private static string ReadFlavorUid(string flavorDir)
        {
            try
            {
                string f = Path.Combine(flavorDir, ".flavor.info");
                if (!File.Exists(f)) return null;
                string[] lines = File.ReadAllLines(f, Encoding.UTF8);
                if (lines.Length >= 2 && !string.IsNullOrWhiteSpace(lines[1]))
                    return lines[1].Trim();
            }
            catch { }
            return null;
        }

        private static string FindExeInFlavorDir(string flavorDir, string preferredExe)
        {
            string[] candidates = new string[] { preferredExe, "Wow.exe", "WowClassic.exe" };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (string.IsNullOrEmpty(candidates[i])) continue;
                string full = Path.Combine(flavorDir, candidates[i]);
                if (File.Exists(full)) return full;
            }
            return null;
        }

        private static void ReadConfigWtfInfo(WowClientInfo client)
        {
            try
            {
                if (!File.Exists(client.ConfigWtfPath)) return;
                Encoding enc = Encoding.GetEncoding(28591);
                string text = enc.GetString(File.ReadAllBytes(client.ConfigWtfPath));
                Match m1 = Regex.Match(text, @"SET\s+textLocale\s+""([^""]*)""");
                if (m1.Success) client.ConfigTextLocale = m1.Groups[1].Value;
                Match m2 = Regex.Match(text, @"SET\s+audioLocale\s+""([^""]*)""");
                if (m2.Success) client.ConfigAudioLocale = m2.Groups[1].Value;
                Match m3 = Regex.Match(text, @"SET\s+Sound_EnableDialog\s+""([^""]*)""");
                if (m3.Success) client.DialogSoundEnabled = (m3.Groups[1].Value != "0");
            }
            catch { }
        }

        // ------------------------------------------------------------------
        // 自动发现所有已安装的魔兽世界客户端
        // ------------------------------------------------------------------
        public static List<WowClientInfo> DiscoverClients(string extraRootDir)
        {
            List<string> candidateRoots = new List<string>();
            Action<string> addRoot = delegate(string dir)
            {
                if (string.IsNullOrWhiteSpace(dir)) return;
                string norm = dir.Trim().Replace('/', '\\').TrimEnd('\\');
                if (!Directory.Exists(norm)) return;
                string leaf = Path.GetFileName(norm);
                if (leaf.StartsWith("_") && leaf.EndsWith("_"))
                {
                    string parent = Path.GetDirectoryName(norm);
                    if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                        norm = parent.TrimEnd('\\');
                }
                for (int i = 0; i < candidateRoots.Count; i++)
                {
                    if (string.Equals(candidateRoots[i], norm, StringComparison.OrdinalIgnoreCase))
                        return;
                }
                candidateRoots.Add(norm);
            };

            addRoot(extraRootDir);

            // 1. 全局 Battle.net product.db
            List<ProductDbInstall> globalInstalls = ReadProductDb(GlobalProductDbPath);
            for (int i = 0; i < globalInstalls.Count; i++)
            {
                ProductDbInstall p = globalInstalls[i];
                if (p.Uid != null && p.Uid.StartsWith("wow", StringComparison.OrdinalIgnoreCase))
                    addRoot(p.InstallPath);
            }

            // 2. 注册表卸载信息
            string[] uninstallKeys = new string[]
            {
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\World of Warcraft",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\World of Warcraft",
                @"SOFTWARE\WOW6432Node\Blizzard Entertainment\World of Warcraft",
                @"SOFTWARE\Blizzard Entertainment\World of Warcraft"
            };
            for (int i = 0; i < uninstallKeys.Length; i++)
            {
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(uninstallKeys[i], false))
                    {
                        if (k == null) continue;
                        object v1 = k.GetValue("InstallLocation");
                        if (v1 != null) addRoot(v1.ToString());
                        object v2 = k.GetValue("InstallPath");
                        if (v2 != null) addRoot(v2.ToString());
                    }
                }
                catch { }
            }

            // 3. 程序所在目录及上级目录
            try
            {
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                addRoot(exeDir);
                string parent = Path.GetDirectoryName(exeDir.TrimEnd('\\'));
                if (!string.IsNullOrEmpty(parent)) addRoot(parent);
            }
            catch { }

            // 4. 常见默认路径
            addRoot(@"C:\Program Files (x86)\World of Warcraft");
            addRoot(@"D:\World of Warcraft");
            addRoot(@"E:\World of Warcraft");

            Dictionary<string, WowClientInfo> found = new Dictionary<string, WowClientInfo>(StringComparer.OrdinalIgnoreCase);

            for (int r = 0; r < candidateRoots.Count; r++)
            {
                string root = candidateRoots[r];
                Dictionary<string, BuildInfoEntry> buildMap = ParseBuildInfo(root);
                List<ProductDbInstall> localInstalls = ReadProductDb(Path.Combine(root, ".product.db"));

                List<string> subDirs = new List<string>(KnownSubDirs);
                for (int i = 0; i < localInstalls.Count; i++)
                {
                    string sd = localInstalls[i].GameSubDir;
                    if (!string.IsNullOrEmpty(sd) && !subDirs.Contains(sd))
                        subDirs.Add(sd);
                }

                // 自动补充根目录下任意形如 _*_ 的魔兽版本子目录（如 _ptr_ / _beta_）
                try
                {
                    string[] dirs = Directory.GetDirectories(root, "_*_");
                    for (int d = 0; d < dirs.Length; d++)
                    {
                        string name = Path.GetFileName(dirs[d]);
                        if (!string.IsNullOrEmpty(name) && !subDirs.Contains(name))
                            subDirs.Add(name);
                    }
                }
                catch { }

                for (int s = 0; s < subDirs.Count; s++)
                {
                    string sub = subDirs[s];
                    string flavorDir = Path.Combine(root, sub);
                    if (!Directory.Exists(flavorDir)) continue;

                    string uid = ReadFlavorUid(flavorDir);
                    if (string.IsNullOrEmpty(uid))
                    {
                        foreach (KeyValuePair<string, string[]> kv in KnownFlavors)
                        {
                            if (string.Equals(kv.Value[2], sub, StringComparison.OrdinalIgnoreCase))
                            {
                                uid = kv.Key;
                                break;
                            }
                        }
                    }
                    if (string.IsNullOrEmpty(uid)) continue;

                    string preferredExe = "Wow.exe";
                    string displayName = uid + " (" + sub + ")";
                    string shortName = "魔兽-" + uid;
                    if (KnownFlavors.ContainsKey(uid))
                    {
                        displayName = KnownFlavors[uid][0];
                        shortName = KnownFlavors[uid][1];
                        preferredExe = KnownFlavors[uid][3];
                    }

                    string exePath = FindExeInFlavorDir(flavorDir, preferredExe);
                    if (string.IsNullOrEmpty(exePath)) continue;

                    string dedupKey = exePath.ToLowerInvariant();
                    if (found.ContainsKey(dedupKey)) continue;

                    WowClientInfo info = new WowClientInfo();
                    info.ProductUid = uid;
                    info.DisplayName = displayName;
                    info.ShortName = shortName;
                    info.RootDir = root;
                    info.SubDir = sub;
                    info.FlavorDir = flavorDir;
                    info.ExePath = exePath;
                    info.ConfigWtfPath = Path.Combine(Path.Combine(flavorDir, "WTF"), "Config.wtf");

                    if (buildMap.ContainsKey(uid))
                    {
                        BuildInfoEntry bi = buildMap[uid];
                        info.Branch = bi.Branch;
                        info.Version = bi.Version;
                        info.InstalledTextLocales.AddRange(bi.TextLocales);
                        info.InstalledSpeechLocales.AddRange(bi.SpeechLocales);
                    }

                    for (int i = 0; i < localInstalls.Count; i++)
                    {
                        if (string.Equals(localInstalls[i].Uid, uid, StringComparison.OrdinalIgnoreCase))
                        {
                            if (string.IsNullOrEmpty(info.Version))
                                info.Version = localInstalls[i].Version;
                            for (int l = 0; l < localInstalls[i].InstalledLocales.Count; l++)
                            {
                                string loc = localInstalls[i].InstalledLocales[l];
                                if (!info.HasTextLocale(loc)) info.InstalledTextLocales.Add(loc);
                                if (!info.HasSpeechLocale(loc)) info.InstalledSpeechLocales.Add(loc);
                            }
                            break;
                        }
                    }

                    if (string.IsNullOrEmpty(info.Version))
                    {
                        try
                        {
                            FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(exePath);
                            info.Version = fvi.FileVersion;
                        }
                        catch { }
                    }

                    ReadConfigWtfInfo(info);
                    found[dedupKey] = info;
                }
            }

            List<WowClientInfo> result = new List<WowClientInfo>(found.Values);

            Dictionary<string, int> uidCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < result.Count; i++)
            {
                int cnt = 0;
                uidCounts.TryGetValue(result[i].ProductUid, out cnt);
                uidCounts[result[i].ProductUid] = cnt + 1;
            }
            for (int i = 0; i < result.Count; i++)
            {
                if (uidCounts[result[i].ProductUid] > 1)
                {
                    string rootDrive = Path.GetPathRoot(result[i].RootDir);
                    if (!string.IsNullOrEmpty(rootDrive))
                        rootDrive = rootDrive.TrimEnd('\\');
                    else
                        rootDrive = result[i].RootDir;
                    result[i].DisplayName = result[i].DisplayName + " [" + rootDrive + "]";
                }
            }

            result.Sort(delegate(WowClientInfo a, WowClientInfo b)
            {
                int pa = GetFlavorSortOrder(a.ProductUid);
                int pb = GetFlavorSortOrder(b.ProductUid);
                if (pa != pb) return pa.CompareTo(pb);

                int sa = ScoreClientQuality(a);
                int sb = ScoreClientQuality(b);
                if (sa != sb) return sb.CompareTo(sa);

                return string.Compare(b.Version ?? "", a.Version ?? "", StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        private static int ScoreClientQuality(WowClientInfo c)
        {
            int score = 0;
            if (string.Equals(c.Branch, "cn", StringComparison.OrdinalIgnoreCase)) score += 100;
            else if (!string.IsNullOrEmpty(c.Branch)) score += 40;
            score += c.InstalledTextLocales.Count * 15;
            if (File.Exists(c.ConfigWtfPath)) score += 10;
            return score;
        }

        private static int GetFlavorSortOrder(string uid)
        {
            if (KnownFlavors.ContainsKey(uid))
            {
                int o;
                if (int.TryParse(KnownFlavors[uid][4], out o)) return o;
            }
            return 99;
        }

        // ------------------------------------------------------------------
        // 精准查找与关闭指定路径的游戏进程（绝不误杀其他版本与战网）
        // ------------------------------------------------------------------
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int flags, StringBuilder exeName, ref int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private static string TryGetProcessPath(Process p)
        {
            // 优先使用 Win32 QueryFullProcessImageName（极快，零 WMI 卡顿）
            IntPtr h = IntPtr.Zero;
            try
            {
                // PROCESS_QUERY_LIMITED_INFORMATION = 0x1000
                h = OpenProcess(0x1000, false, p.Id);
                if (h != IntPtr.Zero)
                {
                    int cap = 1024;
                    StringBuilder sb = new StringBuilder(cap);
                    if (QueryFullProcessImageName(h, 0, sb, ref cap))
                        return sb.ToString();
                }
            }
            catch { }
            finally
            {
                if (h != IntPtr.Zero) CloseHandle(h);
            }

            try
            {
                if (p.MainModule != null && !string.IsNullOrEmpty(p.MainModule.FileName))
                    return p.MainModule.FileName;
            }
            catch { }

            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher(
                    "SELECT ExecutablePath FROM Win32_Process WHERE ProcessId = " + p.Id))
                {
                    foreach (ManagementObject obj in s.Get())
                    {
                        object v = obj["ExecutablePath"];
                        if (v != null) return v.ToString();
                    }
                }
            }
            catch { }
            return null;
        }

        public static bool IsClientRunning(string exePath)
        {
            if (string.IsNullOrEmpty(exePath)) return false;
            return FindRunningClientProcesses(exePath).Count > 0;
        }

        public static List<Process> FindRunningClientProcesses(string exePath)
        {
            List<Process> matched = new List<Process>();
            string procName = Path.GetFileNameWithoutExtension(exePath);
            Process[] list = Process.GetProcessesByName(procName);
            for (int i = 0; i < list.Length; i++)
            {
                string path = TryGetProcessPath(list[i]);
                if (!string.IsNullOrEmpty(path) &&
                    string.Equals(path, exePath, StringComparison.OrdinalIgnoreCase))
                {
                    matched.Add(list[i]);
                }
            }
            return matched;
        }

        public static void StopClientProcess(string exePath, Action<string> log)
        {
            List<Process> procs = FindRunningClientProcesses(exePath);
            if (procs.Count == 0) return;

            if (log != null) log("正在关闭运行中的目标客户端...");
            for (int i = 0; i < procs.Count; i++)
            {
                try
                {
                    if (procs[i].MainWindowHandle != IntPtr.Zero)
                        procs[i].CloseMainWindow();
                }
                catch { }
            }

            DateTime graceEnd = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < graceEnd)
            {
                if (FindRunningClientProcesses(exePath).Count == 0) break;
                Thread.Sleep(250);
            }

            List<Process> remain = FindRunningClientProcesses(exePath);
            for (int i = 0; i < remain.Count; i++)
            {
                try { remain[i].Kill(); } catch { }
            }

            DateTime killEnd = DateTime.UtcNow.AddSeconds(8);
            while (DateTime.UtcNow < killEnd)
            {
                if (FindRunningClientProcesses(exePath).Count == 0) break;
                Thread.Sleep(250);
            }

            if (FindRunningClientProcesses(exePath).Count > 0)
                throw new InvalidOperationException("目标游戏进程未能关闭，请先手动退出游戏后再试。");

            Thread.Sleep(600);
        }

        // ------------------------------------------------------------------
        // 更新 Config.wtf（支持独立设置 textLocale 与 audioLocale）
        // ------------------------------------------------------------------
        public static void UpdateConfigWtf(string cfgPath, string textLocale, string audioLocale, bool ensureVoice)
        {
            string dir = Path.GetDirectoryName(cfgPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            Encoding enc = Encoding.GetEncoding(28591);
            string text = "";
            if (File.Exists(cfgPath))
            {
                FileAttributes attr = File.GetAttributes(cfgPath);
                if ((attr & FileAttributes.ReadOnly) != 0)
                    File.SetAttributes(cfgPath, attr & ~FileAttributes.ReadOnly);

                try { File.Copy(cfgPath, cfgPath + ".bak", true); } catch { }
                text = enc.GetString(File.ReadAllBytes(cfgPath));
            }

            text = UpsertCvar(text, "textLocale", textLocale);
            text = UpsertCvar(text, "audioLocale", audioLocale);

            if (ensureVoice)
            {
                if (Regex.IsMatch(text, @"SET\s+Sound_EnableAllSound\s+""0"""))
                    text = Regex.Replace(text, @"SET\s+Sound_EnableAllSound\s+""0""", @"SET Sound_EnableAllSound ""1""");
                text = UpsertCvar(text, "Sound_EnableDialog", "1");
                text = UpsertCvar(text, "Sound_EnableEmoteSounds", "1");
            }

            File.WriteAllBytes(cfgPath, enc.GetBytes(text));
        }

        private static string UpsertCvar(string text, string name, string value)
        {
            string pattern = @"SET\s+" + Regex.Escape(name) + @"\s+""[^""]*""";
            string replacement = "SET " + name + " \"" + value + "\"";
            if (Regex.IsMatch(text, pattern))
                return Regex.Replace(text, pattern, replacement);
            if (text.Length > 0 && !text.EndsWith("\n"))
                text += "\r\n";
            return text + replacement + "\r\n";
        }

        // ------------------------------------------------------------------
        // 查找并确保国服战网在线
        // ------------------------------------------------------------------
        public static string FindBattleNetLauncher()
        {
            List<string> dirs = new List<string>();
            string pf86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
            string pf = Environment.GetEnvironmentVariable("ProgramFiles");
            if (!string.IsNullOrEmpty(pf86)) dirs.Add(Path.Combine(pf86, "Battle.net"));
            if (!string.IsNullOrEmpty(pf)) dirs.Add(Path.Combine(pf, "Battle.net"));
            dirs.Add(@"C:\Program Files (x86)\Battle.net");
            dirs.Add(@"C:\Program Files\Battle.net");

            string[] regKeys = new string[]
            {
                @"SOFTWARE\WOW6432Node\Blizzard Entertainment\Launcher",
                @"SOFTWARE\Blizzard Entertainment\Launcher"
            };
            for (int i = 0; i < regKeys.Length; i++)
            {
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(regKeys[i], false))
                    {
                        if (k != null)
                        {
                            object v = k.GetValue("InstallPath");
                            if (v != null) dirs.Add(v.ToString());
                        }
                    }
                }
                catch { }
            }

            for (int i = 0; i < dirs.Count; i++)
            {
                if (string.IsNullOrEmpty(dirs[i])) continue;
                string c1 = Path.Combine(dirs[i], "Battle.net Launcher.exe");
                if (File.Exists(c1)) return c1;
                string c2 = Path.Combine(dirs[i], "Battle.net.exe");
                if (File.Exists(c2)) return c2;
            }
            return null;
        }

        public static bool IsBattleNetRunning()
        {
            return Process.GetProcessesByName("Battle.net").Length > 0;
        }

        public static bool IsBattleNetReady()
        {
            Process[] procs = Process.GetProcessesByName("Battle.net");
            if (procs.Length == 0) return false;
            // 战网就绪时通常已有主窗口或多进程渲染实例
            for (int i = 0; i < procs.Length; i++)
            {
                try
                {
                    if (procs[i].MainWindowHandle != IntPtr.Zero)
                        return true;
                }
                catch { }
            }
            return procs.Length >= 3;
        }

        public static bool LaunchBattleNet()
        {
            string bnet = FindBattleNetLauncher();
            if (string.IsNullOrEmpty(bnet)) return false;
            Process.Start(new ProcessStartInfo
            {
                FileName = bnet,
                UseShellExecute = true
            });
            return true;
        }

        // ------------------------------------------------------------------
        // 一键切语并通过战网会话启动游戏
        // ------------------------------------------------------------------
        public static void SwitchAndLaunch(
            WowClientInfo client,
            string textLocale,
            string audioLocale,
            bool ensureVoice,
            bool skipStop,
            bool autoStartBattleNet,
            Action<string> reportProgress)
        {
            if (client == null) throw new ArgumentNullException("client");
            if (!File.Exists(client.ExePath))
                throw new FileNotFoundException("找不到游戏主程序：" + client.ExePath);

            if (!skipStop)
                StopClientProcess(client.ExePath, reportProgress);

            if (reportProgress != null)
                reportProgress(string.Format("正在写入语言总开关与 Config.wtf ({0} / {1})...", textLocale, audioLocale));

            SetRegistryLocale(textLocale, audioLocale);
            UpdateConfigWtf(client.ConfigWtfPath, textLocale, audioLocale, ensureVoice);

            if (autoStartBattleNet && !IsBattleNetRunning())
            {
                if (LaunchBattleNet())
                {
                    if (reportProgress != null)
                        reportProgress("战网未运行，正在启动国服战网并等待就绪...");
                    DateTime waitEnd = DateTime.UtcNow.AddSeconds(10);
                    while (DateTime.UtcNow < waitEnd)
                    {
                        Thread.Sleep(500);
                    }
                }
            }

            if (reportProgress != null)
                reportProgress(string.Format("正在启动 {0}（{1}）...", client.ShortName, GetComboLabel(textLocale, audioLocale)));

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = client.ExePath;
            psi.Arguments = "-launcherlogin -uid " + client.ProductUid;
            psi.WorkingDirectory = client.FlavorDir;
            psi.UseShellExecute = true;
            Process.Start(psi);

            client.ConfigTextLocale = textLocale;
            client.ConfigAudioLocale = audioLocale;
            if (ensureVoice) client.DialogSoundEnabled = true;
        }

        // ------------------------------------------------------------------
        // 零依赖创建桌面快捷方式（支持独立界面语言与语音语言）
        // ------------------------------------------------------------------
        public static string CreateDesktopShortcut(WowClientInfo client, string textLocale, string audioLocale, bool ensureVoice)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string combo = GetComboLabel(textLocale, audioLocale);
            string linkName = client.ShortName + " - " + combo + ".lnk";
            string linkPath = Path.Combine(desktop, linkName);

            string selfExe = Assembly.GetExecutingAssembly().Location;
            string args = string.Format("--uid {0} --text {1} --audio {2}{3} --root \"{4}\"",
                client.ProductUid,
                textLocale,
                audioLocale,
                ensureVoice ? " --voice" : " --novoice",
                client.RootDir);

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                throw new InvalidOperationException("系统缺少 WScript.Shell 组件，无法创建快捷方式。");

            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                null,
                shell,
                new object[] { linkPath });

            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { selfExe });
            scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { args });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(selfExe) });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { string.Format("{0}（{1}：{2}/{3}）一键启动", client.DisplayName, combo, textLocale, audioLocale) });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { selfExe + ",0" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);

            return linkPath;
        }
    }
}
