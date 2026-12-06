# Dựng lại Report 4 và Report 5

Nội dung nằm trong các file dữ liệu; script dựng chỉ sắp xếp lên template FLM của nhóm. Chữ `[[...]]` hiện tô vàng
trong docx: chỗ nhóm phải điền, chốt hoặc đo. Mã định danh theo `../ID_Registry.md` (ADR định nghĩa ở R4, TC ở R5).
Template gốc: `Report4_Software Design Document.docx`, `Report5_Software Test Documentation.docx` của nhóm.

## Report 4 – Software Design Document

```
python Docs/SRS/diagrams/r4_structure.py    # kiến trúc + 4 sơ đồ gói
python Docs/SRS/diagrams/r4_erd.py          # 3 ERD (23 bảng)
python Docs/SRS/diagrams/r4_classes.py      # 7 sơ đồ lớp
python Docs/SRS/diagrams/r4_sequences.py    # 8 sơ đồ tuần tự
cd Docs/SRS/report45_build
python -I build_r4.py "<Report4 template gốc.docx>" ../Report4_SoftwareDesign_BanSua_<ngày>.docx ../diagrams
```

- `r4_data.py`: thành phần, giao diện nội bộ, bảng route API, mô tả gói, ADR-01…07, mô tả 23 bảng, đặc tả lớp.
- Sơ đồ vẽ bằng `../diagrams/design_kit.py` (UML: gói, lớp, thực thể, tuần tự); ảnh lưu PNG bảng 64 màu cho nhẹ.
- Tên lớp, thao tác, mã HTTP lấy từ mã nguồn ngày 06/12/2026 (ShadowVale_web, Unity, shadowvale-solver).

## Report 5 – Software Test Documentation

```
cd Docs/SRS/report45_build
python -I collect_results.py "<thư mục testruns>"      # tạo r5_results.json từ kết quả test thật
python -I build_r5.py "<Report5 template gốc.docx>" ../Report5_TestDocumentation_BanSua_<ngày>.docx
```

- `r5_data.py`: phạm vi, chiến lược, công cụ, nhân sự, môi trường, mốc, ánh xạ FR → lớp test tự động.
- Test case FR sinh từ tiêu chí Given/When/Then của `../report3_build/fr_data.py` (sửa R3 thì dựng lại R5);
  NFR và AI lấy từ `nfr_data.py`, `ns_ai_data.py`.
- Thư mục testruns gồm:
  - `solver.xml`: `pytest --junitxml`
  - `bll.trx`: `dotnet test --logger trx` cho BLL.Tests
  - `it.trx`: `dotnet test --logger trx` cho IntegrationTests (không bắt buộc)
  - `fe.txt`: chép nguyên đầu ra `npm test`
  - `unity_editmode.xml`: Unity `-runTests -testPlatform EditMode -testResults`

  Thiếu file nào thì mục đó trong R5 là ô vàng hoặc ghi "Not run".
- Kết quả đo tay và kết quả system test để trong `r5_measurements.json` (tùy chọn), dạng:
  `{"measured": {"NFR-01": {"result": "...", "evidence": "..."}}, "system_tests": [{"tc": "TC-G01-01", "tester": "...",
  "date": "dd/mm/yyyy", "build": "...", "result": "Pass|Fail|Blocked", "defect": "#12"}]}`.
  Khi có file này, Bảng 5.7, 5.8 và 5.9 tự điền, và các dòng tương ứng ở Bảng 5.6 tự bỏ.
- Không chạy `ShadowVale.IntegrationTests` vào CSDL đang dùng: test TRUNCATE mọi bảng. Đặt `SHADOWVALE_TEST_DB`
  tới một CSDL dùng một lần.
- Hướng dẫn đầy đủ cho máy chạy test: `../XuatTam_2026-12-06/PROMPT_CHAY_TEST.md`.

Sau khi dựng, mở bằng Word và cập nhật mục lục (References → Update Table).
