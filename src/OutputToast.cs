using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security;
using System.Text;

internal static class OutputToast
{
    private const string AppId = "kwon1h.VK01Studio";
    private static readonly Guid AppModel = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    // This display-only toast has no COM activator to open or focus an app window.
    private static readonly Guid DisplayOnlyActivator = new Guid("1389AF9C-10C3-4EB9-A28E-35767D365829");
    private static object notifier;

    internal static void Show(string deviceName, string language)
    {
        try
        {
            if (notifier == null)
            {
                RegisterShortcut();
                var manager = NotificationType("ToastNotificationManager");
                notifier = manager.GetMethod("CreateToastNotifier", new[] { typeof(string) })
                    .Invoke(null, new object[] { AppId });
            }

            var xmlType = Type.GetType("Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom, ContentType=WindowsRuntime", true);
            var document = Activator.CreateInstance(xmlType);
            string title = language == "ko" ? deviceName + " 활성화" : deviceName + " active";
            string xml = "<toast><visual><binding template='ToastGeneric'><text>" + SecurityElement.Escape(title)
                + "</text></binding></visual><audio silent='true'/></toast>";
            xmlType.GetMethod("LoadXml", new[] { typeof(string) }).Invoke(document, new[] { xml });

            var toastType = NotificationType("ToastNotification");
            var toast = Activator.CreateInstance(toastType, document);
            toastType.GetProperty("Tag").SetValue(toast, "output-switch", null);
            NotificationType("ToastNotifier").GetMethod("Show").Invoke(notifier, new[] { toast });
        }
        catch (Exception error)
        {
            Program.Log("TOAST ERROR " + error.GetBaseException().Message);
        }
    }

    private static Type NotificationType(string name)
    {
        return Type.GetType("Windows.UI.Notifications." + name + ", Windows.UI.Notifications, ContentType=WindowsRuntime", true);
    }

    internal static void RefreshExistingShortcuts()
    {
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        string exe = typeof(OutputToast).Assembly.Location;
        foreach (string name in new[] { "VK01 Studio.lnk", "VK01Studio.lnk" })
        {
            string path = Path.Combine(programs, name);
            if (!File.Exists(path)) continue;
            try { RefreshShortcut(path, exe); }
            catch (Exception error) { Program.Log("SHORTCUT ERROR " + error.GetBaseException().Message); }
        }
    }

    private static void RefreshShortcut(string path, string exe)
    {
        var link = new ShellLink();
        try
        {
            var file = (IPersistFile)link;
            var shortcut = (IShellLink)link;
            file.Load(path, 2); // STGM_READWRITE
            var target = new StringBuilder(32768);
            shortcut.GetPath(target, target.Capacity, IntPtr.Zero, 4); // SLGP_RAWPATH
            string previous = target.ToString();
            if (!string.Equals(Path.GetFileName(previous), "VK01Studio.exe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(previous, exe, StringComparison.OrdinalIgnoreCase)) return;

            shortcut.SetPath(exe);
            shortcut.SetWorkingDirectory(Path.GetDirectoryName(exe));
            var icon = new StringBuilder(32768);
            int iconIndex;
            shortcut.GetIconLocation(icon, icon.Capacity, out iconIndex);
            if (string.Equals(icon.ToString(), previous, StringComparison.OrdinalIgnoreCase))
                shortcut.SetIconLocation(exe, iconIndex);
            file.Save(path, true);
        }
        finally { Marshal.FinalReleaseComObject(link); }
    }

    private static void RegisterShortcut()
    {
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        string path = Path.Combine(programs, "VK01 Studio.lnk");
        string exe = typeof(OutputToast).Assembly.Location;
        var link = new ShellLink();
        try
        {
            ((IShellLink)link).SetPath(exe);
            var properties = (IShortcutProperties)link;
            SetProperty(properties, 5, 31, Marshal.StringToCoTaskMemUni(AppId)); // AppUserModel.ID
            IntPtr guid = Marshal.AllocCoTaskMem(16);
            Marshal.StructureToPtr(DisplayOnlyActivator, guid, false);
            SetProperty(properties, 26, 72, guid); // AppUserModel.ToastActivatorCLSID
            properties.Commit();
            ((IPersistFile)link).Save(path, true);
        }
        finally { Marshal.FinalReleaseComObject(link); }
    }

    private static void SetProperty(IShortcutProperties properties, uint id, ushort variantType, IntPtr pointer)
    {
        try
        {
            var key = new PropertyKey { Format = AppModel, Id = id };
            var value = new PropVariant { Type = variantType, Pointer = pointer };
            properties.SetValue(ref key, ref value);
        }
        finally { Marshal.FreeCoTaskMem(pointer); }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey { internal Guid Format; internal uint Id; }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    private struct PropVariant
    {
        [FieldOffset(0)] internal ushort Type;
        [FieldOffset(8)] internal IntPtr Pointer;
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLink
    {
        // The preceding methods preserve the native IShellLinkW vtable layout.
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, IntPtr findData, uint flags);
        void GetIDList();
        void SetIDList();
        void GetDescription();
        void SetDescription();
        void GetWorkingDirectory();
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string path);
        void GetArguments();
        void SetArguments();
        void GetHotkey();
        void SetHotkey();
        void GetShowCmd();
        void SetShowCmd();
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int capacity, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string path, int index);
        void SetRelativePath();
        void Resolve();
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShortcutProperties
    {
        void GetCount();
        void GetAt();
        void GetValue();
        void SetValue(ref PropertyKey key, ref PropVariant value);
        void Commit();
    }
}
