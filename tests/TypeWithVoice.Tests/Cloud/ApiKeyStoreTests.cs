using System.Text;
using TypeWithVoice.Core.Cloud;
using Xunit;

namespace TypeWithVoice.Tests.Cloud;

public sealed class ApiKeyStoreTests : IDisposable
{
    private const string Key = "sk-or-v1-0123456789abcdef";
    private readonly string _folder = Directory.CreateTempSubdirectory("twv-key-").FullName;

    private string KeyFile => Path.Combine(_folder, "data", "key.bin");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact(DisplayName = "CLOUD-03 the saved key is not readable in any file and comes back for the same user")]
    public void Key_is_encrypted()
    {
        new ApiKeyStore(KeyFile).Save($"  {Key}\r\n");

        var file = Assert.Single(Directory.GetFiles(_folder, "*", SearchOption.AllDirectories));
        var bytes = File.ReadAllBytes(file);
        foreach (var encoding in new[] { Encoding.UTF8, Encoding.Unicode })
        {
            Assert.Equal(-1, bytes.AsSpan().IndexOf(encoding.GetBytes(Key[..8])));
        }

        Assert.Equal(Key, new ApiKeyStore(KeyFile).Load());
    }

    [Fact(DisplayName = "CLOUD-03 the key is locked to the Windows user, not to the whole PC")]
    public void Key_belongs_to_the_user()
    {
        const int FlagsOffset = 40;
        const int LocalMachine = 4;
        new ApiKeyStore(KeyFile).Save(Key);

        Assert.Equal(0, BitConverter.ToInt32(File.ReadAllBytes(KeyFile), FlagsOffset) & LocalMachine);
    }

    [Fact(DisplayName = "CLOUD-08 the key from Windows is used only while none is saved in the app, and is never copied")]
    public void Key_from_windows()
    {
        var store = new ApiKeyStore(KeyFile, () => " from-windows ");
        Assert.Equal("from-windows", store.Load());
        Assert.False(store.IsSavedHere);
        Assert.False(File.Exists(KeyFile));

        store.Save(Key);
        Assert.Equal(Key, store.Load());
        Assert.True(store.IsSavedHere);

        Assert.Null(new ApiKeyStore(Path.Combine(_folder, "none.bin"), () => " ").Load());
    }

    [Fact(DisplayName = "CLOUD-03 a missing, damaged or deleted key is no key")]
    public void No_key()
    {
        var store = new ApiKeyStore(KeyFile);
        store.Save("");
        Assert.Null(store.Load());

        store.Save(Key);
        File.WriteAllBytes(KeyFile, [1, 2, 3]);
        Assert.Null(store.Load());

        store.Save(Key);
        store.Save(" ");
        Assert.Null(store.Load());
        Assert.False(File.Exists(KeyFile));
    }
}
