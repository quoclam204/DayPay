# Implementation Plan: Xác thực mật khẩu và phiên

**Trạng thái:** Draft. **Nguồn:** [spec.md](spec.md), SRS §9, §11, §13–14. **Phụ thuộc:** xác nhận giả định §1.5.

## Summary & Technical Context

Backend ASP.NET Core Web API .NET 10, EF Core/Npgsql/PostgreSQL; Client Expo/React Native/Web/PWA/TypeScript. Áp dụng phân lớp Api, Application, Domain, Infrastructure, Tests nhưng rà scaffold Todo/Identity trước khi tái dùng. Không coi Identity mặc định của template là hợp đồng DayPay.

## Data & Security Design

`users` theo SRS §9.1: UUID backend; username lowercase nullable/unique; password_hash nullable; role 1/2, status 0/1/2; status_before_lock; must_change_password; hạn mật khẩu tạm; token_version. Ràng buộc cặp username/hash, role/status, hạn tạm và Admin có mật khẩu theo §11.2. Bootstrap Admin qua secret một lần, không seed mật khẩu vào Git. Hash với PasswordHasher; request/response chỉ có trường cần thiết. Rate limit theo username + IP, không tiết lộ tài khoản tồn tại.

## API & Client Contract

`POST /api/auth/login`, `POST /api/auth/change-password`, `GET /api/auth/me`, `POST /api/auth/logout`, `POST /api/auth/logout-all` theo SRS §13.1. Trả 400 dữ liệu sai, 401 phiên sai, 403 thiếu quyền/phiên tạm vào nghiệp vụ, 429 giới hạn thử. Login trả role/status và loại phiên cần cho điều hướng; không trả password_hash/token_version. Client nhóm (auth)/(user)/(admin), /admin riêng. Native SecureStore; Web/PWA localStorage với CSP; xóa cache khi logout hoặc phiên vô hiệu.

## Constitution Gates

Backend quyết định quyền và trạng thái trên từng request. Admin không có công. Không refresh token, không đăng ký công khai, không secret trong log/Git. Mọi đổi API phải đồng bộ Client và kiểm thử.

## Verification & Exit

Kiểm thử contract và tích hợp TC01,18,23,27,31–34; kiểm tra khóa/reset/logout-all với token cũ và nhiều thiết bị; kiểm tra lỗi không lộ username, cache client, CSP Web. Chỉ hoàn tất khi các giả định liên quan được xác nhận và bằng chứng ghi lại.

## Open Decisions

Bootstrap Admin, chuẩn hóa username, 401/403 khi trạng thái đổi và toàn bộ giả định phiên §1.5.
