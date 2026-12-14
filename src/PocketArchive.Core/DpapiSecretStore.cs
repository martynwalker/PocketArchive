using System.Security.Cryptography;
using System.Text;

namespace PocketArchive.Core;

public static class DpapiSecretStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("PocketArchive-v1");

    public static void SaveApiKey(string apiKey)
    {
        AppPaths.Ensure();
        var plain = Encoding.UTF8.GetBytes(apiKey.Trim());
        var cipher = ProtectedData.Protect(plain, Entropy, DataProtectionScope.LocalMachine);
        File.WriteAllBytes(AppPaths.SecretFile, cipher);
    }

    public static string? ReadApiKey()
    {
        if (!File.Exists(AppPaths.SecretFile))
            return null;

        var cipher = File.ReadAllBytes(AppPaths.SecretFile);
        var plain = ProtectedData.Unprotect(cipher, Entropy, DataProtectionScope.LocalMachine);
        return Encoding.UTF8.GetString(plain);
    }
}
