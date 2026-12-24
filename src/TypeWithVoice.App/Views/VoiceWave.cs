using System.Windows;
using System.Windows.Media;

namespace TypeWithVoice.App.Views;

/// <summary>The drawing of the first screen: a voice that becomes a text cursor in the middle. It does not listen to anything.</summary>
public sealed class VoiceWave : FrameworkElement
{
    private static readonly double[] Bars =
        [50, 28, 54, 46, 43, 53, 28, 45, 36, 29, 33, 18, 24, 18, 14, 14, 9, 10, 9, 8, 7, 6, 6];

    public static readonly DependencyProperty BarProperty = Register(nameof(Bar));
    public static readonly DependencyProperty CursorBarProperty = Register(nameof(CursorBar));

    public Brush? Bar { get => (Brush?)GetValue(BarProperty); set => SetValue(BarProperty, value); }

    public Brush? CursorBar { get => (Brush?)GetValue(CursorBarProperty); set => SetValue(CursorBarProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(0, 72);

    protected override void OnRender(DrawingContext drawing)
    {
        var (x, y) = (ActualWidth / 2, ActualHeight / 2);
        for (var i = 0; i < Bars.Length; i++)
        {
            drawing.PushOpacity(Math.Max(0.16, 1 - i * 0.04));
            foreach (var side in new[] { -1, 1 })
            {
                drawing.DrawRoundedRectangle(Bar, null, new Rect(x + side * (20.6 + i * 12.6) - 3, y - Bars[i] / 2, 6, Bars[i]), 3, 3);
            }

            drawing.Pop();
        }

        drawing.DrawRectangle(CursorBar, null, new Rect(x - 2.5, y - 32, 5, 64));
        drawing.DrawRoundedRectangle(CursorBar, null, new Rect(x - 9.5, y - 34.5, 19, 5), 2.5, 2.5);
        drawing.DrawRoundedRectangle(CursorBar, null, new Rect(x - 9.5, y + 29.5, 19, 5), 2.5, 2.5);
    }

    private static DependencyProperty Register(string name) => DependencyProperty.Register(
        name, typeof(Brush), typeof(VoiceWave), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
}
