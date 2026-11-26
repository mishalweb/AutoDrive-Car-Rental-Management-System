using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AutoDrive.Data;
using AutoDrive.Models;
using AutoDrive.Services;
using AutoDrive.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
namespace AutoDrive.Views;
public partial class MainWindow : Window
{
    private readonly User user;
    private string page="Dashboard";
    private TableViewModel? table;
    public bool LogoutRequested {get;private set;}
    private bool Admin=>user.Role=="Admin";
    private static string Money(decimal value)=>$"BDT {value:N2}";
    private static string Date(DateTime value)=>value.ToString("yyyy-MM-dd");
    private static string Car(Vehicle v)=>$"{v.Make} {v.Model} ({v.Registration})";
    public MainWindow(User authenticated)
    {
        user=authenticated; InitializeComponent(); UserName.Text=user.Name;RoleName.Text=user.Role;
        var pages=new List<string>{"Dashboard","Vehicles","Customers","Rentals","Returns","Payments","Maintenance"};
        if(Admin)pages.AddRange(new[]{"Employees","Reports","Audit Log"});pages.Add("Settings");
        foreach(var p in pages){var b=new Button{Content=p,Tag=p,HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,5)};b.Click+=(_,_)=>ShowPage(p);Navigation.Children.Add(b);}
        ShowPage("Dashboard");
    }
    private void SignOut(object s,RoutedEventArgs e){LogoutRequested=true;Close();}
    private void ShowPage(string p)
    {
        try
        {
            page=p;PageTitle.Text=p;PageSubtitle.Text=p switch {"Dashboard"=>"Your fleet and rental activity at a glance.","Vehicles"=>"Manage the fleet and daily rental rates.","Rentals"=>"Start rentals and track active agreements.","Payments"=>"Record payments and export receipts.","Returns"=>"Close rentals and calculate additional charges.","Reports"=>"Payments received, grouped by day, month or year.",_=>"Manage AutoDrive records."};
            foreach(Button b in Navigation.Children)b.Background=Brush(b.Tag?.ToString()==p?"#31558D":"#18202D");
            Actions.Children.Clear();table=null;Search.Text="";DashboardContent.Children.Clear();
            bool dashboard=p is "Dashboard" or "Settings";Records.Visibility=dashboard?Visibility.Collapsed:Visibility.Visible;DashboardScroll.Visibility=dashboard?Visibility.Visible:Visibility.Collapsed;Search.Visibility=dashboard?Visibility.Collapsed:Visibility.Visible;
            using var db=new AppDbContext();
            switch(p)
            {
                case "Dashboard": Dashboard(db); break;
                case "Vehicles":
                    if(Admin){Action("+ Add vehicle",()=>EditVehicle());Action("Edit",()=>EditVehicle(Id()));Action("Delete",()=>DeleteVehicle(Id()));}
                    SetTable(new[]{"ID","Registration","Make","Model","Year","Category","Daily rate","Status"},db.Vehicles.ToList().Select(v=>new object?[]{v.Id,v.Registration,v.Make,v.Model,v.Year,v.Category,Money(v.DailyRate),v.Status}));break;
                case "Customers":
                    Action("+ Add customer",()=>EditCustomer());Action("Edit",()=>EditCustomer(Id()));if(Admin)Action("Delete",()=>DeleteCustomer(Id()));
                    SetTable(new[]{"ID","Name","Phone","Email","Licence","Address"},db.Customers.ToList().Select(c=>new object?[]{c.Id,c.Name,c.Phone,c.Email,c.License,c.Address}));break;
                case "Rentals":
                    Action("+ New rental",NewRental);Action("Process return",()=>ReturnRental(Id()));
                    SetTable(new[]{"ID","Vehicle","Customer","Start","Due","Base charge","Balance","Status"},db.Rentals.ToList().OrderByDescending(r=>r.Id).Select(r=>new object?[]{r.Id,Car(db.Vehicles.Find(r.VehicleId)!),db.Customers.Find(r.CustomerId)!.Name,Date(r.StartDate),Date(r.DueDate),Money(r.BaseCharge),Money(Balance(db,r)),r.Status}));break;
                case "Returns":
                    Action("+ Process return",()=>ReturnRental());
                    SetTable(new[]{"ID","Rental ID","Returned","Late fee","Damage fee","Notes"},db.Returns.ToList().OrderByDescending(r=>r.Id).Select(r=>new object?[]{r.Id,r.RentalId,Date(r.ReturnedOn),Money(r.LateFee),Money(r.DamageFee),r.Notes}));break;
                case "Payments":
                    Action("+ Record payment",AddPayment);Action("Export receipt",()=>Receipt(Id()));
                    SetTable(new[]{"ID","Rental ID","Amount","Method","Paid on"},db.Payments.ToList().OrderByDescending(x=>x.Id).Select(x=>new object?[]{x.Id,x.RentalId,Money(x.Amount),x.Method,Date(x.PaidOn)}));break;
                case "Maintenance":
                    if(Admin){Action("+ Start service",StartMaintenance);Action("Complete service",()=>CompleteMaintenance(Id()));}
                    SetTable(new[]{"ID","Vehicle","Started","Completed","Description","Cost"},db.MaintenanceRecords.ToList().OrderByDescending(x=>x.Id).Select(x=>new object?[]{x.Id,Car(db.Vehicles.Find(x.VehicleId)!),Date(x.StartedOn),x.CompletedOn.HasValue?Date(x.CompletedOn.Value):"In progress",x.Description,Money(x.Cost)}));break;
                case "Employees" when Admin:
                    Action("+ Add employee",()=>EditEmployee());Action("Edit / reset password",()=>EditEmployee(Id()));
                    SetTable(new[]{"ID","Name","Username","Role","Status"},db.Users.ToList().Select(x=>new object?[]{x.Id,x.Name,x.Username,x.Role,x.IsActive?"Active":"Disabled"}));break;
                case "Reports" when Admin:
                    Action("Daily",()=>Report("yyyy-MM-dd"));Action("Monthly",()=>Report("yyyy-MM"));Action("Yearly",()=>Report("yyyy"));Action("Export CSV",ExportCsv);Report("yyyy-MM");break;
                case "Audit Log" when Admin:
                    Action("Export CSV",ExportCsv);SetTable(new[]{"ID","Username","Action","Time"},db.AuditLogs.ToList().OrderByDescending(x=>x.Id).Select(x=>new object?[]{x.Id,x.Username,x.Action,x.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")}));break;
                case "Settings": Settings();break;
            }
            if(!dashboard) StatusLine.Text=$"{table?.Table.Rows.Count??0} record(s) • Select a row before editing or processing.";
        }catch(Exception ex){MessageBox.Show(ex.Message,"AutoDrive");}
    }
    private static SolidColorBrush Brush(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
    private void Action(string title,System.Action fn)
    {
        var b=new Button{Content=title,Margin=new Thickness(0,0,8,6)};b.Click+=(_,_)=>{try{fn();}catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"AutoDrive",MessageBoxButton.OK,MessageBoxImage.Warning);}};Actions.Children.Add(b);
    }
    private void SetTable(string[] columns,IEnumerable<object?[]> rows){table=new TableViewModel(columns,rows);Records.ItemsSource=table.Filter(Search.Text);StatusLine.Text=$"{table.Table.Rows.Count} record(s)";}
    private void GenerateColumn(object s,DataGridAutoGeneratingColumnEventArgs e){e.Column.MinWidth=e.PropertyName=="ID"?55:100;e.Column.Width=new DataGridLength(1,DataGridLengthUnitType.Star);}
    private void SearchChanged(object s,TextChangedEventArgs e){if(table!=null){var v=table.Filter(Search.Text);Records.ItemsSource=v;StatusLine.Text=$"{v.Count} matching record(s)";}}
    private int Id(){if(Records.SelectedItem is DataRowView row&&int.TryParse(row[0]?.ToString(),out int id))return id;throw new InvalidOperationException("Select a record first.");}
    private Dictionary<string,string>? Form(string title,params Field[] fields){var f=new EditorDialog(title,fields){Owner=this};return f.ShowDialog()==true?f.Values:null;}
    private static string Need(Dictionary<string,string> f,string key){var v=f[key];if(string.IsNullOrWhiteSpace(v))throw new InvalidOperationException($"{key} is required.");return v;}
    private static decimal Amount(string s){if(!decimal.TryParse(s,NumberStyles.Number,CultureInfo.InvariantCulture,out var v)||v<0||v>999999999999m||decimal.Round(v,2)!=v)throw new InvalidOperationException("Enter a nonnegative amount with at most two decimal places (e.g. 4500.00).");return v;}
    private static DateTime ParseDate(string s){if(!DateTime.TryParseExact(s,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d))throw new InvalidOperationException("Use date format YYYY-MM-DD.");return d.Date;}
    private static string Num(decimal v)=>v.ToString(CultureInfo.InvariantCulture);
    private static int Choice(string s){if(!int.TryParse(s.Split('|')[0].Trim(),out int id))throw new InvalidOperationException("Select a valid option.");return id;}
    private void Save(AppDbContext db,string activity){db.AuditLogs.Add(new AuditLog{Username=user.Username,Action=activity,CreatedAt=DateTime.Now});db.SaveChanges();ShowPage(page);}
    private void RequireAdmin(){if(!Admin)throw new InvalidOperationException("Administrator access required.");}
    private static decimal Balance(AppDbContext db,Rental r){var ret=db.Returns.SingleOrDefault(x=>x.RentalId==r.Id);return r.BaseCharge+(ret?.LateFee??0)+(ret?.DamageFee??0)-db.Payments.Where(x=>x.RentalId==r.Id).ToList().Sum(x=>x.Amount);}
    private void EditVehicle(int? id=null)
    {
        RequireAdmin();using var db=new AppDbContext();var v=id.HasValue?db.Vehicles.Find(id.Value)??throw new InvalidOperationException("Vehicle not found."):new Vehicle{Year=DateTime.Today.Year};
        var f=Form(id.HasValue?"Edit vehicle":"Add vehicle",new Field("Registration","Registration number",v.Registration),new Field("Make","Make",v.Make),new Field("Model","Model",v.Model),new Field("Year","Manufacture year",v.Year.ToString()),new Field("Category","Category",v.Category,new[]{"Sedan","SUV","Hatchback","Van","Luxury","Pickup"}),new Field("Rate","Daily rental rate (BDT)",Num(v.DailyRate)));if(f==null)return;
        v.Registration=Need(f,"Registration").ToUpperInvariant();v.Make=Need(f,"Make");v.Model=Need(f,"Model");if(!int.TryParse(f["Year"],out int y)||y<1900||y>DateTime.Today.Year+1)throw new InvalidOperationException("Invalid manufacture year.");v.Year=y;v.Category=Need(f,"Category");v.DailyRate=Amount(f["Rate"]);if(v.DailyRate<=0)throw new InvalidOperationException("Rate must be positive.");if(db.Vehicles.Any(x=>x.Registration==v.Registration&&x.Id!=v.Id))throw new InvalidOperationException("Registration already exists.");if(!id.HasValue)db.Vehicles.Add(v);Save(db,$"Saved vehicle {v.Registration}");
    }
    private void DeleteVehicle(int id){RequireAdmin();using var db=new AppDbContext();var v=db.Vehicles.Find(id)!;if(db.Rentals.Any(x=>x.VehicleId==id)||db.MaintenanceRecords.Any(x=>x.VehicleId==id))throw new InvalidOperationException("Cannot delete a vehicle with history.");if(MessageBox.Show($"Delete {Car(v)}?","Confirm",MessageBoxButton.YesNo)==MessageBoxResult.Yes){db.Vehicles.Remove(v);Save(db,$"Deleted vehicle {v.Registration}");}}
    private void EditCustomer(int? id=null)
    {
        using var db=new AppDbContext();var c=id.HasValue?db.Customers.Find(id.Value)??throw new InvalidOperationException("Customer not found."):new Customer();
        var f=Form(id.HasValue?"Edit customer":"Add customer",new Field("Name","Full name",c.Name),new Field("Phone","Phone number",c.Phone),new Field("Email","Email (optional)",c.Email),new Field("License","Driving licence number",c.License),new Field("Address","Address",c.Address));if(f==null)return;
        c.Name=Need(f,"Name");c.Phone=Need(f,"Phone");c.Email=f["Email"];c.License=Need(f,"License").ToUpperInvariant();c.Address=Need(f,"Address");if(c.Email.Length>0&&!System.Net.Mail.MailAddress.TryCreate(c.Email,out _))throw new InvalidOperationException("Invalid email.");if(db.Customers.Any(x=>x.License==c.License&&x.Id!=c.Id))throw new InvalidOperationException("Licence already exists.");if(!id.HasValue)db.Customers.Add(c);Save(db,$"Saved customer {c.Name}");
    }
    private void DeleteCustomer(int id){RequireAdmin();using var db=new AppDbContext();var c=db.Customers.Find(id)!;if(db.Rentals.Any(x=>x.CustomerId==id))throw new InvalidOperationException("Cannot delete a customer with rental history.");if(MessageBox.Show($"Delete {c.Name}?","Confirm",MessageBoxButton.YesNo)==MessageBoxResult.Yes){db.Customers.Remove(c);Save(db,$"Deleted customer {c.Name}");}}
    private void NewRental()
    {
        using var db=new AppDbContext();var cars=db.Vehicles.Where(x=>x.Status=="Available").ToList();var customers=db.Customers.ToList();if(cars.Count==0||customers.Count==0)throw new InvalidOperationException("An available vehicle and a registered customer are required.");
        var f=Form("Start rental",new Field("Vehicle","Available vehicle (daily rate)",Options:cars.Select(x=>$"{x.Id} | {Car(x)} – {Money(x.DailyRate)}").ToArray()),new Field("Customer","Customer",Options:customers.Select(x=>$"{x.Id} | {x.Name}").ToArray()),new Field("Due","Due date (YYYY-MM-DD)",Date(DateTime.Today.AddDays(1))));if(f==null)return;
        var start=DateTime.Today;var due=ParseDate(f["Due"]);if(due<start||due>start.AddYears(1))throw new InvalidOperationException("Due date must be today or within one year.");var car=db.Vehicles.Find(Choice(f["Vehicle"]))!;db.Entry(car).Reload();if(car.Status!="Available")throw new InvalidOperationException("Vehicle is no longer available.");int days=Math.Max(1,(due-start).Days);var total=days*car.DailyRate;
        if(MessageBox.Show($"{days} billable day(s) × {Money(car.DailyRate)} = {Money(total)}. Start rental?","Confirm rental",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        db.Rentals.Add(new Rental{VehicleId=car.Id,CustomerId=Choice(f["Customer"]),StartDate=start,DueDate=due,DailyRate=car.DailyRate,BaseCharge=total});car.Status="Rented";Save(db,$"Started rental for {car.Registration}");
    }
    private void ReturnRental(int? id=null)
    {
        using var db=new AppDbContext();var active=db.Rentals.Where(r=>r.Status=="Active").ToList();if(active.Count==0)throw new InvalidOperationException("No active rentals.");if(id.HasValue&&!active.Any(r=>r.Id==id))throw new InvalidOperationException("Select an active rental.");var options=active.Select(r=>$"{r.Id} | {Car(db.Vehicles.Find(r.VehicleId)!)}").ToArray();
        var f=Form("Process vehicle return",new Field("Rental","Active rental",id.HasValue?options.Single(o=>Choice(o)==id.Value):"",options),new Field("Damage","Damage charges (BDT)","0"),new Field("Notes","Inspection notes (optional)"));if(f==null)return;var r=db.Rentals.Find(Choice(f["Rental"]))!;if(r.Status!="Active")throw new InvalidOperationException("Rental already closed.");var late=Math.Max(0,(DateTime.Today-r.DueDate.Date).Days)*r.DailyRate;var damage=Amount(f["Damage"]);
        if(MessageBox.Show($"Late fee: {Money(late)}\nDamage fee: {Money(damage)}\nClose rental?","Confirm return",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        db.Returns.Add(new VehicleReturn{RentalId=r.Id,ReturnedOn=DateTime.Today,LateFee=late,DamageFee=damage,Notes=f["Notes"]});r.Status="Returned";db.Vehicles.Find(r.VehicleId)!.Status="Available";Save(db,$"Returned rental #{r.Id}");
    }
    private void AddPayment()
    {
        using var db=new AppDbContext();var open=db.Rentals.ToList().Where(r=>Balance(db,r)>0).ToList();if(open.Count==0)throw new InvalidOperationException("There are no outstanding balances.");
        var f=Form("Record payment",new Field("Rental","Rental and outstanding balance",Options:open.Select(r=>$"{r.Id} | {Money(Balance(db,r))}").ToArray()),new Field("Amount","Payment amount (BDT)"),new Field("Method","Payment method","Cash",new[]{"Cash","Card","Bank Transfer","Mobile Banking"}));if(f==null)return;
        var rental=db.Rentals.Find(Choice(f["Rental"]))!;var amount=Amount(f["Amount"]);if(amount<=0||amount>Balance(db,rental))throw new InvalidOperationException("Payment must be positive and not exceed the outstanding balance.");db.Payments.Add(new Payment{RentalId=rental.Id,Amount=amount,Method=f["Method"],PaidOn=DateTime.Now});Save(db,$"Recorded payment for rental #{rental.Id}");
    }
    private void Receipt(int id)
    {
        using var db=new AppDbContext();var p=db.Payments.Find(id)!;var r=db.Rentals.Find(p.RentalId)!;var customer=db.Customers.Find(r.CustomerId)!;var car=db.Vehicles.Find(r.VehicleId)!;
        var text=$"AUTODRIVE | PAYMENT RECEIPT\n----------------------------------------\nReceipt: P{p.Id:D5}\nRental: R{r.Id:D5}\nCustomer: {customer.Name}\nVehicle: {Car(car)}\nPaid on: {p.PaidOn:yyyy-MM-dd HH:mm}\nMethod: {p.Method}\nAmount paid: {Money(p.Amount)}\nCurrent rental balance: {Money(Balance(db,r))}\n----------------------------------------\nThank you for choosing AutoDrive.";
        var dialog=new SaveFileDialog{Filter="Text receipt (*.txt)|*.txt",FileName=$"AutoDrive-Receipt-{id}.txt"};if(dialog.ShowDialog(this)==true){File.WriteAllText(dialog.FileName,text,Encoding.UTF8);MessageBox.Show("Receipt exported.","AutoDrive");}
    }
    private void StartMaintenance()
    {
        RequireAdmin();using var db=new AppDbContext();var cars=db.Vehicles.Where(x=>x.Status=="Available").ToList();if(cars.Count==0)throw new InvalidOperationException("No available vehicles.");var f=Form("Start vehicle service",new Field("Vehicle","Vehicle",Options:cars.Select(x=>$"{x.Id} | {Car(x)}").ToArray()),new Field("Description","Service description"));if(f==null)return;var v=db.Vehicles.Find(Choice(f["Vehicle"]))!;if(v.Status!="Available")throw new InvalidOperationException("Vehicle unavailable.");db.MaintenanceRecords.Add(new Maintenance{VehicleId=v.Id,StartedOn=DateTime.Today,Description=Need(f,"Description")});v.Status="Maintenance";Save(db,$"Started maintenance for {v.Registration}");
    }
    private void CompleteMaintenance(int id)
    {
        RequireAdmin();using var db=new AppDbContext();var m=db.MaintenanceRecords.Find(id)!;if(m.CompletedOn.HasValue)throw new InvalidOperationException("Service already completed.");var f=Form("Complete maintenance",new Field("Cost","Final cost (BDT)","0"));if(f==null)return;m.Cost=Amount(f["Cost"]);m.CompletedOn=DateTime.Today;db.Vehicles.Find(m.VehicleId)!.Status="Available";Save(db,$"Completed maintenance #{id}");
    }
    private void EditEmployee(int? id=null)
    {
        RequireAdmin();using var db=new AppDbContext();var u=id.HasValue?db.Users.Find(id.Value)!:new User();if(u.Role=="Admin")throw new InvalidOperationException("Use Settings to change your administrator password.");
        var f=Form(id.HasValue?"Edit employee":"Add employee",new Field("Name","Full name",u.Name),new Field("Username","Username",u.Username),new Field("Password",id.HasValue?"New password (leave blank to keep current)":"Password (at least 8 characters)",Secret:true),new Field("Status","Account status",u.IsActive?"Active":"Disabled",new[]{"Active","Disabled"}));if(f==null)return;u.Name=Need(f,"Name");u.Username=Need(f,"Username").ToLowerInvariant();if(db.Users.Any(x=>x.Username==u.Username&&x.Id!=u.Id))throw new InvalidOperationException("Username already exists.");if(!id.HasValue||f["Password"].Length>0){if(f["Password"].Length<8)throw new InvalidOperationException("Use at least 8 password characters.");u.PasswordHash=PasswordService.Hash(f["Password"]);}u.IsActive=f["Status"]=="Active";u.Role="Employee";if(!id.HasValue)db.Users.Add(u);Save(db,$"Saved employee {u.Username}");
    }
    private void Report(string format){RequireAdmin();using var db=new AppDbContext();var rows=db.Payments.ToList().GroupBy(p=>p.PaidOn.ToString(format)).OrderByDescending(g=>g.Key).Select(g=>new object?[]{g.Key,g.Count(),Money(g.Sum(p=>p.Amount))});SetTable(new[]{"Period","Transactions","Payments received"},rows);}
    private void ExportCsv(){if(table==null)return;var d=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName=$"AutoDrive-{page.Replace(' ','-')}.csv"};if(d.ShowDialog(this)!=true)return;string Escape(string s){if(s.Length>0&&"=+-@\t\r".Contains(s[0]))s="'"+s;return "\""+s.Replace("\"","\"\"")+"\"";}var sb=new StringBuilder();sb.AppendLine(string.Join(",",table.Table.Columns.Cast<DataColumn>().Select(c=>Escape(c.ColumnName))));foreach(DataRowView row in table.Filter(Search.Text))sb.AppendLine(string.Join(",",row.Row.ItemArray.Select(x=>Escape(x?.ToString()??""))));File.WriteAllText(d.FileName,sb.ToString(),new UTF8Encoding(true));MessageBox.Show("CSV exported.","AutoDrive");}
    private void Settings(){DashboardContent.Children.Add(Panel("Account",$"{user.Name}\nUsername: {user.Username}\nRole: {user.Role}"));DashboardContent.Children.Add(Panel("Database",string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AUTODRIVE_SQLSERVER"))?$"SQLite • {AppDbContext.DataDirectory}":"SQL Server • configured through environment variable"));Action("Change password",ChangePassword);StatusLine.Text="AutoDrive • Local desktop edition";}
    private void ChangePassword(){var f=Form("Change password",new Field("Current","Current password",Secret:true),new Field("New","New password (at least 8 characters)",Secret:true),new Field("Confirm","Confirm new password",Secret:true));if(f==null)return;using var db=new AppDbContext();var u=db.Users.Find(user.Id)!;if(!PasswordService.Verify(f["Current"],u.PasswordHash))throw new InvalidOperationException("Current password is incorrect.");if(f["New"].Length<8||f["New"]!=f["Confirm"])throw new InvalidOperationException("Passwords must match and be at least 8 characters.");u.PasswordHash=PasswordService.Hash(f["New"]);Save(db,"Changed password");MessageBox.Show("Password changed.","AutoDrive");}
    private Border Panel(string title,string body){var p=new StackPanel();p.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Foreground=Brush("#A1AEC2"),Margin=new Thickness(0,0,0,9)});p.Children.Add(new TextBlock{Text=body,FontSize=19,TextWrapping=TextWrapping.Wrap});return new Border{Background=Brush("#1A2230"),CornerRadius=new CornerRadius(10),Padding=new Thickness(18),Margin=new Thickness(0,0,12,12),Child=p};}
    private void Dashboard(AppDbContext db)
    {
        Action("+ New rental",NewRental);var cars=db.Vehicles.ToList();var rentals=db.Rentals.ToList();var payments=db.Payments.ToList();var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
        grid.Children.Add(Panel("Total vehicles",cars.Count.ToString()));grid.Children.Add(Panel("Available",cars.Count(v=>v.Status=="Available").ToString()));grid.Children.Add(Panel("Active rentals",rentals.Count(r=>r.Status=="Active").ToString()));grid.Children.Add(Panel("Payments received",Money(payments.Sum(p=>p.Amount))));DashboardContent.Children.Add(grid);
        var middle=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};var chart=new StackPanel();chart.Children.Add(new TextBlock{Text="Revenue • Last 7 days",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,15)});var days=Enumerable.Range(0,7).Select(i=>DateTime.Today.AddDays(i-6)).ToArray();var amounts=days.Select(d=>payments.Where(p=>p.PaidOn.Date==d).Sum(p=>p.Amount)).ToArray();var max=Math.Max(1,amounts.Max());for(int i=0;i<7;i++){var row=new DockPanel{Margin=new Thickness(0,4,0,4)};var label=new TextBlock{Text=days[i].ToString("ddd"),Width=42};DockPanel.SetDock(label,Dock.Left);row.Children.Add(label);var value=new TextBlock{Text=Money(amounts[i]),Width=125,TextAlignment=TextAlignment.Right};DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);var bar=new Grid{Height=14,Background=Brush("#283447")};var col=new Grid();col.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength((double)(amounts[i]/max),GridUnitType.Star)});col.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength((double)(1-amounts[i]/max),GridUnitType.Star)});col.Children.Add(new Border{Background=Brush("#3979EB"),CornerRadius=new CornerRadius(3)});bar.Children.Add(col);row.Children.Add(bar);chart.Children.Add(row);}middle.Children.Add(new Border{Background=Brush("#1A2230"),CornerRadius=new CornerRadius(10),Padding=new Thickness(18),Margin=new Thickness(0,0,12,12),Child=chart});middle.Children.Add(Panel("Fleet status",$"Available: {cars.Count(x=>x.Status=="Available")}\nRented: {cars.Count(x=>x.Status=="Rented")}\nMaintenance: {cars.Count(x=>x.Status=="Maintenance")}\nOverdue: {rentals.Count(x=>x.Status=="Active"&&x.DueDate<DateTime.Today)}"));DashboardContent.Children.Add(middle);
        DashboardContent.Children.Add(new TextBlock{Text="Recent rentals",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,10)});var recent=new TableViewModel(new[]{"ID","Vehicle","Customer","Due","Status"},rentals.OrderByDescending(r=>r.Id).Take(8).Select(r=>new object?[]{r.Id,Car(db.Vehicles.Find(r.VehicleId)!),db.Customers.Find(r.CustomerId)!.Name,Date(r.DueDate),r.Status}));var dg=new DataGrid{ItemsSource=recent.Table.DefaultView,MinHeight=100,MaxHeight=420};dg.AutoGeneratingColumn+=GenerateColumn;DashboardContent.Children.Add(dg);StatusLine.Text="Live database totals • BDT";
    }
}
