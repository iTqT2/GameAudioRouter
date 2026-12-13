using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace GameAudioRouter;

/// <summary>Windows 11-like colors that follow the system light/dark app setting.</summary>
class Theme
{
    public bool Dark { get; private init; }
    public Color Background { get; private init; }
    public Color Card { get; private init; }
    public Color Border { get; private init; }
    public Color Text { get; private init; }
    public Color SubText { get; private init; }
    public Color Accent { get; private init; }
    public Color Selection { get; private init; }

    public static readonly Theme DarkTheme = new()
    {
        Dark = true,
        Background = Color.FromArgb(0x20, 0x20, 0x20), Card = Color.FromArgb(0x2B, 0x2B, 0x2B),
        Border = Color.FromArgb(0x3A, 0x3A, 0x3A), Text = Color.White, SubText = Color.FromArgb(0xA8, 0xA8, 0xA8),
        Accent = Color.FromArgb(0x8F, 0x9B, 0xFF), Selection = Color.FromArgb(0x3D, 0x3F, 0x5C),
    };

    public static readonly Theme LightTheme = new()
    {
        Background = Color.FromArgb(0xF3, 0xF3, 0xF3), Card = Color.White,
        Border = Color.FromArgb(0xE3, 0xE3, 0xE3), Text = Color.FromArgb(0x1A, 0x1A, 0x1A), SubText = Color.FromArgb(0x5F, 0x5F, 0x5F),
        Accent = Color.FromArgb(0x4A, 0x55, 0xE0), Selection = Color.FromArgb(0xE3, 0xE6, 0xFF),
    };

    public static Theme Current() =>
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "AppsUseLightTheme", 1) is int light && light == 0 ? DarkTheme : LightTheme;

    /// <summary>Dark title bar and dark native scrollbars/dropdowns where Windows supports it.</summary>
    public void ApplyNative(Control control, string darkClass = "DarkMode_Explorer")
    {
        if (!Dark) return;
        if (control is Form)
        {
            int on = 1;
            DwmSetWindowAttribute(control.Handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref on, sizeof(int));
        }
        else SetWindowTheme(control.Handle, darkClass, null);
    }

    public static Icon AppIcon(Size size) =>
        new(typeof(Theme).Assembly.GetManifestResourceStream("app.ico")!, size);

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr hwnd, string? app, string? idList);
}
