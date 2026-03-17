using System;
using System.IO;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class TaskSuiteLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public TaskSuiteDefinition Load(string suitePath)
        {
            if (!File.Exists(suitePath))
            {
                throw new FileNotFoundException($"Could not find suite file: {suitePath}");
            }

            var content = File.ReadAllText(suitePath);
            var suite = JsonSerializer.Deserialize<TaskSuiteDefinition>(content, JsonOptions);
            if (suite is null)
            {
                throw new InvalidOperationException($"Failed to deserialize suite file: {suitePath}");
            }

            return suite;
        }
    }
}
