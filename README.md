# Glide Lab 1.1 · thử cảm giác kéo thả

Project Unity 3D Built-in dùng camera trực giao, raycast 3D và mặt phẳng XZ. Bàn chơi hiển thị bằng IMGUI. Đây là sân thử độc lập cho các khối ghép trên lưới 9 × 8. Không có mục tiêu thắng thua, cửa thoát hay solver. Dùng bản chạy Windows hoặc mở thư mục chứa Assets, Packages và ProjectSettings bằng Unity 6000.0.85f2, vào Assets/GlideLab.unity rồi bấm Play. Dùng cửa sổ ngang. Chọn Glide Lab → Build Windows trong Editor để tạo lại bản standalone.

## Bài thử trong hai phút

1. **Phím 1, trượt qua góc.** Giữ thân khối L màu bạc hà, kéo sang phải tới trụ xám. Tiếp tục đưa chuột qua trụ rồi kéo chéo lên sát mép trên. Khối trượt dọc cạnh, sau đó đuổi theo con trỏ. Thử kéo chân chữ L xuống dưới trụ. Nếu chân đã móc vào trụ, cần lùi ra để nhả móc.
2. **Phím 2, khe một ô.** Dùng khối vàng một ô. Thử đi qua khe bên trái rồi kéo xuống tới khe dưới của cột phải. So sánh khi bật và tắt hỗ trợ căn khe. Khối cao hai ô không đi ngang qua khe cao một ô.
3. **Phím 3, khối lồng nhau.** Thử kéo ngang khối U khi bên trong có khối vàng. Nhấc khối vàng ra theo miệng chữ U rồi thử lại. Phần rỗng của khối U không bắt nhầm thao tác chọn.
4. **Thử hủy và thả.** Nhấn Esc trong khi kéo để trả về vị trí đầu. Thả chuột để khớp ô. Khi hỗ trợ bật, nếu đã lọt vào khe, khối có thể đi nốt đến ô ra đã thông. Bấm R để đặt lại bàn và G để bật lớp kiểm tra. Chấm sáng cho biết các vị trí neo đặt vừa khối, kể cả vị trí không có đường đi tới. Ô trắng mờ là vị trí dự kiến sau khi thả.

Khối màu kéo được, khối xám có vân chéo đứng yên. Mỗi lúc giữ một khối. Các khối còn lại chặn chuyển động, không bị đẩy. Hệ thống không tự tìm đường quanh vật cản.

## Chỉnh thông số

| Thông số | Mặc định | Cách thử |
|---|---:|---|
| Độ trễ bám | 54 ms | Thử 32 ms nếu muốn bám tay hơn hoặc 80 ms nếu muốn cảm giác nặng. Đây là hằng số thời gian của bộ lọc mũ. |
| Tốc độ tối đa | 29 ô/s | Tăng nếu khối mất quá lâu để bắt kịp sau khi vượt góc. |
| Thời gian snap | 85 ms | Thử 0 để xem điểm đích tức thì. |
| Hỗ trợ căn khe | Bật | Khi khối chạm vách, cho phép đích lệch tâm khe tối đa 0,4 ô hoặc bắt điểm cắt qua tâm lúc trượt chéo. Tắt để so sánh. |

Thông số giữ nguyên khi đổi bàn trong cùng phiên. Nút Mặc định khôi phục thiết lập ban đầu. Không lưu qua lần mở tiếp theo.

## Kiến trúc và giới hạn

- **SlideMotor.cs** dùng C# thuần, tọa độ theo ô. Tại thời điểm chọn, những khối khác đã khớp lưới nên có thể tính trước 72 vị trí neo. Một hình dịch phân số theo cả hai trục sẽ che các ô thuộc hợp của bốn vị trí nguyên lân cận. Quét trục qua từng biên, giữ phần chuyển động tiếp tuyến rồi thử lại sau khi qua góc. Mỗi bước con giới hạn xấp xỉ 1/8 ô. Khi nhả, dùng cùng vị trí dự kiến với ô trắng trên bàn.
- **GlidePlayground.cs** chiếu ray từ camera xuống mặt XZ. BoxCollider theo từng ô được gắn với Rigidbody kinematic để chọn. Trong lúc giữ, chỉ có một khối di chuyển nên collider chỉ cần đồng bộ lại sau khi thả, hủy hoặc hoàn tất snap. Hình ảnh hiển thị bằng IMGUI ở góc nhìn từ trên xuống. Khi chuyển sang mesh 3D, đọc tọa độ từ motor và thay lớp hiển thị.
- **Decks.cs** chứa ba bố cục thử độc lập bằng mặt nạ ô. **LabSkin.cs** tạo hình và viền từ chính mặt nạ đó. Không cần tải asset ngoài.
- Chưa hỗ trợ xoay khối, nhiều khối chuyển động đồng thời, vật cản động hoặc lực đẩy. Hỗ trợ căn khe chỉ điều chỉnh gần tâm ô. Cảm giác kéo cần được đánh giá bằng tay.

## Kiểm tra

Chạy `dotnet run -c Release --project Checks` từ thư mục gốc với .NET 8 để kiểm tra va chạm, snap, góc lõm, khe hẹp và đo riêng SlideMotor. Chạy `GlideLab.exe -glideCheck` để chạy kiểm tra ngắn trong bản Windows, dùng sự kiện con trỏ mô phỏng. Các phép đo C# thuần không tính chi phí đồ họa hay toàn bộ Unity.


