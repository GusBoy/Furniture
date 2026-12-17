namespace FilterApp.Application;

/// <summary>Texts the merchant sees, kept word for word from the legacy app.</summary>
public static class AppMessages
{
    public const string NotInstalled =
        "The app is not installed on this store. Please install it again from your BigCommerce control panel.";

    public const string NotReady = "The filter settings are not ready yet.";

    public const string MissingScope =
        "The filters need additional permissions in your store. Please remove the app and install it again " +
        "from your BigCommerce control panel, then approve the requested permissions.";

    public const string NotSaved = "The settings were not saved.";

    public const string SaveFailed = "The settings could not be saved. Please try again later.";

    public const string OpenFailed = "The app could not be opened. Please try again later or contact support.";

    public const string PayloadInvalid = "The signed request from BigCommerce could not be validated.";

    public const string PayloadEmpty = "The signed request from BigCommerce was empty.";

    /// <summary>New: the legacy app redirected to "/" silently when the token exchange failed.</summary>
    public const string InstallFailed =
        "The app could not be installed. Please try again from your BigCommerce control panel.";

    /// <summary>New: the legacy app showed an empty form when the store cookie was missing.</summary>
    public const string OpenFromControlPanel = "Please open the app from your BigCommerce control panel.";
}
