// Dubak Tech File Tools - systemowe okna wyboru folderu, ciemny pasek tytułu.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DubakTech
{
    public static class Native
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        public static void DarkTitleBar(Window w)
        {
            try
            {
                IntPtr h = new WindowInteropHelper(w).Handle;
                int on = 1, caption = 0x00170E0A, text = 0x00F6F0ED, border = 0x00302018;
                if (DwmSetWindowAttribute(h, 20, ref on, 4) != 0) DwmSetWindowAttribute(h, 19, ref on, 4);
                DwmSetWindowAttribute(h, 35, ref caption, 4);
                DwmSetWindowAttribute(h, 36, ref text, 4);
                DwmSetWindowAttribute(h, 34, ref border, 4);
            }
            catch (Exception) { }
        }

        public static void Open(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception ex) { Dialog.Error(null, "Nie można otworzyć", path + "\n" + ex.Message); }
        }

        public static void Reveal(string path)
        {
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch (Exception) { }
        }

        // ---- IFileOpenDialog (nowoczesny wybór folderu) ----
        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class FileOpenDialogCo { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(); void SetFileTypeIndex(); void GetFileTypeIndex(); void Advise(); void Unadvise();
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem si);
            void SetFolder(IShellItem si);
            void GetFolder(); void GetCurrentSelection(); void SetFileName(); void GetFileName();
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel();
            void GetResult(out IShellItem si);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(); void GetParent();
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes(); void Compare();
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IShellItem item);

        public static string PickFolder(Window owner, string title, string initial)
        {
            try
            {
                IFileOpenDialog d = (IFileOpenDialog)new FileOpenDialogCo();
                uint o; d.GetOptions(out o);
                d.SetOptions(o | 0x20 | 0x40 | 0x800); // PICKFOLDERS | FORCEFILESYSTEM | PATHMUSTEXIST
                d.SetTitle(title);
                d.SetOkButtonLabel("Wybierz folder");
                if (!string.IsNullOrEmpty(initial) && System.IO.Directory.Exists(initial))
                {
                    try { IShellItem f; SHCreateItemFromParsingName(initial, IntPtr.Zero, typeof(IShellItem).GUID, out f); d.SetFolder(f); } catch (Exception) { }
                }
                IntPtr h = owner == null ? IntPtr.Zero : new WindowInteropHelper(owner).Handle;
                if (d.Show(h) != 0) return null;
                IShellItem r; d.GetResult(out r);
                string path; r.GetDisplayName(0x80058000, out path);
                return path;
            }
            catch (COMException) { return null; }
        }

        public static string PickFile(Window owner, string title, string filter, string initialDir)
        {
            Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog();
            d.Title = title; d.Filter = filter; d.CheckFileExists = true;
            if (!string.IsNullOrEmpty(initialDir) && System.IO.Directory.Exists(initialDir)) d.InitialDirectory = initialDir;
            return d.ShowDialog(owner) == true ? d.FileName : null;
        }
    }
}
