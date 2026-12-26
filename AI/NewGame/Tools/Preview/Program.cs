using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using UnityEngine;
using Application = System.Windows.Forms.Application;
using Input = UnityEngine.Input;

internal sealed class PreviewWindow : Form
{
    internal const string Title = "末日远征  /  07 号公路  ·  .NET 离线预览";
    readonly Timer timer = new() { Interval = 15 };
    readonly Stopwatch clock = new();
    readonly Preview preview;

    public PreviewWindow(Preview preview)
    {
        this.preview = preview;
        Text = Title;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        var area = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
        ClientSize = Preview.View(new Size(Math.Min(1280, area.Width - 32), Math.Min(720, area.Height - 90))).Size;
        MinimumSize = new Size(640, 400);
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
        timer.Tick += (_, _) =>
        {
            float elapsed = (float)clock.Elapsed.TotalSeconds;
            clock.Restart();
            preview.Tick(elapsed);
            preview.Render();
            Invalidate();
        };
        Activated += (_, _) => { clock.Restart(); timer.Start(); };
        Deactivate += (_, _) => { timer.Stop(); preview.ClearInput(); };
        MouseMove += (_, e) => preview.Pointer(e.Location, ClientSize);
        MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            preview.Pointer(e.Location, ClientSize);
            preview.Click();
        };
        MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) Input.click = false; };
        MouseCaptureChanged += (_, _) => { if (!Capture) Input.click = false; };
        KeyDown += (_, e) => { if (!e.Alt && !e.Control) e.SuppressKeyPress = Preview.Key(e.KeyCode, true); };
        KeyUp += (_, e) => Preview.Key(e.KeyCode, false);
    }
    protected override bool IsInputKey(Keys code) => code is Keys.Left or Keys.Right or Keys.Up or Keys.Down
        or Keys.Tab or Keys.Enter or Keys.Escape || base.IsInputKey(code);
    protected override void OnPaint(PaintEventArgs e) => preview.Paint(e.Graphics, ClientSize);
    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        bool check = Array.IndexOf(args, "--check") >= 0;
        try
        {
            using var preview = new Preview();
            if (check) Smoke.Run(preview);
            else
            {
                Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
                Application.EnableVisualStyles();
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using var window = new PreviewWindow(preview);
                Application.Run(window);
            }
            return 0;
        }
        catch (Exception ex)
        {
            string error = ex.GetBaseException().Message;
            if (check) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "check-failure.log"), ex.ToString());
            else MessageBox.Show(error, PreviewWindow.Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
