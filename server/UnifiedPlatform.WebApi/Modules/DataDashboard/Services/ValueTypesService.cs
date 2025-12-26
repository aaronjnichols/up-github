using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ValueTypesService : IValueTypesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public ValueTypesService(
            UnifiedPlatformDataContext dbContext
        )
        {
            _dbContext = dbContext;
        }

        public async Task<List<DataDashboardValueType>> GetAllValueTypes()
        {
            return await _dbContext.DataDashboardValueTypes
                .Where(vt => !vt.IsDeleted)
                .ToListAsync();
        }

        public async Task<DataDashboardValueType?> GetValueTypeById(int id)
        {
            return await _dbContext.DataDashboardValueTypes
                .FirstOrDefaultAsync(vt => vt.Id == id && !vt.IsDeleted);
        }

        public async Task<DataDashboardValueType> CreateValueType(ValueTypeViewModel valueType)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entity = new DataDashboardValueType
            {
                TypeCode = valueType.TypeCode,
                TypeName = valueType.TypeName,
            };

            _dbContext.DataDashboardValueTypes.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardValueType?> UpdateValueType(ValueTypeViewModel valueType)
        {
            var entity = await _dbContext.DataDashboardValueTypes
                .FirstOrDefaultAsync(vt => vt.Id == valueType.Id && !vt.IsDeleted);

            if (entity == null)
                return null;

            entity.TypeCode = valueType.TypeCode;
            entity.TypeName = valueType.TypeName;

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteValueType(int id)
        {
            var valueType = await _dbContext.DataDashboardValueTypes.FindAsync(id);

            if (valueType == null || valueType.IsDeleted)
                return false;

            valueType.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
