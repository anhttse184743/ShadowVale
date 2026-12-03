# Map 1 — cảnh tra hỏi Hùng v2 (02/12/2026)

Bản dựng Blender đã được duyệt ("Duyệt, đưa vào game", 02/12). Nguồn, video duyệt, báo cáo QA: `G:\game\Capstone\output\hung_tra_tan_20261202` (ngoài repo; `HUONG_DAN_DUYET_v2.md`).

## Thay đổi trong game

- **Intro giải cứu Map 1:** màn đấm lặp dựng bằng code được thay bằng màn diễn cặp đã duyệt, gồm 2 clip Humanoid:
  - `Assets/Resources/Rescue/Story/Hung_TraTan_v2.anim`
  - `Assets/Resources/Rescue/Story/Enemy_TraTan_v2.anim`

  Nguồn là `Art/Characters/Animations/RescueStory/TraTan_v2/*.fbx`.
- **Diễn biến:**
  1. Lính đi từ chốt gác tới trước mặt Hùng (đoạn đi bộ cũ).
  2. Lính túm cổ áo kéo Hùng lên và hỏi: "Nói! Đơn vị của mày ở đâu?".
  3. Lính tát má trái Hùng (giây 3.73 của clip). Đầu Hùng văng sang phải.
  4. Lính buông cổ áo, bước lệch sang trái, giữ vai Hùng, rồi đấm bụng (giây 6.70). Hùng gập người và ho.
  5. Lính lùi ra, vẩy tay và nói "Canh cho kỹ…" (giây 7.7).
  6. Hùng ngẩng lên nhìn (giây 10–11).
- **Âm thanh:** tiếng "thud" phát đúng 2 lần, đúng lúc chạm.
- **Vị trí:** lính đứng trên trục nhìn của Hùng. Hông lính ở frame đầu nằm 1.189 m trước gốc Hùng và 0.02 m sang trái Hùng, được hiệu chỉnh lúc chạy (`Map01RescueCinematic.InterrogationV2.cs`).
- **Đường lùi:** cả 4 chỗ đứng của lính trong clip phải có NavMesh và lối đi được từ chốt gác. Nếu không, hoặc nếu thiếu clip, cảnh tự quay về màn đấm cũ.
- **Đo tiếp xúc theo xương, so với bản duyệt:** `FaceContactError` = độ lệch khoảng cách lòng bàn tay → xương Head lúc tát (chuẩn 0.130 m); `RightBodyContactError` = đốt ngón → Spine lúc đấm (0.215 m); `ShoulderContactError` = tay trái → vai phải Hùng (0.148 m). Không đo bằng lưới bake vì ngoài Play Mode lưới không cập nhật.
- **Hiệu chỉnh cú đấm** (`SettlePunch`): lính trong game dùng rig gốc, nên quanh frame đấm (±0.25 s) cánh tay phải được kéo nhẹ để đốt ngón chạm đúng khoảng cách đã duyệt (trước 7.5 cm, sau 1.9 cm).
- **Đường đi bộ / gốc:** lính đi từ chốt gác tới điểm dưới hông ở frame đầu của clip; khi clip chạy, gốc transform đặt ở điểm đã hiệu chỉnh (sát gốc Hùng, vì clip giữ vị trí thân theo khung chung).
- **Rig Hùng** (`NPCs/Hung_Meshy/Hung_V119_model_va_clip.fbx`, giữ nguyên GUID và `.meta`) chuyển sang khớp giải phẫu:
  - **Dời tâm khớp:** đầu lên đáy sọ, khuỷu theo tỉ lệ 1.27, háng, gối, cổ chân căn giữa và đối xứng.
  - **Cắt xương thừa:** các xương đầu mút thò ra ngoài lưới được cắt bớt.
  - **Giữ nguyên:** mesh, UV, material, texture nhúng và trọng số skin.
  - **Take `Scene`** (dùng ở `Map02DayOneArt.asset`) được retarget theo hướng xương nên giữ nguyên dáng.
  - **Avatar:** skeleton trong `.meta` được làm mới từ file mới.

  Ảnh thử gập (gốc / sửa) nằm trong thư mục output.
