# Dựng lại file Report 3 (SRS)

Nội dung R3 nằm trong các file `*_data.py` và `build_r3.py`; sơ đồ nằm ở `../diagrams/`.

```
python Docs/SRS/diagrams/uc_diagrams.py
python Docs/SRS/diagrams/activity_diagrams.py
python Docs/SRS/diagrams/state_diagrams.py
python Docs/SRS/diagrams/screen_flows.py
python Docs/SRS/diagrams/context_diagram.py
cd Docs/SRS/report3_build
python build_r3.py ../Report3_SRS_BanSua_<ngày>.docx ../diagrams
```

Cần `python-docx` và Pillow. Chữ trong `[[...]]` là chỗ nhóm phải điền, hiện tô vàng trong docx.
Mã định danh theo `../ID_Registry.md`: sửa registry trước, rồi sửa file dữ liệu.
