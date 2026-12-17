using System.Reflection;
using Admin.Tests.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Admin.Tests.Characterization;

/// <summary>
/// Every action and view of the old sites is still there after the port. The snapshots in TestData were taken from the
/// old controllers and Views folders (block comments left out); the Account controller is the one intended change.
/// </summary>
public sealed class PortedSurfaceTests
{
    /// <summary>The Account controller after the port: Register is gone, sign-out is a POST, sign-in GET is a GET.</summary>
    private static readonly string[] NewAccount =
    [
        "Account Login GET anonymous",
        "Account Login POST anonymous",
        "Account Logout POST",
    ];

    public static TheoryData<string> Apps => new() { "Furniture5", "ClientWeb" };

    [Theory]
    [MemberData(nameof(Apps))]
    public void Every_old_action_is_still_there_with_its_method_and_guard(string app)
    {
        var actual = Actions(app);
        var expected = Snapshot("legacy-actions.txt", app)
            .Where(line => !line.StartsWith("Account ", StringComparison.Ordinal))
            .ToList();

        var missing = expected.Where(line => !actual.Contains(line)).ToList();

        Assert.True(missing.Count == 0, "Missing or changed: " + string.Join(", ", missing));
    }

    [Theory]
    [MemberData(nameof(Apps))]
    public void The_account_controller_is_the_new_one(string app) =>
        Assert.Equal(NewAccount, Actions(app).Where(line => line.StartsWith("Account ", StringComparison.Ordinal)).Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Apps))]
    public void No_action_is_open_to_strangers_except_sign_in(string app) =>
        Assert.All(Actions(app).Where(line => line.EndsWith(" anonymous", StringComparison.Ordinal)),
            line => Assert.StartsWith("Account Login ", line, StringComparison.Ordinal));

    [Theory]
    [MemberData(nameof(Apps))]
    public void Every_old_view_is_compiled_into_the_site(string app)
    {
        var compiled = new RazorCompiledItemLoader().LoadItems(LegacyUi(app)).Select(item => item.Identifier).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = Snapshot("legacy-views.txt", app).Where(view => !compiled.Contains(view)).ToList();

        Assert.True(missing.Count == 0, "Missing views: " + string.Join(", ", missing));
    }

    private static Assembly LegacyUi(string app) => app switch
    {
        "Furniture5" => Admin.Furniture5.Web.Program.App.LegacyUi,
        _ => Admin.ClientWeb.Web.Program.App.LegacyUi,
    };

    private static List<string> Snapshot(string file, string app) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "TestData", file))
            .Where(line => line.StartsWith(app + " ", StringComparison.Ordinal))
            .Select(line => line[(app.Length + 1)..].Trim())
            .ToList();

    /// <summary>"Controller Action GET|POST|ANY [anonymous]" for every action the site routes.</summary>
    private static HashSet<string> Actions(string app)
    {
        IServiceProvider services = app == "Furniture5"
            ? new AdminSite<Admin.Furniture5.Web.Program>().Services
            : new AdminSite<Admin.ClientWeb.Web.Program>().Services;
        var descriptors = services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>();
        return descriptors.Select(Describe).ToHashSet(StringComparer.Ordinal);
    }

    private static string Describe(ControllerActionDescriptor action)
    {
        var methods = action.ActionConstraints?.OfType<HttpMethodActionConstraint>().SelectMany(c => c.HttpMethods).ToArray() ?? [];
        var method = methods.Length == 0 ? "ANY" : string.Join("|", methods.Order(StringComparer.Ordinal));
        var anonymous = action.EndpointMetadata.OfType<IAllowAnonymous>().Any() ? " anonymous" : string.Empty;
        return $"{action.ControllerName} {action.ActionName} {method}{anonymous}";
    }
}
