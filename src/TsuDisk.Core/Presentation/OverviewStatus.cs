using TsuDisk.Core.Model;

namespace TsuDisk.Core.Presentation;

/// <summary>Loai cau trang thai o man Tong quan.</summary>
public enum OverviewKind
{
    /// <summary>Khong co dia nao de noi.</summary>
    None,

    /// <summary>Co phan vung he thong/khoi dong mang chu cai va biet dung luong trong: "O C: con trong X tren Y".</summary>
    DriveFree,

    /// <summary>Khong biet dung luong trong cua phan vung nao: chi noi dung luong chua cap phat cua dia.</summary>
    Unallocated,
}

/// <summary>Du kien that dung de ghep cau trang thai. Chi la SU THAT doc duoc tu dia - khong suy dien suc khoe.</summary>
public sealed record OverviewFacts(OverviewKind Kind, char? Drive, long FreeBytes, long TotalBytes, long UnallocatedBytes, int DiskNumber);

/// <summary>
/// Dung du kien cho mot cau trang thai duy nhat (DESIGN_SYSTEM muc 5.1: man dau co mot cau trang thai). TsuDisk hien KHONG
/// co buoc kiem suc khoe dia trong giao dien nen cau nay KHONG bao gio noi "khong phat hien loi" - chi dung luong.
/// </summary>
public static class OverviewStatus
{
    public static OverviewFacts Build(DiskLayout? layout, char? systemDrive)
    {
        if (layout is null)
            return new OverviewFacts(OverviewKind.None, null, 0, 0, 0, 0);
        var number = layout.Disk.Number;
        var unallocated = layout.UnallocatedTotal;
        var partition = Pick(layout, systemDrive);
        return partition is { DriveLetter: { } letter, FreeBytes: { } free }
            ? new OverviewFacts(OverviewKind.DriveFree, letter, free, partition.Size, unallocated, number)
            : new OverviewFacts(OverviewKind.Unallocated, null, 0, 0, unallocated, number);
    }

    private static PartitionInfo? Pick(DiskLayout layout, char? systemDrive)
    {
        if (systemDrive is { } sys && layout.FindByLetter(sys) is { } bySystem)
            return bySystem;
        return layout.Ordered.FirstOrDefault(p => p.DriveLetter is not null && p.FreeBytes is not null && (p.IsSystem || p.IsBoot))
            ?? layout.Ordered.FirstOrDefault(p => p.DriveLetter is not null && p.FreeBytes is not null);
    }
}
