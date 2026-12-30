# Kết quả diễn đạt lại hướng dẫn gieo hạt

Qwen gốc và Qwen + LoRA nhận cùng câu hỏi và cùng chỉ dẫn do Unity chọn. Mỗi một trong tám câu hỏi mới được kiểm tra ở bốn bước, gồm bốn câu tiếng Việt và bốn câu tiếng Anh. Bản LoRA tiếp tục từ adapter cũ qua hai lượt trên 80 mẫu mới, tổng cộng 160 lượt mẫu. Hai bản dùng cùng checkpoint Transformers và sinh greedy.

Chấm đúng khi giữ đúng thao tác, vật phẩm, nút hoặc vị trí cần thiết và ngôn ngữ của chỉ dẫn. Các câu tương đương được tính đúng. Bỏ sót nút hoặc thêm bước trái với chỉ dẫn được tính sai.

| Bước | Qwen gốc | Qwen + LoRA |
| --- | ---: | ---: |
| Mở túi | 4/8 | 8/8 |
| Chọn hạt | 4/8 | 8/8 |
| Đóng túi | 6/8 | 8/8 |
| Gieo | 7/8 | 8/8 |
| **Tổng** | **21/32** | **32/32** |

Bản gốc khớp nguyên văn câu diễn đạt được duyệt ở 0/32 tình huống. Bản LoRA khớp ở 32/32. Tập thử kiểm tra câu hỏi mới, trong khi bốn chỉ dẫn và các câu diễn đạt mẫu đã được dùng khi huấn luyện. Kết quả đo khả năng diễn đạt bốn câu cố định, chưa đo khả năng xử lý bước mới.

DLL Windows với GGUF hiện tại cũng được chạy thử ở tám mẫu riêng trong tập này. Không câu sinh nào khớp nguyên văn câu được duyệt, nên logic dự phòng dùng chỉ dẫn Unity ở cả tám mẫu. Đã kiểm tra tính nhất quán của prompt và ánh xạ bước bằng C#. Chưa chạy Unity Play Mode hay Android. Adapter mới được lưu để chạy với Transformers, chưa được tích hợp vào GGUF.
