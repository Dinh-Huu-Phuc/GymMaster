User: "Tôi muốn mua protein whey"
    ↓
1. Lấy tất cả sản phẩm từ DB
    ↓
2. Tạo Product Context (ID, Tên, Giá, Mô tả)
    ↓
3. Gửi đến ChatGPT với System Prompt
    ↓
4. ChatGPT phân tích câu hỏi + Product Context
    ↓
5. ChatGPT trả về JSON:
   {
     "text": "Dưới đây là các sản phẩm protein whey phù hợp...",
     "recommendedProductIds": [1, 5, 12]
   }
    ↓
6. Backend parse JSON, trích xuất Product IDs
    ↓
7. Frontend gọi API lấy chi tiết sản phẩm
    ↓
8. Hiển thị sản phẩm kèm theo câu trả lời
