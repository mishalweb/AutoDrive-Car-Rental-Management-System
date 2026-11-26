using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace AutoDrive.Views;
public record Field(string Key,string Label,string Value="",string[]? Options=null,bool Secret=false);
public sealed class EditorDialog : Window
{
    private readonly Dictionary<string,Control> fields=new();
    public Dictionary<string,string> Values { get; }=new();
    public EditorDialog(string title,IEnumerable<Field> definitions)
    {
        Title=title; Width=500; Height=660; MaxHeight=SystemParameters.WorkArea.Height-35; WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new DockPanel{Margin=new Thickness(24)}; Content=root;
        var heading=new TextBlock{Text=title,FontSize=24,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,20)}; DockPanel.SetDock(heading,Dock.Top); root.Children.Add(heading);
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,18,0,0)};
        var cancel=new Button{Content="Cancel",IsCancel=true,Background=new SolidColorBrush(Color.FromRgb(53,66,88))}; var save=new Button{Content="Save",IsDefault=true}; footer.Children.Add(cancel);footer.Children.Add(save); DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var panel=new StackPanel();root.Children.Add(new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        foreach(var f in definitions)
        {
            panel.Children.Add(new TextBlock{Text=f.Label,Margin=new Thickness(0,10,0,6)});
            Control c;
            if(f.Options is not null) { var combo=new ComboBox{ItemsSource=f.Options}; combo.SelectedItem=f.Options.Contains(f.Value)?f.Value:f.Options.FirstOrDefault(); c=combo; }
            else if(f.Secret) c=new PasswordBox();
            else c=new TextBox{Text=f.Value};
            fields.Add(f.Key,c);panel.Children.Add(c);
        }
        save.Click+=(_,_)=>{ foreach(var pair in fields) Values[pair.Key]=pair.Value switch {TextBox t=>t.Text.Trim(),PasswordBox p=>p.Password,ComboBox cb=>cb.SelectedItem?.ToString()??"",_=>""};DialogResult=true; };
    }
}
