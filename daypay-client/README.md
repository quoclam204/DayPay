# DayPay frontend

Frontend React Native, Expo Router, TypeScript và React Native Web cho User và Admin. Ngày công, tổng tiền và quyền truy cập luôn lấy từ backend.

## Chạy ứng dụng

```powershell
cd daypay-client
Copy-Item .env.example .env
npm install
npm run web
```

Sửa `EXPO_PUBLIC_API_URL` trong `.env` thành địa chỉ backend. Trên trình duyệt máy phát triển, dùng `http://localhost:<cổng backend>`. Trên thiết bị thật, dùng địa chỉ HTTPS truy cập được từ thiết bị; `localhost` của điện thoại không trỏ đến máy phát triển. Backend phải cho phép origin của trang Web trong `Cors:AllowedOrigins`.

Các lệnh khác: `npm run android`, `npm run ios`, `npm run typecheck`, `npm run export:web`, `npm run test:web`. Bài kiểm tra Web tự build và dùng API giả lập trên `127.0.0.1:4173`; cần Chrome cài tại đường dẫn chuẩn trên Windows. Bản Web xuất ra `dist/`; máy chủ cần trả `index.html` cho các đường dẫn ứng dụng để liên kết trực tiếp tới màn chi tiết hoạt động.

## Cấu hình Facebook

Nút Facebook mặc định tắt. Chỉ đặt `EXPO_PUBLIC_FACEBOOK_ENABLED=true` khi backend đã cấu hình Meta, HTTPS callback, `Facebook:ClientCompleteUrl` trỏ tới `<origin>/facebook-complete`, allowlist redirect và đã kiểm thử OAuth thực tế. Luồng Facebook trong frontend hiện dành cho Web/PWA; ứng dụng native không hiển thị nút này. Mã OAuth dùng một lần đi trong URL, JWT không đi trong URL.

## PWA và bảo mật

`public/manifest.webmanifest` và service worker chỉ lưu vỏ ứng dụng, không cache API hay dữ liệu công. Web lưu JWT trong localStorage theo SRS; native dùng SecureStore. Khi triển khai Web, cấu hình CSP trên máy chủ cho `script-src 'self'`, `connect-src` gồm origin API, và chính sách style phù hợp với React Native Web. Dùng HTTPS cho frontend và API. Không đưa giá trị bí mật vào biến `EXPO_PUBLIC_*` vì chúng được nhúng trong bundle.

## Đối chiếu yêu cầu

- User: đăng nhập, đổi mật khẩu tạm, mở đợt, chấm/bỏ công, tổng toàn đợt, chốt theo version, hủy đợt rỗng, lịch sử và tài khoản (SRS FR-01–12, FR-24–25; TC01–17, TC31–34).
- Admin: dashboard, danh sách/tìm/lọc/phân trang, tạo/duyệt/khóa/mở/reset User, đọc công, nhật ký (FR-17–23, FR-27; TC23–29, TC36–37).
- Facebook Web chỉ bật theo cấu hình và kiểm chứng Meta (FR-13–14, FR-20, FR-26). Admin không có thao tác ghi công.

Chưa thể xác nhận các luồng end-to-end với backend/Meta hoặc trên Android/iOS nếu chưa có máy chủ, tài khoản và thiết bị tương ứng.