- **Rig lính không đổi** (`lính rig.fbx`); clip lính dùng avatar riêng và retarget Humanoid. Đã có bản rig lính sửa giải phẫu (`Linh_GiaiPhau.fbx` trong output) nhưng **chưa thay**, vì model đó dùng cho mọi lính ở Map 1 và Tutorial.

## Cài lại / dựng lại

1. Blender (thư mục output, `scripts/`):
   - chạy `build_scene.py` (tỉ lệ đúng game: Hùng 1.0332, lính 1.0069 đo ở `patrol_0`);
   - chạy `export_for_unity.py`;
   - chép `unity/*.fbx` vào các vị trí ở trên.
2. Unity: `ShadowVale > Rescue > Install interrogation v2 (Blender review 02-12)`, hoặc chạy batch `ShadowVale.Map01.Editor.InterrogationV2Install.InstallBatch`. Bước này kiểm tra avatar hợp lệ và độ dài clip. `MeasureBatch` đo lại kích thước thật trong Map 1.
   - **Tay T-pose (03/12):** tư thế nghỉ Blender là A-pose (bắp tay chúc xuống khoảng 60°). Avatar Humanoid coi skeleton lưu trong `.meta` là T-pose, nên mọi clip cũ của Hùng (quỳ trói, đứng dậy khi cởi trói, đi khập khiễng ôm tay) bị lệch tay khoảng 60°: tay xoắn khi đi về, đứng dậy hỏng. `InterrogationV2Install.ArmsTPose` nâng hai tay ngang, duỗi thẳng trong skeleton của avatar model, và áp **y hệt** cho avatar clip `Hung_TraTan_v2`, nên cảnh tra hỏi giữ nguyên (tát 1.4 cm, đấm 1.9 cm, giữ vai 3.8 cm).
   - **Vì sao có các file `*_rest.fbx`:** Blender ghi tư thế mặc định của node theo frame đang diễn, và Unity dựng tư thế chuẩn của avatar từ đó. Không có file tư thế nghỉ thì avatar Hùng nhận tư thế quỳ làm "T-pose" và mọi animation lệch. Avatar model Hùng và avatar 2 clip đều lấy tư thế chuẩn từ các file `*_rest.fbx` trong `RescueStory/TraTan_v2/`.

## Kiểm tra

- **Nhanh (khoảng 1.5 phút, không cần Play Mode):** chạy batch `ShadowVale.Map01.Editor.InterrogationV2Install.VerifyBatch` (exit 0 = đạt). Bước này kiểm tra:
  - mọi clip trong controller của Hùng trên rig mới (đứng / đi / chạy / nói / quỳ bị trói / đứng dậy / đi khập khiễng / trúng đạn): thân, chân, và **tay so với chính model gốc của clip** (khuỷu lệch dưới 20°, bàn tay so với vai lệch dưới 0.3 chiều dài tay);
  - NavMesh cho 4 chỗ đứng của lính;
  - tát, đấm, giữ vai: mỗi điểm chạm lệch dưới 6 cm so với bản duyệt;
  - đầu hai người không chạm, lính không ngồi bệt, cổ tay trói luôn bắt chéo.

  Kết quả 02/12: đạt hết, với tát lệch 1.4 cm, đấm 1.9 cm, giữ vai 3.8 cm.
- **Play Mode:** test chưa chạy được trong batchmode, vì Unity treo ở bước nạp Main Menu trước khi test bắt đầu (chưa xác định nguyên nhân). Cần chạy trong Editor (Test Runner).

- `RescueDefianceTests.EnemyFirstPanThenNamAndDefiantLastWordsBeforeDeath`:
  - màn diễn cặp phải thật sự chạy (`PairedInterrogation`);
  - đúng 2 cú đánh;
  - sai số tiếp xúc ≤ 0.16 m;
  - súng luôn đeo sau lưng và không chạm Hùng;
  - cổ tay bắt chéo vẫn nằm trong cuộn dây;
  - lính khuỵu nhưng không ngồi bệt (hông > 0.45 m);
  - đúng thứ tự thoại.
- Kiểm tra giải phẫu và độ mượt bằng skill `.claude/skills/human-motion-rig-qa` (`blender_qa.py`, `smoothness.py`).
