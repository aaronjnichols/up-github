using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class CardsService : ICardsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public CardsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardCard>> GetAllCards()
            => await _dbContext.DataDashboardCards
                .Where(c => !c.IsDeleted)
                .Include(c => c.Dashboard)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .ToListAsync();

        public async Task<DataDashboardCard?> GetCardById(int id)
            => await _dbContext.DataDashboardCards
                .Include(c => c.Dashboard)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        public async Task<List<DataDashboardCard>> GetCardsByDashboard(int dashboardId)
            => await _dbContext.DataDashboardCards
                .Where(c => c.DashboardId == dashboardId && !c.IsDeleted)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

        public async Task<List<DataDashboardCard>> GetCardsBySection(int sectionId)
            => await _dbContext.DataDashboardCards
                .Where(c => c.SectionId == sectionId && !c.IsDeleted)
                .Include(c => c.CardType)
                .Include(c => c.Metric)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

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
                MetricColor = card.MetricColor,
                MetricSize = card.MetricSize,
                BackgroundColor = card.BackgroundColor,
                BorderStyle = card.BorderStyle,
                BorderColor = card.BorderColor,
                ShowBorder = card.ShowBorder,
                ShowAggregationStrategy = card.ShowAggregationStrategy,
                TitleJustify = card.TitleJustify,
                TitleColor = card.TitleColor,
                TitleSize = card.TitleSize,
                DescriptionJustify = card.DescriptionJustify,
                DescriptionColor = card.DescriptionColor,
                DescriptionSize = card.DescriptionSize,
                MetricJustify = card.MetricJustify,
                ColumnSpan = card.ColumnSpan > 0 ? card.ColumnSpan : 1,
                Content = card.Content,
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
            entity.MetricColor = card.MetricColor;
            entity.MetricSize = card.MetricSize;
            entity.BackgroundColor = card.BackgroundColor;
            entity.BorderStyle = card.BorderStyle;
            entity.BorderColor = card.BorderColor;
            entity.ShowBorder = card.ShowBorder;
            entity.ShowAggregationStrategy = card.ShowAggregationStrategy;
            entity.TitleJustify = card.TitleJustify;
            entity.TitleColor = card.TitleColor;
            entity.TitleSize = card.TitleSize;
            entity.DescriptionJustify = card.DescriptionJustify;
            entity.DescriptionColor = card.DescriptionColor;
            entity.DescriptionSize = card.DescriptionSize;
            entity.MetricJustify = card.MetricJustify;
            entity.ColumnSpan = card.ColumnSpan > 0 ? card.ColumnSpan : entity.ColumnSpan;
            entity.Content = card.Content;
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
                MetricColor = originalCard.MetricColor,
                MetricSize = originalCard.MetricSize,
                BackgroundColor = originalCard.BackgroundColor,
                BorderStyle = originalCard.BorderStyle,
                BorderColor = originalCard.BorderColor,
                ShowBorder = originalCard.ShowBorder,
                ShowAggregationStrategy = originalCard.ShowAggregationStrategy,
                TitleJustify = originalCard.TitleJustify,
                TitleColor = originalCard.TitleColor,
                TitleSize = originalCard.TitleSize,
                DescriptionJustify = originalCard.DescriptionJustify,
                DescriptionColor = originalCard.DescriptionColor,
                DescriptionSize = originalCard.DescriptionSize,
                MetricJustify = originalCard.MetricJustify,
                ColumnSpan = originalCard.ColumnSpan,
                Content = originalCard.Content,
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
    }
}
