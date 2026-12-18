# Nhật ký dùng AI · Slide Block

| Việc | Công cụ | Phần AI thực hiện | Điều chỉnh và kiểm chứng |
|---|---|---|---|
| Phân tích điều khiển | ChatGPT, Codex | Phân tích cách kéo bám con trỏ, trượt khi vướng và khớp lưới | Người làm bài đề xuất raycast, collider, viền trắng và độ trễ khi kéo |
| Prototype | Codex | Viết scene thử và bộ xử lý chuyển động theo ô | Người làm bài chơi thử và phát hiện kéo nhanh khó lọt khe |
| Căn khe | Codex | Bổ sung hỗ trợ khi con trỏ đi qua tâm khe và kiểm tra đường trượt | Kiểm thử tự động 192 tình huống |
| Tổ chức project | Codex | Tách scene thử khỏi scene phát hành theo yêu cầu | Người làm bài đặt tên Slide Block và yêu cầu giữ project trên ổ D |
| Luật chơi và giao diện | Codex | Viết xử lý cửa, đồng hồ, âm thanh và điều khiển | Cần đánh giá thời gian và cảm giác kéo bằng chơi thử |
| Dữ liệu và solver | Codex | Chuyển 5 màn sang JSON, tạo Level Editor và solver. Bổ sung độ rộng cửa tùy chỉnh | Sửa lỗi gộp các ô cùng mã chỉ chạm góc. Kiểm tra lưới 5×5 có 25 khối, cửa 1 ô, cửa rộng nhiều ô, xuất và đọc lại JSON |
| Booster | Codex | Bỏ thưởng thời gian, thay bộ cũ bằng đóng băng 10 giây, phá một khối và phá cùng màu. Vẽ ba nút và hiệu ứng bằng mã | Thử hủy chọn, tạm dừng, hết giờ, phá nhóm cùng màu và thắng bằng booster. Phát lại 5 màn không dùng booster |
| Âm thanh | ChatGPT, ElevenLabs, Codex | Viết prompt cho 8 hiệu ứng, tích hợp file WAV do người làm bài cung cấp vào Unity và web. Cắt khoảng lặng đầu file trên bản sao, chỉnh âm lượng và nối nút bật tắt | Kiểm tra tiếng nhấc, thả, thoát, ba booster, nút bấm và thắng màn |
| Bản web | Codex | Viết bản Canvas đọc cùng dữ liệu và script đóng gói | Kiểm tra 5 lời giải, kéo bằng chuột, tạm dừng và hết giờ trên Edge |
| Tài liệu | Codex | Soạn README và hướng dẫn thêm màn | Bản nháp để người làm bài đối chiếu và bổ sung sau khi test |
| Hiển thị cổng | Codex | Dựng khung theo bản vẽ của người làm bài, thêm vòng tròn và mũi tên hướng ra ngoài | Kiểm tra bốn hướng, trạng thái đang kéo và phát lại 5 màn trên web |
| Lực hút ở cổng | Codex | Thêm vùng hút sâu một ô và vệt sáng chạy về phía cửa trên Unity và web | Kiểm thử bốn hướng, kéo ngược, lệch trục, cửa bị chắn và thả tay |
| Thoát và chọn lại màn | Codex | Tạo ván mới mỗi khi chọn màn, giữ Tiếp tục trong bảng tạm dừng và khôi phục video nếu khung hình ngừng chạy | Thử lại 5 màn trên Windows và web, kiểm tra đồng hồ, booster, chuyển động nền và phát lại sau khi video bị dừng |
| Menu chính | Codex | Tích hợp logo và video do người làm bài cung cấp, tạo nút Play và Setting, thêm tùy chọn lưu cục bộ | Kiểm tra phát video trên Windows, phát lặp trên web, quay lại từ màn tạm dừng và chơi qua 5 màn |
| Giao diện và màn lớn | Codex | Dựa trên phác thảo của người làm bài để tạo trang chọn màn, bố cục bàn chơi, ba booster và lưới 6×6, 7×7, 8×8 | Chạy solver và phát lại 5 lời giải, kiểm tra menu, booster và Retry trên Windows và web |
| Giao diện Unity | Codex | Chuyển scene chính sang uGUI và SpriteRenderer, giữ nguyên JSON, Level Editor, solver và luật di chuyển | Build Windows, thử nút, booster và video nền, phát lại 6 màn trên bố cục ngang và dọc. Xuất rồi đọc lại 6 JSON trong bản kiểm thử, gồm trường hợp cửa rộng 1 ô |
