using System.Text.Json;
using Terminal.Gui;

namespace UnifiedPlatform.WorktreeManager;

public sealed record ThemeRoleColors(
    Color NormalForeground,
    Color NormalBackground,
    Color FocusForeground,
    Color FocusBackground,
    Color HotNormalForeground,
    Color HotNormalBackground,
    Color HotFocusForeground,
    Color HotFocusBackground,
    Color DisabledForeground,
    Color DisabledBackground)
{
    public ColorScheme ToColorScheme()
        => new()
        {
            Normal = new Terminal.Gui.Attribute(NormalForeground, NormalBackground),
            Focus = new Terminal.Gui.Attribute(FocusForeground, FocusBackground),
            HotNormal = new Terminal.Gui.Attribute(HotNormalForeground, HotNormalBackground),
            HotFocus = new Terminal.Gui.Attribute(HotFocusForeground, HotFocusBackground),
            Disabled = new Terminal.Gui.Attribute(DisabledForeground, DisabledBackground),
        };
}

public sealed record ThemePalette(
    ThemeRoleColors TopLevel,
    ThemeRoleColors Base,
    ThemeRoleColors Dialog,
    ThemeRoleColors DialogShadow,
    ThemeRoleColors DialogHelp,
    ThemeRoleColors Menu,
    ThemeRoleColors Error,
    ThemeRoleColors NavigationPanel,
    ThemeRoleColors DetailPanel,
    ThemeRoleColors ProcessPanel,
    ThemeRoleColors LogPanel,
    ThemeRoleColors DetailSurface,
    ThemeRoleColors LogSurface,
    ThemeRoleColors Summary,
    ThemeRoleColors Status,
    ThemeRoleColors StatusBusy,
    // Theme-aware status colors (replace hardcoded StatusGood/StatusWarning/StatusError)
    ThemeRoleColors StatusSuccess,
    ThemeRoleColors StatusWarning,
    ThemeRoleColors StatusError,
    ThemeRoleColors StatusInfo,
    // Theme-specific backgrounds (replace PureBlack/RichBlack/Charcoal)
    Color BackgroundBase,
    Color BackgroundElevated,
    Color BackgroundInset,
    Color TextPrimary,
    Color TextSecondary,
    Color TextMuted);

public sealed record ThemeDefinition(string Id, string DisplayName, string Description, ThemePalette Palette);

public static class WorktreeManagerThemes
{
    public const string DefaultThemeId = "obsidian";
    private static readonly Lock SyncRoot = new();

    public static IReadOnlyList<ThemeDefinition> All { get; } =
    [
        new(
            "obsidian",
            "Obsidian",
            "Deep black base with cool cyan and purple accents — clean and modern.",
            CreateObsidianTheme()),
        new(
            "nord",
            "Nord",
            "Arctic blue tones with frost-bright accents — cool and professional.",
            CreateNordTheme()),
        new(
            "gruvbox",
            "Gruvbox",
            "Warm earthy tones with vibrant orange and aqua — retro terminal vibes.",
            CreateGruvboxTheme()),
        new(
            "tokyo-night",
            "Tokyo Night",
            "Deep navy base with vibrant cyan, magenta, and violet accents — modern and high contrast.",
            CreateTokyoNightTheme()),
        new(
            "solarized-dark",
            "Solarized Dark",
            "Refined teal and amber palette — balanced for extended use.",
            CreateSolarizedTheme()),
    ];

    public static ThemeDefinition Resolve(string? themeId)
        => All.FirstOrDefault(x => x.Id.Equals(themeId, StringComparison.OrdinalIgnoreCase))
            ?? All.First(x => x.Id == DefaultThemeId);

