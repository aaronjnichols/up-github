using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnifiedPlatform.Data.Compare.Models;

namespace UnifiedPlatform.Data.Compare.Services
{
    internal interface IDacpacBuilder
    {
        Task<string> BuildAsync(IProgress<string> progress, CancellationToken cancellationToken = default);
    }

    internal sealed class DacpacBuilder : IDacpacBuilder
    {
        private readonly AppSettings _settings;

        public DacpacBuilder(AppSettings settings)
        {
            _settings = settings;
        }

        public async Task<string> BuildAsync(IProgress<string> progress, CancellationToken cancellationToken = default)
        {
            var sqlProjPath = ResolveSqlProjPath();

            if (!File.Exists(sqlProjPath))
            {
                throw new FileNotFoundException($"SQL project not found at: {sqlProjPath}");
            }

            var projectDir = Path.GetDirectoryName(sqlProjPath)!;
            var projectName = Path.GetFileNameWithoutExtension(sqlProjPath);
            var dacpacPath = Path.Combine(projectDir, "bin", "Debug", $"{projectName}.dacpac");

            progress.Report($"Building {projectName}.sqlproj...");

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"build \"{sqlProjPath}\" --configuration Debug --nologo -v minimal",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

            await process.WaitForExitAsync(cancellationToken);

            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode != 0)
            {
                var detail = string.IsNullOrWhiteSpace(error) ? output : error;
                throw new InvalidOperationException($"dotnet build failed (exit {process.ExitCode}):\n{detail.Trim()}");
            }

            if (!File.Exists(dacpacPath))
            {
                throw new FileNotFoundException($"DACPAC was not produced at expected path: {dacpacPath}");
            }

            progress.Report($"DACPAC built: {dacpacPath}");
            return dacpacPath;
        }

        private string ResolveSqlProjPath()
        {
            var path = _settings.DataProject.SqlProjPath;

            if (Path.IsPathRooted(path))
            {
                return path;
            }

            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir is not null)
            {
                var candidate = Path.GetFullPath(Path.Combine(dir.FullName, path));
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, path));
        }
    }
}
