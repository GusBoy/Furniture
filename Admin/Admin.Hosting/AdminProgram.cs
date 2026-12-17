using Furniture.LegacyConfig;
using Microsoft.AspNetCore.Builder;

namespace Admin.Hosting;

/// <summary>
/// Main of both admin hosts. <c>--prepare-config &lt;old Web.config&gt; [--out &lt;file&gt;] [--force]</c> writes the old
/// Web.config, made readable on .NET 10, as "{host}.dll.config" next to the host and exits; anything else runs the site.
/// </summary>
public static class AdminProgram
{
    public static async Task<int> RunAsync(string[] args, AdminApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var prepared = PrepareConfigCommand.Run(args, PrepareSpec(app), Console.Out, Console.Error);
        if (prepared is { } exitCode)
        {
            return exitCode;
        }

        await using var site = Build(args, app);
        await site.RunAsync().ConfigureAwait(false);
        return 0;
    }

    public static WebApplication Build(string[] args, AdminApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var builder = WebApplication.CreateBuilder(args);
        builder.AddAdminHost(app);
        var site = builder.Build();
        site.UseAdminHost();
        return site;
    }

    /// <summary>What --prepare-config does for this site: the old Web.config, every unknown section ignored.</summary>
    public static PrepareConfigSpec PrepareSpec(AdminApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return new PrepareConfigSpec(
            app.LegacySourceName,
            Path.Combine(AppContext.BaseDirectory, app.LegacyUi.GetName().Name + ".Web.dll.config"),
            legacy => LegacyConfigDocument.Prepare(legacy));
    }
}
