# 🎯 QR Scanner - Hệ thống Check-in GymMaster

## Giới thiệu

Ứng dụng QR Scanner độc lập cho phép nhân viên lễ tân quét mã QR trên thẻ hội viên để check-in vào phòng tập. Ứng dụng này chạy song song với gym-angular và chia sẻ dữ liệu qua LocalStorage.

## Cấu trúc thư mục

```
QrAngular/                          # Ứng dụng QR Scanner (độc lập)
├── src/
│   ├── app/
│   │   ├── qr-scanner/            # Component quét QR
│   │   │   ├── qr-scanner.component.ts
│   │   │   ├── qr-scanner.component.html
│   │   │   └── qr-scanner.component.css
│   │   ├── app.component.ts
│   │   ├── app.config.ts
│   │   └── app.routes.ts
│   ├── styles.css                 # Global styles
│   └── main.ts
├── init-test-data.html            # Trang khởi tạo dữ liệu test
├── QR_SCANNER_GUIDE.md            # Hướng dẫn chi tiết
└── README.md                      # File này
```

## Cài đặt

### 1. Cài đặt dependencies

```bash
cd QrAngular
npm install
```

### 2. Khởi động server

```bash
npm start
```

Server sẽ chạy tại: **http://localhost:4201**

> **Lưu ý:** QrAngular chạy trên port 4201 để tránh xung đột với gym-angular (port 4200)

## Sử dụng

### Bước 1: Khởi tạo dữ liệu test

Mở file `init-test-data.html` trong trình duyệt:

```
file:///path/to/QrAngular/init-test-data.html
```

Hoặc sử dụng Live Server trong VS Code.

Click nút **"Khởi tạo dữ liệu test"** để tạo 5 hội viên mẫu:

| ID | Tên | Gói tập | Trạng thái |
|----|-----|---------|------------|
| M001 | Nguyễn Văn A | Elite Pro | ✅ Active |
| M002 | Trần Thị B | Royal VIP | ✅ Active |
| M003 | Lê Văn C | Starter | ❌ Expired |
| M004 | Phạm Thị D | Day Pass | ✅ Active |
| M005 | Hoàng Văn E | Gói Tập Linh Hoạt | ✅ Active |

### Bước 2: Mở ứng dụng QR Scanner

Truy cập: **http://localhost:4201**

### Bước 3: Test check-in

**Cách 1: Nhập thủ công (Đang hoạt động)**

1. Nhập ID hội viên vào ô "Nhập ID hội viên"
2. Ví dụ: `M001`, `M002`, `M003`
3. Nhấn Enter hoặc click nút tìm kiếm
4. Xem kết quả

**Cách 2: Quét QR (Đang phát triển)**

1. Click nút "BẮT ĐẦU QUÉT"
2. Cho phép truy cập camera
3. Đưa mã QR vào khung hình
4. Hệ thống tự động xác thực

## Test Cases

### Test 1: Hội viên hợp lệ ✅

```
Nhập: M001
Kết quả: ✅ Success
Message: "Chào mừng bạn đến với GymMaster!"
Âm thanh: Beep cao (800Hz)
```

### Test 2: Hội viên VIP ✅

```
Nhập: M002
Kết quả: ✅ Success
Message: "Chào mừng bạn đến với GymMaster!"
```

### Test 3: Thẻ hết hạn ❌

```
Nhập: M003
Kết quả: ❌ Denied
Message: "Thẻ đã hết hạn"
Âm thanh: Beep thấp (200Hz)
```

### Test 4: Day Pass ✅

```
Nhập: M004
Kết quả: ✅ Success
Message: "Chào mừng bạn đến với GymMaster!"
```

### Test 5: ID không tồn tại ❌

```
Nhập: M999
Kết quả: ❌ Error
Message: "Không tìm thấy hội viên với ID: M999"
```

## Tính năng

### ✅ Đã hoàn thành

- ✅ Giao diện quét QR với animation
- ✅ Nhập ID thủ công
- ✅ Xác thực hội viên (ID, status, expiry date)
- ✅ Lịch sử check-in hôm nay
- ✅ Thống kê real-time (success/denied)
- ✅ Âm thanh thông báo (Web Audio API)
- ✅ Responsive design
- ✅ Dark theme UI

### 🔄 Đang phát triển

- 🔄 Tích hợp camera thật
- 🔄 Quét QR code thật (jsQR library)
- 🔄 Xác thực chữ ký QR

### ⏳ Kế hoạch

- ⏳ Export báo cáo check-in
- ⏳ Thống kê theo ngày/tuần/tháng
- ⏳ Biểu đồ check-in
- ⏳ Cảnh báo thẻ sắp hết hạn
- ⏳ Multi-device sync
- ⏳ Offline mode
- ⏳ Print check-in receipt
- ⏳ Face recognition

## Dữ liệu

### LocalStorage Keys

