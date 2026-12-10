# PC Store Simulator Together - Mods

Mã nguồn các mod BepInEx 5 cho PC Store Simulator Together.

## Danh sách mod

| Thư mục | Mô tả |
| --- | --- |
| [VietHoa](VietHoa/README.md) | Thêm Tiếng Việt vào danh sách ngôn ngữ của game |

## Cấu trúc

Repo này nằm trong thư mục game, ví dụ:

```
<thư mục game>\
  BepInEx\
  PC Store Simulator Together_Data\
  mods_src\          <- repo này
    VietHoa\
    <mod khác>\
```

Mỗi mod là một thư mục riêng, có `.csproj` tham chiếu DLL của game và BepInEx qua đường dẫn
tương đối `..\..\`. Vì vậy cần clone repo vào đúng vị trí `<thư mục game>\mods_src` để build.

## Yêu cầu build

- .NET SDK (đã thử với .NET 10)
- BepInEx 5 đã cài trong thư mục game

Xem README của từng mod để biết cách build và cài đặt.
