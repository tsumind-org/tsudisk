# PHIẾU LO-0069 - Tệp nhật ký bị chương trình khác giữ làm dừng cả lần chạy

- **Mã phiếu**: LO-0069
- **Từ**: tsumind-standards - **Đến**: tsudisk
- **Thời điểm**: 23/12/2026
- **Trạng thái**: ĐÃ XỬ LÝ 24/12/2026 (#145, #147); chưa phát hành, việc phát hành theo dõi ở `logs/STATE.md`
- **Ưu tiên / hạn**: cao - sản phẩm chạm phân vùng
- **AKB**: không

## 1. Triệu chứng

E2E giao diện ca G10 (mở rộng ổ) trượt `Het 240s cho: nhat ky mo rong ket thuc` ở ba lượt CI 50047717120, 50713301486, 51347066173. Các PR đó không đổi
mã mở rộng ổ. Ảnh màn hình lượt cuối: `UnauthorizedAccessException: Access to the path is denied`, mọi bước còn "Chờ"; `journal.json` kẹt ở trạng thái
chưa xong và còn sót `journal.json.tmp`.

## 2. Nguyên nhân

`FileJournalStore.Save` đổi tên tệp tạm đè lên `journal.json` đúng một lần. Trên Windows, lệnh này bị từ chối khi tiến trình khác đang mở tệp đích. Trong
E2E nhiều khả năng là vòng đọc nhật ký của bài thử (suy luận, chưa đo tiến trình giữ tệp); trên máy người dùng có thể là diệt virus hay trình lập chỉ mục. Hai lượt CI đầu chỉ khớp thông báo, chưa xem ảnh.

## 3. Ảnh hưởng

- Lượt 51347066173: lỗi xảy ra trước bước đổi phân vùng, ổ không đổi.
- Theo mã, `PlanRunner` cũng ghi nhật ký giữa các bước, nên lỗi có thể rơi vào sau bước đã đổi ổ: bước bị coi là hỏng, hoặc lần chạy dừng mà chưa chạy bước bù.

## 4. Việc cụ thể

- [x] `AtomicReplace`: thử lại tối đa 20 lượt, khoảng 6 giây, rồi mới ném lỗi; có test đơn vị.
- [x] **Ưu tiên cao, xong trước bản phát hành kế**: `PlanRunner` khi ghi nhật ký vẫn hỏng sau khi hết lượt. Lệnh ghi "Xong" nằm cùng `try` với lệnh đổi ổ, nên có
  thể hoàn tác một bước đã thành công. Lệnh ghi "Đang chạy" nằm ngoài `try`, hỏng thì thoát mà không chạy bước bù. Kèm test tiêm lỗi (ADR-0002).
- [x] Test trên Windows: mở `journal.json` không cho xoá 1-2 giây rồi gọi `FileJournalStore.Save` (test hiện tại không bắt được nếu ai đổi lại `File.Move`).
- [x] Phiên tsudisk quyết thời điểm phát hành bản vá: chuyển sang hàng đợi `logs/STATE.md`.

## 5. Kết quả (phiên nhận điền)

- **Đã làm**: `PlanRunner` tách lệnh ghi nhật ký khỏi `try` của bước. Phải ghi được "Đang chạy" thì bước đổi ổ mới chạy; các lần ghi sau không ném lỗi nên hoàn tác luôn chạy đủ.
  `JournalFailureTests` có 12 ca, 11 ca đỏ với mã cũ. Ca giữ tệp chỉ có nghĩa trên Windows nên job Windows chạy riêng lớp này.
  Bản rà độc lập tìm thêm hai lỗi có sẵn, sửa cùng PR: (1) lệnh đổi ổ xong rồi mới báo lỗi thì không có bước bù mà vẫn báo "đã hoàn tác"; nay bước bù đăng ký trước lệnh
  và tự xem ổ thật (`LateFailureTests`). (2) Nhật ký chưa được đẩy hẳn xuống ổ, mất điện đúng lúc có thể mất dấu "Đang chạy"; nay ghi bằng `Flush(true)` và
  `MoveFileEx` có `WRITE_THROUGH` (chưa thử mất điện thật).
- **Ngày**: 24/12/2026
- **Ghi chú cho phiên gửi**: còn việc quyết thời điểm phát hành. Để sau: `RecoveryAdvisor` chưa có hướng dẫn riêng khi nới Recovery hỏng (vẫn khuyên chạy `mo-rong C:`).
