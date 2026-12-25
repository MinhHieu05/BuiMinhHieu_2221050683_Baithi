using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Models;

namespace QuanlyNN.Data;

public class SchoolContext(DbContextOptions<SchoolContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<TrainingSystem> TrainingSystems => Set<TrainingSystem>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentCodeCounter> StudentCodeCounters => Set<StudentCodeCounter>();
    public DbSet<StudentImportDraft> StudentImportDrafts => Set<StudentImportDraft>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<CertificateType> CertificateTypes => Set<CertificateType>();
    public DbSet<LanguageStandard> LanguageStandards => Set<LanguageStandard>();
    public DbSet<LanguageResult> LanguageResults => Set<LanguageResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Department>().HasIndex(item => item.Code).IsUnique();
        modelBuilder.Entity<Major>().HasIndex(item => item.Code).IsUnique();
        modelBuilder.Entity<TrainingSystem>().HasIndex(item => item.Code).IsUnique();
        modelBuilder.Entity<Student>().HasIndex(item => item.StudentCode).IsUnique();
        modelBuilder.Entity<Student>().HasIndex(item => new { item.EnrollmentYear, item.MajorId, item.TrainingSystemId });
        modelBuilder.Entity<StudentCodeCounter>()
            .HasIndex(item => new { item.EnrollmentYear, item.TrainingSystemId, item.MajorId })
            .IsUnique();
        modelBuilder.Entity<StudentCodeCounter>()
            .HasOne(item => item.TrainingSystem)
            .WithMany()
            .HasForeignKey(item => item.TrainingSystemId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StudentCodeCounter>()
            .HasOne(item => item.Major)
            .WithMany()
            .HasForeignKey(item => item.MajorId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StudentImportDraft>().HasIndex(item => item.ExpiresAt);
        modelBuilder.Entity<StudentImportDraft>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(item => item.CreatedByUserId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Language>().HasIndex(item => item.Code).IsUnique();
        modelBuilder.Entity<CertificateType>().HasIndex(item => item.Code).IsUnique();
        modelBuilder.Entity<LanguageStandard>()
            .HasIndex(item => new { item.MajorId, item.TrainingSystemId, item.LanguageId })
            .IsUnique();

        modelBuilder.Entity<Major>()
            .HasOne(item => item.Department)
            .WithMany(item => item.Majors)
            .HasForeignKey(item => item.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Student>()
            .HasOne(item => item.MajorEntity)
            .WithMany(item => item.Students)
            .HasForeignKey(item => item.MajorId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Student>()
            .HasOne(item => item.TrainingSystem)
            .WithMany(item => item.Students)
            .HasForeignKey(item => item.TrainingSystemId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ApplicationUser>()
            .HasOne(item => item.Student)
            .WithOne()
            .HasForeignKey<ApplicationUser>(item => item.StudentId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<LanguageStandard>()
            .HasOne(item => item.Major)
            .WithMany()
            .HasForeignKey(item => item.MajorId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LanguageStandard>()
            .HasOne(item => item.TrainingSystem)
            .WithMany()
            .HasForeignKey(item => item.TrainingSystemId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LanguageResult>()
            .HasOne(item => item.Student)
            .WithMany(item => item.LanguageResults)
            .HasForeignKey(item => item.StudentId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<LanguageResult>()
            .HasOne(item => item.CertificateType)
            .WithMany(item => item.Results)
            .HasForeignKey(item => item.CertificateTypeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
