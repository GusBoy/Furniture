using BigCommerce.Apps.Auth;
using BigCommerce.Apps.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BigCommerce.Apps;

public static class DependencyInjection
{
    /// <summary>
    /// The "BigCommerce" options (validated at start-up), the signed-payload verifier and the OAuth client with its timeout.
    /// Needs a <see cref="TimeProvider"/> in the container (the apps register <see cref="TimeProvider.System"/>).
    /// </summary>
    public static IServiceCollection AddBigCommerceAppAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BigCommerceOptions>().Bind(configuration.GetSection(BigCommerceOptions.Section)).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<ISignedPayloadVerifier, SignedPayloadVerifier>();
        services.AddHttpClient<IBigCommerceOAuthClient, BigCommerceOAuthClient>((sp, http) =>
            http.Timeout = TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<BigCommerceOptions>>().Value.ApiTimeoutSeconds));
        return services;
    }
}
