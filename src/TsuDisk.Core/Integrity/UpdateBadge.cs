namespace TsuDisk.Core.Integrity;

/// <summary>Muc huy hieu "ban cu" (APP_INTEGRITY 2.6): cham dung mot ban = vang, tu hai ban = do.</summary>
public enum UpdateBadgeLevel
{
    None,
    Warning,
    Critical,
}

/// <summary>Tinh muc va nhan tro nang cua huy hieu; <c>TsuDisk.Gui</c> chi ve.</summary>
public static class UpdateBadge
{
    public static UpdateBadgeLevel For(GateDecision? decision) => decision switch
    {
        not { IsLocked: true } => UpdateBadgeLevel.None,
        { Behind: >= 2 } => UpdateBadgeLevel.Critical,
        _ => UpdateBadgeLevel.Warning,
    };

    /// <summary>Nguyen van APP_INTEGRITY 2.6.</summary>
    public static string? Label(UpdateBadgeLevel level) => level switch
    {
        UpdateBadgeLevel.Warning => "Có phiên bản mới - cần cập nhật",
        UpdateBadgeLevel.Critical => "Đã cũ nhiều phiên bản - cần cập nhật ngay",
        _ => null,
    };

    /// <summary>So ban moi hon ban dang chay. Ban ke khong co <c>recent</c> hop le ⇒ 1, khong doan.</summary>
    public static int CountBehind(ChannelRelease release, AppVersion current)
    {
        ArgumentNullException.ThrowIfNull(release);
        ArgumentNullException.ThrowIfNull(current);
        if (!(release.Latest > current))
            return 0;
        return Math.Max(1, release.Recent.Count(v => v > current));
    }
}
