using FurnitureCommon.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FilterApp.Web.Models;

/// <summary>The form page. <see cref="Settings"/> is null while the store has no settings file yet.</summary>
public sealed record SettingsViewModel(FilterSettings? Settings, string? Message, string? SynonymsError = null)
{
    /// <summary>The sorting choices. A file saved by the generator may lack them, so the defaults fill in.</summary>
    public IEnumerable<SelectListItem> SortingChoices()
    {
        var choices = Settings?.RatingList is { Count: > 0 } list ? list : Defaults().RatingList;
        return choices.Select(c => new SelectListItem(c.Text, c.Value, string.Equals(c.Value, Settings?.SortingValue, StringComparison.Ordinal)));
    }

    private static FilterSettings Defaults()
    {
        var settings = new FilterSettings();
        settings.Init();
        return settings;
    }
}
