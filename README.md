# AutoDrive — Car Rental Management System

A Windows desktop car rental application written in C# and WPF. Dark charcoal and blue interface, local persistent database, administrator and employee accounts, and end-to-end rental processing.

## Getting started (Windows)

1. Extract this ZIP to a normal folder, e.g. `C:\Projects\AutoDrive`.
2. Install the **.NET 10 SDK** from https://dotnet.microsoft.com/download/dotnet/10.0 and a Visual Studio version that supports .NET 10 (Visual Studio 2026 or later) with the **.NET desktop development** workload. Alternatively, use the .NET CLI and any editor.
3. Open `AutoDrive.sln` in Visual Studio. Allow NuGet restore to finish. Set AutoDrive as the startup project if necessary and press F5 (or Ctrl+F5).
4. Sign in using one of the sample accounts below. The database and sample cars are created automatically at first run. No SQL Server installation is required for the default SQLite mode.

Or, in PowerShell inside the extracted project folder:

```powershell
dotnet --list-sdks
dotnet restore
dotnet build
dotnet run --project AutoDrive.csproj
```

### Demo accounts

| Role | Username | Password |
| --- | --- | --- |
| Administrator | `admin` | `Admin@123` |
| Employee | `employee` | `Employee@123` |

These are **demo credentials**. Change both passwords before entering real data. Passwords are salted and hashed with PBKDF2-SHA256. The application is a learning/portfolio project, not production-ready software.

## Included modules

- Dashboard: live fleet counts, active and overdue rentals, seven-day payment chart, recent rentals.
- Authentication: sign in/out, admin and employee permissions, password change.
- Vehicles: add, edit, search, delete vehicles without history; status is updated through rental and maintenance workflows.
- Customers: create, update, search, delete customers without rentals.
- Rentals: immediate vehicle rental, daily rates and due dates, availability check, payment balance.
- Returns: close rental, calculate late fee, record damage charges, release vehicle.
- Payments: partial/full payment, outstanding balance validation, text receipt export.
- Maintenance: mark vehicle unavailable for servicing, complete maintenance and record cost.
- Employees: admin creates or updates employee accounts, resets passwords and enables/disables accounts.
- Reports: cash received by day/month/year, CSV export.
- Audit log: sign-ins and record-changing actions, CSV export.
- Settings: account, database location and change password.

### Database configuration

**Default: SQLite** using Entity Framework Core. The application creates `%LOCALAPPDATA%\AutoDrive\autodrive.db` on first launch. Close the application before backing up the file. To reset the sample data, close the app and rename the database file (do not delete a database containing important records).

**Optional: SQL Server** via EF Core SQL Server provider. Install SQL Server Express/Developer or LocalDB. For example, for LocalDB, run in PowerShell:

```powershell
$env:AUTODRIVE_SQLSERVER = 'Server=(localdb)\MSSQLLocalDB;Database=AutoDrive;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run --project AutoDrive.csproj
```

The environment variable must be set for the process launching the app. An empty new database is initialized using `EnsureCreated()`, not migrations. Use a fresh database name; this project does not migrate existing schemas. The configured SQL Server account needs database creation or schema setup permission. The sample is designed for single-workstation use; concurrent multi-user booking requires additional database transaction/concurrency protection and testing. The optional SQL Server configuration has not been runtime-tested.

### Business rules

- Vehicles are Available, Rented or Maintenance.
- Rentals begin today; advance reservations are not implemented.
- Billable days = max(1, due date − start date in calendar days).
- Base charge = billable days × agreed daily rate (stored on rental).
- Late fee = max(0, return date − due date) × agreed daily rate.
- Early returns do not reduce the agreed base charge. Damage fees are manually assessed.
- Balance = base charge + late fee + damage fee − payments. Overpayments are rejected.
- Currency: BDT. Payments are recorded manually; no external payment gateway.
- Reports show payments received, not profit or accrual revenue. Receipts are text files, not PDFs.

## Source layout

```text
AutoDrive/
  AutoDrive.sln
  AutoDrive.csproj
  App.xaml / App.xaml.cs
  Models/Entities.cs
  Data/AppDbContext.cs
  Services/PasswordService.cs
  ViewModels/TableViewModel.cs
  Views/LoginWindow.xaml / .cs
  Views/MainWindow.xaml / .cs
  Views/EditorDialog.cs
  TESTING.md
```

Architecture: WPF XAML views, EF Core data layer and a table view model. Business workflow handlers reside in the main window code-behind for ease of learning; this is not a strict full MVVM implementation. A future refactor can move the workflow handlers into service classes and ICommand-based view models.

## Build a Windows release

```powershell
dotnet publish AutoDrive.csproj -c Release -r win-x64 --self-contained true -o publish
```

Run `publish\AutoDrive.exe` on Windows. This command builds the executable locally; no compiled EXE is included in this ZIP.

## GitHub

After creating an empty GitHub repository named `AutoDrive-Car-Rental-Management-System`, run:

```powershell
git init
git add .
git commit -m "Initial AutoDrive WPF car rental management system"
git branch -M main
git remote add origin https://github.com/YOUR-USERNAME/AutoDrive-Car-Rental-Management-System.git
git push -u origin main
```

Replace YOUR-USERNAME. The database, build outputs and local configuration are ignored. Do not commit real customer records or passwords.

## Verification status

Source files were generated and the XML/project archive checked. The generation environment does not provide Windows, WPF or a .NET SDK, so compiling, launching and executing the test scenarios must be done on Windows. See `TESTING.md` for the suggested acceptance checks. No runtime test results are claimed.

## Application Screenshots

### Login Page
![Login](screenshots/login.png)

### Admin Dashboard
![Dashboard](screenshots/dashboard.png)

### Vehicle Management
![Vehicles](screenshots/vehicles.png)

### Customer Management
![Customers](screenshots/customers.png)

### Rental Management
![Rentals](screenshots/rentals.png)
