
using ClinicManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using ClinicManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Persistence;

public class ClinicDbContext : IdentityDbContext<ApplicationUser>
{
    public ClinicDbContext(DbContextOptions<ClinicDbContext> options)
        : base(options)
    {
    }

    public DbSet<Patient> Patients => Set<Patient>();

    // Modules 4 and 5
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<WalkIn> WalkIns => Set<WalkIn>();
    public DbSet<Consultation> Consultations => Set<Consultation>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ClinicWorkflowModel.Configure(modelBuilder);
        var user = modelBuilder.Entity<ApplicationUser>();

        user.Property(u => u.FullName)
            .HasMaxLength(100)
            .IsRequired();

        var patient = modelBuilder.Entity<Patient>();

        patient.ToTable("Patients");

        patient.HasKey(p => p.Id);

        patient.Property(p => p.FullName)
            .HasMaxLength(100)
            .IsRequired();

        patient.Property(p => p.Phone)
            .HasMaxLength(25)
            .IsRequired();

        patient.Property(p => p.Address)
            .HasMaxLength(250);

        patient.Property(p => p.DateOfBirth)
            .HasColumnType("date");

        patient.HasData(new Patient
        {
            Id = 1,
            FullName = "Demo Patient",
            DateOfBirth = new DateTime(2000, 1, 15),
            Phone = "03000000000",
            Address = "Fictional address",
            CreatedAtUtc = new DateTime(
                2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
