# Tasks: Đợt công, ngày công và lịch sử

**Trạng thái:** Draft; chưa triển khai. **Đầu vào:** [spec.md](spec.md), [plan.md](plan.md).

## Phase 0 — Quyết định
- [ ] T001 Xác nhận §1.5: một công/ngày, daily_rate cố định, ý nghĩa chốt, end_date và không tự mở đợt.
- [ ] T002 Chốt contract current rỗng, DELETE lặp, close conflict và DTO ngày/tiền.

## Phase 1 — Dữ liệu/API
- [ ] T003 Sau 001, migration work_periods/attendances, unique/check/FK/index §10–11.
- [ ] T004 Tạo API current/tạo/chi tiết/lịch sử/GET attendances với owner từ phiên.
- [ ] T005 Tạo PUT/DELETE attendance idempotent, ngày Việt Nam và tổng server; xử lý race.
- [ ] T006 Tạo hủy Open rỗng và close expectedVersion có transaction/khóa/snapshot.
- [ ] T007 Bảo vệ Closed bất biến, 404/409 và route current trước id.

## Phase 2 — Client
- [ ] T008 Màn bắt đầu đợt, trang chính, lịch tháng, tổng toàn đợt.
- [ ] T009 Chấm hôm nay/ngày quá khứ, bỏ công xác nhận, trạng thái mạng và tải lại.
- [ ] T010 Chốt xác nhận/cảnh báo/version, hủy rỗng xác nhận, lịch sử chỉ đọc.

## Phase 3 — Kiểm chứng
- [ ] T011 Test API TC02–17: owner, 00:00, qua tháng, race ghi/chốt/hủy, version.
- [ ] T012 Test Client TC02–17 trên Web và thiết bị/giả lập; ghi bằng chứng.
