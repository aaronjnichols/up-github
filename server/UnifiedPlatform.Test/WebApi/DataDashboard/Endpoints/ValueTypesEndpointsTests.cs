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
    public class ValueTypesEndpointsTests
    {
        private Mock<IValueTypesService> _mockService = null!;

        [TestInitialize]
        public void Setup()
        {
            _mockService = new Mock<IValueTypesService>();
        }

        #region GetAllValueTypesAsync Tests

        [TestMethod]
        public async Task GetAllValueTypesAsync_WhenValueTypesExist_ReturnsOkWithValueTypes()
        {
            var valueTypes = new List<DataDashboardValueType>
            {
                new()
                {
                    Id = 1,
                    TypeCode = "NUM",
                    TypeName = "Numeric",
                    CreatedUtc = 1000,
                    CreatedBy = "admin",
                    ModifiedUtc = 1000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                },
                new()
                {
                    Id = 2,
                    TypeCode = "PCT",
                    TypeName = "Percentage",
                    CreatedUtc = 2000,
                    CreatedBy = "admin",
                    ModifiedUtc = 2000,
                    ModifiedBy = "admin",
                    IsDeleted = false
                }
            };

            _mockService.Setup(x => x.GetAllValueTypes()).ReturnsAsync(valueTypes);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "GetAllValueTypesAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ValueTypeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(valueTypes.Count, okResult.Value!.Count());
            var viewModels = okResult.Value!.ToList();
            Assert.AreEqual("Numeric", viewModels[0].TypeName);
            Assert.AreEqual("Percentage", viewModels[1].TypeName);
        }

        [TestMethod]
        public async Task GetAllValueTypesAsync_WhenNoValueTypesExist_ReturnsOkWithEmptyList()
        {
            var valueTypes = new List<DataDashboardValueType>();

            _mockService.Setup(x => x.GetAllValueTypes()).ReturnsAsync(valueTypes);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "GetAllValueTypesAsync",
                _mockService.Object);

            var okResult = result as Ok<IEnumerable<ValueTypeViewModel>>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(0, okResult.Value!.Count());
        }

        #endregion

        #region GetValueTypeByIdAsync Tests

        [TestMethod]
        public async Task GetValueTypeByIdAsync_WhenValueTypeExists_ReturnsOkWithValueType()
        {
            var valueType = new DataDashboardValueType
            {
                Id = 1,
                TypeCode = "NUM",
                TypeName = "Numeric",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.GetValueTypeById(1)).ReturnsAsync(valueType);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "GetValueTypeByIdAsync",
                1,
                _mockService.Object);

            var okResult = result as Ok<ValueTypeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Numeric", okResult.Value.TypeName);
        }

        [TestMethod]
        public async Task GetValueTypeByIdAsync_WhenValueTypeDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.GetValueTypeById(It.IsAny<int>()))
                .ReturnsAsync((DataDashboardValueType?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "GetValueTypeByIdAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region CreateValueTypeAsync Tests

        [TestMethod]
        public async Task CreateValueTypeAsync_WhenValueTypeIsValid_ReturnsCreatedWithValueType()
        {
            var request = new ValueTypeViewModel
            {
                Id = 0,
                TypeCode = "TXT",
                TypeName = "Text",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var createdValueType = new DataDashboardValueType
            {
                Id = 1,
                TypeCode = "TXT",
                TypeName = "Text",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 1000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.CreateValueType(request)).ReturnsAsync(createdValueType);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "CreateValueTypeAsync",
                request,
                _mockService.Object);

            var createdResult = result as Created<ValueTypeViewModel>;
            Assert.IsNotNull(createdResult);
            Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
            Assert.AreEqual(1, createdResult.Value!.Id);
            Assert.AreEqual("Text", createdResult.Value.TypeName);
            Assert.Contains("1", createdResult.Location!);
        }

        #endregion

        #region UpdateValueTypeAsync Tests

        [TestMethod]
        public async Task UpdateValueTypeAsync_WhenValueTypeExists_ReturnsOkWithUpdatedValueType()
        {
            var request = new ValueTypeViewModel
            {
                Id = 1,
                TypeCode = "NUM",
                TypeName = "Updated Numeric",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            var updatedValueType = new DataDashboardValueType
            {
                Id = 1,
                TypeCode = "NUM",
                TypeName = "Updated Numeric",
                CreatedUtc = 1000,
                CreatedBy = "admin",
                ModifiedUtc = 2000,
                ModifiedBy = "admin",
                IsDeleted = false
            };

            _mockService.Setup(x => x.UpdateValueType(It.Is<ValueTypeViewModel>(v => v.Id == 1)))
                .ReturnsAsync(updatedValueType);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "UpdateValueTypeAsync",
                1,
                request,
                _mockService.Object);

            var okResult = result as Ok<ValueTypeViewModel>;
            Assert.IsNotNull(okResult);
            Assert.AreEqual(1, okResult.Value!.Id);
            Assert.AreEqual("Updated Numeric", okResult.Value.TypeName);
        }

        [TestMethod]
        public async Task UpdateValueTypeAsync_WhenValueTypeDoesNotExist_ReturnsNotFound()
        {
            var request = new ValueTypeViewModel
            {
                Id = 999,
                TypeCode = "UNK",
                TypeName = "Nonexistent",
                CreatedUtc = 0,
                CreatedBy = "",
                ModifiedUtc = 0,
                ModifiedBy = ""
            };

            _mockService.Setup(x => x.UpdateValueType(It.IsAny<ValueTypeViewModel>()))
                .ReturnsAsync((DataDashboardValueType?)null);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "UpdateValueTypeAsync",
                999,
                request,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion

        #region DeleteValueTypeAsync Tests

        [TestMethod]
        public async Task DeleteValueTypeAsync_WhenValueTypeExists_ReturnsNoContent()
        {
            _mockService.Setup(x => x.SoftDeleteValueType(1))
                .ReturnsAsync(true);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "DeleteValueTypeAsync",
                1,
                _mockService.Object);

            var noContentResult = result as NoContent;
            Assert.IsNotNull(noContentResult);
            Assert.AreEqual(StatusCodes.Status204NoContent, noContentResult.StatusCode);
        }

        [TestMethod]
        public async Task DeleteValueTypeAsync_WhenValueTypeDoesNotExist_ReturnsNotFound()
        {
            _mockService.Setup(x => x.SoftDeleteValueType(It.IsAny<int>()))
                .ReturnsAsync(false);

            var result = await EndpointTestHelper.InvokeEndpointAsync(
                typeof(ValueTypesEndpoints),
                "DeleteValueTypeAsync",
                999,
                _mockService.Object);

            var notFoundResult = result as NotFound;
            Assert.IsNotNull(notFoundResult);
        }

        #endregion
    }
}
