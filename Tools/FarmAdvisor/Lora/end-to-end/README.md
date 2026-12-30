# Kiểm thử luồng chat Farm Advisor

Bài Play Mode `ChatRoutesRealQuestionsThroughTheCurrentGameState` chạy 24 lượt gồm 6 lượt nhận diện ý định, 8 lượt trạng thái túi và hạt, 6 lượt hội thoại và 4 lượt đổi chủ đề. Fixture đặt trạng thái túi và vật phẩm trong một scene Farm cô lập. Nó nhập câu hỏi vào prefab Farm Advisor và kích hoạt nút Send thật, rồi đọc kết quả từ hội thoại. Các cặp hội thoại giữ lại lịch sử và chỉ đổi trạng thái game khi kịch bản yêu cầu.

| Bước mong đợi | Chỉ dẫn cần có |
| --- | --- |
| Mở túi | Mở túi bằng biểu tượng ba lô. |
| Chọn hạt | Chọn ô hạt cà rốt đang sáng trong túi. |
| Đóng túi | Bấm nút X để đóng túi. |
| Gieo hạt | Dùng nút công cụ trên ô đất được đánh dấu. |
| Hỏi về câu cá | Hỏi người chơi muốn biết gì hoặc nói rõ phạm vi hỗ trợ khi thiếu dữ kiện. |
| Muốn dừng nhiệm vụ | Làm rõ khả năng dừng hoặc bỏ qua. |
| Tìm Cài đặt | Chỉ nút bánh răng và mục Setting. |

[results.tsv](results.tsv) chứa trạng thái, câu hỏi, nhãn ý định, luồng được chọn, chỉ dẫn thực tế, câu thô từ model và câu sau khi xử lý. Cột `result` ghi giai đoạn lỗi. Khi chỉ dẫn tutorial vắng mặt dù câu hỏi cần bước tiếp theo, kết quả là `routing`. Nếu đã vào tutorial nhưng chỉ dẫn sai thao tác, kết quả là `state`. Nếu chỉ dẫn đúng mà câu hiện trong chat sai, kết quả là `displayed-reply`. Câu ngoài tutorial bị lệch yêu cầu được ghi `topic-reply`. Đối chiếu câu thô và câu hiển thị để biết Unity có dùng dự phòng hay không.

Bài chạy thu đủ các lượt rồi mới đánh dấu không đạt nếu còn lỗi. Mở Unity Test Runner → PlayMode → `FarmAdvisorPlantingPlayMode.ChatRoutesRealQuestionsThroughTheCurrentGameState` để chạy lại.

## Kết quả trên Unity Editor Windows

| Nhóm | Đạt |
| --- | ---: |
| Nhận diện ý định | 3/6 |
| Trạng thái túi và hạt | 4/8 |
| Hỏi tiếp trong hội thoại | 3/6 |
| Đổi chủ đề | 1/4 |
| **Tổng** | **11/24** |

Trong 13 lượt không đạt, 10 lượt đi nhầm sang Qwen chung nên không nhận chỉ dẫn tutorial từ Unity. Ví dụ, “Tôi chọn hạt rồi, bấm đâu?” được phân loại là `plant` ở cả hai trạng thái túi. “Rồi sao?” rơi sang luồng chung dù người chơi đã mở túi hay chưa. Cả 10 lượt vào đúng luồng tutorial đều nhận đúng chỉ dẫn theo trạng thái và hiển thị nguyên câu Qwen + LoRA.

Ba lượt đổi chủ đề chưa đạt vì hai câu về câu cá nhận thông tin không có căn cứ trong prompt, còn câu muốn dừng nhiệm vụ chỉ được đáp lại bằng lời xác nhận đã hiểu. Câu hỏi vị trí Cài đặt đạt. Bài thử đánh giá bản game hiện tại trên Windows, chưa thử trên Android.

## Chạy lại sau khi sửa nhận diện và hội thoại

| Nhóm | Trước | Sau |
| --- | ---: | ---: |
| Nhận diện ý định | 3/6 | 6/6 |
| Trạng thái túi và hạt | 4/8 | 8/8 |
| Hỏi tiếp trong hội thoại | 3/6 | 6/6 |
| Đổi chủ đề | 1/4 | 4/4 |
| **Tổng** | **11/24** | **24/24** |

Câu hỏi nối tiếp đọc lại trạng thái hiện tại. Khi người chơi chưa mở túi, “Rồi sao?” vẫn được chỉ mở túi. Sau khi túi mở, chính câu đó được chỉ chọn hạt. Câu “Tôi chọn hạt rồi, bấm đâu?” được chuyển vào tutorial để Unity kiểm tra túi trước khi chọn đóng túi hoặc gieo. Câu hỏi câu cá nhận thông báo thiếu thông tin từ Farm Advisor, còn yêu cầu dừng nhiệm vụ trả lời rõ phạm vi thao tác của trợ lý.

Cả 20 lượt tutorial sau khi sửa đều hiển thị câu sinh từ adapter đang có. Hai tệp GGUF giữ nguyên SHA-256. Đối chiếu [bảng trước sửa](baseline-results.tsv), [bảng sau sửa](results.tsv) và [kết quả Unity sau sửa](unity-play-mode.xml).
