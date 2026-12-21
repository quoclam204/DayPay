# Implementation Plan: Quản lý tài khoản User và Admin đọc dữ liệu

**Trạng thái:** Draft. **Nguồn:** [spec.md](spec.md), SRS §3, §9, §11, §13. **Phụ thuộc:** [001](../001-authentication/plan.md); đọc công cần [003](../003-attendance/plan.md).

## Summary & Technical Context

Dùng backend .NET 10/EF Core/PostgreSQL và một Client Expo/Web/PWA. API /api/admin tách chính sách Admin; không có API/Admin UI ghi công. Tái dùng auth/status/token_version từ 001.

## Data & Transaction Design

`admin_audit_logs`: UUID, actor_user_id, target_user_id, action, created_at; FK và index (target_user_id, created_at DESC). Bản ghi chỉ thêm. Tạo, duyệt, khóa, mở, reset, gỡ Facebook cập nhật tài khoản và audit trong cùng transaction; xử lý xung đột trạng thái/username. Lock lưu status_before_lock; unlock trả về đúng Pending hoặc Active. Dashboard đọc count/tổng toàn đợt Open từ backend.

## API & Client Contract

SRS §13.2: `GET /api/admin/dashboard`, `GET/POST /api/admin/users`, `GET /api/admin/users/{id}`, `POST .../approve|lock|unlock|reset-password|unlink-facebook`, `GET /api/admin/users/{id}/periods`, `GET /api/admin/users/{id}/periods/{periodId}`, `GET /api/admin/audit-logs`. 403 cho non-Admin/target Admin, 409 cho trạng thái xung đột, 400 dữ liệu sai. Mật khẩu tạm chỉ ở response create/reset. Client /admin có dashboard, danh sách/tìm/lọc/phân trang, chi tiết và xác nhận thao tác, xem công/audit chỉ đọc.

## Constitution Gates

Không tạo role Admin từ giao diện; không ghi công thay. Không lộ hash/version/token/audit nhạy cảm. Facebook endpoints chỉ hoạt động khi nhánh 004 sẵn sàng.

## Verification & Exit

Kiểm thử TC23–29, TC36–37; audit rollback, race, phân trang/tìm/lọc, bảo vệ target Admin và dữ liệu công bất biến. TC20/35 sau khi tích hợp 004.

## Open Decisions

Xác nhận quyền xem tiền §1.5, chọn cơ chế giữ audit ≥12 tháng và phạm vi UI Admin khi Facebook tắt.
