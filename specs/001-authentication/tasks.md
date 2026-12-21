# Tasks: Xác thực mật khẩu và phiên

**Trạng thái:** Draft; chưa triển khai. **Đầu vào:** [spec.md](spec.md), [plan.md](plan.md).

## Phase 0 — Quyết định
- [ ] T001 Chốt §1.5: thời hạn phiên, localStorage Web/PWA, hạn mật khẩu tạm; chốt Admin bootstrap và chuẩn hóa username.
- [ ] T002 Chốt contract login/me/change-password/logout/logout-all và phản hồi Pending/Locked/phiên tạm.

## Phase 1 — Backend nền tảng
- [ ] T003 Rà backend scaffold; tạo migration users và constraint §9.1/§11.2, không mất dữ liệu hiện có.
- [ ] T004 Tạo Admin ban đầu qua secret ngoài Git; PasswordHasher, chính sách mật khẩu và giới hạn thử.
- [ ] T005 Tạo login/me, JWT và middleware kiểm chữ ký/issuer/audience/role/status/token_version.
- [ ] T006 Tạo change-password, logout-all nguyên tử; logout một thiết bị không tăng token_version.

## Phase 2 — Client
- [ ] T007 Tạo khung route auth/user/admin, đăng nhập và màn đổi mật khẩu tạm.
- [ ] T008 Lưu/xóa JWT theo nền tảng, điều hướng theo role/status và xử lý 401/403/429.

## Phase 3 — Kiểm chứng
- [ ] T009 Kiểm thử API TC01,18,23,27,32–34 và bảo mật response/log.
- [ ] T010 Kiểm thử Client TC01,23,27,31–34 trên Web và nền tảng liên quan; ghi bằng chứng.