    public static void Apply(ThemeDefinition theme)
    {
        lock (SyncRoot)
        {
            Colors.ColorSchemes["TopLevel"] = theme.Palette.TopLevel.ToColorScheme();
            Colors.ColorSchemes["Base"] = theme.Palette.Base.ToColorScheme();
            Colors.ColorSchemes["Dialog"] = theme.Palette.Dialog.ToColorScheme();
            Colors.ColorSchemes["DialogShadow"] = theme.Palette.DialogShadow.ToColorScheme();
            Colors.ColorSchemes["DialogHelp"] = theme.Palette.DialogHelp.ToColorScheme();
            Colors.ColorSchemes["Menu"] = theme.Palette.Menu.ToColorScheme();
            Colors.ColorSchemes["Error"] = theme.Palette.Error.ToColorScheme();
            Colors.ColorSchemes["NavigationPanel"] = theme.Palette.NavigationPanel.ToColorScheme();
            Colors.ColorSchemes["DetailPanel"] = theme.Palette.DetailPanel.ToColorScheme();
            Colors.ColorSchemes["ProcessPanel"] = theme.Palette.ProcessPanel.ToColorScheme();
            Colors.ColorSchemes["LogPanel"] = theme.Palette.LogPanel.ToColorScheme();
            Colors.ColorSchemes["DetailSurface"] = theme.Palette.DetailSurface.ToColorScheme();
            Colors.ColorSchemes["LogSurface"] = theme.Palette.LogSurface.ToColorScheme();
            Colors.ColorSchemes["Summary"] = theme.Palette.Summary.ToColorScheme();
            Colors.ColorSchemes["Status"] = theme.Palette.Status.ToColorScheme();
            Colors.ColorSchemes["StatusBusy"] = theme.Palette.StatusBusy.ToColorScheme();
            // New theme-aware status colors
            Colors.ColorSchemes["StatusSuccess"] = theme.Palette.StatusSuccess.ToColorScheme();
            Colors.ColorSchemes["StatusWarning"] = theme.Palette.StatusWarning.ToColorScheme();
            Colors.ColorSchemes["StatusError"] = theme.Palette.StatusError.ToColorScheme();
            Colors.ColorSchemes["StatusInfo"] = theme.Palette.StatusInfo.ToColorScheme();
        }
    }

