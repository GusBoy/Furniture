using Admin.Hosting;

namespace Admin.Furniture5.Web;

/// <summary>Entry point of the Furniture5 admin site.</summary>
public sealed class Program
{
    private Program()
    {
    }

    public static AdminApp App { get; } = new("Furniture5", typeof(global::Furniture5.LegacyUiMarker).Assembly, "Web.config of the old Furniture5 site");

    public static Task<int> Main(string[] args) => AdminProgram.RunAsync(args, App);
}
