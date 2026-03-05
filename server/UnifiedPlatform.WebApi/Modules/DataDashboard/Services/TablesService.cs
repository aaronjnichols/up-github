using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class TablesService : ITablesService
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public TablesService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService, IHttpContextAccessor httpContextAccessor)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<DataDashboardTable>> GetAllTables()
        {
            var tables = await _dbContext.DataDashboardTables
                .Where(t => !t.IsDeleted)
                .Include(t => t.Dashboard)
                .Include(t => t.Metric)
                .Include(t => t.DataDashboardTableColumns.OrderBy(c => c.DisplayOrder))
                .ToListAsync();

            if (IsAdmin())
            {
                return tables;
            }

            var publicDashboardIds = await _dbContext.DataDashboardDashboards
                .Where(d => !d.IsDeleted && d.IsPublic)
                .Select(d => d.Id)
                .ToHashSetAsync();

            var activeSectionIds = await _dbContext.DataDashboardSections
                .Where(s => !s.IsDeleted && s.IsActive && publicDashboardIds.Contains(s.DashboardId))
                .Select(s => s.Id)
                .ToHashSetAsync();

            return tables
                .Where(t => t.IsActive
                    && publicDashboardIds.Contains(t.DashboardId)
                    && (t.SectionId == null || activeSectionIds.Contains(t.SectionId.Value)))
                .ToList();
        }

        public async Task<DataDashboardTable?> GetTableById(int id)
        {
            var table = await _dbContext.DataDashboardTables
                .Include(t => t.Dashboard)
                .Include(t => t.Metric)
                .Include(t => t.DataDashboardTableColumns.OrderBy(c => c.DisplayOrder))
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);

            if (table == null || IsAdmin())
            {
                return table;
            }

            if (!table.IsActive)
            {
                return null;
            }

            var isPublicDashboard = await _dbContext.DataDashboardDashboards
                .AnyAsync(d => d.Id == table.DashboardId && !d.IsDeleted && d.IsPublic);

            if (!isPublicDashboard)
            {
                return null;
            }

            if (table.SectionId != null)
            {
                var hasActiveSection = await _dbContext.DataDashboardSections.AnyAsync(s =>
                    s.Id == table.SectionId.Value
                    && s.DashboardId == table.DashboardId
                    && !s.IsDeleted
                    && s.IsActive);

                if (!hasActiveSection)
                {
                    return null;
                }
            }

            return table;
        }

        public async Task<List<DataDashboardTable>> GetTablesByDashboard(int dashboardId)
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

            var tables = await _dbContext.DataDashboardTables
                .Where(t => t.DashboardId == dashboardId && !t.IsDeleted)
                .Include(t => t.Metric)
                .Include(t => t.DataDashboardTableColumns.OrderBy(c => c.DisplayOrder))
                .OrderBy(t => t.DisplayOrder)
                .ToListAsync();

            if (IsAdmin())
            {
                return tables;
            }

            var activeSectionIds = await _dbContext.DataDashboardSections
                .Where(s => s.DashboardId == dashboardId && !s.IsDeleted && s.IsActive)
                .Select(s => s.Id)
                .ToHashSetAsync();

            return tables
                .Where(t => t.IsActive
                    && (t.SectionId == null || activeSectionIds.Contains(t.SectionId.Value)))
                .ToList();
        }

        public async Task<List<DataDashboardTable>> GetTablesBySection(int sectionId)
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

            var tables = await _dbContext.DataDashboardTables
                .Where(t => t.SectionId == sectionId && !t.IsDeleted)
                .Include(t => t.Metric)
                .Include(t => t.DataDashboardTableColumns.OrderBy(c => c.DisplayOrder))
                .OrderBy(t => t.DisplayOrder)
                .ToListAsync();

            if (IsAdmin())
            {
                return tables;
            }

            return tables.Where(t => t.IsActive).ToList();
        }

        public async Task<DataDashboardTable> CreateTable(TableBindingModel table)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardTable
            {
                DashboardId = table.DashboardId,
                SectionId = table.SectionId,
                MetricId = table.MetricId,
                Title = table.Title,
                Description = table.Description,
                DisplayOrder = table.DisplayOrder,
                IsActive = table.IsActive,
                ColumnSpan = table.ColumnSpan > 0 ? table.ColumnSpan : 1,
                ColumnOffset = table.ColumnOffset,
                BackgroundColor = table.BackgroundColor,
                BorderStyle = table.BorderStyle,
                BorderColor = table.BorderColor,
                ShowBorder = table.ShowBorder,
                Content = table.Content,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            foreach (var col in table.Columns?.OrderBy(c => c.DisplayOrder) ?? new List<TableColumnBindingModel>().OrderBy(c => c.DisplayOrder))
            {
                entity.DataDashboardTableColumns.Add(new DataDashboardTableColumn
                {
                    PropertyName = col.PropertyName,
                    HeaderName = col.HeaderName,
                    ValueFormatter = col.ValueFormatter,
                    DisplayOrder = col.DisplayOrder,
                    Width = col.Width,
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser
                });
            }

            _dbContext.DataDashboardTables.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardTable?> UpdateTable(TableBindingModel table)
        {
            var entity = await _dbContext.DataDashboardTables
                .Include(t => t.DataDashboardTableColumns)
                .FirstOrDefaultAsync(t => t.Id == table.Id && !t.IsDeleted);

            if (entity == null) return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            entity.DashboardId = table.DashboardId;
            entity.SectionId = table.SectionId;
            entity.MetricId = table.MetricId;
            entity.Title = table.Title;
            entity.Description = table.Description;
            entity.DisplayOrder = table.DisplayOrder;
            entity.IsActive = table.IsActive;
            entity.ColumnSpan = table.ColumnSpan > 0 ? table.ColumnSpan : entity.ColumnSpan;
            entity.ColumnOffset = table.ColumnOffset;
            entity.BackgroundColor = table.BackgroundColor;
            entity.BorderStyle = table.BorderStyle;
            entity.BorderColor = table.BorderColor;
            entity.ShowBorder = table.ShowBorder;
            entity.Content = table.Content;
            entity.ModifiedUtc = now;
            entity.ModifiedBy = currentUser;

            // Update columns
            _dbContext.DataDashboardTableColumns.RemoveRange(entity.DataDashboardTableColumns); // Remove old columns
            foreach (var col in table.Columns?.OrderBy(c => c.DisplayOrder) ?? new List<TableColumnBindingModel>().OrderBy(c => c.DisplayOrder))
            {
                entity.DataDashboardTableColumns.Add(new DataDashboardTableColumn
                {
                    TableId = entity.Id,
                    PropertyName = col.PropertyName,
                    HeaderName = col.HeaderName,
                    ValueFormatter = col.ValueFormatter,
                    DisplayOrder = col.DisplayOrder,
                    Width = col.Width,
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser
                });
            }

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteTable(int id)
        {
            var table = await _dbContext.DataDashboardTables.FindAsync(id);
            if (table == null || table.IsDeleted) return false;

            table.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<DataDashboardTable?> DuplicateTable(int tableId)
        {
            var originalTable = await _dbContext.DataDashboardTables
                .Include(t => t.DataDashboardTableColumns)
                .FirstOrDefaultAsync(t => t.Id == tableId && !t.IsDeleted);

            if (originalTable == null) return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var tablesToShift = await _dbContext.DataDashboardTables
                .Where(t => t.DashboardId == originalTable.DashboardId
                         && t.DisplayOrder > originalTable.DisplayOrder
                         && !t.IsDeleted)
                .ToListAsync();

            foreach (var table in tablesToShift)
            {
                table.DisplayOrder += 1;
            }

            var newTitle = string.IsNullOrWhiteSpace(originalTable.Title)
                ? "(Copy)"
                : $"{originalTable.Title} (Copy)";

            var duplicateTable = new DataDashboardTable
            {
                DashboardId = originalTable.DashboardId,
                SectionId = originalTable.SectionId,
                MetricId = originalTable.MetricId,
                Title = newTitle,
                Description = originalTable.Description,
                DisplayOrder = originalTable.DisplayOrder + 1,
                IsActive = false,
                ColumnSpan = originalTable.ColumnSpan,
                ColumnOffset = originalTable.ColumnOffset,
                BackgroundColor = originalTable.BackgroundColor,
                BorderStyle = originalTable.BorderStyle,
                BorderColor = originalTable.BorderColor,
                ShowBorder = originalTable.ShowBorder,
                Content = originalTable.Content,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser,
                IsDeleted = false
            };

            foreach (var col in originalTable.DataDashboardTableColumns)
            {
                duplicateTable.DataDashboardTableColumns.Add(new DataDashboardTableColumn
                {
                    PropertyName = col.PropertyName,
                    HeaderName = col.HeaderName,
                    ValueFormatter = col.ValueFormatter,
                    DisplayOrder = col.DisplayOrder,
                    Width = col.Width,
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser
                });
            }

            _dbContext.DataDashboardTables.Add(duplicateTable);
            await _dbContext.SaveChangesAsync();

            return duplicateTable;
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
