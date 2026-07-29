using DynamicCompoundCalculator.Models;
using Microsoft.Maui.Graphics;

namespace DynamicCompoundCalculator.Android.Controls;

public enum MobileChartKind { Balance, PrincipalProfit, DailyProfit, Drawdown }

/// <summary>基于 MAUI Graphics 的原生 Android 图表，不使用 WebView。</summary>
public sealed class SimulationChartView : GraphicsView
{
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
        nameof(ItemsSource), typeof(IEnumerable<DailyResult>), typeof(SimulationChartView), null,
        propertyChanged: (bindable, _, _) => ((SimulationChartView)bindable).RefreshDrawable());

    public static readonly BindableProperty ChartKindProperty = BindableProperty.Create(
        nameof(ChartKind), typeof(MobileChartKind), typeof(SimulationChartView), MobileChartKind.Balance,
        propertyChanged: (bindable, _, _) => ((SimulationChartView)bindable).RefreshDrawable());

    public static readonly BindableProperty SmoothProperty = BindableProperty.Create(
        nameof(Smooth), typeof(bool), typeof(SimulationChartView), true,
        propertyChanged: (bindable, _, _) => ((SimulationChartView)bindable).RefreshDrawable());

    private readonly ChartDrawable _chart = new();

    public IEnumerable<DailyResult>? ItemsSource { get => (IEnumerable<DailyResult>?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public MobileChartKind ChartKind { get => (MobileChartKind)GetValue(ChartKindProperty); set => SetValue(ChartKindProperty, value); }
    public bool Smooth { get => (bool)GetValue(SmoothProperty); set => SetValue(SmoothProperty, value); }

    public SimulationChartView()
    {
        HeightRequest = 230;
        Drawable = _chart;
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, args) =>
        {
            var point = args.GetPosition(this);
            if (point is null || Width <= 0) return;
            _chart.HighlightRatio = Math.Clamp(point.Value.X / Width, 0, 1);
            Invalidate();
        };
        GestureRecognizers.Add(tap);
    }

    private void RefreshDrawable()
    {
        _chart.Rows = ItemsSource?.OrderBy(x => x.Date).ToArray() ?? [];
        _chart.Kind = ChartKind;
        _chart.Smooth = Smooth;
        Invalidate();
    }

    private sealed class ChartDrawable : IDrawable
    {
        public IReadOnlyList<DailyResult> Rows { get; set; } = [];
        public MobileChartKind Kind { get; set; }
        public bool Smooth { get; set; }
        public double? HighlightRatio { get; set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var text = Application.Current?.RequestedTheme == AppTheme.Dark ? Colors.White : Color.FromArgb("#182033");
            var muted = Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#8490A5") : Color.FromArgb("#718096");
            var grid = Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#293449") : Color.FromArgb("#E2E8F0");
            canvas.FontColor = text;
            canvas.FontSize = 11;

            if (Rows.Count == 0)
            {
                canvas.FontColor = muted; canvas.FontSize = 14;
                canvas.DrawString("计算后显示图表", dirtyRect, HorizontalAlignment.Center, VerticalAlignment.Center);
                return;
            }

            var plot = new RectF(dirtyRect.Left + 48, dirtyRect.Top + 14, Math.Max(1, dirtyRect.Width - 62), Math.Max(1, dirtyRect.Height - 42));
            canvas.StrokeColor = grid; canvas.StrokeSize = 1;
            for (var i = 0; i <= 4; i++)
            {
                var y = plot.Top + plot.Height * i / 4f;
                canvas.DrawLine(plot.Left, y, plot.Right, y);
            }

            var series = GetSeries(Rows, Kind);
            var allValues = series.SelectMany(x => x.Values).ToArray();
            var min = allValues.Min(); var max = allValues.Max();
            if (Kind is MobileChartKind.DailyProfit or MobileChartKind.Drawdown) { min = Math.Min(min, 0); max = Math.Max(max, 0); }
            if (Math.Abs(max - min) < 0.0000001) { max += 1; min -= 1; }
            var range = max - min;

            canvas.FontColor = muted; canvas.FontSize = 9;
            canvas.DrawString(Compact(max), dirtyRect.Left, plot.Top - 5, 43, 18, HorizontalAlignment.Right, VerticalAlignment.Center);
            canvas.DrawString(Compact(min), dirtyRect.Left, plot.Bottom - 9, 43, 18, HorizontalAlignment.Right, VerticalAlignment.Center);
            canvas.DrawString(Rows[0].Date.ToString("MM-dd"), plot.Left, plot.Bottom + 4, 60, 18, HorizontalAlignment.Left, VerticalAlignment.Center);
            canvas.DrawString(Rows[^1].Date.ToString("MM-dd"), plot.Right - 60, plot.Bottom + 4, 60, 18, HorizontalAlignment.Right, VerticalAlignment.Center);

            if (Kind == MobileChartKind.DailyProfit) DrawBars(canvas, plot, series[0].Values, min, range);
            else
            {
                foreach (var item in series) DrawLine(canvas, plot, item.Values, item.Color, min, range, Smooth);
            }

            if (Kind == MobileChartKind.Balance) DrawBalanceMarkers(canvas, plot, min, range);
            if (HighlightRatio is { } ratio) DrawHighlight(canvas, dirtyRect, plot, ratio, text, muted);
        }

        private void DrawBars(ICanvas canvas, RectF plot, IReadOnlyList<double> values, double min, double range)
        {
            var zeroY = MapY(0, plot, min, range);
            var stride = plot.Width / Math.Max(1, values.Count);
            var barWidth = Math.Max(1, stride * .75f);
            for (var i = 0; i < values.Count; i++)
            {
                var x = plot.Left + (i + .5f) * stride;
                var y = MapY(values[i], plot, min, range);
                canvas.FillColor = values[i] >= 0 ? Color.FromArgb("#16A779") : Color.FromArgb("#E25563");
                canvas.FillRectangle(x - barWidth / 2, Math.Min(y, zeroY), barWidth, Math.Max(1, Math.Abs(zeroY - y)));
            }
        }

        private static void DrawLine(ICanvas canvas, RectF plot, IReadOnlyList<double> source, Color color, double min, double range, bool smooth)
        {
            var maxPoints = Math.Min(source.Count, 700);
            var values = new double[maxPoints];
            for (var i = 0; i < maxPoints; i++)
            {
                var index = maxPoints == 1 ? 0 : (int)Math.Round(i * (source.Count - 1d) / (maxPoints - 1d));
                values[i] = source[index];
            }
            if (smooth && values.Length > 2)
            {
                var copy = values.ToArray();
                for (var i = 1; i < values.Length - 1; i++) values[i] = (copy[i - 1] + copy[i] * 2 + copy[i + 1]) / 4d;
            }
            var path = new PathF();
            for (var i = 0; i < values.Length; i++)
            {
                var x = plot.Left + plot.Width * i / Math.Max(1, values.Length - 1f);
                var y = MapY(values[i], plot, min, range);
                if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            canvas.StrokeColor = color; canvas.StrokeSize = 2.5f; canvas.DrawPath(path);
        }

        private void DrawBalanceMarkers(ICanvas canvas, RectF plot, double min, double range)
        {
            for (var i = 0; i < Rows.Count; i++)
            {
                var row = Rows[i];
                Color? color = row.DepositAmount > 0 ? Color.FromArgb("#16A779") : row.WithdrawalAmount > 0 ? Color.FromArgb("#E25563") : null;
                if (color is null) continue;
                var x = plot.Left + plot.Width * i / Math.Max(1, Rows.Count - 1f);
                var y = MapY((double)row.EndingBalance, plot, min, range);
                canvas.FillColor = color; canvas.FillCircle(x, y, 4);
            }
        }

        private void DrawHighlight(ICanvas canvas, RectF bounds, RectF plot, double ratio, Color text, Color muted)
        {
            var index = Math.Clamp((int)Math.Round(ratio * (Rows.Count - 1)), 0, Rows.Count - 1);
            var row = Rows[index];
            var x = plot.Left + plot.Width * (float)ratio;
            canvas.StrokeColor = Color.FromArgb("#7382FF"); canvas.StrokeSize = 1; canvas.DrawLine(x, plot.Top, x, plot.Bottom);
            var label = $"{row.Date:yyyy-MM-dd}  余额 {row.EndingBalance:N2}  净收益 {row.NetEarnings:N2}";
            canvas.FillColor = Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#202A3D") : Colors.White;
            canvas.FillRoundedRectangle(bounds.Left + 48, bounds.Top, bounds.Width - 62, 26, 6);
            canvas.FontColor = text; canvas.FontSize = 9;
            canvas.DrawString(label, bounds.Left + 54, bounds.Top + 3, bounds.Width - 74, 20, HorizontalAlignment.Left, VerticalAlignment.Center);
        }

        private static float MapY(double value, RectF plot, double min, double range) => plot.Bottom - (float)((value - min) / range) * plot.Height;

        private static IReadOnlyList<ChartSeries> GetSeries(IReadOnlyList<DailyResult> rows, MobileChartKind kind) => kind switch
        {
            MobileChartKind.PrincipalProfit =>
            [
                new(rows.Select(x => (double)x.ActualInvestedPrincipal).ToArray(), Color.FromArgb("#E69A2D")),
                new(rows.Select(x => (double)x.CumulativeProfit).ToArray(), Color.FromArgb("#16A779")),
                new(rows.Select(x => (double)x.EndingBalance).ToArray(), Color.FromArgb("#566BFF"))
            ],
            MobileChartKind.DailyProfit => [new(rows.Select(x => (double)x.NetEarnings).ToArray(), Color.FromArgb("#16A779"))],
            MobileChartKind.Drawdown => [new(rows.Select(x => -(double)x.DrawdownRate * 100).ToArray(), Color.FromArgb("#E25563"))],
            _ => [new(rows.Select(x => (double)x.EndingBalance).ToArray(), Color.FromArgb("#566BFF"))]
        };

        private static string Compact(double value) => Math.Abs(value) switch
        {
            >= 1_000_000_000 => $"{value / 1_000_000_000:0.#}B",
            >= 1_000_000 => $"{value / 1_000_000:0.#}M",
            >= 1_000 => $"{value / 1_000:0.#}K",
            _ => value.ToString("0.##")
        };

        private sealed record ChartSeries(IReadOnlyList<double> Values, Color Color);
    }
}
