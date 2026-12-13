# AutoCAD Tools

Bộ tool AutoCAD tự viết (C# .NET add-in và AutoLISP).

## Lệnh

| Lệnh | Chức năng | Mã nguồn |
|---|---|---|
| LO  | Tự tạo viewport từ MODEL sang LAYOUT | `src/AutoViewportAddin`, `lisp/LO.lsp` |
| CH  | Đổi hatch | `src/ChangeHatchAddin` |
| CL  | Đổi layer | `src/ChangeLayerAddin` |
| AV  | Căn chỉnh viewport | `src/AlignviewportAddin`, `lisp/AV.lsp` |
| VPR | Tự vẽ khung chữ nhật nét đứt bao viewport | `src/DrawViewportRectAddin`, `lisp/VPR.lsp` |
| TOADOTAM / TDT | Lấy toạ độ tâm các đường tròn, đánh số và xuất ra Excel (.xlsx) | `src/CircleCoordsAddin` |
| GCOPY / GPASTE | Copy / Paste group | (chỉ có bản build trong bundle) |

Các file LISP khác: `colnum.lsp`, `colxy.lsp`, `colxy1.lsp`, `coxy.lsp`.

`src/Caddin` là bản thử nghiệm ban đầu (hatch/layer UI).

## Cài đặt

Yêu cầu AutoCAD 2025/2026. Tải `CADTools.zip` ở mục **Releases** (bản mới nhất), giải nén,
**đóng AutoCAD** rồi chạy `Install.bat` (bundle được chép vào
`%APPDATA%\Autodesk\ApplicationPlugins`). Mở lại AutoCAD, tab "CAD Tools" sẽ hiện trên Ribbon.
Gỡ bằng `Uninstall.bat`.

Bundle gồm tất cả lệnh ở bảng trên, kể cả TOADOTAM, nên không cần NETLOAD riêng nữa.

Thư mục `CADTools/` chứa cấu trúc bundle (PackageContents.xml, .cuix, script cài đặt); các file .dll đã build
cũng có sẵn ở đây và trong file Release.

Hướng dẫn chi tiết TOADOTAM: [`src/CircleCoordsAddin/README.md`](src/CircleCoordsAddin/README.md).
