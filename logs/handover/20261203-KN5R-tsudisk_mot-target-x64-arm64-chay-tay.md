# PHIẾU TRAO ĐỔI LIÊN DỰ ÁN - KN5R: một target Windows x64, ARM64 chỉ chạy tay, vòng Debug x64 (repo `tsudisk`)

- **Mã phiếu**: 20261203-KN5R-tsudisk (`HD` - quy tắc dùng chung mọi repo có bản Windows)
- **Từ**: `tsumind-org/tsumind-standards` (phiên điều phối, Phase KN5) - **Đến**: repo `tsudisk`
- **Thời điểm**: 03/12/2026
- **Trạng thái**: HOÀN THÀNH - 25/12/2026
- **Ưu tiên / hạn**: cao - chủ dự án yêu cầu MUST; sync bộ quy ước `13.10.0` và xử lý trong 7 ngày (10/12/2026)
- **Chuẩn**: bộ quy ước `v13.10.0` - ADR-0009 mục 2.2.1, `TESTING_QUALITY.md` v2.1.0 mục 9-11, `PRODUCT_POLICY.md` v5.4.0 mục 2.2,
  cổng `check-standards.sh` 5j (`scripts/check-kien-truc-phu.py`); nguồn: phiếu `20261203-KN5` (tsufiles)

## 1. Bối cảnh

Chủ dự án chốt 03/12/2026: ưu tiên thời gian xây dựng, không hạ độ chính xác. Job ARM64 chạy mỗi lần gộp mà không ra gói là thuần chi phí
(tsufiles đo 33,9 phút/lần); Windows 11 ARM chạy bản x64 qua Prism.

## 2. Việc cần làm (chỉ repo này)

- [x] 1. Target phát hành Windows: chỉ `x64`. Cần ARM64 ⇒ chỉ khi ngoại lệ (a) driver, (b) thành phần nạp vào tiến trình ARM64 gốc,
      (c) tải nặng có số đo - lập ADR repo + chủ dự án duyệt + dòng `Ngoại lệ ARM64: (a|b|c) ... docs/adr/NNNN-....md` trong
      `docs/ARCHITECTURE.md`. Bỏ ARM64 đã phát hành ⇒ bản kê trỏ bản cài ARM64 sang gói x64.
- [x] 2. Job ARM64 trong CI chỉ chạy tay: `workflow_dispatch` + `inputs.arm64` (mặc định `false`) + `if: ${{ inputs.arm64 }}`.
- [x] 3. Workflow của nền tảng đã dừng (macOS/iOS/Linux trừ Lotus Share): xoá tệp, ghi lệnh `git show <commit>:<đường dẫn>` vào ADR repo.
- [x] 4. Thêm `docs/vi/PHAT-TRIEN.md` theo mẫu `.standards/docs/templates/PHAT-TRIEN.md` (vòng Debug x64 theo stack).
- [x] 5. Sản phẩm có chuyển đổi/xuất định dạng: bộ so sánh trước/sau trên tệp mẫu thật (`TESTING_QUALITY.md` mục 10); không có ⇒ ghi "không áp dụng".
- [x] 6. Sync bộ quy ước `13.10.0`, `check-standards.sh` mục 5j đạt.

## 3. Kết quả chạy thử cổng 5j trên bản sao máy (03/12/2026, chỉ đọc)

  - Đạt (không job Windows ARM64 tự chạy).

## 4. Bài học rút ra

- Đo trước khi giữ một target: job chạy mỗi lần gộp mà không ra gói là thuần chi phí.
- `if:` của job chạy tay phải SAI lúc push: `inputs.arch != 'x64'` đúng cả khi push (vì `inputs` rỗng) - dùng `inputs.arm64` dạng dương
  hoặc `github.event_name == 'workflow_dispatch' && ...`.

## 6. Tiêu chí xong

- Mục 2 xong (hoặc ghi lý do không áp dụng), cổng 5j đạt; ghi một dòng `logs/STATE.md`; điền mục 7.

## 7. Kết quả (phiên nhận điền)

- **Đã làm**: thêm `docs/vi/PHAT-TRIEN.md` (mục 5 không áp dụng); chỉ phát hành x64, không có job ARM64 hay workflow của nền tảng đã dừng; cổng 5j đạt.
- **Ngày**: 25/12/2026
- **Ghi chú cho phiên gửi**:
