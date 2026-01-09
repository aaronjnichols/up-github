using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class CardTypesService : ICardTypesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public CardTypesService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardCardType>> GetAllCardTypes()
            => await _dbContext.DataDashboardCardTypes.Where(ct => !ct.IsDeleted).ToListAsync();

        public async Task<DataDashboardCardType?> GetCardTypeById(int id)
            => await _dbContext.DataDashboardCardTypes.FirstOrDefaultAsync(ct => ct.Id == id && !ct.IsDeleted);

        public async Task<DataDashboardCardType> CreateCardType(CardTypeViewModel cardType)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardCardType
            {
                Code = cardType.Code,
                Name = cardType.Name,
                Description = cardType.Description,
                IsMetric = cardType.IsMetric,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardCardTypes.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardCardType?> UpdateCardType(CardTypeViewModel cardType)
        {
            var entity = await _dbContext.DataDashboardCardTypes
                .FirstOrDefaultAsync(ct => ct.Id == cardType.Id && !ct.IsDeleted);

            if (entity == null) return null;

            entity.Code = cardType.Code;
            entity.Name = cardType.Name;
            entity.Description = cardType.Description;
            entity.IsMetric = cardType.IsMetric;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteCardType(int id)
        {
            var entity = await _dbContext.DataDashboardCardTypes.FindAsync(id);
            if (entity == null || entity.IsDeleted) return false;

            entity.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
