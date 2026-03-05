using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models.SupportSchema;

namespace UnifiedPlatform.Models;

public partial class UnifiedPlatformDataContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // Support Schema Configuration
        modelBuilder.Entity<SupportArticle>(entity =>
        {
            entity.ToTable("SupportArticles", "Support");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Slug).HasMaxLength(120).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(500).IsRequired();
            entity.Property(e => e.ContentJson).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.HasIndex(e => e.Slug).IsUnique();
        });

        modelBuilder.Entity<ErrorCodeMapping>(entity =>
        {
            entity.ToTable("ErrorCodeMappings", "Support");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ErrorCode).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(200).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.HasIndex(e => new { e.ErrorCode, e.ArticleId }).IsUnique();
            entity.HasOne(e => e.Article)
                .WithMany(a => a.ErrorCodeMappings)
                .HasForeignKey(e => e.ArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TrendingIssueSnapshot>(entity =>
        {
            entity.ToTable("TrendingIssueSnapshots", "Support");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ErrorCode).HasMaxLength(100).IsRequired();
            entity.Property(e => e.DisplayText).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired().HasDefaultValue("");
        });
    }
}
