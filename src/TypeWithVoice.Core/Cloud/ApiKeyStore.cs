using System.Security.Cryptography;
using System.Text;

namespace TypeWithVoice.Core.Cloud;

/// <summary>The user's OpenRouter key. Only the same Windows user can read it back.</summary>
public sealed class ApiKeyStore(string path)
{
    /// <summary>Null when there is no key, or when this Windows user cannot read it.</summary>
    public string? Load()
    {
        try
        {
            return File.Exists(path)
                ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser))
                : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    /// <summary>An empty key deletes the saved one.</summary>
    public void Save(string key)
    {
        key = key.Trim();
        if (key.Length == 0)
        {
            File.Delete(path);
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllBytes(temporary, ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser));
        File.Move(temporary, path, overwrite: true);
    }
}
