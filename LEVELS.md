# Thiết kế màn trong Unity

1. Mở **Slide Block → Level Editor**. Chọn **Mới** để tạo sân trống hoặc **Mở màn** để chọn màn có sẵn hay một file JSON bên ngoài.
2. Nhập tên, số giây và hướng dẫn. Chọn số cột và hàng từ 2 đến 8. Khi thu nhỏ, phần bên phải hoặc bên dưới bị cắt. Dùng Ctrl+Z để hoàn tác.
3. Chọn **Vẽ khối**, chọn màu rồi chọn mã. Giữ và kéo chuột qua các ô liền cạnh để tạo một khối. Ví dụ, vẽ A rồi chọn G để tạo một khối khác cùng màu A. Các mã có gạch dưới đã xuất hiện trên bàn. Bấm Alt + chuột trái lên một khối để lấy mã của nó.
4. Dùng chuột phải để xóa ô hoặc chọn **Tẩy**. Chọn **Tường** để vẽ vật cản cố định.
5. Chọn màu rồi bấm vào ô viền nơi cửa bắt đầu. Cửa kéo dài xuống dưới hoặc sang phải. Trong bảng **CỬA**, chỉnh **Cạnh**, **Bắt đầu** và **Rộng**. Chọn một số để giữ độ rộng cố định khi di chuyển cửa. Chọn **Tự** để khớp với khối rộng nhất cùng màu. Ví dụ, đặt cửa A ở cạnh Trên, bắt đầu 0 và rộng 1 để chỉ mở cột đầu tiên. Bấm chuột phải trên cửa hoặc chọn **Không** để bỏ cửa.
6. Xem số ô đã phủ và số khối có thể thoát ngay. Với các màn kín của Slide Block, nên có đúng một khối thoát ngay. Bấm **Kiểm tra lời giải**. Khi giải được, chọn **Xem từng lượt**, dùng **Trước** và **Sau** để xem bàn trước mỗi nước. Chấm vàng là đích kéo. Chọn **Sửa bàn** hoặc Esc để quay lại.
7. **Xuất JSON…** tạo file mới, mặc định là số tiếp theo trong `Assets/Resources/Levels`. **Lưu** ghi lại file đang mở. Nếu dùng màn cũ làm mẫu, hãy chọn **Xuất JSON…**. Bấm Play lại trong Unity để nạp danh sách mới. Bản Windows và web cần build lại.

Solver không dùng booster và không đo thời gian thao tác. **Vô nghiệm** nghĩa là solver đã duyệt hết các trạng thái có thể tới. **Chưa kết luận** nghĩa là đã chạm giới hạn 200.000 trạng thái. Mỗi lần sửa bàn cần kiểm tra lại. Kiểm tra cấu trúc chạy khi sửa và trước khi xuất. Bạn vẫn có thể lưu một màn chưa chạy solver để tiếp tục hoàn thiện.

## Ví dụ JSON

Tạo file UTF-8 `Assets/Resources/Levels/06.json` theo ví dụ dưới đây. Lưu file, quay lại Unity để import, chạy **Slide Block → Check levels** rồi mở **Play → Chọn màn → Sau**. Mỗi trang hiển thị tối đa 5 màn. Đặt tên theo thứ tự `01.json`, `02.json`, … và chỉ đặt file JSON của màn chơi trong thư mục này.

```json
{
  "title": "Cửa chung",
  "seconds": 60,
  "tip": "Chạm khối A trên cùng trước.",
  "gates": [
    { "color": "A", "side": "L", "start": 0, "span": 2 },
    { "color": "B", "side": "U", "start": 0 },
    { "color": "C", "side": "U", "start": 2 }
  ],
  "grid": [
    "AAAB",
    "AAAB",
    "GGCB",
    "GGCB"
  ]
}
```

- `title` là tên màn, `seconds` là thời gian tính bằng giây và `tip` là hướng dẫn mở đầu.
- `grid` là lưới 2×2 đến 8×8. Mỗi chuỗi biểu diễn một hàng từ trên xuống, các hàng phải dài bằng nhau. Các ô cùng chữ A–Z nối cạnh tạo thành một khối. Các cụm tách rời hoặc chỉ chạm góc là các khối độc lập. Để vẽ hai khối cùng màu sát cạnh nhau, hãy dùng hai mã khác nhau của cùng nhóm. Trong ví dụ, A và G cùng dùng cửa A.
- `gates` khai báo một cửa cho mỗi màu. `color` dùng chữ đầu của nhóm màu `A/G/M/S/Y`, `B/H/N/T/Z`, `C/I/O/U`, `D/J/P/V`, `E/K/Q/W`, `F/L/R/X`.
- `side` là cạnh trái (L), phải (R), trên (U) hoặc dưới (D). `start` là hàng đầu tiên của cửa trái hoặc phải, hoặc cột đầu tiên của cửa trên hoặc dưới. Đếm từ 0 tại góc trên trái. Cạnh khối hướng ra cửa phải phẳng.
- `span` là số ô của cửa, tính theo cột trên cạnh trên hoặc dưới, theo hàng trên cạnh trái hoặc phải. Bỏ qua trường này hoặc đặt 0 để dùng độ rộng tự động. Khối nhỏ có thể thoát ở bất kỳ vị trí nào nằm trọn trong cửa. Nếu khối quá lớn, editor báo độ rộng tối thiểu cần chọn.
- Để tạo màn kín, phủ toàn bộ ô bằng chữ, bố trí đúng một khối chạm và thẳng hàng với cửa cùng màu. Bấm rồi thả khối này để mở lối. Định dạng vẫn hỗ trợ dấu chấm cho ô trống và # cho tường khi thử màn khác.
- Khi một khối có thể đi thẳng tới đích trong một lượt kéo liên tục, solver ưu tiên cho nó ra trước. Việc bỏ khối chỉ giải phóng ô và không đóng cửa của khối khác còn trên sân. Cách này tránh thử nhiều thứ tự tương đương mà vẫn tìm được số lượt tối thiểu.
- Chọn **Slide Block → Check levels**. Mỗi dòng trong Console cho biết khối và đường đi của góc trên trái hộp bao khối. Khi kéo có thể nắm vào bất kỳ ô đặc nào. Một lượt chỉ được tính khi đổi vị trí hoặc thoát. Lời giải tối thiểu theo lượt xét lưới, không tối ưu thời gian thao tác.
- Chạy `dotnet run -c Release --project Checks` tại thư mục gốc với .NET 8 để thử đường đi bằng motor. Chọn Build Windows hoặc chạy `node Web/build.cjs` để cập nhật bản chơi. Không cần sửa mã nguồn khi thêm màn thứ 6.
