using ClosedXML.Excel;
using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class VisionDatasetCompilerTests
{
    [TestMethod]
    public void Compile_GroupsDocumentsAndSortsImagesByPageNumber()
    {
        var root = CreateTempDirectory();
        try
        {
            var imageRoot = Path.Combine(root, "images");
            Directory.CreateDirectory(imageRoot);
            WriteTinyPng(Path.Combine(imageRoot, "doc-001-page-003.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-001-page-001.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-001-page-002.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-002-page-002.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-002-page-001.png"));

            var spreadsheetPath = Path.Combine(root, "title-research.xlsx");
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("TitleResearch");
                worksheet.Cell(1, 1).Value = "DocumentId";
                worksheet.Cell(1, 2).Value = "BookNumber";
                worksheet.Cell(1, 3).Value = "PageNumber";
                worksheet.Cell(1, 4).Value = "RecordingDate";
                worksheet.Cell(1, 5).Value = "InstrumentType";
                worksheet.Cell(1, 6).Value = "Grantors";
                worksheet.Cell(1, 7).Value = "Grantees";

                worksheet.Cell(2, 1).Value = "doc-001";
                worksheet.Cell(2, 2).Value = "123";
                worksheet.Cell(2, 3).Value = "456";
                worksheet.Cell(2, 4).Value = "1978-04-12";
                worksheet.Cell(2, 5).Value = "Warranty Deed";
                worksheet.Cell(2, 6).Value = "John Smith;Mary Smith";
                worksheet.Cell(2, 7).Value = "Acme Title Company LLC";

                worksheet.Cell(3, 1).Value = "doc-002";
                worksheet.Cell(3, 2).Value = "88";
                worksheet.Cell(3, 3).Value = "901";
                worksheet.Cell(3, 4).Value = "1986-11-03";
                worksheet.Cell(3, 5).Value = "Quit Claim Deed";
                worksheet.Cell(3, 6).Value = "Desert Holdings Inc.";
                worksheet.Cell(3, 7).Value = "Sun Valley Ranch LLC;Horizon Equity Partners";

                workbook.SaveAs(spreadsheetPath);
            }

            var benchmark = CreateBenchmark();
            var mapping = CreateMapping();
            var compiler = new VisionDatasetCompiler();
            var validator = new VisionBenchmarkValidationService(new VisionScoringService());

            var dataset = compiler.Compile(benchmark, mapping, spreadsheetPath, imageRoot);

            Assert.AreEqual(2, dataset.Cases.Count);
            CollectionAssert.AreEqual(
                new[] { "doc-001-page-001.png", "doc-001-page-002.png", "doc-001-page-003.png" },
                dataset.Cases.Single(item => item.CaseId == "doc-001").Images);
            CollectionAssert.AreEquivalent(
                new[] { "Sun Valley Ranch LLC", "Horizon Equity Partners" },
                dataset.Cases.Single(item => item.CaseId == "doc-002").Truth["grantees"]
                    .EnumerateArray()
                    .Select(item => item.GetString()!)
                    .ToArray());

            var validation = validator.Validate(benchmark, dataset, imageRoot);
            Assert.IsTrue(validation.Passed);
            Assert.AreEqual(100d, validation.SelfScore, 0.0001d);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Compile_WhenDocumentIdsOverlap_DoesNotCrossAssignImages()
    {
        var root = CreateTempDirectory();
        try
        {
            var imageRoot = Path.Combine(root, "images");
            Directory.CreateDirectory(imageRoot);
            WriteTinyPng(Path.Combine(imageRoot, "doc-01-page-001.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-01-page-002.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-010-page-001.png"));

            var spreadsheetPath = Path.Combine(root, "title-research.xlsx");
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("TitleResearch");
                worksheet.Cell(1, 1).Value = "DocumentId";
                worksheet.Cell(1, 2).Value = "BookNumber";
                worksheet.Cell(1, 3).Value = "PageNumber";
                worksheet.Cell(1, 4).Value = "RecordingDate";
                worksheet.Cell(1, 5).Value = "InstrumentType";
                worksheet.Cell(1, 6).Value = "Grantors";
                worksheet.Cell(1, 7).Value = "Grantees";

                worksheet.Cell(2, 1).Value = "doc-01";
                worksheet.Cell(2, 2).Value = "10";
                worksheet.Cell(2, 3).Value = "20";
                worksheet.Cell(2, 4).Value = "2024-01-01";
                worksheet.Cell(2, 5).Value = "Warranty Deed";
                worksheet.Cell(2, 6).Value = "Grantor A";
                worksheet.Cell(2, 7).Value = "Grantee A";

                worksheet.Cell(3, 1).Value = "doc-010";
                worksheet.Cell(3, 2).Value = "11";
                worksheet.Cell(3, 3).Value = "21";
                worksheet.Cell(3, 4).Value = "2024-01-02";
                worksheet.Cell(3, 5).Value = "Quit Claim Deed";
                worksheet.Cell(3, 6).Value = "Grantor B";
                worksheet.Cell(3, 7).Value = "Grantee B";

                workbook.SaveAs(spreadsheetPath);
            }

            var compiler = new VisionDatasetCompiler();
            var dataset = compiler.Compile(CreateBenchmark(), CreateMapping(), spreadsheetPath, imageRoot);

            CollectionAssert.AreEqual(
                new[] { "doc-01-page-001.png", "doc-01-page-002.png" },
                dataset.Cases.Single(item => item.CaseId == "doc-01").Images);
            CollectionAssert.AreEqual(
                new[] { "doc-010-page-001.png" },
                dataset.Cases.Single(item => item.CaseId == "doc-010").Images);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Compile_WhenImageColumnNumbersAreConfigured_UsesExplicitImageOrder()
    {
        var root = CreateTempDirectory();
        try
        {
            var imageRoot = Path.Combine(root, "images");
            Directory.CreateDirectory(imageRoot);
            WriteTinyPng(Path.Combine(imageRoot, "exact-page-001.png"));
            WriteTinyPng(Path.Combine(imageRoot, "exact-page-002.png"));
            WriteTinyPng(Path.Combine(imageRoot, "exact-page-003.png"));

            var spreadsheetPath = Path.Combine(root, "title-research.xlsx");
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("TitleResearch");
                worksheet.Cell(1, 1).Value = "DocumentId";
                worksheet.Cell(1, 2).Value = "Image1";
                worksheet.Cell(1, 3).Value = "Image2";
                worksheet.Cell(1, 4).Value = "Image3";
                worksheet.Cell(1, 5).Value = "BookNumber";
                worksheet.Cell(1, 6).Value = "PageNumber";
                worksheet.Cell(1, 7).Value = "RecordingDate";
                worksheet.Cell(1, 8).Value = "InstrumentType";
                worksheet.Cell(1, 9).Value = "Grantors";
                worksheet.Cell(1, 10).Value = "Grantees";

                worksheet.Cell(2, 1).Value = "doc-explicit";
                worksheet.Cell(2, 2).Value = "exact-page-001.png";
                worksheet.Cell(2, 3).Value = "exact-page-002.png";
                worksheet.Cell(2, 4).Value = "exact-page-003.png";
                worksheet.Cell(2, 5).Value = "123";
                worksheet.Cell(2, 6).Value = "456";
                worksheet.Cell(2, 7).Value = "1978-04-12";
                worksheet.Cell(2, 8).Value = "Warranty Deed";
                worksheet.Cell(2, 9).Value = "John Smith";
                worksheet.Cell(2, 10).Value = "Acme Title Company LLC";

                workbook.SaveAs(spreadsheetPath);
            }

            var mapping = CreateMapping();
            mapping.ImageKeyColumn = string.Empty;
            mapping.ImageColumns.Clear();
            mapping.ImageColumnNumbers = [2, 3, 4];

            var compiler = new VisionDatasetCompiler();
            var dataset = compiler.Compile(CreateBenchmark(), mapping, spreadsheetPath, imageRoot);

            CollectionAssert.AreEqual(
                new[] { "exact-page-001.png", "exact-page-002.png", "exact-page-003.png" },
                dataset.Cases.Single(item => item.CaseId == "doc-explicit").Images);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Compile_WhenHeaderRowContainsDuplicateBlanks_IgnoresThem()
    {
        var root = CreateTempDirectory();
        try
        {
            var imageRoot = Path.Combine(root, "images");
            Directory.CreateDirectory(imageRoot);
            WriteTinyPng(Path.Combine(imageRoot, "doc-blank-page-001.png"));
            WriteTinyPng(Path.Combine(imageRoot, "doc-blank-page-002.png"));

            var spreadsheetPath = Path.Combine(root, "title-research.xlsx");
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("TitleResearch");
                worksheet.Cell(1, 1).Value = "DocumentId";
                worksheet.Cell(1, 2).Value = "Image1";
                worksheet.Cell(1, 3).Value = string.Empty;
                worksheet.Cell(1, 4).Value = string.Empty;
                worksheet.Cell(1, 5).Value = "BookNumber";
                worksheet.Cell(1, 6).Value = "PageNumber";
                worksheet.Cell(1, 7).Value = "RecordingDate";
                worksheet.Cell(1, 8).Value = "InstrumentType";
                worksheet.Cell(1, 9).Value = "Grantors";
                worksheet.Cell(1, 10).Value = "Grantees";

                worksheet.Cell(2, 1).Value = "doc-blank";
                worksheet.Cell(2, 2).Value = "doc-blank-page-001.png";
                worksheet.Cell(2, 3).Value = "doc-blank-page-002.png";
                worksheet.Cell(2, 5).Value = "123";
                worksheet.Cell(2, 6).Value = "456";
                worksheet.Cell(2, 7).Value = "1978-04-12";
                worksheet.Cell(2, 8).Value = "Warranty Deed";
                worksheet.Cell(2, 9).Value = "John Smith";
                worksheet.Cell(2, 10).Value = "Acme Title Company LLC";

                workbook.SaveAs(spreadsheetPath);
            }

            var mapping = CreateMapping();
            mapping.ImageKeyColumn = string.Empty;
            mapping.ImageColumns.Clear();
            mapping.ImageColumnNumbers = [2, 3, 4];

            var compiler = new VisionDatasetCompiler();
            var dataset = compiler.Compile(CreateBenchmark(), mapping, spreadsheetPath, imageRoot);

            CollectionAssert.AreEqual(
                new[] { "doc-blank-page-001.png", "doc-blank-page-002.png" },
                dataset.Cases.Single(item => item.CaseId == "doc-blank").Images);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Compile_WhenSpreadsheetHasNoHeaderRow_UsesConfiguredColumnNumbersAndNormalizesDates()
    {
        var root = CreateTempDirectory();
        try
        {
            var imageRoot = Path.Combine(root, "images");
            Directory.CreateDirectory(imageRoot);
            WriteTinyPng(Path.Combine(imageRoot, "doc-no-header-page-001.png"));

            var spreadsheetPath = Path.Combine(root, "title-research.xlsx");
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("Runsheet");
                worksheet.Cell(1, 1).Value = "Warranty Deed";
                worksheet.Cell(1, 2).Value = "123";
                worksheet.Cell(1, 3).Value = "456";
                worksheet.Cell(1, 4).Value = new DateTime(1978, 4, 12);
                worksheet.Cell(1, 5).Value = "1986-11-03";
                worksheet.Cell(1, 6).Value = "John Smith";
                worksheet.Cell(1, 7).Value = "Acme Title Company LLC";
                worksheet.Cell(1, 8).Value = "doc-no-header-page-001.png";

                workbook.SaveAs(spreadsheetPath);
            }

            var benchmark = new VisionBenchmarkDefinition
            {
                BenchmarkId = "title-research-no-header",
                Title = "Title Research",
                Fields =
                [
                    new VisionFieldDefinition { Name = "instrumentType", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "bookNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                    new VisionFieldDefinition { Name = "pageNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                    new VisionFieldDefinition { Name = "documentDate", OutputType = "date", Matcher = "normalized-date", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "filingDate", OutputType = "date", Matcher = "normalized-date", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "grantor", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "grantee", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 }
                ]
            };
            var mapping = new VisionSpreadsheetMappingDefinition
            {
                BenchmarkId = "title-research-no-header",
                Worksheet = "Runsheet",
                HasHeaderRow = false,
                DocumentIdColumnNumber = 2,
                ImageColumnNumbers = [8],
                Fields = new Dictionary<string, VisionSpreadsheetFieldMapping>
                {
                    ["instrumentType"] = new() { ColumnNumber = 1 },
                    ["bookNumber"] = new() { ColumnNumber = 2 },
                    ["pageNumber"] = new() { ColumnNumber = 3 },
                    ["documentDate"] = new() { ColumnNumber = 4 },
                    ["filingDate"] = new() { ColumnNumber = 5 },
                    ["grantor"] = new() { ColumnNumber = 6 },
                    ["grantee"] = new() { ColumnNumber = 7 }
                }
            };

            var compiler = new VisionDatasetCompiler();
            var dataset = compiler.Compile(benchmark, mapping, spreadsheetPath, imageRoot);

            Assert.AreEqual(1, dataset.Cases.Count);
            Assert.AreEqual("123", dataset.Cases[0].CaseId);
            CollectionAssert.AreEqual(new[] { "doc-no-header-page-001.png" }, dataset.Cases[0].Images);
            Assert.AreEqual("1978-04-12", dataset.Cases[0].Truth["documentDate"].GetString());
            Assert.AreEqual("1986-11-03", dataset.Cases[0].Truth["filingDate"].GetString());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [TestMethod]
    public void Compile_WhenIgnoredDocumentIdsAreConfigured_SkipsMatchingRows()
    {
        var root = CreateTempDirectory();
        try
        {
            var imageRoot = Path.Combine(root, "images");
            Directory.CreateDirectory(imageRoot);
            WriteTinyPng(Path.Combine(imageRoot, "doc-kept-page-001.png"));

            var spreadsheetPath = Path.Combine(root, "title-research.xlsx");
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.AddWorksheet("Runsheet");
                worksheet.Cell(1, 1).Value = "Warranty Deed";
                worksheet.Cell(1, 2).Value = "123";
                worksheet.Cell(1, 3).Value = "456";
                worksheet.Cell(1, 4).Value = "doc-kept";
                worksheet.Cell(1, 5).Value = "1978-04-12";
                worksheet.Cell(1, 6).Value = "1986-11-03";
                worksheet.Cell(1, 7).Value = "John Smith";
                worksheet.Cell(1, 8).Value = "Acme Title Company LLC";
                worksheet.Cell(1, 9).Value = "doc-kept-page-001.png";

                worksheet.Cell(2, 1).Value = "Instrument";
                worksheet.Cell(2, 2).Value = "Book";
                worksheet.Cell(2, 3).Value = "Page";
                worksheet.Cell(2, 4).Value = "Reception";
                worksheet.Cell(2, 5).Value = "Document Date";
                worksheet.Cell(2, 6).Value = "Filing Date";
                worksheet.Cell(2, 7).Value = "Grantor";
                worksheet.Cell(2, 8).Value = "Grantee";
                worksheet.Cell(2, 9).Value = "PNG Links";

                workbook.SaveAs(spreadsheetPath);
            }

            var benchmark = new VisionBenchmarkDefinition
            {
                BenchmarkId = "title-research-ignore",
                Title = "Title Research",
                Fields =
                [
                    new VisionFieldDefinition { Name = "instrumentType", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "bookNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                    new VisionFieldDefinition { Name = "pageNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                    new VisionFieldDefinition { Name = "documentDate", OutputType = "date", Matcher = "normalized-date", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "filingDate", OutputType = "date", Matcher = "normalized-date", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "grantor", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 },
                    new VisionFieldDefinition { Name = "grantee", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim"], Weight = 1 }
                ]
            };
            var mapping = new VisionSpreadsheetMappingDefinition
            {
                BenchmarkId = "title-research-ignore",
                Worksheet = "Runsheet",
                HasHeaderRow = false,
                DocumentIdColumnNumber = 4,
                IgnoredDocumentIds = ["Reception"],
                ImageColumnNumbers = [9],
                Fields = new Dictionary<string, VisionSpreadsheetFieldMapping>
                {
                    ["instrumentType"] = new() { ColumnNumber = 1 },
                    ["bookNumber"] = new() { ColumnNumber = 2 },
                    ["pageNumber"] = new() { ColumnNumber = 3 },
                    ["documentDate"] = new() { ColumnNumber = 5 },
                    ["filingDate"] = new() { ColumnNumber = 6 },
                    ["grantor"] = new() { ColumnNumber = 7 },
                    ["grantee"] = new() { ColumnNumber = 8 }
                }
            };

            var compiler = new VisionDatasetCompiler();
            var dataset = compiler.Compile(benchmark, mapping, spreadsheetPath, imageRoot);

            Assert.AreEqual(1, dataset.Cases.Count);
            Assert.AreEqual("doc-kept", dataset.Cases[0].CaseId);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static VisionBenchmarkDefinition CreateBenchmark()
        => new()
        {
            BenchmarkId = "title-research-v1",
            Title = "Title Research",
            Fields =
            [
                new VisionFieldDefinition { Name = "bookNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                new VisionFieldDefinition { Name = "pageNumber", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "digits-only"], Weight = 1 },
                new VisionFieldDefinition { Name = "recordingDate", OutputType = "date", Matcher = "normalized-date", Normalizers = ["trim"], Weight = 1 },
                new VisionFieldDefinition { Name = "instrumentType", OutputType = "string", Matcher = "normalized-string", Normalizers = ["trim", "lowercase"], Weight = 1 },
                new VisionFieldDefinition { Name = "grantors", OutputType = "string[]", Matcher = "unordered-string-set-f1", Normalizers = ["trim", "lowercase"], Weight = 1 },
                new VisionFieldDefinition { Name = "grantees", OutputType = "string[]", Matcher = "unordered-string-set-f1", Normalizers = ["trim", "lowercase"], Weight = 1 }
            ]
        };

    private static VisionSpreadsheetMappingDefinition CreateMapping()
        => new()
        {
            BenchmarkId = "title-research-v1",
            Worksheet = "TitleResearch",
            DocumentIdColumn = "DocumentId",
            ImageKeyColumn = "DocumentId",
            ImageMatchMode = "prefix",
            Fields = new Dictionary<string, VisionSpreadsheetFieldMapping>
            {
                ["bookNumber"] = new() { Column = "BookNumber" },
                ["pageNumber"] = new() { Column = "PageNumber" },
                ["recordingDate"] = new() { Column = "RecordingDate" },
                ["instrumentType"] = new() { Column = "InstrumentType" },
                ["grantors"] = new() { Column = "Grantors", Delimiter = ";" },
                ["grantees"] = new() { Column = "Grantees", Delimiter = ";" }
            }
        };

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "llmeval-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void WriteTinyPng(string path)
        => File.WriteAllBytes(path, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO7Z5J8AAAAASUVORK5CYII="));
}
