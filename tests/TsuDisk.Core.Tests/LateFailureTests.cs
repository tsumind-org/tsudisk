using TsuDisk.Core.Execution;
using TsuDisk.Core.Model;
using TsuDisk.Core.Planning;
using TsuDisk.Core.Safety;
using static TsuDisk.Core.Tests.Fixtures;

namespace TsuDisk.Core.Tests;

/// <summary>
/// LO-0069: lenh doi o da XONG roi moi bao loi (chep anh WinRE hong, khong ghi duoc ban ghi diskpart). Khong duoc bao "da hoan tac"
/// khi o van o trang thai moi.
/// </summary>
public class LateFailureTests
{
    private static readonly RunOptions Real = new(false, "/tmp/tsudisk-test/late", "test");

    private static readonly IReadOnlySet<char> NoLetters = new HashSet<char>();

    private static (FakeBackend Backend, RunJournal Journal) Run(Plan plan, string failAfter, WinReStatus? winRe = null)
    {
        var backend = new FakeBackend(plan.Before, winRe ?? WinReOnPartition4);
        backend.FailAfter.Add(failAfter);
        var journal = new PlanRunner(backend, new MemoryJournalStore()).Run(plan, Real);
        Assert.Contains(journal.Messages, m => m.Contains("sau khi đổi", StringComparison.Ordinal));
        return (backend, journal);
    }

    private static Plan Extend() => ExtendPlanner.Plan(RealMachine20261116(), WinReOnPartition4, new ExtendRequest('C')).Plan!;

    private static DiskLayout Machine()
    {
        var layout = RealMachine20261116();
        return layout with { Partitions = [.. layout.Partitions.Select(p => p.DriveLetter == 'C' ? p with { IsBoot = true } : p)] };
    }

    private static IEnumerable<(long, long, char?, string)> Shape(DiskLayout layout) =>
        layout.Partitions.OrderBy(p => p.Offset).Select(p => (p.Offset, p.Size, p.DriveLetter, p.Label ?? ""));

    [Theory]
    [InlineData("disable-winre")]
    [InlineData("delete")]
    public void Extend_is_really_rolled_back(string failAfter)
    {
        var plan = Extend();

        var (backend, journal) = Run(plan, failAfter);

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.True(backend.WinRe.Enabled);
        Assert.Equal(plan.Before.Partitions.Select(p => (p.Offset, p.Size)).Order(), backend.Layout.Partitions.Select(p => (p.Offset, p.Size)).Order());
    }

    [Theory]
    [InlineData("resize")]            // C: da lon ra tren cho cua Recovery cu
    [InlineData("create-recovery")]   // Recovery moi co the do dang
    public void Extend_that_cannot_go_back_asks_for_attention(string failAfter)
    {
        var plan = Extend();

        var (backend, journal) = Run(plan, failAfter);

        Assert.Equal(RunState.NeedsAttention, journal.State);
        Assert.True(InterruptedRuns.NeedsResolution(journal));
        Assert.True(backend.WinRe.Enabled);
        Assert.True(backend.Layout.FindByLetter('C')!.Size > plan.Before.FindByLetter('C')!.Size);
        // Buoc bu khong duoc tao de len vung da co chu, cung khong tu xoa.
        Assert.Equal(failAfter == "resize" ? 0 : 1, backend.Calls.Count(c => c == "create-recovery"));
        Assert.Equal(1, backend.Calls.Count(c => c == "delete"));
    }

    [Fact]
    public void Shrink_is_really_rolled_back()
    {
        var plan = ShrinkPlanner.Plan(RealMachine20261116(), new ShrinkRequest('G', 20 * Units.GiB)).Plan!;

        var (backend, journal) = Run(plan, "shrink");

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.Equal(Shape(plan.Before), Shape(backend.Layout));
    }

    [Theory]
    [InlineData("set-label")]
    [InlineData("set-letter")]
    public void Rename_is_really_rolled_back(string failAfter)
    {
        var plan = RenamePlanner.Plan(Machine(), NoLetters, new RenameRequest('E', 'F', "Kho")).Plan!;

        var (backend, journal) = Run(plan, failAfter);

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.Equal(Shape(plan.Before), Shape(backend.Layout));
    }

    [Fact]
    public void Refused_delete_does_not_claim_the_volume_is_gone()
    {
        var plan = DeletePartitionPlanner.Plan(Machine(), new DeletePartitionRequest('E')).Plan!;
        var backend = new FakeBackend(plan.Before, WinReOnPartition4) { VolumeInUse = true };

        var journal = new PlanRunner(backend, new MemoryJournalStore()).Run(plan, Real);

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.Equal(Shape(plan.Before), Shape(backend.Layout));
        Assert.DoesNotContain(journal.Messages, m => m.Contains("đã xóa", StringComparison.Ordinal) || m.StartsWith("Đã hoàn tác", StringComparison.Ordinal));
    }

    [Fact]
    public void Recovery_of_the_wrong_type_asks_for_attention()
    {
        var plan = Extend();
        var backend = new FakeBackend(plan.Before, WinReOnPartition4) { RecoveryGetsWrongType = true };

        var journal = new PlanRunner(backend, new MemoryJournalStore()).Run(plan, Real);

        Assert.Equal(RunState.NeedsAttention, journal.State);
        Assert.True(InterruptedRuns.NeedsResolution(journal));
        Assert.True(backend.WinRe.Enabled);
    }

    [Fact]
    public void Deleted_volume_is_never_reported_as_rolled_back()
    {
        var plan = DeletePartitionPlanner.Plan(Machine(), new DeletePartitionRequest('E')).Plan!;

        var (backend, journal) = Run(plan, "delete-data");

        Assert.Equal(RunState.NeedsAttention, journal.State);
        Assert.Null(backend.Layout.FindByLetter('E'));
        Assert.True(InterruptedRuns.NeedsResolution(journal));
    }
}
