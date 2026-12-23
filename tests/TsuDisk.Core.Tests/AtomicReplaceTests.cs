using TsuDisk.Core.Execution;

namespace TsuDisk.Core.Tests;

public class AtomicReplaceTests
{
    [Fact]
    public void Tep_bi_giu_thoang_qua_thi_thu_lai_toi_khi_duoc()
    {
        var calls = 0;
        var waits = new List<TimeSpan>();
        AtomicReplace.Move(() =>
        {
            calls++;
            if (calls == 1)
                throw new UnauthorizedAccessException("Access to the path is denied.");
            if (calls == 2)
                throw new IOException("being used by another process");
        }, waits.Add);

        Assert.Equal(3, calls);
        Assert.Equal(2, waits.Count);
        Assert.True(waits[1] > waits[0]);
    }

    [Fact]
    public void Bi_giu_mai_thi_nem_loi_goc_sau_so_luot_co_han()
    {
        var calls = 0;
        var total = TimeSpan.Zero;
        Assert.Throws<UnauthorizedAccessException>(() => AtomicReplace.Move(() =>
        {
            calls++;
            throw new UnauthorizedAccessException();
        }, d => total += d));

        Assert.Equal(AtomicReplace.MaxAttempts, calls);
        Assert.InRange(total, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Loi_khac_khong_thu_lai()
    {
        var calls = 0;
        Assert.Throws<InvalidOperationException>(() => AtomicReplace.Move(() =>
        {
            calls++;
            throw new InvalidOperationException();
        }, _ => { }));

        Assert.Equal(1, calls);
    }

    [Fact]
    public void De_len_tep_that()
    {
        var dir = Directory.CreateTempSubdirectory("tsudisk-atomic-");
        try
        {
            var target = Path.Combine(dir.FullName, "journal.json");
            var temp = target + ".tmp";
            File.WriteAllText(target, "cu");
            File.WriteAllText(temp, "moi");
            AtomicReplace.Move(temp, target);
            Assert.Equal("moi", File.ReadAllText(target));
            Assert.False(File.Exists(temp));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
