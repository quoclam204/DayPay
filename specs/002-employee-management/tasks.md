# Tasks: Quản lý tài khoản User và Admin đọc dữ liệu

**Trạng thái:** Draft; chưa triển khai. **Đầu vào:** [spec.md](spec.md), [plan.md](plan.md).

## Phase 0 — Quyết định
- [ ] T001 Xác nhận §1.5 về quyền Admin, Facebook-only recovery; chốt UI khi Facebook tắt.
- [ ] T002 Rà contract /api/admin §13.2 và chiến lược giữ audit ≥12 tháng.

## Phase 1 — Backend tài khoản
- [ ] T003 Sau 001, migration admin_audit_logs, FK/index và ràng buộc.
- [ ] T004 API tạo/danh sách/chi tiết User: username unique, mật khẩu tạm hiển thị một lần.
- [ ] T005 API lock/unlock/reset với status_before_lock, token_version, transaction và audit nguyên tử.
- [ ] T006 Sau 003, API dashboard và xem đợt/ngày công User chỉ đọc; lọc audit phân trang.

## Phase 2 — Client Admin
- [ ] T007 Route /admin, dashboard, danh sách/tìm/lọc/phân trang và chi tiết User.
- [ ] T008 Giao diện tạo, khóa/mở, reset có xác nhận; mật khẩu tạm không vào cache/log.
- [ ] T009 Giao diện xem công và audit chỉ đọc; không có nút ghi/chốt.

## Phase 3 — Kiểm chứng và Facebook
- [ ] T010 Kiểm thử TC23–29, TC36–37, gồm audit rollback và quyền target Admin.
- [ ] T011 Khi 004 sẵn sàng, bổ sung approve/recovery/unlink và TC20/35; không đánh dấu hoàn tất trước đó.
