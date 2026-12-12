using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Models;

namespace PetCareHub.Api.Data;

public class PetCareDbContext : DbContext
{
    public PetCareDbContext(DbContextOptions<PetCareDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentItem> AppointmentItems => Set<AppointmentItem>();
    public DbSet<HealthRecord> HealthRecords => Set<HealthRecord>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<PetRoom> PetRooms => Set<PetRoom>();
    public DbSet<Boarding> Boardings => Set<Boarding>();
    public DbSet<Invoice> Invoices => Set<Invoice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Role).HasDefaultValue("Customer");
            entity.Property(u => u.IsActive).HasDefaultValue(true);
            entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<ServiceCategory>(entity =>
        {
            entity.HasIndex(c => c.Slug).IsUnique();
            entity.Property(c => c.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Price).HasColumnType("decimal(18,0)");
            entity.Property(s => s.PetTypeTarget).HasDefaultValue("All");
            entity.Property(s => s.IsActive).HasDefaultValue(true);
            entity.Property(s => s.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(s => s.Category)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasColumnType("decimal(5,2)");
            entity.Property(p => p.IsActive).HasDefaultValue(true);
            entity.Property(p => p.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasIndex(a => a.BookingCode).IsUnique();
            entity.HasIndex(a => new { a.AppointmentDate, a.TimeSlot });
            entity.Property(a => a.TotalPrice).HasColumnType("decimal(18,0)");
            entity.Property(a => a.Status).HasDefaultValue("Pending");
            entity.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(a => a.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(a => a.Customer)
                .WithMany(u => u.CustomerAppointments)
                .HasForeignKey(a => a.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Staff)
                .WithMany(u => u.StaffAppointments)
                .HasForeignKey(a => a.StaffId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AppointmentItem>(entity =>
        {
            entity.Property(i => i.UnitPrice).HasColumnType("decimal(18,0)");
            entity.Property(i => i.Quantity).HasDefaultValue(1);

            entity.HasOne(i => i.Appointment)
                .WithMany(a => a.Items)
                .HasForeignKey(i => i.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.Service)
                .WithMany(s => s.AppointmentItems)
                .HasForeignKey(i => i.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HealthRecord>(entity =>
        {
            entity.Property(h => h.WeightKg).HasColumnType("decimal(5,2)");
            entity.Property(h => h.RecordedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(h => h.Pet)
                .WithMany(p => p.HealthRecords)
                .HasForeignKey(h => h.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Appointment)
                .WithMany(a => a.HealthRecords)
                .HasForeignKey(h => h.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(h => h.Staff)
                .WithMany(u => u.HealthRecords)
                .HasForeignKey(h => h.StaffId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasIndex(r => r.AppointmentId).IsUnique();
            entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(r => r.Appointment)
                .WithOne(a => a.Review)
                .HasForeignKey<Review>(r => r.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Customer)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.Service)
                .WithMany(s => s.Reviews)
                .HasForeignKey(r => r.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PetRoom>(entity =>
        {
            entity.HasIndex(r => r.Code).IsUnique();
            entity.Property(r => r.Code).HasMaxLength(20);
            entity.Property(r => r.Name).HasMaxLength(100);
            entity.Property(r => r.RoomType).HasMaxLength(20);
            entity.Property(r => r.PricePerNight).HasColumnType("decimal(18,0)");
            entity.Property(r => r.Description).HasMaxLength(500);
            entity.Property(r => r.ImageUrl).HasMaxLength(500);
            entity.Property(r => r.Status).HasMaxLength(20).HasDefaultValue("Available");
            entity.Property(r => r.IsActive).HasDefaultValue(true);
            entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<Boarding>(entity =>
        {
            entity.HasIndex(b => b.BoardingCode).IsUnique();
            entity.HasIndex(b => new { b.RoomId, b.CheckInDate, b.CheckOutDate });
            entity.Property(b => b.BoardingCode).HasMaxLength(20);
            entity.Property(b => b.PricePerNight).HasColumnType("decimal(18,0)");
            entity.Property(b => b.TotalPrice).HasColumnType("decimal(18,0)");
            entity.Property(b => b.Status).HasMaxLength(20).HasDefaultValue("Pending");
            entity.Property(b => b.CustomerNotes).HasMaxLength(500);
            entity.Property(b => b.StaffNotes).HasMaxLength(500);
            entity.Property(b => b.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(b => b.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(b => b.Customer)
                .WithMany()
                .HasForeignKey(b => b.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Pet)
                .WithMany()
                .HasForeignKey(b => b.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(b => b.Room)
                .WithMany(r => r.Boardings)
                .HasForeignKey(b => b.RoomId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Invoices_Source",
                    "(AppointmentId IS NOT NULL AND BoardingId IS NULL) OR (AppointmentId IS NULL AND BoardingId IS NOT NULL)");
                t.HasCheckConstraint("CK_Invoices_Status", "Status IN (N'Unpaid', N'Paid', N'Cancelled')");
                t.HasCheckConstraint("CK_Invoices_PaymentMethod", "PaymentMethod IS NULL OR PaymentMethod IN (N'Cash', N'Transfer')");
            });

            entity.HasIndex(i => i.InvoiceCode).IsUnique();
            entity.HasIndex(i => i.AppointmentId).IsUnique().HasFilter("[AppointmentId] IS NOT NULL");
            entity.HasIndex(i => i.BoardingId).IsUnique().HasFilter("[BoardingId] IS NOT NULL");
            entity.Property(i => i.InvoiceCode).HasMaxLength(20);
            entity.Property(i => i.TotalAmount).HasColumnType("decimal(18,0)");
            entity.Property(i => i.Status).HasMaxLength(20).HasDefaultValue("Unpaid");
            entity.Property(i => i.PaymentMethod).HasMaxLength(20);
            entity.Property(i => i.Notes).HasMaxLength(500);
            entity.Property(i => i.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(i => i.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

            entity.HasOne(i => i.Customer)
                .WithMany()
                .HasForeignKey(i => i.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Appointment)
                .WithOne()
                .HasForeignKey<Invoice>(i => i.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Boarding)
                .WithOne()
                .HasForeignKey<Invoice>(i => i.BoardingId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.CollectedByStaff)
                .WithMany()
                .HasForeignKey(i => i.CollectedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
