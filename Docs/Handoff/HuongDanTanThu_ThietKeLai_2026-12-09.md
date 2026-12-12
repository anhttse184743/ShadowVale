# Hướng dẫn tân thủ — thiết kế lại theo Map 1 mới (Claude, 09/12/2026)

Trạng thái: **bản kế hoạch, chưa sửa file game nào**. Chờ giám đốc duyệt các mục ở §7.

## 1. Hiện trạng (đo ngày 09/12)

- **Cảnh `Map00_Tutorial` là bản chép Map 1 ngày 23/10** (`83f59d46`). Từ 05–06/12 Tài đổi Map 1: rừng ngập mặn,
  vùng ngập triều, hầm hạ 3,65 m (`23624a4c`), chòi mái lá trên nóc hầm (`0d5a9ddb`). Cảnh hướng dẫn không có các thứ này
  (41.275 so với 44.483 vật thể trong test `TutorialPreservesTheOriginalTerrainShelterAndScenery`).
- **Test hướng dẫn: 32/38 đạt.** 6 test trượt:

  | Test | Lỗi | Loại |
  |---|---|---|
  | `TutorialPreservesTheOriginalTerrainShelterAndScenery` | cảnh chép Map 1 cũ | lỗi thật (dựng lại cảnh) |
  | `GameplayPosesAndSideBySideSizeReview` (dòng 127) | nòng AK của Hùng lệch hướng ngắm **54,4°** (ngưỡng < 3°) | lỗi thật, người chơi thấy |
  | `HungMatchesNamsStandingSizeAndGroundContact` (dòng 45) | Hùng cao bằng **95,3 %** Nam (ngưỡng 98–102 %) | lỗi thật |
  | `RecordStockStrikeBlackoutAndDragReveal` (dòng 97) | khuỷu trái lùi sau thân ở 0,62 s, vượt ngưỡng 0,00004 m | tư thế, nhỏ |
  | `FeetStayAboveDeckAndSlopingGroundThroughoutCapture` (dòng 301) | test bake lưới chân không tính scale 100x của V119 | test cũ |
  | `StartsAsHungWithLoadoutAndNoMapOneQuestOrSave` (dòng 52) | test đòi `AC_Player`, game dùng `Nam_ApprovedWalk_Override` từ 16/11 | test cũ |

- **Dò điểm bài học trên Map 1 mới** (`tutorial_layout.json`): cả 11 điểm vẫn trên đất đi được, các đoạn nối có đường
  NavMesh đủ và gần thẳng. Bài 3, 4, 5, bụi cây + lính bài dao, lính bắn nằm trong **vùng ngập triều** (nước 0,02 m). *Đính chính 10/12:* bãi ngập
  chỉ đổi **âm** bước chân (tiếng lõm bõm), không làm tiếng to hơn; hệ số **×1,45** (`Map01Mission.Noise.cs:47`) chỉ áp
  khi `IsWading` — lội sông (mặt đất thấp hơn `wadeBelowY` = −0,2 m), mà tuyến đường mòn không đi qua sông. Tuyến thẳng cũ đi xuyên rừng đước, cách đường mòn
  hộ tống Tài phát quang (`escortTrail`, 72 điểm) khoảng 9–11 m.
- **Ảnh cảnh bị bắt** (`Temp/TutorialFilm`, 9 khung): cảnh rừng cũ; tư thế dựng bằng IK trong code (`TutorialCapturePoses.cs`)
  nên cứng: chạy bị thương ngồi xổm quá sâu (07), va chạm Hùng co rúm, nhỏ hơn lính rõ (08), máu là các chấm đỏ tròn (06),
  khung 06 Hùng không đội mũ còn 07–09 có mũ (cần kiểm tra).
- Lính địch dùng bộ clip đã duyệt 02/12 (`63193216`). `PlayerHung.prefab` dùng model V119 + bộ clip của Nam qua override.

## 2. Ý đồ

Hướng dẫn = **nhiệm vụ cuối cùng của Hùng trước khi bị bắt**. Hùng nhận lệnh trinh sát bến cầu gỗ, đi đúng con đường mà
sang Map 1 Nam sẽ dìu anh về, hoàn thành nhiệm vụ thì sa bẫy. Mỗi thao tác được dạy đúng lúc nhiệm vụ cần nó; không còn
"điểm hướng dẫn tiếp theo" chung chung. Người chơi kết thúc hướng dẫn biết: di chuyển, khom, tiếng động, nấp, dao, súng,
nạp đạn, băng bó, ống nhòm, tương tác — và hiểu vì sao Nam phải đi cứu Hùng.

