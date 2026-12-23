# Feature Specification: Đợt công, ngày công và lịch sử

**Trạng thái:** Draft — giả định §1.5 đã được xác nhận cho backend. **Nguồn:** SRS §2, §4, §6, §8, §10–12; FR-02–09, FR-11–12, FR-24; BR-01–10, BR-15; NFR-01, NFR-06; TC02–17.

## User Scenarios & Testing

### US1 (P1) — Bắt đầu đợt
User Active nhập start_date không tương lai và daily_rate dương, VND nguyên. Chỉ một Open/User, start_date phải sau end_date của Closed gần nhất; đợt mới tổng 0. Nếu nhập sai và chưa có công, có thể hủy để tạo lại.
**Độc lập kiểm chứng:** TC02, TC10, TC15–16.

### US2 (P1) — Chấm và bỏ công
Bấm hôm nay một lần để ghi một công, hoặc chọn ngày từ start_date đến hôm nay. PUT lặp/hai thiết bị không tăng thêm. Bỏ một ngày trong Open sau xác nhận; DELETE lặp không giảm thêm. Client chờ server xác nhận và tải lại sau phản hồi không rõ.
**Độc lập kiểm chứng:** TC03–04, TC06–07, TC12, TC14.

### US3 (P1) — Xem tổng và chốt
Đếm tất cả attendance thuộc đợt, tổng tiền = số ngày × daily_rate cố định, không reset theo tháng. User xem ngày công cuối và xác nhận đã nhận đủ; chốt có expectedVersion, khóa transaction, lưu end_date/closed_day_count/closed_total/closed_at. Đợt Closed chỉ đọc.
**Độc lập kiểm chứng:** TC05, TC08–09, TC13, TC16.

### US4 (P2) — Lịch sử
User xem các đợt Closed và ngày công chi tiết của chính mình; không có thao tác sửa, xóa hoặc chốt lại.
**Độc lập kiểm chứng:** TC11, TC17.

## Functional Requirements

- **ATT-01:** Mọi đọc/ghi User suy chủ sở hữu từ phiên, không nhận UserId client làm quyền; Admin chỉ đọc qua API Admin riêng (BR-10).
- **ATT-02:** Ngày làm là ngày lịch Asia/Ho_Chi_Minh lưu date; timestamp kỹ thuật là timestamptz. Không trước start_date, sau hôm nay hoặc tự ghi khi mở app (BR-01,03–04).
- **ATT-03:** Một Open/User, đợt không chồng lấn; đợt mới sau end_date Closed gần nhất (BR-02).
- **ATT-04:** daily_rate VND nguyên dương, cố định; không có API sửa; tiền tính chính xác, không float, không theo tháng (BR-05–07).
- **ATT-05:** UNIQUE(work_period_id,work_date); PUT và DELETE lặp an toàn. Ghi/bỏ chỉ Open; tăng version khi dữ liệu đổi (BR-03,08; §11.3).
- **ATT-06:** Chốt cần ≥1 công và expectedVersion hiện tại; transaction có khóa, đếm/tính lại, end_date = ngày công lớn nhất, closed_at = thời điểm chốt, lưu snapshot và tăng version. Xung đột 409 (FR-08; BR-09).
- **ATT-07:** Chỉ hủy Open có 0 attendance trong transaction có khóa; đợt có công/Closed 409; không xóa lịch sử (FR-24; BR-15).
- **ATT-08:** Client trang chính ưu tiên tổng ngày, tổng tiền, nút chấm công; lịch tháng chỉ đổi hiển thị. Bỏ/chốt/hủy có xác nhận; chốt cảnh báo nếu hôm nay chưa chấm. Mất mạng không báo thành công giả (NFR-01,06; §2).
- **ATT-09:** Các API /api/periods theo SRS §12.1; ngày YYYY-MM-DD, tiền nguyên VND; 400/401/403/404/409/429 phù hợp.

## Edge Cases

Ghi gần 00:00 Việt Nam; 21 ngày qua 2 tháng; 2 thiết bị PUT cùng ngày; ghi/bỏ cùng lúc chốt; hai lần chốt với version cũ; hủy và ghi đồng thời; chốt hôm nay chưa ghi; đợt mới sau end_date nhưng trước closed_at; request truy cập đợt người khác nhận 404; mất phản hồi sau khi PUT thành công cần GET lại.

## Key Entities

`work_periods`: id/user_id/start_date/end_date/daily_rate/status/closed_day_count/closed_total/closed_at/created_at/version. `attendances`: id/work_period_id/work_date/created_at. SRS §10–11 quy định constraint và index.

## Measurable Outcomes

TC02–17 đạt ở API và giao diện liên quan; cùng ngày luôn tối đa một công; dữ liệu Closed không đổi; tổng qua tháng đúng 21 × 300.000 = 6.300.000; không lộ công User khác.

## Dependencies, Assumptions & Clarifications

Phụ thuộc [001](../001-authentication/spec.md) và migrations users. Xác nhận §1.5: một ngày = một công, daily_rate cố định, chốt = đã nhận đủ, end_date = ngày công cuối, không tự mở đợt. Chốt response khi current rỗng và DELETE lặp trước khi đóng contract.
