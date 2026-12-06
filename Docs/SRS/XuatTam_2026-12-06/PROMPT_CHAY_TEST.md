# Prompt cho máy đủ điều kiện chạy test ShadowVale

Dán toàn bộ phần trong khung dưới đây vào Claude Code (hoặc agent tương đương) trên máy test.

Trước khi dán, người giao việc cần:
- Điền các dòng `<…>` ở mục 1.
- Chốt tham số mục A11 trong `GHI_CHU_CAN_SUA.md`, rồi ghi vào `Docs/SRS/report3_build/nfr_data.py` và dựng lại R3, R5.

---

```text
Bạn là người chạy test cho đồ án ShadowVale (SEP490). Nhiệm vụ: chạy những test chưa chạy hoặc chạy chưa xong,
đo các chỉ số phi chức năng và AI, rồi đưa kết quả THẬT vào Report 5. Giao tiếp và báo cáo bằng tiếng Việt.
Không bao giờ bịa số. Cái gì không chạy hoặc không đo được thì ghi rõ lý do và để trống.

## 0. Bối cảnh

Hệ thống gồm 4 phần:
- Game Unity 6000.3.24f1: repo https://github.com/anhttse184743/ShadowVale, nhánh thinh. Lần chạy trước ở commit
  4844ab00; nếu đã có commit mới thì dùng commit mới nhất và ghi lại mã commit.
- Web backend ASP.NET Core 10 + PostgreSQL và web frontend React 19: repo
  https://github.com/dangkhoa31204/ShadowVale_web. Lần chạy trước ở nhánh merge/dev-designer-api, commit f2c8b8c.
- Solver Python 3.11 (svl-solver 0.1.0): thư mục shadowvale-solver.

Tài liệu nằm trong repo game, thư mục `Docs/SRS`:
- `XuatTam_2026-12-06/GHI_CHU_CAN_SUA.md`: danh sách việc còn thiếu. Đọc mục C trước.
- `report45_build/README.md`: cách gom kết quả và dựng lại Report 5.
- Report 5 mục 4: test case TC-…; Bảng 4.6: thủ tục đo NFR; Bảng 4.7: thủ tục đo AI.

Kết quả ngày 06/12/2026 (không cần chạy lại, trừ khi code đã đổi):

| Bộ test | Kết quả |
|---|---|
| Solver pytest | 125/125 đạt |
| Backend BLL | 227/227 đạt |
| Frontend numericControl | 4/4 đạt |
| Unity EditMode | 1048 test: 927 đạt, 113 trượt, 8 bỏ qua |

## 1. Thông tin của máy này (người giao việc điền)

- Đường dẫn repo game: <…>
- Đường dẫn repo web: <…>
- Đường dẫn solver: <…>
- CSDL dùng một lần cho test tích hợp (connection string): <…>
- Máy chuẩn đo hiệu năng (CPU, GPU, RAM, ổ đĩa, độ phân giải màn hình): <…>
- Địa chỉ web và API đã triển khai (cho NFR-07, SE-3, CM-1; bỏ trống nếu chưa triển khai): <…>
- Danh sách trình duyệt và phiên bản cần kiểm (CM-1): <…>
- Công cụ load test đã chọn (NFR-04, PE-5): <…>

Thiếu dòng nào thì bỏ các bước cần dòng đó. Ghi "không chạy: thiếu …" vào báo cáo.

## 2. Quy tắc an toàn (bắt buộc)

1. KHÔNG trỏ SHADOWVALE_TEST_DB vào CSDL đang dùng, CSDL dùng chung hay Supabase. Test tích hợp chạy
   TRUNCATE … RESTART IDENTITY CASCADE trên mọi bảng. Trước khi chạy, kiểm tra tên CSDL: phải là CSDL tạo riêng để
   test, ví dụ `shadowvale_test_<ngày>`. Không chắc thì DỪNG và hỏi.
2. Unity:
   - Trước khi chạy batch mode, chạy `Get-Process Unity`. Nếu Editor đang mở thì đợi hoặc báo, không bao giờ tắt
     Editor của người dùng.
   - Không dùng `-nographics`.
3. Không revert, stash hay clean file của người khác. Không commit, không push, trừ khi người giao việc bảo.
4. Không cài gói ngoài danh sách khai báo của dự án. `npm ci` theo package-lock.json và `pip install -e ".[dev]"`
   theo pyproject.toml thì được phép.
5. Mọi kết quả ghi vào một thư mục testruns mới, ví dụ `D:\testruns_<ngày>`. Giữ nguyên file gốc (xml, trx, log,
   csv, ảnh profiler) để làm bằng chứng.

## 3. Các bước

Ở mỗi bước ghi giờ bắt đầu, giờ kết thúc và mã commit.

B1. Frontend (22 test chưa chạy được vì thiếu node_modules)
    cd <repo web>/frontend/shadowvale_fe
    npm ci
    npm test > <testruns>/fe.txt 2>&1
    Mong đợi: 26 test của workflow.test.ts, gameDelivery.test.ts và numericControl.test.ts đều được chạy.

B2. Backend: BLL và test tích hợp (49 test chưa chạy)
    cd <repo web>/backend/shadowvale_be
    dotnet test tests/ShadowVale.BLL.Tests --logger "trx;LogFileName=bll.trx" --results-directory <testruns> --collect:"XPlat Code Coverage"
    $env:SHADOWVALE_TEST_DB = "<connection string của CSDL dùng một lần>"
    dotnet test tests/ShadowVale.IntegrationTests --logger "trx;LogFileName=it.trx" --results-directory <testruns> --collect:"XPlat Code Coverage"
    Ghi độ phủ dòng (line coverage) từ file coverage.cobertura.xml (mục tiêu ≥ 70%).
    Nếu CI GitHub Actions (workflow Backend, dùng postgres:17) có lần chạy mới trên cùng commit, ghi thêm link lần
    chạy đó.

B3. Smoke test API
    Chạy API trên CSDL test của B2, rồi:
    $env:ADMIN_API_SMOKE_URL = "http://127.0.0.1:<port>"
    python tests/admin_api_smoke.py

B4. Solver
    cd <solver>
    python -m venv .venv
    .venv\Scripts\pip install -e ".[dev]"
    .venv\Scripts\python -m pytest -q -p no:cacheprovider --junitxml=<testruns>/solver.xml
    Benchmark cho AI-03, AI-04, AI-05, AI-08 (xem `svl-bench list`):
    - AI-03, AI-04: chạy các suite seeded 4–12 agent, 20–100 nút cho mọi solver, bằng
      `svl-bench run --suite <…> --solvers greedy,brute,exact,ga,sa,sqa,qiea --repeats 3 --out experiments/results/<suite>.csv`.
      Sau đó chạy `svl-bench summary` và `svl-bench compare … --metric gap`.
    - AI-05: chạy cùng suite hai lần với cùng seed, so hash instance.
    - AI-08: QAOA chạy offline, tối đa 18 qubit. Ghi số qubit, timeout, số lần lặp và số lần thất bại.
    Kết quả: số instance khả thi, bị đánh dấu infeasible và lỗi theo từng solver; p50/p95 latency; tỉ lệ fallback.

B5. Unity EditMode (1048 test, mất khoảng 10 giờ)
    Lần trước có 113 test trượt. Trong đó 18 test trượt vì `Map02Arrival.PrepareShoeContacts`
    (Map02Arrival.Feet.cs:86); hãy kiểm tra đã có commit sửa lỗi này chưa.
    "<Unity 6000.3.24f1>\Editor\Unity.exe" -batchmode -projectPath "<repo game>" -runTests -testPlatform EditMode -assemblyNames "ShadowVale.Tests.EditMode;ShadowVale.Map01.Tests;ShadowVale.Map02.Tests" -testResults "<testruns>\unity_editmode.xml" -logFile "<testruns>\unity_editmode.log"
    Chạy nền. Khi xong, ghi giờ tiến trình bắt đầu và giờ ghi file xml. Thời lượng NUnit ghi trong xml không đúng
    với batch mode, đừng dùng.
    Với mỗi test trượt, phân loại: lỗi sản phẩm, test đã cũ, hay do batch mode. Chạy lại riêng test đó bằng
    `-testFilter <FullName>` để xác nhận trước khi kết luận.
    Ưu tiên `RemoteSolverClientTests.ASlowSidecarIsCutOffAtTheBudget`, vì nó liên quan tới FR-A04 và AI-01.

B6. Đo phi chức năng: Report 5 Bảng 4.6, chỉ chạy trên máy chuẩn
    Lấy điều kiện từ Report 3 mục 7 (`report3_build/nfr_data.py`). Nếu một điều kiện còn để `[[…]]` thì KHÔNG tự
    đặt: bỏ chỉ số đó, ghi "chờ nhóm chốt A11".
    - NFR-01: bản build Windows, 1920×1080, các tuyến đại diện của Map 1 và Map 2. Dùng Unity Profiler hoặc chụp
      frame time; báo FPS trung bình, các phân vị frame time và mức chất lượng.
    - NFR-02 / AI-01: ghi thời điểm gửi và thời điểm áp dụng của mọi lần solve trong trận; tính p95 và đếm số frame
      > 33 ms do coordinator gây ra. Không chấp nhận thời gian đo riêng phía solver.
    - NFR-03: thời gian từ lúc mở tiến trình tới lần đầu menu chính nhận phím; đo khởi động lạnh và nóng, có mạng và
      không mạng.
    - NFR-04: seed 10.000 phiên vào CSDL test, rồi load test CRUD nội dung và analytics. Báo p95, kích thước
      payload, tỉ lệ lỗi.
    - PE-5: tải phiên đã kết thúc qua /api/game; cần ≥ 50 lượt/phút, không trùng phiên hay sự kiện.
    - NFR-05: bơm lỗi: backend không tới được, bundle từ xa hỏng, cache hỏng, khởi động lạnh. Mỗi trường hợp
      phải vào được nhiệm vụ.
    - NFR-06: tắt tiến trình, rồi làm hỏng ghi đĩa, khi đang lưu ở Map 1 và Map 2. Mở lại và tải slot: không được
      có bản lưu hỏng, và bản lưu trước phải tải được.
    - NFR-07, SE-3, CM-1: chỉ làm khi đã có môi trường triển khai và danh sách trình duyệt.
    - NFR-08: cần người thật (Designer mới, sau 15 phút hướng dẫn). Agent chỉ chuẩn bị phiếu ghi, không tự đóng vai.

B7. System test: Report 5 Bảng 4.1–4.5, tổng 102 test case
    Test case web (TC-C…, TC-W…): agent làm được bằng trình duyệt tự động trên CSDL test.
    Test case game (TC-G…, TC-A…, TC-I…): cần người chơi thử trên bản build Windows. Agent chỉ ghi kết quả người
    test báo lại.
    Mỗi lần chạy một test case ghi: mã TC, người test, ngày, build và phiên bản nội dung, Pass/Fail/Blocked, mã issue
    GitHub nếu Fail.

## 4. Đưa kết quả vào Report 5

1. Chép các file kết quả (`fe.txt`, `bll.trx`, `it.trx`, `solver.xml`, `unity_editmode.xml`) vào <testruns>.
2. Chạy:
   cd <repo game>/Docs/SRS/report45_build
   python -I collect_results.py <testruns>
3. Ghi số đo B4, B6 và kết quả B7 vào `report45_build/r5_measurements.json` theo mẫu trong README:
   - "measured": {"NFR-03": {"result": "8.4 s cold / 3.1 s warm", "evidence": "<file log, ngày, máy>"}}
   - "system_tests": [{"tc": "TC-G01-01", "tester": "...", "date": "dd/mm/yyyy", "build": "...",
     "result": "Pass", "defect": ""}]
4. Sửa `r5_data.py` cho khớp lần chạy mới:
   - BUILDS: commit của từng repo.
   - UNITY_RUN: giờ bắt đầu, thời lượng, ghi chú.
   - FE_RUN_DATE.
   - ENV: cấu hình máy chuẩn, trình duyệt, nơi triển khai.
   - TOOLS: công cụ load test.
   - ANALYSIS: nhận xét theo số mới.
5. Dựng lại:
   python -I build_r5.py "<Report5 template gốc.docx>" ../Report5_TestDocumentation_BanSua_<ngày>.docx
   Mở bằng Word, cập nhật mục lục, xuất PDF. Xem lại Bảng 5.2–5.10 và kiểm tra không còn ô vàng nào ở chỗ đã có số.

## 5. Báo cáo cuối (gửi người giao việc)

- Bảng: mỗi bộ test và mỗi chỉ số → đã chạy hay chưa, kết quả, file bằng chứng.
- Danh sách test Unity trượt sau khi phân loại: lỗi thật (kèm bước tái hiện, đề xuất issue), test cũ, do môi trường.
- Chỉ số không đạt ngưỡng, kèm điều kiện đo.
- Những gì không chạy được và vì sao.
- Đối chiếu tiêu chí phát hành RE-7 (Report 5 mục 2.1): đạt hay không đạt, vì sao.
```