    // Theme factory methods with theme-aware status colors
    private static ThemePalette CreateObsidianTheme()
    {
        // Obsidian: Deep blacks with cyan/purple accents
        var backgroundBase = new Color(0, 0, 0);        // Pure black
        var backgroundElevated = new Color(18, 18, 24); // Charcoal
        var backgroundInset = new Color(10, 10, 14);     // Rich black
        var textPrimary = new Color(224, 226, 236);
        var textSecondary = new Color(160, 164, 184);
        var textMuted = new Color(100, 104, 128);

        // Obsidian accent colors
        var cyan = new Color(86, 182, 194);
        var purple = new Color(169, 140, 220);
        var blue = new Color(100, 140, 200);
        var green = new Color(130, 190, 120);
        var orange = new Color(214, 140, 80);
        var red = new Color(220, 80, 80);

        // Theme-aware status colors (harmonious with Obsidian)
        var statusSuccess = CreateStatusRole(new Color(20, 50, 35), green, textPrimary, textMuted, backgroundElevated);
        var statusWarning = CreateStatusRole(new Color(45, 40, 65), orange, textPrimary, textMuted, backgroundElevated);
        var statusError = CreateStatusRole(new Color(55, 20, 20), red, textPrimary, textMuted, backgroundElevated);
        var statusInfo = CreateStatusRole(new Color(20, 35, 50), blue, textPrimary, textMuted, backgroundElevated);

        return new ThemePalette(
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundElevated, cyan, backgroundElevated, purple, backgroundElevated, purple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textMuted, backgroundBase, textMuted, backgroundBase, textMuted, backgroundBase),
            CreateRole(textSecondary, backgroundElevated, textPrimary, backgroundElevated, purple, backgroundElevated),
            CreateRole(cyan, backgroundBase, cyan, backgroundElevated, purple, backgroundBase, purple, backgroundElevated, textMuted, backgroundElevated),
            CreateErrorRole(textPrimary, new Color(55, 20, 20), textPrimary, orange, textMuted, backgroundElevated),
            CreateRole(blue, backgroundBase, textPrimary, backgroundElevated, purple, backgroundBase, purple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(cyan, backgroundBase, textPrimary, backgroundElevated, purple, backgroundBase, purple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(green, backgroundBase, textPrimary, backgroundElevated, purple, backgroundBase, purple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(orange, backgroundBase, textPrimary, backgroundElevated, purple, backgroundBase, purple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textSecondary, backgroundBase, textPrimary, backgroundBase, textSecondary, backgroundBase, textPrimary, backgroundBase, textMuted, backgroundElevated),
            CreateRole(new Color(10, 10, 14), cyan, new Color(10, 10, 14), cyan, purple, cyan, purple, cyan, textMuted, backgroundElevated),
            CreateStatusRole(new Color(20, 50, 35), green, textPrimary, textMuted, backgroundElevated),
            CreateStatusRole(new Color(45, 40, 65), orange, textPrimary, textMuted, backgroundElevated),
            // New theme-aware status colors
            statusSuccess,
            statusWarning,
            statusError,
            statusInfo,
            // Backgrounds
            backgroundBase,
            backgroundElevated,
            backgroundInset,
            textPrimary,
            textSecondary,
            textMuted);
    }

    private static ThemePalette CreateNordTheme()
    {
        // Nord: Arctic blue tones
        var backgroundBase = new Color(46, 52, 64);        // NordPolar
        var backgroundElevated = new Color(59, 66, 82);   // Slightly lighter
        var backgroundInset = new Color(38, 43, 54);     // Slightly darker
        var textPrimary = new Color(236, 239, 244);       // NordSnowStorm
        var textSecondary = new Color(216, 222, 233);   // NordSnowStorm dimmed
        var textMuted = new Color(143, 188, 187);       // NordFrost muted

        // Nord accent colors
        var frost = new Color(136, 192, 208);
        var auroraGreen = new Color(163, 190, 140);
        var auroraYellow = new Color(235, 203, 139);
        var auroraRed = new Color(191, 97, 106);
        var auroraPurple = new Color(180, 142, 173);
        var storm = new Color(94, 129, 172);

        // Theme-aware status colors (Nord Aurora palette)
        var statusSuccess = CreateStatusRole(new Color(40, 60, 45), auroraGreen, textPrimary, textMuted, backgroundElevated);
        var statusWarning = CreateStatusRole(new Color(55, 50, 70), auroraYellow, textPrimary, textMuted, backgroundElevated);
        var statusError = CreateStatusRole(new Color(70, 40, 45), auroraRed, textPrimary, textMuted, backgroundElevated);
        var statusInfo = CreateStatusRole(new Color(40, 50, 65), frost, textPrimary, textMuted, backgroundElevated);

        return new ThemePalette(
            CreateRole(frost, backgroundBase, textPrimary, backgroundElevated, auroraPurple, backgroundBase, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, frost, backgroundBase, frost, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundElevated, frost, backgroundElevated, auroraPurple, backgroundElevated, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textMuted, backgroundBase, textMuted, backgroundBase, textMuted, backgroundBase),
            CreateRole(textSecondary, backgroundElevated, textPrimary, backgroundElevated, auroraPurple, backgroundElevated),
            CreateRole(frost, backgroundBase, frost, backgroundElevated, auroraPurple, backgroundBase, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateErrorRole(textPrimary, new Color(70, 40, 45), textPrimary, auroraYellow, textMuted, backgroundElevated),
            CreateRole(storm, backgroundBase, textPrimary, backgroundElevated, auroraPurple, backgroundBase, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(frost, backgroundBase, textPrimary, backgroundElevated, auroraPurple, backgroundBase, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(auroraGreen, backgroundBase, textPrimary, backgroundElevated, auroraPurple, backgroundBase, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(auroraYellow, backgroundBase, textPrimary, backgroundElevated, auroraPurple, backgroundBase, auroraPurple, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, frost, backgroundBase, frost, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textSecondary, backgroundBase, textPrimary, backgroundBase, textSecondary, backgroundBase, textPrimary, backgroundBase, textMuted, backgroundElevated),
            CreateRole(new Color(46, 52, 64), frost, new Color(46, 52, 64), frost, auroraPurple, frost, auroraPurple, frost, textMuted, backgroundElevated),
            CreateStatusRole(new Color(40, 60, 45), auroraGreen, textPrimary, textMuted, backgroundElevated),
            CreateStatusRole(new Color(55, 50, 70), auroraYellow, textPrimary, textMuted, backgroundElevated),
            statusSuccess,
            statusWarning,
            statusError,
            statusInfo,
            backgroundBase,
            backgroundElevated,
            backgroundInset,
            textPrimary,
            textSecondary,
            textMuted);
    }

    private static ThemePalette CreateGruvboxTheme()
    {
        // Gruvbox: Warm earthy tones
        var backgroundBase = new Color(40, 40, 40);        // GruvboxBg
        var backgroundElevated = new Color(60, 56, 54);   // Slightly lighter
        var backgroundInset = new Color(30, 30, 30);      // Darker
        var textPrimary = new Color(251, 241, 199);        // GruvboxCream
        var textSecondary = new Color(235, 219, 178);    // Gruvbox light
        var textMuted = new Color(146, 131, 116);        // Gruvbox gray

        // Gruvbox accent colors
        var orange = new Color(214, 93, 14);
        var aqua = new Color(104, 157, 106);
        var red = new Color(204, 36, 29);
        var yellow = new Color(215, 153, 33);
        var green = new Color(152, 151, 26);
        var blue = new Color(69, 133, 136);

        // Theme-aware status colors (Gruvbox palette)
        var statusSuccess = CreateStatusRole(new Color(35, 55, 35), aqua, textPrimary, textMuted, backgroundElevated);
        var statusWarning = CreateStatusRole(new Color(55, 50, 40), yellow, textPrimary, textMuted, backgroundElevated);
        var statusError = CreateStatusRole(new Color(65, 30, 30), red, textPrimary, textMuted, backgroundElevated);
        var statusInfo = CreateStatusRole(new Color(30, 50, 55), blue, textPrimary, textMuted, backgroundElevated);

        return new ThemePalette(
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundElevated, orange, backgroundElevated, aqua, backgroundElevated, aqua, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textMuted, backgroundBase, textMuted, backgroundBase, textMuted, backgroundBase),
            CreateRole(textSecondary, backgroundElevated, textPrimary, backgroundElevated, aqua, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateErrorRole(textPrimary, new Color(65, 30, 30), textPrimary, orange, textMuted, backgroundElevated),
            CreateRole(aqua, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(orange, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(aqua, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(yellow, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textSecondary, backgroundBase, textPrimary, backgroundBase, textSecondary, backgroundBase, textPrimary, backgroundBase, textMuted, backgroundElevated),
            CreateRole(new Color(40, 40, 40), orange, new Color(40, 40, 40), orange, aqua, orange, aqua, orange, textMuted, backgroundElevated),
            CreateStatusRole(new Color(35, 55, 35), aqua, textPrimary, textMuted, backgroundElevated),
            CreateStatusRole(new Color(55, 50, 40), yellow, textPrimary, textMuted, backgroundElevated),
            statusSuccess,
            statusWarning,
            statusError,
            statusInfo,
            backgroundBase,
            backgroundElevated,
            backgroundInset,
            textPrimary,
            textSecondary,
            textMuted);
    }

    private static ThemePalette CreateTokyoNightTheme()
    {
        // Tokyo Night: Deep navy with vibrant accents
        var backgroundBase = new Color(26, 27, 38);        // Tokyo background
        var backgroundElevated = new Color(36, 40, 59);   // Elevated
        var backgroundInset = new Color(18, 20, 30);      // Darker
        var textPrimary = new Color(169, 177, 214);       // Tokyo text
        var textSecondary = new Color(130, 139, 184);     // Muted
        var textMuted = new Color(86, 95, 137);           // Faded

        // Tokyo Night accent colors
        var cyan = new Color(125, 207, 255);
        var violet = new Color(187, 154, 247);
        var blue = new Color(122, 162, 247);
        var green = new Color(158, 206, 106);
        var yellow = new Color(224, 175, 104);
        var red = new Color(247, 118, 142);

        // Theme-aware status colors (Tokyo palette)
        var statusSuccess = CreateStatusRole(new Color(30, 55, 35), green, textPrimary, textMuted, backgroundElevated);
        var statusWarning = CreateStatusRole(new Color(50, 45, 70), yellow, textPrimary, textMuted, backgroundElevated);
        var statusError = CreateStatusRole(new Color(60, 30, 35), red, textPrimary, textMuted, backgroundElevated);
        var statusInfo = CreateStatusRole(new Color(25, 40, 60), blue, textPrimary, textMuted, backgroundElevated);

        return new ThemePalette(
            CreateRole(cyan, backgroundBase, textPrimary, backgroundElevated, violet, backgroundBase, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundElevated, cyan, backgroundElevated, violet, backgroundElevated, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textMuted, backgroundBase, textMuted, backgroundBase, textMuted, backgroundBase),
            CreateRole(textSecondary, backgroundElevated, textPrimary, backgroundElevated, violet, backgroundElevated),
            CreateRole(cyan, backgroundBase, cyan, backgroundElevated, violet, backgroundBase, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateErrorRole(textPrimary, new Color(60, 30, 35), textPrimary, yellow, textMuted, backgroundElevated),
            CreateRole(blue, backgroundBase, textPrimary, backgroundElevated, violet, backgroundBase, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(cyan, backgroundBase, textPrimary, backgroundElevated, violet, backgroundBase, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(green, backgroundBase, textPrimary, backgroundElevated, violet, backgroundBase, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(yellow, backgroundBase, textPrimary, backgroundElevated, violet, backgroundBase, violet, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textSecondary, backgroundBase, textPrimary, backgroundBase, textSecondary, backgroundBase, textPrimary, backgroundBase, textMuted, backgroundElevated),
            CreateRole(new Color(26, 27, 38), cyan, new Color(26, 27, 38), cyan, violet, cyan, violet, cyan, textMuted, backgroundElevated),
            CreateStatusRole(new Color(30, 55, 35), green, textPrimary, textMuted, backgroundElevated),
            CreateStatusRole(new Color(50, 45, 70), yellow, textPrimary, textMuted, backgroundElevated),
            statusSuccess,
            statusWarning,
            statusError,
            statusInfo,
            backgroundBase,
            backgroundElevated,
            backgroundInset,
            textPrimary,
            textSecondary,
            textMuted);
    }

    private static ThemePalette CreateSolarizedTheme()
    {
        // Solarized: Refined teal and amber
        var backgroundBase = new Color(0, 43, 54);         // Solarized Base03
        var backgroundElevated = new Color(7, 54, 66);   // Solarized Base02
        var backgroundInset = new Color(0, 35, 45);      // Darker base03
        var textPrimary = new Color(131, 148, 150);       // Solarized Base0
        var textSecondary = new Color(147, 161, 161);     // Solarized Base1
        var textMuted = new Color(88, 110, 117);          // Solarized Base01

        // Solarized accent colors
        var cyan = new Color(42, 161, 152);
        var orange = new Color(203, 75, 22);
        var green = new Color(133, 153, 0);
        var yellow = new Color(181, 137, 0);
        var red = new Color(220, 50, 47);
        var blue = new Color(38, 139, 210);

        // Theme-aware status colors (Solarized palette)
        var statusSuccess = CreateStatusRole(new Color(20, 45, 40), green, textPrimary, textMuted, backgroundElevated);
        var statusWarning = CreateStatusRole(new Color(45, 42, 60), yellow, textPrimary, textMuted, backgroundElevated);
        var statusError = CreateStatusRole(new Color(55, 25, 25), red, textPrimary, textMuted, backgroundElevated);
        var statusInfo = CreateStatusRole(new Color(15, 40, 55), blue, textPrimary, textMuted, backgroundElevated);

        return new ThemePalette(
            CreateRole(cyan, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundElevated, cyan, backgroundElevated, orange, backgroundElevated, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textMuted, backgroundBase, textMuted, backgroundBase, textMuted, backgroundBase),
            CreateRole(textSecondary, backgroundElevated, textPrimary, backgroundElevated, orange, backgroundElevated),
            CreateRole(cyan, backgroundBase, cyan, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateErrorRole(textPrimary, new Color(55, 25, 25), textPrimary, orange, textMuted, backgroundElevated),
            CreateRole(blue, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(cyan, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(green, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(orange, backgroundBase, textPrimary, backgroundElevated, orange, backgroundBase, orange, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textPrimary, backgroundBase, textPrimary, backgroundElevated, cyan, backgroundBase, cyan, backgroundElevated, textMuted, backgroundElevated),
            CreateRole(textSecondary, backgroundBase, textPrimary, backgroundBase, textSecondary, backgroundBase, textPrimary, backgroundBase, textMuted, backgroundElevated),
            CreateRole(new Color(0, 43, 54), cyan, new Color(0, 43, 54), cyan, orange, cyan, orange, cyan, textMuted, backgroundElevated),
            CreateStatusRole(new Color(20, 45, 40), green, textPrimary, textMuted, backgroundElevated),
            CreateStatusRole(new Color(45, 42, 60), yellow, textPrimary, textMuted, backgroundElevated),
            statusSuccess,
            statusWarning,
            statusError,
            statusInfo,
            backgroundBase,
            backgroundElevated,
            backgroundInset,
            textPrimary,
            textSecondary,
            textMuted);
    }

    public static ColorScheme GetScheme(string schemeName)
    {
        lock (SyncRoot)
        {
            return Colors.ColorSchemes.TryGetValue(schemeName, out var scheme)
                ? scheme!
                : throw new KeyNotFoundException($"Color scheme '{schemeName}' has not been registered.");
        }
    }

    private static ThemeRoleColors CreateRole(
        Color normalForeground,
        Color normalBackground,
        Color focusForeground,
        Color focusBackground,
        Color hotNormalForeground,
        Color hotNormalBackground,
        Color? hotFocusForeground = null,
        Color? hotFocusBackground = null,
        Color? disabledForeground = null,
        Color? disabledBackground = null)
        => new(
            normalForeground,
            normalBackground,
            focusForeground,
            focusBackground,
            hotNormalForeground,
            hotNormalBackground,
            hotFocusForeground ?? hotNormalForeground,
            hotFocusBackground ?? focusBackground,
            disabledForeground ?? normalForeground.Dim(),
            disabledBackground ?? normalBackground.Dim());

    private static ThemeRoleColors CreateErrorRole(Color normalForeground, Color background, Color textPrimary, Color statusWarning, Color textMuted, Color charcoal)
        => new(
            normalForeground,
            background,
            textPrimary,
            background,
            statusWarning,
            background,
            textPrimary,
            background,
            textMuted,
            charcoal);

    private static ThemeRoleColors CreateStatusRole(Color normalBackground, Color focusBackground, Color textPrimary, Color textMuted, Color charcoal)
        => new(
            textPrimary,
            normalBackground,
            textPrimary,
            focusBackground,
            textPrimary,
            normalBackground,
            textPrimary,
            focusBackground,
            textMuted,
            charcoal);

    // Extension method to dim a color
    private static Color Dim(this Color color)
        => new(
            (byte)(color.R / 2),
            (byte)(color.G / 2),
            (byte)(color.B / 2));
}

public sealed class WorktreeManagerThemeSettingsStore
{
    private readonly string settingsPath;

    public WorktreeManagerThemeSettingsStore(string stateRoot)
    {
        settingsPath = Path.Combine(stateRoot, "theme-settings.json");
    }

    public string? LoadThemeId()
    {
        if (!File.Exists(settingsPath))
        {
            return null;
        }

        try
        {
            var settings = JsonSerializer.Deserialize<ThemeSettings>(File.ReadAllText(settingsPath));
            return string.IsNullOrWhiteSpace(settings?.ThemeId) ? null : settings.ThemeId;
        }
        catch
        {
            return null;
        }
    }

    public void SaveThemeId(string themeId)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        File.WriteAllText(settingsPath, JsonSerializer.Serialize(new ThemeSettings(themeId)));
    }

    private sealed record ThemeSettings(string ThemeId);
}
