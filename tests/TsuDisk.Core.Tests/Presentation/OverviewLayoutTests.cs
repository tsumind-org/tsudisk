using System.Text.RegularExpressions;
using TsuDisk.Core.Model;
using TsuDisk.Core.Presentation;
using static TsuDisk.Core.Tests.Fixtures;

namespace TsuDisk.Core.Tests.Presentation;

/// <summary>
/// Man Tong quan + cot trai + kieu phang (DESIGN_SYSTEM 5.1). Logic thuan duoc kiem truc tiep; phan XAML (project WPF khong chay
/// tren Linux) duoc kiem bang doc ma nguon: dung 6 muc cot trai, khong con gradient/bong/kinh mo, moi khoa chuoi co that.
/// </summary>
public class OverviewLayoutTests
{
    [Fact]
    public void Cau_trang_thai_lay_o_he_thong_va_dung_luong_trong_that()
    {
        var f = OverviewStatus.Build(RealMachine20261116(), 'C');

        Assert.Equal(OverviewKind.DriveFree, f.Kind);
        Assert.Equal('C', f.Drive);
        Assert.Equal(68_610_000_000, f.FreeBytes);
        Assert.Equal(284_663_218_176, f.TotalBytes);
    }

    [Fact]
    public void Khong_biet_o_he_thong_thi_chon_phan_vung_co_chu_cai_va_dung_luong_trong()
    {
        var f = OverviewStatus.Build(RealMachine20261116(), null);

        Assert.Equal(OverviewKind.DriveFree, f.Kind);
        Assert.NotNull(f.Drive);
    }

    [Fact]
    public void Khong_co_dung_luong_trong_thi_chi_noi_phan_chua_cap_phat()
    {
        var layout = DirectGap(); // cac o khong co FreeBytes
        var f = OverviewStatus.Build(layout, 'C');

        Assert.Equal(OverviewKind.Unallocated, f.Kind);
        Assert.Null(f.Drive);
        Assert.Equal(layout.UnallocatedTotal, f.UnallocatedBytes);
    }

    [Fact]
    public void Khong_co_dia_thi_khong_bia_so_lieu() =>
        Assert.Equal(OverviewKind.None, OverviewStatus.Build(null, 'C').Kind);

    [Theory]
    [InlineData(0.02, false)]
    [InlineData(0.089, false)]
    [InlineData(0.09, true)]
    [InlineData(0.6, true)]
    public void Khoi_qua_hep_thi_bo_nhan(double fraction, bool expected) => Assert.Equal(expected, DiskMap.ShowsLabel(fraction));

    [Theory]
    [InlineData(5, 10, false)]
    [InlineData(10, 10, false)]
    [InlineData(11, 10, true)]
    [InlineData(0, 10, false)]
    public void Chi_mot_trang_thi_an_nut_trang(int total, int size, bool buttons) =>
        Assert.Equal(buttons, new PageWindow(total, size).ShowsPageButtons);

    [Fact]
    public void Chi_mot_trang_van_giu_bo_chon_so_ban_ghi()
    {
        var xaml = Xaml();
        var combo = xaml.IndexOf("x:Name=\"PageSize\"", StringComparison.Ordinal);
        var buttons = xaml.IndexOf("Visibility=\"{Binding ShowPageButtons", StringComparison.Ordinal);
        Assert.True(combo > 0 && buttons > 0);
        // Bo chon nam NGOAI khoi bi an theo ShowPageButtons (khoi do bat dau sau ComboBox).
        Assert.True(combo < buttons);
        Assert.DoesNotContain("<ComboBox x:Name=\"PageSize\" Visibility", xaml);
    }

