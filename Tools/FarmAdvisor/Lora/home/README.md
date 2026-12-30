# Tinh chỉnh LoRA cho chỉ dẫn ở Home

Unity chọn một trong ba hành động ở Home dựa vào tiến độ và vật phẩm trong cảnh. Hai bước nhặt dụng cụ có chỉ dẫn riêng khi tutorial đang bật và khi dụng cụ còn nhặt được nhưng tutorial đã tắt. Nhánh trả lời bước tiếp theo gửi câu chỉ dẫn và câu hỏi cho Qwen. Farm Advisor chỉ hiển thị câu sinh khớp cách diễn đạt đã duyệt cho bước hiện tại. Nếu trạng thái thay đổi trong lúc chờ, nó đọc lại bước mới nhất.

Bộ train gồm 100 mẫu Home (20 cách hỏi cho năm biến thể chỉ dẫn) và 40 mẫu Farm dùng lại để giữ bốn bước gieo hạt. Bộ thử có 20 lượt Home từ bốn cách hỏi riêng và 32 lượt Farm trước đó. Adapter bắt đầu từ LoRA 320 mẫu.

Tạo dữ liệu từ thư mục gốc:

    python Tools/FarmAdvisor/Lora/build_home_dataset.py

Huấn luyện và so sánh với adapter 320 mẫu:

    python Tools/FarmAdvisor/Lora/run_lora.py --base Temp/FarmAdvisorQwenBase --initial-adapter Tools/FarmAdvisor/Lora/planting-expanded/results/adapter --comparison-adapter Tools/FarmAdvisor/Lora/planting-expanded/results/adapter --data Tools/FarmAdvisor/Lora/home --output Tools/FarmAdvisor/Lora/home/results --epochs 2 --microbatch-size 4 --threads 6
