# Sổ antivirus / báo nhầm - TsuDisk

> Chuẩn: `.standards/docs/DISTRIBUTION_TRUST.md` mục 3, 3.1. Mỗi bản phát hành được quét trên VirusTotal trong
> workflow `release.yml` (job dùng chung `tsumind-org/.github`); có engine gắn cờ thì Release giữ ở nháp và mở hồ sơ
> báo nhầm trong ≤ 48 giờ.

## Nhật ký

| Ngày | Tệp | SHA-256 | Kết quả VirusTotal | Engine gắn cờ | Hồ sơ nộp | Ngày gỡ |
| --- | --- | --- | --- | --- | --- | --- |
| 11/12/2026 | `tsudisk_26.12.1101_windows-x64-portable.exe` | `f65ec9e4d46f6a7dcfb4a16d54acc567f1c7537919358ffde423f7755640bed9` | 1/73 ([báo cáo](https://www.virustotal.com/gui/file/f65ec9e4d46f6a7dcfb4a16d54acc567f1c7537919358ffde423f7755640bed9)) | Tamiza `ML:Win64/Generic.T5` (dò máy học, chung chung) | không có cổng nộp của Tamiza; quét lại 11/12 vẫn 1/69; chủ dự án CHẤP NHẬN cờ 11/12/2026, Release xuất bản | - |
| 11/12/2026 | `tsudisk-gui_26.12.1101_windows-x64-portable.exe` | `dd77a20fdc75ece62f13ade709820a84653e49ad07d404a32c0f65c3d102db46` | 1/73 ([báo cáo](https://www.virustotal.com/gui/file/dd77a20fdc75ece62f13ade709820a84653e49ad07d404a32c0f65c3d102db46)) | Tamiza `ML:Win64/Generic.T5` | không có cổng nộp của Tamiza; quét lại 11/12 vẫn 1/69; chủ dự án CHẤP NHẬN cờ 11/12/2026, Release xuất bản | - |
| 22/11/2026 | `tsudisk_26.11.2202_windows-x64-portable.exe` | `efed98ad9e6da43bb8415df8edc0d1abe42b1328affd1ffdc6dda38710891ac7` | 0/74 - sạch ([báo cáo](https://www.virustotal.com/gui/file/efed98ad9e6da43bb8415df8edc0d1abe42b1328affd1ffdc6dda38710891ac7)) | - | - | - |
| 22/11/2026 | `tsudisk_26.11.2201_windows-x64-portable.exe` | `5ac68c948e69a9249ad8f38a356e3b21dc26d7d233a38c8a8899b81e545cd494` | 0/74 - sạch ([báo cáo](https://www.virustotal.com/gui/file/5ac68c948e69a9249ad8f38a356e3b21dc26d7d233a38c8a8899b81e545cd494)); phiếu AV1 xác nhận | - | - | - |

## Hồ sơ báo nhầm soạn sẵn (dùng khi có cờ)

- Sản phẩm: TsuDisk - quản lý phân vùng ổ cứng Windows an toàn (CLI, mã nguồn mở Apache 2.0).
- Nguồn gốc: https://github.com/tsumind-org/tsudisk/releases - build bằng GitHub Actions từ mã công khai; kiểm bằng
  `gh attestation verify <tệp> --repo tsumind-org/tsudisk` (bản ký trước 30/11/2026, tới v26.11.2702: `--repo tsudev-org/tsudisk`, TMNC-EXCEPTION); `SHA256SUMS.txt` ký Sigstore; SBOM SPDX đính kèm Release.
- Không nén/làm rối: .NET single-file tự chứa (không UPX/packer). Chưa có chữ ký Authenticode (chờ SignPath Foundation).
- Hành vi: chạy hoàn toàn cục bộ; đọc bố cục đĩa qua Windows Storage Management API, gọi công cụ hệ thống (`reagentc`,
  `bcdedit`, `diskpart`, `mbr2gpt`); thao tác ghi đĩa chỉ khi người dùng xác nhận. Mạng: chỉ gọi `tsumind.com` khi người
  dùng tự đăng nhập tài khoản TsuMIND (`tsudisk dang-nhap`).
- Quyền riêng tư: https://disk.tsumind.com/quyen-rieng-tu/ - Bảo mật: `SECURITY.md`.
