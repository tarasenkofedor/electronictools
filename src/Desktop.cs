// Opens web pages, and this app after an update, as the person who uses the desktop. This app runs as administrator, and a browser shouldn't.
// It also works when a child's account used a parent's password: then the desktop belongs to somebody else than this app.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace ElectronicTools
{
    public static class Desktop
    {
        /// <summary>Only for our own address and our own exe. Never falls back to opening something as administrator: it throws a Win32Exception instead.</summary>
        public static void Open(string target)
        {
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var explorer = Path.Combine(windows, "explorer.exe");
            if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            {
                using (Process.Start(new ProcessStartInfo(explorer, "\"" + target + "\"") { UseShellExecute = false, WorkingDirectory = windows })) return;
            }
            IntPtr process = IntPtr.Zero, token = IntPtr.Zero, copy = IntPtr.Zero;
            try
            {
                int id;
                GetWindowThreadProcessId(GetShellWindow(), out id);
                if (id == 0) throw new Win32Exception(1400);   // no desktop
                Check((process = OpenProcess(QueryLimited, false, id)) != IntPtr.Zero);
                Check(OpenProcessToken(process, TokenRights, out token));
                Check(DuplicateTokenEx(token, TokenRights, IntPtr.Zero, 2, 1, out copy));   // a primary token that can be used to start a program
                var start = new StartupInfo { Size = Marshal.SizeOf(typeof(StartupInfo)) };
                ProcessInfo made;
                Check(CreateProcessWithTokenW(copy, 0, explorer, new StringBuilder("\"" + explorer + "\" \"" + target + "\""), 0, IntPtr.Zero, windows, ref start, out made));
                CloseHandle(made.Process);
                CloseHandle(made.Thread);
            }
            finally { foreach (var h in new[] { copy, token, process }) if (h != IntPtr.Zero) CloseHandle(h); }
        }

        static void Check(bool ok) { if (!ok) throw new Win32Exception(); }

        const int QueryLimited = 0x1000, TokenRights = 0x1 | 0x2 | 0x8;   // assign primary, duplicate, query. Asking for more fails if the desktop belongs to somebody else

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct StartupInfo
        {
            public int Size;
            public string Reserved, Desktop, Title;
            public int X, Y, Width, Height, Columns, Rows, Fill, Flags;
            public short Show, More;
            public IntPtr Extra, In, Out, Error;
        }

        struct ProcessInfo { public IntPtr Process, Thread; public int Id, ThreadId; }

        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr window, out int process);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int id);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool OpenProcessToken(IntPtr process, int access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true)] static extern bool DuplicateTokenEx(IntPtr token, int access, IntPtr security, int level, int type, out IntPtr copy);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CreateProcessWithTokenW(IntPtr token, int logon, string program, StringBuilder line, int flags, IntPtr environment, string folder, ref StartupInfo start, out ProcessInfo made);
    }
}
