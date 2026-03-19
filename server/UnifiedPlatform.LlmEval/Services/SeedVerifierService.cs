using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class SeedVerifierService
    {
        private readonly GitWorktreeManager _git;
        private readonly PowerShellCommandRunner _commandRunner;

        public SeedVerifierService(GitWorktreeManager git, PowerShellCommandRunner commandRunner)
        {
            _git = git;
            _commandRunner = commandRunner;
        }

        public SeedVerificationSummary Verify(string repoRoot, string projectRoot, IEnumerable<TaskDefinition> tasks, string outputRoot, CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(outputRoot);
            var revision = _git.GetHeadRevision();
            var summary = new SeedVerificationSummary();

            var patchTasks = tasks.Where(x => string.Equals(x.Kind, "patch", StringComparison.OrdinalIgnoreCase)).ToList();

            for (var index = 0; index < patchTasks.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var task = patchTasks[index];
                var result = VerifyTask(repoRoot, projectRoot, task, index + 1, revision, outputRoot, cancellationToken);
                summary.Results.Add(result);
            }

            summary.VerifiedTasks = summary.Results.Count(x => x.Verified);
            summary.PassedTasks = summary.Results.Count(x => x.Passed);
            summary.SkippedTasks = summary.Results.Count(x => x.Skipped);
            return summary;
        }

        private SeedVerificationTaskResult VerifyTask(
            string repoRoot,
            string projectRoot,
            TaskDefinition task,
            int taskNumber,
            string revision,
            string outputRoot,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(task.CanonicalDirectory))
            {
                return new SeedVerificationTaskResult
                {
                    TaskId = task.Id,
                    Passed = true,
                    Verified = false,
                    Skipped = true,
                    Detail = "Skipped: no canonicalDirectory configured."
                };
            }

            var worktreeRoot = Path.Combine(outputRoot, "w", $"t{taskNumber}");
            var artifactRoot = Path.Combine(outputRoot, "artifacts", task.Id);
            var validatorWrapperPath = Path.Combine(projectRoot, "Scripts", "validators", "Invoke-ValidatorWrapper.ps1");
            Directory.CreateDirectory(artifactRoot);

            _git.CreateWorktree(worktreeRoot, revision);

            try
            {
                PatchTaskSupport.PrepareWorkspace(task, projectRoot, worktreeRoot);
                PatchTaskSupport.EnsureClientNodeModules(repoRoot, worktreeRoot);
                var brokenResults = PatchTaskSupport.RunValidators(
                    task,
                    worktreeRoot,
                    Path.Combine(artifactRoot, "broken"),
                    0,
                    validatorWrapperPath,
                    _commandRunner,
                    cancellationToken);

                if (brokenResults.Count == 0 || brokenResults.All(x => x.Passed))
                {
                    return new SeedVerificationTaskResult
                    {
                        TaskId = task.Id,
                        Passed = false,
                        Verified = true,
                        Detail = "Broken seed unexpectedly passed validators."
                    };
                }

                PatchTaskSupport.ApplyCanonicalFiles(task, projectRoot, worktreeRoot);
                var canonicalResults = PatchTaskSupport.RunValidators(
                    task,
                    worktreeRoot,
                    Path.Combine(artifactRoot, "canonical"),
                    0,
                    validatorWrapperPath,
                    _commandRunner,
                    cancellationToken);

                if (canonicalResults.Count == 0 || canonicalResults.Any(x => !x.Passed))
                {
                    return new SeedVerificationTaskResult
                    {
                        TaskId = task.Id,
                        Passed = false,
                        Verified = true,
                        Detail = "Canonical files failed validators."
                    };
                }

                return new SeedVerificationTaskResult
                {
                    TaskId = task.Id,
                    Passed = true,
                    Verified = true,
                    Detail = "Broken seed failed and canonical files passed."
                };
            }
            finally
            {
                _git.RemoveWorktree(worktreeRoot);
            }
        }
    }

    internal sealed class SeedVerificationSummary
    {
        public List<SeedVerificationTaskResult> Results { get; set; } = new();
        public int VerifiedTasks { get; set; }
        public int PassedTasks { get; set; }
        public int SkippedTasks { get; set; }
    }

    internal sealed class SeedVerificationTaskResult
    {
        public string TaskId { get; set; } = string.Empty;
        public bool Verified { get; set; }
        public bool Skipped { get; set; }
        public bool Passed { get; set; }
        public string Detail { get; set; } = string.Empty;
    }
}
