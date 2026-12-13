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
| TOADOTAM | Lấy toạ độ tâm các đường tròn, đánh số và xuất ra Excel (.xlsx) | `src/CircleCoordsAddin` |

Các file LISP khác: `colnum.lsp`, `colxy.lsp`, `colxy1.lsp`, `coxy.lsp`.

`src/Caddin` là bản thử nghiệm ban đầu (hatch/layer UI).

## Cài đặt

Tải `CADTools.zip` ở mục **Releases**, giải nén rồi chạy `Install.bat`
(bundle được chép vào thư mục ApplicationPlugins của AutoCAD). Gỡ bằng `Uninstall.bat`.

Thư mục `CADTools -2/` chứa cấu trúc bundle (PackageContents.xml, .cuix, script cài đặt); các file .dll không đưa vào repo mà nằm trong file Release.


### CircleCoordsAddin (TOADOTAM)

Add-in riêng, chưa nằm trong bundle CADTools. Tải `CircleCoordsAddin.dll` ở mục **Releases**, trong AutoCAD gõ `NETLOAD` và chọn file đó, rồi gõ `TOADOTAM`. Hướng dẫn chi tiết: [`src/CircleCoordsAddin/README.md`](src/CircleCoordsAddin/README.md).
