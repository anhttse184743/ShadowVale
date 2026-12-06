# Bản xuất tạm Report 1–5 ngày 06/12/2026: phần cần sửa, cần thống nhất và chưa test

**Trạng thái:** bản tạm để nhóm và giảng viên đọc góp ý. Chưa nộp và chưa commit.

**Chữ tô vàng:** trong file, chữ tô vàng là chỗ còn trống. Sau khi xuất, các file có tổng 179 ô vàng:
- R1: 21 ô
- R2: 24 ô
- R3: 49 ô
- R4: 16 ô
- R5: 69 ô

Phần lớn số ô này là ngày và tên người phụ trách trong bảng Record of Changes, cùng các ô kết quả test để trống.

| File | Trang | Nội dung |
|---|---|---|
| Report1_ProjectIntroduction_BanSua_2026-12-06 (.docx, .pdf) | 11 | Giới thiệu dự án |
| Report2_ProjectManagementPlan_BanSua_2026-12-06 | 16 | Kế hoạch quản lý dự án |
| Report3_SRS_BanSua_2026-12-06 | 60 | Đặc tả yêu cầu |
| Report4_SoftwareDesign_BanSua_2026-12-06 | 33 | Thiết kế (kiến trúc, CSDL, thiết kế chi tiết WF-01…05) |
| Report5_TestDocumentation_BanSua_2026-12-06 | 41 | Kế hoạch test, 102 test case, kết quả test tự động thật |

**Không sửa thẳng file docx.** Hãy sửa nguồn rồi dựng lại.
- Nguồn nằm trong `Docs/SRS/report12_build`, `report3_build` và `report45_build`; lệnh dựng ghi trong README của từng thư mục.
- Mã định danh (BR, FR, UC, ADR, TC…) theo `Docs/SRS/ID_Registry.md`. Sửa registry trước, rồi mới sửa file dữ liệu.

---

## A. Cần thống nhất (nhóm hoặc giảng viên phải quyết)

Đây là các quyết định. Chừng nào chưa chốt thì không ai điền thay được.

