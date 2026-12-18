using System.Runtime.InteropServices;
using BlessedLine.Core;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace BlessedLine.Desktop;

internal sealed class TrayMenu : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly System.Drawing.Icon _symbol;
    private readonly Dictionary<QuotaDisplayState, Drawing.Icon> _badges = new();
    private QuotaDisplayState _badge;
    private string _lastText = "BlessedLine";

    public TrayMenu(Action open, Action mini, Action restore, Action clearPolicies, Action exit)
    {
        using var stream = System.Windows.Application.GetResourceStream(new Uri("Assets/BlessedLine.ico", UriKind.Relative)).Stream;
        using var icon = new System.Drawing.Icon(stream, 16, 16);
        _symbol = (System.Drawing.Icon)icon.Clone();
        _menu.Items.Add(TextCatalog.Format("TrayOpen"), null, (_, _) => open());
        _menu.Items.Add(TextCatalog.Format("TrayMini"), null, (_, _) => mini());
        _menu.Items.Add(TextCatalog.Format("RestoreWifi"), null, (_, _) => restore());
        _menu.Items.Add(TextCatalog.Format("ClearAllPolicies"), null, (_, _) => clearPolicies());
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(TextCatalog.Format("Exit"), null, (_, _) => exit());
        _icon = new Forms.NotifyIcon { Icon = _symbol, Text = "BlessedLine", ContextMenuStrip = _menu, Visible = true };
        _icon.DoubleClick += (_, _) => open();
        _icon.BalloonTipClicked += (_, _) => open();
    }

    public void Localize()
    {
        _menu.Items[0].Text = TextCatalog.Format("TrayOpen");
        _menu.Items[1].Text = TextCatalog.Format("TrayMini");
        _menu.Items[2].Text = TextCatalog.Format("RestoreWifi");
        _menu.Items[3].Text = TextCatalog.Format("ClearAllPolicies");
        _menu.Items[5].Text = TextCatalog.Format("Exit");
    }

    public void Update(string down, string up, string remaining)
    {
        var status = _badge switch
        {
            QuotaDisplayState.Warning => TextCatalog.Format("QuotaLowTitle"),
            QuotaDisplayState.Reached => TextCatalog.Format("LimitReached"),
            QuotaDisplayState.Inactive => TextCatalog.Format("TrayStatusInactive"),
            _ => remaining
        };
        var text = $"BlessedLine · {status}\n↓ {down}  ↑ {up}";
        var tooltip = text.Length <= 63 ? text : text[..(char.IsHighSurrogate(text[62]) ? 62 : 63)];
        if (_lastText == tooltip) return;
        _icon.Text = _lastText = tooltip;
    }

    public void Notify(string message) =>
        _icon.ShowBalloonTip(3500, "BlessedLine", message, Forms.ToolTipIcon.Info);

    public void UpdateBadge(QuotaDisplayState status, bool enabled)
    {
        status = enabled ? status : QuotaDisplayState.Normal;
        if (_badge == status) return;
        if (status == QuotaDisplayState.Normal) _icon.Icon = _symbol;
        else
        {
            if (!_badges.TryGetValue(status, out var badge))
            {
                badge = DrawBadge(status);
                _badges.Add(status, badge);
            }
            _icon.Icon = badge;
        }
        _badge = status;
    }

    private Drawing.Icon DrawBadge(QuotaDisplayState status)
    {
        using var bitmap = _symbol.ToBitmap();
        using var graphics = Drawing.Graphics.FromImage(bitmap);
        graphics.FillEllipse(Drawing.Brushes.White, 6, 6, 10, 10);
        using var fill = new Drawing.SolidBrush(status switch
        {
            QuotaDisplayState.Warning => Drawing.Color.FromArgb(141, 88, 12),
            QuotaDisplayState.Reached => Drawing.Color.FromArgb(170, 35, 28),
            _ => Drawing.Color.FromArgb(78, 89, 103)
        });
        graphics.FillEllipse(fill, 7, 7, 8, 8);
        if (status == QuotaDisplayState.Warning)
        {
            graphics.FillRectangle(Drawing.Brushes.White, 10, 8, 2, 3);
            graphics.FillRectangle(Drawing.Brushes.White, 10, 12, 2, 1);
        }
        else if (status == QuotaDisplayState.Reached) graphics.FillRectangle(Drawing.Brushes.White, 9, 9, 4, 4);
        else graphics.DrawLine(Drawing.Pens.White, 9, 11, 13, 11);
        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Drawing.Icon.FromHandle(handle);
            return (Drawing.Icon)icon.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
        foreach (var badge in _badges.Values) badge.Dispose();
        _symbol.Dispose();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint icon);
}
