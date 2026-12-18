using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using FurkanVet.Models.Entities;

namespace FurkanVet.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Veterinary> Veterinarians => Set<Veterinary>();
    public DbSet<VeterinaryService> VeterinaryServices => Set<VeterinaryService>();
    public DbSet<VeterinaryAvailability> VeterinaryAvailabilities => Set<VeterinaryAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccineRecord> VaccineRecords => Set<VaccineRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<VeterinaryService>()
            .HasKey(vs => new { vs.VeterinaryId, vs.ServiceId });

        builder.Entity<VeterinaryService>()
            .HasOne(vs => vs.Veterinary)
            .WithMany(v => v.VeterinaryServices)
            .HasForeignKey(vs => vs.VeterinaryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinaryService>()
            .HasOne(vs => vs.Service)
            .WithMany(s => s.VeterinaryServices)
            .HasForeignKey(vs => vs.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Veterinary>()
            .HasOne(v => v.Clinic)
            .WithMany(c => c.Veterinarians)
            .HasForeignKey(v => v.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Veterinary>()
            .HasOne(v => v.User)
            .WithOne(u => u.Veterinary)
            .HasForeignKey<Veterinary>(v => v.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Service>()
            .HasOne(s => s.Clinic)
            .WithMany(c => c.Services)
            .HasForeignKey(s => s.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VeterinaryAvailability>()
            .HasOne(a => a.Veterinary)
            .WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinaryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VaccineRecord>()
            .HasOne(vr => vr.Pet)
            .WithMany(p => p.VaccineRecords)
            .HasForeignKey(vr => vr.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<VaccineRecord>()
            .HasOne(vr => vr.Veterinary)
            .WithMany(v => v.VaccineRecords)
            .HasForeignKey(vr => vr.VeterinaryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Appointment>()
            .HasOne(a => a.Clinic)
            .WithMany(c => c.Appointments)
            .HasForeignKey(a => a.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinary)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinaryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Service)
            .WithMany(s => s.Appointments)
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ExaminationNote>()
            .HasOne(e => e.Appointment)
            .WithOne(a => a.ExaminationNote)
            .HasForeignKey<ExaminationNote>(e => e.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Appointment>()
            .HasIndex(a => new { a.VeterinaryId, a.AppointmentDate, a.StartTime });
    }
}
