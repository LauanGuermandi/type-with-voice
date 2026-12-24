using System.Windows;
using TypeWithVoice.Core.Windows;
using Xunit;

namespace TypeWithVoice.Tests.Windows;

[Trait("Category", "Models")]
[Collection("Engines")]
public sealed class TextInserterTests : IDisposable
{
    private readonly TestWindow _window = new();
    private readonly TextInserter _inserter = new();

    public void Dispose()
    {
        _inserter.Dispose();
        _window.Dispose();
    }

    [Fact(DisplayName = "DICT-03 inserts the text at the cursor of the original window")]
    public async Task Inserts_at_cursor()
    {
        _window.Type("antes depois", caret: 6);

        Assert.True(await _inserter.InsertAsync(_window.Handle, "# Título\n\n- ação 🎤 "));

        Assert.Equal("antes # Título\r\n\r\n- ação 🎤 depois", _window.Text);
    }

    [Fact(DisplayName = "DICT-04 gives back the clipboard as it was before")]
    public async Task Restores_clipboard()
    {
        _window.OnWindow(() =>
        {
            var data = new DataObject();
            data.SetText("texto do usuário");
            data.SetData(DataFormats.Html, "<b>texto</b>");
            data.SetData("TypeWithVoice.Test", new MemoryStream([1, 2, 3]));
            Clipboard.SetDataObject(data, copy: true);
            return true;
        });

        Assert.True(await _inserter.InsertAsync(_window.Handle, "ditado"));

        var (text, html, custom) = _window.OnWindow(() => (Clipboard.GetText(), Clipboard.GetData(DataFormats.Html) as string,
            ((MemoryStream)Clipboard.GetData("TypeWithVoice.Test")!).ToArray()));
        Assert.Equal("texto do usuário", text);
        Assert.Equal("<b>texto</b>", html);
        Assert.Equal([1, 2, 3], custom.Take(3));
        Assert.Equal("ditado", _window.Text);
    }

    [Fact(DisplayName = "DICT-04 leaves no dictated text behind when the clipboard was empty")]
    public async Task Leaves_empty_clipboard_empty()
    {
        _window.OnWindow(() =>
        {
            Clipboard.Clear();
            return true;
        });

        Assert.True(await _inserter.InsertAsync(_window.Handle, "ditado"));

        Assert.False(_window.OnWindow(Clipboard.ContainsText));
    }

    [Fact(DisplayName = "DICT-09 reports a window that refuses the text")]
    public async Task Reports_refusal()
    {
        _window.OnWindow(() =>
        {
            Clipboard.SetText("texto do usuário");
            return true;
        });
        _window.MakeReadOnly();

        Assert.False(await _inserter.InsertAsync(_window.Handle, "ditado"));

        Assert.Equal("texto do usuário", _window.OnWindow(Clipboard.GetText));
        Assert.Equal("", _window.Text);
    }

    [Fact(DisplayName = "DICT-09 types nothing when the original window is out of focus or closed")]
    public async Task Reports_lost_window()
    {
        using var other = new TestWindow();

        Assert.False(await _inserter.InsertAsync(_window.Handle, "ditado"));
        Assert.Equal("", other.Text);

        _window.Close();
        other.Focus();
        Assert.False(await _inserter.InsertAsync(_window.Handle, "ditado"));
        Assert.Equal("", other.Text);
    }
}
