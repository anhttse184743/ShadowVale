# Dựng lại bản sửa Report 1 và Report 2

Hai script sửa thẳng trên file docx gốc của nhóm (bản xuất từ Google Docs), nên bìa, mục lục, phông và định dạng bảng giữ nguyên. Đoạn và bảng mới được nhân bản từ đoạn/bảng có sẵn trong file gốc.

```powershell
cd Docs/SRS/report12_build
python build_r1.py "<Report1_Project Introduction.docx gốc>" ../Report1_ProjectIntroduction_BanSua_<ngày>.docx ../diagrams
python build_r2.py "<Report2_Project Management Plan.docx gốc>" ../Report2_ProjectManagementPlan_BanSua_<ngày>.docx
```

Sau khi dựng, mở file bằng Word và cập nhật mục lục (References → Update Table → Update entire table): script không tự đánh lại số trang.

- `docx_edit.py`: thư viện sửa docx. `[[...]]` thành chữ tô vàng (chỗ nhóm phải điền hoặc chốt), `**...**` in đậm. Trước khi lưu, `normalize()` sắp lại thứ tự thẻ theo schema OOXML; thiếu bước này Word sẽ treo ở hộp thoại "unreadable content".
- Nội dung (PB, OBJ, WF, FE, bảng kiểm soát thay đổi, chính sách AI) nằm ngay trong `build_r1.py` và `build_r2.py`; mã định danh lấy theo `Docs/SRS/ID_Registry.md`.
- Hình Context diagram lấy từ `Docs/SRS/diagrams/context.png` (nguồn `context_diagram.py`), cùng hình với Report 3.
- Danh sách solver và giới hạn QAOA 18 qubit đối chiếu với mã nguồn `shadowvale-solver` (`svl_solver/solvers/registry.py`, `qaoa.py`, `pyproject.toml`).
