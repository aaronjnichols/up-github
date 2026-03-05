using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class CardsService : ICardsService
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CardsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService, IHttpContextAccessor httpContextAccessor)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<DataDashboardCard>> GetAllCards()
        {
            var cards = await _dbContext.DataDashboardCards
                .Where(c => !c.IsDeleted)
                .Include(c => c.Dashboard)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .ToListAsync();

            if (IsAdmin())
            {
                return cards;
            }

            var publicDashboardIds = await _dbContext.DataDashboardDashboards
                .Where(d => !d.IsDeleted && d.IsPublic)
                .Select(d => d.Id)
                .ToHashSetAsync();

            var activeSectionIds = await _dbContext.DataDashboardSections
                .Where(s => !s.IsDeleted && s.IsActive && publicDashboardIds.Contains(s.DashboardId))
                .Select(s => s.Id)
                .ToHashSetAsync();

            return cards
                .Where(c => c.IsActive
                    && publicDashboardIds.Contains(c.DashboardId)
                    && (c.SectionId == null || activeSectionIds.Contains(c.SectionId.Value)))
                .ToList();
        }

        public async Task<DataDashboardCard?> GetCardById(int id)
        {
            var card = await _dbContext.DataDashboardCards
                .Include(c => c.Dashboard)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (card == null || IsAdmin())
            {
                return card;
            }

            if (!card.IsActive)
            {
                return null;
            }

            var isPublicDashboard = await _dbContext.DataDashboardDashboards
                .AnyAsync(d => d.Id == card.DashboardId && !d.IsDeleted && d.IsPublic);

            if (!isPublicDashboard)
            {
                return null;
            }

            if (card.SectionId != null)
            {
                var hasActiveSection = await _dbContext.DataDashboardSections.AnyAsync(s =>
                    s.Id == card.SectionId.Value
                    && s.DashboardId == card.DashboardId
                    && !s.IsDeleted
                    && s.IsActive);

                if (!hasActiveSection)
                {
                    return null;
                }
            }

            return card;
        }

        public async Task<List<DataDashboardCard>> GetCardsByDashboard(int dashboardId)
        {
            if (!IsAdmin())
            {
                var isPublicDashboard = await _dbContext.DataDashboardDashboards
                    .AnyAsync(d => d.Id == dashboardId && !d.IsDeleted && d.IsPublic);
                if (!isPublicDashboard)
                {
                    return [];
                }
            }

            var cards = await _dbContext.DataDashboardCards
                .Where(c => c.DashboardId == dashboardId && !c.IsDeleted)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

            if (IsAdmin())
            {
                return cards;
            }

            var activeSectionIds = await _dbContext.DataDashboardSections
                .Where(s => s.DashboardId == dashboardId && !s.IsDeleted && s.IsActive)
                .Select(s => s.Id)
                .ToHashSetAsync();

            return cards
                .Where(c => c.IsActive
                    && (c.SectionId == null || activeSectionIds.Contains(c.SectionId.Value)))
                .ToList();
        }

        public async Task<List<DataDashboardCard>> GetCardsBySection(int sectionId)
        {
            if (!IsAdmin())
            {
                var visibleSection = await _dbContext.DataDashboardSections
                    .Join(
                        _dbContext.DataDashboardDashboards,
                        section => section.DashboardId,
                        dashboard => dashboard.Id,
                        (section, dashboard) => new { section, dashboard })
                    .AnyAsync(x =>
                        x.section.Id == sectionId
                        && !x.section.IsDeleted
                        && x.section.IsActive
                        && !x.dashboard.IsDeleted
                        && x.dashboard.IsPublic);

                if (!visibleSection)
                {
                    return [];
                }
            }

            var cards = await _dbContext.DataDashboardCards
                .Where(c => c.SectionId == sectionId && !c.IsDeleted)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

            if (IsAdmin())
            {
                return cards;
            }

            return cards.Where(c => c.IsActive).ToList();
        }

        public async Task<DataDashboardCard> CreateCard(CardViewModel card)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardCard
            {
                DashboardId = card.DashboardId,
                CardTypeId = card.CardTypeId,
                MetricId = card.MetricId,
                SectionId = card.SectionId,
                Title = card.Title,
                Description = card.Description,
                DisplayOrder = card.DisplayOrder,
                IsActive = card.IsActive,
                BackgroundColor = card.BackgroundColor,
                BorderStyle = card.BorderStyle,
                BorderColor = card.BorderColor,
                ShowBorder = card.ShowBorder,
                ShowAggregationStrategy = card.ShowAggregationStrategy,
                Prefix = card.Prefix,
                Suffix = card.Suffix,
                ColumnSpan = card.ColumnSpan > 0 ? card.ColumnSpan : 1,
                ColumnOffset = card.ColumnOffset,
                Content = card.Content,
                MetricTextSize = card.MetricTextSize,
                MetricTextColor = card.MetricTextColor,
                MetricContentJustify = card.MetricContentJustify,
                ContentVerticalAlign = card.ContentVerticalAlign,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardCards.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardCard?> UpdateCard(CardViewModel card)
        {
            var entity = await _dbContext.DataDashboardCards
                .FirstOrDefaultAsync(c => c.Id == card.Id && !c.IsDeleted);

            if (entity == null) return null;

            entity.DashboardId = card.DashboardId;
            entity.CardTypeId = card.CardTypeId;
            entity.MetricId = card.MetricId;
            entity.SectionId = card.SectionId;
            entity.Title = card.Title;
            entity.Description = card.Description;
            entity.DisplayOrder = card.DisplayOrder;
            entity.IsActive = card.IsActive;
            entity.BackgroundColor = card.BackgroundColor;
            entity.BorderStyle = card.BorderStyle;
            entity.BorderColor = card.BorderColor;
            entity.ShowBorder = card.ShowBorder;
            entity.ShowAggregationStrategy = card.ShowAggregationStrategy;
            entity.Prefix = card.Prefix;
            entity.Suffix = card.Suffix;
            entity.ColumnSpan = card.ColumnSpan > 0 ? card.ColumnSpan : entity.ColumnSpan;
            entity.ColumnOffset = card.ColumnOffset;
            entity.Content = card.Content;
            entity.MetricTextSize = card.MetricTextSize;
            entity.MetricTextColor = card.MetricTextColor;
            entity.MetricContentJustify = card.MetricContentJustify;
            entity.ContentVerticalAlign = card.ContentVerticalAlign;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteCard(int id)
        {
            var card = await _dbContext.DataDashboardCards.FindAsync(id);
            if (card == null || card.IsDeleted) return false;

            card.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<DataDashboardCard?> DuplicateCard(int cardId)
        {
            var originalCard = await _dbContext.DataDashboardCards
                .Include(c => c.DataDashboardCardAggregation)
                .FirstOrDefaultAsync(c => c.Id == cardId && !c.IsDeleted);

            if (originalCard == null) return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var cardsToShift = await _dbContext.DataDashboardCards
                .Where(c => c.DashboardId == originalCard.DashboardId
                         && c.DisplayOrder > originalCard.DisplayOrder
                         && !c.IsDeleted)
                .ToListAsync();

            foreach (var card in cardsToShift)
            {
                card.DisplayOrder += 1;
            }

            var newTitle = string.IsNullOrWhiteSpace(originalCard.Title)
                ? "(Copy)"
                : $"{originalCard.Title} (Copy)";

            var duplicateCard = new DataDashboardCard
            {
                DashboardId = originalCard.DashboardId,
                CardTypeId = originalCard.CardTypeId,
                MetricId = originalCard.MetricId,
                SectionId = originalCard.SectionId,
                Title = newTitle,
                Description = originalCard.Description,
                DisplayOrder = originalCard.DisplayOrder + 1,
                IsActive = false,
                BackgroundColor = originalCard.BackgroundColor,
                BorderStyle = originalCard.BorderStyle,
                BorderColor = originalCard.BorderColor,
                ShowBorder = originalCard.ShowBorder,
                ShowAggregationStrategy = originalCard.ShowAggregationStrategy,
                Prefix = originalCard.Prefix,
                Suffix = originalCard.Suffix,
                ColumnSpan = originalCard.ColumnSpan,
                Content = originalCard.Content,
                MetricTextSize = originalCard.MetricTextSize,
                MetricTextColor = originalCard.MetricTextColor,
                MetricContentJustify = originalCard.MetricContentJustify,
                ContentVerticalAlign = originalCard.ContentVerticalAlign,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser,
                IsDeleted = false
            };

            _dbContext.DataDashboardCards.Add(duplicateCard);
            await _dbContext.SaveChangesAsync();

            if (originalCard.DataDashboardCardAggregation != null &&
                !originalCard.DataDashboardCardAggregation.IsDeleted)
            {
                var duplicateAggregation = new DataDashboardCardAggregation
                {
                    CardId = duplicateCard.Id,
                    AggregationType = originalCard.DataDashboardCardAggregation.AggregationType,
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser,
                    IsDeleted = false
                };

                _dbContext.DataDashboardCardAggregations.Add(duplicateAggregation);
                await _dbContext.SaveChangesAsync();
            }

            return duplicateCard;
        }

        private bool IsAdmin()
        {
            var claimsValue = _httpContextAccessor.HttpContext?.Items[ClaimsMiddleware.HttpContextClaimsKey];
            if (claimsValue is not IEnumerable<string> claims)
            {
                return false;
            }

            return claims.Any(c => c.Equals(AdminClaim, StringComparison.OrdinalIgnoreCase));
        }
    }
}
