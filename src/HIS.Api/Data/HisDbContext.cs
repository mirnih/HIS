using HIS.Api.Models;
using HIS.Contracts.Enums;
using Microsoft.EntityFrameworkCore;

namespace HIS.Api.Data;

public class HisDbContext : DbContext
{
    public HisDbContext(DbContextOptions<HisDbContext> options) : base(options){}

    public DbSet<MedicalWorker> MedicalWorkers => Set<MedicalWorker>();
    public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<MedicalRecordDiagnosis> MedicalRecordDiagnoses => Set<MedicalRecordDiagnosis>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<MedicalRecordHistory> MedicalRecordHistory => Set<MedicalRecordHistory>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<AdministratorAccount> AdministratorAccounts => Set<AdministratorAccount>();
    public DbSet<MedicalWorkerAccount> MedicalWorkerAccounts => Set<MedicalWorkerAccount>();
    public DbSet<ServiceAccount> ServiceAccounts => Set<ServiceAccount>();
    public DbSet<ServiceRefreshToken> ServiceRefreshTokens => Set<ServiceRefreshToken>();
    public DbSet<LaboratoryTest> LaboratoryTests => Set<LaboratoryTest>();
    public DbSet<LaboratoryOrder> LaboratoryOrders => Set<LaboratoryOrder>();
    public DbSet<LaboratoryResult> LaboratoryResults => Set<LaboratoryResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Diagnosis>()
            .HasIndex(x => x.Code)
            .IsUnique();

        modelBuilder.Entity<Diagnosis>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<MedicalRecord>()
            .HasIndex(x => x.PatientId)
            .IsUnique();

        modelBuilder.Entity<MedicalRecord>()
            .HasOne(x => x.Patient)
            .WithOne(x => x.MedicalRecord)
            .HasForeignKey<MedicalRecord>(x => x.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MedicalRecordDiagnosis>()
            .HasOne(x => x.MedicalRecord)
            .WithMany(x => x.Diagnoses)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MedicalRecordDiagnosis>()
            .HasOne(x => x.Diagnosis)
            .WithMany()
            .HasForeignKey(x => x.DiagnosisId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MedicalRecordDiagnosis>()
            .HasIndex(x => new
            {
                x.MedicalRecordId,
                x.DiagnosisId
            })
            .IsUnique();

        modelBuilder.Entity<Prescription>()
            .HasOne(x => x.MedicalRecord)
            .WithMany(x => x.Prescriptions)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MedicalRecordHistory>()
            .HasOne(x => x.MedicalRecord)
            .WithMany(x => x.History)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MedicalRecordHistory>()
            .HasOne(x => x.MedicalWorker)
            .WithMany()
            .HasForeignKey(x => x.MedicalWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Account>()
            .HasIndex(x => x.Username)
            .IsUnique();

        modelBuilder.Entity<MedicalWorkerAccount>()
            .HasIndex(account => account.MedicalWorkerId)
            .IsUnique();

        modelBuilder.Entity<Account>()
            .ToTable("Accounts");

        modelBuilder.Entity<AdministratorAccount>()
            .ToTable("AdministratorAccounts");

        modelBuilder.Entity<MedicalWorkerAccount>()
            .ToTable("MedicalWorkerAccounts");

        modelBuilder.Entity<MedicalWorkerAccount>()
            .HasOne(account => account.MedicalWorker)
            .WithOne(worker => worker.Account)
            .HasForeignKey<MedicalWorkerAccount>(account => account.MedicalWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RefreshToken>()
            .HasOne(x => x.Account)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RefreshToken>()
            .HasIndex(x => x.TokenHash)
            .IsUnique();

        modelBuilder.Entity<RefreshToken>()
            .HasIndex(x => x.AccountId);

        modelBuilder.Entity<MedicalWorker>()
            .Property(x => x.Role)
            .HasDefaultValue(MedicalWorkerRole.Other);

        modelBuilder.Entity<AuditEvent>()
            .HasKey(auditEvent => auditEvent.EventId);

        modelBuilder.Entity<AuditEvent>()
            .HasOne(auditEvent => auditEvent.Account)
            .WithMany()
            .HasForeignKey(auditEvent => auditEvent.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceAccount>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<ServiceAccount>()
            .HasIndex(x => x.ApiKeyHash)
            .IsUnique();

        modelBuilder.Entity<ServiceRefreshToken>()
            .HasOne(x => x.ServiceAccount)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.ServiceAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ServiceRefreshToken>()
            .HasIndex(x => x.TokenHash)
            .IsUnique();

        modelBuilder.Entity<LaboratoryTest>()
            .HasIndex(x => x.LoincCode)
            .IsUnique();

        modelBuilder.Entity<LaboratoryTest>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<LaboratoryOrder>()
            .HasOne(x => x.MedicalRecord)
            .WithMany(x => x.LaboratoryOrders)
            .HasForeignKey(x => x.MedicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LaboratoryOrder>()
            .HasOne(x => x.LaboratoryTest)
            .WithMany()
            .HasForeignKey(x => x.LaboratoryTestId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LaboratoryOrder>()
            .HasOne(x => x.OrderedByMedicalWorker)
            .WithMany()
            .HasForeignKey(x => x.OrderedByMedicalWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LaboratoryResult>()
            .HasOne(x => x.LaboratoryOrder)
            .WithOne(x => x.Result)
            .HasForeignKey<LaboratoryResult>(x => x.LaboratoryOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LaboratoryResult>()
            .HasIndex(x => x.LaboratoryOrderId)
            .IsUnique();

        modelBuilder.Entity<LaboratoryResult>()
            .HasOne(x => x.ServiceAccount)
            .WithMany()
            .HasForeignKey(x => x.ServiceAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