```javascript
// Hội viên (shared với gym-angular)
gym_members: Array<Member>

// Check-in records (QrAngular only)
gym_checkins: Array<CheckInRecord>
```

### Member Interface

```typescript
interface Member {
  id: string;              // M001, M002, ...
  fullName: string;        // Nguyễn Văn A
  email: string;
  phone: string;
  membershipType: string;  // Day Pass, Starter, Elite Pro, Royal VIP
  startDate: string;       // 2025-01-01
  endDate: string;         // 2025-12-31
  status: 'active' | 'expired' | 'suspended';
}
```

### CheckInRecord Interface

```typescript
interface CheckInRecord {
  id: string;              // CI1736928000000
  memberId: string;        // M001
  memberName: string;      // Nguyễn Văn A
  membershipType: string;  // Elite Pro
  checkInTime: string;     // 2025-01-15T08:30:00.000Z
  status: 'success' | 'denied';
  reason?: string;         // Thẻ đã hết hạn
}
```

## Luồng xử lý

```
1. Nhập ID hoặc Quét QR
   ↓
2. Tìm hội viên trong gym_members
   ↓
3. Kiểm tra trạng thái
   ├─ Suspended? → ❌ Từ chối
   ├─ Expired? → ❌ Từ chối
   └─ Active? → ✅ Cho phép
   ↓
4. Lưu check-in record
   ↓
5. Hiển thị kết quả
   ↓
6. Phát âm thanh
   ↓
7. Auto reset sau 3 giây
```

## Tích hợp với gym-angular

### Cách 1: Sử dụng dữ liệu từ gym-angular

1. Đảm bảo gym-angular đang chạy: `http://localhost:4200`
2. Vào Admin Panel: `http://localhost:4200/admin/members`
3. Thêm hội viên mới
4. Lưu ID hội viên
5. Mở QrAngular: `http://localhost:4201`
6. Nhập ID để check-in

### Cách 2: Sử dụng dữ liệu test

1. Mở `init-test-data.html`
2. Click "Khởi tạo dữ liệu test"
3. Mở QrAngular: `http://localhost:4201`
4. Test với ID: M001, M002, M003, M004, M005

## Troubleshooting

### Lỗi: Port 4201 đã được sử dụng

```bash
# Tìm process đang dùng port 4201
netstat -ano | findstr :4201

# Kill process (thay PID bằng số thực tế)
taskkill /PID <PID> /F

# Hoặc đổi port trong angular.json
"serve": {
  "options": {
    "port": 4202
  }
}
```

### Lỗi: Không tìm thấy hội viên

- Kiểm tra đã khởi tạo dữ liệu test chưa
- Mở DevTools → Application → LocalStorage
- Kiểm tra key `gym_members` có dữ liệu không
- Đảm bảo ID đúng format (M001, M002, ...)

### Lỗi: Camera không hoạt động

- Cho phép quyền camera trong browser
- Sử dụng HTTPS (camera chỉ hoạt động trên HTTPS)
- Hoặc dùng localhost
- Hiện tại chỉ hỗ trợ nhập thủ công

### Lỗi: Âm thanh không phát

- Kiểm tra volume browser
- Cho phép autoplay audio
- Thử click vào trang trước khi quét

## Tech Stack

- **Framework:** Angular 21
- **Language:** TypeScript
- **Styling:** CSS3 (Custom)
- **Icons:** Font Awesome 6
- **Storage:** LocalStorage (shared với gym-angular)
- **Audio:** Web Audio API
- **Build:** Angular CLI

## Scripts

```bash
# Development server
npm start                    # Chạy trên port 4201

# Build
npm run build               # Build production

# Watch mode
npm run watch               # Build với watch mode

# Test
npm test                    # Run unit tests
```

## Bảo mật

### Hiện tại

- ⚠️ Dữ liệu lưu trong LocalStorage (không an toàn)
- ⚠️ Không có authentication
- ⚠️ Không có encryption
- ⚠️ Shared storage với gym-angular

### Tương lai

- 🔒 JWT authentication
- 🔒 API backend
- 🔒 Database (PostgreSQL/MongoDB)
- 🔒 QR signature verification
- 🔒 HTTPS only
- 🔒 Role-based access control

## Đóng góp

Nếu bạn muốn đóng góp vào dự án:

1. Fork repository
2. Tạo branch mới: `git checkout -b feature/amazing-feature`
3. Commit changes: `git commit -m 'Add amazing feature'`
4. Push to branch: `git push origin feature/amazing-feature`
5. Tạo Pull Request

## Liên hệ

- **Email:** admin@gymmaster.vn
- **Phone:** 0988 123 456
- **Website:** https://gymmaster.vn

## License

Copyright © 2025 GymMaster. All rights reserved.

---

**Version:** 1.0.0  
**Created:** 15/01/2025  
**Status:** ✅ Ready for Testing  
**Port:** 4201
