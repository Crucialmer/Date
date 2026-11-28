using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Date.Services;
using MediaBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;
using MediaFontFamily = System.Windows.Media.FontFamily;
using MediaPoint = System.Windows.Point;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace Date;

/// <summary>
/// macOS 26 液态玻璃时区选择卡片。
/// 列表由代码一次性构建并复用，搜索仅切换可见性，切换时区立即回写配置并刷新胶囊。
/// </summary>
public partial class TimeZoneWindow : Window
{
    private sealed class RowView
    {
        public required Border Root { get; init; }
        public required TextBlock Check { get; init; }
        public required TextBlock Name { get; init; }
        public required TextBlock Sub { get; init; }
        public required TextBlock Clock { get; init; }
        public required TextBlock Offset { get; init; }
        public required string Id { get; init; }
        public required string SearchText { get; init; }
    }

    private const double RowHeight = 46.0;

    private static readonly SolidColorBrush TransparentBrush;
    private static readonly SolidColorBrush DarkFg;
    private static readonly SolidColorBrush DarkSecondary;
    private static readonly SolidColorBrush DarkMuted;
    private static readonly SolidColorBrush DarkAccent;
    private static readonly SolidColorBrush DarkHover;
    private static readonly SolidColorBrush DarkSelectedBg;
    private static readonly SolidColorBrush DarkSelectedBorder;
    private static readonly SolidColorBrush LightFg;
    private static readonly SolidColorBrush LightSecondary;
    private static readonly SolidColorBrush LightMuted;
    private static readonly SolidColorBrush LightAccent;
    private static readonly SolidColorBrush LightHover;
    private static readonly SolidColorBrush LightSelectedBg;
    private static readonly SolidColorBrush LightSelectedBorder;

    private static readonly LinearGradientBrush DarkCardBg;
    private static readonly LinearGradientBrush DarkCardBorder;
    private static readonly LinearGradientBrush DarkCardInnerRim;
    private static readonly LinearGradientBrush DarkCardSheen;
    private static readonly LinearGradientBrush LightCardBg;
    private static readonly LinearGradientBrush LightCardBorder;
    private static readonly LinearGradientBrush LightCardInnerRim;
    private static readonly LinearGradientBrush LightCardSheen;

