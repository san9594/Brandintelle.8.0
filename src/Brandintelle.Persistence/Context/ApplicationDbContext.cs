using Microsoft.EntityFrameworkCore;
using Brandintelle.Persistence.Entities;
using System.Reflection;

namespace Brandintelle.Persistence.Context;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    // User Management
    public DbSet<Sec_UserMaster> Sec_UserMaster { get; set; } = null!;
    public DbSet<UserLoginLog> UserLoginLog { get; set; } = null!;

    // Admin/Master Data
    public DbSet<Admin_ModuleMaster> Admin_ModuleMaster { get; set; } = null!;
    public DbSet<Admin_ActivityMaster> Admin_ActivityMaster { get; set; } = null!;
    public DbSet<Admin_ProductMaster> Admin_ProductMaster { get; set; } = null!;
    public DbSet<Admin_ProductMasterMapping> Admin_ProductMasterMapping { get; set; } = null!;
    public DbSet<UserAccessRights> UserAccessRights { get; set; } = null!;
    public DbSet<ProfileTemplate> ProfileTemplates { get; set; } = null!;
    public DbSet<SubActivityMaster> SubActivityMaster { get; set; } = null!;

    // Access Rights
    public DbSet<BrandAccessRights> BrandAccessRights { get; set; } = null!;
    public DbSet<BranchAccessRights> BranchAccessRights { get; set; } = null!;
    public DbSet<DepartmentAccessRights> DepartmentAccessRights { get; set; } = null!;

    // Brand Management
    public DbSet<BrandMaster> Brands { get; set; } = null!;

    // API Monitoring
    public DbSet<ApiCallLog> ApiCallLog { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Explicit table mappings to ensure correct database table names
        modelBuilder.Entity<Sec_UserMaster>().ToTable("Sec_UserMaster");
        modelBuilder.Entity<Admin_ModuleMaster>().ToTable("Admin_ModuleMaster");
        modelBuilder.Entity<Admin_ActivityMaster>().ToTable("Admin_ActivityMaster");
        modelBuilder.Entity<Admin_ProductMaster>().ToTable("Admin_ProductMaster");
        modelBuilder.Entity<UserAccessRights>().ToTable("Admin_UserAccessRights");
        modelBuilder.Entity<ProfileTemplate>().ToTable("Admin_ProfileTemplate");
        modelBuilder.Entity<SubActivityMaster>().ToTable("Admin_SubActivityMaster");
        modelBuilder.Entity<BrandAccessRights>().ToTable("Admin_BrandAccessRights");
        modelBuilder.Entity<BranchAccessRights>().ToTable("Admin_BranchAccessRights");
        modelBuilder.Entity<DepartmentAccessRights>().ToTable("Admin_DepartmentAccessRights");
        modelBuilder.Entity<UserLoginLog>().ToTable("UserLoginLog");
        modelBuilder.Entity<Admin_ProductMasterMapping>().ToTable("Admin_ProductMasterMapping");
        
        // Apply configurations from assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        
        // Configure performance optimizations
        ConfigurePerformanceOptimizations(modelBuilder);
        
        // Configure soft delete filters
        ConfigureSoftDeleteFilters(modelBuilder);
        
        // Configure relationships (safe for legacy database)
        // No navigation properties configured to avoid EF auto-generated foreign keys
        // Manual LINQ joins will be used instead for better performance with legacy database
    }

    private void ConfigurePerformanceOptimizations(ModelBuilder modelBuilder)
    {
        // Add indexes for frequently queried columns
        modelBuilder.Entity<Sec_UserMaster>()
            .HasIndex(e => e.UserCode)
            .IsUnique();

        modelBuilder.Entity<Sec_UserMaster>()
            .HasIndex(e => e.EmailID);

        modelBuilder.Entity<ApiCallLog>()
            .HasIndex(e => e.Timestamp);

        modelBuilder.Entity<UserAccessRights>()
            .HasIndex(e => e.Fk_Admin_ProfileTemplate);

        modelBuilder.Entity<Admin_ModuleMaster>()
            .HasIndex(e => e.AppCode);

        // Configure decimal precision for BrandMaster percentage fields
        var brandMasterEntity = modelBuilder.Entity<BrandMaster>();
        
        // SAC Percentages
        brandMasterEntity.Property(e => e.SACPercentage).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentageRAdio).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentagePrint).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentageOOH).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentageDigital).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentageActivation).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentageTV).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.SACPercentageBTL).HasPrecision(18, 2);
        
        // AAC Percentages
        brandMasterEntity.Property(e => e.AACPercentage).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentageRAdio).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentagePrint).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentageOOH).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentageDigital).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentageActivation).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentageTV).HasPrecision(18, 2);
        brandMasterEntity.Property(e => e.AACPercentageBTL).HasPrecision(18, 2);
    }

    private void ConfigureSoftDeleteFilters(ModelBuilder modelBuilder)
    {
        // Configure soft delete filters for entities that support it
        // This can be implemented later if needed
    }
}
