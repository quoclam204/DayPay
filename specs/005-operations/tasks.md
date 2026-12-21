# Tasks: Vận hành, bảo mật triển khai và nghiệm thu MVP

**Trạng thái:** Draft; chưa triển khai. **Đầu vào:** [spec.md](spec.md), [plan.md](plan.md).

## Phase 0 — Quyết định
- [ ] T001 Xác nhận §1.5: backup/RPO, phiên Web/PWA, quyền Admin; quyết định Facebook phát hành hay hoãn.
- [ ] T002 Chốt nơi lưu backup riêng tư, khóa/người giữ khóa, lịch và tiêu chí restore.
- [ ] T003 Chốt môi trường, endpoint và cách đo NFR-02 với 5 người đồng thời.

## Phase 1 — Cấu hình vận hành
- [ ] T004 Cấu hình HTTPS, CORS Web origins, CSP; kiểm tra không lộ secret/log nhạy cảm.
- [ ] T005 Cấu hình migration kiểm soát, deployment Web/API/DB theo §14.2; kiểm tra quota/cold start.
- [ ] T006 Thiết lập backup hằng ngày, mã hóa, giữ ≥14 bản và theo dõi kết quả.
- [ ] T007 Thử restore trên DB thử nghiệm, kiểm tra dữ liệu và RPO ≤24 giờ; lên lịch thử mỗi quý.
- [ ] T008 Xác nhận audit giữ ≥12 tháng, chỉ thêm và rollback khi ghi thất bại.

## Phase 2 — Nghiệm thu
- [ ] T009 Chạy TC01–18 trên API/UI, gồm hai thiết bị và 00:00 Việt Nam.
- [ ] T010 Chạy TC23–29, TC31–37; TC35 nếu Facebook phát hành.
- [ ] T011 Nếu Facebook phát hành, chạy TC19–22, TC30 và kiểm tra Meta thật; nếu hoãn, ghi đúng các TC theo §16.2 và tắt nút.
- [ ] T012 Kiểm tra Web/Android/Safari iOS dùng chung dữ liệu; UX NFR-01, mất mạng NFR-06.
- [ ] T013 Đo NFR-02, tổng hợp bằng chứng NFR-01–09 và điều kiện §16.2; chỉ báo hoàn tất khi đạt.
