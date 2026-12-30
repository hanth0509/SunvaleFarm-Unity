# Bộ dữ liệu mở rộng cho bốn bước gieo hạt

Bộ này giữ 80 mẫu gốc và bổ sung 240 mẫu từ 96 cách hỏi mới. Tổng cộng có 116 cách hỏi riêng biệt và 320 mẫu hỏi–chỉ dẫn–đáp án, chia đều giữa tiếng Việt và tiếng Anh. Trong số câu hỏi bổ sung, 48 câu hỏi chung được thử ở cả bốn bước và 48 câu còn lại gắn với một trạng thái cụ thể. Mỗi bước có 80 mẫu.

Các câu hỏi theo trạng thái chỉ được ghép với chỉ dẫn tương ứng. Ví dụ, câu hỏi nói rằng người chơi đã cầm hạt và túi vẫn mở được ghép với thao tác đóng túi. Đáp án dùng cách diễn đạt đang được Unity duyệt cho từng bước.

`tutorial_test.jsonl` giữ nguyên 32 lượt thử từ bộ cũ. `additional_test.jsonl` có thêm 64 lượt từ 28 câu hỏi mới, gồm câu hỏi chung ghép với cả bốn bước và câu hỏi mô tả riêng một trạng thái. Script kiểm tra trùng câu hỏi dựa trên các từ đã chuẩn hóa giữa tập thử và dữ liệu đã dùng để train. Kết quả trong thư mục `planting/results` thuộc lần chạy sử dụng 80 mẫu gốc.

Tạo lại dữ liệu từ thư mục gốc của dự án:

    python Tools/FarmAdvisor/Lora/build_planting_dataset.py Tools/FarmAdvisor/Lora/planting-expanded --extra-questions Tools/FarmAdvisor/Lora/planting-expanded/questions.tsv --new-test-questions Tools/FarmAdvisor/Lora/planting-expanded/additional-test-questions.tsv

So sánh hai adapter bằng cùng checkpoint, prompt và giải mã greedy:

    python Tools/FarmAdvisor/Lora/run_lora.py --base Temp/FarmAdvisorQwenBase --initial-adapter Tools/FarmAdvisor/Lora/results/adapter --comparison-adapter Tools/FarmAdvisor/Lora/planting/results/adapter --data Tools/FarmAdvisor/Lora/planting-expanded --extra-test Tools/FarmAdvisor/Lora/planting-expanded/additional_test.jsonl --output Tools/FarmAdvisor/Lora/planting-expanded/results --epochs 2 --microbatch-size 4 --threads 6
