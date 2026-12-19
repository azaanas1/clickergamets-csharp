using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace ClickerGameTSLinux;

public partial class MainWindow : Window
{
    private const int PrestigeAt = 5000;
    private const int ComboWindowMs = 1500;
    private const double CritChance = .15;
    private const double CritMultiplier = 5;
    private const string SaveFormat = "ClickerGameTS-save";
    private readonly string _savePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CGTGames", "ClickerGameTS", "save-v2.3.json");
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly Random _random = new();
    private readonly Dictionary<string, (string Name, string Icon, string Description, double Base, double Growth)> _upgrades = new()
    {
        ["click"] = ("Super Click", "💪", "Increase the strength of every manual click.", 25, 1.55),
        ["auto"] = ("Auto Clicker", "🤖", "Generate clicks automatically every second.", 100, 1.65),
        ["chip"] = ("Quantum Chip", "⚛️", "Amplify your passive click production.", 500, 1.8)
    };
    private readonly (string Id, string Icon, string Name, string Description)[] _discoveries =
    [
        ("coral", "🪸", "Coral Garden", "A glowing reef hidden beneath the waves."),
        ("shell", "🐚", "Ancient Shell", "A shell with strange markings."),
        ("fish", "🐠", "Bluefin School", "A school of rare blue fish."),
        ("pearl", "🫧", "Pearl Cluster", "A beautiful cluster of pearls."),
        ("wreck", "⚓", "Lost Shipwreck", "A forgotten ship resting on the seabed."),
        ("crystal", "💎", "Abyssal Crystal", "A rare crystal from the deep."),
        ("whale", "🐋", "Whale Song", "A giant visitor from the deep ocean."),
        ("trench", "🌌", "The Deep Trench", "The deepest discovery in your logbook.")
    ];
    private readonly (string Id, string Name, string Description)[] _milestones =
    [
        ("first-click", "First Contact", "Make your first click."),
        ("hundred", "Getting Started", "Earn 100 lifetime clicks."),
        ("thousand", "Click Apprentice", "Earn 1,000 lifetime clicks."),
        ("five-k", "Quantum Ready", "Reach 5,000 clicks in one run."),
        ("ten-k", "Circuit Builder", "Earn 10,000 lifetime clicks."),
        ("hundred-k", "Clicking Machine", "Earn 100,000 lifetime clicks."),
        ("first-watts", "Current Flow", "Earn your first 100 Wattages."),
        ("charger", "Plugged In", "Purchase your first Power Charger."),
        ("battery", "Fully Charged", "Purchase your first Power Battery."),
        ("first-dive", "Into the Deep", "Complete your first submarine dive."),
        ("five-discoveries", "Oceanographer", "Find five sea discoveries."),
        ("prestige", "Beyond the Ordinary", "Prestige for the first time.")
    ];

    private GameState _state = new();
    private string _page = "dashboard";
    private DateTime _lastClick = DateTime.MinValue;
    private DateTime _lastTick = DateTime.UtcNow;
    private DateTime _lastSave = DateTime.MinValue;
    private StackPanel _pageHost = null!;
    private StackPanel _navPanel = null!;
    private TextBlock _saveStatus = null!;
    private TextBlock _toast = null!;
    private Grid _modalHost = null!;

    private IBrush Bg => BrushOf(_state.Theme == "dark" ? "#080D19" : "#F2F6FB");
    private IBrush Panel => BrushOf(_state.Theme == "dark" ? "#101A2B" : "#FFFFFF");
    private IBrush Panel2 => BrushOf(_state.Theme == "dark" ? "#142238" : "#F6F9FD");
    private IBrush ForegroundBrush => BrushOf(_state.Theme == "dark" ? "#EAF2FF" : "#17243A");
    private IBrush Muted => BrushOf(_state.Theme == "dark" ? "#91A2BD" : "#64748B");
    private IBrush Line => BrushOf(_state.Theme == "dark" ? "#25364E" : "#DCE5EF");
    private IBrush Cyan => BrushOf(_state.Theme == "dark" ? "#38BDF8" : "#0284C7");

    public MainWindow()
    {
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        InitializeComponent();
        Opened += (_, _) => FitAndCenterOnWorkArea();
        LoadGame();
        BuildShell();
        RenderPage();
        _tick.Tick += (_, _) => TickGame();
        _tick.Start();
        Closed += (_, _) => SaveGame();
    }

    private void FitAndCenterOnWorkArea()
    {
        var screen = Screens.Primary;
        if (screen is null) return;
        var scale = screen.Scaling > 0 ? screen.Scaling : 1.0;
        var workW = screen.WorkingArea.Width / scale;
        var workH = screen.WorkingArea.Height / scale;
        if (workW <= 0 || workH <= 0) return;

        const double margin = 24;
        var availW = Math.Max(320, workW - margin * 2);
        var availH = Math.Max(240, workH - margin * 2);

        MinWidth = Math.Min(980, availW);
        MinHeight = Math.Min(680, availH);
        Width = Math.Min(1440, availW);
        Height = Math.Min(920, availH);

        var x = screen.WorkingArea.X + (int)((workW - Width) * scale / 2);
        var y = screen.WorkingArea.Y + (int)((workH - Height) * scale / 2);
        Position = new PixelPoint(x, y);
    }

