# Hướng dẫn chạy Face Recognition API

## ✅ Đã cài đặt thành công

Tất cả các thư viện Python đã được cài đặt:
- ✅ FastAPI & Uvicorn
- ✅ OpenCV
- ✅ MediaPipe (phiên bản 0.10.32)
- ✅ FaceNet PyTorch
- ✅ PyTorch & TorchVision
- ✅ Scipy, NumPy, Pillow
- ✅ HTTPX, Aiofiles
- ✅ Python-Jose, Passlib (bảo mật)

## 🚀 Cách chạy

### 1. Mở Terminal trong thư mục FaceAPI
```bash
cd G:\data\DoanCNTT\GymDoAnCNTT\backend\FaceAPI
```

### 2. Chạy server
```bash
python main.py
```

Hoặc dùng uvicorn trực tiếp:
```bash
uvicorn main:app --host 0.0.0.0 --port 8000 --reload
```

### 3. Kiểm tra server đang chạy
Mở trình duyệt và truy cập:
- **API Docs**: http://localhost:8000/docs
- **Health Check**: http://localhost:8000/health
- **Root**: http://localhost:8000/

## 📋 Các API Endpoints

### 1. Health Check
```
GET http://localhost:8000/health
```

### 2. Verify Liveness (Kiểm tra người thật)
```
POST http://localhost:8000/api/face/verify-liveness
Body: {
  "frames": ["base64_image1", "base64_image2", "base64_image3"]
}
```

### 3. Register Face (Đăng ký khuôn mặt)
```
POST http://localhost:8000/api/face/register
Body: {
  "user_id": 123,
  "frames": ["base64_center", "base64_left", "base64_right"]
}
```

### 4. Recognize Face (Nhận diện khuôn mặt)
```
POST http://localhost:8000/api/face/recognize
Body: {
  "frame": "base64_image"
}
```

### 5. Delete Face Data
```
DELETE http://localhost:8000/api/face/user/{user_id}
```

### 6. Get Statistics
```
GET http://localhost:8000/api/face/stats
```

## ⚙️ Cấu hình (.env)

File `.env` đã được tạo với cấu hình mặc định:
- **API_HOST**: 0.0.0.0
- **API_PORT**: 8000
- **DEBUG**: True
- **CORS_ORIGINS**: http://localhost:4200,http://localhost:4201,http://localhost:5171
- **CSHARP_API_URL**: http://localhost:5171/api
- **FACE_MATCH_THRESHOLD**: 0.8 (ngưỡng nhận diện)
- **LIVENESS_THRESHOLD**: 0.7 (ngưỡng phát hiện người thật)
- **USE_GPU**: False (dùng CPU, đổi thành True nếu có GPU CUDA)

## 🔧 Troubleshooting

### Lỗi: Port 8000 đã được sử dụng
Đổi port trong file `.env`:
```
API_PORT=8001
```

### Lỗi: Models không tải được
Kiểm tra kết nối internet - models sẽ tự động download lần đầu chạy.

### Lỗi: CUDA not available
Nếu muốn dùng GPU, cài PyTorch với CUDA support:
```bash
pip install torch torchvision --index-url https://download.pytorch.org/whl/cu118
```

## 📦 Cấu trúc thư mục

```
FaceAPI/
├── main.py                 # FastAPI application
├── requirements.txt        # Python dependencies
├── .env                    # Environment variables
├── .env.example           # Example environment file
├── services/
│   ├── face_detector.py   # MediaPipe face detection
│   ├── face_recognizer.py # FaceNet recognition
│   └── liveness_detector.py # Eye blink detection
└── START_FACEAPI.md       # This file
```

## 🎯 Tích hợp với C# Backend

FaceAPI tự động kết nối với C# backend tại `http://localhost:5171/api` để:
- Lưu face descriptors vào database
- Đồng bộ danh sách người dùng đã đăng ký
- Lấy thông tin user khi nhận diện

Đảm bảo C# backend đang chạy trước khi test các chức năng.

## 📝 Ghi chú

- Lần đầu chạy sẽ mất thời gian để download models (~100MB)
- Models được cache tại `~/.cache/torch/hub/checkpoints/`
- Cần ít nhất 3 frames để phát hiện liveness (eye blink)
- Đăng ký face cần 3 góc: center, left 45°, right 45°
