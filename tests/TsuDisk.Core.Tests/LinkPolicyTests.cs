using TsuDisk.Core.Integrity;

namespace TsuDisk.Core.Tests;

/// <summary>Bang ca danh sach trang va luong xac nhan: MO_NGOAI_APP muc 3 diem 9 (PRODUCT_POLICY 3.9).</summary>
public class LinkPolicyTests
{
    [Theory]
    [InlineData("https://tsumind.com/hop-tac/x?a=1", "https://tsumind.com/hop-tac/x?a=1")]
    [InlineData("HTTPS://TSUMIND.COM/", "https://tsumind.com/")]
    [InlineData("https://files.tsumind.com/", "https://files.tsumind.com/")]
    [InlineData("https://tsumind.com:443/", "https://tsumind.com/")]
    [InlineData("https://tsumind.com/a%20b", "https://tsumind.com/a%20b")]
    public void Qua(string raw, string opened) => Assert.Equal(opened, LinkPolicy.Check(raw)?.AbsoluteUri);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tsumind.com")]
    [InlineData("http://tsumind.com/")]
    [InlineData("https://tsumind.com.evil.vn/")]
    [InlineData("https://eviltsumind.com/")]
    [InlineData("https://user@tsumind.com/")]
    [InlineData("https://@tsumind.com/")]
    [InlineData("https://:@tsumind.com/")]
    [InlineData("https://tsumind.com:8443/")]
    [InlineData("https://tsumind.com./")]
    [InlineData("https://tsumind.com\\@evil.vn/")]
    [InlineData("https://%74sumind.com/")]
    [InlineData("https://github.com/tsumind-org/tsudisk")]
    [InlineData("https://github.com/khac/tsudisk")]
    [InlineData("https://github.com/tsumind-org/../khac/x")]
    [InlineData("https://github.com.evil.vn/tsumind-org/")]
    [InlineData("https://xn--tsumnd-x.com/")]
    [InlineData("https://xn--a.tsumind.com/")]
    [InlineData("https://tsum\u00ednd.com/")]
    [InlineData("https://tsumind.com/a b")]
    [InlineData("https://tsumind.com/\n")]
    [InlineData("javascript:alert(1)")]
    [InlineData("intent://tsumind.com/")]
    [InlineData("file:///C:/Windows")]
    [InlineData("data:text/html,x")]
    [InlineData("ms-windows-store://pdp/?productid=9NABC")]
    public void Truot(string? raw)
    {
        Assert.Null(LinkPolicy.Check(raw));
        var asked = false;
        Assert.False(ExternalExit.Request(raw, _ => asked = true, _ => Assert.Fail("khong duoc mo")));
        Assert.False(asked);
    }

    [Fact]
    public void Huy_thi_khong_mo()
        => Assert.False(ExternalExit.Request("https://tsumind.com/", _ => false, _ => Assert.Fail("khong duoc mo")));

    [Fact]
    public void Dong_y_thi_mo_dung_mot_lan_chuoi_da_tuan_tu_hoa()
    {
        var opened = new List<string>();
        Assert.True(ExternalExit.Request("HTTPS://DISK.TSUMIND.COM:443", uri =>
        {
            Assert.Empty(opened);   // hoi truoc, chua mo
            Assert.Equal("disk.tsumind.com", uri.IdnHost);
            return true;
        }, opened.Add));
        Assert.Equal(["https://disk.tsumind.com/"], opened);
    }

    [Fact]
    public void Url_ban_ke_ngoai_danh_sach_trang_thi_ve_trang_tai()
    {
        Assert.Equal("https://disk.tsumind.com/download/", UpdateAction.SafeUrl(new Uri("https://github.com/tsumind-org/tsudisk/releases/latest")).AbsoluteUri);
        Assert.Equal("https://disk.tsumind.com/x", UpdateAction.SafeUrl(new Uri("https://disk.tsumind.com/x")).AbsoluteUri);
        Assert.NotNull(LinkPolicy.Check(UpdateAction.DownloadPage.OriginalString));
        Assert.NotNull(LinkPolicy.Check(ProductLinks.WebsiteUri.OriginalString));
    }
}
