using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Date.Services;

/// <summary>
/// 时区解析与本地时间换算服务。
/// 所有换算均经 UTC 中转（<see cref="TimeZoneInfo.ConvertTimeFromUtc"/>），自动遵循目标时区的夏令时规则。
/// 配置项 TimeZoneId 为空字符串表示跟随 Windows 系统时区，否则为 Windows 时区 ID（如 "Tokyo Standard Time"）。
/// </summary>
public static class TimeZoneService
{
    public sealed class TimeZoneEntry
    {
        public string Id { get; }
        /// <summary>主标题（中文习惯称呼或系统显示名，已去除 UTC 前缀）</summary>
        public string Primary { get; }
        /// <summary>副标题（Windows 时区 ID）</summary>
        public string Secondary { get; }
        /// <summary>当前时刻的 UTC 偏移，如 "UTC+09:00"</summary>
        public string Offset { get; }
        /// <summary>预拼接的检索串（中文名 / ID / UTC 偏移 / 东八区等别名）</summary>
        public string SearchText { get; }

        public TimeZoneEntry(string id, string primary, string secondary)
        {
            Id = id;
            Primary = primary;
            Secondary = secondary;
            Offset = FormatOffset(Find(id), DateTime.UtcNow);
            SearchText = BuildSearchText(primary, id, Offset);
        }
    }

    // 右键菜单「时区」子菜单的常用快捷项：Windows 时区 ID + 中文习惯称呼
    private static readonly (string Id, string Label)[] Curated =
    {
        ("China Standard Time", "北京 / 上海"),
        ("Tokyo Standard Time", "东京"),
        ("Korea Standard Time", "首尔"),
        ("Singapore Standard Time", "新加坡"),
        ("India Standard Time", "新德里"),
        ("Arabian Standard Time", "迪拜"),
        ("Russian Standard Time", "莫斯科"),
        ("GMT Standard Time", "伦敦"),
        ("W. Europe Standard Time", "巴黎 / 柏林"),
        ("Eastern Standard Time", "纽约"),
        ("Pacific Standard Time", "洛杉矶"),
        ("AUS Eastern Standard Time", "悉尼"),
        ("UTC", "协调世界时"),
    };

    private static readonly object CacheLock = new();
    private static readonly Dictionary<string, TimeZoneInfo?> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Lazy<List<TimeZoneEntry>> AllEntries = new(BuildAllEntries);

