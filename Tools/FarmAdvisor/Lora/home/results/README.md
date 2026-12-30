# Kết quả tích hợp Home

Trong Python, adapter mới khớp câu diễn đạt mẫu ở 20/20 lượt Home và 32/32 lượt Farm. Adapter 320 mẫu trước đó khớp 0/20 câu mẫu Home mới và 32/32 câu mẫu Farm. Đây là tỷ lệ khớp cách diễn đạt đã duyệt.

Khi chạy lượng tử hóa, adapter mới được dành cho Home qua file qwen2.5-0.5b-home-lora.gguf, SHA-256 bắt đầu bằng e0fa63d2. Farm tiếp tục dùng adapter 320 mẫu, SHA-256 bắt đầu bằng 328fb6f1. Hai adapter dùng chung Qwen Q4_K_M. Dùng adapter riêng giúp giữ kết quả Farm sau khi một câu gieo hạt ở lần thử dùng chung adapter phải lấy câu dự phòng.

Hai bài Unity Play Mode trên Windows đều qua. Home hiển thị câu LoRA đúng ở 6/6 lượt, gồm câu “What should I do now?” ở cả ba bước, và Farm đạt 8/8. Bài kiểm thử tạo các trạng thái trong cảnh cô lập. Câu “Ra khỏi nhà qua cổng.” được duyệt cho bước ra Farm ở Home. Chưa thử bản này trên điện thoại.

[Xem các câu trả lời](unity-play-mode-replies.txt) · [Kết quả Play Mode](unity-play-mode.xml)
