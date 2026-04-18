using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class SectionsService : ISectionsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public SectionsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardSection>> GetAllSections()
            => await _dbContext.DataDashboardSections
                .Where(s => !s.IsDeleted)
                .Include(s => s.Dashboard)
                .ToListAsync();

        public async Task<DataDashboardSection?> GetSectionById(int id)
            => await _dbContext.DataDashboardSections
                .Include(s => s.Dashboard)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

        public async Task<List<DataDashboardSection>> GetSectionsByDashboard(int dashboardId)
            => await _dbContext.DataDashboardSections
                .Where(s => s.DashboardId == dashboardId && !s.IsDeleted)
                .OrderBy(s => s.DisplayOrder)
                .ToListAsync();

        public async Task<DataDashboardSection> CreateSection(SectionViewModel section)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardSection
            {
                DashboardId = section.DashboardId,
                Title = section.Title,
                Description = section.Description,
                Content = section.Content,
                DisplayOrder = section.DisplayOrder,
                ColumnCount = section.ColumnCount > 0 ? section.ColumnCount : 2,
                ColumnSpan = section.ColumnSpan > 0 ? section.ColumnSpan : 1,
                ColumnOffset = section.ColumnOffset,
                IsCollapsible = section.IsCollapsible,
                IsCollapsedByDefault = section.IsCollapsedByDefault,
                ConstrainDateOptionsToDashboardRange = section.ConstrainDateOptionsToDashboardRange,
                BackgroundColor = section.BackgroundColor,
                BorderStyle = section.BorderStyle,
                BorderColor = section.BorderColor,
                ShowBorder = section.ShowBorder,
                TitleJustify = section.TitleJustify,
                TitleSize = section.TitleSize,
                DescriptionJustify = section.DescriptionJustify,
                DescriptionSize = section.DescriptionSize,
                TextColor = section.TextColor,
                Padding = section.Padding,
                IsActive = section.IsActive,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardSections.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardSection?> UpdateSection(SectionViewModel section)
        {
            var entity = await _dbContext.DataDashboardSections
                .FirstOrDefaultAsync(s => s.Id == section.Id && !s.IsDeleted);

            if (entity == null) return null;

            entity.DashboardId = section.DashboardId;
            entity.Title = section.Title;
            entity.Description = section.Description;
            entity.Content = section.Content;
            entity.DisplayOrder = section.DisplayOrder;
            entity.ColumnCount = section.ColumnCount > 0 ? section.ColumnCount : entity.ColumnCount;
            entity.ColumnSpan = section.ColumnSpan > 0 ? section.ColumnSpan : entity.ColumnSpan;
            entity.ColumnOffset = section.ColumnOffset;
            entity.IsCollapsible = section.IsCollapsible;
            entity.IsCollapsedByDefault = section.IsCollapsedByDefault;
            entity.ConstrainDateOptionsToDashboardRange = section.ConstrainDateOptionsToDashboardRange;
            entity.BackgroundColor = section.BackgroundColor;
            entity.BorderStyle = section.BorderStyle;
            entity.BorderColor = section.BorderColor;
            entity.ShowBorder = section.ShowBorder;
            entity.TitleJustify = section.TitleJustify;
            entity.TitleSize = section.TitleSize;
            entity.DescriptionJustify = section.DescriptionJustify;
            entity.DescriptionSize = section.DescriptionSize;
            entity.TextColor = section.TextColor;
            entity.Padding = section.Padding;
            entity.IsActive = section.IsActive;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            _dbContext.DataDashboardSections.Update(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteSection(int id)
        {
            var section = await _dbContext.DataDashboardSections.FindAsync(id);
            if (section == null || section.IsDeleted) return false;

            var cards = await _dbContext.DataDashboardCards
                .Where(c => c.SectionId == id && !c.IsDeleted)
                .ToListAsync();
            foreach (var card in cards)
            {
                card.SectionId = null;
            }

            var charts = await _dbContext.DataDashboardCharts
                .Where(c => c.SectionId == id && !c.IsDeleted)
                .ToListAsync();
            foreach (var chart in charts)
            {
                chart.SectionId = null;
            }

            section.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
