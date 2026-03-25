using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence.Services
{
    [TestClass]
    public class DueDiligenceAoiPreviewServiceTests
    {
        [TestMethod]
        public async Task PreviewAsync_WhenNeitherSourceIsProvided_ThrowsArgumentException()
        {
            var service = CreateService();

            try
            {
                await service.PreviewAsync(new DueDiligenceAoiPreviewRequest());
                Assert.Fail("Expected ArgumentException.");
            }
            catch (ArgumentException)
            {
            }
        }

        [TestMethod]
        public async Task PreviewAsync_WhenBothSourcesAreProvided_ThrowsArgumentException()
        {
            var service = CreateService();

            try
            {
                await service.PreviewAsync(new DueDiligenceAoiPreviewRequest
                {
                    UploadedFileAttachmentId = 7,
                    DrawnGeoJson = JsonDocument.Parse("""{"type":"Polygon"}""").RootElement.Clone()
                });
                Assert.Fail("Expected ArgumentException.");
            }
            catch (ArgumentException)
            {
            }
        }

        [TestMethod]
        public async Task PreviewAsync_WhenUploadedAttachmentIsProvided_ReturnsPreviewAndUsesSafeFileName()
        {
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.GetAttachment(17))
                .ReturnsAsync(new FileAttachmentViewModel
                {
                    Id = 17,
                    UniqueId = Guid.Parse("4c76e9c3-2034-4a30-b014-3a197bc3afdd"),
                    FileName = "attachment.geojson",
                    ContentType = "application/geo+json",
                    AzureUri = "https://example.test/attachment.geojson"
                });
            fileService.Setup(x => x.DownloadAttachment("duediligence", 17))
                .ReturnsAsync(new FileContent
                {
                    FileName = "attachment.geojson",
                    ContentType = "application/geo+json",
                    Bytes = Encoding.UTF8.GetBytes("""{"type":"FeatureCollection","features":[]}""")
                });

            var runner = new TestPythonScriptRunner();
            var service = CreateService(fileService.Object, runner);

            var preview = await service.PreviewAsync(new DueDiligenceAoiPreviewRequest
            {
                UploadedFileAttachmentId = 17,
                UploadedAttachmentUniqueId = "4c76e9c3-2034-4a30-b014-3a197bc3afdd",
                UploadedFileName = @"..\site boundary.geojson"
            });

            fileService.Verify(x => x.GetAttachment(17), Times.Once);
            fileService.Verify(x => x.DownloadAttachment("duediligence", 17), Times.Once);
            Assert.IsNotNull(runner.LastOptions);
            Assert.AreEqual("due_diligence_agent.cli.preview_aoi", runner.LastOptions!.ModuleName);
            Assert.IsTrue(runner.LastOptions.WorkingDirectory.EndsWith(@"server\UnifiedPlatform.Service\scripts\due_diligence_agent\src", StringComparison.OrdinalIgnoreCase));
            Assert.IsNotNull(runner.ParsedInputPath);
            Assert.AreEqual("site boundary.geojson", Path.GetFileName(runner.ParsedInputPath));
            Assert.AreEqual("upload", preview.Metadata.SourceMode);
            Assert.AreEqual(@"..\site boundary.geojson", preview.Metadata.SourceFileName);
            Assert.AreEqual(3, preview.Metadata.FeatureCount);
            Assert.IsTrue(preview.Metadata.WasPolygonized);
            Assert.AreEqual("Polygon", preview.Metadata.GeometryType);
            Assert.AreEqual(-112.1, preview.Bounds.West);
            Assert.AreEqual(1, preview.Warnings.Length);
            Assert.AreEqual("The uploaded boundary was polygonized to create a valid AOI.", preview.Warnings[0]);
        }

        [TestMethod]
        public async Task PreviewAsync_WhenUploadedAttachmentTokenDoesNotMatch_ThrowsInvalidOperationException()
        {
            var fileService = new Mock<IFileService>();
            fileService.Setup(x => x.GetAttachment(17))
                .ReturnsAsync(new FileAttachmentViewModel
                {
                    Id = 17,
                    UniqueId = Guid.Parse("4c76e9c3-2034-4a30-b014-3a197bc3afdd"),
                    FileName = "attachment.geojson",
                    ContentType = "application/geo+json",
                    AzureUri = "https://example.test/attachment.geojson"
                });

            var service = CreateService(fileService.Object);

            try
            {
                await service.PreviewAsync(new DueDiligenceAoiPreviewRequest
                {
                    UploadedFileAttachmentId = 17,
                    UploadedAttachmentUniqueId = "1be20cf3-c202-46d0-b4dd-45f1de0cb4a7",
                    UploadedFileName = "site.geojson"
                });
                Assert.Fail("Expected InvalidOperationException.");
            }
            catch (InvalidOperationException)
            {
            }
        }

        [TestMethod]
        public async Task PreviewAsync_WhenDrawnGeoJsonIsProvided_ReturnsPreview()
        {
            var runner = new TestPythonScriptRunner();
            var service = CreateService(runner: runner);

            var preview = await service.PreviewAsync(new DueDiligenceAoiPreviewRequest
            {
                DrawnGeoJson = JsonDocument.Parse(
                    """
                    {
                      "type": "Polygon",
                      "coordinates": [
                        [
                          [-112.10, 33.45],
                          [-112.08, 33.45],
                          [-112.08, 33.47],
                          [-112.10, 33.47],
                          [-112.10, 33.45]
                        ]
                      ]
                    }
                    """).RootElement.Clone()
            });

            Assert.IsNotNull(runner.LastOptions);
            var writtenGeoJson = JsonDocument.Parse(runner.LastInputContent).RootElement;
            Assert.AreEqual("FeatureCollection", writtenGeoJson.GetProperty("type").GetString());
            Assert.AreEqual(
                "Polygon",
                writtenGeoJson
                    .GetProperty("features")[0]
                    .GetProperty("geometry")
                    .GetProperty("type")
                    .GetString());
            Assert.AreEqual("draw", preview.Metadata.SourceMode);
            Assert.IsNull(preview.Metadata.SourceFileName);
            Assert.AreEqual(3, preview.Metadata.FeatureCount);
            Assert.IsTrue(preview.Metadata.WasPolygonized);
            Assert.AreEqual("Polygon", preview.Metadata.GeometryType);
        }

        [TestMethod]
        public async Task PreviewAsync_WhenDrawnFeatureCollectionIsProvided_PreservesFeatureCollection()
        {
            var runner = new TestPythonScriptRunner();
            var service = CreateService(runner: runner);

            var preview = await service.PreviewAsync(new DueDiligenceAoiPreviewRequest
            {
                DrawnGeoJson = JsonDocument.Parse(
                    """
                    {
                      "type": "FeatureCollection",
                      "features": [
                        {
                          "type": "Feature",
                          "properties": {
                            "label": "AOI"
                          },
                          "geometry": {
                            "type": "Polygon",
                            "coordinates": [
                              [
                                [-112.101, 33.451],
                                [-112.095, 33.451],
                                [-112.095, 33.456],
                                [-112.101, 33.456],
                                [-112.101, 33.451]
                              ]
                            ]
                          }
                        }
                      ]
                    }
                    """).RootElement.Clone()
            });

            Assert.AreEqual("draw", preview.Metadata.SourceMode);
            var writtenGeoJson = JsonDocument.Parse(runner.LastInputContent).RootElement;
            Assert.AreEqual("FeatureCollection", writtenGeoJson.GetProperty("type").GetString());
            Assert.AreEqual(
                "AOI",
                writtenGeoJson
                    .GetProperty("features")[0]
                    .GetProperty("properties")
                    .GetProperty("label")
                    .GetString());
        }

        [TestMethod]
        public async Task PreviewAsync_WhenDrawnGeometryTypeIsUnsupported_ThrowsInvalidOperationException()
        {
            var service = CreateService();

            try
            {
                await service.PreviewAsync(new DueDiligenceAoiPreviewRequest
                {
                    DrawnGeoJson = JsonDocument.Parse(
                        """
                        {
                          "type": "LineString",
                          "coordinates": [
                            [-112.10, 33.45],
                            [-112.08, 33.47]
                          ]
                        }
                        """).RootElement.Clone()
                });
                Assert.Fail("Expected InvalidOperationException.");
            }
            catch (InvalidOperationException ex)
            {
                StringAssert.Contains(ex.Message, "feature collection");
            }
        }

        private static DueDiligenceAoiPreviewService CreateService(
            IFileService? fileService = null,
            TestPythonScriptRunner? runner = null)
        {
            var hostEnvironment = new Mock<IHostEnvironment>();
            hostEnvironment.Setup(x => x.ContentRootPath).Returns(AppContext.BaseDirectory);

            var logger = new Mock<ILogger<DueDiligenceAoiPreviewService>>();
            return new DueDiligenceAoiPreviewService(
                runner ?? new TestPythonScriptRunner(),
                fileService ?? new Mock<IFileService>().Object,
                hostEnvironment.Object,
                logger.Object);
        }

        private sealed class TestPythonScriptRunner : IPythonScriptRunner
        {
            public PythonModuleOptions? LastOptions { get; private set; }
            public string? ParsedInputPath { get; private set; }
            public string? ParsedOutputDirectory { get; private set; }
            public string LastInputContent { get; private set; } = string.Empty;

            public string GetPythonPath() => "python";

            public string GetScriptPath(string scriptName) => scriptName;

            public Task<int> RunModuleAsync(PythonModuleOptions options)
            {
                LastOptions = options;
                ParsedInputPath = ExtractQuotedArgument(options.Arguments, 0);
                ParsedOutputDirectory = ExtractQuotedArgument(options.Arguments, 1);
                LastInputContent = File.ReadAllText(ParsedInputPath);

                Directory.CreateDirectory(ParsedOutputDirectory);
                File.WriteAllText(
                    Path.Combine(ParsedOutputDirectory, "aoi_bounds.json"),
                    """
                    {
                      "bounds": {
                        "minx": -112.1,
                        "miny": 33.3,
                        "maxx": -111.9,
                        "maxy": 33.4
                      },
                      "center": {
                        "longitude": -112.0,
                        "latitude": 33.35
                      },
                      "area_acres": 12.5,
                      "feature_count": 3,
                      "was_polygonized": true
                    }
                    """);
                File.WriteAllText(
                    Path.Combine(ParsedOutputDirectory, "normalized_aoi.geojson"),
                    """
                    {
                      "type": "Polygon",
                      "coordinates": [[[0, 0], [1, 0], [1, 1], [0, 0]]]
                    }
                    """);

                return Task.FromResult(0);
            }

            public Task<int> RunAsync(string pythonPath, string scriptPath, string arguments, Action<string> onOutput, Action<string> onError, CancellationToken stoppingToken)
                => Task.FromResult(0);

            public string GetWorkingDirectory() => AppContext.BaseDirectory;

            private static string ExtractQuotedArgument(string arguments, int index)
            {
                var searchStart = 0;
                for (var current = 0; current <= index; current++)
                {
                    var quoteStart = arguments.IndexOf('"', searchStart);
                    if (quoteStart < 0)
                    {
                        throw new InvalidOperationException("Missing quoted argument.");
                    }

                    var quoteEnd = arguments.IndexOf('"', quoteStart + 1);
                    if (quoteEnd < 0)
                    {
                        throw new InvalidOperationException("Missing closing quote.");
                    }

                    if (current == index)
                    {
                        return arguments.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
                    }

                    searchStart = quoteEnd + 1;
                }

                throw new InvalidOperationException("Missing quoted argument.");
            }
        }
    }
}
