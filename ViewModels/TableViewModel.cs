using System.Data;
namespace AutoDrive.ViewModels;
public sealed class TableViewModel
{
    public DataTable Table { get; } = new();
    public TableViewModel(string[] columns, IEnumerable<object?[]> rows)
    {
        foreach(var column in columns) Table.Columns.Add(column,typeof(string));
        foreach(var row in rows) Table.Rows.Add(row.Select(x=>(object)(x?.ToString()??"")).ToArray());
    }
    public DataView Filter(string search)
    {
        var view = new DataView(Table);
        if (string.IsNullOrWhiteSpace(search)) return view;
        // Copy only matching rows; avoid expression injection and special-character issues.
        var result=Table.Clone();
        foreach(DataRow row in Table.Rows)
            if(row.ItemArray.Any(v=>v?.ToString()?.Contains(search,StringComparison.OrdinalIgnoreCase)==true)) result.ImportRow(row);
        return result.DefaultView;
    }
}
