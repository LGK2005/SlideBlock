# Slide Block

**Chơi thử** · Mở `Assets/SlideBlock.unity` trong Unity 6000.0.85f2, bấm Play trong Editor. Từ menu, chọn **Play → Chọn màn** rồi bấm một thẻ. Chạm rồi thả khối sát đúng cửa để tạo khoảng trống đầu tiên. Kéo các khối còn lại đến cửa cùng màu. Cửa chỉ đóng sau khi khối cuối cùng cùng màu đã thoát. Cửa hút khối thẳng hàng trong ô cuối, có thể kéo ngược ra. Đồng hồ bắt đầu khi cầm hoặc phá khối đầu tiên. Dọn hết khối trước khi hết giờ để thắng. Đưa khối ra cửa không cộng thời gian.

**Điều khiển** · Bánh răng hoặc Esc tạm dừng để chỉnh âm thanh, nền hoặc chọn màn. Nút **Tiếp tục** trong bảng tạm dừng giữ nguyên ván. Thoát về **Menu** hoặc **Chọn màn** sẽ bỏ ván đang dở. Chọn lại màn sẽ xếp bàn từ đầu, đặt lại đồng hồ, lượt kéo và cả ba booster. Mũi tên hồng hoặc R chơi lại. Mỗi booster dùng một lần trong một ván và được cấp lại khi chơi lại.

- **Bông tuyết** đóng băng đồng hồ trong 10 giây. Vẫn kéo được khối. Nếu dùng trước nước đầu tiên, hiệu ứng bắt đầu cùng đồng hồ.
- **Búa** phá một khối được chọn, bất kể kích thước.
- **Ngôi sao** phá tất cả khối có cùng màu với khối được chọn.

Chọn búa hoặc ngôi sao rồi bấm một khối. Rê chuột để xem viền trắng trên các khối sẽ bị phá. Bấm lại nút đang chọn hoặc Esc để hủy mà vẫn giữ lượt dùng. Khối bị phá tính vào số khối đã dọn. Chỉ thao tác kéo hoặc đưa khối ra cửa mới được tính vào số lượt kéo.

## 1. Lựa chọn thiết kế

Tham khảo cơ chế trượt khối theo màu của Block Out! vì một thao tác kéo cho phép thử cả phản hồi khi va tường lẫn bài toán mở đường. Slide Block có bố cục và hình ảnh tự tạo, mũi tên trên cửa và ba booster.

## 2. Phạm vi

Mỗi màn là một file JSON trong [Assets/Resources/Levels](Assets/Resources/Levels). Unity, bản web và solver dùng chung dữ liệu. Vào **Slide Block → Level Editor** để vẽ khối, đặt cửa, kiểm tra lời giải và [xuất màn mới](LEVELS.md). Build lại để cập nhật bản phát hành.

Có 6 màn, kéo tự do, căn khe, khớp lưới, thoát ở cạnh, đếm giờ và lượt, chơi lại, chọn màn, tạm dừng, âm thanh và solver. Mở `Assets/MovementTest.unity` để [thử chuyển động](MovementTest.md). Bản phát hành chỉ gồm scene SlideBlock. Dấu đã qua màn chỉ được giữ trong phiên chơi. Chưa có lưu tiến độ qua lần mở sau hay khảo sát người chơi để cân thời gian.

### Giao diện trong Unity

Mở `Assets/SlideBlock.unity` và mở rộng `Canvas` trong Hierarchy. Chỉnh các nút, hình và chữ bằng RectTransform, Button, Image, RawImage và Text. Hai nhóm `Level Selection` và `Gameplay` có bố cục Landscape và Portrait riêng. Để xem một panel khi ở chế độ chỉnh sửa, tắt Main Menu rồi bật panel đó. Thẻ chọn màn được nhân từ Level Card Template. Khi Play, SlideGame chọn panel theo trạng thái ván và tỉ lệ màn hình.

`Video Background` có Canvas riêng phía sau bàn. `Board` chứa Grid, Gates, Blocks và Effects. `SpriteBoard.cs` tạo SpriteRenderer từ dữ liệu màn và texture của LabSkin. SlideMotor xử lý chuyển động theo ô, còn Round quản lý luật và thời gian. Level Editor và MovementTest vẫn dùng IMGUI.

## 3. Độ khó

Năm màn đầu đều kín sân và có đúng một khối thoát được ngay. Màn 6 có 25 khối 1×1 và 5 lựa chọn mở màn. Số lượt tối thiểu tính khi không dùng booster và bao gồm lần chạm mở màn.

| Màn | Lưới | Số khối | Thời gian | Ít lượt nhất |
|---|---|---:|---:|---:|
| 01 Khởi động | 5×5 | 7 | 90 s | 7 |
| 02 Đổi chỗ | 5×5 | 9 | 90 s | 10 |
| 03 Qua khe | 6×6 | 11 | 100 s | 15 |
| 04 Góc khuất | 7×7 | 13 | 120 s | 16 |
| 05 Nút thắt | 8×8 | 15 | 150 s | 21 |
| 06 Màn mới | 5×5 | 25 | 90 s | 25 |

Màn 1 có thể giải bằng cách đưa từng khối ra cửa. Màn 5 cần thêm ít nhất sáu lượt dời khối để mở đường cho các khối lớn dùng chung cửa.

**Slide Block → Check levels** in lời giải ở Console. BFS xét mọi vị trí thả có thể tới trong một lần giữ. Đổi hướng khi giữ vẫn tính một lượt. Giới hạn 200.000 trạng thái mỗi màn, vượt giới hạn thì kết quả chưa xác định. [Thêm màn và kiểm thử](LEVELS.md).

## 4. Nếu có thêm một tuần

Ưu tiên quan sát người chơi ở màn 3 và 5, đo số lần kéo hụt khe, thời gian đứng yên và tỉ lệ hết giờ. Sau đó chỉnh ngưỡng hỗ trợ và thời gian theo dữ liệu.

**Build** · Menu **Slide Block → Build Windows** xuất `Build/Windows/Slide Block.exe`. Chạy `node Web/build.cjs` để tạo `Build/HTML/index.html`. Bản Canvas chạy độc lập, dùng chung file màn với Unity và có bộ xử lý kéo riêng trong `Web/play.js`. Có thể nén index.html ở thư mục gốc để đưa lên itch.io. Menu Build WebGL dành cho máy đã cài module tương ứng.

Video nền `bg-loop-video.mp4` và logo `game-name.png` do người làm bài cung cấp. Các nút được vẽ bằng `Tools/menu-art.cjs` và `Tools/board-art.cjs`. Hai bản dùng chung ảnh nút, logo, video và 8 hiệu ứng WAV từ ElevenLabs do người làm bài cung cấp trong `Assets/Resources/SFX`. Các hiệu ứng gồm tiếng bấm nút, nhấc khối, thả khối, thoát qua cửa, đóng băng, phá một khối, phá cả màu và thắng màn. Tiếng hết giờ và hình khối được tạo bằng code. Unity dùng [Inter](https://github.com/rsms/inter) theo [SIL OFL](Assets/Inter-LICENSE.txt). [Nhật ký AI](AI_LOG.md).
