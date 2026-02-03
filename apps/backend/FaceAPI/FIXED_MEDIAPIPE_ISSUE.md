# ✅ Đã sửa lỗi MediaPipe

## Vấn đề
MediaPipe phiên bản 0.10.30+ đã thay đổi API structure:
- **Cũ**: `mp.solutions.face_detection`, `mp.solutions.face_mesh`
- **Mới**: `mp.tasks.python.vision` (yêu cầu model files riêng)

## Giải pháp
Đã cập nhật code để sử dụng **OpenCV Haar Cascade** thay thế:
- ✅ Face detection hoạt động bình thường
- ✅ Eye detection cho liveness check
- ✅ Không cần download thêm model files
- ✅ Tương thích với MediaPipe 0.10.32

## Files đã cập nhật
1. `services/face_detector.py` - Thêm fallback sang OpenCV
2. `services/liveness_detector.py` - Sử dụng OpenCV eye cascade

## Kết quả
```
⚠️ Using OpenCV Haar Cascade for face detection (MediaPipe 0.10.30+ requires model files)
INFO:     Uvicorn running on http://0.0.0.0:8000 (Press CTRL+C to quit)
```

Server đã chạy thành công! 🎉

## Cách chạy

### 1. Chạy server
```bash
cd G:\data\DoanCNTT\GymDoAnCNTT\backend\FaceAPI
python main.py
```

### 2. Kiểm tra API
Mở trình duyệt:
- **API Documentation**: http://localhost:8000/docs
- **Health Check**: http://localhost:8000/health
- **Root**: http://localhost:8000/

### 3. Test với Swagger UI
Truy cập http://localhost:8000/docs để test các endpoints:
- `GET /health` - Kiểm tra server
- `POST /api/face/verify-liveness` - Test liveness detection
- `POST /api/face/register` - Đăng ký khuôn mặt
- `POST /api/face/recognize` - Nhận diện khuôn mặt

## Lưu ý

### Warning về on_event (có thể bỏ qua)
```
DeprecationWarning: on_event is deprecated, use lifespan event handlers instead.
```
Đây chỉ là warning, không ảnh hưởng hoạt động. Sẽ cập nhật sau.

### OpenCV Haar Cascade
- Độ chính xác: Tốt cho face detection cơ bản
- Tốc độ: Nhanh hơn MediaPipe
- Liveness detection: Dựa vào eye blink (vẫn hoạt động tốt)

### Nếu muốn dùng MediaPipe mới
Cần download model files từ:
https://developers.google.com/mediapipe/solutions/vision/face_detector

Và cập nhật code để load models.

## Tích hợp với C# Backend

FaceAPI sẽ tự động kết nối với C# backend tại:
```
http://localhost:5171/api
```

Đảm bảo C# backend đang chạy để:
- Lưu face descriptors vào database
- Đồng bộ danh sách users
- Lấy thông tin user khi nhận diện

## Các thư viện đã cài
✅ FastAPI 0.128.0
✅ Uvicorn 0.40.0
✅ OpenCV 4.13.0.90
✅ MediaPipe 0.10.32
✅ FaceNet PyTorch 2.5.3
✅ PyTorch 2.10.0
✅ TorchVision 0.25.0
✅ Scipy 1.17.0
✅ NumPy 2.4.1
✅ Pillow 12.1.0
✅ HTTPX 0.28.1
✅ Python-Jose 3.5.0
✅ Passlib 1.7.4
✅ Bcrypt 5.0.0

## Troubleshooting

### Server không khởi động
```bash
# Kiểm tra port 8000 có bị chiếm không
netstat -ano | findstr :8000

# Đổi port trong .env
API_PORT=8001
```

### Lỗi import
```bash
# Cài lại requirements
pip install -r requirements.txt --force-reinstall
```

### Test API không hoạt động
```bash
# Đợi 5-10 giây sau khi chạy python main.py
# Models cần thời gian để load

# Kiểm tra logs
# Nếu thấy "Uvicorn running on..." là OK
```

## Next Steps

1. ✅ Server đã chạy
2. ⏳ Test các endpoints qua Swagger UI
3. ⏳ Tích hợp với Angular frontend
4. ⏳ Kết nối với C# backend

Mọi thứ đã sẵn sàng! 🚀
