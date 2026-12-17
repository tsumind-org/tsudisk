# PHIẾU TRAO ĐỔI LIÊN DỰ ÁN - Nâng quyền (`runas`) một tệp ở thư mục người dùng ghi được = leo thang quyền

- **Mã phiếu**: LO-0038
- **Từ**: `tsumind-org/tsumind-standards` (phiên điều phối, rà toàn hệ theo XD-0066 điểm 4) - **Đến**: `tsumind-org/tsudisk`
- **Thời điểm**: 15/12/2026
- **Trạng thái**: MỞ
- **Ưu tiên / hạn**: cao - lỗ hổng bảo mật (leo thang quyền cục bộ); sửa ở bản phát hành kế, trước mọi bản mới
- **Liên quan**: XD-0066, XD-0066-BS1 (tsucwico), bộ quy ước `v13.95.0`, `INSTALL_LOCATIONS.md` v1.4.0 mục 1A.5 + 1B, `SECURITY_BASELINE.md` 12.4

## 1. Lỗi

`src/TsuDisk.Gui/PlanExecutor.cs:64` tự mở lại CHÍNH tệp chạy (`Environment.ProcessPath`) bằng `Verb = "runas"`. TsuDisk phát hành bản di động/cài theo người dùng ⇒ tệp chạy nằm ở thư mục người dùng ghi được (Downloads, `%LOCALAPPDATA%`, `~\scoop\apps`). Mã độc quyền thường thay `TsuDisk.exe` (hoặc DLL cạnh nó) rồi chờ lần người dùng bấm thao tác cần quyền ⇒ UAC hỏi cho tệp của kẻ tấn công ⇒ **leo thang quyền**.

## 2. Việc của repo

- [ ] Chọn một hướng theo `INSTALL_LOCATIONS.md` mục 1A/1B (v1.4.0):
      (a) tách lõi thao tác đĩa cần quyền thành tệp chạy riêng cài theo máy (Program Files, ký), app ngoài giữ cài theo người dùng
          (1A điều kiện c - khuyến nghị: giữ được bản di động/Scoop cho phần không cần quyền);
      (b) cả sản phẩm cài theo máy (1A, dạng a2 `admin_required.elevation: "runas-theo-yeu-cau"`), bỏ bản di động có chức năng cần quyền;
      (c) chỉ gọi công cụ hệ thống ở System32 (`diskpart`, `powershell.exe` với script cố định không nạp tệp người dùng) bằng `runas`.
- [ ] Bản di động/Scoop hiện có: ngưng tự `runas` lại chính nó ở bản phát hành kế (thao tác cần quyền ⇒ hướng dẫn cài bản theo máy).
- [ ] Ghi ADR + THREAT_MODEL; test: đường dẫn tệp đích lời nâng quyền nằm trong Program Files/System32.
- [ ] Thêm mối đe doạ vào `docs/THREAT_MODEL.md`; nếu đã phát hành bản có lỗi: ghi chú phát hành nói rõ đã sửa (không nêu chi tiết khai thác).

## 3. Bằng chứng

Rà 15/12/2026: `grep -rIlE '"runas"|-Verb +RunAs|Verb *= *"runas"' ~/projects` (bỏ node_modules/target/.standards) rồi đọc từng chỗ gọi;
chỉ các chỗ nâng quyền tệp nằm ở thư mục người dùng ghi được mới thành phiếu này.

## 4. Bài học rút ra

- "Đòi quyền quản trị" có hai dạng (manifest và `runas`); cả hai cùng lỗ hổng khi tệp được nâng quyền nằm ở chỗ người dùng thường ghi được.
  Kiểm chữ ký rồi mới chạy là CHƯA đủ nếu tệp nằm ở chỗ ghi được: phải chạy đúng cái đã kiểm (handle chặn ghi, thư mục chỉ quản trị ghi).

## 5. Kết quả (phiên nhận điền)

- **Đã làm**:
- **Ngày**:
- **Ghi chú cho phiên gửi**:
