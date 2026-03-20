using System;
using System.IO;
using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class VisionBenchmarkLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };

        public VisionBenchmarkDefinition LoadBenchmark(string path)
            => LoadFile<VisionBenchmarkDefinition>(path, "benchmark");

        public VisionDatasetManifest LoadDataset(string path)
            => LoadFile<VisionDatasetManifest>(path, "dataset");

        public VisionSpreadsheetMappingDefinition LoadMapping(string path)
            => LoadFile<VisionSpreadsheetMappingDefinition>(path, "mapping");

        public void SaveDataset(string path, VisionDatasetManifest dataset)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(dataset, JsonOptions));
        }

        private static T LoadFile<T>(string path, string kind)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Could not find {kind} file: {path}");
            }

            var value = JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions);
            if (value is null)
            {
                throw new InvalidOperationException($"Failed to deserialize {kind} file: {path}");
            }

            return value;
        }
    }
}
