using Terminal.Gui;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

[TestClass]
[DoNotParallelize]
public class ThemeSupportTests : WorktreeManagerTestBase
{
    [TestInitialize]
    public void TestInitialize()
    {
        Colors.ColorSchemes.Clear();
    }

    #region ThemeRoleColors Tests

    [TestMethod]
    public void All_ContainsExactlyFiveThemes()
    {
        Assert.AreEqual(5, WorktreeManagerThemes.All.Count);
    }

    [TestMethod]
    public void All_ContainsObsidianTheme()
    {
        var obsidian = WorktreeManagerThemes.All.FirstOrDefault(t => t.Id == "obsidian");

        Assert.IsNotNull(obsidian);
        Assert.AreEqual("Obsidian", obsidian.DisplayName);
        Assert.IsFalse(string.IsNullOrWhiteSpace(obsidian.Description));
        Assert.IsNotNull(obsidian.Palette);
    }

    [TestMethod]
    public void All_ContainsNordTheme()
    {
        var nord = WorktreeManagerThemes.All.FirstOrDefault(t => t.Id == "nord");

        Assert.IsNotNull(nord);
        Assert.AreEqual("Nord", nord.DisplayName);
        Assert.IsFalse(string.IsNullOrWhiteSpace(nord.Description));
        Assert.IsNotNull(nord.Palette);
    }

    [TestMethod]
    public void All_ContainsGruvboxTheme()
    {
        var gruvbox = WorktreeManagerThemes.All.FirstOrDefault(t => t.Id == "gruvbox");

        Assert.IsNotNull(gruvbox);
        Assert.AreEqual("Gruvbox", gruvbox.DisplayName);
        Assert.IsFalse(string.IsNullOrWhiteSpace(gruvbox.Description));
        Assert.IsNotNull(gruvbox.Palette);
    }

    [TestMethod]
    public void All_ContainsTokyoNightTheme()
    {
        var tokyoNight = WorktreeManagerThemes.All.FirstOrDefault(t => t.Id == "tokyo-night");

        Assert.IsNotNull(tokyoNight);
        Assert.AreEqual("Tokyo Night", tokyoNight.DisplayName);
        Assert.IsFalse(string.IsNullOrWhiteSpace(tokyoNight.Description));
        Assert.IsNotNull(tokyoNight.Palette);
    }

    [TestMethod]
    public void All_ContainsSolarizedDarkTheme()
    {
        var solarized = WorktreeManagerThemes.All.FirstOrDefault(t => t.Id == "solarized-dark");

        Assert.IsNotNull(solarized);
        Assert.AreEqual("Solarized Dark", solarized.DisplayName);
        Assert.IsFalse(string.IsNullOrWhiteSpace(solarized.Description));
        Assert.IsNotNull(solarized.Palette);
    }

    #endregion

    #region WorktreeManagerThemes.Resolve Tests

    [TestMethod]
    public void Resolve_WithValidThemeId_ReturnsCorrectTheme()
    {
        var theme = WorktreeManagerThemes.Resolve("nord");

        Assert.AreEqual("nord", theme.Id);
        Assert.AreEqual("Nord", theme.DisplayName);
    }

    [TestMethod]
    public void Resolve_WithNull_ReturnsDefaultTheme()
    {
        var theme = WorktreeManagerThemes.Resolve(null);

        Assert.AreEqual(WorktreeManagerThemes.DefaultThemeId, theme.Id);
    }

    [TestMethod]
    public void Resolve_WithEmptyString_ReturnsDefaultTheme()
    {
        var theme = WorktreeManagerThemes.Resolve(string.Empty);

        Assert.AreEqual(WorktreeManagerThemes.DefaultThemeId, theme.Id);
    }

    [TestMethod]
    public void Resolve_WithInvalidThemeId_ReturnsDefaultTheme()
    {
        var theme = WorktreeManagerThemes.Resolve("nonexistent-theme");

        Assert.AreEqual(WorktreeManagerThemes.DefaultThemeId, theme.Id);
    }

    [TestMethod]
    public void Resolve_IsCaseInsensitive()
    {
        var upperCase = WorktreeManagerThemes.Resolve("NORD");
        var lowerCase = WorktreeManagerThemes.Resolve("nord");
        var mixedCase = WorktreeManagerThemes.Resolve("NoRd");

        Assert.AreEqual("nord", upperCase.Id);
        Assert.AreEqual("nord", lowerCase.Id);
        Assert.AreEqual("nord", mixedCase.Id);
    }

