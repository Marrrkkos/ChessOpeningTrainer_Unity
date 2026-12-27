#if UNITY_STANDALONE_WIN
using System;
using System.Runtime.InteropServices;

// PC version: the normal Windows dialog for opening and saving a file. Returns null if the user cancels.
public static class DateiDialog
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OpenFileName
    {
        public int structSize;
        public IntPtr owner, instance;
        public string filter, customFilter;
        public int maxCustomFilter, filterIndex;
        public IntPtr file;
        public int maxFile;
        public string fileTitle;
        public int maxFileTitle;
        public string initialDir, title;
        public int flags;
        public short fileOffset, fileExtension;
        public string defaultExtension;
        public IntPtr customData, hook;
        public string templateName;
        public IntPtr reserved;
        public int reserved2, flagsEx;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool GetOpenFileNameW(ref OpenFileName data);
    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool GetSaveFileNameW(ref OpenFileName data);
    [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();

    private const int MaxPath = 4096;
    private const int NoChangeDir = 0x8, OverwritePrompt = 0x2, PathMustExist = 0x800, FileMustExist = 0x1000, Explorer = 0x80000;

    public static string Oeffnen(string title) { return Zeigen(title, "", false); }
    public static string Speichern(string title, string name) { return Zeigen(title, name, true); }

    private static string Zeigen(string title, string name, bool save)
    {
        IntPtr buffer = Marshal.AllocHGlobal(MaxPath * 2);
        try
        {
            char[] start = (name + "\0").ToCharArray();
            Marshal.Copy(start, 0, buffer, start.Length);
            var data = new OpenFileName
            {
                structSize = Marshal.SizeOf(typeof(OpenFileName)),
                owner = GetActiveWindow(),
                filter = "PGN\0*.pgn;*.txt\0\0",
                filterIndex = 1,
                file = buffer,
                maxFile = MaxPath,
                title = title,
                defaultExtension = "pgn",
                flags = Explorer | NoChangeDir | PathMustExist | (save ? OverwritePrompt : FileMustExist),
            };
            bool ok = save ? GetSaveFileNameW(ref data) : GetOpenFileNameW(ref data);
            return ok ? Marshal.PtrToStringUni(buffer) : null;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }
}
#endif
