using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace Phiale.Design.Wpf.EmojiTests;

// The test process owns this noninteractive station and its clipboard. No input is
// injected into the user's desktop. Windows releases the station at process exit.
internal static class PrivateStation
{
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern IntPtr CreateWindowStation(string? name, int flags, uint access, IntPtr security);
    [DllImport("user32", SetLastError=true)]
    private static extern bool SetProcessWindowStation(IntPtr station);
    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, uint access, IntPtr security);
    [DllImport("user32", SetLastError=true)]
    private static extern bool SetThreadDesktop(IntPtr desktop);
    [DllImport("user32", CharSet=CharSet.Unicode)]
    private static extern int ToUnicodeEx(uint key, uint scan, byte[] state, StringBuilder output, int count, uint flags, IntPtr layout);
    [DllImport("user32", CharSet=CharSet.Unicode)]
    private static extern IntPtr LoadKeyboardLayout(string id, int flags);

    [DllImport("user32", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder name, int length, out int needed);
    internal static void Enter()
    {
        var station = CreateWindowStation(null, 0, 0x02000000, IntPtr.Zero);
        if (station == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(),"create window station");
        var name = new StringBuilder(256);
        if (!GetUserObjectInformation(station, 2, name, name.Capacity*2, out _) || string.Equals(name.ToString(),"WinSta0",StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to use the interactive clipboard.");
        if (!SetProcessWindowStation(station)) throw new Win32Exception(Marshal.GetLastWin32Error(),"select window station");
        var desktop = CreateDesktop("Test", IntPtr.Zero, IntPtr.Zero, 0, 0x02000000, IntPtr.Zero);
        if (desktop == IntPtr.Zero || !SetThreadDesktop(desktop)) throw new Win32Exception();
    }

    private static readonly System.Collections.Generic.Dictionary<(bool,bool,bool),string> letters = new();
    internal static void CaptureKeyboardLayout()
    {
        foreach (bool caps in new[] { false,true })
            foreach (bool shift in new[] { false,true })
                letters[(caps,shift,false)] = Translate(caps,shift,false);
        letters[(false,false,true)] = Translate(false,false,true);
    }
    internal static string TranslateLetter(bool caps,bool shift,bool altGr=false) => letters[(caps,shift,altGr)];

    private static string Translate(bool caps, bool shift, bool altGr = false)
    {
        var state = new byte[256];
        if (caps) state[0x14] = 1;
        if (shift) state[0x10] = 0x80;
        if (altGr) { state[0x11] = 0x80; state[0x12] = 0x80; state[0xA5] = 0x80; }
        var output = new StringBuilder(8);
        uint key = altGr ? 0x4Fu : 0x41u;
        var layout = LoadKeyboardLayout(altGr ? "00000415" : "00000409", 0);
        if (layout == IntPtr.Zero || ToUnicodeEx(key, 0, state, output, output.Capacity, 4, layout) <= 0)
            throw new InvalidOperationException("Keyboard layout unavailable.");
        return output.ToString();
    }
}
