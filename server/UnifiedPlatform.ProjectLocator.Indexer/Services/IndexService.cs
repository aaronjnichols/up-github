using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenSearch.Client;
using Spectre.Console;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;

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
        private Queue<IndexedFolder> _foldersQueue = new();
        private Queue<IndexedFile> _filesQueue = new();

        public void Index(IndexServiceOptions options)
        {
            if (!Directory.Exists(options.ServerFolder.AbsolutePath))
                throw new DirectoryNotFoundException($"{options.ServerFolder.AbsolutePath} does not exist. Unable to index.");

            ClearIndex(options.SearchClient, options.ServerFolder.IndexName);

            IndexFolder(new DirectoryInfo(options.ServerFolder.AbsolutePath), options.SearchClient, options.ServerFolder, options.IncludeFiles, options.LogLevel);
            CheckAndFlushQueues(options.SearchClient, options.ServerFolder.IndexName, forceFlush: true);
        }


        private void ClearIndex(IOpenSearchClient client, string indexName)
        {
            var filesIndex = $"{indexName}-files";
            var foldersIndex = $"{indexName}-folders";
            var filesExistsResult = client.Indices.Exists(filesIndex);
            var foldersExistsResult = client.Indices.Exists(foldersIndex);

            if (filesExistsResult.Exists)
            {
                client.Indices.Delete(filesIndex);
            }

            if (filesExistsResult.Exists)
            {
                client.Indices.Delete(foldersIndex);
            }
        }

        private void CheckAndFlushQueues(IOpenSearchClient client, string indexName, bool forceFlush = false)
        {
            if ((forceFlush && _foldersQueue.Count > 0) || _foldersQueue.Count >= 5_000)
            {
                var foldersToIndex = _foldersQueue.ToList();
                var indexFoldersResponse = client.Bulk(b => b.Index($"{indexName}-folders").IndexMany(foldersToIndex, (descriptor, folder) => descriptor.Id(folder.Id)));

                if (!indexFoldersResponse.IsValid)
                {
                    AnsiConsole.MarkupLine($"Unable to index folders.");
                    AnsiConsole.WriteLine(indexFoldersResponse.DebugInformation);
                }

                _foldersQueue.Clear();
            }

            if ((forceFlush && _filesQueue.Count > 0) || _filesQueue.Count >= 5_000)
            {
                var filesToIndex = _filesQueue.ToList();
                var indexFilesResponse = client.Bulk(b => b.Index($"{indexName}-files").IndexMany(filesToIndex, (descriptor, file) => descriptor.Id(file.Id)));

                if (!indexFilesResponse.IsValid)
                {
                    AnsiConsole.MarkupLine($"Unable to index files.");
                    AnsiConsole.WriteLine(indexFilesResponse.DebugInformation);
                }

                _filesQueue.Clear();
            }
        }

        private void IndexFolder(DirectoryInfo directoryInfo, IOpenSearchClient client, ServerFolderExpandedViewModel serverFolder, bool includeFiles, Logging.LogLevel logLevel, string? parentFolderId = null)
        {
            try
            {
                CheckAndFlushQueues(client, serverFolder.IndexName);

                if (logLevel == Logging.LogLevel.Trace)
                    AnsiConsole.MarkupLine($"Indexing folder [blue]{Markup.Escape(directoryInfo.FullName)}[/]");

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

                    if (filesToIndex.Any())
                    {
                        foreach (var file in filesToIndex)
                        {
                            _filesQueue.Enqueue(file);
                        }
                    }
                }

                foreach (var subFolder in directoryInfo.GetDirectories())
                {
                    IndexFolder(subFolder, client, serverFolder, includeFiles, logLevel, folder.Id);
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
                AnsiConsole.MarkupLine($"An unexpected error occurred trying to index [blue]{Markup.Escape(directoryInfo.FullName)}[/]");
            }
        }
    }
}