    static TimeZoneWindow()
    {
        TransparentBrush = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x00, 0, 0, 0)));

        DarkCardBg = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0xF2, 0x26, 0x27, 0x30), 0.0),
            (MediaColor.FromArgb(0xF6, 0x1A, 0x1B, 0x22), 1.0));
        DarkCardBorder = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0x52, 0xFF, 0xFF, 0xFF), 0.0),
            (MediaColor.FromArgb(0x22, 0xFF, 0xFF, 0xFF), 0.5),
            (MediaColor.FromArgb(0x34, 0xFF, 0xFF, 0xFF), 1.0));
        DarkCardInnerRim = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0x22, 0xFF, 0xFF, 0xFF), 0.0),
            (MediaColor.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.5),
            (MediaColor.FromArgb(0x0E, 0xFF, 0xFF, 0xFF), 1.0));
        DarkCardSheen = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0x14, 0xFF, 0xFF, 0xFF), 0.0),
            (MediaColor.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0));

        LightCardBg = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0xF9, 0xFD, 0xFD, 0xFF), 0.0),
            (MediaColor.FromArgb(0xF4, 0xF2, 0xF4, 0xF9), 1.0));
        LightCardBorder = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0x22, 0x00, 0x00, 0x00), 0.0),
            (MediaColor.FromArgb(0x28, 0x00, 0x00, 0x00), 0.5),
            (MediaColor.FromArgb(0x36, 0x00, 0x00, 0x00), 1.0));
        LightCardInnerRim = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0xF2, 0xFF, 0xFF, 0xFF), 0.0),
            (MediaColor.FromArgb(0x5A, 0xFF, 0xFF, 0xFF), 0.5),
            (MediaColor.FromArgb(0x90, 0xFF, 0xFF, 0xFF), 1.0));
        LightCardSheen = FreezeGradient(
            new MediaPoint(0, 0), new MediaPoint(0, 1),
            (MediaColor.FromArgb(0x70, 0xFF, 0xFF, 0xFF), 0.0),
            (MediaColor.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0));

        DarkFg = Freeze(new SolidColorBrush(MediaColor.FromRgb(0xFF, 0xFF, 0xFF)));
        DarkSecondary = Freeze(new SolidColorBrush(MediaColor.FromArgb(0xC8, 0xF0, 0xF0, 0xF6)));
        DarkMuted = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x99, 0xEB, 0xEB, 0xF5)));
        DarkAccent = Freeze(new SolidColorBrush(MediaColor.FromRgb(0x0A, 0x84, 0xFF)));
        DarkHover = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x1C, 0xFF, 0xFF, 0xFF)));
        DarkSelectedBg = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x26, 0x0A, 0x84, 0xFF)));
        DarkSelectedBorder = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x99, 0x0A, 0x84, 0xFF)));

        LightFg = Freeze(new SolidColorBrush(MediaColor.FromRgb(0x11, 0x11, 0x15)));
        LightSecondary = Freeze(new SolidColorBrush(MediaColor.FromArgb(0xC8, 0x2C, 0x2C, 0x32)));
        LightMuted = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x99, 0x3C, 0x3C, 0x43)));
        LightAccent = Freeze(new SolidColorBrush(MediaColor.FromRgb(0x00, 0x7A, 0xFF)));
        LightHover = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x0E, 0x00, 0x00, 0x00)));
        LightSelectedBg = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x14, 0x00, 0x7A, 0xFF)));
        LightSelectedBorder = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x8C, 0x00, 0x7A, 0xFF)));
    }

    private static SolidColorBrush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush FreezeGradient(
        MediaPoint start,
        MediaPoint end,
        params (MediaColor Color, double Offset)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new GradientStop(color, offset));
        }
        brush.Freeze();
        return brush;
    }

    private readonly Window _anchorWindow;
    private readonly FrameworkElement _anchorPill;
    private readonly Action<string> _onSelected;
    private readonly List<RowView> _rows = new();
    private readonly DispatcherTimer _clockTimer;
    private readonly long _openedTick;

    private bool _isDarkMode;
    private bool _isClosing;
    private string _currentId;
    private string _lastClockMinute = string.Empty;

    public TimeZoneWindow(Window anchorWindow, FrameworkElement anchorPill, bool isDarkMode, string? currentTimeZoneId, Action<string> onSelected)
    {
        _anchorWindow = anchorWindow;
        _anchorPill = anchorPill;
        _isDarkMode = isDarkMode;
        _currentId = TimeZoneService.IsValidId(currentTimeZoneId) ? currentTimeZoneId! : string.Empty;
        _onSelected = onSelected;
        _openedTick = Environment.TickCount64;

        InitializeComponent();
        BuildRows();
        ApplyTheme(isDarkMode);
        UpdateFooter();

        _clockTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => TickClock();
        _clockTimer.Start();

        TxtSearch.TextChanged += (_, _) =>
        {
            TxtSearchPlaceholder.Visibility = string.IsNullOrEmpty(TxtSearch.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
            ApplyFilter(TxtSearch.Text);
        };

        Loaded += TimeZoneWindow_Loaded;
        Deactivated += TimeZoneWindow_Deactivated;
        PreviewKeyDown += TimeZoneWindow_PreviewKeyDown;
        Closed += (_, _) => _clockTimer.Stop();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // 标记为 WS_EX_TOOLWINDOW，绝不进入 Alt+Tab 窗口切换列表
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            int exStyle = TaskbarLocator.GetWindowLong(hwnd, TaskbarLocator.GWL_EXSTYLE);
            TaskbarLocator.SetWindowLong(hwnd, TaskbarLocator.GWL_EXSTYLE, exStyle | TaskbarLocator.WS_EX_TOOLWINDOW);
        }
    }

    private void TimeZoneWindow_Loaded(object sender, RoutedEventArgs e)
    {
        UpdateLayout();
        TaskbarLocator.PositionPopupAbovePill(this, CardContainer, _anchorWindow, _anchorPill, gapDip: 10.0);
        Activate();
        TxtSearch.Focus();

        // 当前生效时区滚动到可视区中部
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            var selected = _rows.Find(r => IsSelected(r.Id));
            selected?.Root.BringIntoView();
        });

        // macOS 26 柔和上浮淡入动效
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
        CardTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10.0, 0.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
    }

    private void TimeZoneWindow_Deactivated(object? sender, EventArgs e)
    {
        // 展开瞬间可能因右键菜单释放捕获而失焦，短暂静默避免“闪现即关闭”
        if (Environment.TickCount64 - _openedTick < 260) return;
        CloseSafely();
    }

    private void TimeZoneWindow_PreviewKeyDown(object sender, WpfKeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CloseSafely();
            return;
        }

        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            var first = _rows.Find(r => r.Root.Visibility == Visibility.Visible);
            if (first != null) Select(first.Id);
        }
    }

    public void CloseSafely()
    {
        if (_isClosing) return;
        _isClosing = true;
        try { Close(); } catch { }
    }

    private bool IsSelected(string id) =>
        string.Equals(id, _currentId, StringComparison.OrdinalIgnoreCase);

    private void BuildRows()
    {
        // 首行：跟随 Windows 系统时区
        string localOffset = TimeZoneService.OffsetText(null);
        AddRow(
            id: string.Empty,
            name: "跟随 Windows 系统时区",
            sub: $"{TimeZoneInfo.Local.Id} · 本地时间",
            searchText: $"跟随系统 system local 本地 默认 {TimeZoneInfo.Local.Id} {localOffset}");

        foreach (var entry in TimeZoneService.GetAll())
        {
            AddRow(entry.Id, entry.Primary, entry.Secondary, entry.SearchText);
        }
    }

    private void AddRow(string id, string name, string sub, string searchText)
    {
        var check = new TextBlock
        {
            Text = "✓",
            FontFamily = new MediaFontFamily("Segoe UI Variable Text, -apple-system, PingFang SC, Microsoft YaHei UI"),
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Visibility = Visibility.Collapsed
        };

        var nameText = new TextBlock
        {
            Text = name,
            FontFamily = new MediaFontFamily("Segoe UI Variable Text, -apple-system, PingFang SC, Microsoft YaHei UI"),
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var subText = new TextBlock
        {
            Text = sub,
            FontFamily = new MediaFontFamily("Segoe UI Variable Text, -apple-system, PingFang SC, Microsoft YaHei UI"),
            FontSize = 10,
            Margin = new Thickness(0, 1.5, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var clockText = new TextBlock
        {
            FontFamily = new MediaFontFamily("Segoe UI Variable Display, -apple-system, PingFang SC, Microsoft YaHei UI"),
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            TextAlignment = TextAlignment.Right
        };
        Typography.SetNumeralAlignment(clockText, FontNumeralAlignment.Tabular);

        var offsetText = new TextBlock
        {
            FontFamily = new MediaFontFamily("Segoe UI Variable Text, -apple-system, PingFang SC, Microsoft YaHei UI"),
            FontSize = 10,
            Margin = new Thickness(0, 1.5, 0, 0),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            TextAlignment = TextAlignment.Right
        };

        var left = new StackPanel { VerticalAlignment = System.Windows.VerticalAlignment.Center };
        left.Children.Add(nameText);
        left.Children.Add(subText);

        var right = new StackPanel
        {
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
            MinWidth = 58
        };
        right.Children.Add(clockText);
        right.Children.Add(offsetText);

        var grid = new Grid { Margin = new Thickness(0, 0, 8, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(check, 0);
        Grid.SetColumn(left, 1);
        Grid.SetColumn(right, 2);
        grid.Children.Add(check);
        grid.Children.Add(left);
        grid.Children.Add(right);

        var border = new Border
        {
            Height = RowHeight,
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 0, 8, 0),
            BorderThickness = new Thickness(1),
            BorderBrush = TransparentBrush,
            Background = TransparentBrush,
            Cursor = System.Windows.Input.Cursors.Hand,
            Child = grid
        };

        var row = new RowView
        {
            Root = border,
            Check = check,
            Name = nameText,
            Sub = subText,
            Clock = clockText,
            Offset = offsetText,
            Id = id,
            SearchText = searchText
        };

        border.MouseEnter += (_, _) =>
        {
            if (IsSelected(row.Id)) return;
            border.Background = _isDarkMode ? DarkHover : LightHover;
        };
        border.MouseLeave += (_, _) =>
        {
            if (IsSelected(row.Id)) return;
            border.Background = TransparentBrush;
        };
        border.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Select(row.Id);
        };

        _rows.Add(row);
        RowsPanel.Children.Add(border);
        RefreshRow(row, updateClock: true);
    }

    private void ApplyFilter(string? query)
    {
        int visible = 0;
        foreach (var row in _rows)
        {
            bool match = string.IsNullOrWhiteSpace(query)
                || row.SearchText.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);

            row.Root.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
            if (match) visible++;
        }

        TxtEmpty.Visibility = visible == 0 ? Visibility.Visible : Visibility.Collapsed;
        ScrollArea.ScrollToVerticalOffset(0);
    }

    private void ApplyTheme(bool isDarkMode)
    {
        _isDarkMode = isDarkMode;
        var resources = CardContainer.Resources;

        if (_isDarkMode)
        {
            CardContainer.Background = DarkCardBg;
            CardContainer.BorderBrush = DarkCardBorder;
            CardInnerRim.BorderBrush = DarkCardInnerRim;
            CardSheen.Background = DarkCardSheen;
            CardShadow.Color = MediaColor.FromRgb(0x00, 0x00, 0x00);
            CardShadow.Opacity = 0.46;

            resources["TzFgBrush"] = DarkFg;
            resources["TzSecondaryFgBrush"] = DarkSecondary;
            resources["TzMutedFgBrush"] = DarkMuted;
            resources["TzAccentBrush"] = DarkAccent;
            resources["TzHoverBrush"] = DarkHover;
            resources["TzSelectedBgBrush"] = DarkSelectedBg;
            resources["TzSelectedBorderBrush"] = DarkSelectedBorder;
            resources["TzPressedBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x2C, 0xFF, 0xFF, 0xFF)));
            resources["TzSeparatorBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x1A, 0xFF, 0xFF, 0xFF)));
            resources["TzFieldBgBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x1C, 0xFF, 0xFF, 0xFF)));
            resources["TzFieldBorderBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x2A, 0xFF, 0xFF, 0xFF)));
            resources["TzFooterBgBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x14, 0xFF, 0xFF, 0xFF)));
            resources["TzFooterBorderBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x1E, 0xFF, 0xFF, 0xFF)));
            resources["TzScrollThumbBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x40, 0xFF, 0xFF, 0xFF)));
        }
        else
        {
            CardContainer.Background = LightCardBg;
            CardContainer.BorderBrush = LightCardBorder;
            CardInnerRim.BorderBrush = LightCardInnerRim;
            CardSheen.Background = LightCardSheen;
            CardShadow.Color = MediaColor.FromRgb(0x38, 0x42, 0x56);
            CardShadow.Opacity = 0.19;

            resources["TzFgBrush"] = LightFg;
            resources["TzSecondaryFgBrush"] = LightSecondary;
            resources["TzMutedFgBrush"] = LightMuted;
            resources["TzAccentBrush"] = LightAccent;
            resources["TzHoverBrush"] = LightHover;
            resources["TzSelectedBgBrush"] = LightSelectedBg;
            resources["TzSelectedBorderBrush"] = LightSelectedBorder;
            resources["TzPressedBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x18, 0x00, 0x00, 0x00)));
            resources["TzSeparatorBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x14, 0x00, 0x00, 0x00)));
            resources["TzFieldBgBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x0A, 0x00, 0x00, 0x00)));
            resources["TzFieldBorderBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x1C, 0x00, 0x00, 0x00)));
            resources["TzFooterBgBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x0A, 0x00, 0x00, 0x00)));
            resources["TzFooterBorderBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x14, 0x00, 0x00, 0x00)));
            resources["TzScrollThumbBrush"] = Freeze(new SolidColorBrush(MediaColor.FromArgb(0x33, 0x00, 0x00, 0x00)));
        }
    }

    private void RefreshRow(RowView row, bool updateClock)
    {
        bool selected = IsSelected(row.Id);
        MediaBrush fg = _isDarkMode ? DarkFg : LightFg;
        MediaBrush secondary = _isDarkMode ? DarkSecondary : LightSecondary;
        MediaBrush muted = _isDarkMode ? DarkMuted : LightMuted;
        MediaBrush accent = _isDarkMode ? DarkAccent : LightAccent;

        row.Root.Background = selected
            ? (_isDarkMode ? DarkSelectedBg : LightSelectedBg)
            : TransparentBrush;
        row.Root.BorderBrush = selected
            ? (_isDarkMode ? DarkSelectedBorder : LightSelectedBorder)
            : TransparentBrush;

        row.Check.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
        row.Check.Foreground = accent;
        row.Name.Foreground = selected ? accent : fg;
        row.Sub.Foreground = selected ? secondary : muted;
        row.Clock.Foreground = selected ? accent : fg;
        row.Offset.Foreground = selected ? secondary : muted;

        DateTime now = TimeZoneService.Now(row.Id);
        if (updateClock)
        {
            row.Clock.Text = now.ToString("HH:mm");
            row.Offset.Text = TimeZoneService.OffsetText(row.Id);
        }
    }

    private void TickClock()
    {
        if (_isClosing) return;

        // 分钟变化时才刷新每行本地时间，避免每秒全表重绘
        string minuteKey = DateTime.UtcNow.ToString("yyyyMMddHHmm");
        if (minuteKey != _lastClockMinute)
        {
            _lastClockMinute = minuteKey;
            foreach (var row in _rows)
            {
                if (row.Root.Visibility == Visibility.Visible)
                {
                    RefreshRow(row, updateClock: true);
                }
            }
        }

        UpdateFooter();
    }

    private void UpdateFooter()
    {
        bool following = TimeZoneService.IsFollowingSystem(_currentId);
        string name = TimeZoneService.DisplayNameOf(_currentId, following);

        TxtCurrentName.Text = following
            ? $"跟随系统（{TimeZoneInfo.Local.Id}）"
            : $"{name}（{_currentId}）";

        DateTime now = TimeZoneService.Now(_currentId);
        TxtCurrentClock.Text = $"现在 {now:yyyy-MM-dd HH:mm:ss} · {TimeZoneService.OffsetText(_currentId)}";
    }

    private void Select(string id)
    {
        if (_isClosing) return;
        _currentId = id;
        _onSelected(id);
        CloseSafely();
    }
}
