# PHIẾU BÀN GIAO - Gỡ khoá bản kê cũ và phát hành tsudisk (điều kiện cuối để đóng XK3)

- **Mã phiếu**: BG-0019
- **Từ**: tsumind-standards (phiên `XD-0077`) - **Đến**: phiên kế tiếp của tsudisk
- **Thời điểm**: 17/12/2026
- **Trạng thái**: ĐÃ XONG phần chặn XK3 (17/12/2026)
- **Ưu tiên / hạn**: cao - là mục duy nhất còn chặn phiếu xoay khoá `20261202-XK3` của bộ quy ước
- **Đọc trước**: `20261211_HD-0201_*.md` (phiếu gốc, vẫn MỞ và chưa commit), `20261205_HD-0029.tsudisk_*.md`

## 1. Bối cảnh

Khoá `tsu-versions-2026` bị coi là đã lộ. Máy chủ đã ký bản kê bằng `tsu-versions-2026b` từ 11/12/2026 và đã gỡ khoá cũ khỏi JWKS; tsutmylink và
tsucwico đã gỡ khoá cũ khỏi mã. Đo 17/12/2026: tsudisk là repo duy nhất đã phát hành mà vẫn tin khoá cũ, ở cả `v26.12.1101` và `origin/main`. Ai giữ
bản sao khoá cũ và chen được vào đường mạng vẫn có thể giả bản kê với tsudisk. Dòng STATE "khi tsumind báo" đã lỗi thời: tsumind đã báo.

## 2. Phase đề xuất - "HD-0201 - Gỡ khoá bản kê cũ" (ghi vào `docs/PLAN.md` trước khi làm)

- [ ] `src/TsuDisk.Core/Integrity/VersionKeys.cs`: bỏ mục `tsu-versions-2026` và chú thích "Khoa cu"; chỉ giữ `tsu-versions-2026b`, `x` phải khớp JWKS
      production tải về.
- [ ] `tests/TsuDisk.Core.Tests/VersionGateTests.cs` (khoảng dòng 130-131): đổi test "ghim cả hai" thành chỉ ghim `2026b`; thêm ca kid cũ bị TỪ CHỐI
      và kid lạ bị từ chối. Cập nhật `Fixtures/versions/versions-jwks.json`.
- [ ] Đồng bộ bộ quy ước (repo đang ở `13.38.0`, rất cũ) ở PR RIÊNG, không trộn với PR gỡ khoá; đọc CHANGELOG các bản ở giữa.
- [ ] Rà độc lập opus (chạm khoá tin cậy, làn C), rồi gộp bằng `duyet-pr.py`.
- [ ] Phát hành bản kế theo quy trình của repo. Cổng cập nhật phải hoạt động thật (HD-0211: `--kiem-da-noi` trước, `--kiem-sau` sau phát hành).
- [ ] Thử thật trên Windows: bản `26.12.1101` nhận bản mới và cập nhật được; bản mới nhận bản kê production. Agent không làm được thì ghi 👤.
- [ ] Commit các phiếu chưa theo dõi bởi git (gồm `HD-0201` và phiếu này), đối chiếu từng phiếu còn MỞ.

Đây là gỡ khoá CÔNG KHAI khỏi danh sách tin cậy, không phải xoay khoá ký. KHÔNG đụng khoá riêng, khoá updater hay khoá ký gói.

## 3. Bằng chứng

- `git show v26.12.1101:src/TsuDisk.Core/Integrity/VersionKeys.cs` và cùng tệp ở `origin/main`: còn cả hai kid (dòng 24, 26).
- `https://tsumind.com/.well-known/tsudev/versions-jwks.json` chỉ còn `tsu-versions-2026b`; `versions.json.sig` mang kid `tsu-versions-2026b`.

## 4. Bài học rút ra

- Xoay khoá chỉ xong khi bản ĐÃ PHÁT HÀNH thôi tin khoá cũ; máy chủ chuyển ký mới là một nửa.

## 5. Tiêu chí xong

- Bản phát hành mới nhất chỉ ghim `tsu-versions-2026b`, test kid cũ bị từ chối đạt; `HD-0201` và `HD-0029.tsudisk` điền Kết quả và đóng.
- Báo lại bộ quy ước số phiên bản đã phát hành để đóng `XK3`.

## 6. Kết quả xử lý (phiên nhận điền)

- **Đã làm**: gỡ khoá cũ (PR #138), rà độc lập opus, phát hành `v26.12.1701` (PR #139; Release Latest, VirusTotal/winget/nang-latest xanh; bản kê production `tsudisk` github latest = 26.12.1701). **Số phiên bản đã phát hành để đóng XK3: 26.12.1701.**
  Còn lại (không chặn XK3): 👤 thử thật Windows (26.12.1101 nhận bản mới; bản mới nhận bản kê production); bước cổng `--kiem-da-noi` + `app-integrity.json` thuộc HD-0211 (chưa làm); đồng bộ bộ quy ước 13.38.0 ở PR riêng.
- **Ngày**: 17/12/2026
