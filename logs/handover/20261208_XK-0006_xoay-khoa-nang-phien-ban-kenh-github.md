# PHIẾU XK-0006 - Đã xoay khoá nâng phiên bản (`TSU_VERSIONS_TOKEN`) của kênh github

- **Mã phiếu**: XK-0006
- **Trạng thái**: ĐÓNG (thông báo - repo tsudisk không phải làm gì)
- **Gửi từ**: phiên `tsudev` (phiếu gốc `tsumind-org/tsumind` `logs/handover/20261204_XK-0001_xoay-cloudflare-render.md`)
- **Ngày**: 08/12/2026, chủ dự án uỷ quyền xoay khoá cho mọi dự án

## 1. Đã làm

- Giá trị nguồn `VERSIONS_RAISE_TOKEN` (từng nằm trên máy từ 26/11, trước mốc coi như đã lộ 29/11) được sinh mới và đặt ở backend Render.
- Secret Environment `versions` → `TSU_VERSIONS_TOKEN` của repo này được đặt lại cùng giá trị (04:29Z 08/12/2026). Không đổi mã, không
  đổi workflow.
- Kiểm chứng trên production: khoá mới gọi `POST /api/versions/raise/tsudisk/github` với phiên bản thấp ⇒ 409 `version_not_newer` (khoá được
  chấp nhận, không nâng gì; `latest` vẫn `26.11.2702`); khoá sai ⇒ 401.

## 2. Ảnh hưởng

- Lượt chạy `Kenh phat hanh`/release kế tiếp dùng secret mới tự động. Nếu thấy Issue "Chưa nâng latest" với lỗi 401 thì báo phiên `tsudev`.

## 3. Bài học rút ra

- `gh secret set` đọc stdin, nhưng hook Zero Secret Exposure chặn `printenv`; đường sạch là `gh secret set -f <tệp dotenv tạm 600>` rồi
  `shred -u` tệp - giá trị không đi qua stdout.
- Kiểm khoá nâng phiên bản mà không nâng gì: gửi phiên bản thấp hơn `latest` ⇒ 409 `version_not_newer` chứng minh khoá đúng.
