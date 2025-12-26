using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class CardAggregationsService : ICardAggregationsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public CardAggregationsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardCardAggregation>> GetAllCardAggregations(string? applicationCode = null)
        {
            IQueryable<DataDashboardCardAggregation> query = _dbContext.DataDashboardCardAggregations
                .Where(a => !a.IsDeleted)
                .Include(a => a.Card)
                .ThenInclude(c => c.Dashboard);

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(a => a.Card.Dashboard.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardCardAggregation?> GetCardAggregationById(int id)
            => await _dbContext.DataDashboardCardAggregations.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

        public async Task<DataDashboardCardAggregation?> GetCardAggregationByCard(int cardId)
            => await _dbContext.DataDashboardCardAggregations.FirstOrDefaultAsync(a => a.CardId == cardId && !a.IsDeleted);

        public async Task<DataDashboardCardAggregation> CreateCardAggregation(CardAggregationViewModel aggregation)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardCardAggregation
            {
                CardId = aggregation.CardId,
                AggregationType = aggregation.AggregationType,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardCardAggregations.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardCardAggregation?> UpdateCardAggregation(CardAggregationViewModel aggregation)
        {
            var entity = await _dbContext.DataDashboardCardAggregations
                .FirstOrDefaultAsync(a => a.Id == aggregation.Id && !a.IsDeleted);

            if (entity == null) return null;

            entity.CardId = aggregation.CardId;
            entity.AggregationType = aggregation.AggregationType;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteCardAggregation(int id)
        {
            var aggregation = await _dbContext.DataDashboardCardAggregations.FindAsync(id);
            if (aggregation == null || aggregation.IsDeleted) return false;

            aggregation.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
