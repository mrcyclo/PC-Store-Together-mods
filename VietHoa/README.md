# Việt hóa PC Store Simulator Together

Mod BepInEx thêm **Tiếng Việt** vào danh sách ngôn ngữ của game và dịch 4.937 dòng chữ
trong bảng ngôn ngữ gốc (tiếng Anh) của game.

## Yêu cầu

- PC Store Simulator Together (bản Steam)
- BepInEx 5 đã cài trong thư mục game (đã có sẵn `BepInEx\core` và `winhttp.dll`)

## Cài đặt

1. Chép `PCStoreVietHoa.dll` và `vi.tsv` (bản đã build) vào:

   ```
   <thư mục game>\BepInEx\plugins\PCStoreVietHoa\
   ```

   Trong thư mục phải có:

   ```
   PCStoreVietHoa.dll
   vi.tsv
   ```

2. Mở game, vào **Settings → Language**, chọn **Tiếng Việt**.

Nếu Windows đang để ngôn ngữ Tiếng Việt, game sẽ tự chọn Tiếng Việt ở lần chạy đầu.
Lựa chọn được lưu vào `PlayerPrefs` với khóa `PcStore.Locale`.

## Gỡ mod

- Xóa thư mục `BepInEx\plugins\PCStoreVietHoa`.
- Khi không còn mod, game tự quay về ngôn ngữ theo Windows (hoặc English). Muốn xóa hẳn
  lựa chọn cũ thì xóa giá trị `PcStore.Locale` trong registry
  `HKCU\Software\Sykes Games, Nightmare Studios\PC Store Simulator Together`.

## Chỉnh sửa bản dịch

- `vi.tsv` là bảng dịch dạng `key<TAB>value`, mã hóa UTF-8.
- Trong giá trị, `\n` là xuống dòng, `\t` là tab, `\\` là dấu gạch chéo ngược.
- Mod ưu tiên đọc `vi.tsv` nằm cạnh `PCStoreVietHoa.dll`. Nếu không có, mod dùng bản
  dịch nhúng sẵn trong DLL.
- Sửa xong chỉ cần khởi động lại game, không cần build lại.
- Giữ nguyên các placeholder `{0}`, `{1}`... như bản tiếng Anh. Dòng nào dùng placeholder
  không có trong bản gốc (hoặc ngoặc nhọn lệch) sẽ bị mod bỏ qua, game hiện tiếng Anh cho
  dòng đó và ghi cảnh báo vào `BepInEx\LogOutput.log`.
- Giữ cả khoảng trắng/xuống dòng ở đầu và cuối câu: nhiều chuỗi được game ghép nối với nhau.

## Build từ mã nguồn

```powershell
.\build.ps1
```

Script sẽ build rồi chép `PCStoreVietHoa.dll` và `vi.tsv` vào
`BepInEx\plugins\PCStoreVietHoa\` của thư mục game (mặc định là thư mục cha hai cấp).

## Ghi chú

- Bản dịch được dịch máy từ tiếng Anh của game, sau đó hiệu đính các thuật ngữ
  phần cứng và giao diện chính (CPU, RAM, VGA, thu ngân, thu cũ, cột mốc...).
  Bản 1.1.0 hiệu đính thêm khoảng 2.000 dòng: sửa lỗi dịch sai nghĩa (bench, drive,
  side panel, Free build...), thống nhất thuật ngữ, giữ đúng khoảng trắng/xuống dòng
  của các chuỗi ghép nối. Một số câu thoại dài vẫn có thể còn cứng.
- Tên sản phẩm/thương hiệu hư cấu trong game (Sans, IronLine, Vyper, FrostCore,
  PulseX, Kryon, Tradeyard...) được giữ nguyên.
- Phần màn hình DreamOS (ứng dụng mẫu bên trong máy tính đồ chơi, nếu có) dùng hệ
  thống ngôn ngữ riêng của DreamOS và không nằm trong bảng dịch này.
- Mod chỉ thay đổi bảng chữ hiển thị, không sửa file game gốc.