    private static SolidColorBrush BrushOf(string hex) => new(Color.Parse(hex));
    private static string Fmt(double value)
    {
        if (!double.IsFinite(value)) return "0";
        if (Math.Abs(value) < 1000) return (Math.Floor(value * 10) / 10).ToString("N1").TrimEnd('0').TrimEnd('.');
        string[] units = ["K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp"];
        var n = value; var i = -1;
        while (n >= 1000 && i < units.Length - 1) { n /= 1000; i++; }
        return n.ToString(n >= 100 ? "0" : n >= 10 ? "0.0" : "0.00") + units[Math.Max(0, i)];
    }
    private double ChargerMultiplier => Math.Pow(2, _state.ChargerLevel);
    private double WattagePerClick => Math.Pow(2, _state.BatteryLevel);
    private double EffectiveClickPower => _state.ClickPower * ChargerMultiplier * _state.PrestigeMult;
    private double PassiveRate => _state.AutoClickers * ChargerMultiplier * (1 + _state.QuantumChips * .5) * _state.PrestigeMult;
    private double UpgradeCost(string key) => Math.Ceiling(_state.UpgradeCosts.GetValueOrDefault(key, _upgrades[key].Base));

    private void BuildShell()
    {
        Root.Children.Clear();
        Root.Background = Bg;
        var shell = new Grid();
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(248) });
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Root.Children.Add(shell);

        var side = new Border { Background = Panel, BorderBrush = Line, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(18) };
        Grid.SetColumn(side, 0); shell.Children.Add(side);
        var sideStack = new DockPanel(); side.Child = sideStack;
        var brand = new StackPanel { Margin = new Thickness(0, 4, 0, 22) };
        brand.Children.Add(Txt("🐬  ClickerGameTS", 22, true, Cyan));
        brand.Children.Add(Txt("       TSUNAMI ENGINE", 10, true, Muted));
        brand.Children.Add(Txt("v2.3 · CODENAME CIRCUIT", 10, true, ForegroundBrush, 0, 16));
        brand.Children.Add(Txt("BUILD 2320 · LINUX", 10, true, Cyan));
        DockPanel.SetDock(brand, Dock.Top); sideStack.Children.Add(brand);

        var bottom = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 18, 0, 0) };
        bottom.Children.Add(Txt("●  LOCAL GAME SESSION", 10, true, BrushOf("#4ADE80")));
        bottom.Children.Add(Txt("It's not a bug — it's a feature.", 10, false, Muted, 0, 8));
        DockPanel.SetDock(bottom, Dock.Bottom); sideStack.Children.Add(bottom);

        var nav = new StackPanel(); _navPanel = nav;
        string[] pages = ["dashboard", "electrical", "sea", "upgrades", "milestones", "analytics", "settings", "changelog"];
        string[] labels = ["⌂  Dashboard", "⚡  Electrical Shop  NEW", "🌊  Sea Exploration", "↗  Upgrades", "🏆  Milestones", "▥  Analytics", "⚙  Settings", "▤  Changelog"];
        for (int i = 0; i < pages.Length; i++)
        {
            var key = pages[i];
            var b = new Button { Content = labels[i], Tag = key, Height = 42, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 3, 0, 3), HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(12, 0, 8, 0), FontSize = 13, FontWeight = FontWeight.SemiBold, BorderThickness = new Thickness(0), Cursor = new Cursor(StandardCursorType.Hand) };
            b.Click += (sender, _) => { _page = (string)((Button)sender!).Tag!; RenderPage(); };
            nav.Children.Add(b);
        }
        var beta = new Button { Content = "🧪  Beta Program  PORTAL", Height = 42, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 3, 0, 3), HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(12, 0, 8, 0), FontSize = 12, BorderThickness = new Thickness(0), Background = Panel2, Foreground = Muted, Cursor = new Cursor(StandardCursorType.Hand) };
        beta.Click += (_, _) => OpenBetaPortal(); nav.Children.Add(beta);
        sideStack.Children.Add(nav);

        var main = new Grid(); main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetColumn(main, 1); shell.Children.Add(main);
        var header = new Grid { Margin = new Thickness(30, 22, 30, 16) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var headerText = new StackPanel(); headerText.Children.Add(Txt("CGTGAMES · GAMES · TOOLS · EXPERIMENTS", 10, true, Cyan)); headerText.Children.Add(Txt("ClickerGameTS", 25, true, ForegroundBrush)); headerText.Children.Add(Txt("Build your clicks. Power the circuit. Explore the deep.", 12, false, Muted));
        header.Children.Add(headerText);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _saveStatus = Txt("● All progress saved", 11, true, BrushOf("#4ADE80")); _saveStatus.VerticalAlignment = VerticalAlignment.Center; actions.Children.Add(_saveStatus);
        var theme = Btn("◐", ToggleTheme, false); theme.Width = 42; theme.HorizontalContentAlignment = HorizontalAlignment.Center; theme.Margin = new Thickness(14, 0, 0, 0); actions.Children.Add(theme);
        Grid.SetColumn(actions, 1); header.Children.Add(actions); Grid.SetRow(header, 0); main.Children.Add(header);

        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(30, 0, 30, 12) };
        _pageHost = new StackPanel(); scroll.Content = _pageHost; Grid.SetRow(scroll, 1); main.Children.Add(scroll);
        _toast = Txt("", 12, true, Cyan); _toast.Margin = new Thickness(30, 0, 30, 6); Grid.SetRow(_toast, 2); main.Children.Add(_toast);

        _modalHost = new Grid { Background = BrushOf("#99000000"), IsVisible = false };
        Root.Children.Add(_modalHost);

        ApplyNavStyles(nav);
    }

    private void ApplyNavStyles(StackPanel nav)
    {
        foreach (var child in nav.Children)
            if (child is Button b && b.Tag is string key)
            {
                bool active = key == _page;
                b.Background = active ? Panel2 : Brushes.Transparent;
                b.Foreground = active ? Cyan : Muted;
                b.BorderBrush = active ? Cyan : Brushes.Transparent;
                b.BorderThickness = active ? new Thickness(2, 0, 0, 0) : new Thickness(0);
            }
    }

    private TextBlock Txt(string text, double size = 13, bool bold = false, IBrush? brush = null, double top = 0, double bottom = 0) => new()
    {
        Text = text, FontSize = size, FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
        Foreground = brush ?? ForegroundBrush, Margin = new Thickness(0, top, 0, bottom), TextWrapping = TextWrapping.Wrap
    };
    private Border Card(Control content, double padding = 18, double bottom = 14) => new()
    {
        Background = Panel, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
        Padding = new Thickness(padding), Margin = new Thickness(0, 0, 0, bottom), Child = content
    };
    private Button Btn(string label, Action action, bool primary = true)
    {
        var b = new Button { Content = label, Padding = new Thickness(15, 9, 15, 9), Margin = new Thickness(0, 4, 0, 4), FontWeight = FontWeight.SemiBold, FontSize = 12, Cursor = new Cursor(StandardCursorType.Hand), BorderThickness = new Thickness(1), BorderBrush = primary ? Cyan : Line, Background = primary ? BrushOf(_state.Theme == "dark" ? "#123B55" : "#DDF4FF") : Panel2, Foreground = primary ? Cyan : ForegroundBrush };
        b.Click += (_, _) => action(); return b;
    }
    private StackPanel Section(string eyebrow, string title, string description = "")
    {
        var p = new StackPanel(); p.Children.Add(Txt(eyebrow.ToUpperInvariant(), 10, true, Cyan)); p.Children.Add(Txt(title, 23, true, ForegroundBrush, 2, 4));
        if (!string.IsNullOrWhiteSpace(description)) p.Children.Add(Txt(description, 12, false, Muted, 0, 16));
        return p;
    }
    private void AddPageHeader(string eyebrow, string title, string description) => _pageHost.Children.Add(Section(eyebrow, title, description));
    private void AddStatGrid(params (string Label, string Value, string Hint)[] stats)
    {
        var grid = new UniformGrid { Columns = stats.Length >= 4 ? 4 : stats.Length, Margin = new Thickness(0, 0, 0, 14) };
        foreach (var s in stats)
        {
            var p = new StackPanel(); p.Children.Add(Txt(s.Label.ToUpperInvariant(), 9, true, Muted)); p.Children.Add(Txt(s.Value, 22, true, ForegroundBrush, 6, 2)); p.Children.Add(Txt(s.Hint, 10, false, Muted));
            var c = Card(p, 14, 0); c.Margin = new Thickness(0, 0, 8, 0);
            grid.Children.Add(c);
        }
        _pageHost.Children.Add(grid);
    }
    private void AddRow(StackPanel host, string title, string description, string detail, string buttonText, Action action, bool enabled = true)
    {
        var row = new Grid { Margin = new Thickness(0, 4, 0, 4) }; row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var copy = new StackPanel(); copy.Children.Add(Txt(title, 14, true)); copy.Children.Add(Txt(description, 11, false, Muted)); copy.Children.Add(Txt(detail, 10, true, Cyan, 3)); row.Children.Add(copy);
        var b = Btn(buttonText, action); b.IsEnabled = enabled; b.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(b, 1); row.Children.Add(b);
        host.Children.Add(Card(row, 13, 8));
    }

    private void RenderPage()
    {
        if (_pageHost is null) return;
        _pageHost.Children.Clear();
        switch (_page)
        {
            case "electrical": BuildElectrical(); break;
            case "sea": BuildSea(); break;
            case "upgrades": BuildUpgrades(); break;
            case "milestones": BuildMilestones(); break;
            case "analytics": BuildAnalytics(); break;
            case "settings": BuildSettings(); break;
            case "changelog": BuildChangelog(); break;
            default: _page = "dashboard"; BuildDashboard(); break;
        }
        if (_navPanel != null) ApplyNavStyles(_navPanel);
    }

    private void BuildDashboard()
    {
        AddPageHeader("⚡ The Circuit Update", $"Welcome back, {_state.Username}.", "Your clicks power a growing electrical network. Upgrade, explore, and keep the current flowing.");
        AddStatGrid(("Click Balance", Fmt(_state.Clicks), "Available clicks"), ("Electrical Power", Fmt(_state.ElectricalPower) + " W", Fmt(WattagePerClick) + " W per click"), ("Click Power", Fmt(EffectiveClickPower), "Clicks per manual tap"), ("Auto Production", Fmt(PassiveRate) + "/s", "Passive clicks per second"));
        var split = new Grid(); split.ColumnDefinitions.Add(new ColumnDefinition()); split.ColumnDefinitions.Add(new ColumnDefinition());
        var click = new StackPanel(); click.Children.Add(Txt("CLICK ENGINE", 10, true, Cyan)); click.Children.Add(Txt("Make some clicks", 19, true, ForegroundBrush, 2, 8));
        double comboMult = 1 + Math.Min(Math.Max(0, _state.Combo - 1), 20) * .05;
        click.Children.Add(Txt($"Combo ×{comboMult:0.0}     Best ×{_state.BestCombo:0}", 12, true, Cyan)); click.Children.Add(Txt("Keep clicking within 1,500 ms to build your combo.", 11, false, Muted, 0, 14));
        var core = Btn("🐬   CLICK!\n\nTap to generate clicks + electrical power", DoClick); core.Height = 150; core.HorizontalAlignment = HorizontalAlignment.Stretch; core.HorizontalContentAlignment = HorizontalAlignment.Center; core.VerticalContentAlignment = VerticalAlignment.Center; core.FontSize = 20; core.Margin = new Thickness(0, 4, 0, 12); click.Children.Add(core);
        click.Children.Add(Txt("Critical chance 15%     Critical multiplier ×5", 10, true, Muted));
        var clickCard = Card(click, 18); clickCard.Margin = new Thickness(0, 0, 8, 14); Grid.SetColumn(clickCard, 0); split.Children.Add(clickCard);
        var quick = new StackPanel(); quick.Children.Add(Txt("QUICK UPGRADES", 10, true, Cyan)); quick.Children.Add(Txt("Improve your engine", 19, true, ForegroundBrush, 2, 8));
        foreach (var key in _upgrades.Keys) AddRow(quick, _upgrades[key].Name, _upgrades[key].Description, $"Owned: {Fmt(Owned(key))} · Cost: {Fmt(UpgradeCost(key))} clicks", "Buy", () => BuyUpgrade(key), _state.Clicks >= UpgradeCost(key));
        var prestige = new StackPanel(); prestige.Children.Add(Txt("QUANTUM PRESTIGE", 10, true, Cyan)); prestige.Children.Add(Txt($"×{_state.PrestigeMult:0.00} multiplier", 16, true)); prestige.Children.Add(Txt(_state.Clicks >= PrestigeAt ? "Ready to ascend." : "Reach 5,000 clicks to ascend.", 11, false, Muted)); prestige.Children.Add(Btn("Prestige", Prestige, _state.Clicks >= PrestigeAt)); quick.Children.Add(Card(prestige, 13, 0));
        var quickCard = Card(quick, 18); Grid.SetColumn(quickCard, 1); split.Children.Add(quickCard); _pageHost.Children.Add(split);
        var recent = new StackPanel(); recent.Children.Add(Txt("PROGRESSION", 10, true, Cyan)); recent.Children.Add(Txt("Recent milestones", 18, true));
        foreach (var m in _milestones.Where(x => _state.UnlockedMilestones.Contains(x.Id)).TakeLast(4)) recent.Children.Add(Txt("🏅  " + m.Name, 12, true, BrushOf("#FACC15"), 4));
        if (_state.UnlockedMilestones.Count == 0) recent.Children.Add(Txt("Your milestones will appear here as you progress.", 11, false, Muted));
        _pageHost.Children.Add(Card(recent));
    }

    private void BuildElectrical()
    {
        AddPageHeader("NEW SYSTEM · CIRCUIT ECONOMY", "Electrical Shop", "Convert clicks into electrical power, then build a faster, stronger upgrade system.");
        _pageHost.Children.Add(Card(new StackPanel { Children = { Txt("⚡ YOUR ELECTRICAL POWER", 10, true, Cyan), Txt(Fmt(_state.ElectricalPower) + " W", 27, true), Txt("Earn Wattages by clicking in the Click Engine.", 11, false, Muted) } }));
        var charger = new StackPanel(); charger.Children.Add(Txt("🔌  POWER CHARGER", 16, true, Cyan)); charger.Children.Add(Txt("Improves the effectiveness of your click upgrades. Each charger level doubles click-upgrade strength and speeds up auto-click upgrades.", 11, false, Muted, 6, 10)); charger.Children.Add(Txt($"Charger level: {_state.ChargerLevel}     Effect: ×{Fmt(ChargerMultiplier)}", 11, true)); charger.Children.Add(Btn("Buy Power Charger · 200 W", () => BuyElectrical(true), _state.ElectricalPower >= 200)); _pageHost.Children.Add(Card(charger));
        var battery = new StackPanel(); battery.Children.Add(Txt("🔋  POWER BATTERY", 16, true, Cyan)); battery.Children.Add(Txt("Improves charging speed for your Power Charger. Each battery level doubles electrical power earned from clicks.", 11, false, Muted, 6, 10)); battery.Children.Add(Txt($"Battery level: {_state.BatteryLevel}     Charging: {Fmt(WattagePerClick)} W/click", 11, true)); battery.Children.Add(Btn("Buy Power Battery · 400 W", () => BuyElectrical(false), _state.ElectricalPower >= 400)); _pageHost.Children.Add(Card(battery));
        _pageHost.Children.Add(Card(Txt("ⓘ  Manual clicks generate clicks and Wattages. Chargers strengthen click upgrades and improve auto-click upgrade scaling. Batteries double Wattages earned per click for each level.", 11, false, Muted)));
    }

    private void BuildSea()
    {
        AddPageHeader("V2.2 SYSTEM · PRESERVED", "Sea Exploration", "Build pressure, deploy your submarine, and discover what lies beneath the surface.");
        AddStatGrid(("Ocean Pressure", _state.SeaPressure.ToString("0") + "%", "Build pressure with clicks"), ("Discoveries", _state.Discoveries.Count.ToString(), "Unique discoveries found"), ("Sonar Level", _state.SonarLevel.ToString(), "Detection range upgrades"));
        var ops = new StackPanel(); ops.Children.Add(Txt("DEEP-SEA OPERATIONS", 10, true, Cyan)); ops.Children.Add(Txt("Submarine control", 18, true)); ops.Children.Add(Txt("🚤  Your submarine can dive when ocean pressure reaches 100%. Discoveries award clicks and electrical power.", 11, false, Muted, 4, 8));
        var bar = new ProgressBar { Minimum = 0, Maximum = 100, Value = _state.SeaPressure, Height = 12, Foreground = Cyan, Background = Panel2, Margin = new Thickness(0, 8, 0, 10) }; ops.Children.Add(bar);
        ops.Children.Add(Btn("Deploy submarine · Dive", Dive, _state.SeaPressure >= 100)); ops.Children.Add(Txt($"Dives completed: {_state.Dives}", 11, true, Muted)); _pageHost.Children.Add(Card(ops));
        var gear = new StackPanel(); gear.Children.Add(Txt("EXPLORATION EQUIPMENT", 10, true, Cyan)); gear.Children.Add(Txt("Sonar & submarine", 18, true, ForegroundBrush, 2, 8));
        AddRow(gear, "📡 Sonar upgrade", "Improve pressure gain and discovery selection.", $"Level {_state.SonarLevel} · Cost {Fmt(250 * Math.Pow(2, _state.SonarLevel))} clicks", "Upgrade", () => BuySea(true), _state.Clicks >= 250 * Math.Pow(2, _state.SonarLevel));
        AddRow(gear, "🚤 Submarine upgrade", "Increase rewards from every successful dive.", $"Level {_state.SubLevel} · Cost {Fmt(500 * Math.Pow(2, _state.SubLevel))} clicks", "Upgrade", () => BuySea(false), _state.Clicks >= 500 * Math.Pow(2, _state.SubLevel)); _pageHost.Children.Add(Card(gear));
        var log = new StackPanel(); log.Children.Add(Txt($"OCEAN LOGBOOK · {_state.Discoveries.Count} / 8", 10, true, Cyan));
        foreach (var d in _discoveries) { bool found = _state.Discoveries.Contains(d.Id); log.Children.Add(Txt(found ? $"{d.Icon}  {d.Name} — {d.Description}" : "❔  Unknown discovery — Not discovered", 11, found, found ? ForegroundBrush : Muted, 5)); }
        _pageHost.Children.Add(Card(log));
    }
    private void BuildUpgrades()
    {
        AddPageHeader("ENGINE DEVELOPMENT", "Upgrade Workshop", "Spend clicks to improve your production. Electrical chargers amplify click-upgrade strength.");
        foreach (var key in _upgrades.Keys) AddRow(_pageHost, _upgrades[key].Icon + "  " + _upgrades[key].Name, _upgrades[key].Description, $"Owned: {Fmt(Owned(key))} · Cost: {Fmt(UpgradeCost(key))} clicks · Charger ×{Fmt(ChargerMultiplier)}", "Purchase upgrade", () => BuyUpgrade(key), _state.Clicks >= UpgradeCost(key));
    }

    private void BuildMilestones()
    {
        AddPageHeader("ACHIEVEMENTS", "Milestones", "Track your progress through the Circuit era.");
        foreach (var m in _milestones)
        {
            bool done = _state.UnlockedMilestones.Contains(m.Id);
            var p = new StackPanel(); p.Children.Add(Txt((done ? "🏅  " : "🔒  ") + m.Name, 13, true, done ? BrushOf("#FACC15") : ForegroundBrush)); p.Children.Add(Txt((done ? "Unlocked · " : "Locked · ") + m.Description, 11, false, Muted)); _pageHost.Children.Add(Card(p, 13, 7));
        }
    }

    private void BuildAnalytics()
    {
        AddPageHeader("YOUR STATISTICS", "Analytics", "A live overview of your clicker, electrical and exploration progress.");
        AddStatGrid(("Lifetime Clicks", Fmt(_state.TotalClicks), "All-time production"), ("Manual Clicks", Fmt(_state.ManualClicks), "Direct input"), ("Critical Hits", Fmt(_state.CriticalHits), "15% base chance"), ("Best Combo", Fmt(_state.BestCombo), "Highest click chain"));
        AddStatGrid(("Total Wattages", Fmt(_state.TotalElectricalEarned) + " W", "Lifetime earned"), ("Total Upgrades", Fmt(_state.TotalUpgrades), "All systems"), ("Prestiges", _state.PrestigeCount.ToString(), "Ascensions"), ("Sea Discoveries", _state.Discoveries.Count + " / 8", "Ocean logbook"));
        var engine = new StackPanel(); engine.Children.Add(Txt("PRODUCTION", 10, true, Cyan)); engine.Children.Add(Txt("Engine status", 18, true));
        foreach (var line in new[] { ("Clicks per second", Fmt(PassiveRate)), ("Electrical power per click", Fmt(WattagePerClick) + " W"), ("Charger multiplier", "×" + Fmt(ChargerMultiplier)), ("Global prestige multiplier", "×" + _state.PrestigeMult.ToString("0.00")) })
        { var row = new DockPanel { Margin = new Thickness(0, 7, 0, 7) }; row.Children.Add(Txt(line.Item1, 12, false, Muted)); var value = Txt(line.Item2, 12, true, Cyan); DockPanel.SetDock(value, Dock.Right); row.Children.Add(value); engine.Children.Add(row); }
        _pageHost.Children.Add(Card(engine));
    }

    private void BuildSettings()
    {
        AddPageHeader("PREFERENCES", "Settings", "Personalize the game and manage your local save.");
        var settings = new StackPanel(); settings.Children.Add(Txt("PLAYER NAME", 10, true, Cyan));
        var name = new TextBox { Text = _state.Username, MaxLength = 24, FontSize = 14, Padding = new Thickness(9), Background = Panel2, Foreground = ForegroundBrush, BorderBrush = Line, Margin = new Thickness(0, 6, 0, 10) }; settings.Children.Add(name);
        settings.Children.Add(Btn("Save player name", () => { _state.Username = string.IsNullOrWhiteSpace(name.Text) ? "Clicker" : name.Text.Trim()[..Math.Min(24, name.Text.Trim().Length)]; SaveGame(); Toast("Username updated."); RenderPage(); }, false));
        settings.Children.Add(Txt("APPEARANCE", 10, true, Cyan, 12)); settings.Children.Add(Btn(_state.Theme == "dark" ? "Switch to light theme" : "Switch to dark theme", ToggleTheme, false));
        settings.Children.Add(Txt("SAVE STATUS", 10, true, Cyan, 12)); settings.Children.Add(Txt("Progress is saved locally on this Linux account.", 11, false, Muted));
        settings.Children.Add(Btn("Export JSON save", () => _ = ExportSaveAsync(), false)); settings.Children.Add(Btn("Import JSON save", () => _ = ImportSaveAsync(), false));
        settings.Children.Add(Txt("RESET GAME", 10, true, BrushOf("#FB7185"), 14)); settings.Children.Add(Txt("Deletes this game's local save only.", 11, false, Muted)); settings.Children.Add(Btn("Reset progress", ResetGame, false));
        _pageHost.Children.Add(Card(settings));
        _pageHost.Children.Add(Card(Txt("Save location: " + _savePath, 10, false, Muted)));
    }

    private void BuildChangelog()
    {
        AddPageHeader("RELEASE NOTES · BUILD 2320", "ClickerGameTS v2.3", "Codename Circuit — The Circuit Update.");
        var p = new StackPanel(); p.Children.Add(Txt("⚡  THE CIRCUIT UPDATE", 16, true, Cyan)); p.Children.Add(Txt("CURRENT VERSION · December 2026 · Build 2320 · Native Linux Port", 10, true, BrushOf("#4ADE80"), 5, 12));
        string[] notes = ["Introduces Electrical Power (Wattages) as a second currency earned through clicks.", "Adds the Electrical Shop with a Power Charger (200 W) and Power Battery (400 W).", "Chargers strengthen click upgrades and improve auto-click upgrade scaling.", "Batteries increase the rate at which electrical power charges from clicks.", "Preserves Sea Exploration, Sonar, Submarine and discovery progression from v2.2.", "Includes the classic clicker engine, combos, critical hits, Quantum Chips, Prestige and milestones.", "Includes save handling improvements and native Linux Avalonia runtime support."];
        foreach (var n in notes) p.Children.Add(Txt("•  " + n, 12, false, ForegroundBrush, 5));
        p.Children.Add(Txt("Farm features are not part of this release.", 11, false, Muted, 16)); _pageHost.Children.Add(Card(p));
    }

    private double Owned(string key) => key switch { "click" => _state.ClickPower - 1, "auto" => _state.AutoClickers, _ => _state.QuantumChips };
    private void DoClick()
    {
        var now = DateTime.UtcNow; _state.Combo = (now - _lastClick).TotalMilliseconds <= ComboWindowMs ? Math.Min(_state.Combo + 1, 50) : 1; _lastClick = now;
        _state.BestCombo = Math.Max(_state.BestCombo, _state.Combo);
        double comboMult = 1 + Math.Min(_state.Combo - 1, 20) * .05; bool crit = _random.NextDouble() < CritChance;
        double amount = EffectiveClickPower * comboMult * (crit ? CritMultiplier : 1);
        AddClicks(amount); _state.ManualClicks++; if (crit) _state.CriticalHits++;
        _state.ElectricalPower += WattagePerClick; _state.TotalElectricalEarned += WattagePerClick;
        _state.SeaPressure = Math.Min(100, _state.SeaPressure + 1 + _state.SonarLevel * .1);
        CheckMilestones(); RenderPage(); SaveSoon(); if (crit) Toast($"Critical hit! +{Fmt(amount)} clicks · +{Fmt(WattagePerClick)} W");
    }
    private void AddClicks(double amount) { _state.Clicks += amount; _state.TotalClicks += amount; CheckMilestones(); }
    private void BuyUpgrade(string type)
    {
        double cost = UpgradeCost(type); if (_state.Clicks < cost) return;
        _state.Clicks -= cost; double charger = ChargerMultiplier;
        if (type == "click") _state.ClickPower += charger; else if (type == "auto") _state.AutoClickers++; else _state.QuantumChips++;
        _state.UpgradeCosts[type] = Math.Ceiling(cost * _upgrades[type].Growth); _state.TotalUpgrades++;
        RenderPage(); SaveSoon(); Toast(_upgrades[type].Name + " upgraded.");
    }
    private void BuyElectrical(bool charger)
    {
        double cost = charger ? 200 : 400; if (_state.ElectricalPower < cost) return;
        _state.ElectricalPower -= cost; if (charger) _state.ChargerLevel++; else _state.BatteryLevel++;
        _state.TotalUpgrades++; CheckMilestones(); RenderPage(); SaveSoon(); Toast(charger ? "Power Charger installed!" : "Power Battery installed!");
    }
    private void BuySea(bool sonar)
    {
        int level = sonar ? _state.SonarLevel : _state.SubLevel; double cost = (sonar ? 250 : 500) * Math.Pow(2, level); if (_state.Clicks < cost) return;
        _state.Clicks -= cost; if (sonar) _state.SonarLevel++; else _state.SubLevel++;
        _state.TotalUpgrades++; RenderPage(); SaveSoon(); Toast(sonar ? "Sonar upgraded." : "Submarine upgraded.");
    }
    private void Dive()
    {
        if (_state.SeaPressure < 100) return;
        _state.SeaPressure = 0; _state.Dives++;
        var undiscovered = _discoveries.Where(d => !_state.Discoveries.Contains(d.Id)).ToList();
        (string Id, string Icon, string Name, string Description)? found = null;
        if (undiscovered.Count > 0) { int pool = Math.Min(undiscovered.Count, Math.Max(1, 2 + _state.SonarLevel)); found = undiscovered[_random.Next(pool)]; _state.Discoveries.Add(found.Value.Id); }
        double reward = Math.Floor((300 + _state.Dives * 125 + _state.SonarLevel * 100 + _state.SubLevel * 150) * _state.PrestigeMult);
        double watts = Math.Max(10, Math.Floor((15 + _state.SonarLevel * 5 + _state.SubLevel * 8) * WattagePerClick / 2));
        AddClicks(reward); _state.ElectricalPower += watts; _state.TotalElectricalEarned += watts; CheckMilestones(); RenderPage(); SaveSoon();
        Toast(found is null ? $"Dive complete! +{Fmt(reward)} clicks · +{Fmt(watts)} W" : $"{found.Value.Icon} {found.Value.Name} discovered! +{Fmt(reward)} clicks · +{Fmt(watts)} W");
    }

    private void ShowDialogModal(string title, string message, string confirmLabel, Action? onConfirm)
    {
        _modalHost.Children.Clear();
        var body = new StackPanel();
        body.Children.Add(Txt(title, 18, true, Cyan, 0, 8));
        body.Children.Add(Txt(message, 13, false, ForegroundBrush, 0, 16));
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (onConfirm != null)
        {
            var cancel = Btn("Cancel", () => _modalHost.IsVisible = false, false);
            cancel.Margin = new Thickness(0, 0, 8, 0);
            row.Children.Add(cancel);
        }
        row.Children.Add(Btn(confirmLabel, () => { _modalHost.IsVisible = false; onConfirm?.Invoke(); }, true));
        body.Children.Add(row);

        var card = Card(body, 22, 0);
        card.Width = 440;
        card.HorizontalAlignment = HorizontalAlignment.Center;
        card.VerticalAlignment = VerticalAlignment.Center;
        _modalHost.Children.Add(card);
        _modalHost.IsVisible = true;
    }

    private void Prestige()
    {
        if (_state.Clicks < PrestigeAt) return;
        ShowDialogModal("Quantum Prestige",
            "Prestige resets current clicks and click upgrades, while keeping electrical equipment, sea discoveries and your permanent multiplier. Continue?",
            "Yes, Prestige", () =>
            {
                _state.Clicks = 0; _state.ClickPower = 1; _state.AutoClickers = 0; _state.QuantumChips = 0;
                _state.UpgradeCosts = new() { ["click"] = 25, ["auto"] = 100, ["chip"] = 500 };
                _state.PrestigeCount++; _state.PrestigeMult = 1 + _state.PrestigeCount * .25; _state.Combo = 0;
                Unlock("prestige"); RenderPage(); SaveSoon(); Toast($"Prestige complete! Multiplier is now ×{_state.PrestigeMult:0.00}.");
            });
    }

    private void CheckMilestones()
    {
        if (_state.TotalClicks >= 1) Unlock("first-click"); if (_state.TotalClicks >= 100) Unlock("hundred"); if (_state.TotalClicks >= 1000) Unlock("thousand");
        if (_state.Clicks >= 5000) Unlock("five-k"); if (_state.TotalClicks >= 10000) Unlock("ten-k"); if (_state.TotalClicks >= 100000) Unlock("hundred-k");
        if (_state.TotalElectricalEarned >= 100) Unlock("first-watts"); if (_state.ChargerLevel > 0) Unlock("charger"); if (_state.BatteryLevel > 0) Unlock("battery");
        if (_state.Dives > 0) Unlock("first-dive"); if (_state.Discoveries.Count >= 5) Unlock("five-discoveries"); if (_state.PrestigeCount > 0) Unlock("prestige");
    }
    private void Unlock(string id)
    {
        if (_state.UnlockedMilestones.Contains(id)) return; _state.UnlockedMilestones.Add(id);
        var milestone = _milestones.FirstOrDefault(m => m.Id == id); if (milestone.Id != null) Toast("🏆 Milestone unlocked: " + milestone.Name);
    }
    private void TickGame()
    {
        var now = DateTime.UtcNow; double dt = Math.Clamp((now - _lastTick).TotalSeconds, 0, 2); _lastTick = now;
        bool produced = PassiveRate > 0 && dt > 0;
        if (produced) { double gain = PassiveRate * dt; _state.Clicks += gain; _state.TotalClicks += gain; CheckMilestones(); SaveSoon(); }
        if (produced && _page != "settings" && _page != "changelog") RenderPage();
        if (_state.Combo > 0 && (now - _lastClick).TotalMilliseconds > ComboWindowMs) { _state.Combo = 0; if (_page == "dashboard") RenderPage(); }
    }
    private void ToggleTheme() { _state.Theme = _state.Theme == "dark" ? "light" : "dark"; BuildShell(); RenderPage(); SaveSoon(); }

    private void LoadGame()
    {
        try
        {
            if (!File.Exists(_savePath)) { _state = new GameState(); return; }
            using var doc = JsonDocument.Parse(File.ReadAllText(_savePath));
            var root = doc.RootElement;
            if (TryGetPropertyIgnoreCase(root, "data", out var data)) _state = data.Deserialize<GameState>(JsonOptions()) ?? new GameState();
            else _state = root.Deserialize<GameState>(JsonOptions()) ?? new GameState();
            _state.Normalize();
        }
        catch { _state = new GameState(); }
    }
    private void SaveSoon()
    {
        if ((DateTime.UtcNow - _lastSave).TotalMilliseconds > 650) SaveGame();
        else _saveStatus.Text = "● Saving…";
    }
    private void SaveGame()
    {
        try
        {
            _state.Normalize(); Directory.CreateDirectory(Path.GetDirectoryName(_savePath)!);
            string temp = _savePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_state, JsonOptions(true)));
            File.Move(temp, _savePath, true); _lastSave = DateTime.UtcNow;
            if (_saveStatus != null) _saveStatus.Text = "● All progress saved";
        }
        catch (Exception ex) { if (_saveStatus != null) _saveStatus.Text = "Save unavailable: " + ex.Message; }
    }
    private static bool TryGetPropertyIgnoreCase(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
            foreach (var property in element.EnumerateObject())
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) { value = property.Value; return true; }
        value = default; return false;
    }
    private static JsonSerializerOptions JsonOptions(bool pretty = false) => new() { PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = pretty };
    private sealed class SaveWrapper { public string Format { get; set; } = SaveFormat; public int Version { get; set; } = 23; public string Edition { get; set; } = "Codename Circuit"; public string ExportedAt { get; set; } = DateTime.UtcNow.ToString("O"); public GameState Data { get; set; } = new(); }

    private async Task ExportSaveAsync()
    {
        SaveGame();
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export ClickerGameTS Save",
            SuggestedFileName = $"clickergamets-v2.3-circuit-{DateTime.Now:yyyy-MM-dd}.json",
            FileTypeChoices = [new FilePickerFileType("ClickerGameTS JSON Save") { Patterns = ["*.json"] }]
        });
        if (file is null) return;
        try
        {
            var wrapper = new SaveWrapper { Data = _state };
            await using var stream = await file.OpenWriteAsync();
            await JsonSerializer.SerializeAsync(stream, wrapper, JsonOptions(true));
            Toast("Save exported.");
        }
        catch (Exception ex) { ShowDialogModal("Export failed", "Could not export save: " + ex.Message, "OK", null); }
    }

    private async Task ImportSaveAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import ClickerGameTS Save",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("ClickerGameTS JSON Save") { Patterns = ["*.json"] }]
        });
        if (files.Count == 0) return;
        ShowDialogModal("Import save", "Importing replaces your current progress. Continue?", "Yes, Import", async () =>
        {
            try
            {
                await using var stream = await files[0].OpenReadAsync();
                using var doc = await JsonDocument.ParseAsync(stream);
                var root = doc.RootElement;
                if (TryGetPropertyIgnoreCase(root, "format", out var format) && format.GetString() != SaveFormat)
                    throw new InvalidDataException("That file is not a ClickerGameTS save.");
                GameState? incoming = TryGetPropertyIgnoreCase(root, "data", out var data)
                    ? data.Deserialize<GameState>(JsonOptions())
                    : root.Deserialize<GameState>(JsonOptions());
                if (incoming == null) throw new InvalidDataException("The save file is empty or invalid.");
                incoming.Normalize(); _state = incoming; SaveGame(); BuildShell(); RenderPage(); Toast("Save imported successfully.");
            }
            catch (Exception ex) { ShowDialogModal("Import failed", "Could not import save: " + ex.Message, "OK", null); }
        });
    }

    private void ResetGame()
    {
        ShowDialogModal("Reset progress", "Reset ClickerGameTS v2.3? This deletes this game's local save only.", "Yes, Reset", () =>
        {
            try { if (File.Exists(_savePath)) File.Delete(_savePath); } catch { }
            _state = new GameState(); _page = "dashboard"; BuildShell(); RenderPage(); SaveGame(); Toast("Progress reset.");
        });
    }

    private async void OpenBetaPortal()
    {
        var uri = new Uri("https://aleemisme.pythonanywhere.com");
        try
        {
            if (await Launcher.LaunchUriAsync(uri)) return;
        }
        catch { }
        ShowDialogModal("Beta Program Portal", "Open this URL in your browser:\n\n" + uri, "OK", null);
    }

    private void Toast(string message) { if (_toast != null) _toast.Text = message; }
}
