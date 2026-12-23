using System.Diagnostics;
using TsuDisk.Core.Execution;
using TsuDisk.Core.Model;
using TsuDisk.Core.Planning;
using TsuDisk.Core.Safety;
using static TsuDisk.Core.Tests.Fixtures;

namespace TsuDisk.Core.Tests;

/// <summary>LO-0069: tiem loi vao viec GHI NHAT KY (ADR-0002) - o da doi thi loi nhat ky khong duoc lam hong ket qua hay chan hoan tac.</summary>
public class JournalFailureTests
{
    private static readonly RunOptions Real = new(false, "/tmp/tsudisk-test/run-1", "test");

    private sealed class FailingStore(Func<RunJournal, bool> fail) : IJournalStore
    {
        public List<RunJournal> Saved { get; } = [];

        public void Save(RunJournal journal)
        {
            if (fail(journal))
                throw new UnauthorizedAccessException("Access to the path is denied.");
            Saved.Add(journal);
        }
    }

    private static (FakeBackend Backend, Plan Plan) Arrange()
    {
        var layout = RealMachine20261116();
        return (new FakeBackend(layout, WinReOnPartition4), ExtendPlanner.Plan(layout, WinReOnPartition4, new ExtendRequest('C')).Plan!);
    }

    private static StepStatus StatusOf(RunJournal journal, StepKind kind) => journal.Steps.First(s => s.Kind == kind).Status;

    public static TheoryData<StepKind> DiskSteps => [StepKind.DisableWinRe, StepKind.DeletePartition, StepKind.ExtendPartition, StepKind.CreateRecovery];

    [Theory]
    [MemberData(nameof(DiskSteps))]
    public void Losing_the_done_record_does_not_undo_a_finished_step(StepKind kind)
    {
        var (backend, plan) = Arrange();
        var store = new FailingStore(j => j.State == RunState.Running && StatusOf(j, kind) == StepStatus.Done
            && j.Steps.Where(s => s.Index > j.Steps.First(x => x.Kind == kind).Index).All(s => s.Status == StepStatus.Pending));

        var journal = new PlanRunner(backend, store).Run(plan, Real);

        Assert.Equal(RunState.Succeeded, journal.State);
        Assert.Empty(SafetyGuard.CheckActual(plan, backend.Layout));
        Assert.All(journal.Steps, s => Assert.Equal(StepStatus.Done, s.Status));
        Assert.Contains(journal.Messages, m => m.Contains("không ghi được nhật ký", StringComparison.Ordinal));
        Assert.Equal(RunState.Succeeded, store.Saved[^1].State);
    }

    [Theory]
    [MemberData(nameof(DiskSteps))]
    public void Disk_step_never_runs_without_its_running_record_and_earlier_steps_are_undone(StepKind kind)
    {
        var (backend, plan) = Arrange();
        var original = backend.Layout;
        var broken = false;
        // Hong tu "Dang chay" cua buoc nay tro di: moi lan ghi sau (Failed, hoan tac, ket thuc) cung nem loi.
        var store = new FailingStore(j => broken |= StatusOf(j, kind) == StepStatus.Running);

        var journal = new PlanRunner(backend, store).Run(plan, Real);

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.Equal(StepStatus.Failed, StatusOf(journal, kind));
        Assert.True(backend.WinRe.Enabled);
        Assert.DoesNotContain(kind switch
        {
            StepKind.DisableWinRe => "disable-winre",
            StepKind.DeletePartition => "delete",
            StepKind.ExtendPartition => "resize",
            _ => "create-recovery",
        }, backend.Calls);   // chua ghi duoc "Dang chay" thi lenh khong duoc goi, ke ca goi roi hoan tac
        if (kind == StepKind.CreateRecovery)
            Assert.DoesNotContain("create-recovery", backend.Calls);   // C: da mo rong thi giu nguyen, nhu khi buoc nay hong
        else
            Assert.Equal(original.Partitions.Select(p => (p.Offset, p.Size)).Order(), backend.Layout.Partitions.Select(p => (p.Offset, p.Size)).Order());
        Assert.Contains(journal.Messages, m => m.Contains("chưa lưu được vào nhật ký", StringComparison.Ordinal));
    }