## 3. Chuỗi nhiệm vụ mới (tuyến 183 m, đi ngược `escortTrail` từ cửa hầm (−64,4; −77,4) ra cầu gỗ (−3; 87))

| # | Nhiệm vụ (dòng mục tiêu) | Mét | Dạy | Hoàn thành khi (kết quả thế giới, giữ luật cũ) |
|---|---|---|---|---|
| 0 | **Nhận lệnh** — gặp chỉ huy trong hầm | trong hầm | nhìn, đi, tương tác (F) | nói chuyện xong với chỉ huy |
| 1 | **Rời căn cứ** — lên dốc, theo đường mòn | 0–25 | đi, chạy nhanh (Shift), thể lực | tới mốc 25 m có chạy nhanh |
| 2 | **Vào vùng địch** — qua bãi ngập | 25–45 | khom (Ctrl), tiếng chân và vòng tiếng ồn (bãi ngập chỉ đổi âm bước; muốn bài "nước làm ồn hơn" phải thêm code, xem §1) | qua bãi ngập mà không gây tiếng vượt ngưỡng |
| 3 | **Chuẩn bị vũ khí** | ~47 | đổi AK (1) / dao (3) | đã cầm cả hai |
| 4 | **Chốt gác thứ nhất** — lính đứng chắn đường mòn | 62–78 | nấp bụi, ném đá dụ (tuỳ chọn), ám sát dao sau lưng | lính bị hạ im lặng |
| 5 | **Bị phát hiện** — lính thứ hai thấy Hùng | ~100 | ngắm, bắn, nạp đạn | lính bị hạ bằng súng + nạp xong |
| 6 | **Bị thương nhẹ** | ~110 | băng bó (H) | máu hồi |
| 7 | **Đầu cầu** — tổ 3 lính | 140–155 | thực hành tự do, chỗ nấp | cả tổ bị hạ |
| 8 | **Trinh sát hàng** | 183 (sàn cầu) | ống nhòm (giữ F) | quét đủ kiện hàng |
| 9 | **Rút về báo cáo** | quay lại | — | giẫm cành khô → cảnh bị bắt |

- Mỗi nhiệm vụ có 1 câu Hùng tự nói khi bắt đầu (chữ phụ đề; giọng đọc ghi ở §7), phím bấm vẫn hiện như hiện nay.
- Mục 2 biến vùng ngập triều thành bài học thay vì chướng ngại; bụi cây + lính mục 4 đặt trên **đất khô**.
- Dòng mục tiêu: `Nhiệm vụ: Trinh sát bến cầu gỗ — 4/9: Chốt gác thứ nhất`.
- Thua / thử lại: giữ cơ chế checkpoint từng bài hiện có (`TutorialDirector.RetryStep`).

## 4. Bố cục và công cụ (kế hoạch làm lại map ban đầu, giữ nguyên và làm trước)

Đây là phần "sửa bố cục map theo Map 1 mới" đã báo trước khi mở rộng sang thiết kế lại nhiệm vụ: dựng lại cảnh từ Map 1
mới, tuyến đi theo đường mòn hộ tống, xuất phát ở cửa hầm mới, mốc bài dao ra đất khô, sửa 6 test trượt. Chuỗi nhiệm vụ
(§3) và animation (§5) đặt lên trên nền này.

1. `TutorialSceneSetup` đọc `escortTrail` của Map 1 (đảo chiều) làm **tuyến gốc**; mốc nhiệm vụ lưu theo *mét dọc tuyến* +
   lệch ngang trong `tutorial_layout.json` (Tài sửa đường mòn thì hướng dẫn tự theo).
