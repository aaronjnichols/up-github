using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class CleanupService
    {
        private readonly GitWorktreeManager _git;

        public CleanupService(GitWorktreeManager git)
        {
            _git = git;
        }

        public CleanupSummary CleanupRunWorktrees(string runRoot, string? runId = null)
        {
            var summary = new CleanupSummary
            {
                RunRoot = runRoot
            };

            if (!Directory.Exists(runRoot))
            {
                _git.PruneWorktrees();
                return summary;
            }

            var runDirectories = string.IsNullOrWhiteSpace(runId)
                ? Directory.GetDirectories(runRoot)
                : new[] { Path.Combine(runRoot, runId) };

            foreach (var runDirectory in runDirectories.Where(Directory.Exists))
            {
                var worktreeRoot = Path.Combine(runDirectory, "w");
                if (Directory.Exists(worktreeRoot))
                {
                    foreach (var worktree in Directory.GetDirectories(worktreeRoot))
                    {
                        if (TryRemoveWorktree(worktree))
                        {
                            summary.RemovedWorktrees++;
                        }
                        else
                        {
                            summary.FailedRemovals++;
                            summary.Failures.Add(worktree);
                        }
                    }

                    if (!Directory.EnumerateFileSystemEntries(worktreeRoot).Any())
                    {
                        Directory.Delete(worktreeRoot, false);
                    }
                }

                if (!Directory.EnumerateFileSystemEntries(runDirectory).Any())
                {
                    Directory.Delete(runDirectory, false);
                    summary.RemovedRunDirectories++;
                }
            }

            _git.PruneWorktrees();
            return summary;
        }

        public CleanupSummary DeleteRuns(string runRoot, string? runId = null)
        {
            var summary = new CleanupSummary
            {
                RunRoot = runRoot
            };

            if (!Directory.Exists(runRoot))
            {
                _git.PruneWorktrees();
                return summary;
            }

            var runDirectories = string.IsNullOrWhiteSpace(runId)
                ? Directory.GetDirectories(runRoot)
                : new[] { Path.Combine(runRoot, runId) };

            foreach (var runDirectory in runDirectories.Where(Directory.Exists))
            {
                var worktreeRoot = Path.Combine(runDirectory, "w");
                if (Directory.Exists(worktreeRoot))
                {
                    foreach (var worktree in Directory.GetDirectories(worktreeRoot))
                    {
                        if (TryRemoveWorktree(worktree))
                        {
                            summary.RemovedWorktrees++;
                        }
                        else
                        {
                            summary.FailedRemovals++;
                            summary.Failures.Add(worktree);
                        }
                    }
                }

                if (summary.Failures.Any(path => path.StartsWith(runDirectory, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                try
                {
                    Directory.Delete(runDirectory, true);
                    summary.RemovedRunDirectories++;
                }
                catch
                {
                    summary.FailedRemovals++;
                    summary.Failures.Add(runDirectory);
                }
            }

            _git.PruneWorktrees();
            return summary;
        }

        public IReadOnlyList<SavedRunSummary> ListRuns(string runRoot)
        {
            if (!Directory.Exists(runRoot))
            {
                return Array.Empty<SavedRunSummary>();
            }

            return Directory.GetDirectories(runRoot)
                .Select(path =>
                {
                    var reportPath = Path.Combine(path, "reports", "report.json");
                    var worktreePath = Path.Combine(path, "w");
                    var lastWriteTime = new DirectoryInfo(path).LastWriteTimeUtc;
                    return new SavedRunSummary
                    {
                        RunId = Path.GetFileName(path),
                        HasReport = File.Exists(reportPath),
                        HasWorktrees = Directory.Exists(worktreePath) && Directory.EnumerateFileSystemEntries(worktreePath).Any(),
                        LastWriteTime = new DateTimeOffset(lastWriteTime, TimeSpan.Zero)
                    };
                })
                .OrderByDescending(x => x.LastWriteTime)
                .ToList();
        }

        private bool TryRemoveWorktree(string worktreePath)
        {
            try
            {
                _git.RemoveWorktree(worktreePath);
                return true;
            }
            catch
            {
                try
                {
                    _git.DeleteDirectoryContents(worktreePath);

                    if (Directory.Exists(worktreePath))
                    {
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    _ = ex;
                    return false;
                }

                return true;
            }
        }
    }
}
