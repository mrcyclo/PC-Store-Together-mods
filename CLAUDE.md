# PC Store Simulator Together - Mods

Repo chứa mã nguồn các mod BepInEx 5 cho game PC Store Simulator Together (Unity 6, Mono).
Mỗi mod là một thư mục con riêng (hiện có `VietHoa/`), có `.csproj`, `build.ps1` và `README.md` riêng.

## Môi trường
- Repo phải nằm tại `<thư mục game>\mods_src`: `.csproj` tham chiếu DLL qua `..\..\BepInEx\core\` và
  `..\..\PC Store Simulator Together_Data\Managed\`.
- Target `netstandard2.1`, build bằng .NET SDK. Mỗi mod có `build.ps1`: build Release rồi chép DLL
  và file dữ liệu vào `BepInEx\plugins\<TênMod>\`.
- Log khi chạy game: `..\BepInEx\LogOutput.log`.
- Tra code game bằng `ilspycmd` trên `Assembly-CSharp.dll`, xuất ra thư mục tạm (không đưa vào repo).
  Asset nằm gộp trong `data.unity3d`, đọc được bằng UnityPy.
- Không sửa file gốc của game; mọi thay đổi đi qua Harmony patch hoặc dữ liệu của mod.

## Mod VietHoa
- `vi.tsv`: `key<TAB>value`, UTF-8 không BOM, LF, Unicode NFC. Escape `\n`, `\t`, `\\`.
- Bộ key phải khớp đúng bảng `Locale_en` của game. Mỗi giá trị giữ nguyên so với tiếng Anh:
  placeholder `{0}`, thẻ `<...>`, số `\n`, khoảng trắng đầu/cuối (nhiều chuỗi `copy.*` được ghép nối),
  cụm 2+ dấu cách làm phân cách, gợi ý phím có `{n}` như `[{0}]`.
- Thuật ngữ cố định: bench/workbench = bàn làm việc, checkout = quầy thu ngân, trade-in = thu cũ,
  Free build = Chế độ tự do, Tech Support = quầy Hỗ trợ Kỹ thuật, Workshop USB = USB xưởng,
  Load test = Kiểm tra tải, Tune = Tinh chỉnh. Giữ nguyên tên thương hiệu, tên sản phẩm, tên app
  Tradeyard và Virus Remover.
- Đổi hành vi hoặc dữ liệu đáng kể thì tăng `Version` ở cả `Plugin.cs` và `.csproj`.

## Quy trình làm việc
Dùng skill superpowers phù hợp, với các điều chỉnh sau (ưu tiên hơn skill):
- **Spec:** viết file thiết kế nhưng không chờ duyệt. Chỉ hỏi khi lệch điều đã thống nhất hoặc có
  đánh đổi không tự quyết được, và chỉ nêu đúng các điểm đó.
- **Plan:** viết file plan; trong chat chỉ tóm tắt (mục tiêu, bước chính, file sẽ sửa, rủi ro) và chờ duyệt.
  Duyệt xong thì tự chọn cách thực thi, không hỏi lại.
- **Việc nhỏ** (vài dòng, cấu hình, lỗi rõ nguyên nhân): làm luôn, bỏ qua spec và plan.
- **Test:** chỉ viết cho logic thuần (ví dụ parse/kiểm tra `vi.tsv`). Không ép test code cần chạy trong game.
- **Bug:** luôn tìm nguyên nhân gốc trước khi sửa.

## Git
- Nhánh mặc định là `develop`. Làm trên nhánh hiện tại, không tạo nhánh mới nếu tôi không yêu cầu.
- **Không push khi tôi chưa cho phép.** Không force push, không rebase lịch sử đã có.
- Được tự commit. Mỗi commit một thay đổi logic, nên dưới khoảng 150 dòng (trừ dữ liệu như `vi.tsv`).
  Tách riêng refactor/format, logic, test, cấu hình. Xong việc thì liệt kê các commit đã tạo.
- Commit message tiếng Anh, dưới 100 ký tự; nên có tiền tố tên mod, ví dụ `VietHoa: fix trailing newlines`.

## Trình bày
- Không bao giờ dùng em dash (U+2014) ở bất kỳ đâu: code, dữ liệu, comment, commit, chat.
- Thiếu thông tin thì bỏ hẳn, không điền "-", "N/A" hay placeholder.

## Code style (C#)
- Guard clause đầu hàm, để luồng chính nằm phẳng phía dưới.
- Thân `if`/`else`/`while`/`for`/`foreach` luôn có `{ }`. Ngoại lệ: thân chỉ có `return`, `break`,
  `continue` hoặc `throw` thì viết một dòng: `if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));`
- Điều kiện phức tạp: tách thành guard clause, biến boolean có tên hoặc method riêng; bắt buộc khi có từ
  khoảng năm điều kiện hoặc `&&`/`||` lồng nhiều tầng.
- Điều kiện từ ba `&&`/`||` trở lên hoặc quá dài: mỗi toán hạng một dòng, toán tử ở đầu dòng, `)` đóng
  trên dòng riêng; trộn `&&` với `||` thì bọc từng nhóm trong `( )`.

```csharp
if (
    locale != null
    && locale.entries != null
    && (locale.code == "en" || locale == catalog.Fallback)
)
{
    Inject(locale);
}
```

- Tham số nhiều dòng: `)` đóng trên dòng riêng, cùng mức thụt với dòng mở; lời gọi nối tiếp đặt sau `)`.
- Luôn ghi rõ access modifier (`public`, `private`, `internal`...) cho method, field, property, hằng.
- Comment càng ít càng tốt: chỉ giải thích lý do code không tự thể hiện (hành vi của game, định dạng
  dữ liệu, workaround). Theo ngôn ngữ comment sẵn có trong file. Không comment lịch sử thay đổi, không
  chia vùng bằng comment, không để code chết, chỉ viết TODO khi tôi yêu cầu. Sửa code thì sửa comment đi kèm.
- Dùng một dòng trống tách các đoạn logic (kiểm tra, chuẩn bị, xử lý, trả kết quả) và quanh khối nhiều dòng;
  không để dòng trống ngay sau `{`, trước `}`, hoặc hai dòng trống liên tiếp.
