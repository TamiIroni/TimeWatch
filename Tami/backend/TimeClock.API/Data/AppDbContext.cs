using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data.Entities;

namespace TimeClock.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<Break> Breaks => Set<Break>();
    public DbSet<Absence> Absences => Set<Absence>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Employee
        modelBuilder.Entity<Employee>(e =>
        {
            e.HasKey(x => x.EmployeeId);
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.ExternalId).IsUnique();
            e.Property(x => x.Role).HasMaxLength(20);
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.FirstName).HasMaxLength(100);
            e.Property(x => x.LastName).HasMaxLength(100);
        });

        // Shift — filtered unique index prevents two open shifts per employee
        modelBuilder.Entity<Shift>(e =>
        {
            e.HasKey(x => x.ShiftId);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.ClockInTime).HasColumnType("datetimeoffset");
            e.Property(x => x.ClockOutTime).HasColumnType("datetimeoffset");
            e.HasOne(x => x.Employee)
             .WithMany(x => x.Shifts)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => x.EmployeeId)
             .HasFilter("[Status] = 'Open'")
             .HasDatabaseName("UX_Shifts_Employee_Open")
             .IsUnique();
        });

        // Break — one open break per shift at a time
        modelBuilder.Entity<Break>(e =>
        {
            e.HasKey(x => x.BreakId);
            e.Property(x => x.StartTime).HasColumnType("datetimeoffset");
            e.Property(x => x.EndTime).HasColumnType("datetimeoffset");
            e.HasOne(x => x.Shift)
             .WithMany(x => x.Breaks)
             .HasForeignKey(x => x.ShiftId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.ShiftId)
             .HasFilter("[EndTime] IS NULL")
             .HasDatabaseName("UX_Breaks_Shift_Open")
             .IsUnique();
        });

        // Absence — one absence per employee per day
        modelBuilder.Entity<Absence>(e =>
        {
            e.HasKey(x => x.AbsenceId);
            e.Property(x => x.Type).HasMaxLength(20);
            e.Property(x => x.Date).HasColumnType("date");
            e.HasOne(x => x.Employee)
             .WithMany()
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.EmployeeId, x.Date })
             .HasDatabaseName("UX_Absences_Employee_Date")
             .IsUnique();
        });

        // AuditLog
        modelBuilder.Entity<AuditLog>(e =>
        {
            e.HasKey(x => x.AuditId);
            e.Property(x => x.OccurredAt).HasColumnType("datetimeoffset");
        });

        // RefreshToken
        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasKey(x => x.TokenId);
            e.HasIndex(x => x.Token).IsUnique();
            e.HasOne(x => x.Employee)
             .WithMany(x => x.RefreshTokens)
             .HasForeignKey(x => x.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
