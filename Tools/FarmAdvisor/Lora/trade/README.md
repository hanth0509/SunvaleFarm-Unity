# Farm Advisor – Hướng dẫn mua hạt và bán nông sản

Unity đọc các ô túi, vật phẩm đang cầm, số vàng và bảng giá hạt của cửa hàng nếu có. Cửa hàng chỉ hiển thị nông sản từ các ô túi trong mục bán, nên chỉ dẫn bán cũng dùng cùng điều kiện. Khi hỏi bước tiếp theo sau tutorial, trợ lý có thể giữ dòng nhiệm vụ đang theo dõi và thêm một việc phù hợp với trạng thái hiện tại. Các câu rõ ràng về mua hạt hoặc bán nông sản dùng luồng cửa hàng.

Adapter học cách diễn đạt hai chỉ dẫn chuẩn là mua hạt và bán nông sản. Những câu cho biết thiếu vàng, chưa có nông sản hoặc đã có hạt dùng trực tiếp dữ liệu Unity. Model dùng chỉ dẫn đã chọn và không thực hiện giao dịch. Chat hiển thị chỉ dẫn Unity ngay và dùng câu LoRA nếu nó được duyệt cho đúng thao tác hiện tại.

Bộ huấn luyện có 64 mẫu tiếng Việt và tiếng Anh. Tập kiểm tra có 8 câu diễn đạt mới và 4 lượt kiểm tra câu hỏi phổ biến, mỗi hành động có 6 lượt. Adapter mua bán bắt đầu từ bản LoRA Farm 320 mẫu và được lưu riêng.

    python Tools/FarmAdvisor/Lora/build_trade_dataset.py
    python Tools/FarmAdvisor/Lora/run_lora.py --base Temp/FarmAdvisorQwenBase --initial-adapter Tools/FarmAdvisor/Lora/planting-expanded/results/adapter --comparison-adapter Tools/FarmAdvisor/Lora/planting-expanded/results/adapter --data Tools/FarmAdvisor/Lora/trade --output Tools/FarmAdvisor/Lora/trade/results --epochs 3 --microbatch-size 4 --threads 6

## Kết quả huấn luyện và kiểm tra

- Adapter được tinh chỉnh qua 3 lượt trên 64 mẫu, tổng cộng 192 lượt mẫu.
- Với Transformers, bản LoRA Farm cũ khớp nguyên văn 0/12 câu mua bán đã duyệt. Adapter mua bán mới khớp 12/12. Bài thử gồm 8 cách hỏi mới và 4 lượt câu hỏi đã dùng để huấn luyện.
- Với plugin Windows và GGUF Q4_K_M, câu trả lời thô khớp nguyên văn 0/12. Sau khi chuẩn hóa có kiểm tra, 11/12 giữ đúng thao tác và khớp câu duyệt; một câu lẫn từ bị loại và dùng chỉ dẫn Unity. Xem [câu trả lời thô](results/native-gguf.tsv).
- Đã chạy 10 bài kiểm tra C# về lựa chọn thao tác từ kho đồ và vàng. Chưa chạy Play Mode cho thay đổi này vì dự án đang mở trong một phiên Unity khác.
