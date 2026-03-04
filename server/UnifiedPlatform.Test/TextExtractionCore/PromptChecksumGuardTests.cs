using UnifiedPlatform.TextExtraction.Core.Services;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class PromptChecksumGuardTests
{
    [TestMethod]
    public void Validate_CurrentPrompts_MatchCanonicalHashes()
    {
        var serverRoot = FindServerRoot();
        var canonicalPromptDirectory = Path.Combine(serverRoot, "UnifiedPlatform.TextExtraction.Core", "prompts");
        var runtimePromptDirectory = Path.Combine(serverRoot, "UnifiedPlatform.TextExtraction", "prompts");

        var failures = PromptChecksumGuard.Validate(runtimePromptDirectory, canonicalPromptDirectory);

        Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
    }

    [TestMethod]
    public void Validate_RuntimePromptDrift_IsReported()
    {
        var serverRoot = FindServerRoot();
        var canonicalPromptDirectory = Path.Combine(serverRoot, "UnifiedPlatform.TextExtraction.Core", "prompts");
        var tempRuntimeDirectory = Path.Combine(Path.GetTempPath(), "up-prompt-drift-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(tempRuntimeDirectory);
        try
        {
            foreach (var sourcePath in Directory.EnumerateFiles(canonicalPromptDirectory, "*.md", SearchOption.TopDirectoryOnly))
            {
                var destinationPath = Path.Combine(tempRuntimeDirectory, Path.GetFileName(sourcePath));
                File.Copy(sourcePath, destinationPath, overwrite: true);
            }

            var driftedPath = Path.Combine(tempRuntimeDirectory, "extract_runsheet_json.md");
            File.AppendAllText(driftedPath, Environment.NewLine + "drift-check");

            var failures = PromptChecksumGuard.Validate(tempRuntimeDirectory, canonicalPromptDirectory);

            Assert.IsTrue(
                failures.Any(failure => failure.StartsWith("Runtime prompt hash drift: extract_runsheet_json.md", StringComparison.Ordinal)),
                string.Join(Environment.NewLine, failures));
        }
        finally
        {
            if (Directory.Exists(tempRuntimeDirectory))
            {
                Directory.Delete(tempRuntimeDirectory, recursive: true);
            }
        }
    }

    private static string FindServerRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, "UnifiedPlatform.TextExtraction.Core")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate server root from test runtime directory.");
    }
}