| # | Vấn đề | Đang nằm ở | Ai quyết | Quyết xong thì sửa gì |
|---|---|---|---|---|
| A1 | Góc nhìn: proposal ghi 2.5D isometric, bản build dùng camera góc ba (third-person) | R1 5.5; R3 1.1, 8; R4 ADR-01 | Giảng viên | Ghi quyết định và ngày vào R3 mục 8, đổi trạng thái ADR-01 |
| A2 | Backend: proposal ghi Python FastAPI, code dùng ASP.NET Core + EF Core | R3 8; R4 ADR-02 | Giảng viên | Như A1, với ADR-02 |
| A3 | Có giữ Safe Camp và trao đổi (trader) không. FR-G08 đang để "Must [pending]" | R1 5.5; R2 1.1; R3 1.1, BR, 4.2.2, 4.3.1, 5.1 | Giảng viên + nhóm | Giữ: bỏ chữ "pending" ở mọi chỗ. Bỏ: rút FR-G08, UC liên quan, UI-19 và bộ test TC-G08 |
| A4 | Số lớp vũ khí trong phạm vi | R1 5.5; R3 1.1, 8 | Giảng viên | R1 FE-01, R3 mục 8 |
| A5 | Bỏ tabu search (có trong proposal, solver không cài) | R1 FE-06; R2 1.1; R3 1.1 | Giảng viên | Xoá ghi chú vàng ở 3 chỗ |
| A6 | Ranh giới hệ thống: solver Python nằm trong hay ngoài hệ thống trên Context diagram | R1 5.3 | Nhóm + giảng viên | R1 5.3, R3 1.3/6.1 |
| A7 | Admin có được soạn, validate, submit nội dung không. API hiện cho phép, màn hình chỉ dành cho Designer | R3 4.3.6, 5.3 | Nhóm | Điền Yes hoặc gạch ngang vào 3 ô [decide]. Nếu bỏ quyền: sửa backend |
| A8 | Frontend không dùng refresh token: khi gặp 401, axiosClient xoá phiên chứ không gọi `/api/auth/refresh` | R4 Bảng 1.2; R3 FR-W08 | Nhóm (TaiND) | Thêm refresh vào axiosClient, hoặc ghi rõ FR-W08 chỉ là hợp đồng của backend |
| A9 | Khi không đủ nút ứng viên cho cả tiểu đội thì lính làm gì | R3 4.6.2; R5 TC-A04-07 | Nhóm (AnhTT) | R3 4.6.2 và kết quả mong đợi của TC-A04-07 |
| A10 | Ngân sách solve cấu hình (ms) và tỉ lệ fallback tối đa (nếu đặt) | R3 4.6.1; R5 TC-AI07-01, Bảng 5.9 | Nhóm (AnhTT, ThinhNC) | R3 4.6.1, R5 |
| A11 | Tham số điều kiện đo NFR: thời gian warm-up và đo, kích thước tiểu đội và số nút, số lần chạy, mức đồng thời, số lần thử NFR-05/06, cửa sổ và chu kỳ health check, số người tham gia NFR-08 | R3 mục 7; R5 Bảng 4.6 | Nhóm | R3 `nfr_data.py` (R5 tự lấy theo) |
| A12 | Dung sai cho phép (FR-G14.2, tỉ lệ rơi đồ) và tầm takedown (BR-20, mét) | R3 BR-20, 4.3.1; R5 TC-G14-02 | Nhóm (KhoaND) | R3 `build_r3.py` BR-20, `fr_data.py` |
| A13 | Ngưỡng 20% ở mục theo dõi tiến độ | R2 7.1 | Nhóm | R2 |
| A14 | Danh sách công cụ AI thực sự đã dùng và chính sách; kiểm tra quy định của nơi đăng bài báo | R2 6.3, 8.1, 8.2; mục khai báo AI của mọi report | Nhóm + giảng viên | R2 mục 8, khai báo ở R1–R5 |
| A15 | Công cụ load test cho NFR-04 và PE-5 (k6, JMeter…) | R5 Bảng 2.1, 2.3 | Nhóm (TaiND) | R5 `r5_data.py` |
| A16 | Gộp UC-30 với UC-31 hay giữ riêng | ID_Registry mục 12 | Nhóm | Registry, rồi R3 |
| A17 | Hosting của web, API và CSDL khi triển khai (CI có ghi chú không trỏ test vào Supabase) | R5 Bảng 3.2 | Nhóm (TaiND) | R5 |

Mọi quyết định của giảng viên cần ghi vào biên bản họp. R3 mục 3 có ô [minutes reference] và R2 7.2 có ô "Record the supervisor's decisions" để dẫn nguồn.

## B. Cần điền (không phải quyết, chỉ cần thông tin)

- **Record of Changes:** ngày và người phụ trách. R1 8 dòng, R2 8, R3 10 (bảng nằm trong phần thân), R4 6, R5 5.
- **Khai báo AI** cuối mỗi report: tên, ngày, và các lần dùng AI ở bản trước.
- **R3 mục 3:** số hiệu biên bản họp ([minutes reference]).
- **R5 Bảng 3.2:** cấu hình máy chuẩn để đo hiệu năng (CPU, GPU, RAM, ổ đĩa), phiên bản trình duyệt hỗ trợ (CM-1), nơi triển khai.
- **R5 mục 2.1:** độ phủ code (coverage) khi đã đo.

## C. Chưa test hoặc chưa đo

Kết quả đã có là kết quả chạy thật trên máy này ngày 06/12/2026, ghi ở R5 mục 5.

