using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Test.TestUtils;
using UnifiedPlatform.WebApi.Modules.DataDashboard;
using UnifiedPlatform.WebApi.Modules.DataDashboard.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.Test.WebApi.DataDashboard.Endpoints
{
    [TestClass]
    public class CategoriesEndpointsTests
    {
        private Mock<ICategoriesService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<ICategoriesService>();
        }

        [TestMethod]
        public async Task GetAllCategoriesAsync_WhenCategoriesExist_ReturnsOkWithCategories()
        {
            var categories = new List<DataDashboardCategory>
            {
                new()
                {
                    Id = 1,
                    Name = "Environmental",
                    ApplicationCode = "APP1",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    Name = "Social",
                    ApplicationCode = "APP1",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCategories(null)).ReturnsAsync(categories);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetAllCategoriesAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CategoryViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(categories.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Environmental", viewModels[0].Name);
            Assert.AreEqual("Social", viewModels[1].Name);
        }

        [TestMethod]
        public async Task GetAllCategoriesAsync_WhenNoCategoriesExist_ReturnsOkWithEmptyList()
        {
            var categories = new List<DataDashboardCategory>();

            _mockService.Setup(x => x.GetAllCategories(null)).ReturnsAsync(categories);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetAllCategoriesAsync",
                (string?)null,
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CategoryViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllCategoriesAsync_WhenServiceThrows_ReturnsOkWithEmptyList()
        {
            _mockService.Setup(x => x.GetAllCategories(null))
                .ThrowsAsync(new InvalidOperationException("Database error"));

            try
            {
                await EndpointTestHelper.InvokeEndpointAsync(
                    typeof(CategoriesEndpoints),
                    "GetAllCategoriesAsync",
                    (string?)null,
                    _mockService.Object);
                Assert.Fail("Expected InvalidOperationException to be thrown");
            }
            catch (InvalidOperationException ex)
            {
                Assert.AreEqual("Database error", ex.Message);
            }
        }

        [TestMethod]
        public async Task GetAllCategoriesAsync_WhenApplicationCodeProvided_ReturnsCategoriesForThatApplicationCode()
        {
            var categories = new List<DataDashboardCategory>
            {
                new()
                {
                    Id = 1,
                    Name = "Environmental",
                    ApplicationCode = "APP1",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCategories("APP1")).ReturnsAsync(categories);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetAllCategoriesAsync",
                "APP1",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CategoryViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Count());
            var viewModel = okResult.Value!.First();
            Assert.AreEqual("Environmental", viewModel.Name);
        }

        [TestMethod]
        public async Task GetAllCategoriesAsync_WhenApplicationCodeProvidedButNoCategoriesExist_ReturnsOkWithEmptyList()
        {
            var categories = new List<DataDashboardCategory>();

            _mockService.Setup(x => x.GetAllCategories("NONEXISTENT")).ReturnsAsync(categories);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetAllCategoriesAsync",
                "NONEXISTENT",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CategoryViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        [TestMethod]
        public async Task GetAllCategoriesAsync_WhenFilteredByApplicationCodeAndMultipleCategoriesExist_ReturnsOnlyFilteredCategories()
        {
            var categories = new List<DataDashboardCategory>
            {
                new()
                {
                    Id = 2,
                    Name = "Social",
                    ApplicationCode = "APP2",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 3,
                    Name = "Governance",
                    ApplicationCode = "APP2",
                    CreatedUtc = 3000,
                    CreatedBy = "admin",
                    ModifiedUtc = 3000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllCategories("APP2")).ReturnsAsync(categories);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetAllCategoriesAsync",
                "APP2",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<CategoryViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(2, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Social", viewModels[0].Name);
            Assert.AreEqual("Governance", viewModels[1].Name);
            Assert.IsTrue(viewModels.All(v => v.Id > 1));
        }

        [TestMethod]
        public async Task GetCategoryByIdAsync_WhenCategoryExists_ReturnsOkWithCategory()
        {
            var category = new DataDashboardCategory
            {
                Id = 1,
                Name = "Environmental",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetCategoryById(1)).ReturnsAsync(category);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetCategoryByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<CategoryViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Environmental", okResult.Value.Name);
        }

        [TestMethod]
        public async Task GetCategoryByIdAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCategoryById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardCategory?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "GetCategoryByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task GetCategoryByIdAsync_WhenServiceThrows_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetCategoryById(It.IsAny<int>()))
                .ThrowsAsync(new InvalidOperationException("Database error"));

            try
            {
                await EndpointTestHelper.InvokeEndpointAsync(
                    typeof(CategoriesEndpoints),
                    "GetCategoryByIdAsync",
                    1,
                    _mockService.Object);
                Assert.Fail("Expected InvalidOperationException to be thrown");
            }
            catch (InvalidOperationException ex)
            {
                Assert.AreEqual("Database error", ex.Message);
            }
        }

        [TestMethod]
        public async Task CreateCategoryAsync_WhenCategoryIsValid_ReturnsCreatedWithCategory()
        {
            var request = new CategoryViewModel
            {
                Id = 0,
                ApplicationCode = "APP1",
                Name = "Governance",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdCategory = new DataDashboardCategory
            {
                Id = 1,
                Name = "Governance",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateCategory(request)).ReturnsAsync(createdCategory);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "CreateCategoryAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<CategoryViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("Governance", createdResult.Value.Name);
            Assert.Contains("1", createdResult.Location!);
        }

        [TestMethod]
        public async Task CreateCategoryAsync_WhenServiceThrows_PropagatesException()
        {
            var request = new CategoryViewModel
            {
                Id = 0,
                ApplicationCode = "APP1",
                Name = "Invalid",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.CreateCategory(It.IsAny<CategoryViewModel>()))
                .ThrowsAsync(new InvalidOperationException("Database error"));

            try
            {
                await EndpointTestHelper.InvokeEndpointAsync(
                    typeof(CategoriesEndpoints),
                    "CreateCategoryAsync",
                    request,
                    _mockService.Object);
                Assert.Fail("Expected InvalidOperationException to be thrown");
            }
            catch (InvalidOperationException ex)
            {
                Assert.AreEqual("Database error", ex.Message);
            }
        }

        [TestMethod]
        public async Task UpdateCategoryAsync_WhenCategoryExists_ReturnsOkWithUpdatedCategory()
        {
            var request = new CategoryViewModel
            {
                Id = 1,
                ApplicationCode = "APP1",
                Name = "Updated Environmental",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedCategory = new DataDashboardCategory
            {
                Id = 1,
                Name = "Updated Environmental",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateCategory(It.Is<CategoryViewModel>(c => c.Id == 1)))
                .ReturnsAsync(updatedCategory);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "UpdateCategoryAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<CategoryViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Environmental", okResult.Value.Name);
        }

        [TestMethod]
        public async Task UpdateCategoryAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
        {
            var request = new CategoryViewModel
            {
                Id = 999,
                ApplicationCode = "APP1",
                Name = "Nonexistent",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateCategory(It.IsAny<CategoryViewModel>()))
                .ReturnsAsync((DataDashboardCategory?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "UpdateCategoryAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task UpdateCategoryAsync_WhenServiceThrows_PropagatesException()
        {
            var request = new CategoryViewModel
            {
                Id = 1,
                ApplicationCode = "APP1",
                Name = "Error",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateCategory(It.IsAny<CategoryViewModel>()))
                .ThrowsAsync(new InvalidOperationException("Database error"));

            try
            {
                await EndpointTestHelper.InvokeEndpointAsync(
                    typeof(CategoriesEndpoints),
                    "UpdateCategoryAsync",
                    1,
                    request,
                    _mockService.Object);
                Assert.Fail("Expected InvalidOperationException to be thrown");
            }
            catch (InvalidOperationException ex)
            {
                Assert.AreEqual("Database error", ex.Message);
            }
        }

        [TestMethod]
        public async Task DeleteCategoryAsync_WhenCategoryExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteCategory(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "DeleteCategoryAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteCategoryAsync_WhenCategoryDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteCategory(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(CategoriesEndpoints),
                "DeleteCategoryAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        [TestMethod]
        public async Task DeleteCategoryAsync_WhenServiceThrows_PropagatesException()
        {
            _mockService.Setup(x => x.SoftDeleteCategory(It.IsAny<int>()))
                .ThrowsAsync(new InvalidOperationException("Database error"));

            try
            {
                await EndpointTestHelper.InvokeEndpointAsync(
                    typeof(CategoriesEndpoints),
                    "DeleteCategoryAsync",
                    1,
                    _mockService.Object);
                Assert.Fail("Expected InvalidOperationException to be thrown");
            }
            catch (InvalidOperationException ex)
            {
                Assert.AreEqual("Database error", ex.Message);
            }
        }
    }
}
