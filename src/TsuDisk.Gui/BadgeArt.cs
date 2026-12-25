using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using TsuDisk.Core.Integrity;

namespace TsuDisk.Gui;

/// <summary>Ve huy hieu "ban cu" (APP_INTEGRITY 2.6): goc duoi phai logo trong cua so va nut thanh tac vu.</summary>
internal static class BadgeArt
{
    public static void Apply(Window window, Image target, UpdateBadgeLevel level)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(target);
        try
        {
            Draw(window, target, level);
        }
#pragma warning disable CA1031 // huy hieu chi de trang tri: loi ve khong bao gio duoc can man khoa hien len
        catch (Exception)
#pragma warning restore CA1031
        {
            target.Visibility = Visibility.Collapsed;
        }
    }

    private static void Draw(Window window, Image target, UpdateBadgeLevel level)
    {
        if (UpdateBadge.Label(level) is not { } label)
        {
            target.Visibility = Visibility.Collapsed;
            window.TaskbarItemInfo = null;
            return;
        }
        var name = level == UpdateBadgeLevel.Critical ? "critical" : "warning";
        var contrast = SystemParameters.HighContrast ? "-hc" : "";
        var art = new BitmapImage(new Uri($"pack://application:,,,/Resources/badge-update-{name}{contrast}-32.png"));
        target.Source = art;
        target.ToolTip = label;
        AutomationProperties.SetName(target, label);
        target.Visibility = Visibility.Visible;
        // Windows doc Description cung anh phu cho cong cu tro nang.
        window.TaskbarItemInfo = new TaskbarItemInfo { Overlay = art, Description = label };
    }
}