| Hạng mục | Trạng thái | Vì sao | Cần gì để chạy |
|---|---|---|---|
| Solver pytest (125 test) | ✅ 125/125 đạt | — | — |
| Backend BLL xUnit (227 test) | ✅ 227/227 đạt | — | — |
| Frontend: numericControl.test.ts (4 test) | ✅ 4/4 đạt | — | — |
| Frontend: workflow.test.ts (16) và gameDelivery.test.ts (6) | ⛔ Không chạy được | Máy chưa có `node_modules`, thiếu gói `ajv` | `npm ci`, rồi `npm test` |
| Backend IntegrationTests (49 test) | ⛔ Không chạy | Test TRUNCATE toàn bộ bảng của CSDL nó trỏ tới; máy này không có CSDL dùng một lần | PostgreSQL riêng, đặt `SHADOWVALE_TEST_DB`; hoặc lấy kết quả CI (postgres:17) |
| Unity EditMode (1048 test) | ⚠️ Đã chạy: 927 đạt, 113 trượt, 8 bỏ qua | Xem C1 | Phân loại 113 test trượt |
| Độ phủ code (mục tiêu ≥ 70%) | ⛔ Chưa đo | — | `--collect:"XPlat Code Coverage"`; Unity Code Coverage |
| `admin_api_smoke.py` | ⛔ Chưa chạy | Cần API đang chạy | API trên CSDL test, `ADMIN_API_SMOKE_URL` |
| System test: 102 test case FR (R5 mục 4.1) | ⛔ Chưa chạy | Chưa tới vòng system test | Bản build Windows và web đã triển khai; ghi vào R5 Bảng 5.8 |
| NFR-01…08, PE-5, PE-6, SE-3, CM-1 (R5 Bảng 4.6) | ⛔ Chưa đo | Cần máy chuẩn, bộ dữ liệu 10.000 phiên, môi trường triển khai, và tham số ở A11 | Xem prompt `PROMPT_CHAY_TEST.md` |
| AI-01…08 (R5 Bảng 4.7) | ⚠️ Mới có bằng chứng pytest trên instance test cho AI-03/04/05; chưa chạy benchmark trên bộ seeded đầy đủ | — | Chạy công cụ bench của solver |
| Playtest ≥ 5 người, nghiệm thu với giảng viên | ⛔ Chưa làm | Theo lịch là tuần 14 (07–13/12) | — |

### C1. Unity: 113 test trượt (R5 Bảng 5.5a và 5.10)

- **18 test** trượt vì cùng một ngoại lệ: `Map02Arrival.PrepareShoeContacts` ném "Sequence contains no elements" (`Map02Arrival.Feet.cs:86`) khi Map 2 tải sau cảnh thuyền cập bến. Một phiên Claude riêng đang tìm nguyên nhân và sửa. Có thể dữ liệu tiếp đất đã bake bị cũ: `SkinContactTests` báo "Bake the ground contacts again".
- **22 test** là loại quay video hoặc đo tư thế để duyệt (Record, Capture, Review…), không kiểm một yêu cầu.
- **73 test** còn lại cần phân loại từng cái: lỗi sản phẩm, test đã cũ, hay do chạy ở batch mode.
- **`RemoteSolverClientTests.ASlowSidecarIsCutOffAtTheBudget` trượt.** Đây là test cắt timeout solver mà FR-A04 và AI-01 dựa vào, nên phải xem trước khi đo độ trễ.
- Cả bộ chạy mất khoảng 9 giờ 46 phút, vì khoảng 480 test phải vào Play Mode. Lần sau chỉ nên chạy lại các lớp liên quan bằng `-testFilter`.

**Kết luận:** chưa đạt tiêu chí phát hành (R5 mục 2.1, RE-7), vì còn 113 test Unity trượt và chưa có kết quả system test.

## D. Đã sửa trong lần xuất này (để nhóm biết)

- **R2:** bảng công cụ và mục 2.2 sửa theo code.
  - Test tích hợp dùng WebApplicationFactory với CSDL dùng một lần, không dùng Testcontainers.
  - Web dùng React 19, React Router, axios, Tailwind, ajv; không có shadcn, React Query, Recharts.
  - PostgreSQL bản 18 trên máy dev, 17 trong CI.
- **R3:** viết phần mở đầu mục 4. Thêm mục 5.4 Application Messages (MSG01…MSG24, giữ từ rev 1.1), vì bản sửa trước có dùng mã MSG nhưng thiếu bảng.
- **R4:** nén hình (file còn 1,8 MB).
- **R5:** điền kết quả Unity thật.

## E. Report 6 và 7

- Hai file gốc vẫn là template trống, phải viết từ đầu.
- R6 (hạn 13/12): gói bàn giao, hướng dẫn cài đặt, hướng dẫn sử dụng theo WF-01…05, kèm ảnh màn hình thật.
- R7 (hạn 20/12): ghép R1–R6 bản cuối, thêm bìa, lời cảm ơn và bảng thuật ngữ. Nên làm sau khi đã giải quyết các ô ở mục A và B.
