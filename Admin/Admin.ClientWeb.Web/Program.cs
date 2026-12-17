using Admin.Hosting;

namespace Admin.ClientWeb.Web;

/// <summary>Entry point of the ClientWeb admin site.</summary>
public sealed class Program
{
    private Program()
    {
    }

    public static AdminApp App { get; } = new("ClientWeb", typeof(global::ClientWeb.LegacyUiMarker).Assembly, "Web.config of the old ClientWeb site");

    public static Task<int> Main(string[] args) => AdminProgram.RunAsync(args, App);
}
