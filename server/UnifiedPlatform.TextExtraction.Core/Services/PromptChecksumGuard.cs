using System.Security.Cryptography;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public static class PromptChecksumGuard
{
    public static readonly IReadOnlyDictionary<string, string> CanonicalHashes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["system_title_agent_json.md"] = "D302240250C482B5C5E94D90D24E2F91A0633BBDC30BBF97CC3E72CA30CEF962",
        ["system_title_agent_json_with_bboxes.md"] = "45A6F79BD26626F9C3797BCAF5E2E9957B3A0D8E808956633909F1EA5A0B4EBB",
        ["extract_runsheet_json.md"] = "B93FD942F969618E66E857D5E5631567FE2ADAE2556684534A16519FFE840986",
        ["extract_runsheet_json_with_bboxes.md"] = "DD4D97B6A65EE6B819F33E8C23346B31415A97982EBD6FB07B9E864514B55BFB"
    };

    public static IReadOnlyList<string> Validate(string runtimePromptDirectory, string canonicalPromptDirectory)
    {
        var failures = new List<string>();

        foreach (var (fileName, expectedHash) in CanonicalHashes)
        {
            var canonicalPath = Path.Combine(canonicalPromptDirectory, fileName);
            var runtimePath = Path.Combine(runtimePromptDirectory, fileName);

            if (!File.Exists(canonicalPath))
            {
                failures.Add($"Missing canonical prompt: {canonicalPath}");
                continue;
            }

            if (!File.Exists(runtimePath))
            {
                failures.Add($"Missing runtime prompt: {runtimePath}");
                continue;
            }

            var canonicalHash = ComputeHash(canonicalPath);
            if (!string.Equals(canonicalHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Canonical prompt hash drift: {fileName} expected={expectedHash} actual={canonicalHash}");
            }

            var runtimeHash = ComputeHash(runtimePath);
            if (!string.Equals(runtimeHash, expectedHash, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Runtime prompt hash drift: {fileName} expected={expectedHash} actual={runtimeHash}");
            }
        }

        return failures;
    }

    public static string ComputeHash(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(stream);
        return Convert.ToHexString(hash);
    }
}
