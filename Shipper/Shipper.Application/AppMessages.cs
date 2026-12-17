namespace Shipper.Application;

/// <summary>Texts the merchant sees, in one place.</summary>
public static class AppMessages
{
    public const string Installed = "The Shipper app has been installed! Please activate it in the shipping options.";
    public const string InstallFailed = "The app could not be installed: BigCommerce did not accept the request. Please try again from the control panel.";
    public const string CarrierNotConnected = "The app is installed, but the carrier could not be registered in your store, so no rates will show yet. Please reinstall the app or contact support.";
    public const string OpenFromControlPanel = "Please open the app from the BigCommerce control panel.";
    public const string InvalidSignedPayload = "The signed request from BigCommerce could not be validated.";
    public const string Uninstalled = "The Shipper app has been uninstalled.";
    public const string NotInstalled = "This store has not installed the app. Please install it from the BigCommerce control panel.";
    public const string NoSkus = "Can't find the SKUs";
}
