using System;
using System.Diagnostics;
using System.IO;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class GitWorktreeManager
    {
        private readonly string _repoRoot;

        public GitWorktreeManager(string repoRoot)
        {
            _repoRoot = repoRoot;
        }

        public string GetHeadRevision()
            => RunGit("rev-parse HEAD").Trim();

        public string CreateWorktree(string targetPath, string revision)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            RunGit($"worktree add --detach \"{targetPath}\" {revision}");
            return targetPath;
        }

        public void RemoveWorktree(string targetPath)
        {
            if (!Directory.Exists(targetPath))
            {
                return;
            }

            RunGit($"worktree remove --force \"{targetPath}\"");
        }

        private string RunGit(string arguments)
        {
            var startInfo = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = _repoRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start git.");
            var standardOutput = process.StandardOutput.ReadToEnd();
            var standardError = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"git {arguments} failed with exit code {process.ExitCode}: {standardError}");
            }

            return standardOutput;
        }
    }
}
