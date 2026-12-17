using System.Security.Cryptography;
using System.Text;

namespace OrangeFilters.Analytics.Admin;

/// <summary>
/// The admin user as analytics keeps it (design, decision 8): HMAC-SHA256 of "store:user" with a server key. The BigCommerce user ID
/// and the e-mail are never stored; with the key changed, old hashes no longer match new ones, which is acceptable.
/// </summary>
public static class UserHash
{
    public static string Of(byte[] key, string storeHash, string user)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Convert.ToHexStringLower(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(storeHash + ":" + user)));
    }
}
