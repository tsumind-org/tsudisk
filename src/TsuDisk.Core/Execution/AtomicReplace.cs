namespace TsuDisk.Core.Execution;

/// <summary>
/// Doi ten tep tam de len tep dich, co thu lai (LO-0069). Windows tu choi (UnauthorizedAccessException/IOException) khi chuong trinh
/// khac dang mo tep dich: diet virus, trinh lap chi muc, cua so xem nhat ky. Nhat ky ghi giua cac buoc doi phan vung nen mot lan bi giu
/// thoang qua KHONG duoc lam dung ca lan chay. Het luot van nem loi goc.
/// </summary>
public static class AtomicReplace
{
    public const int MaxAttempts = 20;

    /// <summary>Cho giua hai luot: 25 ms, tang dan, toi da 400 ms (tong khoang 6 giay).</summary>
    public static TimeSpan DelayAfter(int attempt) => TimeSpan.FromMilliseconds(Math.Min(25 * (1 << Math.Min(attempt, 4)), 400));

    public static void Move(string temp, string target) =>
        Move(() => File.Move(temp, target, overwrite: true), Thread.Sleep);

    /// <summary>Ban tach thao tac va dong ho de test.</summary>
    public static void Move(Action move, Action<TimeSpan> wait)
    {
        ArgumentNullException.ThrowIfNull(move);
        ArgumentNullException.ThrowIfNull(wait);
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                move();
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < MaxAttempts - 1)
            {
                wait(DelayAfter(attempt));
            }
        }
    }
}