    [TestMethod]
    public void Resolve_DefaultTheme_IsObsidian()
    {
        var defaultTheme = WorktreeManagerThemes.Resolve(null);

        Assert.AreEqual("obsidian", defaultTheme.Id);
        Assert.AreEqual("Obsidian", defaultTheme.DisplayName);
    }

    #endregion

    #region WorktreeManagerThemes.Apply Tests

    [TestMethod]
    public void Apply_RegistersAllColorSchemes()
    {
        Colors.ColorSchemes.Clear();
        var theme = WorktreeManagerThemes.Resolve("obsidian");

        WorktreeManagerThemes.Apply(theme);

        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("TopLevel"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("Base"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("Dialog"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("DialogShadow"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("DialogHelp"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("Menu"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("Error"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("NavigationPanel"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("DetailPanel"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("ProcessPanel"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("LogPanel"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("DetailSurface"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("LogSurface"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("Summary"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("Status"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("StatusBusy"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("StatusSuccess"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("StatusWarning"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("StatusError"));
        Assert.IsTrue(Colors.ColorSchemes.ContainsKey("StatusInfo"));
    }

    [TestMethod]
    public void Apply_ObsidianTheme_RegistersCorrectColors()
    {
        var theme = WorktreeManagerThemes.Resolve("obsidian");

        WorktreeManagerThemes.Apply(theme);

        var baseScheme = Colors.ColorSchemes["Base"];
        Assert.IsNotNull(baseScheme);
        var expectedForeground = new Color(224, 226, 236);
        Assert.AreEqual(expectedForeground, baseScheme.Normal.Foreground);
    }

    [TestMethod]
    public void Apply_NordTheme_RegistersCorrectColors()
    {
        var theme = WorktreeManagerThemes.Resolve("nord");

        WorktreeManagerThemes.Apply(theme);

        var baseScheme = Colors.ColorSchemes["Base"];
        Assert.IsNotNull(baseScheme);
        var expectedForeground = new Color(236, 239, 244);
        Assert.AreEqual(expectedForeground, baseScheme.Normal.Foreground);
    }

    [TestMethod]
    public void Apply_GruvboxTheme_RegistersCorrectColors()
    {
        var theme = WorktreeManagerThemes.Resolve("gruvbox");

        WorktreeManagerThemes.Apply(theme);

        var baseScheme = Colors.ColorSchemes["Base"];
        Assert.IsNotNull(baseScheme);
        var expectedForeground = new Color(251, 241, 199);
        Assert.AreEqual(expectedForeground, baseScheme.Normal.Foreground);
    }

    [TestMethod]
    public void Apply_TokyoNightTheme_RegistersCorrectColors()
    {
        var theme = WorktreeManagerThemes.Resolve("tokyo-night");

        WorktreeManagerThemes.Apply(theme);

        var baseScheme = Colors.ColorSchemes["Base"];
        Assert.IsNotNull(baseScheme);
        var expectedForeground = new Color(169, 177, 214);
        Assert.AreEqual(expectedForeground, baseScheme.Normal.Foreground);
    }

    [TestMethod]
    public void Apply_SolarizedDarkTheme_RegistersCorrectColors()
    {
        var theme = WorktreeManagerThemes.Resolve("solarized-dark");

        WorktreeManagerThemes.Apply(theme);

        var baseScheme = Colors.ColorSchemes["Base"];
        Assert.IsNotNull(baseScheme);
        var expectedForeground = new Color(131, 148, 150);
        Assert.AreEqual(expectedForeground, baseScheme.Normal.Foreground);
    }

    #endregion

    #region Theme Color Value Tests

    [TestMethod]
    public void ObsidianTheme_Palette_HasCorrectBackgrounds()
    {
        var theme = WorktreeManagerThemes.Resolve("obsidian");

        var expectedBase = new Color(0, 0, 0);
        var expectedElevated = new Color(18, 18, 24);
        var expectedInset = new Color(10, 10, 14);

        Assert.AreEqual(expectedBase, theme.Palette.BackgroundBase);
        Assert.AreEqual(expectedElevated, theme.Palette.BackgroundElevated);
        Assert.AreEqual(expectedInset, theme.Palette.BackgroundInset);
    }

    [TestMethod]
    public void ObsidianTheme_Palette_HasCorrectTextColors()
    {
        var theme = WorktreeManagerThemes.Resolve("obsidian");

        var expectedPrimary = new Color(224, 226, 236);
        var expectedSecondary = new Color(160, 164, 184);
        var expectedMuted = new Color(100, 104, 128);

        Assert.AreEqual(expectedPrimary, theme.Palette.TextPrimary);
        Assert.AreEqual(expectedSecondary, theme.Palette.TextSecondary);
        Assert.AreEqual(expectedMuted, theme.Palette.TextMuted);
    }

    [TestMethod]
    public void NordTheme_Palette_HasCorrectBackgrounds()
    {
        var theme = WorktreeManagerThemes.Resolve("nord");

        var expectedBase = new Color(46, 52, 64);
        var expectedElevated = new Color(59, 66, 82);
        var expectedInset = new Color(38, 43, 54);

        Assert.AreEqual(expectedBase, theme.Palette.BackgroundBase);
        Assert.AreEqual(expectedElevated, theme.Palette.BackgroundElevated);
        Assert.AreEqual(expectedInset, theme.Palette.BackgroundInset);
    }

    [TestMethod]
    public void GruvboxTheme_Palette_HasCorrectBackgrounds()
    {
        var theme = WorktreeManagerThemes.Resolve("gruvbox");

        var expectedBase = new Color(40, 40, 40);
        var expectedElevated = new Color(60, 56, 54);
        var expectedInset = new Color(30, 30, 30);

        Assert.AreEqual(expectedBase, theme.Palette.BackgroundBase);
        Assert.AreEqual(expectedElevated, theme.Palette.BackgroundElevated);
        Assert.AreEqual(expectedInset, theme.Palette.BackgroundInset);
    }

    [TestMethod]
    public void TokyoNightTheme_Palette_HasCorrectBackgrounds()
    {
        var theme = WorktreeManagerThemes.Resolve("tokyo-night");

        var expectedBase = new Color(26, 27, 38);
        var expectedElevated = new Color(36, 40, 59);
        var expectedInset = new Color(18, 20, 30);

        Assert.AreEqual(expectedBase, theme.Palette.BackgroundBase);
        Assert.AreEqual(expectedElevated, theme.Palette.BackgroundElevated);
        Assert.AreEqual(expectedInset, theme.Palette.BackgroundInset);
    }

    [TestMethod]
    public void SolarizedDarkTheme_Palette_HasCorrectBackgrounds()
    {
        var theme = WorktreeManagerThemes.Resolve("solarized-dark");

        var expectedBase = new Color(0, 43, 54);
        var expectedElevated = new Color(7, 54, 66);
        var expectedInset = new Color(0, 35, 45);

        Assert.AreEqual(expectedBase, theme.Palette.BackgroundBase);
        Assert.AreEqual(expectedElevated, theme.Palette.BackgroundElevated);
        Assert.AreEqual(expectedInset, theme.Palette.BackgroundInset);
    }

    [TestMethod]
    public void AllThemes_HaveStatusRoleColors()
    {
        foreach (var theme in WorktreeManagerThemes.All)
        {
            Assert.IsNotNull(theme.Palette.StatusSuccess, $"{theme.Id} missing StatusSuccess");
            Assert.IsNotNull(theme.Palette.StatusWarning, $"{theme.Id} missing StatusWarning");
            Assert.IsNotNull(theme.Palette.StatusError, $"{theme.Id} missing StatusError");
            Assert.IsNotNull(theme.Palette.StatusInfo, $"{theme.Id} missing StatusInfo");
        }
    }

    [TestMethod]
    public void AllThemes_HaveAllRequiredRoleColors()
    {
        foreach (var theme in WorktreeManagerThemes.All)
        {
            Assert.IsNotNull(theme.Palette.TopLevel, $"{theme.Id} missing TopLevel");
            Assert.IsNotNull(theme.Palette.Base, $"{theme.Id} missing Base");
            Assert.IsNotNull(theme.Palette.Dialog, $"{theme.Id} missing Dialog");
            Assert.IsNotNull(theme.Palette.DialogShadow, $"{theme.Id} missing DialogShadow");
            Assert.IsNotNull(theme.Palette.DialogHelp, $"{theme.Id} missing DialogHelp");
            Assert.IsNotNull(theme.Palette.Menu, $"{theme.Id} missing Menu");
            Assert.IsNotNull(theme.Palette.Error, $"{theme.Id} missing Error");
            Assert.IsNotNull(theme.Palette.NavigationPanel, $"{theme.Id} missing NavigationPanel");
            Assert.IsNotNull(theme.Palette.DetailPanel, $"{theme.Id} missing DetailPanel");
            Assert.IsNotNull(theme.Palette.ProcessPanel, $"{theme.Id} missing ProcessPanel");
            Assert.IsNotNull(theme.Palette.LogPanel, $"{theme.Id} missing LogPanel");
            Assert.IsNotNull(theme.Palette.DetailSurface, $"{theme.Id} missing DetailSurface");
            Assert.IsNotNull(theme.Palette.LogSurface, $"{theme.Id} missing LogSurface");
            Assert.IsNotNull(theme.Palette.Summary, $"{theme.Id} missing Summary");
            Assert.IsNotNull(theme.Palette.Status, $"{theme.Id} missing Status");
            Assert.IsNotNull(theme.Palette.StatusBusy, $"{theme.Id} missing StatusBusy");
        }
    }

    #endregion

    #region WorktreeManagerThemes.GetScheme Tests

    [TestMethod]
    public void GetScheme_WithExistingScheme_ReturnsScheme()
    {
        Colors.ColorSchemes.Clear();
        var theme = WorktreeManagerThemes.Resolve("obsidian");
        WorktreeManagerThemes.Apply(theme);

        var scheme = WorktreeManagerThemes.GetScheme("Base");

        Assert.IsNotNull(scheme);
    }

    [TestMethod]
    public void GetScheme_WithNonExistingScheme_ThrowsKeyNotFoundException()
    {
        Colors.ColorSchemes.Clear();
        try
        {
            WorktreeManagerThemes.GetScheme("NonExistent");
            Assert.Fail("Expected KeyNotFoundException was not thrown");
        }
        catch (KeyNotFoundException)
        {
            // Expected exception was thrown
        }
    }

    [TestMethod]
    public void GetScheme_AfterApply_ReturnsCorrectScheme()
    {
        Colors.ColorSchemes.Clear();
        var theme = WorktreeManagerThemes.Resolve("obsidian");
        WorktreeManagerThemes.Apply(theme);

        var baseScheme = WorktreeManagerThemes.GetScheme("Base");
        var errorScheme = WorktreeManagerThemes.GetScheme("Error");

        Assert.IsNotNull(baseScheme);
        Assert.IsNotNull(errorScheme);
    }

    #endregion

    #region WorktreeManagerThemeSettingsStore Tests

    [TestMethod]
    public void LoadThemeId_WithNoFile_ReturnsNull()
    {
        var tempDir = GetTempDirectory();
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        var themeId = store.LoadThemeId();

        Assert.IsNull(themeId);
    }

    [TestMethod]
    public void SaveThemeId_CreatesFile()
    {
        var tempDir = GetTempDirectory();
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        store.SaveThemeId("nord");

        var expectedPath = Path.Combine(tempDir, "theme-settings.json");
        Assert.IsTrue(File.Exists(expectedPath));
    }

    [TestMethod]
    public void SaveAndLoadThemeId_RoundTripsCorrectly()
    {
        var tempDir = GetTempDirectory();
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        store.SaveThemeId("gruvbox");
        var loaded = store.LoadThemeId();

        Assert.AreEqual("gruvbox", loaded);
    }

    [TestMethod]
    public void LoadThemeId_WithEmptyThemeId_ReturnsNull()
    {
        var tempDir = GetTempDirectory();
        var settingsPath = Path.Combine(tempDir, "theme-settings.json");
        File.WriteAllText(settingsPath, "{\"ThemeId\": \"\"}");
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        var loaded = store.LoadThemeId();

        Assert.IsNull(loaded);
    }

    [TestMethod]
    public void LoadThemeId_WithWhitespaceThemeId_ReturnsNull()
    {
        var tempDir = GetTempDirectory();
        var settingsPath = Path.Combine(tempDir, "theme-settings.json");
        File.WriteAllText(settingsPath, "{\"ThemeId\": \"   \"}");
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        var loaded = store.LoadThemeId();

        Assert.IsNull(loaded);
    }

    [TestMethod]
    public void LoadThemeId_WithInvalidJson_ReturnsNull()
    {
        var tempDir = GetTempDirectory();
        var settingsPath = Path.Combine(tempDir, "theme-settings.json");
        File.WriteAllText(settingsPath, "invalid json content");
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        var loaded = store.LoadThemeId();

        Assert.IsNull(loaded);
    }

    [TestMethod]
    public void LoadThemeId_WithNullThemeId_ReturnsNull()
    {
        var tempDir = GetTempDirectory();
        var settingsPath = Path.Combine(tempDir, "theme-settings.json");
        File.WriteAllText(settingsPath, "{\"ThemeId\": null}");
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        var loaded = store.LoadThemeId();

        Assert.IsNull(loaded);
    }

    [TestMethod]
    public void SaveThemeId_CreatesDirectoryIfNotExists()
    {
        var tempDir = GetTempDirectory();
        var nestedDir = Path.Combine(tempDir, "nested", "state");
        var store = new WorktreeManagerThemeSettingsStore(nestedDir);

        store.SaveThemeId("tokyo-night");

        Assert.IsTrue(Directory.Exists(nestedDir));
        Assert.IsTrue(File.Exists(Path.Combine(nestedDir, "theme-settings.json")));
    }

    [TestMethod]
    public void SaveThemeId_OverwritesExistingFile()
    {
        var tempDir = GetTempDirectory();
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        store.SaveThemeId("obsidian");
        store.SaveThemeId("nord");
        var loaded = store.LoadThemeId();

        Assert.AreEqual("nord", loaded);
    }

    [TestMethod]
    public void LoadThemeId_WithAllThemeIds_WorksForAllThemes()
    {
        var tempDir = GetTempDirectory();
        var store = new WorktreeManagerThemeSettingsStore(tempDir);

        foreach (var theme in WorktreeManagerThemes.All)
        {
            store.SaveThemeId(theme.Id);
            var loaded = store.LoadThemeId();
            Assert.AreEqual(theme.Id, loaded);
        }
    }

    #endregion

    #region Theme Palette Color Verification Tests

    [TestMethod]
    public void ObsidianTheme_AccentColors_AreCorrect()
    {
        var theme = WorktreeManagerThemes.Resolve("obsidian");
        var menuScheme = theme.Palette.Menu.ToColorScheme();

        var expectedCyan = new Color(86, 182, 194);
        Assert.AreEqual(expectedCyan, menuScheme.Normal.Foreground);
    }

    [TestMethod]
    public void NordTheme_AccentColors_AreCorrect()
    {
        var theme = WorktreeManagerThemes.Resolve("nord");
        var menuScheme = theme.Palette.Menu.ToColorScheme();

        var expectedFrost = new Color(136, 192, 208);
        Assert.AreEqual(expectedFrost, menuScheme.Normal.Foreground);
    }

    [TestMethod]
    public void GruvboxTheme_AccentColors_AreCorrect()
    {
        var theme = WorktreeManagerThemes.Resolve("gruvbox");
        var menuScheme = theme.Palette.Menu.ToColorScheme();

        var expectedTextPrimary = new Color(251, 241, 199);
        Assert.AreEqual(expectedTextPrimary, menuScheme.Normal.Foreground);
    }

    [TestMethod]
    public void TokyoNightTheme_AccentColors_AreCorrect()
    {
        var theme = WorktreeManagerThemes.Resolve("tokyo-night");
        var menuScheme = theme.Palette.Menu.ToColorScheme();

        var expectedCyan = new Color(125, 207, 255);
        Assert.AreEqual(expectedCyan, menuScheme.Normal.Foreground);
    }

    [TestMethod]
    public void SolarizedDarkTheme_AccentColors_AreCorrect()
    {
        var theme = WorktreeManagerThemes.Resolve("solarized-dark");
        var menuScheme = theme.Palette.Menu.ToColorScheme();

        var expectedCyan = new Color(42, 161, 152);
        Assert.AreEqual(expectedCyan, menuScheme.Normal.Foreground);
    }

    // Note: Non-null color tests removed - testing IsNotNull on value types that can never be null provides no value.
    // Color scheme behavior is tested through actual rendering tests.

    #endregion
}
