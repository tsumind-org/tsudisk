using System.Text;
using TsuDisk.Core.Serialization;

namespace TsuDisk.Core.Execution;

/// <summary>Ghi nhat ky JSON nguyen tu: ghi tep tam roi doi ten de, de mat dien giua chung khong de lai tep hong.</summary>
public sealed class FileJournalStore(string runDirectory) : IJournalStore
{
    public string JournalPath => Path.Combine(runDirectory, "journal.json");

    public void Save(RunJournal journal)
    {
        Directory.CreateDirectory(runDirectory);
        var temp = JournalPath + ".tmp";
        File.WriteAllText(temp, TsuDiskJson.Serialize(journal), Encoding.UTF8);
        AtomicReplace.Move(temp, JournalPath);
    }
}
