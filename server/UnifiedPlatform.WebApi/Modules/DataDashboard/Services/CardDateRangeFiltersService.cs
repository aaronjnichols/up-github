using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class CardDateRangeFiltersService : ICardDateRangeFiltersService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public CardDateRangeFiltersService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardCardDateRangeFilter>> GetAllCardDateRangeFilters(string? applicationCode = null)
        {
            IQueryable<DataDashboardCardDateRangeFilter> query = _dbContext.DataDashboardCardDateRangeFilters
                .Where(f => !f.IsDeleted)
                .Include(f => f.Card)
                .ThenInclude(c => c.Dashboard);

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(f => f.Card.Dashboard.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardCardDateRangeFilter?> GetCardDateRangeFilterById(int id)
            => await _dbContext.DataDashboardCardDateRangeFilters.FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

        public async Task<DataDashboardCardDateRangeFilter?> GetCardDateRangeFilterByCard(int cardId)
            => await _dbContext.DataDashboardCardDateRangeFilters.FirstOrDefaultAsync(f => f.CardId == cardId && !f.IsDeleted);

        public async Task<DataDashboardCardDateRangeFilter> CreateCardDateRangeFilter(CardDateRangeFilterViewModel filter)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardCardDateRangeFilter
            {
                CardId = filter.CardId,
                StartDateUtc = filter.StartDateUtc,
                EndDateUtc = filter.EndDateUtc,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardCardDateRangeFilters.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardCardDateRangeFilter?> UpdateCardDateRangeFilter(CardDateRangeFilterViewModel filter)
        {
            var entity = await _dbContext.DataDashboardCardDateRangeFilters
                .FirstOrDefaultAsync(f => f.Id == filter.Id && !f.IsDeleted);

            if (entity == null) return null;

            entity.CardId = filter.CardId;
            entity.StartDateUtc = filter.StartDateUtc;
            entity.EndDateUtc = filter.EndDateUtc;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteCardDateRangeFilter(int id)
        {
            var filter = await _dbContext.DataDashboardCardDateRangeFilters.FindAsync(id);
            if (filter == null || filter.IsDeleted) return false;

            filter.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
