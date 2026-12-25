using System.Security.Cryptography;
using System.Text;

namespace TypeWithVoice.Core.Cloud;

/// <summary>The user's OpenRouter key. Only the same Windows user can read it back.</summary>
/// <param name="shared">A key that the user keeps outside the app. It is used while none is saved here.</param>
public sealed class ApiKeyStore(string path, Func<string?>? shared = null)
{
    /// <summary>False while the key in use, if any, comes from outside the app, where the app cannot remove it.</summary>
    public bool IsSavedHere => Saved() is not null;

    /// <summary>Null when there is no key, or when this Windows user cannot read it.</summary>
    public string? Load() => Saved() ?? (shared?.Invoke()?.Trim() is { Length: > 0 } key ? key : null);

    private string? Saved()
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
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (key.Length == 0)
        {
            File.Delete(path);
            return;
        }

        var temporary = path + ".tmp";
        File.WriteAllBytes(temporary, ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser));
        File.Move(temporary, path, overwrite: true);
    }
}