    /// <summary>解析时区 ID；空或无效时回退到系统本地时区。</summary>
    public static TimeZoneInfo Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return TimeZoneInfo.Local;
        return Lookup(id) ?? TimeZoneInfo.Local;
    }

    /// <summary>该 ID 是否为当前系统上真实存在的时区（结果含失败缓存，避免每秒重复查询注册表）。</summary>
    public static bool IsValidId(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return false;
        return Lookup(id) != null;
    }

    private static TimeZoneInfo? Lookup(string id)
    {
        lock (CacheLock)
        {
            if (Cache.TryGetValue(id, out var cached)) return cached;
        }

        TimeZoneInfo? resolved;
        try
        {
            resolved = TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch
        {
            resolved = null;
        }

        lock (CacheLock) { Cache[id] = resolved; }
        return resolved;
    }

    /// <summary>是否跟随系统时区（空配置或无效配置均视为跟随）。</summary>
    public static bool IsFollowingSystem(string? id) => !IsValidId(id);

    /// <summary>目标时区的当前时刻（含夏令时）。跟随系统时直接取 Windows 本地时间，避免缓存时区在运行中修改系统时区后失真。</summary>
    public static DateTime Now(string? id) =>
        IsFollowingSystem(id) ? DateTime.Now : TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Find(id));

    /// <summary>目标时区的当前日期。</summary>
    public static DateTime Today(string? id) => Now(id).Date;

    /// <summary>格式化为 "UTC+08:00" / "UTC-05:00" / "UTC+05:30"。</summary>
    public static string FormatOffset(TimeZoneInfo tz, DateTime moment) => FormatOffset(tz.GetUtcOffset(moment));

    private static string FormatOffset(TimeSpan offset)
    {
        var abs = offset.Duration();
        string sign = offset < TimeSpan.Zero ? "-" : "+";
        return $"UTC{sign}{abs.Hours:00}:{abs.Minutes:00}";
    }

    /// <summary>当前偏移量文本；跟随系统时取操作系统实时偏移（DateTimeOffset.Now）。</summary>
    public static string OffsetText(string? id) =>
        IsFollowingSystem(id) ? FormatOffset(DateTimeOffset.Now.Offset) : FormatOffset(Find(id).GetUtcOffset(DateTime.UtcNow));

    /// <summary>时区展示名：优先常用中文称呼，其次系统显示名（去掉 "(UTC+08:00) " 前缀）。</summary>
    public static string DisplayNameOf(string? id, bool followingSystem = false)
    {
        if (followingSystem || IsFollowingSystem(id)) return $"跟随系统（{TimeZoneInfo.Local.Id}）";

        foreach (var (curatedId, label) in Curated)
        {
            if (string.Equals(curatedId, id, StringComparison.OrdinalIgnoreCase)) return label;
        }

        return CleanDisplayName(Find(id).DisplayName);
    }

    /// <summary>常用时区快捷项（按 Curated 顺序）。</summary>
    public static IReadOnlyList<TimeZoneEntry> GetCurated()
    {
        var list = new List<TimeZoneEntry>(Curated.Length);
        foreach (var (id, label) in Curated)
        {
            if (!IsValidId(id)) continue;
            list.Add(new TimeZoneEntry(id, label, id));
        }
        return list;
    }

    /// <summary>系统全部时区，按当前 UTC 偏移排序后按时区名排列。</summary>
    public static IReadOnlyList<TimeZoneEntry> GetAll() => AllEntries.Value;

    private static List<TimeZoneEntry> BuildAllEntries()
    {
        var curatedLabels = Curated.ToDictionary(x => x.Id, x => x.Label, StringComparer.OrdinalIgnoreCase);
        var list = new List<(TimeSpan Offset, TimeZoneEntry Entry)>();

        foreach (var tz in TimeZoneInfo.GetSystemTimeZones())
        {
            string primary = curatedLabels.TryGetValue(tz.Id, out var label) ? label : CleanDisplayName(tz.DisplayName);
            list.Add((tz.BaseUtcOffset, new TimeZoneEntry(tz.Id, primary, tz.Id)));
        }

        return list
            .OrderBy(x => x.Offset)
            .ThenBy(x => x.Entry.Primary, StringComparer.CurrentCulture)
            .Select(x => x.Entry)
            .ToList();
    }

    private static string CleanDisplayName(string displayName)
    {
        // "(UTC+08:00) 北京，重庆，香港特别行政区，乌鲁木齐" → "北京，重庆，香港特别行政区，乌鲁木齐"
        if (displayName.StartsWith('('))
        {
            int close = displayName.IndexOf(')');
            if (close > 0 && close + 1 < displayName.Length)
            {
                return displayName[(close + 1)..].Trim();
            }
        }
        return displayName.Trim();
    }

    private static string BuildSearchText(string primary, string id, string offset)
    {
        var sb = new StringBuilder(96);
        sb.Append(primary).Append(' ').Append(id).Append(' ').Append(offset);

        string numeric = offset.StartsWith("UTC", StringComparison.Ordinal) ? offset[3..] : offset;
        sb.Append(' ').Append(numeric);

        // 支持 "utc+8"、"gmt-5"、"东八区" 等口语化检索
        string sign = numeric.StartsWith('-') ? "-" : "+";
        var parts = numeric.TrimStart('+', '-').Split(':');
        if (parts.Length == 2 && int.TryParse(parts[0], out int hours) && int.TryParse(parts[1], out int minutes))
        {
            string compact = minutes == 0 ? $"{sign}{hours}" : $"{sign}{hours}:{minutes:00}";
            sb.Append(' ').Append(compact);
            sb.Append(" utc").Append(compact);
            sb.Append(" gmt").Append(compact);
            sb.Append(' ').Append(hours.ToString("00")).Append(':').Append(minutes.ToString("00"));

            if (minutes == 0 && hours is > 0 and <= 12)
            {
                sb.Append(' ').Append(sign == "-" ? "西" : "东").Append(ChineseHour(hours)).Append('区');
            }
        }

        return sb.ToString();
    }

    private static string ChineseHour(int hours) => hours switch
    {
        1 => "一", 2 => "二", 3 => "三", 4 => "四", 5 => "五", 6 => "六",
        7 => "七", 8 => "八", 9 => "九", 10 => "十", 11 => "十一", 12 => "十二",
        _ => hours.ToString()
    };

    /// <summary>检索：中文名、英文 ID、UTC 偏移与常用别名，全部不区分大小写。</summary>
    public static bool Matches(TimeZoneEntry entry, string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        return entry.SearchText.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
