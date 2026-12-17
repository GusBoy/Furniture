using System.Xml.Linq;

namespace Admin.Tests.Fakes;

/// <summary>Web.config documents shaped like the old sites' files. Every user and value here is made up.</summary>
internal static class Configs
{
    public const string AdminUser = "admin";
    public const string AdminPassword = "Correct-Horse-1";
    public const string OtherUser = "Ops.Team";
    public const string OtherPassword = "p@ss word";

    public static string DefaultUsers { get; } =
        $"<user name=\"{AdminUser}\" password=\"{AdminPassword}\" /><user name=\"{OtherUser}\" password=\"{OtherPassword}\" />";

    public static string WebConfig(string format = "Clear", string? users = null, string timeout = "45") => $"""
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <configSections>
            <section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework" requirePermission="false" />
          </configSections>
          <appSettings>
            <add key="webpages:Version" value="3.0.0.0" />
            <add key="Warehouse" value="test-warehouse" />
          </appSettings>
          <system.web>
            <authentication mode="Forms">
              <forms loginUrl="~/Account/Login" timeout="{timeout}">
                <credentials passwordFormat="{format}">
                  {users ?? DefaultUsers}
                </credentials>
              </forms>
            </authentication>
            <compilation debug="true" targetFramework="4.8" />
            <customErrors mode="Off" />
          </system.web>
          <system.webServer>
            <modules><remove name="FormsAuthentication" /></modules>
          </system.webServer>
          <runtime>
            <assemblyBinding xmlns="urn:schemas-microsoft-com:asm.v1" />
          </runtime>
          <entityFramework>
            <providers />
          </entityFramework>
          <system.codedom />
        </configuration>
        """;

    public static XDocument Document(string format = "Clear", string? users = null, string timeout = "45") =>
        XDocument.Parse(WebConfig(format, users, timeout));

    /// <summary>A temp file that deletes itself.</summary>
    public static TempFile File(string content) => new(content);

    internal sealed class TempFile : IDisposable
    {
        public TempFile(string content)
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "admin-tests-" + Guid.NewGuid().ToString("N") + ".config");
            System.IO.File.WriteAllText(Path, content);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (System.IO.File.Exists(Path))
            {
                System.IO.File.Delete(Path);
            }
        }
    }
}
