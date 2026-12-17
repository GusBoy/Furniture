using System.ComponentModel.DataAnnotations;

namespace FilterApp.Infrastructure.Options;

/// <summary>Where the per-store settings files live ("Storage" section; legacy key BigcommerceProductJsonPath).</summary>
public sealed class StorageOptions
{
    public const string Section = "Storage";

    /// <summary>The folder that holds one folder per store, each with settings.json.</summary>
    [Required]
    public string SettingsRoot { get; set; } = string.Empty;
}
