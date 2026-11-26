using AutoDrive.Models;
using AutoDrive.Services;
using Microsoft.EntityFrameworkCore;
using System.IO;

namespace AutoDrive.Data;
public class AppDbContext : DbContext
{
    public static string DataDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AutoDrive");
    public DbSet<User> Users => Set<User>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<VehicleReturn> Returns => Set<VehicleReturn>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Maintenance> MaintenanceRecords => Set<Maintenance>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var sql = Environment.GetEnvironmentVariable("AUTODRIVE_SQLSERVER");
        if (!string.IsNullOrWhiteSpace(sql)) options.UseSqlServer(sql);
        else
        {
            Directory.CreateDirectory(DataDirectory);
            options.UseSqlite($"Data Source={Path.Combine(DataDirectory, "autodrive.db")}");
        }
    }
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(x => x.Username).IsUnique();
        b.Entity<Vehicle>().HasIndex(x => x.Registration).IsUnique();
        b.Entity<Customer>().HasIndex(x => x.License).IsUnique();
        b.Entity<VehicleReturn>().HasIndex(x => x.RentalId).IsUnique();
        b.Entity<Rental>().HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Rental>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<VehicleReturn>().HasOne<Rental>().WithMany().HasForeignKey(x => x.RentalId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>().HasOne<Rental>().WithMany().HasForeignKey(x => x.RentalId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Maintenance>().HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<User>().Property(x=>x.Username).HasMaxLength(100);
        b.Entity<Vehicle>().Property(x=>x.Registration).HasMaxLength(50);
        b.Entity<Customer>().Property(x=>x.License).HasMaxLength(100);
        foreach (var e in b.Model.GetEntityTypes())
            foreach (var p in e.GetProperties().Where(p=>p.ClrType == typeof(decimal))) { p.SetPrecision(14); p.SetScale(2); }
    }
    public static void Initialize()
    {
        using var db = new AppDbContext();
        if (!db.Database.EnsureCreated()) return;
        db.Users.AddRange(
            new User { Name="Administrator", Username="admin", Role="Admin", PasswordHash=PasswordService.Hash("Admin@123") },
            new User { Name="Rental Employee", Username="employee", Role="Employee", PasswordHash=PasswordService.Hash("Employee@123") });
        db.Vehicles.AddRange(
            new Vehicle { Registration="DEMO-101", Make="Toyota", Model="Corolla", Year=2022, Category="Sedan", DailyRate=4500 },
            new Vehicle { Registration="DEMO-102", Make="Honda", Model="Civic", Year=2023, Category="Sedan", DailyRate=5500 },
            new Vehicle { Registration="DEMO-103", Make="Hyundai", Model="Tucson", Year=2024, Category="SUV", DailyRate=7500 },
            new Vehicle { Registration="DEMO-104", Make="Toyota", Model="Hiace", Year=2021, Category="Van", DailyRate=8500 });
        db.Customers.AddRange(new Customer { Name="Demo Customer", Phone="01000000000", Email="demo@example.com", License="DEMO-LIC-01", Address="Sample address" });
        db.SaveChanges();
    }
}
