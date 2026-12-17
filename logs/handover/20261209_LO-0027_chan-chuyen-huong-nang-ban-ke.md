# PHIẾU LO-0027 - Chặn chuyển hướng HTTP + sửa chú thích 409 khi nâng bản kê phiên bản

- **Mã phiếu**: LO-0027
- **Trạng thái**: MỞ
- **Từ**: tsumind-standards (phiên điều phối) - **Đến**: tsudisk
- **Thời điểm**: 09/12/2026
- **Ưu tiên / hạn**: vừa (bảo mật: header xác thực có thể bị gửi sang máy chủ khác)
- **Nguồn**: phiếu KN-0046 (tsutmylink, rà opus); chuẩn mới `APP_INTEGRITY.md` v2.5.0 mục 2.1.2 (bộ quy ước `13.69.0`)

## 1. Lỗi

1. `packaging/tools/raise-latest.mjs`: `fetch` mặc định theo chuyển hướng ⇒ header xác thực tự đặt bị chép sang `Location` nếu máy chủ
   (hoặc cấu hình sai giữa đường) trả 3xx.
2. Chú thích `raise-latest.mjs` dòng 11 và `.github/workflows/kenh-phat-hanh.yml` dòng 7 sai: máy chủ CHỈ trả 409 `version_not_newer`
   khi bản gửi NHỎ HƠN bản hiện có; gửi lại ĐÚNG bản ⇒ 200, ghi thêm `TrustAuditLog` + ký lại bản kê (tsumind
   `services/content-service/src/index.ts` hàm `nangPhienBan`: `compareCore(latest, prev.latest) < 0`). Lịch 6 giờ ⇒ ~4 dòng kiểm toán thừa/ngày.

## 2. Đề nghị sửa

- `fetch(..., { redirect: 'error' })` (hoặc `'manual'` + 3xx ⇒ thoát lỗi, job đỏ).
- Đọc `versions.json` công khai trước; `latest` kênh (và nền tảng) >= bản định nâng ⇒ in `bỏ qua` và thoát 0; đọc lỗi ⇒ vẫn gọi API.
- Sửa hai chú thích theo mục 1 điểm 2.
- Mẫu tham chiếu: tsutmylink PR #58 `packaging/tools/nang_ban_ke.py`.

## 3. Tiêu chí xong

- Kiểm thử: máy chủ giả trả 302 ⇒ script lỗi, không gửi tới `Location`; bản kê đã ở bản đó ⇒ không gọi POST.

## 4. Kết quả (phiên tsudisk điền)

- **Đã làm**:
- **Ngày**:

## 5. Bài học rút ra

- Header xác thực tự đặt không được thư viện HTTP coi là nhạy cảm khi chuyển hướng - phải tự tắt chuyển hướng.
- "Idempotent" ở máy chủ không có nghĩa "không tác dụng phụ": đọc mã máy chủ trước khi viết chú thích "chạy lại an toàn".
