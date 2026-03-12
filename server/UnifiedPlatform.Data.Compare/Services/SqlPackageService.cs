using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace UnifiedPlatform.Data.Compare.Services
{
    internal interface ISqlPackageService
    {
        Task<string> GenerateDeployReportAsync(
            string dacpacPath,
            string connectionString,
            IProgress<string> progress,
            CancellationToken cancellationToken = default);

        Task PublishAsync(
            string dacpacPath,
            string connectionString,
            IProgress<string> progress,
            CancellationToken cancellationToken = default);
    }

    internal sealed class SqlPackageService : ISqlPackageService
    {
        private const string ComparisonOptions = "/p:BlockOnPossibleDataLoss=False /p:TreatVerificationErrorsAsWarnings=True /p:GenerateSmartDefaults=True /p:IgnoreWhitespace=True /p:IgnoreAnsiNulls=True /p:IgnoreQuotedIdentifiers=True /p:IgnoreComments=True";

        public async Task<string> GenerateDeployReportAsync(
            string dacpacPath,
            string connectionString,
            IProgress<string> progress,
            CancellationToken cancellationToken = default)
        {
            var sqlPackage = FindSqlPackage();
            var reportPath = Path.Combine(Path.GetTempPath(), $"deploy-report-{Guid.NewGuid():N}.xml");

            progress.Report("Generating deployment report...");

            var args = BuildArgs(
                action: "DeployReport",
                dacpacPath: dacpacPath,
                connectionString: connectionString,
                extraArgs: $"/OutputPath:\"{reportPath}\" {ComparisonOptions}");

            await RunAsync(sqlPackage, args, cancellationToken);

            return reportPath;
        }

        public async Task PublishAsync(
            string dacpacPath,
            string connectionString,
            IProgress<string> progress,
            CancellationToken cancellationToken = default)
        {
            var sqlPackage = FindSqlPackage();

            progress.Report("Publishing schema changes...");

            var args = BuildArgs(
                action: "Publish",
                dacpacPath: dacpacPath,
                connectionString: connectionString,
                extraArgs: ComparisonOptions);

            await RunAsync(sqlPackage, args, cancellationToken);

            progress.Report("Publish complete.");
        }

        private static string BuildArgs(string action, string dacpacPath, string connectionString, string extraArgs)
        {
            return $"/Action:{action} /SourceFile:\"{dacpacPath}\" /TargetConnectionString:\"{connectionString}\" {extraArgs}";
        }

        private static async Task RunAsync(string executable, string args, CancellationToken cancellationToken)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = args,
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
                throw new InvalidOperationException($"SqlPackage failed (exit {process.ExitCode}):\n{detail.Trim()}");
            }
        }

        private static string FindSqlPackage()
        {
            var candidates = new[]
            {
                FindOnPath("sqlpackage.exe"),
                FindOnPath("sqlpackage"),
                TryDotnetToolPath("sqlpackage.exe"),
                TryDotnetToolPath("sqlpackage")
            };

            foreach (var candidate in candidates)
            {
                if (candidate is not null)
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException(
                "sqlpackage was not found.\n\n" +
                "Install it as a dotnet global tool:\n" +
                "  dotnet tool install -g microsoft.sqlpackage\n\n" +
                "Then restart your terminal and try again.");
        }

        private static string? FindOnPath(string executable)
        {
            var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (var dir in pathEnv.Split(Path.PathSeparator))
            {
                var full = Path.Combine(dir.Trim(), executable);
                if (File.Exists(full))
                {
                    return full;
                }
            }

            return null;
        }

        private static string? TryDotnetToolPath(string executable)
        {
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var toolPath = Path.Combine(userProfile, ".dotnet", "tools", executable);
            return File.Exists(toolPath) ? toolPath : null;
        }
    }
}
