using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using TsuDisk.Core.Execution;

namespace TsuDisk.Windows;

/// <summary>Kho nhat ky tren Windows that: doi ten bang MoveFileEx co WRITE_THROUGH (File.Move cua .NET khong dat co nay).</summary>
[SupportedOSPlatform("windows")]
public static class DurableJournal
{
    private const int ReplaceExisting = 0x1;
    private const int WriteThrough = 0x8;
    private const int ErrorAccessDenied = 5;

    public static FileJournalStore In(string runDirectory) => new(runDirectory, Replace);

    private static void Replace(string temp, string target)
    {
        if (NativeMethods.MoveFileEx(temp, target, ReplaceExisting | WriteThrough))
            return;
        var error = Marshal.GetLastPInvokeError();
        var message = new Win32Exception(error).Message;
        // Hai loai loi AtomicReplace biet thu lai.
        throw error == ErrorAccessDenied ? new UnauthorizedAccessException(message) : new IOException(message);
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", EntryPoint = "MoveFileExW", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool MoveFileEx(string existing, string replacement, int flags);
    }
}
