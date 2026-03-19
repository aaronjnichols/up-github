using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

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

            InvalidOperationException? lastError = null;

            for (var attempt = 1; attempt <= 5; attempt++)
            {
                try
                {
                    ResetAttributes(targetPath);
                    RunGit($"worktree remove --force \"{targetPath}\"");
                    return;
                }
                catch (InvalidOperationException ex)
                {
                    if (IsNotAWorkingTreeError(ex))
                    {
                        DeleteDirectoryContents(targetPath);
                        return;
                    }

                    lastError = ex;
                    Thread.Sleep(TimeSpan.FromMilliseconds(300 * attempt));
                }
            }

            try
            {
                DeleteDirectoryContents(targetPath);
                return;
            }
            catch
            {
            }

            throw new InvalidOperationException(
                $"Failed to remove worktree '{targetPath}' after multiple retries. {lastError?.Message}");
        }

        public void PruneWorktrees()
            => RunGit("worktree prune");

        public void DeleteDirectoryContents(string targetPath)
        {
            if (!Directory.Exists(targetPath))
            {
                return;
            }

            ResetAttributes(targetPath);

            foreach (var file in EnumerateFilesSafe(targetPath))
            {
                File.Delete(file);
            }

            foreach (var directory in EnumerateDirectoriesSafe(targetPath).OrderByDescending(path => path.Length))
            {
                Directory.Delete(directory, false);
            }

            Directory.Delete(targetPath, false);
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

        private static void ResetAttributes(string targetPath)
        {
            if (!Directory.Exists(targetPath))
            {
                return;
            }

            foreach (var directory in EnumerateDirectoriesSafe(targetPath).Prepend(targetPath))
            {
                var attributes = File.GetAttributes(directory);
                var normalizedAttributes = attributes.HasFlag(FileAttributes.ReparsePoint)
                    ? FileAttributes.Directory | FileAttributes.ReparsePoint
                    : FileAttributes.Directory;
                File.SetAttributes(directory, normalizedAttributes);
            }

            foreach (var file in EnumerateFilesSafe(targetPath))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
        }

        private static IEnumerable<string> EnumerateDirectoriesSafe(string rootPath)
        {
            var pending = new Stack<string>();
            pending.Push(rootPath);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                foreach (var directory in Directory.EnumerateDirectories(current))
                {
                    yield return directory;

                    var attributes = File.GetAttributes(directory);
                    if (!attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        pending.Push(directory);
                    }
                }
            }
        }

        private static IEnumerable<string> EnumerateFilesSafe(string rootPath)
        {
            var pending = new Stack<string>();
            pending.Push(rootPath);

            while (pending.Count > 0)
            {
                var current = pending.Pop();

                foreach (var file in Directory.EnumerateFiles(current))
                {
                    yield return file;
                }

                foreach (var directory in Directory.EnumerateDirectories(current))
                {
                    var attributes = File.GetAttributes(directory);
                    if (!attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        pending.Push(directory);
                    }
                }
            }
        }

        private static bool IsNotAWorkingTreeError(InvalidOperationException ex)
            => ex.Message.Contains("is not a working tree", StringComparison.OrdinalIgnoreCase);
    }
}