2. Hàng rào + vùng chặn NavMesh bám theo **đường gấp khúc** (±8 m), thay hình chữ nhật thẳng (`TutorialLinearLayout`).
3. Dựng lại cảnh bằng `ShadowVale/Tutorial/Tạo (hoặc làm lại) từ Map 1`; kiểm các thành phần Map 1 mới khi chép
   (`Map01ShallowWater` + mặt nạ triều, `Map01BunkerHold`, chòi, rương hậu cần, chỉ huy ta cạnh bàn nhiệm vụ). Logic nhiệm vụ
   Map 1 gỡ, cảnh vật giữ. Bake lại NavMesh + tactical graph riêng.
4. Test mới: mọi mốc cách tuyến ≤ 3 m; mốc mục 4 không trong vùng ngập; đi được cả tuyến theo thứ tự.

## 5. Animation

| Phần | Hiện trạng | Việc |
|---|---|---|
| Hùng chơi (đi, chạy, khom, AK, dao, ném, băng, ống nhòm) | bộ clip Nam qua `Nam_ApprovedWalk_Override` + `HungPlayerGrip` | **giữ clip đạt, sửa lỗi**: tỉ lệ Hùng = Nam; nòng lệch 54° khi ngắm; soát từng trạng thái bằng video |
| Ám sát dao (mục 4) | clip Nam + "bị hạ" của lính (02/12) | soát trên Hùng: tay–cổ lính, dao không xuyên |
| Gặp chỉ huy (mục 0) | chưa có | chỉ huy: đứng nói + chỉ bản đồ; Hùng: nghiêm, gật (mocap Mixamo) |
| Cảnh bị bắt (mục 9) | IK trong code, cứng | **làm lại trong Blender** trên nền mocap: vấp cành, giật mình, chạy ôm tay bị thương, bị báng súng, ngã ngồi, bị kéo; lính: phát hiện, đuổi, đập báng, túm kéo |
| Lính trong bài | bộ đã duyệt 02/12 | giữ |

