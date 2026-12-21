# Spec Kit cho DayPay

Spec Kit đã được khởi tạo tại gốc repo, dùng tích hợp Codex. Các lệnh nằm trong `.agents/skills/speckit-*/SKILL.md`; quy tắc dự án nằm ở `.specify/memory/constitution.md`.

## Cách dùng

Mở Codex tại thư mục gốc `DayPay`. Mỗi lần xử lý **một thay đổi có phạm vi rõ** và gọi lần lượt các skill trong chat:

1. `$speckit-specify` — mô tả kết quả cần đạt, dẫn chiếu mã FR/BR/NFR/TC trong SRS.
2. `$speckit-clarify` — giải quyết điểm chưa rõ, nhất là giả định mục 1.5.
3. `$speckit-plan` — thiết kế dựa trên mã hiện có và kiến trúc SRS.
4. `$speckit-checklist`, `$speckit-tasks`, `$speckit-analyze` — kiểm tra đặc tả và chia việc.
5. `$speckit-implement`, `$speckit-converge` — triển khai và đối chiếu kết quả.

Các skill chạy trong chat Codex, không phải lệnh PowerShell. Chúng tạo đặc tả và kế hoạch cho **thay đổi tiếp theo**; việc cài Spec Kit không tự triển khai DayPay.

## Nguồn đối chiếu

- `DayPay_SRS_v1_2.pdf`: yêu cầu sản phẩm chính; đặc biệt mục 1.3–1.5, 4–5, 8–16.
- `AGENTS.md`, `daypay-client/AGENTS.md`, `daypay-backend/AGENTS.md`: quy tắc triển khai.
- `daypay-backend/docs/decisions/`: ADR của template backend; kiểm tra tính phù hợp với SRS trước khi áp dụng.
- Mã hiện có: backend vẫn là scaffold với Todo/Weather/Identity mẫu; client chưa có ứng dụng DayPay hoàn chỉnh.

## Bắt đầu một tính năng

Ví dụ prompt cho bước đầu tiên:

`$speckit-specify Tạo một lát chức năng đăng nhập bằng mật khẩu cho DayPay dựa trên SRS v1.2. Chỉ mô tả hành vi của lát này, dẫn chiếu FR/BR/NFR/TC cụ thể, quyền User/Admin và các trạng thái tài khoản. Không coi Facebook Login là đã sẵn sàng. Nêu rõ các giả định mục 1.5 ảnh hưởng đến quyết định triển khai.`

Sau đó xem đặc tả được tạo và xác nhận các giả định cần thiết trước khi lập kế hoạch. Không yêu cầu agent tạo toàn bộ MVP trong một feature.

## Môi trường

CLI cài sẵn là `specify 1.0.6.dev0`; tích hợp `codex`; script khởi tạo chọn `py`. Kiểm tra cài đặt bằng `specify integration status`. Môi trường PowerShell hiện tại là 5.1, nên khi cần chạy script Spec Kit hãy dùng bản Python trong `.specify/scripts/python/`.
