# Mô hình đe doạ - TsuDisk

- **Phạm vi**: cổng phiên bản (đường mạng duy nhất của app), lối ra trình duyệt, dấu vết còn lại của bản có tài khoản. An toàn khi ghi đĩa
  nằm ở ADR-0015 và `docs/ARCHITECTURE.md`.
- **Cập nhật**: 24/12/2026. Bản trước mô tả đăng nhập TsuMIND, khoá DPoP và mã kích hoạt Pro; cả ba đã gỡ (ADR-0014, phiếu HD-0097), nội dung
  cũ xem trong lịch sử git.
- **Mã**: `src/TsuDisk.Core/Integrity/` (logic, test trên Linux), `src/TsuDisk.Windows/NetworkAndLegacy.cs` (nối mạng, dọn dấu vết cũ).

## 1. Tài sản và ranh giới tin cậy

| Tài sản | Ở đâu | Giá trị với kẻ tấn công |
| --- | --- | --- |
| Bố cục đĩa, nhật ký, bản sao lưu GPT | `%ProgramData%\TsuDisk\nhat-ky` | Không rời khỏi máy qua bất kỳ đường nào của app |
| Khoá công khai ghim của bản kê | Trong exe (`VersionKeys`) | Thay được khoá này là giả được bản kê |
| Bản kê phiên bản đệm | `%LOCALAPPDATA%\tsumind\tsudisk\versions` | Thấp: có chữ ký, kiểm lại mỗi lần đọc |

Ranh giới: (A) tiến trình `tsudisk.exe` (có thể chạy quyền quản trị) với người dùng và tiến trình khác cùng máy; (B) máy với `tsumind.com` qua TLS;
(C) app với trình duyệt.

## 2. Đe doạ và biện pháp

| # | Đe doạ (STRIDE) | Biện pháp | Kiểm chứng |
| --- | --- | --- | --- |
| V1 | **Giả mạo bản kê phiên bản** (S/T) để dẫn người dùng tới bản giả | Chữ ký Ed25519 trên byte tải về, khoá ghim trong mã, kiểm chữ ký trước khi phân tích JSON | `VersionGateTests` |
| V2 | **Phát lại bản kê cũ** (T) để giấu bản vá | `expires_at - issued_at` không quá 7 ngày, `issued_at` không cũ hơn bản đã đệm | `VersionGateTests` |
| V3 | **Khoá người dùng vì lỗi mạng hay dữ liệu hỏng** (D) | Không có bản kê hợp lệ thì app chạy bình thường; lệnh `xuat-du-lieu` luôn chạy được khi bị khoá | `CommandGateTests`, `GuiGateTests` |
| V4 | **Theo dõi người dùng qua đường kiểm phiên bản** (I) | Chỉ gửi `User-Agent` cố định và `X-Tsu-App` (sản phẩm, phiên bản, kênh); không cookie, không mã cài đặt | `VersionGateTests`, `check-network-egress.sh` |
| L1 | **URL ngoài danh sách trắng** (S): app bị lợi dụng để mở trang giả, kể cả qua URL trong bản kê | `LinkPolicy` ghim trong mã: chỉ `https` tới `tsumind.com` và `*.tsumind.com`; URL lạ trong bản kê được thay bằng trang tải trên `disk.tsumind.com` | `LinkPolicyTests` |
| L2 | **Bấm nhầm ra khỏi app** | Modal xác nhận nêu địa chỉ đầy đủ, focus mặc định ở Huỷ, Esc là Huỷ | `LinkPolicyTests`, E2E ca G12 |
| C1 | **Bí mật cũ còn sót** (I): refresh token, khoá thiết bị của bản 26.11.2202 - 26.11.2702, mã kích hoạt cũ | Lần chạy đầu xoá đúng các tệp và khoá CNG đã biết; không đi theo liên kết, không xoá tệp lạ | `LegacyAccountCleanupTests` |

## 3. Rủi ro còn lại (chấp nhận, ghi rõ)

1. Mã độc chạy cùng tài khoản Windows có thể sửa bản kê đệm hay chặn mạng để giấu thông báo cập nhật. Đây là giới hạn chung của app máy tính;
   chữ ký vẫn ngăn việc dựng bản kê giả.
2. **Cảnh báo OpenSSF Scorecard về quy trình** (xem lại khi đổi quy ước):
   - *Code-Review*, *Branch-Protection*: không phải rủi ro chấp nhận (ADR-0011 bộ quy ước v13.0.0, chủ dự án chốt 03/12/2026). Agent của repo
     không tự sửa ruleset, không tự đóng cảnh báo (phiếu `20261203-RQ1-tsudisk` mục 8).
   - *Fuzzing*: bộ đọc dữ liệu không tin cậy (GPT/MBR thô) có fuzz test ngẫu nhiên `tests/TsuDisk.Core.Tests/GptFuzzTests.cs` chạy trong CI;
     Scorecard chỉ nhận OSS-Fuzz/ClusterFuzzLite (chưa hỗ trợ .NET gọn). Chuyển sang ClusterFuzzLite + SharpFuzz khi bộ quy ước có mẫu.
   - *Maintained*: repo tạo 16/11/2026 (dưới 90 ngày), tự hết sau 14/02/2027.

## 4. Phiếu rà soát bảo mật (trước khi phát hành)

- [ ] Kết nối mạng trong mã khớp `network-egress.json` và `PRIVACY.md`
- [ ] Không test nào gọi `tsumind.com`
- [ ] Mọi lối ra trình duyệt đi qua `LinkPolicy` (test cấm chuỗi `github.com/` trong `src/`)
- [ ] Gói NuGet mới (nếu có) đã rà giấy phép và nguồn