Quy trình (NOI_QUY §4, §7 + luật animation): mocap đúng loại trước → bản .blend làm việc riêng trong
`D:\DO_AN_GAME\chuyen_dong\` → đo khớp / xuyên / trượt chân (`check_*.py`) → **video trong game tốc độ thật, 2 góc** →
giám đốc duyệt → mới cài vào game (chạy thử, sao lưu, sổ `NGUON_HIEN_HANH.md`). Không đổi model khi làm animation.

## 6. Thứ tự làm

1. **Bố cục + dựng lại cảnh** (§4) và sửa 2 test cũ → chạy 38 test.
2. **Chuỗi nhiệm vụ** (§3): `TutorialDirector` (bước 0 và 2 mới, dòng mục tiêu, câu thoại), test cho từng nhiệm vụ.
3. **Hùng chơi**: tỉ lệ + nòng súng + soát video từng trạng thái.
4. **Cảnh gặp chỉ huy** và **cảnh bị bắt** làm lại trong Blender → video duyệt → cài.
5. Video chơi trọn hướng dẫn → giám đốc duyệt → commit / đẩy.

Bước 1–3 không phụ thuộc animation mới; bước 4 dài nhất.

## 7. Cần giám đốc chọn

1. Có giọng đọc cho câu thoại của Hùng / chỉ huy không (dự án đã có bộ lồng tiếng Map 1), hay chỉ phụ đề?
2. Cảnh gặp chỉ huy: cắt cảnh ngắn (~15 s, không điều khiển) hay người chơi tự đi tới bấm F?
3. Cảnh bị bắt: giữ độ dài hiện tại (~20 s) hay rút ngắn?
4. Người làm animation: Claude tự làm trong Blender (như lính/chỉ huy địch 02/12) hay giao Codex?

## 8. Lính địch "vẫn nhựa" — soi video 10/12 (giám đốc: làm lại cả phim lẫn lính gác, cho tải thêm Mixamo)

Video soi (camera game + camera bên hông nền xám, 30 fps): `Logs/TutorialSoldiers/01-phim-bi-bat.mp4`, `02-linh-gac.mp4`
(quay bằng test tạm `Map01/Tests/ZzTutorialSoldierVideo.cs`, xoá khi xong việc).

**Phim bị bắt (24,9 s)** — lính trong phim chạy clip tay không rồi bị code bẻ tay (`TutorialCapturePoses.Rifle/Brace/Arm`):

| Giây | Lính | Đang dùng | Lỗi thấy trong video |
|---|---|---|---|
| 0–3,2 | lính phát hiện | `Enemy_Startled` + IK súng | giơ súng rồi đứng gần như đóng băng 3 s, không có nhịp hô "Đứng lại" |
| 3,2–7,2 | lính đuổi | `Enemy_Rifle_Run` (đã duyệt) | đạt; chỉ thiếu bước dừng lại trước khi bắn |
| 7,2–8,9 | lính bắn vào tay | `Breathing Idle` (tay không) + IK súng | đứng thẳng như tượng, phát bắn không có giật |
| 8–11,6 | lính chắn trên cầu | `Breathing Idle` + IK súng | đứng im 4 s; Hùng lao vào thì **nòng súng xuyên đầu Hùng** (10,7–11,5 s), lính không phản ứng va chạm |
| 12,7–16 | cú đập báng súng | `Brace` + IK súng trên idle | gối khuỵu cứng, tay giơ súng thẳng đứng như cầm gậy, không lấy đà bằng hông |
| 17–24 | 2 lính kéo Hùng | `unarmedWalk` + IK tay vào tay Hùng | bước đi đều như diễu hành, tay đơ, không có lực kéo; súng biến mất |

**Lính gác lúc chơi** (bộ clip duyệt 02/12): đứng gác ôm AK có chuyển động nhẹ, nhìn được; nhưng lần quay này AI không phản ứng
(tắt director) nên chưa soi được giật mình/ngắm/bắn/trúng đạn trong ngữ cảnh hướng dẫn — quay lại khi chạy đúng luồng bài học.

**Hướng làm** (Blender, trên `Dich_Linh_LamLai_02-12.blend`, bản làm việc mới có ngày; mocap trước, sửa lớp trên sau):
- Phát hiện: `Linh_Rifle_Down_To_Aim` (có sẵn) + nhịp hô, nghiêng người; bắn: `Firing Rifle` (có sẵn) có giật.
- Chắn cầu + va chạm: Mixamo **"Rifle Punch"** (lao tới thúc báng súng) — Hùng đâm vào thì bị thúc ngã ngồi.
- Đập báng súng: Mixamo **"Smash"** (bổ xuống bằng báng súng/gậy).
- Kéo Hùng: `Pull Heavy Object` + `Start/Stop` (có sẵn) — 2 lính đi lùi kéo hai cổ tay, súng đeo sau lưng.
- Gỡ phần bẻ tay bằng code trong `TutorialCaptureCutscene`, phát clip mới theo từng cảnh; Hùng trong phim khớp theo (bước 4).

### 8.1 Đã làm 10/12 (chờ duyệt, chưa commit)

- Clip Blender `chuyen_dong\Dich_Linh_TanThu_10-12.blend` → 4 FBX `Enemy_TT_ButtShove/ButtSmash/RunStop/Drag`, cài bằng `Map01/Editor/TutorialSoldierClipsInstall.cs` (menu ShadowVale/Tutorial, chạy lại được; ghi `TutorialCapture.asset`).
- `TutorialCaptureCutscene`: bỏ IK code của lính (Rifle/Brace/Arm). Lính cầm súng bằng `Map01EnemyGrip` (bind trước PosePlayer, tắt component, gọi tay sau Tick); lính chặn dùng `ApplyAlongHands()` mới. Kéo: súng đeo chéo lưng (`Sling`), hai tay nắm một cổ tay (`Haul`), quay mặt vào Hùng đi lùi.
- Số đo trong game: húc báng — `ShoveReach 2,25 m`, lệch ngang 0,2 m, chạm ở khung 38, báng cách tâm đầu 0,10 m, hông cách 1,6 m. Đập báng — lính đứng `mắt + trước 0,85 − phải 0,46`, clip bắt đầu 1,08 s trước mốc trúng, báng cách mắt 0,09 m; Hùng gượng dậy (Sit 1→0,5) trong 0,7–1,6 s.
- Test: 7/7 `TutorialCaptureFilmTests` qua; `StrikeArms` sửa: tay trái nằm trên đoạn ốp lót tay 0–45 cm, bỏ luật "tay trước ngực" (viết cho IK code cũ).
- Video duyệt: `Logs/TutorialSoldiers/01-phim-bi-bat.mp4` (cũ: `_TRUOC.mp4`). Lính gác ngoài game: phản ứng chưa quay riêng.
