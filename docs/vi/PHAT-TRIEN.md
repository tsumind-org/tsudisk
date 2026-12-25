# Hướng dẫn phát triển - Tsu Disk

> Theo mẫu bộ quy ước `.standards/docs/templates/PHAT-TRIEN.md` (`TESTING_QUALITY.md` mục 9, ADR-0009 mục 2.2.1, phiếu KN5R).

## 1. Target phát hành

- Windows **`x64`** (một target). Máy Windows 11 ARM chạy bản x64 qua lớp giả lập Prism.
- Ngoại lệ ARM64: **không có**.

## 2. Vòng lặp nhanh

| Phần | Lệnh |
| --- | --- |
| .NET | `dotnet build TsuDisk.slnx -c Debug` (lõi và test chạy được trên Linux; bản SDK theo `global.json`) |
| Thử thật trên Windows | `dotnet publish src/TsuDisk.Cli -c Release -r win-x64 -o publish` rồi `./tests/e2e/run-e2e.ps1 -Exe ./publish/tsudisk.exe` với quyền quản trị; test tự tạo ổ ảo VHDX |

Test: `dotnet test tests/TsuDisk.Core.Tests -c Release`. Cổng quy ước: `./scripts/check-standards.sh`.

## 3. Chạy tay kiến trúc phụ

Không có job ARM64. Không có workflow của nền tảng đã dừng.

## 4. Độ chính xác

Không áp dụng: sản phẩm không chuyển đổi định dạng tài liệu của người dùng.
