using System.Text;
using TsuDisk.Core.Serialization;

namespace TsuDisk.Core.Execution;

/// <summary>
/// Ghi nhat ky JSON nguyen tu: ghi tep tam, day xuong dia, roi doi ten de. Mat dien giua chung khong de lai tep hong, va ban ghi
/// "Dang chay" phai nam tren dia truoc khi buoc doi o bat dau (LO-0069).
/// </summary>
/// <param name="runDirectory">Thu muc lan chay.</param>
/// <param name="replace">Doi ten tep tam de len tep dich. Ban Windows truyen lenh cho toi khi dia ghi xong (DurableJournal).</param>
public sealed class FileJournalStore(string runDirectory, Action<string, string>? replace = null) : IJournalStore
{
    private readonly Action<string, string> _replace = replace ?? ((temp, target) => File.Move(temp, target, overwrite: true));

    public string JournalPath => Path.Combine(runDirectory, InterruptedRuns.JournalFile);

    public void Save(RunJournal journal)
    {
        Directory.CreateDirectory(runDirectory);
        var temp = JournalPath + ".tmp";
        var bytes = Encoding.UTF8.GetBytes(TsuDiskJson.Serialize(journal));
        AtomicReplace.Move(() => WriteThrough(temp, bytes), Thread.Sleep);
        AtomicReplace.Move(() => _replace(temp, JournalPath), Thread.Sleep);
    }

    private static void WriteThrough(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }
}
