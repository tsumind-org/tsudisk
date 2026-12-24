using System.Windows;
using System.Windows.Automation;
using TsuDisk.Core.Integrity;

namespace TsuDisk.Gui;

/// <summary>Modal xac nhan truoc khi mo trinh duyet (PRODUCT_POLICY 3.9). Chi nhan <see cref="Uri"/> da qua <see cref="LinkPolicy"/>.</summary>
internal sealed partial class ExternalLinkWindow : Window
{
    public ExternalLinkWindow(Uri uri)
    {
        InitializeComponent();
        var l = Loc.Instance;
        var destination = l[ExternalExit.DestinationKey(uri)];
        var url = uri.AbsoluteUri;
        var hostAt = url.IndexOf(uri.IdnHost, StringComparison.Ordinal);
        Title = l.Format("ExitTitle", destination, uri.IdnHost);
        TitleText.Text = Title;
        SchemeRun.Text = url[..hostAt];
        HostRun.Text = uri.IdnHost;
        RestRun.Text = url[(hostAt + uri.IdnHost.Length)..];
        OpenExitButton.Content = l.Format("ExitOpen", destination);
        AutomationProperties.SetName(this, Title);
        AutomationProperties.SetHelpText(this, BodyText.Text + " " + url);
        AutomationProperties.SetName(AddressBox, url);
        SourceInitialized += (_, _) => ThemeManager.ApplyTitleBar(this);
    }

    private void OnOpen(object sender, RoutedEventArgs e) => DialogResult = true;

    /// <summary>Dua cua so ra ngoai man hinh de chup anh (khong nhay len desktop).</summary>
    internal void PrepareForCapture()
    {
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -32000;
        Top = -32000;
    }
}