    /// <summary>Giao dien lay dong cuoi lam ly do dung: canh bao nhat ky khong duoc che mat no.</summary>
    [Fact]
    public void Abort_reason_stays_last_when_the_journal_is_broken()
    {
        var (backend, plan) = Arrange();
        var stale = plan with { LayoutFingerprint = "khac" };

        var journal = new PlanRunner(backend, new FailingStore(_ => true)).Run(stale, Real);

        Assert.Equal(RunState.Aborted, journal.State);
        Assert.StartsWith("Bố cục đĩa đã thay đổi", journal.Messages[^1], StringComparison.Ordinal);
        Assert.DoesNotContain(journal.Messages, m => m.Contains("ghi nhận lần chạy này trước", StringComparison.Ordinal));
    }

    [Fact]
    public void Broken_progress_display_does_not_stop_the_run()
    {
        var (backend, plan) = Arrange();
        var root = Directory.CreateTempSubdirectory("tsudisk-tien-do-").FullName;
        try
        {
            var result = PlanExecution.Run(backend, dir => new FileJournalStore(dir), plan, root, dryRun: false, "test",
                new DateTime(2026, 12, 24, 1, 2, 3), _ => throw new InvalidOperationException("cửa sổ đã đóng"));
            Assert.Equal(RunState.Succeeded, result.Journal.State);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Step_failure_still_rolls_back_when_the_journal_is_broken()
    {
        var (backend, plan) = Arrange();
        backend.FailOn.Add("resize");
        var broken = false;
        var store = new FailingStore(j => broken |= j.Steps.Any(s => s.Status == StepStatus.Failed));

        var journal = new PlanRunner(backend, store).Run(plan, Real);

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.Single(backend.Layout.Partitions, p => p.Kind == PartitionKind.Recovery);
        Assert.True(backend.WinRe.Enabled);
        // Nhat ky tren dia dung o "Dang chay" ⇒ lan chay sau bi chan toi khi nguoi dung ghi nhan.
        Assert.True(InterruptedRuns.NeedsResolution(store.Saved[^1]));
    }

    [Fact]
    public void Losing_only_the_final_record_keeps_the_result_and_blocks_the_next_run()
    {
        var (backend, plan) = Arrange();
        var store = new FailingStore(j => j.State == RunState.Succeeded);

        var journal = new PlanRunner(backend, store).Run(plan, Real);

        Assert.Equal(RunState.Succeeded, journal.State);
        Assert.Empty(SafetyGuard.CheckActual(plan, backend.Layout));
        Assert.True(InterruptedRuns.NeedsResolution(store.Saved[^1]));
    }

    [Fact]
    public void Journal_that_never_works_changes_nothing()
    {
        var (backend, plan) = Arrange();
        var before = backend.Layout;

        var journal = new PlanRunner(backend, new FailingStore(_ => true)).Run(plan, Real);

        Assert.Equal(RunState.RolledBack, journal.State);
        Assert.Same(before, backend.Layout);
        Assert.Equal(["health", "scan", "backup"], backend.Calls);
    }

    /// <summary>Chi co nghia tren Windows (CI chay rieng lop nay o job Windows): o Linux doi ten de tep dang mo luon duoc.</summary>
    [Fact]
    public async Task File_store_waits_for_a_reader_that_blocks_replacement()
    {
        var dir = Directory.CreateTempSubdirectory("tsudisk-nhat-ky-").FullName;
        try
        {
            var (_, plan) = Arrange();
            var journal = new RunJournal("run-1", plan, RunState.Running, [], [], "test");
            var store = new FileJournalStore(dir);
            store.Save(journal);
            var reader = new FileStream(store.JournalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            var release = Task.Run(async () =>
            {
                await Task.Delay(1500);
                await reader.DisposeAsync();
            });
            var watch = Stopwatch.StartNew();

            store.Save(journal with { State = RunState.Succeeded });

            if (OperatingSystem.IsWindows())
                Assert.True(watch.ElapsedMilliseconds >= 1000, "Bài thử không giữ được tệp nên không chứng minh gì.");
            await release;
            Assert.Contains("Succeeded", await File.ReadAllTextAsync(store.JournalPath), StringComparison.OrdinalIgnoreCase);
            Assert.False(File.Exists(store.JournalPath + ".tmp"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
