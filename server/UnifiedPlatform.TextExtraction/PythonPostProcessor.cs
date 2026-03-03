using System.Diagnostics;
using System.Text;

internal static class PythonPostProcessor
{
    public static async Task<PythonPostProcessorResult> RunAsync(string pythonPath, string scriptPath, IReadOnlyList<string> arguments)
    {
        if (!File.Exists(scriptPath))
        {
            return new PythonPostProcessorResult(-1, string.Empty, $"Script not found: {scriptPath}");
        }

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        var startInfo = new ProcessStartInfo
        {
            FileName = pythonPath,
            Arguments = $"\"{scriptPath}\" {string.Join(" ", arguments)}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo };

        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                stdout.AppendLine(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                stderr.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync();

        return new PythonPostProcessorResult(process.ExitCode, stdout.ToString(), stderr.ToString());
    }
}

internal sealed record PythonPostProcessorResult(int ExitCode, string StandardOutput, string StandardError);
