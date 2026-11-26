namespace AutoDrive.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "Employee";
    public bool IsActive { get; set; } = true;
}
public class Vehicle
{
    public int Id { get; set; }
    public string Registration { get; set; } = "";
    public string Make { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }
    public string Category { get; set; } = "Sedan";
    public decimal DailyRate { get; set; }
    public string Status { get; set; } = "Available";
}
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string License { get; set; } = "";
    public string Address { get; set; } = "";
}
public class Rental
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public int CustomerId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal DailyRate { get; set; }
    public decimal BaseCharge { get; set; }
    public string Status { get; set; } = "Active";
}
public class VehicleReturn
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public DateTime ReturnedOn { get; set; }
    public decimal LateFee { get; set; }
    public decimal DamageFee { get; set; }
    public string Notes { get; set; } = "";
}
public class Payment
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "Cash";
    public DateTime PaidOn { get; set; }
}
public class Maintenance
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public DateTime StartedOn { get; set; }
    public DateTime? CompletedOn { get; set; }
    public string Description { get; set; } = "";
    public decimal Cost { get; set; }
}
public class AuditLog
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string Action { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
