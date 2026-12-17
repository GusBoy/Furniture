using System.Reflection;

namespace Admin.Hosting;

/// <summary>One admin site.</summary>
/// <param name="Name">Furniture5 or ClientWeb; names the cookies, the data protection keys and the logs.</param>
/// <param name="LegacyUi">The assembly with the ported controllers and views (Admin.Furniture5, Admin.ClientWeb).</param>
/// <param name="LegacySourceName">The old config file, as --prepare-config's usage text names it.</param>
public sealed record AdminApp(string Name, Assembly LegacyUi, string LegacySourceName);
