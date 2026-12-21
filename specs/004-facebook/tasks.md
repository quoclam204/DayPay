# Tasks: Facebook Login, liên kết và khôi phục

**Trạng thái:** Draft/có điều kiện; chưa triển khai. **Đầu vào:** [spec.md](spec.md), [plan.md](plan.md).

## Phase 0 — Điều kiện
- [ ] T001 Xác nhận thời điểm phát hành Facebook và giả định §1.5 liên quan.
- [ ] T002 Chuẩn bị Meta App ID/Secret, callback HTTPS, Tester/release, privacy/data deletion; không đưa secret vào Git.

## Phase 1 — Backend
- [ ] T003 Sau 001/002, migration user_external_logins, unique/FK và kiểm tra Facebook-only.
- [ ] T004 OAuth start/callback/complete với state, secret phiên, mã một lần, cache ngắn hạn và allowlist.
- [ ] T005 Xác minh Meta token/app_id/user_id/hạn; tạo Pending + link trong transaction, xử lý race.
- [ ] T006 Link User Active có xác thực lại; approve Pending + audit.
- [ ] T007 Reset Facebook-only với username tạm và unlink có password, token_version + audit.

## Phase 2 — Client
- [ ] T008 Nút login/link theo cấu hình, trình duyệt hệ thống, callback và màn chờ duyệt.
- [ ] T009 Admin duyệt/recovery/unlink, lỗi trạng thái và xác nhận.

## Phase 3 — Kiểm chứng/phát hành
- [ ] T010 Kiểm thử TC19–22, TC30, TC35 cùng replay, race, sai app và không JWT URL.
- [ ] T011 Chỉ bật Facebook sau kiểm thử Meta thật; nếu chưa sẵn sàng, tắt nút và ghi ca thử hoãn theo §16.2.
