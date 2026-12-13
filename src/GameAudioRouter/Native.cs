using System.Runtime.InteropServices;
using System.Text;

namespace GameAudioRouter;

/// <summary>
/// Per-app audio output, via the same undocumented Windows API that the Volume Mixer's
/// "App volume and device preferences" page uses (IAudioPolicyConfigFactory).
/// </summary>
static unsafe class AudioPolicy
{
    const string ClassName = "Windows.Media.Internal.AudioPolicyConfig";
    const int SlotSet = 25; // IUnknown(3) + IInspectable(3) + 19 methods before SetPersistedDefaultAudioEndpoint
    const int SlotGet = 26;
    const int RenderFlow = 0;

    static IntPtr _factory;

    static IntPtr Factory
    {
        get
        {
            if (_factory != IntPtr.Zero) return _factory;
            Guid iid = Environment.OSVersion.Version.Build >= 21390
                ? new Guid("ab3d4648-e242-459f-b02f-541c70306324")
                : new Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258");
            Marshal.ThrowExceptionForHR(WindowsCreateString(ClassName, ClassName.Length, out IntPtr name));
            try { Marshal.ThrowExceptionForHR(RoGetActivationFactory(name, ref iid, out _factory)); }
            finally { WindowsDeleteString(name); }
            return _factory;
        }
    }

    static IntPtr Slot(int index) => (*(IntPtr**)Factory)[index];

    /// <summary>Full endpoint path the policy API expects, from an MMDevice ID like {0.0.0.00000000}.{guid}.</summary>
    static string FullId(string deviceId) =>
        $@"\\?\SWD#MMDEVAPI#{deviceId}#{{e6327cad-dcec-4949-ae8a-991e976a79d2}}";

    public static void SetAppOutput(uint pid, string deviceId)
    {
        string full = FullId(deviceId);
        Marshal.ThrowExceptionForHR(WindowsCreateString(full, full.Length, out IntPtr h));
        try
        {
            var set = (delegate* unmanaged[Stdcall]<IntPtr, uint, int, int, IntPtr, int>)Slot(SlotSet);
            foreach (int role in new[] { 0, 1 }) // eConsole, eMultimedia
                Marshal.ThrowExceptionForHR(set(Factory, pid, RenderFlow, role, h));
        }
        finally { WindowsDeleteString(h); }
    }

    /// <summary>The output the user already chose for this app, or null if it follows the Windows default.</summary>
    public static string? GetAppOutput(uint pid)
    {
        var get = (delegate* unmanaged[Stdcall]<IntPtr, uint, int, int, IntPtr*, int>)Slot(SlotGet);
        IntPtr h;
        if (get(Factory, pid, RenderFlow, 1, &h) < 0 || h == IntPtr.Zero) return null;
        try
        {
            IntPtr p = WindowsGetStringRawBuffer(h, out uint len);
            return len == 0 ? null : Marshal.PtrToStringUni(p, (int)len);
        }
        finally { WindowsDeleteString(h); }
    }

    [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr classId, ref Guid iid, out IntPtr factory);
    [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int len, out IntPtr h);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
    [DllImport("combase.dll")] static extern IntPtr WindowsGetStringRawBuffer(IntPtr h, out uint len);
}

static class ProcessInfo
{
    public static string? PathOf(uint pid)
    {
        IntPtr h = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            var sb = new StringBuilder(1024);
            int size = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref size) ? sb.ToString() : null;
        }
        finally { CloseHandle(h); }
    }

    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
}
