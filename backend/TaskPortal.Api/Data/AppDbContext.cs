using Microsoft.EntityFrameworkCore;
using TaskPortal.Api.Models;

namespace TaskPortal.Api.Data;

/// <summary>
/// Entity Framework Core database context for TaskPortalDb.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<WorkStatus> Statuses => Set<WorkStatus>();
    public DbSet<WorkTask> Tasks => Set<WorkTask>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories", "dbo");
            entity.HasKey(c => c.CategoryId).HasName("PK_Categories");
            entity.HasIndex(c => c.Name).IsUnique().HasDatabaseName("UQ_Categories_Name");

            entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.Property(c => c.ColorHex).IsRequired().HasMaxLength(7).IsUnicode(false).HasDefaultValue("#4F46E5");
            entity.Property(c => c.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<WorkStatus>(entity =>
        {
            entity.ToTable("Statuses", "dbo");
            entity.HasKey(s => s.StatusId).HasName("PK_Statuses");
            entity.HasIndex(s => s.Name).IsUnique().HasDatabaseName("UQ_Statuses_Name");

            entity.Property(s => s.Name).IsRequired().HasMaxLength(50);
            entity.Property(s => s.Description).HasMaxLength(250);
            entity.Property(s => s.DisplayOrder).HasDefaultValue(0);
            entity.Property(s => s.ColorHex).IsRequired().HasMaxLength(7).IsUnicode(false).HasDefaultValue("#64748B");
            entity.Property(s => s.IsCompletedState).HasDefaultValue(false);
            entity.Property(s => s.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<WorkTask>(entity =>
        {
            entity.ToTable("Tasks", "dbo", tableBuilder =>
            {
                tableBuilder.HasCheckConstraint("CK_Tasks_Priority", "Priority IN (N'Low', N'Medium', N'High', N'Critical')");
                tableBuilder.HasCheckConstraint("CK_Tasks_EstimatedHours", "EstimatedHours IS NULL OR EstimatedHours >= 0");
            });

            entity.HasKey(t => t.TaskId).HasName("PK_Tasks");

            entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Description).HasMaxLength(2000);
            entity.Property(t => t.Priority).IsRequired().HasMaxLength(20).HasDefaultValue("Medium");
            entity.Property(t => t.DueDate).HasColumnType("datetime2(0)");
            entity.Property(t => t.EstimatedHours).HasPrecision(6, 2);
            entity.Property(t => t.Assignee).HasMaxLength(120);
            entity.Property(t => t.CreatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(t => t.UpdatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasIndex(t => t.CategoryId).HasDatabaseName("IX_Tasks_CategoryId");
            entity.HasIndex(t => t.StatusId).HasDatabaseName("IX_Tasks_StatusId");
            entity.HasIndex(t => new { t.Priority, t.DueDate }).HasDatabaseName("IX_Tasks_Priority_DueDate");
            entity.HasIndex(t => new { t.CategoryId, t.StatusId, t.DueDate }).HasDatabaseName("IX_Tasks_Category_Status_DueDate");

            entity.HasOne(t => t.Category)
                .WithMany(c => c.Tasks)
                .HasForeignKey(t => t.CategoryId)
                .HasConstraintName("FK_Tasks_Categories")
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Status)
                .WithMany(s => s.Tasks)
                .HasForeignKey(t => t.StatusId)
                .HasConstraintName("FK_Tasks_Statuses")
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
