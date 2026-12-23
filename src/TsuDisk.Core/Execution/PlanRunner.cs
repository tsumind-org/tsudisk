using TsuDisk.Core.Health;
using TsuDisk.Core.Model;
using TsuDisk.Core.Planning;
using TsuDisk.Core.Safety;

namespace TsuDisk.Core.Execution;

/// <param name="ConfirmedLowSpace">Chu cai o nguoi dung da GO LAI de chay tiep du trong duoi 15% (D1.1, ADR-0015).</param>
public sealed record RunOptions(bool DryRun, string RunDirectory, string ToolVersion, IReadOnlySet<char>? ConfirmedLowSpace = null);

/// <summary>
/// Chay ke hoach qua <see cref="IDiskBackend"/>. Nguyen tac:
/// <list type="bullet">
/// <item>Truoc khi bat dau: doc lai bo cuc, dau van tay phai trung voi luc lap ke hoach.</item>
/// <item>Tien kiem D1/D2 (<see cref="Preflight"/>): do lai ngay truoc buoc dau, ghi so do vao nhat ky, chan neu khong dat.</item>
/// <item>Truoc MOI buoc doi o: kiem lai dieu kien tien quyet tren bo cuc doc moi (dung phan vung, dung offset, dung loai).</item>
/// <item>Sau moi buoc: kiem chung hau qua (vd. kich thuoc that sau khi mo rong).</item>
/// <item>Loi giua chung: chay cac buoc bu (compensation) theo thu tu nguoc de tro ve trang thai an toan.</item>
/// <item>Nhat ky (LO-0069): PHAI ghi duoc "Dang chay" truoc buoc doi o, khong thi khong chay buoc do. Khi o da doi, loi ghi nhat ky
/// khong lam hong buoc da xong va khong chan hoan tac; nhat ky tren dia con "Dang chay" nen lan chay sau se dung lai hoi (InterruptedRuns).</item>
/// <item>Cuoi cung: SafetyGuard.CheckActual doi chieu bo cuc that voi bo cuc du kien.</item>
/// </list>
/// </summary>
public sealed class PlanRunner(IDiskBackend backend, IJournalStore store, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public RunJournal Run(Plan plan, RunOptions options)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(options);
        var session = new Session(plan, options, store, _clock);

        var current = backend.ReadLayout(plan.DiskNumber);
        if (LayoutFingerprint.Compute(current) != plan.LayoutFingerprint)
            return session.Finish(RunState.Aborted, "Bố cục đĩa đã thay đổi kể từ lúc lập kế hoạch - lập lại kế hoạch rồi chạy lại.");

        if (RunPreflight(plan, options, session) is { } refusal)
            return session.Finish(RunState.Aborted, refusal);

        var compensations = new List<Compensation>();
        foreach (var step in plan.Steps)
        {
            if (options.DryRun && step.ChangesDisk || options.DryRun && step.Kind is StepKind.DisableWinRe or StepKind.EnableWinRe)
            {
                session.Mark(step, StepStatus.Skipped, "Chạy thử: bỏ qua bước thay đổi hệ thống.");
                continue;
            }
            if (options.DryRun && step.Kind == StepKind.VerifyLayout)
            {
                session.Mark(step, StepStatus.Skipped, "Chạy thử: không có gì để đối chiếu.");
                continue;
            }

            string? message;
            try
            {
                session.Begin(step, required: step.ChangesDisk || step.Kind == StepKind.DisableWinRe);
                message = Execute(step, plan, options, compensations);
            }
            catch (Exception ex)
            {
                // Bat rong co chu dich: moi loi (ke ca ManagementException/IOException cua backend) phai dan toi
                // rollback, khong duoc lot ra ngoai giua chung.
                session.Mark(step, StepStatus.Failed, ex.Message);
                return session.Finish(Rollback(compensations, session), $"Bước {step.Index} thất bại: {ex.Message}");
            }
            // Ngoai try: buoc da xong that, ghi nhat ky hong khong duoc bien no thanh "that bai" roi hoan tac.
            session.Mark(step, StepStatus.Done, message);
        }

        return session.Finish(options.DryRun ? RunState.DryRunCompleted : RunState.Succeeded,
            options.DryRun ? "Chạy thử xong - không có thay đổi nào trên đĩa." : "Hoàn tất, bố cục thật khớp kế hoạch.");
    }

    /// <summary>Tien kiem D1/D2 (ADR-0015). Tra ve ly do chan, hoac null khi duoc chay tiep.</summary>
    private string? RunPreflight(Plan plan, RunOptions options, Session session)
    {
        PreflightReport report;
        try
        {
            report = Preflight.Evaluate(plan, backend);
        }
        catch (Exception ex)
        {
            // Bat rong co chu dich: khong do duoc thi khong duoc doan la an toan.
            return $"Không tiền kiểm được ổ đĩa ({ex.Message}) - không thay đổi gì.";
        }
        foreach (var fact in report.Facts)
            session.Note($"Tiền kiểm: {fact}");
        var blocking = report.Blocking(options.ConfirmedLowSpace);
        foreach (var issue in report.Issues.Except(blocking))
            session.Note($"Tiền kiểm: {issue.Message} Người dùng đã gõ lại {issue.Letter} để chạy tiếp.");
        if (blocking.Count == 0)
            return null;
        var text = string.Join(" | ", blocking.Select(i => $"{i.Message} {i.Hint}"));
        if (options.DryRun)
        {
            session.Note($"Chạy thử: lần chạy thật sẽ bị chặn - {text}");
            return null;
        }
        return $"Tiền kiểm chặn, không thay đổi gì: {text}";
    }

    private string? Execute(PlanStep step, Plan plan, RunOptions options, List<Compensation> compensations)
    {
        var disk = plan.DiskNumber;
        switch (step.Kind)
        {
            case StepKind.CheckHealth:
            {
                var verdict = HealthEvaluator.Evaluate(backend.ReadHealth(disk));
                if (!verdict.AllowsWrites)
                    throw new DiskOperationException("Ổ đĩa có dấu hiệu hỏng - không thay đổi bảng phân vùng. Sao lưu dữ liệu và thay ổ trước: " + string.Join(" ", verdict.Reasons));
                return $"{verdict.Level}: {string.Join(" ", verdict.Reasons)}";
            }
            case StepKind.ScanVolume:
            {
                var scan = backend.ScanVolume(step.DriveLetter!.Value);
                if (!scan.Healthy)
                    throw new DiskOperationException($"Hệ thống tệp {step.DriveLetter}: báo lỗi ({scan.Detail}). Chạy chkdsk /f trước.");
                return scan.Detail;
            }
            case StepKind.Backup:
                backend.SaveBackups(options.RunDirectory, plan.Before);
                return $"Đã lưu bản sao lưu vào {options.RunDirectory}";

            case StepKind.DisableWinRe:
                // Moi buoc bu dang ky TRUOC lenh va tu xem o that: lenh co the da doi xong roi moi bao loi (LO-0069).
                compensations.Add(new Compensation("enable-winre", "Bật lại WinRE", EnsureWinReEnabled));
                backend.DisableWinRe();
                if (!backend.WinReImageOnSystemDrive())
                    throw new DiskOperationException("Sau khi tắt WinRE không thấy Winre.wim trên ổ hệ thống - dừng để không mất ảnh khôi phục.");
                return "Winre.wim đã nằm trên ổ hệ thống.";

            case StepKind.DeletePartition:
            {
                var victim = RequirePartition(disk, step.Offset!.Value, step.PartitionNumber);
                if (victim.Kind != PartitionKind.Recovery || victim.Size != step.Size)
                    throw new DiskOperationException($"Phân vùng {victim.PartitionNumber} không còn đúng là Recovery {step.Size} byte như kế hoạch.");
                compensations.Add(new Compensation("recreate-recovery", $"Tạo lại Recovery tại vị trí cũ (offset {victim.Offset})",
                    () => RecreateRecovery(disk, victim, plan.Before.Disk.Style)));
                backend.DeletePartition(disk, victim.PartitionNumber);
                return null;
            }
            case StepKind.DeleteDataPartition:
            {
                var victim = RequirePartition(disk, step.Offset!.Value, step.PartitionNumber);
                if (victim.Kind != PartitionKind.BasicData || victim.IsSystem || victim.IsBoot || victim.Size != step.Size
                    || victim.DriveLetter != step.DriveLetter || (victim.Label ?? "") != (step.NewLabel ?? ""))
                {
                    throw new DiskOperationException($"Phân vùng {victim.PartitionNumber} không còn đúng là ổ {step.DriveLetter}: \"{step.NewLabel}\" " +
                        $"{Units.Format(step.Size!.Value)} như kế hoạch (chữ cái/nhãn/kích thước đã đổi) - dừng, không xóa.");
                }
                var letter = step.DriveLetter!.Value;
                // KHONG tu tao lai: Windows xoa trang dau phan vung moi (do o E2E) - tao lai chi lam mat boot sector. Doi chieu
                // loi sau buoc nay => can nguoi xu ly bang TestDisk (ADR-0005 muc 6).
                var hint = DeletePartitionPlanner.RecoveryHint(plan.Before, victim);
                compensations.Add(new Compensation("cannot-undo-delete", $"Ổ {letter}: đã xóa - không tự hoàn tác", () =>
                {
                    // Lenh xoa bi tu choi thi o con nguyen: khong co gi phai cuu.
                    if (backend.ReadLayout(disk).FindByOffset(victim.Offset) is not { } still || still.Size != victim.Size || still.Kind != victim.Kind)
                        throw new DiskOperationException(hint);
                    return false;
                }));
                backend.DeleteDataPartition(disk, victim.PartitionNumber, letter);
                return $"Đã xóa ổ {letter}: ({Units.Format(victim.Size)} trống).";
            }
            case StepKind.ExtendPartition:
            {
                var target = RequirePartition(disk, step.Offset!.Value, step.PartitionNumber);
                var max = backend.GetMaxPartitionSize(disk, target.PartitionNumber);
                if (max < step.Size!.Value)
                    throw new DiskOperationException($"Windows chỉ cho mở rộng tới {Units.Format(max)}, kế hoạch cần {Units.Format(step.Size.Value)}.");
                backend.ResizePartition(disk, target.PartitionNumber, step.Size.Value);
                var after = RequirePartition(disk, step.Offset.Value, target.PartitionNumber);
                if (Math.Abs(after.Size - step.Size.Value) > SafetyGuard.SizeTolerance)
                    throw new DiskOperationException($"Sau khi mở rộng, kích thước thật là {Units.Format(after.Size)}.");
                // Vi tri Recovery cu nay thuoc o dich: bo buoc bu "tao lai Recovery cu". Khong thu nho lai - o lon hon la
                // trang thai an toan. Buoc bu "bat lai WinRE" van giu: WinRE chay duoc tu Winre.wim tren o he thong.
                compensations.RemoveAll(c => c.Key == "recreate-recovery");
                return null;
            }
            case StepKind.ShrinkPartition:
            {
                var target = RequirePartition(disk, step.Offset!.Value, step.PartitionNumber);
                var min = backend.GetMinPartitionSize(disk, target.PartitionNumber);
                if (min > step.Size!.Value)
                    throw new DiskOperationException($"Windows chỉ cho thu nhỏ {target.DriveLetter}: tới {Units.Format(min)} (dữ liệu không dời được nằm ở cuối ổ), kế hoạch cần {Units.Format(step.Size.Value)}.");
                var oldSize = target.Size;
                compensations.Add(new Compensation("regrow", $"Nới {target.DriveLetter}: về lại {Units.Format(oldSize)}", () =>
                {
                    if (RequirePartition(disk, step.Offset!.Value, target.PartitionNumber).Size >= oldSize)
                        return false;
                    backend.ResizePartition(disk, target.PartitionNumber, oldSize);
                    return true;
                }));
                backend.ResizePartition(disk, target.PartitionNumber, step.Size.Value);
                var shrunk = RequirePartition(disk, step.Offset.Value, target.PartitionNumber);
                if (Math.Abs(shrunk.Size - step.Size.Value) > SafetyGuard.SizeTolerance)
                    throw new DiskOperationException($"Sau khi thu nhỏ, kích thước thật là {Units.Format(shrunk.Size)}.");
                return null;
            }
            case StepKind.CreateRecovery:
            {
                long? exact = plan.Operation == WinReGrowPlanner.Operation ? step.Size : null;
                compensations.Add(new Compensation("half-made-recovery", $"Kiểm phân vùng Recovery dở dang tại offset {step.Offset}", () =>
                {
                    // Khong tu xoa: chi bao, de nguoi dung xu ly theo huong dan.
                    if (backend.ReadLayout(disk).FindByOffset(step.Offset!.Value) is { } half && plan.Before.FindByOffset(half.Offset) is null)
                        throw new DiskOperationException($"Phân vùng {half.PartitionNumber} tại offset {half.Offset} có thể tạo dở. " +
                            "Kiểm trong Disk Management; không phải Recovery dùng được thì xoá nó rồi lập lại kế hoạch.");
                    return false;
                }));
                backend.CreateRecoveryPartition(disk, step.Offset!.Value, exact, plan.Before.Disk.Style);
                var created = backend.ReadLayout(disk).FindByOffset(step.Offset.Value)
                    ?? throw new DiskOperationException($"Không thấy phân vùng Recovery mới tại offset {step.Offset}.");
                if (created.Kind != PartitionKind.Recovery)
                    throw new DiskOperationException("Phân vùng mới không mang loại Recovery.");
                // Chi sau hai phep kiem tren: Recovery moi da nam dung cho, khong con duong lui "tao lai Recovery cu" hay "noi lai o" nua.
                compensations.RemoveAll(c => c.Key is "recreate-recovery" or "regrow" or "half-made-recovery");
                return $"Phân vùng {created.PartitionNumber}, {Units.Format(created.Size)}";
            }
            case StepKind.EnableWinRe:
            {
                backend.EnableWinRe();
                var status = backend.ReadWinRe();
                if (!status.Enabled)
                    throw new DiskOperationException("WinRE vẫn tắt sau reagentc /enable.");
                var recovery = backend.ReadLayout(disk).Partitions.FirstOrDefault(p => status.LivesOn(p));
                return recovery is { Kind: PartitionKind.Recovery }
                    ? $"WinRE nằm trên phân vùng {recovery.PartitionNumber}."
                    : $"Cảnh báo: WinRE đang bật nhưng nằm ở đĩa {status.DiskNumber} phân vùng {status.PartitionNumber}, không phải Recovery mới.";
            }
            case StepKind.SetVolumeLabel:
            {
                var target = RequireRenameTarget(disk, step);
                var oldLabel = target.Label ?? "";
                compensations.Add(new Compensation("restore-label", $"Đặt lại nhãn \"{oldLabel}\"", () =>
                {
                    if ((RequirePartition(disk, step.Offset!.Value, target.PartitionNumber).Label ?? "") == oldLabel)
                        return false;
                    backend.SetVolumeLabel(disk, target.PartitionNumber, oldLabel);
                    return true;
                }));
                backend.SetVolumeLabel(disk, target.PartitionNumber, step.NewLabel!);
                var now = RequirePartition(disk, step.Offset!.Value, target.PartitionNumber);
                if (!string.Equals(now.Label ?? "", step.NewLabel, StringComparison.OrdinalIgnoreCase))
                    throw new DiskOperationException($"Sau khi đổi, nhãn thật là \"{now.Label}\".");
                return null;
            }
            case StepKind.SetDriveLetter:
            {
                var target = RequireRenameTarget(disk, step);
                var next = step.NewDriveLetter!.Value;
                if (backend.DriveLettersInUse().Contains(next))
                    throw new DiskOperationException($"Chữ cái {next}: vừa bị chiếm kể từ lúc lập kế hoạch - dừng.");
                var old = target.DriveLetter!.Value;
                // Bu theo chu cai THAT luc hoan tac (Windows co the da gan khac, hoac chua gan gi).
                compensations.Add(new Compensation("restore-letter", $"Gán lại chữ cái {old}:", () =>
                {
                    var actual = RequirePartition(disk, step.Offset!.Value, target.PartitionNumber).DriveLetter;
                    if (actual == old)
                        return false;
                    backend.SetDriveLetter(disk, target.PartitionNumber, actual, old);
                    return true;
                }));
                backend.SetDriveLetter(disk, target.PartitionNumber, old, next);
                var now = RequirePartition(disk, step.Offset!.Value, target.PartitionNumber);
                if (now.DriveLetter != next)
                    throw new DiskOperationException($"Sau khi đổi, ổ mang chữ cái {now.DriveLetter}: thay vì {next}:.");
                return null;
            }
            case StepKind.CreatePartition:
            {
                var offset = step.Offset!.Value;
                var size = step.Size!.Value;
                if (backend.ReadLayout(disk).Partitions.Any(p => p.Offset < offset + size && p.End > offset))
                    throw new DiskOperationException($"Vùng từ offset {offset} không còn trống - bố cục đã đổi, dừng.");
                // Dang ky TRUOC khi tao: lenh tao loi giua chung van co the de lai phan vung do dang.
                compensations.Add(new Compensation("delete-new", $"Xóa phân vùng vừa tạo tại offset {offset}",
                    () => DeleteCreated(disk, plan, step)));
                backend.CreateDataPartition(disk, offset, size, plan.Before.Disk.Style);
                var created = backend.ReadLayout(disk).FindByOffset(offset)
                    ?? throw new DiskOperationException($"Không thấy phân vùng mới tại offset {offset}.");
                if (created.Kind != PartitionKind.BasicData || Math.Abs(created.Size - size) > SafetyGuard.SizeTolerance)
                    throw new DiskOperationException($"Phân vùng mới không đúng loại/kích thước ({Units.Format(created.Size)}).");
                return $"Phân vùng {created.PartitionNumber}, {Units.Format(created.Size)}";
            }
            case StepKind.FormatVolume:
            {
                var target = RequirePartition(disk, step.Offset!.Value, null);
                if (plan.Before.FindByOffset(target.Offset) is not null)
                    throw new DiskOperationException("Phân vùng này có từ trước kế hoạch - cấm định dạng.");
                if (target.FileSystem is not (null or "RAW"))
                {
                    throw new DiskOperationException($"Phân vùng mới hiện ra hệ tệp {target.FileSystem} - vùng trống này có thể còn dữ liệu của " +
                        "một phân vùng đã xóa trước đây. KHÔNG định dạng; phân vùng sẽ được gỡ để giữ nguyên dữ liệu đó (khôi phục bằng TestDisk nếu cần).");
                }
                if (step.NewDriveLetter is { } wanted && backend.DriveLettersInUse().Contains(wanted))
                    throw new DiskOperationException($"Chữ cái {wanted}: vừa bị chiếm kể từ lúc lập kế hoạch - dừng.");
                backend.FormatVolume(disk, target.PartitionNumber, step.FileSystem!, step.NewLabel ?? "", step.NewDriveLetter);
                var now = RequirePartition(disk, target.Offset, null);
                if (!string.Equals(now.FileSystem, step.FileSystem, StringComparison.OrdinalIgnoreCase) || now.DriveLetter != step.NewDriveLetter)
                    throw new DiskOperationException($"Sau khi định dạng: hệ tệp {now.FileSystem ?? "RAW"}, chữ cái {now.DriveLetter} - không như kế hoạch.");
                return $"{now.FileSystem}, {now.DriveLetter}:";
            }
            case StepKind.VerifyLayout:
            {
                var violations = SafetyGuard.CheckActual(plan, backend.ReadLayout(disk));
                if (violations.Count > 0)
                    throw new InvalidOperationException("Bố cục thật lệch kế hoạch: " + string.Join(" | ", violations));
                return "Mọi phân vùng khác giữ nguyên vị trí và kích thước.";
            }
            default:
                throw new InvalidOperationException($"Loại bước chưa hỗ trợ: {step.Kind}");
        }
    }

    private PartitionInfo RequirePartition(int disk, long offset, int? expectedNumber)
    {
        var found = backend.ReadLayout(disk).FindByOffset(offset)
            ?? throw new DiskOperationException($"Không còn phân vùng tại offset {offset} - bố cục đã đổi, dừng.");
        if (expectedNumber is { } n && found.PartitionNumber != n)
            throw new DiskOperationException($"Phân vùng tại offset {offset} mang số {found.PartitionNumber}, kế hoạch ghi {n} - dừng.");
        return found;
    }

    /// <summary>Buoc bu cua DisableWinRe: dang bat thi thoi; bat roi phai thay bat that.</summary>
    private bool EnsureWinReEnabled()
    {
        try
        {
            if (backend.ReadWinRe().Enabled)
                return false;
        }
        catch (Exception)
        {
            // Bat rong co chu dich: khong doc duoc thi coi nhu dang tat, van phai thu bat.
        }
        backend.EnableWinRe();
        if (!backend.ReadWinRe().Enabled)
            throw new DiskOperationException("WinRE vẫn tắt sau reagentc /enable.");
        return true;
    }

    /// <summary>Buoc bu cua DeletePartition: Recovery cu con nguyen thi thoi; vung cu da bi chiem thi khong tao de len.</summary>
    private bool RecreateRecovery(int disk, PartitionInfo victim, PartitionStyle style)
    {
        var now = backend.ReadLayout(disk);
        if (now.FindByOffset(victim.Offset) is { } same && same.Size == victim.Size && same.Kind == PartitionKind.Recovery)
            return false;
        if (now.Partitions.FirstOrDefault(p => p.Offset < victim.End && p.End > victim.Offset) is { } taken)
            throw new DiskOperationException($"Vị trí Recovery cũ đang thuộc phân vùng {taken.PartitionNumber} - không tạo đè lên.");
        backend.CreateRecoveryPartition(disk, victim.Offset, Units.IsAligned(victim.Size, Units.MiB) ? victim.Size : null, style);
        return true;
    }

    /// <summary>Buoc bu cua CreatePartition: chi xoa khi chac chan la phan vung vua tao; khong co gi tai offset thi thoi.</summary>
    private bool DeleteCreated(int disk, Plan plan, PlanStep step)
    {
        var offset = step.Offset!.Value;
        var found = backend.ReadLayout(disk).FindByOffset(offset);
        if (found is null)
            return false;
        if (plan.Before.FindByOffset(offset) is not null || found.Kind != PartitionKind.BasicData
            || Math.Abs(found.Size - step.Size!.Value) > SafetyGuard.SizeTolerance)
            throw new DiskOperationException($"Phân vùng tại offset {offset} không khớp phân vùng vừa tạo - KHÔNG xóa.");
        backend.DeletePartition(disk, found.PartitionNumber);
        return true;
    }

    /// <summary>Doi chu cai/nhan: phan vung tai offset phai con dung chu cai, dung kich thuoc, dung loai nhu ke hoach.</summary>
    private PartitionInfo RequireRenameTarget(int disk, PlanStep step)
    {
        var target = RequirePartition(disk, step.Offset!.Value, step.PartitionNumber);
        if (target.DriveLetter != step.DriveLetter || target.Size != step.Size || target.Kind != PartitionKind.BasicData)
            throw new DiskOperationException($"Phân vùng {target.PartitionNumber} không còn đúng là ổ {step.DriveLetter}: như kế hoạch - dừng.");
        return target;
    }

    /// <param name="Undo">Tra ve true khi da hoan tac, false khi o van nhu cu nen khong phai lam gi.</param>
    private sealed record Compensation(string Key, string Title, Func<bool> Undo);

    private static RunState Rollback(List<Compensation> compensations, Session session)
    {
        var clean = true;
        for (var i = compensations.Count - 1; i >= 0; i--)
        {
            var (_, title, undo) = compensations[i];
            bool changed;
            try
            {
                changed = undo();
            }
            catch (Exception ex)
            {
                // Bat rong co chu dich: mot buoc bu hong khong duoc chan cac buoc bu con lai.
                clean = false;
                session.Note($"KHÔNG hoàn tác được: {title} - {ex.Message}");
                continue;
            }
            if (changed)
                session.Note($"Đã hoàn tác: {title}");
        }
        return clean ? RunState.RolledBack : RunState.NeedsAttention;
    }

    private sealed class Session(Plan plan, RunOptions options, IJournalStore store, TimeProvider clock)
    {
        private readonly List<StepRecord> _steps = [.. plan.Steps.Select(s =>
            new StepRecord(s.Index, s.Kind, s.Title, StepStatus.Pending, null, null, null))];
        private readonly List<string> _messages = [];
        private readonly string _runId = Path.GetFileName(options.RunDirectory);
        private bool _saveFailureNoted;

        /// <summary>Ghi "Dang chay". <paramref name="required"/>: khong ghi duoc thi nem loi, buoc doi o chua chay.</summary>
        public void Begin(PlanStep step, bool required)
        {
            Set(step, StepStatus.Running, null);
            if (TrySave(RunState.Running) is { } error && required)
                throw new DiskOperationException($"Không ghi được nhật ký ({error}) - bước này chưa chạy.");
        }

        /// <summary>Ghi ket qua buoc. Khong bao gio nem loi: o da o trang thai moi, nhat ky chi la ban ghi lai.</summary>
        public void Mark(PlanStep step, StepStatus status, string? message)
        {
            Set(step, status, message);
            TrySave(RunState.Running);
        }

        private void Set(PlanStep step, StepStatus status, string? message)
        {
            var i = step.Index - 1;
            var now = clock.GetLocalNow();
            _steps[i] = _steps[i] with
            {
                Status = status,
                StartedAt = status == StepStatus.Running ? now : _steps[i].StartedAt ?? now,
                FinishedAt = status == StepStatus.Running ? null : now,
                Message = message,
            };
        }

        public void Note(string message)
        {
            _messages.Add(message);
            TrySave(RunState.Running);
        }

        public RunJournal Finish(RunState state, string message)
        {
            _messages.Add(message);
            if (TrySave(state) is not null)
            {
                // Ket luan phai dung cuoi: giao dien lay dong cuoi lam ly do dung.
                _messages.Remove(message);
                _messages.Add(state == RunState.Aborted
                    ? "Chưa lưu được nhật ký của lần chạy này trên đĩa."
                    : "Kết quả chưa lưu được vào nhật ký trên đĩa. Lần chạy sau có thể yêu cầu ghi nhận lần chạy này trước.");
                _messages.Add(message);
            }
            return Snapshot(state);
        }

        private RunJournal Snapshot(RunState state) => new(_runId, plan, state, [.. _steps], [.. _messages], options.ToolVersion);

        /// <summary>Luu nhat ky; tra ve loi thay vi nem.</summary>
        private string? TrySave(RunState state)
        {
            try
            {
                store.Save(Snapshot(state));
                return null;
            }
            catch (Exception ex)
            {
                // Bat rong co chu dich: loi kho nhat ky khong duoc lot ra giua luc doi o hay hoan tac.
                if (!_saveFailureNoted)
                    _messages.Add($"Có lúc không ghi được nhật ký: {ex.Message}");
                _saveFailureNoted = true;
                return ex.Message;
            }
        }
    }
}
