# PHIẾU LỖI KIỂM ĐỊNH - tsudisk 26.12.3101: màn đầu dồn mọi thao tác vào một trang cuộn dài, không có trạng thái chung

- **Mã phiếu**: LO-0155
- **Từ**: tsumind-org/tsumind-kiem-dinh - **Đến**: tsumind-org/tsudisk
- **Thời điểm**: 13:12 02/01/2027
- **Trạng thái**: ĐANG LÀM
- **Mức**: nhẹ
- **Tiêu chí**: U2, U3, U4
- **AKB**: không

## 1. Người dùng gặp gì

Giao diện TsuDisk sạch, toàn tiếng Việt, bản đồ đĩa rõ. Còn các điểm sau:

1. Bản đồ, mở rộng ổ, đổi chữ cái, tạo phân vùng nằm chung một trang cuộn. Thao tác sửa đĩa đứng ngang hàng với xem thông tin.
2. Không có câu nào nói đĩa đang ổn hay không.
3. Bảng 3 dòng vẫn hiện bộ phân trang ("10 / trang", "< 1 >"). Nhãn hai phân vùng nhỏ bị cắt ("16…", "9…").
4. Chỉ có bản chạy ngay, chưa có bộ cài, nên không có lối tắt và mục gỡ. Nếu đó là chủ ý thì bỏ qua mục này.

## 2. Tái hiện

- Tệp thử: `tsudisk-gui_26.12.3101_windows-x64-portable.exe` - SHA-256 `9CF76E3D5812CB6A1A59A69BC69B590B500AE61AFEC4D647A2402E13E1F53114` (khớp `SHA256SUMS.txt`)
- Máy: Windows Server 2025 sạch trên GitHub Actions, 1920x1080, tỉ lệ 100%, tiếng Anh
- Các bước: mở tệp, bấm nút mặc định ở từng màn, chụp màn đầu sau khi phần mềm mở 20 giây

## 3. Bằng chứng

- Ảnh từng bước và `bao-cao.json`: repo `tsumind-org/tsumind-kiem-dinh`, workflow "Giao diện Windows", lượt 53256987566, artifact `giao-dien-tsudisk`.

## 4. Gợi ý hướng sửa

Chủ dự án yêu cầu ngày 02/01/2027: bộ cài và phần mềm sau khi cài phải gọn, sạch, tối giản, ưu tiên bố cục kiểu phần mềm diệt virus
Kaspersky, không mang dáng mẫu do AI sinh. Chỉ học nguyên tắc bố cục, không chép logo, màu nhận diện, hình hay câu chữ của hãng khác.

- Cột trái: "Tổng quan", "Phân vùng", "Kế hoạch thay đổi", "Nhật ký", cuối cột "Cài đặt", "Giới thiệu".
- "Tổng quan": một câu trạng thái ("Ổ C: còn 25,68 GB trống, không phát hiện lỗi"), bản đồ đĩa, một nút chính.
- Chọn một phân vùng rồi mới hiện thao tác dùng được cho phân vùng đó.
- Ẩn phân trang khi chỉ có một trang; phân vùng hẹp thì bỏ nhãn, để chú thích khi rê chuột.

Gợi ý, không bắt buộc. Chuẩn nút và nền hiện hành (`DESIGN_SYSTEM.md` 5.1) chưa đổi; kiểm định đã gửi đề xuất cho `tsumind-standards`,
nên phần đổi kiểu dáng chờ chuẩn mới, phần lỗi chức năng và câu chữ làm được ngay.

## 5. Tiêu chí xong

- [ ] Màn đầu có câu trạng thái và một nút chính, không cần cuộn ở 1184x870.
- [ ] Không hiện phân trang khi chỉ có một trang.
- [ ] Kiểm định chụp lại trên bản đã phát hành và xác nhận.

## 6. Bài học rút ra

- Thử bộ cài từ tệp người dùng tải về, tới khi thấy cửa sổ phần mềm, không dừng ở "cài xong".

## 7. Kết quả (phiên nhận điền)

- **Đã làm**: dell gộp PR #182: cột trái ít mục, màn đầu Tổng quan, kiểu phẳng. 600/600 test đạt (theo phiếu kênh #95 của dell). Chưa nhìn trên Windows thật.
- **Ngày**: 02/01/2027
- **Kiểm định đo lại**: chưa, chờ chụp lại trên bản phát hành kế.
