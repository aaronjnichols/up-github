using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class RunRuntimeTracker
    {
        private readonly RunRuntimeState _state = new();

        public RunRuntimeState State => _state;

        public void Apply(RunEvent runEvent)
        {
            _state.LastUpdatedAt = runEvent.Timestamp;
            _state.RunStatus = runEvent.Status.HasValue ? runEvent.Status.Value.ToString().ToLowerInvariant() : ResolveRunStatus(runEvent);
            _state.RunDetail = string.IsNullOrWhiteSpace(runEvent.Detail) ? _state.RunDetail : runEvent.Detail;

            if (runEvent.EventType == RunEventType.RunStarted)
            {
                _state.RunId = runEvent.RunId;
                _state.Model = runEvent.Model;
                _state.Endpoint = runEvent.Detail;
                _state.StartedAt = runEvent.Timestamp;
                _state.TotalTasks = runEvent.TotalTasks;
                _state.Tasks = runEvent.TaskCatalog
                    .OrderBy(item => item.QueueIndex)
                    .Select(item => new TaskRuntimeState
                    {
                        TaskId = item.TaskId,
                        Title = item.Title,
                        Kind = item.Kind,
                        Category = item.Category,
                        Points = item.Points,
                        QueueIndex = item.QueueIndex,
                        Status = TaskRunStatus.Pending,
                        Stage = "pending",
                        Detail = "waiting to start",
                        LastUpdatedAt = runEvent.Timestamp
                    })
                    .ToList();
                Recalculate();
            }

            var task = FindTask(runEvent.TaskId);
            if (task is not null)
            {
                var promptArtifactPath = !string.IsNullOrWhiteSpace(runEvent.PromptArtifactPath)
                    ? runEvent.PromptArtifactPath
                    : runEvent.EventType == RunEventType.ModelRequestStarted
                        ? runEvent.ArtifactPath
                        : null;
                task.Attempt = Math.Max(task.Attempt, runEvent.Attempt);
                task.RepairRound = Math.Max(task.RepairRound, runEvent.RepairRound);
                task.Stage = string.IsNullOrWhiteSpace(runEvent.Stage) ? task.Stage : runEvent.Stage;
                task.Detail = string.IsNullOrWhiteSpace(runEvent.Detail) ? task.Detail : runEvent.Detail;
                task.LastUpdatedAt = runEvent.Timestamp;
                task.PromptPreview = string.IsNullOrWhiteSpace(runEvent.PromptPreview) ? task.PromptPreview : runEvent.PromptPreview;
                task.PromptArtifactPath = string.IsNullOrWhiteSpace(promptArtifactPath) ? task.PromptArtifactPath : promptArtifactPath;
                task.ResponsePreview = string.IsNullOrWhiteSpace(runEvent.ResponsePreview) ? task.ResponsePreview : runEvent.ResponsePreview;
                task.ValidatorPreview = string.IsNullOrWhiteSpace(runEvent.ValidatorPreview) ? task.ValidatorPreview : runEvent.ValidatorPreview;
                task.Score = runEvent.Score ?? task.Score;
                task.Passed = runEvent.Passed ?? task.Passed;
                task.ResponseArtifactPath = runEvent.EventType is RunEventType.ModelRequestCompleted or RunEventType.ModelResponseRejected
                    ? runEvent.ArtifactPath ?? task.ResponseArtifactPath
                    : task.ResponseArtifactPath;
                task.ValidatorArtifactPath = runEvent.EventType == RunEventType.ValidatorCompleted
                    ? runEvent.ArtifactPath ?? task.ValidatorArtifactPath
                    : task.ValidatorArtifactPath;

                if (runEvent.Status.HasValue)
                {
                    task.Status = runEvent.Status.Value;
                }

                if (task.StartedAt is null && runEvent.EventType != RunEventType.TaskQueued)
                {
                    task.StartedAt = runEvent.Timestamp;
                }

                if (runEvent.Status is TaskRunStatus.Passed or TaskRunStatus.Failed or TaskRunStatus.Cancelled)
                {
                    task.CompletedAt = runEvent.Timestamp;
                }

                if (runEvent.Request is not null)
                {
                    task.LastRequest = runEvent.Request;
                }

                if (runEvent.Validator is not null)
                {
                    task.LastValidator = runEvent.Validator;
                }
            }

            if (runEvent.Request is not null)
            {
                _state.RequestCount++;
                _state.TotalPromptTokens += runEvent.Request.PromptTokens;
                _state.TotalCompletionTokens += runEvent.Request.CompletionTokens;
                _state.TotalTokens += runEvent.Request.TotalTokens;
                _state.PeakTokensPerSecond = Math.Max(_state.PeakTokensPerSecond, runEvent.Request.TokensPerSecond);
            }

            _state.Events.Add(runEvent);
            if (_state.Events.Count > 200)
            {
                _state.Events.RemoveRange(0, _state.Events.Count - 200);
            }

            Recalculate();
        }

        public RuntimeSummary ToSummary()
        {
            var finishedAt = _state.LastUpdatedAt == default ? DateTimeOffset.Now : _state.LastUpdatedAt;
            return new RuntimeSummary
            {
                RunId = _state.RunId,
                Model = _state.Model,
                Endpoint = _state.Endpoint,
                StartedAt = _state.StartedAt,
                FinishedAt = finishedAt,
                RunStatus = _state.RunStatus,
                TotalTasks = _state.TotalTasks,
                PassedTasks = _state.PassedTasks,
                FailedTasks = _state.FailedTasks,
                RequestCount = _state.RequestCount,
                AverageRequestLatencySeconds = _state.AverageRequestLatencySeconds,
                AverageTokensPerSecond = _state.AverageTokensPerSecond,
                PeakTokensPerSecond = _state.PeakTokensPerSecond,
                TotalPromptTokens = _state.TotalPromptTokens,
                TotalCompletionTokens = _state.TotalCompletionTokens,
                TotalTokens = _state.TotalTokens,
                Tasks = _state.Tasks
                    .OrderBy(task => task.QueueIndex)
                    .Select(task => new TaskRuntimeSummary
                    {
                        TaskId = task.TaskId,
                        Title = task.Title,
                        Kind = task.Kind,
                        Category = task.Category,
                        Status = task.Status,
                        Attempt = task.Attempt,
                        RepairRound = task.RepairRound,
                        Score = task.Score,
                        Passed = task.Passed,
                        ElapsedSeconds = Math.Round(((task.CompletedAt ?? task.LastUpdatedAt) - (task.StartedAt ?? task.LastUpdatedAt)).TotalSeconds, 2),
                        TokensPerSecond = task.LastRequest?.TokensPerSecond,
                        Detail = task.Detail
                    })
                    .ToList()
            };
        }

        private TaskRuntimeState? FindTask(string? taskId)
            => string.IsNullOrWhiteSpace(taskId)
                ? null
                : _state.Tasks.FirstOrDefault(task => string.Equals(task.TaskId, taskId, StringComparison.OrdinalIgnoreCase));

        private void Recalculate()
        {
            _state.CompletedTasks = _state.Tasks.Count(task => task.Status is TaskRunStatus.Passed or TaskRunStatus.Failed or TaskRunStatus.Cancelled);
            _state.PassedTasks = _state.Tasks.Count(task => task.Status == TaskRunStatus.Passed);
            _state.FailedTasks = _state.Tasks.Count(task => task.Status == TaskRunStatus.Failed);
            _state.PendingTasks = _state.Tasks.Count(task => task.Status is TaskRunStatus.Pending or TaskRunStatus.Queued);
            _state.ActiveTasks = _state.Tasks.Count(task => task.Status is TaskRunStatus.Preparing or TaskRunStatus.Prompting or TaskRunStatus.Validating or TaskRunStatus.Repairing or TaskRunStatus.Cleaning);

            var requests = _state.Tasks
                .Where(task => task.LastRequest is not null)
                .Select(task => task.LastRequest!)
                .ToList();

            _state.AverageTokensPerSecond = requests.Count == 0 ? 0 : Math.Round(requests.Average(request => request.TokensPerSecond), 2);
            _state.AverageRequestLatencySeconds = requests.Count == 0 ? 0 : Math.Round(requests.Average(request => request.LatencySeconds), 2);

            var completedDurations = _state.Tasks
                .Where(task => task.StartedAt.HasValue && task.CompletedAt.HasValue)
                .Select(task => (task.CompletedAt!.Value - task.StartedAt!.Value).TotalSeconds)
                .ToList();
            var remaining = _state.Tasks.Count - _state.CompletedTasks;
            _state.EstimatedSecondsRemaining = completedDurations.Count == 0 || remaining <= 0
                ? 0
                : Math.Round(completedDurations.Average() * remaining, 1);

            if (string.IsNullOrWhiteSpace(_state.Endpoint))
            {
                var endpointEvent = _state.Events.FirstOrDefault(runEvent => runEvent.EventType == RunEventType.RunStarted);
                if (endpointEvent is not null)
                {
                    _state.Endpoint = endpointEvent.Detail;
                }
            }
        }

        private static string ResolveRunStatus(RunEvent runEvent)
            => runEvent.EventType switch
            {
                RunEventType.RunCompleted => "completed",
                RunEventType.RunFailed => "failed",
                RunEventType.RunCancelled => "cancelled",
                _ => "running"
            };
    }
}
