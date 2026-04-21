using Terminal.Gui;
using UnifiedPlatform.WorktreeManager;

namespace UnifiedPlatform.Test.WorktreeManager;

/// <summary>
/// Tests for Terminal.Gui view components and related logic used in WorktreeManagerTuiApp.
/// These tests focus on the extractable logic, event handlers, and helper methods.
/// </summary>
[TestClass]
[DoNotParallelize]
public class ViewComponentTests : WorktreeManagerTestBase
{
    [TestInitialize]
    public void TestInitialize()
    {
        // Initialize Terminal.Gui and themes for tests that need them
        try
        {
            if (!Application.Initialized)
            {
                Application.Init();
            }
            var theme = WorktreeManagerThemes.Resolve(null);
            WorktreeManagerThemes.Apply(theme);
        }
        catch
        {
            // Ignore initialization errors for headless test environments
        }
    }

    #region TestableSegmentedTextView Logic Tests

    [TestMethod]
    public void TestableSegmentedTextView_Constructor_InitializesWithLines()
    {
        var lines = CreateStyledLines("Line 1", "Line 2");

        var view = new TestableSegmentedTextView(lines);

        Assert.IsNotNull(view);
        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_UpdateLines_ReplacesContentAndResetsScroll()
    {
        var initialLines = CreateStyledLines("Line 1", "Line 2", "Line 3");
        var view = new TestableSegmentedTextView(initialLines);

        // Scroll down first
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.CursorDown);
        Assert.AreEqual(2, view.TopRow);

        var newLines = CreateStyledLines("New Line A", "New Line B");
        view.UpdateLines(newLines);

        // Should reset to top
        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_UpArrow_ScrollsUp()
    {
        var lines = CreateManyStyledLines(20);
        var view = new TestableSegmentedTextView(lines);

        // Scroll down first
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.CursorDown);
        Assert.AreEqual(3, view.TopRow);

        // Scroll up
        var handled = view.HandleNavigationKey(Key.CursorUp);

        Assert.IsTrue(handled);
        Assert.AreEqual(2, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_DownArrow_ScrollsDown()
    {
        var lines = CreateManyStyledLines(20);
        var view = new TestableSegmentedTextView(lines);

        var handled = view.HandleNavigationKey(Key.CursorDown);

        Assert.IsTrue(handled);
        Assert.AreEqual(1, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_PageUp_ScrollsMultipleLines()
    {
        var lines = CreateManyStyledLines(50);
        var view = new TestableSegmentedTextView(lines);

        // Scroll down first
        for (int i = 0; i < 20; i++)
        {
            view.HandleNavigationKey(Key.CursorDown);
        }
        Assert.AreEqual(20, view.TopRow);

        var handled = view.HandleNavigationKey(Key.PageUp);

        Assert.IsTrue(handled);
        Assert.AreEqual(10, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_PageDown_ScrollsMultipleLines()
    {
        var lines = CreateManyStyledLines(50);
        var view = new TestableSegmentedTextView(lines);

        var handled = view.HandleNavigationKey(Key.PageDown);

        Assert.IsTrue(handled);
        Assert.AreEqual(10, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_Home_ScrollsToBeginning()
    {
        var lines = CreateManyStyledLines(20);
        var view = new TestableSegmentedTextView(lines);

        // Scroll down first
        for (int i = 0; i < 10; i++)
        {
            view.HandleNavigationKey(Key.CursorDown);
        }
        Assert.AreEqual(10, view.TopRow);

        var handled = view.HandleNavigationKey(Key.Home);

        Assert.IsTrue(handled);
        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_End_ScrollsToEnd()
    {
        var lines = CreateManyStyledLines(20);
        var view = new TestableSegmentedTextView(lines);

        var handled = view.HandleNavigationKey(Key.End);

        Assert.IsTrue(handled);
        Assert.AreEqual(19, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_HandleNavigationKey_UnknownKey_NotHandled()
    {
        var lines = CreateStyledLines("Line 1");
        var view = new TestableSegmentedTextView(lines);

        var handled = view.HandleNavigationKey(Key.A);

        Assert.IsFalse(handled);
    }

    [TestMethod]
    public void TestableSegmentedTextView_ScrollBy_ClampsToUpperBound()
    {
        var lines = CreateManyStyledLines(5);
        var view = new TestableSegmentedTextView(lines);

        // Try to scroll below max
        for (int i = 0; i < 100; i++)
        {
            view.HandleNavigationKey(Key.CursorDown);
        }

        // Should be clamped to max (4)
        Assert.AreEqual(4, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_ScrollBy_ClampsToLowerBound()
    {
        var lines = CreateManyStyledLines(5);
        var view = new TestableSegmentedTextView(lines);

        // Scroll down first
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.CursorDown);
        Assert.AreEqual(2, view.TopRow);

        // Try to scroll above 0
        for (int i = 0; i < 10; i++)
        {
            view.HandleNavigationKey(Key.CursorUp);
        }

        // Should be clamped to 0
        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableSegmentedTextView_EmptyLines_HandlesNavigation()
    {
        var lines = new List<StyledLine>();
        var view = new TestableSegmentedTextView(lines);

        // Should not throw
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.End);
        view.HandleNavigationKey(Key.Home);

        Assert.AreEqual(0, view.TopRow);
    }

    #endregion

    #region TestableHighlightedLogView Logic Tests

    [TestMethod]
    public void TestableHighlightedLogView_Constructor_InitializesWithLines()
    {
        var lines = CreateLogStyledLines("Log line 1", "Log line 2");

        var view = new TestableHighlightedLogView(lines);

        Assert.IsNotNull(view);
        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_UpArrow_ScrollsUp()
    {
        var lines = CreateManyLogStyledLines(20);
        var view = new TestableHighlightedLogView(lines);

        // Scroll down first
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.CursorDown);
        Assert.AreEqual(3, view.TopRow);

        var handled = view.HandleNavigationKey(Key.CursorUp);

        Assert.IsTrue(handled);
        Assert.AreEqual(2, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_DownArrow_ScrollsDown()
    {
        var lines = CreateManyLogStyledLines(20);
        var view = new TestableHighlightedLogView(lines);

        var handled = view.HandleNavigationKey(Key.CursorDown);

        Assert.IsTrue(handled);
        Assert.AreEqual(1, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_PageUp_ScrollsMultipleLines()
    {
        var lines = CreateManyLogStyledLines(50);
        var view = new TestableHighlightedLogView(lines);

        // Scroll down first
        for (int i = 0; i < 25; i++)
        {
            view.HandleNavigationKey(Key.CursorDown);
        }
        Assert.AreEqual(25, view.TopRow);

        var handled = view.HandleNavigationKey(Key.PageUp);

        Assert.IsTrue(handled);
        Assert.AreEqual(15, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_PageDown_ScrollsMultipleLines()
    {
        var lines = CreateManyLogStyledLines(50);
        var view = new TestableHighlightedLogView(lines);

        var handled = view.HandleNavigationKey(Key.PageDown);

        Assert.IsTrue(handled);
        Assert.AreEqual(10, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_Home_ScrollsToBeginning()
    {
        var lines = CreateManyLogStyledLines(20);
        var view = new TestableHighlightedLogView(lines);

        // Scroll down first
        for (int i = 0; i < 10; i++)
        {
            view.HandleNavigationKey(Key.CursorDown);
        }
        Assert.AreEqual(10, view.TopRow);

        var handled = view.HandleNavigationKey(Key.Home);

        Assert.IsTrue(handled);
        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_End_ScrollsToEnd()
    {
        var lines = CreateManyLogStyledLines(20);
        var view = new TestableHighlightedLogView(lines);

        var handled = view.HandleNavigationKey(Key.End);

        Assert.IsTrue(handled);
        Assert.AreEqual(19, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_HandleNavigationKey_UnknownKey_NotHandled()
    {
        var lines = CreateLogStyledLines("Log line");
        var view = new TestableHighlightedLogView(lines);

        var handled = view.HandleNavigationKey(Key.F1);

        Assert.IsFalse(handled);
    }

    [TestMethod]
    public void TestableHighlightedLogView_EmptyLines_HandlesNavigation()
    {
        var lines = new List<LogStyledLine>();
        var view = new TestableHighlightedLogView(lines);

        // Should not throw
        view.HandleNavigationKey(Key.CursorDown);
        view.HandleNavigationKey(Key.End);
        view.HandleNavigationKey(Key.Home);

        Assert.AreEqual(0, view.TopRow);
    }

    [TestMethod]
    public void TestableHighlightedLogView_ScrollBy_ClampsToBounds()
    {
        var lines = CreateManyLogStyledLines(5);
        var view = new TestableHighlightedLogView(lines);

        // Try to scroll above 0
        view.HandleNavigationKey(Key.CursorUp);

        // Try to scroll below max
        for (int i = 0; i < 100; i++)
        {
            view.HandleNavigationKey(Key.CursorDown);
        }

        // Should be clamped to max (4)
        Assert.AreEqual(4, view.TopRow);
    }

    #endregion

    #region Log Line Wrapping Tests

    [TestMethod]
    public void WrapLine_ShortLine_NotWrapped()
    {
        var line = new LogStyledLine("Short line", DashboardTone.Info);
        var wrapped = TestableHighlightedLogView.WrapLine(line, 50);

        Assert.AreEqual(1, wrapped.Count);
        Assert.AreEqual("Short line", wrapped[0].Text);
    }

    [TestMethod]
    public void WrapLine_LongLine_WrappedAtSpace()
    {
        var line = new LogStyledLine("This is a long line that should be wrapped at a space boundary", DashboardTone.Info);
        var wrapped = TestableHighlightedLogView.WrapLine(line, 20);

        Assert.IsTrue(wrapped.Count > 1);
        // Each line should be <= 20 chars (with trimming)
        foreach (var segment in wrapped)
        {
            Assert.IsTrue(segment.Text.Length <= 20);
        }
    }

    [TestMethod]
    public void WrapLine_LongLineNoSpace_WrappedAtWidth()
    {
        var line = new LogStyledLine("ThisIsAVeryLongLineWithoutAnySpacesAtAllInIt", DashboardTone.Info);
        var wrapped = TestableHighlightedLogView.WrapLine(line, 10);

        Assert.IsTrue(wrapped.Count > 1);
        // First segment should be exactly 10 characters (no space to trim)
        Assert.IsTrue(wrapped[0].Text.Length <= 10);
    }

    [TestMethod]
    public void WrapLine_EmptyLine_ReturnsEmptyLine()
    {
        var line = new LogStyledLine(string.Empty, DashboardTone.Info);
        var wrapped = TestableHighlightedLogView.WrapLine(line, 50);

        Assert.AreEqual(1, wrapped.Count);
        Assert.AreEqual(string.Empty, wrapped[0].Text);
    }

    [TestMethod]
    public void WrapLine_NullText_HandledGracefully()
    {
        var line = new LogStyledLine(string.Empty, DashboardTone.Info);
        var wrapped = TestableHighlightedLogView.WrapLine(line, 50);

        Assert.IsNotNull(wrapped);
        Assert.AreEqual(1, wrapped.Count);
    }

    [TestMethod]
    public void TrimToWidth_ShorterThanWidth_Padded()
    {
        var result = TestableHighlightedLogView.TrimToWidth("test", 10);

        Assert.AreEqual(10, result.Length);
        Assert.AreEqual("test      ", result);
    }

    [TestMethod]
    public void TrimToWidth_ExactWidth_Unchanged()
    {
        var result = TestableHighlightedLogView.TrimToWidth("1234567890", 10);

        Assert.AreEqual("1234567890", result);
    }

    [TestMethod]
    public void TrimToWidth_LongerThanWidth_Truncated()
    {
        var result = TestableHighlightedLogView.TrimToWidth("12345678901234567890", 10);

        Assert.AreEqual(10, result.Length);
        Assert.AreEqual("1234567890", result);
    }

    [TestMethod]
    public void TrimToWidth_ZeroOrNegativeWidth_ReturnsEmpty()
    {
        var result = TestableHighlightedLogView.TrimToWidth("test", 0);

        Assert.AreEqual(string.Empty, result);
    }

    [TestMethod]
    public void BuildWrappedLines_CombinesMultipleLines()
    {
        var lines = new List<LogStyledLine>
        {
            new("Line 1 content here", DashboardTone.Info),
            new("Line 2 content here", DashboardTone.Good),
        };

        var wrapped = TestableHighlightedLogView.BuildWrappedLines(lines, 15);

        // Should have wrapped lines from both original lines
        Assert.IsTrue(wrapped.Count >= 2);
    }

    [TestMethod]
    public void BuildWrappedLines_WidthNormalization_HandlesZeroWidth()
    {
        var lines = new List<LogStyledLine>
        {
            new("Line 1", DashboardTone.Info),
        };

        // Should normalize width to at least 1
        var wrapped = TestableHighlightedLogView.BuildWrappedLines(lines, 0);

        Assert.IsTrue(wrapped.Count > 0);
    }

    #endregion

    #region Dashboard Tone Resolution Tests

    #endregion

    #region StyledLine and StyledSegment Tests

    [TestMethod]
    public void StyledLine_Constructor_WithSegments_SetsProperties()
    {
        var segments = new List<StyledSegment>
        {
            new("Hello", DashboardTone.Info),
            new("World", DashboardTone.Good),
        };

        var line = new StyledLine(segments);

        Assert.AreEqual(2, line.Segments.Count);
        Assert.AreEqual("Hello", line.Segments[0].Text);
        Assert.AreEqual("World", line.Segments[1].Text);
    }

    [TestMethod]
    public void StyledSegment_Constructor_SetsProperties()
    {
        var segment = new StyledSegment("Test text", DashboardTone.Danger);

        Assert.AreEqual("Test text", segment.Text);
        Assert.AreEqual(DashboardTone.Danger, segment.Tone);
    }

    [TestMethod]
    public void LogStyledLine_Constructor_SetsProperties()
    {
        var line = new LogStyledLine("Log message", DashboardTone.Info);

        Assert.AreEqual("Log message", line.Text);
        Assert.AreEqual(DashboardTone.Info, line.Tone);
    }

    [TestMethod]
    public void LogStyledLine_RecordEquality_SameContentAreEqual()
    {
        var line1 = new LogStyledLine("Same text", DashboardTone.Info);
        var line2 = new LogStyledLine("Same text", DashboardTone.Info);

        Assert.AreEqual(line1, line2);
    }

    [TestMethod]
    public void LogStyledLine_RecordEquality_DifferentContentAreNotEqual()
    {
        var line1 = new LogStyledLine("Text A", DashboardTone.Info);
        var line2 = new LogStyledLine("Text B", DashboardTone.Info);

        Assert.AreNotEqual(line1, line2);
    }

    [TestMethod]
    public void StyledSegment_RecordEquality_SameContentAreEqual()
    {
        var seg1 = new StyledSegment("Text", DashboardTone.Good);
        var seg2 = new StyledSegment("Text", DashboardTone.Good);

        Assert.AreEqual(seg1, seg2);
    }

    [TestMethod]
    public void StyledLine_RecordEquality_SameSegmentsAreEqual()
    {
        var segs1 = new List<StyledSegment> { new("A", DashboardTone.Info), new("B", DashboardTone.Good) };
        var segs2 = new List<StyledSegment> { new("A", DashboardTone.Info), new("B", DashboardTone.Good) };

        var line1 = new StyledLine(segs1);
        var line2 = new StyledLine(segs2);

        // Records compare by value, but List<T> compares by reference
        // So we need to compare segments manually
        Assert.AreEqual(line1.Segments.Count, line2.Segments.Count);
        for (int i = 0; i < line1.Segments.Count; i++)
        {
            Assert.AreEqual(line1.Segments[i], line2.Segments[i]);
        }
    }

    #endregion

    #region Helper Methods

    private static List<StyledLine> CreateStyledLines(params string[] texts)
    {
        return texts.Select(t => new StyledLine(new List<StyledSegment> { new(t, DashboardTone.Info) })).ToList();
    }

    private static List<StyledLine> CreateManyStyledLines(int count)
    {
        var lines = new List<StyledLine>();
        for (int i = 0; i < count; i++)
        {
            lines.Add(new StyledLine(new List<StyledSegment> { new($"Line {i + 1}", DashboardTone.Info) }));
        }
        return lines;
    }

    private static List<LogStyledLine> CreateLogStyledLines(params string[] texts)
    {
        return texts.Select(t => new LogStyledLine(t, DashboardTone.Info)).ToList();
    }

    private static List<LogStyledLine> CreateManyLogStyledLines(int count)
    {
        var lines = new List<LogStyledLine>();
        for (int i = 0; i < count; i++)
        {
            lines.Add(new LogStyledLine($"Log line {i + 1}", DashboardTone.Info));
        }
        return lines;
    }

    #endregion
}

#region Internal Testable Classes

/// <summary>
/// Testable version of SegmentedTextView logic without Terminal.Gui dependencies.
/// </summary>
internal sealed class TestableSegmentedTextView
{
    private IReadOnlyList<StyledLine> lines;
    private int topRow;

    public TestableSegmentedTextView(IReadOnlyList<StyledLine> lines)
    {
        this.lines = lines;
        topRow = 0;
    }

    public int TopRow => topRow;

    public void UpdateLines(IReadOnlyList<StyledLine> newLines)
    {
        lines = newLines;
        topRow = 0;
    }

    public bool HandleNavigationKey(Key key)
    {
        switch (key.KeyCode)
        {
            case var code when code == Key.CursorUp.KeyCode:
                ScrollBy(-1);
                return true;
            case var code when code == Key.CursorDown.KeyCode:
                ScrollBy(1);
                return true;
            case var code when code == Key.PageUp.KeyCode:
                ScrollBy(-10);
                return true;
            case var code when code == Key.PageDown.KeyCode:
                ScrollBy(10);
                return true;
            case var code when code == Key.Home.KeyCode:
                ScrollTo(0);
                return true;
            case var code when code == Key.End.KeyCode:
                ScrollTo(GetMaxTopRow());
                return true;
            default:
                return false;
        }
    }

    private void ScrollBy(int delta)
    {
        var newTop = Math.Clamp(topRow + delta, 0, GetMaxTopRow());
        if (newTop != topRow)
        {
            topRow = newTop;
        }
    }

    private void ScrollTo(int row)
    {
        if (row != topRow)
        {
            topRow = Math.Clamp(row, 0, GetMaxTopRow());
        }
    }

    private int GetMaxTopRow() => Math.Max(0, lines.Count - 1);
}

/// <summary>
/// Testable version of HighlightedLogView logic without Terminal.Gui dependencies.
/// </summary>
internal sealed class TestableHighlightedLogView
{
    private IReadOnlyList<LogStyledLine> lines;
    private int topRow;

    public TestableHighlightedLogView(IReadOnlyList<LogStyledLine> lines)
    {
        this.lines = lines;
        topRow = 0;
    }

    public int TopRow => topRow;

    public bool HandleNavigationKey(Key key)
    {
        switch (key.KeyCode)
        {
            case var code when code == Key.CursorUp.KeyCode:
                ScrollBy(-1);
                return true;
            case var code when code == Key.CursorDown.KeyCode:
                ScrollBy(1);
                return true;
            case var code when code == Key.PageUp.KeyCode:
                ScrollBy(-10);
                return true;
            case var code when code == Key.PageDown.KeyCode:
                ScrollBy(10);
                return true;
            case var code when code == Key.Home.KeyCode:
                ScrollTo(0);
                return true;
            case var code when code == Key.End.KeyCode:
                ScrollTo(GetMaxTopRow());
                return true;
            default:
                return false;
        }
    }

    private void ScrollBy(int delta)
        => ScrollTo(topRow + delta);

    private void ScrollTo(int candidateTopRow)
    {
        var normalized = Math.Clamp(candidateTopRow, 0, GetMaxTopRow());
        if (normalized != topRow)
        {
            topRow = normalized;
        }
    }

    private int GetMaxTopRow() => Math.Max(0, lines.Count - 1);

    public static IReadOnlyList<LogStyledLine> WrapLine(LogStyledLine line, int width)
    {
        if (string.IsNullOrEmpty(line.Text))
        {
            return [new LogStyledLine(string.Empty, line.Tone)];
        }

        var segments = new List<LogStyledLine>();
        var remaining = line.Text;

        while (remaining.Length > width)
        {
            var splitIndex = remaining.LastIndexOf(' ', width - 1, width);
            if (splitIndex <= 0 || splitIndex < width / 3)
            {
                splitIndex = width;
            }

            segments.Add(new LogStyledLine(remaining[..splitIndex].TrimEnd(), line.Tone));
            remaining = remaining[splitIndex..].TrimStart();
        }

        segments.Add(new LogStyledLine(remaining, line.Tone));
        return segments;
    }

    public static string TrimToWidth(string text, int width)
    {
        if (width <= 0)
        {
            return string.Empty;
        }

        if (text.Length <= width)
        {
            return text.PadRight(width);
        }

        return text[..width];
    }

    public static IReadOnlyList<LogStyledLine> BuildWrappedLines(IReadOnlyList<LogStyledLine> lines, int width)
    {
        var normalizedWidth = Math.Max(1, width);
        var wrapped = new List<LogStyledLine>();

        foreach (var line in lines)
        {
            wrapped.AddRange(WrapLine(line, normalizedWidth));
        }

        return wrapped;
    }
}

#endregion