    [Fact]
    public void Cot_trai_co_dung_cac_muc_va_cuoi_cot_la_Cai_dat_Gioi_thieu()
    {
        var xaml = Xaml();
        var ids = Regex.Matches(xaml, @"AutomationProperties\.AutomationId=""(Nav\w+|AboutButton)""").Select(m => m.Groups[1].Value).ToList();

        Assert.Equal(["NavSettings", "AboutButton", "NavOverview", "NavPartitions", "NavPlan", "NavLog"], ids);
        var dockBottom = xaml.IndexOf("<StackPanel DockPanel.Dock=\"Bottom\">", StringComparison.Ordinal);
        Assert.True(dockBottom > 0 && dockBottom < xaml.IndexOf("x:Name=\"NavSettings\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Moi_x_Name_de_E2E_tim_van_con_va_khong_trung()
    {
        var xaml = Xaml();
        var names = Regex.Matches(xaml, @"x:Name=""(\w+)""").Select(m => m.Groups[1].Value).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        foreach (var id in new[] { "Map", "Table", "DiskBox", "RefreshButton", "AboutButton", "PlanExtendButton", "PlanRenameButton", "PlanCreateButton",
            "RenameLetterBox", "RenameLabelBox", "CreateSizeBox", "CreateFileSystemBox", "CreateLabelBox", "CreateLetterBox", "ApplyPlanButton",
            "RelaunchButton", "RunResultText", "RefusalTextBlock", "PageSize", "Summary", "StatusText" })
            Assert.Contains(id, names);
    }

    [Fact]
    public void Kieu_phang_khong_con_gradient_bong_kinh_mo_hay_dich_chuyen()
    {
        foreach (var file in new[] { "MainWindow.xaml", "App.xaml", "AboutWindow.xaml", "ConfirmWindow.xaml" })
        {
            var path = DocumentationConsistencyTests.RepoPath("src", "TsuDisk.Gui", file);
            if (!File.Exists(path))
                continue;
            var text = File.ReadAllText(path);
            foreach (var banned in new[] { "LinearGradientBrush", "RadialGradientBrush", "DropShadowEffect", "BlurEffect", "RenderTransform",
                "TranslateTransform", "primary-from", "primary-to", "primary-shadow", "{DynamicResource glow}", "{DynamicResource glass" })
                Assert.DoesNotContain(banned, text);
        }
    }

    [Fact]
    public void Tieu_de_dung_chung_phong_chu_noi_dung_va_khong_dung_em_dash()
    {
        var xaml = Xaml();
        Assert.DoesNotContain("font-display", xaml);
        Assert.DoesNotContain('\u2014', xaml);
    }

    [Fact]
    public void Man_tong_quan_khong_khang_dinh_suc_khoe()
    {
        var resx = File.ReadAllText(DocumentationConsistencyTests.RepoPath("src", "TsuDisk.Gui", "Resources", "Strings.resx"));
        var status = Regex.Matches(resx, @"<data name=""Status\w+""[^>]*><value>([^<]*)</value>").Select(m => m.Groups[1].Value);
        foreach (var text in status)
        {
            Assert.DoesNotContain("khỏe", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("khoẻ", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("không phát hiện", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("tốt", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Moi_StaticResource_trong_MainWindow_co_that()
    {
        var xaml = Xaml();
        var app = File.ReadAllText(DocumentationConsistencyTests.RepoPath("src", "TsuDisk.Gui", "App.xaml"));
        var keys = Regex.Matches(xaml + app, @"x:Key=""([\w-]+)""").Select(m => m.Groups[1].Value).ToHashSet();
        var used = Regex.Matches(xaml, @"\{StaticResource ([\w-]+)\}").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.NotEmpty(used);
        foreach (var key in used)
            Assert.Contains(key, keys);
    }

    [Fact]
    public void Moi_Binding_dieu_huong_co_thuoc_tinh_tuong_ung_trong_ViewModel()
    {
        var xaml = Xaml();
        var vm = File.ReadAllText(DocumentationConsistencyTests.RepoPath("src", "TsuDisk.Gui", "ViewModels.cs"));
        foreach (var prop in new[] { "IsOverviewPage", "IsPartitionsPage", "IsPlanPage", "IsLogPage", "IsSettingsPage", "IsDiskPage", "StatusSentence",
            "CanExtendSelected", "HasPartitionActions", "ShowNoPartitionActions", "SelectedName", "ShowPlanEmpty", "ShowLogEmpty", "ShowPageButtons",
            "ShowMapLabel", "Navigate" })
        {
            Assert.Contains("{Binding " + prop, xaml.Replace("{Binding " + prop + ",", "{Binding " + prop));
            Assert.Matches(@"\b" + prop + @"\b\s*(=>|\{|=)", vm);
        }
    }

    private static string Xaml() => File.ReadAllText(DocumentationConsistencyTests.RepoPath("src", "TsuDisk.Gui", "MainWindow.xaml"));
}
