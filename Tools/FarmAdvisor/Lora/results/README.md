# Kết quả thử LoRA cho Farm Advisor

Cùng checkpoint Qwen2.5-0.5B-Instruct, cùng prompt và cùng chế độ sinh greedy. Bản LoRA dùng rank 8 trên q_proj và v_proj, huấn luyện một lượt qua 595 mẫu. Tập kiểm tra có bốn cách hỏi chưa xuất hiện trong dữ liệu huấn luyện (hai tiếng Anh, hai tiếng Việt), mỗi cách được thử ở 13 trạng thái. Các trạng thái từng xuất hiện khi huấn luyện. Prompt kiểm tra chỉ nêu trạng thái, không kèm câu gợi ý bước tiếp theo.

Chấm thủ công theo thao tác ngay trước mắt. Chấp nhận cách diễn đạt tương đương hoặc thao tác hợp lệ đầu tiên, ví dụ mở túi khi cần lấy cuốc. Tính sai nếu câu trả lời chỉ nêu tên bước, yêu cầu lặp thao tác đã xong hoặc thêm chỉ dẫn trái với trạng thái game.

| Trạng thái | Qwen gốc | Qwen + LoRA |
| --- | ---: | ---: |
| home_hoe | 0/4 | 1/4 |
| home_can | 0/4 | 0/4 |
| home_exit | 0/4 | 0/4 |
| equip_hoe | 2/4 | 3/4 |
| till | 0/4 | 0/4 |
| seed_space | 0/4 | 0/4 |
| open_bag | 0/4 | 3/4 |
| equip_seed | 0/4 | 0/4 |
| close_bag | 0/4 | 0/4 |
| sow | 0/4 | 0/4 |
| equip_can | 0/4 | 4/4 |
| water | 2/4 | 0/4 |
| complete | 0/4 | 0/4 |
| **Tổng** | **4/52** | **11/52** |


LoRA cải thiện các câu mở túi để lấy hạt hoặc lấy bình tưới. Khi người chơi đã cầm hạt và túi đang mở, cả hai bản đều không chỉ đúng thao tác đóng túi trong bốn lần thử. Bản LoRA cũng chỉ tưới sai cả bốn lần khi bình tưới đã được cầm, trong khi Qwen gốc làm đúng hai lần ở trạng thái này.

Kết quả đo trên script Python với checkpoint Transformers. Unity tiếp tục dùng luồng hướng dẫn hiện có. Adapter chưa được chuyển sang GGUF hoặc thử trên Android.
