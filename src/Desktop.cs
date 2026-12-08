// Opens web pages, and this app after an update, without administrator rights: this app has them, and a browser shouldn't.
using System;
using System.Runtime.InteropServices;

namespace ElectronicTools
{
    public static class Desktop
    {
        const int Any = -1, DesktopFolder = 0, DesktopWindow = 8, NeedObject = 1, Normal = 1;

        /// <summary>Asks the Windows desktop to open it, as if the user had double-clicked it there, with the user's normal rights. Only for our own address and our
        /// own exe. Throws if that doesn't work, and never falls back to opening something as administrator.</summary>
        public static void Open(string target)
        {
            AllowSetForegroundWindow(Any);   // so the browser or the permission question comes to the front
            // The class by its number, not by its name: names can be redirected by other programs of the user.
            dynamic windows = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
            var handle = 0;
            dynamic desktop = windows.FindWindowSW(DesktopFolder, DesktopFolder, DesktopWindow, ref handle, NeedObject);
            desktop.Document.Application.ShellExecute(target, "", "", "open", Normal);
        }

        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int process);
    }
}
