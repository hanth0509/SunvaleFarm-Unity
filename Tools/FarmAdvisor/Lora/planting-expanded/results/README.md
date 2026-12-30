# So sánh LoRA 80 mẫu và 320 mẫu

Hai bản dùng cùng checkpoint Qwen2.5-0.5B-Instruct và cùng adapter khởi đầu trước phần tinh chỉnh gieo hạt. Bản 320 mẫu đọc toàn bộ dữ liệu qua hai lượt, tổng cộng 640 lượt mẫu. Cả hai bản được chạy lại trên cùng chỉ dẫn Unity, cùng câu hỏi và cùng chế độ sinh greedy bằng Transformers.

Tập cũ có 32 lượt từ 8 cách hỏi. Tập mới có 64 lượt từ 28 cách hỏi mới, với 16 lượt cho mỗi bước. Tập mới được tách trước khi train. Không có câu hỏi trùng sau khi chuẩn hóa với dữ liệu huấn luyện. Cả hai tập đều kiểm tra các cách hỏi về cùng bốn thao tác đã học.

| Tập kiểm tra | 80 mẫu, đúng thao tác | 320 mẫu, đúng thao tác | 80 mẫu, khớp câu duyệt | 320 mẫu, khớp câu duyệt |
| --- | ---: | ---: | ---: | ---: |
| 32 lượt cũ | 32/32 | 32/32 | 32/32 | 32/32 |
| 64 lượt mới | 64/64 | 64/64 | 63/64 | 64/64 |
| Tổng | 96/96 | 96/96 | 95/96 | 96/96 |

Ở lượt mới về gieo hạt, bản 80 mẫu trả lời “Bấm nút công cụ trên ô đất đánh dấu để gieo hạt cà rốt.” Đây là thao tác hợp lệ. Câu duyệt trong Unity là “Nhắm ô đất đánh dấu rồi bấm nút công cụ để gieo hạt cà rốt.” Bản 320 mẫu khớp nguyên văn câu này. Điều đó tạo thêm một lượt có thể hiển thị nguyên câu model theo tiêu chí kiểm tra chuỗi của Unity, nếu cùng kết quả được giữ ở bản GGUF.

Hai bản ngang nhau về thao tác đúng trên tập đã thử. Bản 320 mẫu tăng một lượt khớp câu duyệt. Kết quả hiện tại chỉ đo khả năng diễn đạt bốn chỉ dẫn đã học trong môi trường Transformers. Kết quả tích hợp Unity được ghi riêng ở phần bên dưới.

## Tích hợp bản 320 mẫu vào Unity

Nhánh `chat` dùng adapter GGUF từ lần huấn luyện 320 mẫu. Mã SHA-256 của adapter bắt đầu bằng `328fb6f1`. Unity dùng mã này cho phiên bản cache Android để chọn đúng adapter mới.

Unity Play Mode trên Windows đạt **8/8 lượt**, gồm bốn bước mở túi, chọn hạt, đóng túi và gieo, mỗi bước bằng tiếng Việt và tiếng Anh. Bài test chạy trong cảnh thử cô lập và kiểm tra câu hiện trong Farm Advisor khớp với câu LoRA đã duyệt. Xem [báo cáo Unity](unity-play-mode.xml) và [tám câu trả lời](unity-play-mode-replies.txt).

**Ghi chú cho lần trao đổi sau:** LoRA 320 mẫu đã tích hợp offline và qua Play Mode trên Windows. Chưa kiểm thử bản này trên điện thoại Android.
