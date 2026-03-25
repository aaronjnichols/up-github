using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DueDiligence
{
    [TestClass]
    public class DueDiligenceMappingsTests
    {
        [TestMethod]
        public void ToViewModel_WhenRequestHasDeletedFilesAndOutputs_FiltersAndOrdersCollections()
        {
            var request = new DueDiligenceReportRequest
            {
                Id = 42,
                ProjectName = "Project",
                ProjectNumber = "P-001",
                CompanyName = "Company",
                DrawnBy = "JD",
                LogoUrl = "https://example.test/logo.png",
                MapScale = 100,
                IncludeReport = true,
                Status = "COMPLETE",
                CreatedUtc = 1000,
                CreatedBy = "creator",
                ModifiedUtc = 2000,
                ModifiedBy = "modifier",
                ProcessingStartedUtc = 3000,
                ProcessingCompletedUtc = 4000,
                DueDiligenceReportRequestFiles =
                [
                    new DueDiligenceReportRequestFile
                    {
                        Id = 3,
                        ReportRequestId = 42,
                        FileName = "z.pdf",
                        FileType = "pdf",
                        FileSize = 30,
                        FileUrl = "https://example.test/z.pdf",
                        CreatedUtc = 100,
                        CreatedBy = "creator",
                        ModifiedUtc = 100,
                        ModifiedBy = "creator",
                        IsDeleted = false
                    },
                    new DueDiligenceReportRequestFile
                    {
                        Id = 1,
                        ReportRequestId = 42,
                        FileName = "a.pdf",
                        FileType = "pdf",
                        FileSize = 10,
                        FileUrl = "https://example.test/a.pdf",
                        CreatedUtc = 100,
                        CreatedBy = "creator",
                        ModifiedUtc = 100,
                        ModifiedBy = "creator",
                        IsDeleted = false
                    },
                    new DueDiligenceReportRequestFile
                    {
                        Id = 2,
                        ReportRequestId = 42,
                        FileName = "b.pdf",
                        FileType = "pdf",
                        FileSize = 20,
                        FileUrl = "https://example.test/b.pdf",
                        CreatedUtc = 100,
                        CreatedBy = "creator",
                        ModifiedUtc = 100,
                        ModifiedBy = "creator",
                        IsDeleted = true
                    }
                ],
                DueDiligenceReportRequestOutputs =
                [
                    new DueDiligenceReportRequestOutput
                    {
                        Id = 11,
                        ReportRequestId = 42,
                        FileName = "older.pdf",
                        FileType = "pdf",
                        FileSize = 110,
                        FileUrl = "https://example.test/older.pdf",
                        CreatedUtc = 5000,
                        CreatedBy = "creator",
                        ModifiedUtc = 5000,
                        ModifiedBy = "creator",
                        IsDeleted = false
                    },
                    new DueDiligenceReportRequestOutput
                    {
                        Id = 10,
                        ReportRequestId = 42,
                        FileName = "newer.pdf",
                        FileType = "pdf",
                        FileSize = 120,
                        FileUrl = "https://example.test/newer.pdf",
                        CreatedUtc = 6000,
                        CreatedBy = "creator",
                        ModifiedUtc = 6000,
                        ModifiedBy = "creator",
                        IsDeleted = false
                    },
                    new DueDiligenceReportRequestOutput
                    {
                        Id = 12,
                        ReportRequestId = 42,
                        FileName = "deleted.pdf",
                        FileType = "pdf",
                        FileSize = 130,
                        FileUrl = "https://example.test/deleted.pdf",
                        CreatedUtc = 7000,
                        CreatedBy = "creator",
                        ModifiedUtc = 7000,
                        ModifiedBy = "creator",
                        IsDeleted = true
                    }
                ]
            };

            var viewModel = DueDiligenceMappings.ToViewModel(request);

            Assert.AreEqual(42, viewModel.Id);
            Assert.AreEqual("COMPLETE", viewModel.Status);
            Assert.AreEqual(2, viewModel.Files.Count);
            Assert.AreEqual(1, viewModel.Files[0].Id);
            Assert.AreEqual("a.pdf", viewModel.Files[0].FileName);
            Assert.AreEqual(3, viewModel.Files[1].Id);
            Assert.AreEqual("z.pdf", viewModel.Files[1].FileName);
            Assert.AreEqual(2, viewModel.Outputs.Count);
            Assert.AreEqual(10, viewModel.Outputs[0].Id);
            Assert.AreEqual("newer.pdf", viewModel.Outputs[0].FileName);
            Assert.AreEqual(11, viewModel.Outputs[1].Id);
            Assert.AreEqual("older.pdf", viewModel.Outputs[1].FileName);
            Assert.AreEqual(3000, viewModel.ProcessingStartedUtc);
            Assert.AreEqual(4000, viewModel.ProcessingCompletedUtc);
        }

        [TestMethod]
        public void ToViewModel_WhenOutputMapsDirectly_PreservesFields()
        {
            var output = new DueDiligenceReportRequestOutput
            {
                Id = 7,
                ReportRequestId = 42,
                FileName = "analysis.zip",
                FileType = "zip",
                FileSize = 1234,
                FileUrl = "https://example.test/analysis.zip",
                CreatedUtc = 111,
                CreatedBy = "creator",
                ModifiedUtc = 222,
                ModifiedBy = "modifier",
                IsDeleted = false
            };

            var viewModel = DueDiligenceMappings.ToViewModel(output);

            Assert.AreEqual(7, viewModel.Id);
            Assert.AreEqual(42, viewModel.ReportRequestId);
            Assert.AreEqual("analysis.zip", viewModel.FileName);
            Assert.AreEqual("zip", viewModel.FileType);
            Assert.AreEqual(1234, viewModel.FileSize);
            Assert.AreEqual("https://example.test/analysis.zip", viewModel.FileUrl);
            Assert.AreEqual(111, viewModel.CreatedUtc);
            Assert.AreEqual("creator", viewModel.CreatedBy);
            Assert.AreEqual(222, viewModel.ModifiedUtc);
            Assert.AreEqual("modifier", viewModel.ModifiedBy);
        }
    }
}
