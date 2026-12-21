# Feature Specification: Facebook Login, liên kết và khôi phục

**Trạng thái:** Draft, **có điều kiện phát hành** theo SRS §1.3, §14.2, §16.2. **Nguồn:** FR-13,14,20,22,26; BR-11–13, BR-16; NFR-03–04; TC19–22, TC30, TC35. Nếu Meta chưa sẵn sàng, phát hành MVP bằng mật khẩu, tắt nút Facebook và hoãn ca thử được SRS §16.2 cho phép.

## User Scenarios & Testing

### US1 (P1) — Đăng nhập Facebook lần đầu và sau duyệt
Backend xác minh danh tính Facebook. ID mới tạo đúng một User role User, Pending + liên kết và không cấp JWT. Admin xác nhận người thân, duyệt Pending → Active; User đăng nhập lại. Pending/Locked không được cấp phiên.
**Độc lập kiểm chứng:** TC19–21, TC30.

### US2 (P1) — Liên kết tài khoản có mật khẩu
User Active có mật khẩu xác thực lại mật khẩu, liên kết Facebook ID chưa thuộc tài khoản khác. Giữ nguyên UserId và lịch sử; không gộp theo email/tên.
**Độc lập kiểm chứng:** TC22.

### US3 (P2) — Khôi phục Facebook-only
Khi mất Facebook, Admin cấp username và mật khẩu tạm cho User Facebook-only rồi có thể gỡ liên kết. Không được gỡ nếu chưa có mật khẩu; giữ nguyên UserId/công, tăng token_version khi gỡ.
**Độc lập kiểm chứng:** TC35.

## Functional Requirements

- **FB-01:** OAuth do backend khởi tạo với state ngẫu nhiên, ngắn hạn, gắn phiên, một lần; redirect URI allowlist, callback HTTPS (SRS §14.2).
- **FB-02:** Backend đổi code/xác minh token app_id, user_id, hạn/hiệu lực; chỉ lưu (provider,provider_user_id) và tên cần thiết, không lưu token/secret Facebook; JWT không nằm trong URL.
- **FB-03:** Callback trả mã một lần gắn bí mật phiên khởi tạo; complete trao đổi mã để trả JWT hoặc trạng thái Pending/Locked/kết quả link (SRS §13.1).
- **FB-04:** ID mới tạo User Pending role User + liên kết trong transaction; hai lượt đồng thời vẫn một tài khoản/liên kết. Không tự cấp Admin, không tự ghép email/tên (FR-13; BR-11–12).
- **FB-05:** User có mật khẩu Active xác thực lại trước link; mỗi User tối đa một Facebook; ID đã thuộc người khác bị từ chối (FR-14).
- **FB-06:** Admin chỉ duyệt Pending role User; tài khoản sau duyệt phải đăng nhập lại; audit cùng transaction (FR-20,27).
- **FB-07:** Admin cấp username + mật khẩu tạm cho Facebook-only trước unlink; unlink khi không có mật khẩu trả 409; giữ nguyên công và tăng token_version (FR-22,26).
- **FB-08:** Client chỉ hiện nút Facebook/link khi cấu hình, thử nghiệm và phát hành thật; dùng trình duyệt hệ thống, không đưa JWT vào URL (§14.2).

## Edge Cases

Hủy OAuth, state/mã dùng lại, token sai app/hết hạn, hai request cùng ID, ID đã gắn người khác, Pending bị khóa rồi mở lại vẫn Pending, server khởi động lại mất cache ngắn hạn, Facebook-only reset username trùng, unlink khi chưa có password, Meta app còn chế độ Development.

## Key Entities

`user_external_logins`: id/user_id/provider/provider_user_id/created_at; unique (provider,provider_user_id) và (user_id,provider). `users` có username/hash nullable cho Facebook-only. OAuth state/mã ngắn hạn ở cache, không thêm bảng nghiệp vụ ngoài MVP.

## Measurable Outcomes

TC19–22, TC30, TC35 đạt với cấu hình Meta thực tế trước khi bật; không có JWT trong URL, Pending/Locked không có JWT, hai lượt đồng thời chỉ một User. Nếu chưa sẵn sàng, ghi quyết định hoãn và tắt nút; cần làm rõ TC35 vì §16.2 không liệt kê ca này trong các TC được hoãn.

## Dependencies, Assumptions & Clarifications

Phụ thuộc [001](../001-authentication/spec.md), [002](../002-employee-management/spec.md) và dữ liệu công [003](../003-attendance/spec.md) để chứng minh giữ lịch sử. Xác nhận §1.5 về Pending/recovery Facebook-only; cần Meta App ID/Secret, callback, tester/release, privacy policy và data deletion theo §14.2. Không coi các cấu hình này đã sẵn sàng.
