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

        Assert.Equal("", _window.Text);
        await _inserter.Restored;
        Assert.Equal("texto do usuário", _window.OnWindow(Clipboard.GetText));
        Assert.Equal("", _window.Text);
    }

    [Fact(DisplayName = "DICT-09 a window that pastes late gets the dictated text, never the old clipboard")]
    public async Task Late_window_gets_dictation()
    {
        using var other = new TestWindow();
        other.OnWindow(() =>
        {
            Clipboard.SetText("senha antiga");
            return true;
        });
        _window.Focus();
        _window.Freeze(TimeSpan.FromSeconds(3));

        Assert.False(await _inserter.InsertAsync(_window.Handle, "ditado"));
        await _inserter.Restored;

        Assert.Equal("ditado", _window.Text);
        Assert.Equal("senha antiga", other.OnWindow(Clipboard.GetText));
    }

    [Fact(DisplayName = "DICT-09 the clipboard service of Windows reading the text does not count as a paste")]
    public async Task Service_read_is_not_a_paste()
    {
        using var other = new TestWindow();
        other.OnWindow(() =>
        {
            Clipboard.SetText("senha antiga");
            return true;
        });
        var reads = 0;
        // The first read made by this test stands for the service. The real one may also read at any time.
        using var inserter = new TextInserter(process => process != Environment.ProcessId || ++reads == 1);
        _window.Focus();
        _window.Freeze(TimeSpan.FromSeconds(3));

        var inserted = inserter.InsertAsync(_window.Handle, "ditado");
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.Equal("ditado", other.OnWindow(Clipboard.GetText));

        Assert.False(await inserted);
        await inserter.Restored;
        Assert.Equal("ditado", _window.Text);
        Assert.Equal("senha antiga", other.OnWindow(Clipboard.GetText));
    }

    [Fact(DisplayName = "DICT-04 a new dictation does not wait for a late window and still gives back the clipboard")]
    public async Task Next_dictation_ends_the_wait()
    {
        _window.OnWindow(() =>
        {
            Clipboard.SetText("texto do usuário");
            return true;
        });
        _window.MakeReadOnly();
        Assert.False(await _inserter.InsertAsync(_window.Handle, "primeiro"));
        using var other = new TestWindow();

        Assert.True(await _inserter.InsertAsync(other.Handle, "segundo").WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken));

        Assert.Equal("segundo", other.Text);
        Assert.Equal("texto do usuário", other.OnWindow(Clipboard.GetText));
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
