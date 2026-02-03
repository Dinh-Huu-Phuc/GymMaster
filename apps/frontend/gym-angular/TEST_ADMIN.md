# 🧪 Test Admin Panel - Hướng dẫn nhanh

## 🚀 Bước 1: Khởi động server

```bash
cd gym-angular
npm start
```

Hoặc:

```bash
ng serve
```

Đợi server khởi động xong, bạn sẽ thấy:
```
✔ Browser application bundle generation complete.
Initial chunk files | Names         |  Raw size
...
✔ Compiled successfully.
```

## 🌐 Bước 2: Truy cập Admin Panel

Mở trình duyệt và truy cập:

### Option 1: Trực tiếp
```
http://localhost:4200/admin
```

### Option 2: Từ trang chủ
1. Vào: `http://localhost:4200`
2. Click vào link **"ADMIN PANEL"** (màu cyan) ở header
3. Hoặc thêm `/admin` vào URL

## 📋 Bước 3: Test Dashboard

### Kiểm tra các thành phần:

1. **Sidebar** (bên trái)
   - ✅ Logo "GYMMASTER ADMIN PANEL"
   - ✅ 10 menu items
   - ✅ Nút "Đăng xuất" ở dưới

2. **Header** (trên cùng)
   - ✅ Tiêu đề "Dashboard"
   - ✅ Search box
   - ✅ Icon notification với badge "5"
   - ✅ Admin profile

3. **Stats Cards** (4 cards)
   - ✅ Tổng hội viên: 2,547
   - ✅ Hội viên hoạt động: 2,103
   - ✅ Doanh thu tháng: 450.000.000đ
   - ✅ Lịch PT: 1,234

4. **Biểu đồ doanh thu**
   - ✅ 12 cột (T1-T12)
   - ✅ Hover để xem giá trị
   - ✅ Dropdown chọn năm

5. **Hoạt động gần đây**
   - ✅ 4 activities
   - ✅ Icon màu sắc khác nhau
   - ✅ Thời gian

6. **Quick Stats** (4 cards nhỏ)
   - ✅ 45 PT
   - ✅ 156 Sản phẩm
   - ✅ 892 Đơn hàng
   - ✅ 3.250.000.000đ tổng doanh thu

## 👥 Bước 4: Test Quản lý Hội viên

### 4.1. Truy cập trang Members
Click vào **"Quản lý Hội viên"** trong sidebar

Hoặc truy cập: `http://localhost:4200/admin/members`

### 4.2. Kiểm tra danh sách
- ✅ Thấy 3 hội viên mẫu
- ✅ Mỗi hội viên có avatar
- ✅ Hiển thị đầy đủ thông tin

### 4.3. Test Tìm kiếm
1. Gõ "Nguyễn" vào ô search
2. ✅ Chỉ hiện hội viên có tên "Nguyễn"
3. Xóa search
4. ✅ Hiện lại tất cả

### 4.4. Test Lọc theo Trạng thái
1. Chọn "Hoạt động" trong dropdown
2. ✅ Chỉ hiện 2 hội viên active
3. Chọn "Hết hạn"
4. ✅ Chỉ hiện 1 hội viên expired
5. Chọn "Tất cả"
6. ✅ Hiện lại tất cả

### 4.5. Test Lọc theo Gói tập
1. Chọn "Elite Pro"
2. ✅ Chỉ hiện hội viên gói Elite Pro
3. Chọn "Tất cả"
4. ✅ Hiện lại tất cả

### 4.6. Test Thêm hội viên mới
1. Click nút **"Thêm hội viên"**
2. ✅ Modal hiện ra
3. Điền thông tin:
   - Họ tên: `Phạm Văn D`
   - Email: `phamvand@gmail.com`
   - SĐT: `0934567890`
   - Gói tập: `Elite Pro`
4. Click **"Thêm hội viên"**
5. ✅ Modal đóng
6. ✅ Hội viên mới xuất hiện ở đầu danh sách
7. ✅ ID tự động: M004

### 4.7. Test Sửa hội viên
1. Click icon **Edit** (màu xanh) ở hội viên bất kỳ
2. ✅ Modal hiện ra với data hiện tại
3. Sửa tên thành: `Nguyễn Văn A (Updated)`
4. Click **"Cập nhật"**
5. ✅ Modal đóng
6. ✅ Tên đã được cập nhật trong table

### 4.8. Test Xóa hội viên
1. Click icon **Delete** (màu đỏ) ở hội viên vừa thêm
2. ✅ Confirm dialog hiện ra
3. Click **OK**
4. ✅ Hội viên biến mất khỏi danh sách

