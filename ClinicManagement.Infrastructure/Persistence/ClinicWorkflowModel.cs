using ClinicManagement.Domain.Entities;
using ClinicManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagement.Infrastructure.Persistence;

// Table design for Modules 4 and 5, kept in its own file so ClinicDbContext stays readable.
// The database (not just the C# code) enforces the important rules: unique tokens, one profile per
// account, one invoice per consultation, one payment per invoice, no negative money.
internal static class ClinicWorkflowModel
{
    public static void Configure(ModelBuilder mb)
    {
        mb.Entity<Doctor>(e =>
        {
            e.ToTable("Doctors", t => t.HasCheckConstraint("CK_Doctors_Fee", "[ConsultationFee] >= 0"));
            e.Property(d => d.UserId).HasMaxLength(450).IsRequired();
            e.HasIndex(d => d.UserId).IsUnique();   // an account can have only one doctor profile
            e.Property(d => d.Specialty).HasMaxLength(100).IsRequired();
            e.Property(d => d.ConsultationFee).HasColumnType("decimal(18,2)");
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<DoctorSchedule>(e =>
        {
            e.ToTable("DoctorSchedules", t => t.HasCheckConstraint("CK_DoctorSchedules_Hours", "[EndTime] > [StartTime]"));
            e.Property(s => s.WorkDate).HasColumnType("date");
            e.Property(s => s.StartTime).HasColumnType("time(0)");
            e.Property(s => s.EndTime).HasColumnType("time(0)");
            e.HasIndex(s => new { s.DoctorId, s.WorkDate }).IsUnique();   // one period per doctor per date
            e.HasOne(s => s.Doctor).WithMany(d => d.Schedules).HasForeignKey(s => s.DoctorId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<WalkIn>(e =>
        {
            e.ToTable("WalkIns", t =>
            {
                t.HasCheckConstraint("CK_WalkIns_Token", "[TokenNumber] > 0");
                t.HasCheckConstraint("CK_WalkIns_Order", "[QueueOrder] > 0");
            });
            e.Property(w => w.VisitDate).HasColumnType("date");
            e.Property(w => w.CreatedByUserId).HasMaxLength(450).IsRequired();
            e.Property(w => w.CancelledByUserId).HasMaxLength(450);
            e.Property(w => w.CancellationReason).HasMaxLength(250);
            e.Property(w => w.RowVersion).IsRowVersion();
            // Two receptionists can never save the same token or the same queue position for one doctor/day.
            e.HasIndex(w => new { w.DoctorId, w.VisitDate, w.TokenNumber }).IsUnique();
            e.HasIndex(w => new { w.DoctorId, w.VisitDate, w.QueueOrder }).IsUnique();
            e.HasIndex(w => new { w.PatientId, w.DoctorId, w.VisitDate });
            // Restrict = history is never deleted behind our back. Deleting a patient who has visits fails (-> 409).
            e.HasOne(w => w.Patient).WithMany().HasForeignKey(w => w.PatientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(w => w.Doctor).WithMany(d => d.WalkIns).HasForeignKey(w => w.DoctorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(w => w.DoctorSchedule).WithMany().HasForeignKey(w => w.DoctorScheduleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(w => w.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(w => w.CancelledByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Consultation>(e =>
        {
            e.ToTable("Consultations");
            e.Property(c => c.Complaint).HasMaxLength(1000);
            e.Property(c => c.Findings).HasMaxLength(2000);
            e.Property(c => c.Diagnosis).HasMaxLength(500);
            e.Property(c => c.Notes).HasMaxLength(2000);
            e.Property(c => c.RowVersion).IsRowVersion();
            e.HasIndex(c => c.WalkInId).IsUnique();   // one consultation per visit
            e.HasOne(c => c.WalkIn).WithOne(w => w.Consultation).HasForeignKey<Consultation>(c => c.WalkInId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Prescription>(e =>
        {
            e.ToTable("Prescriptions");
            e.Property(p => p.MedicineName).HasMaxLength(150).IsRequired();
            e.Property(p => p.Dose).HasMaxLength(80).IsRequired();
            e.Property(p => p.Frequency).HasMaxLength(80).IsRequired();
            e.Property(p => p.Duration).HasMaxLength(80).IsRequired();
            e.Property(p => p.Instructions).HasMaxLength(250);
            e.HasIndex(p => new { p.ConsultationId, p.SortOrder });
            // Medicine lines belong to one draft; replacing them only touches that consultation.
            e.HasOne(p => p.Consultation).WithMany(c => c.Prescriptions).HasForeignKey(p => p.ConsultationId).OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<Invoice>(e =>
        {
            e.ToTable("Invoices", t => t.HasCheckConstraint("CK_Invoices_Amount", "[Amount] >= 0"));
            e.Property(i => i.Amount).HasColumnType("decimal(18,2)");
            e.Property(i => i.RowVersion).IsRowVersion();
            e.HasIndex(i => i.ConsultationId).IsUnique();   // a visit can be billed only once
            e.HasIndex(i => i.Status);
            e.HasOne(i => i.Consultation).WithOne(c => c.Invoice).HasForeignKey<Invoice>(i => i.ConsultationId).OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<Payment>(e =>
        {
            e.ToTable("Payments", t => t.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0"));
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.ReceivedByUserId).HasMaxLength(450).IsRequired();
            e.HasIndex(p => p.InvoiceId).IsUnique();   // full payment only: one payment per invoice
            e.HasOne(p => p.Invoice).WithOne(i => i.Payment).HasForeignKey<Payment>(p => p.InvoiceId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.ReceivedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
