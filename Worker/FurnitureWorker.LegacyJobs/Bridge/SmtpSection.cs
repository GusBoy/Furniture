using System.Configuration;

// .NET (Core) has no System.Net.Configuration. The legacy SSettings reads <system.net><mailSettings><smtp> through this type,
// so a section with the same name, attributes and namespace keeps the linked code and the old config file unchanged.
// No machine.config declares the section on .NET 10, so `FurnitureWorker.Host --prepare-config` adds a <configSections>
// entry that points system.net/mailSettings/smtp at this type (LegacyConfigFile.Prepare).
namespace System.Net.Configuration
{
    public sealed class SmtpSection : ConfigurationSection
    {
        [ConfigurationProperty("from")]
        public string From
        {
            get => (string)this["from"];
            set => this["from"] = value;
        }

        [ConfigurationProperty("deliveryMethod", DefaultValue = "Network")]
        public string DeliveryMethod
        {
            get => (string)this["deliveryMethod"];
            set => this["deliveryMethod"] = value;
        }

        [ConfigurationProperty("network")]
        public SmtpNetworkElement Network => (SmtpNetworkElement)this["network"];
    }

    public sealed class SmtpNetworkElement : ConfigurationElement
    {
        [ConfigurationProperty("host")]
        public string Host
        {
            get => (string)this["host"];
            set => this["host"] = value;
        }

        [ConfigurationProperty("port", DefaultValue = 25)]
        public int Port
        {
            get => (int)this["port"];
            set => this["port"] = value;
        }

        [ConfigurationProperty("userName")]
        public string UserName
        {
            get => (string)this["userName"];
            set => this["userName"] = value;
        }

        [ConfigurationProperty("password")]
        public string Password
        {
            get => (string)this["password"];
            set => this["password"] = value;
        }

        [ConfigurationProperty("enableSsl", DefaultValue = false)]
        public bool EnableSsl
        {
            get => (bool)this["enableSsl"];
            set => this["enableSsl"] = value;
        }

        [ConfigurationProperty("defaultCredentials", DefaultValue = false)]
        public bool DefaultCredentials
        {
            get => (bool)this["defaultCredentials"];
            set => this["defaultCredentials"] = value;
        }

        [ConfigurationProperty("targetName")]
        public string TargetName
        {
            get => (string)this["targetName"];
            set => this["targetName"] = value;
        }
    }
}
