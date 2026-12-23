namespace TsuDisk.Core.Integrity;

/// <summary>
/// Danh sach trang GHIM TRONG MA cho moi dia chi app mo ra ngoai (PRODUCT_POLICY 3.9, MO_NGOAI_APP muc 3 diem 4-5): chi <c>https</c> toi
/// <c>tsumind.com</c> va <c>*.tsumind.com</c>. TsuDisk chua len cua hang nao nen khong co scheme cua hang.
/// </summary>
public static class LinkPolicy
{
    private const string Root = "tsumind.com";

    /// <summary>
    /// Kiem chuoi GOC truoc, roi moi phan tich. Tra ve doi tuong da phan tich (noi goi mo <see cref="Uri.AbsoluteUri"/>, khong mo chuoi goc);
    /// khong khop ⇒ null.
    /// </summary>
    public static Uri? Check(string? raw)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length > 2048) return null;
        foreach (var c in raw)
            if (c is <= ' ' or >= (char)0x7f or '\\') return null;

        var start = raw.IndexOf("//", StringComparison.Ordinal);
        if (start < 0) return null;
        var authority = raw[(start + 2)..];
        var end = authority.IndexOfAny(['/', '?', '#']);
        if (end >= 0) authority = authority[..end];
        if (authority.Contains('%', StringComparison.Ordinal) || authority.Contains('@', StringComparison.Ordinal)) return null;

        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme != Uri.UriSchemeHttps || uri.Port != 443 || uri.UserInfo.Length > 0) return null;
        var host = uri.IdnHost;
        if (host != Root && !host.EndsWith("." + Root, StringComparison.Ordinal)) return null;
        return host.Split('.').Any(label => label.Length == 0 || label.StartsWith("xn--", StringComparison.Ordinal)) ? null : uri;
    }
}

/// <summary>Mot lan ra ngoai app: kiem danh sach trang ⇒ hoi nguoi dung ⇒ mo dung mot lan. Khong khop thi khong hoi, khong mo.</summary>
public static class ExternalExit
{
    /// <param name="raw">Dia chi muon mo.</param>
    /// <param name="confirm">Modal xac nhan; <c>false</c> = Huy/Esc.</param>
    /// <param name="open">Mo chuoi da tuan tu hoa lai.</param>
    /// <returns><c>true</c> khi da goi mo.</returns>
    public static bool Request(string? raw, Func<Uri, bool> confirm, Action<string> open)
    {
        ArgumentNullException.ThrowIfNull(confirm);
        ArgumentNullException.ThrowIfNull(open);
        if (LinkPolicy.Check(raw) is not { } uri || !confirm(uri)) return false;
        open(uri.AbsoluteUri);
        return true;
    }

    /// <summary>Ten dich dung khuon mau: goc = trang chu, con lai = trang san pham.</summary>
    public static string DestinationKey(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return uri.IdnHost == "tsumind.com" ? "ExitHome" : "ExitProduct";
    }
}
