"""Assemble/stage only the approved C1 package after the real Unity checks pass."""
from pathlib import Path
import subprocess,shutil,sys,xml.etree.ElementTree as ET,json
root=Path(__file__).resolve().parents[2];worker=Path(sys.argv[1]);review='Docs/Reviews/C1_Unity_20261026'
assert 'map1-boot-investigation-20261023' in str(worker)
for name in ['c1-ready','pack-world-unit','thinh-final']:
    result=ET.parse(root/review/(name+'.xml')).getroot()
    assert result.attrib['result']=='Passed',(name,result.attrib)
def copy(src,dst):
    dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dst)
names=['c1-trip','c1-down','c1-kneel','c1-up','c1-on']
for name in names:copy(worker/'Logs/Map02Presentation_20261022'/(name+'.png'),root/review/(name+'.png'))
for name in ['C1_v4_Unity_1080p60.mp4','C1_v4_Unity_1080p60.mp4.info.txt','C1_v4_Unity_1080p60.mp4.contacts.csv']:
    copy(worker/review/name,root/review/name)
copy(worker/'Logs/Map02Presentation_20261022/c1-continuity.txt',root/review/'c1-continuity.txt')
report=root/review/'KET_QUA.md';text=report.read_text(encoding='utf-8')
text=text.replace('Đang cập nhật theo `thinh-final.xml`.','`thinh-final.xml`: **7/7 đạt** (pose/C1/arrival). Sau khi kiểm thêm hình và sửa kích thước/tâm ba lô: `pack-world-unit.xml` **3/3 đạt**, `c1-ready.xml` **3/3 đạt**. Bảy ca Arrival, ba ca C1 và ba ca nguồn/đầu gối/ba lô là **13 ca riêng biệt** qua các lượt; không cộng lượt lặp thành số ca mới.')
text=text.replace('Ảnh và video Unity của bản cuối sẽ được lưu cùng báo cáo.','[Video Unity bản cuối](C1_v4_Unity_1080p60.mp4), [Nam đỡ Hùng](c1-kneel.png), [cùng đứng dậy](c1-up.png), [đeo lại ba lô](c1-on.png). Lỗi ba lô 7 mm và lượt thử chỉ đổi cờ gây lệch tâm 130 m đều đã bỏ; bản cuối lấy snapshot bằng toàn bộ trọng số và bind pose trong world space, kiểm cả kích thước thật, vị trí sau lưng và đáy chạm sàn trong test.')
report.write_text(text,encoding='utf-8')
block='''

## C1 — tích hợp v4 ngày 26/10/2026

Người dùng đã yêu cầu đưa cảnh Nam đỡ Hùng vào game, commit/push thinh rồi merge dev. Hai prefab C1 giữ Nam 62 / Hùng 28 xương, mép cổ tay và chuyển động v4; không thay model gameplay hoặc scene. Ba lô theo thân/tay/sàn đúng giai đoạn, ẩn súng khi đỡ và trả mô hình/trang bị sau cảnh hoặc skip. Chỉnh riêng gối phải cho mặt sàn game, giữ thân/tay đã duyệt.

Bảy ca Arrival, ba ca C1 và ba ca nguồn/đầu gối/ba lô đã qua qua các lượt riêng; số liệu và kết quả sau merge ghi tại [báo cáo C1](../Reviews/C1_Unity_20261026/KET_QUA.md). [Video Unity](../Reviews/C1_Unity_20261026/C1_v4_Unity_1080p60.mp4), [nguồn Blender nén](../../SourceArt/Map02_C1_Unity_20261026/C1_Approved_v4.blend), [bàn giao mới nhất](C1_Animation_Latest_20261026.md).

Còn 5 cờ tự va chạm, 1 cờ nhịp xoay cẳng tay và nhịp buông nhanh của v4 đã duyệt. Không đánh dấu mọi lỗi mỹ thuật hoặc toàn bộ Ngày 1/Đêm 1 hoàn tất. Các việc dở ngoài C1 trong thư mục chính được giữ riêng.
'''
board='Docs/Handoff/Map02_Ngay1Dem1_KeHoachSua_2026-10-23.md'
base=subprocess.check_output(['git','show','473a7940:'+board],cwd=root).decode('utf-8')
(worker/board).write_text(base.replace('\n\n','\n\n**Cập nhật C1 mới nhất: xem mục tích hợp v4 cuối tài liệu và báo cáo kèm theo.**\n\n',1)+block,encoding='utf-8')
main_board=root/board
if '## C1 — tích hợp v4 ngày 26/10/2026' not in main_board.read_text(encoding='utf-8'):
    main_board.write_text(main_board.read_text(encoding='utf-8')+block,encoding='utf-8')
source_files=['C1_Approved_v4.blend','README.md','export_approved.py','archive_source.py','verify_archive.py','skin-color.json','source-receipt.json']
for name in source_files:copy(root/'SourceArt/Map02_C1_Unity_20261026'/name,worker/'SourceArt/Map02_C1_Unity_20261026'/name)
files=['KET_QUA.md','export.json','original-fingerprint.json','archive-fingerprint.json','c1-continuity.txt']
files+=['arrival-first.xml','source-direct.xml','source-ground.xml','contact-second.xml','thinh-final.xml','pack-final.xml','pack-fixed.xml','pack-world-unit.xml','c1-ready.xml']
files+=[name+'.png' for name in names]
files+=['C1_v4_Unity_1080p60.mp4','C1_v4_Unity_1080p60.mp4.info.txt','C1_v4_Unity_1080p60.mp4.contacts.csv']
for name in files:copy(root/review/name,worker/review/name)
handoff='Docs/Handoff/C1_Animation_Latest_20261026.md';copy(root/handoff,worker/handoff)
paths=['Assets/Resources/Map02ArrivalC1','Assets/Resources/Map02ArrivalC1.meta','Assets/_Project/Art/Map02ArrivalC1','Assets/_Project/Art/Map02ArrivalC1.meta']
for rel in ['Runtime/Map02Arrival.cs','Runtime/Map02Arrival.Misstep.cs','Runtime/Map02Arrival.ApprovedC1.cs','Runtime/Map02ArrivalC1Data.cs','Runtime/Map02ChapterDirector.cs','Editor/Map02ArrivalC1Import.cs','Tests/Map02ArrivalTests.cs','Tests/Map02ArrivalMisstepTests.cs','Tests/Map02ArrivalMisstepFilm.cs','Tests/Map02ApprovedC1Tests.cs']:
    path='Assets/_Project/Map01/'+rel;paths.append(path)
    if (worker/(path+'.meta')).exists():paths.append(path+'.meta')
paths += [board,handoff]+[review+'/'+name for name in files]+['SourceArt/Map02_C1_Unity_20261026/'+name for name in source_files]
subprocess.run(['git','add','--']+paths,cwd=worker,check=True)
subprocess.run(['git','diff','--cached','--check'],cwd=worker,check=True)
(root/review/'staged-paths.json').write_text(json.dumps(paths,indent=2))
print('C1_PACKAGE_STAGED',len(paths))