### 4.9. Test Xuất Excel
1. Click nút **"Xuất Excel"**
2. ✅ File CSV được download
3. ✅ Tên file: `members_2025-01-15.csv`
4. Mở file
5. ✅ Có đầy đủ dữ liệu

## 📱 Bước 5: Test Responsive

### Desktop (>1200px)
1. Mở full screen
2. ✅ Sidebar full width (280px)
3. ✅ Table hiển thị đầy đủ
4. ✅ Stats grid 4 columns

### Tablet (768px - 1200px)
1. Thu nhỏ cửa sổ
2. ✅ Sidebar vẫn hiển thị
3. ✅ Table có scroll ngang
4. ✅ Stats grid 2 columns

### Mobile (<768px)
1. Thu nhỏ hơn nữa
2. ✅ Sidebar chỉ hiện icon (70px)
3. ✅ Text trong sidebar ẩn
4. ✅ Table scroll ngang
5. ✅ Stats grid 1 column

## 🎨 Bước 6: Test UI/UX

### Hover Effects
1. Hover vào stat cards
   - ✅ Card nâng lên (translateY)
   - ✅ Border đổi màu primary

2. Hover vào menu items
   - ✅ Background sáng lên
   - ✅ Text đổi màu

3. Hover vào table rows
   - ✅ Background sáng lên

4. Hover vào buttons
   - ✅ Background đổi màu
   - ✅ Smooth transition

### Animations
1. ✅ Sidebar menu active có border trái
2. ✅ Modal fade in/out
3. ✅ Chart bars có animation
4. ✅ Activity items fade in

## 🔍 Bước 7: Test Navigation

### Sidebar Navigation
1. Click vào **"Dashboard"**
   - ✅ Chuyển đến `/admin/dashboard`
   - ✅ Menu item active

2. Click vào **"Quản lý Hội viên"**
   - ✅ Chuyển đến `/admin/members`
   - ✅ Menu item active

3. Click vào **"Đăng xuất"**
   - ✅ Chuyển về trang chủ `/`

### Header Navigation
1. Click vào logo
   - ✅ Không làm gì (có thể thêm link về dashboard)

2. Click vào admin profile
   - ✅ Không làm gì (có thể thêm dropdown menu)

## 💾 Bước 8: Test LocalStorage

### Kiểm tra dữ liệu
1. Mở DevTools (F12)
2. Vào tab **Application** > **Local Storage**
3. ✅ Thấy key `gym_members`
4. ✅ Data là JSON array
5. Thêm/Sửa/Xóa hội viên
6. ✅ LocalStorage tự động cập nhật

### Clear Data
1. Xóa `gym_members` trong LocalStorage
2. Refresh trang
3. ✅ 3 hội viên mẫu xuất hiện lại

## ✅ Checklist Tổng hợp

### Dashboard
- [ ] Sidebar hiển thị đúng
- [ ] Header hiển thị đúng
- [ ] 4 stat cards hiển thị số liệu
- [ ] Biểu đồ doanh thu hoạt động
- [ ] Hoạt động gần đây hiển thị
- [ ] Quick stats hiển thị
- [ ] Responsive trên mobile

### Members
- [ ] Danh sách hội viên hiển thị
- [ ] Search hoạt động
- [ ] Filter trạng thái hoạt động
- [ ] Filter gói tập hoạt động
- [ ] Thêm hội viên thành công
- [ ] Sửa hội viên thành công
- [ ] Xóa hội viên thành công
- [ ] Xuất Excel thành công
- [ ] Modal form hoạt động
- [ ] Responsive trên mobile

### Navigation
- [ ] Sidebar navigation hoạt động
- [ ] RouterLink active đúng
- [ ] Đăng xuất hoạt động
- [ ] URL routing đúng

### UI/UX
- [ ] Hover effects mượt mà
- [ ] Animations hoạt động
- [ ] Colors đúng design
- [ ] Icons hiển thị đúng
- [ ] Fonts đẹp

## 🐛 Nếu gặp lỗi

### Lỗi: Cannot find module
```bash
npm install
```

### Lỗi: Port already in use
```bash
ng serve --port 4201
```

### Lỗi: Styles không load
1. Check `styles.css` đã import chưa
2. Clear cache: Ctrl + Shift + R

### Lỗi: LocalStorage không lưu
1. Check browser settings
2. Disable private/incognito mode

## 📞 Hỗ trợ

Nếu gặp vấn đề:
1. Check console (F12) xem có lỗi không
2. Check network tab xem có request fail không
3. Liên hệ: admin@gymmaster.vn

---

**Happy Testing! 🎉**
