# Implementation Plan: Facebook Login, liên kết và khôi phục

**Trạng thái:** Draft/có điều kiện phát hành. **Nguồn:** [spec.md](spec.md), SRS §9, §11, §13.1, §14.2. **Phụ thuộc:** [001](../001-authentication/plan.md), [002](../002-employee-management/plan.md).

## Summary & Technical Context

Backend .NET 10 xác minh OAuth và cấp phiên; Client Expo/Web/PWA mở trình duyệt hệ thống. Meta App ID/Secret nằm ngoài Git, chỉ server giữ secret. Cache ngắn hạn cho state/mã một lần; restart yêu cầu đăng nhập lại.

## Data & Security Design

Migration user_external_logins theo SRS §9.2/§11.2. Tạo User Pending + link trong transaction, xử lý unique race. Không lưu Facebook access/refresh token. Start sinh state/secret phiên, mode login/link; link đòi phiên Active + xác thực lại mật khẩu. Callback HTTPS kiểm state, đổi code, xác minh token/app_id/user_id/hạn; trả mã một lần, không JWT trong URL. Complete xác minh mã + bí mật phiên, cấp JWT chỉ cho Active. Redirect URI allowlist. Unlink đòi tài khoản có mật khẩu; tăng token_version + audit.

## API & Client Contract

`POST /api/auth/facebook/start`, `GET /api/auth/facebook/callback`, `POST /api/auth/facebook/complete`; Admin `POST .../approve`, `POST .../reset-password` cho Facebook-only, `POST .../unlink-facebook`. Client đăng nhập/chờ duyệt/liên kết có cờ cấu hình; Admin duyệt/khôi phục. Không tự gộp tài khoản theo tên/email.

## Release Gate

Chỉ bật sau cấu hình và kiểm thử Meta thật, callback HTTPS, chế độ app/Tester, chính sách riêng tư và quy trình xóa dữ liệu. Nếu chưa đạt, tắt UI Facebook và hoãn TC19–22/TC30 theo §16.2; TC35 cũng không thể tuyên bố đạt nếu chưa triển khai recovery.

## Verification & Exit

TC19–22, TC30, TC35; kiểm thử state/code replay, token sai app/hết hạn, concurrent first login, ID trùng, Pending/Locked, unlink giữ công, không JWT URL, audit.

## Open Decisions

Xác nhận phát hành đợt đầu hay sau; §1.5 về Pending và recovery; cấu hình Meta thực tế.
