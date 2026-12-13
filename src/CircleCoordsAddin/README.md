# CircleCoordsAddin – Lệnh TOADOTAM (AutoCAD 2024)

Lấy toạ độ tâm các đường tròn đã chọn, đánh số thứ tự, đổi về WCS và xuất ra Excel (mm, 3 số lẻ).

## Build
1. Mở `CircleCoords.csproj` bằng Visual Studio 2022 (cần workload ".NET desktop development").
2. Build → Release. NuGet tự tải gói `AutoCAD.NET 24.3.0` để biên dịch.
3. File kết quả: `bin\Release\CircleCoordsAddin.dll`

Hoặc chạy bằng dòng lệnh: `dotnet build -c Release`

## Chạy
- Trong AutoCAD gõ `NETLOAD` rồi chọn `CircleCoordsAddin.dll`.
- Gõ `TOADOTAM`, chọn các đường tròn (có thể chọn trước rồi mới gọi lệnh).
- Trong hộp thoại:
  - **Thứ tự đánh số**:
    - Trên→Dưới, Trái→Phải: đánh theo hàng.
    - Trái→Phải, Trên→Dưới: đánh theo cột.
  - **UCS**: chọn UCS dùng để sắp xếp và lấy toạ độ. Mặc định là UCS hiện tại; danh sách có thêm World và mọi UCS có tên trong bản vẽ.
  - **Đơn vị bản vẽ**: tự đọc từ `INSUNITS`. Toạ độ được nhân hệ số để ra mm.
  - **Dung sai gom hàng/cột**: các tâm lệch nhau không quá giá trị này được coi là cùng hàng hoặc cùng cột. Mặc định bằng bán kính nhỏ nhất.
  - Có thể ghi số thứ tự lên bản vẽ để đối chiếu.
- Chọn nơi lưu file `.xlsx`. Mặc định là thư mục của file DWG.

## Cột trong Excel
STT | X, Y (UCS đã chọn) | X, Y (WCS). Đơn vị mm, định dạng 0.000.

Không cần cài Excel hay thư viện ngoài: file .xlsx được ghi trực tiếp.
