using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenSearch.Client;
using Spectre.Console;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using Error = UnifiedPlatform.Common.Results.Error;
using Result = UnifiedPlatform.Common.Results.Result;

namespace UnifiedPlatform.ProjectLocator.Indexer.Services
{
    internal class IndexServiceOptions
    {
        public required ServerFolderExpandedViewModel ServerFolder { get; set; }
        public required IOpenSearchClient SearchClient { get; set; }
        public required bool IncludeFiles { get; set; }
        public required Logging.LogLevel LogLevel { get; set; }
    }

    internal class IndexService : IIndexService
    {
        private readonly Queue<IndexedFolder> _foldersQueue = new();
        private readonly Queue<IndexedFile> _filesQueue = new();

        public Result Index(IndexServiceOptions options)
        {
            if (!Directory.Exists(options.ServerFolder.AbsolutePath))
            {
                return Error.NotFound("Directory", options.ServerFolder.AbsolutePath);
            }

            try
            {
                ClearIndex(options.SearchClient, options.ServerFolder.IndexName);

                var indexResult = IndexFolder(
                    new DirectoryInfo(options.ServerFolder.AbsolutePath),
                    options.SearchClient,
                    options.ServerFolder,
                    options.IncludeFiles,
                    options.LogLevel);

                if (indexResult.IsFailure)
                {
                    return indexResult;
                }

                return CheckAndFlushQueues(options.SearchClient, options.ServerFolder.IndexName, forceFlush: true);
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message);
            }
        }

        private void ClearIndex(IOpenSearchClient client, string indexName)
        {
            var filesIndex = $"{indexName}-files";
            var foldersIndex = $"{indexName}-folders";

            if (client.Indices.Exists(filesIndex).Exists)
            {
                client.Indices.Delete(filesIndex);
            }

            if (client.Indices.Exists(foldersIndex).Exists)
            {
                client.Indices.Delete(foldersIndex);
            }
        }

        private Result CheckAndFlushQueues(IOpenSearchClient client, string indexName, bool forceFlush = false)
        {
            if ((forceFlush && _foldersQueue.Count > 0) || _foldersQueue.Count >= 5_000)
            {
                var foldersToIndex = _foldersQueue.ToList();
                var indexFoldersResponse = client.Bulk(b => b.Index($"{indexName}-folders").IndexMany(foldersToIndex, (descriptor, folder) => descriptor.Id(folder.Id)));

                if (!indexFoldersResponse.IsValid)
                {
                    var error = Error.Internal("Unable to index folders.");
                    AnsiConsole.MarkupLine($"[red]{error.Description}[/]");
                    AnsiConsole.WriteLine(indexFoldersResponse.DebugInformation);
                    return error;
                }

                _foldersQueue.Clear();
            }

            if ((forceFlush && _filesQueue.Count > 0) || _filesQueue.Count >= 5_000)
            {
                var filesToIndex = _filesQueue.ToList();
                var indexFilesResponse = client.Bulk(b => b.Index($"{indexName}-files").IndexMany(filesToIndex, (descriptor, file) => descriptor.Id(file.Id)));

                if (!indexFilesResponse.IsValid)
                {
                    var error = Error.Internal("Unable to index files.");
                    AnsiConsole.MarkupLine($"[red]{error.Description}[/]");
                    AnsiConsole.WriteLine(indexFilesResponse.DebugInformation);
                    return error;
                }

                _filesQueue.Clear();
            }

            return Result.Success();
        }

        private Result IndexFolder(DirectoryInfo directoryInfo, IOpenSearchClient client, ServerFolderExpandedViewModel serverFolder, bool includeFiles, Logging.LogLevel logLevel, string? parentFolderId = null)
        {
            try
            {
                var flushResult = CheckAndFlushQueues(client, serverFolder.IndexName);
                if (flushResult.IsFailure) return flushResult;

                if (logLevel == Logging.LogLevel.Trace)
                {
                    AnsiConsole.MarkupLine($"Indexing folder [blue]{Markup.Escape(directoryInfo.FullName)}[/]");
                }

                var folder = new IndexedFolder
                {
                    Id = Guid.NewGuid().ToString(),
                    ParentFolderId = parentFolderId,
                    Server = serverFolder.Server?.Name ?? "",
                    Name = directoryInfo.Name,
                    Path = directoryInfo.FullName.Replace(serverFolder.AbsolutePath, serverFolder.PathAlias),
                    CreationTimeUtc = new DateTimeOffset(directoryInfo.CreationTimeUtc).ToUnixTimeMilliseconds(),
                    LastAccessTimeUtc = new DateTimeOffset(directoryInfo.LastAccessTimeUtc).ToUnixTimeMilliseconds(),
                    LastWriteTimeUtc = new DateTimeOffset(directoryInfo.LastWriteTimeUtc).ToUnixTimeMilliseconds(),
                    IndexedTimeUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                };

                _foldersQueue.Enqueue(folder);

                if (includeFiles)
                {
                    var filesToIndex = directoryInfo.GetFiles().Select(x => new IndexedFile
                    {
                        Id = Guid.NewGuid().ToString(),
                        ParentFolderId = folder.Id,
                        Server = serverFolder.Server?.Name ?? "",
                        Name = x.Name,
                        Extension = x.Extension,
                        Path = x.FullName.Replace(serverFolder.AbsolutePath, serverFolder.PathAlias),
                        FileSize = x.Length,
                        CreationTimeUtc = new DateTimeOffset(x.CreationTimeUtc).ToUnixTimeMilliseconds(),
                        LastAccessTimeUtc = new DateTimeOffset(x.LastAccessTimeUtc).ToUnixTimeMilliseconds(),
                        LastWriteTimeUtc = new DateTimeOffset(x.LastWriteTimeUtc).ToUnixTimeMilliseconds(),
                        IndexedTimeUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    });

                    foreach (var file in filesToIndex)
                    {
                        _filesQueue.Enqueue(file);
                    }
                }

                foreach (var subFolder in directoryInfo.GetDirectories())
                {
                    var subResult = IndexFolder(subFolder, client, serverFolder, includeFiles, logLevel, folder.Id);
                    if (subResult.IsFailure) return subResult;
                }

                return Result.Success();
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
                return Error.Internal($"An unexpected error occurred trying to index {directoryInfo.FullName}: {ex.Message}");
            }
        }
    }
}
