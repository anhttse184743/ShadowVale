# Prompt bàn giao — các việc còn lại sau khi gộp dev2

Viết ngày 17/10/2026 trên nhánh `thinh-ai-c3-dev2` (commit `173e340b`, dựng trên `origin/dev2` `a953eafe`). Mọi chi tiết "hiện trạng" dưới đây đã được kiểm trong code và chạy test lúc viết. AI nhận việc vẫn phải tự xác minh lại, vì code có thể đã đổi.

Bộ này **thay cho** file cũ `D:\DO_AN_GAME\ShadowVale\Docs\Handoff\C3_ViecConLai_Prompts.md`: prompt 1–6 của file cũ đã được chuyển sang đây (prompt 3, 4, 6, 7, 8, 9), sửa lại theo nhánh mới.

**Cách dùng:** mỗi prompt giao cho một AI. Dán nguyên khối prompt đó vào. Prompt nào cũng yêu cầu đọc **mục 0** của file này trước. Nếu AI không đọc được file trong repo, dán thêm mục 0 lên đầu prompt.

**Thứ tự nên làm:**
- Prompt 1 (cốt truyện) trước prompt 3 (giọng đọc): chốt lời rồi mới thu.
- Prompt 2 (cảnh mở đầu) trước prompt 11 (test giọng đọc): hai test mở đầu trong DialogueVoiceTests phụ thuộc quyết định của prompt 2.
- Prompt 12 (test chập chờn) nên làm sớm, vì nó làm kết quả của mọi prompt khác đáng tin hơn.
- Các prompt còn lại độc lập. Hai AI không được sửa cùng một file cùng lúc: chia việc theo bảng file trong từng prompt.

---

## 0. Quy tắc chung (bắt buộc với mọi prompt)

### Bối cảnh dự án
- Game ShadowVale (Unity **6000.3.24f1**, URP). Map 1 "Những dấu chân trong rừng": Nam đi một mình làm các nhiệm vụ do chỉ huy giao. Trước Map 1 có màn hướng dẫn `Map00_Tutorial`: người chơi điều khiển Hùng, Hùng đi trinh sát kiện hàng trên cầu gỗ, bị phát hiện, trúng đạn tay phải, bị đánh ngất và bị kéo về bến B.
- **Làm việc trong thư mục `D:\DO_AN_GAME\ShadowVale_DevAI`, nhánh `thinh-ai-c3-dev2`** (đã có trên GitHub). Đây là worktree git riêng, đã có Library. KHÔNG làm trong `D:\DO_AN_GAME\ShadowVale` (nhánh `thinh`, đang có việc dở của người khác) hay `ShadowVale_TichHop` (bản gộp cũ, bỏ).
- Ai sở hữu gì:
  - Người dùng (Thịnh): Map 1, cốt truyện, các quyết định thiết kế.
  - Chủ nhánh dev2 (anhttse184743): màn hướng dẫn, AI dùng chung (`Assets/_Project/Scripts/AI`, `Scripts/Gameplay/Enemies`, `Scripts/Editor/TacticalGraphBaker.cs`), telemetry.
- Code chính:
  - Map 1: `Assets/_Project/Map01/Runtime` (assembly `ShadowVale.Map01`). Test: `Assets/_Project/Map01/Tests` (`ShadowVale.Map01.Tests`; test EditMode tự vào Play Mode).
  - AI: lính Map 1 (`Map01EnemyController`) chạy FSM chung của dev2 (`EnemyBrain`, 6 trạng thái Patrol, Investigate, SpotPlayer, TakeCover, Engage, Retreat), nhận biết qua `VisionSensor`/`NoiseSystem`, điều phối nhóm qua `TacticalGraph` + `SquadCoordinator`. Chỉ huy C3 chạy `BossBehaviour`.
- Tài liệu dự án phải đọc trước (chọn theo việc):
  - Tổng quan Map 1: `Docs/Map1.md`, `Docs/Map01_ThreeOperations.md`, `Docs/Map01_CommanderStory.md`.
  - Màn hướng dẫn: `Docs/Tutorial.md`, `Docs/Tutorial_Plan.md`, `Docs/Tutorial_Validation.md`.
  - AI: `Docs/Architecture/AI-Coordination.md`.
  - Giọng đọc: `SourceArt/Dialogue/HUONG-DAN-LOI-THOAI.md`, `SourceArt/Dialogue/KIEM-CHUNG.md`, `Docs/Map01_RemainingDialogue.md`, `Docs/Map01_CommanderVoices.md`, `Docs/Map01_DialogueVoiceCoverage.md`.
  - Khác: `Docs/OpeningCutscene.md`, `Docs/HungVisual.md`, `Docs/Contracts/README.md` (telemetry).
  - Tài liệu gốc của package đúng phiên bản dự án đang dùng, có sẵn trong máy: `Library/PackageCache/com.unity.inputsystem@*/Documentation~/` (có `Testing.md`), `Library/PackageCache/com.unity.ai.navigation@*/Documentation~/`.
- Nguồn hoạt ảnh: `D:\DO_AN_GAME\chuyen_dong`. File gốc: Nam `Player_AK47_WalkReload.blend`, lính `Dich_LinhDich.blend`, chỉ huy `Dich_ChiHuy.blend`, Hùng `Hung_*.blend`. Script ở `blender_scripts\` (đọc `README.md` trước). Blender: `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`.

### Ranh giới không được vượt
1. **Không sửa** `Assets/_Project/Scenes/Maps/Map 1.unity`, art đã duyệt (C1–C3, `Map1_ArtRefresh_v1`) và scene `Map00_Tutorial.unity`. Gameplay đặt bằng code lúc chạy. Màn hướng dẫn chỉ được dựng lại bằng công cụ của dev2 (menu "ShadowVale → Tutorial") và phải hỏi trước.
2. **Không sửa mô hình Nam.** Chưa được duyệt thì không ghi đè `.blend` gốc, FBX game đang dùng hay asset hoạt ảnh trong Unity: làm trên bản sao `.blend` (tên rõ, kèm ngày), xuất thử vào `chuyen_dong\xuat_thu_unity`.
3. **AI dùng chung là của chủ dev2.** Chỉ sửa khi thật cần, sửa ít nhất, chỉ thêm (mặc định giữ nguyên hành vi cho map khác), và hỏi người dùng trước. Mọi luật riêng của Map 1 đặt trong `Map01/Runtime`.
4. **Không commit hay push khi chưa hỏi.** Commit không có dòng `Co-Authored-By` hay dòng ghi AI tạo. Không bao giờ push lên `dev2`, `dev`, `main`. Trước khi push: `testCraftingKit` trong `Assets/_Project/Map01/Map01Balance.json` phải là `false`.
5. Unity Editor đang mở project nào thì không tắt nó: hỏi người dùng. Không gửi phím hay lệnh vào cửa sổ Blender người dùng đang mở.
6. **Tạo giọng đọc tốn credits.** Chỉ gọi dịch vụ sau khi người dùng duyệt kịch bản và ngân sách (lần trước: 13 credits cho 8 câu, xem `Docs/Map01_RemainingDialogue.md`).
7. Không xóa hẳn file nào: chuyển vào Thùng rác.

### Cách làm việc: chuyên nghiệp, không bịa
- **Đọc code thật trước khi nói về nó.** Mọi khẳng định về code kèm `đường/dẫn.cs:dòng`. Điều gì không thấy trong repo (con số cân bằng, ý đồ cốt truyện, nguồn âm thanh, quyết định gameplay…) thì ghi "chưa xác minh" và **hỏi người dùng**, không đoán.
- **Lên kế hoạch trước khi code:** mục tiêu, file sẽ sửa, rủi ro, danh sách câu hỏi. Chờ người dùng trả lời các câu hỏi thiết kế rồi mới làm.
- **Kiểm thử thật:** viết test cho hành vi mới; chạy lại test liên quan; báo số đạt/lỗi kèm tên từng test. Không bao giờ nói "đã chạy" hay "đã đạt" khi chưa chạy. Chỉ chạy test liên quan; cần chạy cả bộ (507 test, khoảng 75 phút) thì nói lý do trước.
- **Hình ảnh và hoạt ảnh:** render hoặc chụp nhiều góc; tự chê như một nhà thiết kế khó tính (khớp vặn, tay xuyên vật, chân trượt, vai/khuỷu xẹp); đo bằng `blender_scripts\arm_twist.py` (khuỷu sạch dưới khoảng 10°) và `hand_zoom.py`; ghi rõ cái gì chưa kiểm.
- **Báo cáo cuối:** đã làm gì (file:dòng), test đã chạy và kết quả, ảnh/clip để duyệt, việc chưa xong, câu hỏi còn mở.

### Học trước khi làm (bắt buộc)
1. Đọc tài liệu dự án liên quan (danh sách ở trên) và tài liệu chính thức của Unity/package đúng phiên bản.
2. Xem video hướng dẫn và bài nói chuyên môn liên quan (GDC, kênh phân tích game, video thực tế về động tác/vũ khí/âm thanh).
3. Gom thành **bảng tham khảo** gửi người dùng cùng kế hoạch: tên nguồn, link, mốc thời gian trong video, điều rút ra áp dụng được.
4. Chỉ ghi nguồn bạn **thật sự đã mở và đọc/xem**. Không xem được (trang cần đăng nhập, công cụ không mở được video) thì nói rõ và dùng tài liệu chữ thay thế. **Không được mô tả nội dung một video chưa xem.**
5. Danh sách khởi đầu (đã kiểm là có thật ngày 17/10/2026; nhiều trang GDC Vault cần đăng nhập mới xem được video):
   - Unity Input System, kiểm thử input: https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/Testing.html (dự án dùng Input System 1.20.0).
   - Unity Test Framework, namespace `UnityEngine.TestTools` (UnityTest, EnterPlayMode, LogAssert): https://docs.unity3d.com/Packages/com.unity.test-framework@1.6/api/UnityEngine.TestTools.html (dự án dùng Test Framework 1.6.0).
   - Unity Manual, static batching: https://docs.unity3d.com/cn/2022.3/Manual/static-batching.html (tìm trang tương ứng của Unity 6).
   - Test không ổn định: Martin Fowler, "Eradicating Non-Determinism in Tests", https://martinfowler.com/articles/nonDeterminism.html. Google Testing Blog, "Flaky Tests at Google and How We Mitigate Them" (tháng 5/2016), https://testing.googleblog.com/2016/05/.
   - AI lính canh, lén lút: GDC 2014, Martin Walsh, "Modeling AI Perception and Awareness in Splinter Cell: Blacklist", https://www.gdcvault.com/play/1020436/Modeling-AI-Perception-and-Awareness (bản chữ: Game AI Pro 2, chương 28). Game Maker's Toolkit, "How Stealth Game Guards See and Hear | School of Stealth Part 1" (YouTube, tìm theo tên).
   - AI đồng đội: GDC 2014, Max Dyckhoff, "Ellie: Buddy AI in The Last of Us", https://gdcvault.com/play/1020364/Ellie-Buddy-AI-in-The. Tóm tắt: https://www.gamedeveloper.com/design/ellie-s-buddy-ai-in-i-the-last-of-us-i-explained-at-gdc-2014.
   - Chọn vị trí chiến thuật: Matthew Jack, "Tactical Position Selection: An Architecture and Query Language", chương 1 trong *Game AI Pro 360: Guide to Tactics and Strategy* (CRC Press, 2019). Mã/demo của bộ sách: https://www.gameaipro.com.
   - Hoạt ảnh di chuyển: GDC 2012, "Animation Driven Locomotion for Smoother Navigation", https://www.gdcvault.com/play/1015614/Animation-Driven-Locomotion-for-Smoother. Sách: Richard Williams, *The Animator's Survival Kit* (phần đi bộ).
   - Phụ đề: Game Accessibility Guidelines, https://gameaccessibilityguidelines.com/?p=3272. Xbox Accessibility Guideline 104, https://devdocs.xbox.com/gaming/accessibility/xbox-accessibility-guidelines/104.
   Danh sách này chỉ là điểm bắt đầu. Mỗi prompt yêu cầu tìm thêm nguồn đúng chủ đề của nó.

### Làm như một designer chuyên nghiệp (bắt buộc với việc có hình, chuyển động, âm thanh)
1. Làm từng bước, mỗi bước cho người dùng xem: tham khảo → phác thảo/blocking → duyệt → hoàn thiện → duyệt → mới đưa vào game.
2. **Demo trong Blender cho người dùng xem trước** với mọi thứ có hình hoặc chuyển động: file `.blend` làm việc riêng cạnh file gốc trong `D:\DO_AN_GAME\chuyen_dong` (tên kèm ngày); mở trong một cửa sổ Blender mới; render mp4 và ảnh nhiều góc vào một thư mục duyệt; chờ người dùng nói "duyệt" rồi mới xuất sang Unity. Phần không có hình (âm thanh, luật AI, HUD): demo bằng file nghe thử, video hoặc ảnh chụp từ Unity chạy trong test/scene thử.
3. **Khung xương: không tự quyết.** Cần thêm, đổi hay lấy khung xương ở bất kỳ đâu thì DỪNG và báo người dùng: cần ở đâu, vì sao, các phương án, ảnh hưởng tới clip đang có. Chờ người dùng chọn. Khung xương hiện có: Nam (`Player_Rig`, có xương ngón và xương xoắn cẳng tay), lính (`Dich_LinhDich.blend`), chỉ huy (`Dich_ChiHuy.blend`), Hùng (`Hung_*.blend`). Súng `Item_*.fbx` không có xương.
4. **Tự phê bình trước khi gửi;** ghi rõ điểm còn chưa ưng.

### Công cụ kiểm thử
- Lệnh chạy test (không thêm `-nographics`; không chạy được khi Editor đang mở chính project này):
  ```
  "C:/Program Files/Unity/Hub/Editor/6000.3.24f1/Editor/Unity.exe" -batchmode -projectPath "D:/DO_AN_GAME/ShadowVale_DevAI" -runTests -testPlatform EditMode -assemblyNames "ShadowVale.Map01.Tests" -testFilter "<regex tên test>" -testResults <file.xml> -logFile <file.log>
  ```
  Thêm `ShadowVale.Tests.EditMode` vào `-assemblyNames` khi đụng AI dùng chung; thêm `-testCategory "!Replay"` khi chạy cả bộ.
- **Kết quả nền ngày 17/10** (507 test). dev2 gốc `a953eafe`: 475 đạt, 24 lỗi, 8 bỏ qua. Nhánh này: 472 đạt, 27 lỗi, 8 bỏ qua. 27 lỗi gồm:
  - 23 lỗi có sẵn: 12 test nhóm cứu Hùng/đá/HUD (lỗi y hệt trên `thinh` gốc `513968c5`, xem prompt 10), 7 test `DialogueVoiceTests` (prompt 11), 4 test cảnh mở đầu/menu (prompt 2);
  - 4 test chập chờn (prompt 12).
  Việc của bạn không được làm tăng danh sách này. Test nào lỗi thì đối chiếu danh sách trước khi kết luận là do mình.
- Bẫy đã gặp (đọc kỹ `Map01/Tests/ForestSceneTestBase.cs` trước khi viết test):
  - Test EditMode đã vào Play Mode không đợi được `WaitForSeconds`: dùng `WaitGameSeconds`.
  - `yield return new EnterPlayMode()` chỉ có tác dụng khi yield thẳng trong method `[UnityTest]`.
  - Lambda bắt biến cục bộ của iterator thành null sau domain reload: đưa lambda vào hàm static chạy sau EnterPlayMode.
  - Input giả trong batch mode: `RouteInputToGame()` / `RestoreInputRouting(...)`.
  - Nút [E] và đòn hạ gục bị từ chối khi `Map01NamActions.Busy`.
  - Ngồi đâm dao sát bụi cây thì game chọn đòn kéo vào bụi.
  - `mission.Crouched` bị ghi đè theo `ModernPlayer.IsSneaking`: muốn Nam ngồi thì gọi `ModernPlayer.RestoreMotion(true)`.
  - Lại gần bến của Hùng thì gọi `GetComponent<Map01Rescue>().MarkIntroSeen()`.
  - Tắt `Map01EnemyController` không làm `NavMeshAgent` dừng. `BossBehaviour` là component riêng, không tắt theo controller.
  - `yield return null` trong test EditMode chờ một nhịp editor, không phải một khung hình game: test đo theo khung hình dễ chập chờn.
  - Lính bắn chỉ nghe được trong 65 m quanh Nam (`EnemyFeedback`).
  - Hàm phụ có sẵn cho luồng nhiệm vụ: `TakeRescueOrder`, `ConfirmConversation`, `PlaceNam`, `RescueOrdered()` / `RadioSilenced()` / `OfficerReported()` dùng với `quest.RestoreStoryStage`.
- Hoạt ảnh: scene trong file `.blend` gốc chạy 24 fps; xuất theo scene thì clip chậm 20% (`StoryAnimationTests.ControllersCarryTheBlenderClips` bắt lỗi này). Ngón tay Nam dùng mask `AM_NamFingers`. Dựng lại `AC_Player` sẽ xóa state của đồng đội: sau đó chạy lại các menu `ShadowVale/Characters/Update knife walk and sneak`, `Polish crouched stone throw`, `Update single neck takedown` và `ShadowVale/Rescue/Bake character ground contacts`.

---

## 1. Rà soát cốt truyện Map 1 theo màn hướng dẫn

```
Bạn là biên kịch kiêm game designer của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Mọi chữ, lời thoại và vật phẩm của Map 1 kể cùng một câu chuyện với màn hướng dẫn. Không còn chỗ nào nói Hùng "mang hàng tiếp tế" hay "bị tưởng là lính thông tin". Việc của bạn là phát hiện, đề xuất và hỏi tôi; chỉ sửa những gì tôi đã duyệt.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Cốt truyện đã chốt theo màn hướng dẫn: Docs/Tutorial.md, Docs/Tutorial_Plan.md mục 2. Lúc quét, chữ của màn hướng dẫn gọi thứ Hùng quan sát là "kiện hàng" / "hàng tiếp tế" (TutorialDirector.cs:254, 257). Hùng bị bắt ở bến B.
- Đã sửa (commit 47907937): 3 câu trong Map01Rescue.cs (dòng 62, 187, 281). Giọng của 3 câu này đang chờ thu lại (prompt 3).
- Những chỗ CÓ THỂ còn lệch, chưa ai quyết:
  - Map01Rescue.cs:279 (CompleteDelivery): khi Hùng về tới hầm, Nam nhận vật phẩm "supplies" và mọi thứ trong điểm ForestPoint loại Supplies. Map01Story.cs:204 lại cho "supplies" lần nữa khi lấy hòm ở điểm 1. Hai lần cho cùng một vật phẩm.
  - Map01Story.cs:90: "Mở hòm và lấy túi tiếp tế của Hùng [E]."
  - Map01OperationLines.cs: chỉ huy "Số thuốc của Hùng còn ở điểm một…" (dòng 8, giọng m1_ops_supply_order_01); Hùng "Hàng nằm trong kho. Chìa do tên gác giữ." (dòng 9); Hùng "Đúng số hàng của tôi rồi." (dòng 17, m1_ops_handoff_02).
  - ForestInventory.cs:88: mô tả "supplies" là "Mang hàng tiếp tế đến bến sông."
  - Map01OpeningCutscene.cs:172–175: chỉ huy giao "ra bến tàu phía Bắc nhận tiếp tế cho đơn vị", "Hùng chưa trở về từ bến tàu". Cảnh mở đầu hiện KHÔNG tự phát khi chơi mới (dòng 71); xem prompt 2.
- Câu nào có giọng đọc thì đổi chữ sẽ lệch giọng. Tra voice-catalog (Assets/Resources/Dialogue/voice-catalog.json và SourceArt/Dialogue/voice-catalog.json) theo trường "match"/"id".

VIỆC CẦN LÀM
1. Học trước: đọc kỹ Docs/Tutorial.md, Tutorial_Plan.md, Map1.md, Map01_ThreeOperations.md, Map01_CommanderStory.md. Xem cảnh kết màn hướng dẫn: ảnh và gif trong Docs/Previews/TutorialCapture, hoặc menu "ShadowVale → Tutorial → Xem thử cutscene bắt Hùng" nếu được phép mở Editor. Tìm đọc tài liệu về viết cốt truyện cho game hành động/lén lút (ví dụ bài nói GDC về "ludonarrative" hay về cách kể chuyện qua nhiệm vụ). Ghi nguồn đã đọc/xem thật.
2. Rà TOÀN BỘ chữ hiển thị và lời thoại của Map 1 (mission.Say, Map01OperationLines, Map01Story, Map01Rescue, Map01Quest.Objectives/SaveLocations, ForestInventory mô tả vật phẩm, cảnh mở đầu, cảnh rút quân) và tìm mọi chỗ mâu thuẫn với màn hướng dẫn, kể cả mâu thuẫn ngầm (ví dụ Hùng biết kho và người giữ chìa: hợp lý nếu anh ấy đã trinh sát, nhưng phải nhất quán).
3. Lập bảng: vị trí (file:dòng), câu hiện tại, vì sao lệch, đề xuất sửa, có giọng không (id), ảnh hưởng gameplay. Với vật phẩm "supplies": nêu rõ hai lần cho và đề xuất các phương án (ví dụ chỉ cho ở điểm 1) cùng hệ quả lên test và lưu game.
4. HỎI TÔI chốt từng dòng của bảng. Không tự đặt thêm chi tiết cốt truyện mới.
5. Sau khi tôi duyệt: sửa chữ; với câu có giọng thì làm như commit 47907937 (đổi caption/text/spokenText ở cả ba file catalog/manifest, để "match" trống, thêm "pendingVoice"), rồi thêm câu đó vào danh sách thu lại của prompt 3. Đổi gameplay (vật phẩm) chỉ khi tôi duyệt.
6. Test: chạy Map01StoryVoiceSupplementTests, ForestFlowTests nhóm hộ tống Hùng, Map01OperationsTests, LoadoutTests nếu đụng vật phẩm. Bảo đảm không tăng danh sách lỗi nền ở mục 0.

XONG KHI: có bảng rà soát tôi đã duyệt, các sửa đổi đã duyệt được áp dụng, test liên quan đạt (có số liệu), danh sách câu cần thu lại đã cập nhật. Chưa commit khi chưa hỏi tôi.
```

---

## 2. Cảnh giao nhiệm vụ đầu Map 1: chốt thiết kế, đồng bộ code – test – tài liệu

```
Bạn là lập trình viên gameplay kiêm game designer của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Code, test và tài liệu của cảnh giao nhiệm vụ đầu Map 1 nói cùng một điều. Hiện ba thứ này mâu thuẫn và 4 test đang lỗi vì vậy.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Code: Map01OpeningCutscene.cs:71 gọi instance.Initialize(mission, false) với ghi chú "Main orders are now E conversations, including New Game". Tức là chơi mới KHÔNG phát cảnh giao nhiệm vụ; lệnh cứu Hùng được giao qua hội thoại [E] với chỉ huy (Map01Story.Brief). Thay đổi này đến từ commit 8762773f của nhánh thinh (16/10).
- Tài liệu: Docs/OpeningCutscene.md vẫn ghi New Game yêu cầu cảnh giao nhiệm vụ trong thế giới, có màn tiêu đề đen 3,5 giây.
- Menu: chơi mới giờ có lựa chọn CHƠI HƯỚNG DẪN / BỎ QUA HƯỚNG DẪN (ForestMenu.cs, MainAction). Bỏ qua thì gọi Map01OpeningCutscene.RequestNewGame() rồi vào Map 1.
- 4 test lỗi (lỗi cả trên dev2 gốc):
  - ForestMenuIntegrationTests.PlayWhileEditingMapStartsAtMenuAndNewGameStillWorks (ForestMenuIntegrationTests.cs:37, "New game starts a real-time briefing inside Map 1");
  - ForestMenuIntegrationTests.SkippingTheIntroWithEscLandsInTheMapNotAMenu (:68);
  - OpeningCutsceneTests.BriefingIsUnarmedThroughSkipAndRestoresGameplayWeapons (OpeningCutsceneTests.cs:83);
  - OpeningCutsceneTests.FullBriefingSalutesAndReturnsControlWithoutChangingQuest (:105).
  Hai test DialogueVoiceTests.Opening* (DialogueVoiceTests.cs:92) cũng phụ thuộc quyết định này (prompt 11).
- Lời của cảnh mở đầu (Map01OpeningCutscene.cs:172–175) liên quan cốt truyện (prompt 1).

VIỆC CẦN LÀM
1. Học trước: đọc Docs/OpeningCutscene.md, Map01_CommanderStory.md, Map01_RemainingDialogue.md (phần "Chữ và góc máy cuộc trò chuyện đầu"), Tutorial_Plan.md mục 2.2 (bỏ qua hướng dẫn rồi vào Map 1). Đọc git log -p của Map01OpeningCutscene.cs để biết vì sao commit 8762773f tắt cảnh tự phát. Tìm đọc/xem tài liệu về cách game mở đầu một màn sau phần hướng dẫn (onboarding, giao nhiệm vụ bằng hội thoại hay bằng cutscene); ghi nguồn thật.
2. Trình bày cho tôi 2–3 phương án, mỗi phương án có ưu nhược điểm và danh sách file/test phải đổi, ví dụ:
   - giữ như code hiện tại (giao nhiệm vụ bằng [E]): sửa 4 test và tài liệu theo code;
   - phát lại cảnh mở đầu khi chơi mới (và/hoặc khi đi từ màn hướng dẫn sang): sửa code theo tài liệu và test;
   - kết hợp: tiêu đề/khung mở đầu ngắn rồi hội thoại [E].
   HỎI TÔI chọn. Không tự quyết.
3. Làm theo phương án tôi chọn: code, test, Docs/OpeningCutscene.md. Kiểm cả hai đường vào Map 1: từ màn hướng dẫn (hoàn thành hoặc bỏ qua) và từ menu bỏ qua hướng dẫn.
4. Demo: quay video hoặc chụp ảnh trong Unity (bằng test, không sửa scene) cảnh vào Map 1 theo phương án đã chọn, gửi tôi xem.
5. Test: 4 test trên phải đạt hoặc được viết lại đúng thiết kế đã chốt (giữ ý đồ: không vũ khí trong lúc giao nhiệm vụ, bỏ qua bằng Esc vào thẳng map, không đổi quest). Chạy thêm TutorialSceneTests.SkippingFromPauseStartsFreshMapOneAtNormalSpeed, ForestMenuIntegrationTests, OpeningCutsceneTests.

XONG KHI: phương án tôi chọn chạy đúng, tài liệu khớp code, 4 test đạt (có số liệu), có video/ảnh gửi tôi. Chưa commit khi chưa hỏi tôi.
```

---

## 3. Giọng đọc: thu lại 3 câu đã đổi lời, giọng cho các câu C3 mới, tiếng kẻng

```
Bạn là sound designer kiêm lập trình viên Unity của ShadowVale. Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
(a) Ba câu đã đổi lời theo màn hướng dẫn có lại giọng đọc đúng lời mới. (b) Các câu mới của nhiệm vụ C3 có giọng (những câu tôi chọn). (c) Kẻng báo động trại C3 có tiếng thật.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Ba câu chờ thu lại (commit 47907937): m1_story_09 (lính địch, giọng Martin), m1_rescue_freed và m1_rescue_delivered (Hùng, giọng Clint). Lời mới ở Map01Rescue.cs dòng 62, 187, 281. Cả ba đã được đổi caption/text/spokenText, để "match" trống và có trường "pendingVoice" trong 3 file (đều nằm trong git): Assets/Resources/Dialogue/voice-catalog.json, SourceArt/Dialogue/voice-catalog.json (menu "ShadowVale → Audio → Prepare Vietnamese dialogue" chép đè từ file này), SourceArt/Dialogue/Map01Remaining/voice-manifest.json. "originalCaption" giữ câu cũ. Nếu prompt 1 đổi thêm câu, câu đó cũng vào danh sách này.
- Câu C3 chưa có giọng: các mission.Say trong Map01C3Mission.cs (điểm danh bộ đàm của gác cổng; "Mất liên lạc! Cả trại cảnh giác!"; kẻng; chỉ huy "Lính đâu! Ra hết đây!"; lính chạy tới theo dây điện thoại; đã tháo dùi kẻng; đã cắt dây; chỉ huy vùng thoát lưỡi dao) và câu bộ đàm của chỉ huy về khẩu Mosin trong Map01Quest.BeginCommanderOrder. Tự tìm đủ bằng grep, ghi file:dòng.
- Kẻng: Map01C3Mission.RingKieng() chỉ hiện chữ "Keng! Keng! Keng!" và phát tiếng động gameplay 45 m. Âm vận hành phát bằng Map01OperationAudio.Play(tên, vị trí, âm lượng) từ Assets/Resources/OperationsAudio/<tên> (đang có: bag_cloth, chest_open, door_open, lock_turn, radio_alarm, radio_off).
- Hệ thống giọng:
  - Quy trình: SourceArt/Dialogue/HUONG-DAN-LOI-THOAI.md, SourceArt/Dialogue/KIEM-CHUNG.md, Docs/Map01_RemainingDialogue.md, Docs/Map01_CommanderVoices.md, Docs/Map01_DialogueVoiceCoverage.md.
  - Bộ giọng: Nam = Brodie, Hùng = Clint, chỉ huy = Tom; lính địch trong catalog là Martin.
  - Catalog ghi "model": "eleven_v3" và "taskId"; manifest Map01Remaining ghi "provider": "Runway". CHƯA XÁC MINH tài khoản/cách gọi dịch vụ: HỎI TÔI. Lượt trước tốn 13 credits cho 8 câu, đúng trần tôi duyệt.
  - Dựng lại WAV từ MP3 gốc không tốn credits: SourceArt/Dialogue/Map01Remaining/rebuild_audio.py (có --check). Cần Python và các gói trong SourceArt/Dialogue/requirements.txt; máy hiện không có python trong PATH: hỏi tôi trước khi cài.
  - Unity phát WAV mono 48 kHz trong Assets/Resources/Dialogue/VI. DialogueVoice.SpeakText phát bản ghi có "match" nằm trong câu mission.Say.

VIỆC CẦN LÀM
1. Học trước:
   - đọc đủ các tài liệu giọng ở trên và tài liệu chính thức của dịch vụ tạo giọng mà tôi xác nhận đang dùng;
   - tiếng kẻng làm từ vỏ bom hoặc thanh sắt treo ở làng và đồn thời chiến tranh Việt Nam (ghi âm thật, phim tài liệu, tư liệu bảo tàng); cách các game làm âm báo động trại địch (nhịp đánh, độ vang theo khoảng cách); giọng bộ đàm thời đó;
   - hướng dẫn phụ đề (Game Accessibility Guidelines, Xbox Accessibility Guideline 104, link ở mục 0) để kiểm phụ đề câu mới.
   Ghi link và mốc thời gian; chỉ dẫn nguồn đã thật sự nghe/xem.
2. Lập bảng câu cần thu: id theo quy ước sẵn có, người nói, giọng, trực tiếp hay bộ đàm, nguyên văn. Câu nào thực chất là chữ hướng dẫn người chơi (ví dụ "Đã tháo dùi kẻng…") thì có thể không cần giọng: hỏi tôi chọn. Báo số credits dự kiến và CHỜ TÔI DUYỆT ngân sách.
3. Tiếng kẻng: chỉ dùng nguồn có giấy phép rõ ràng (CC0 hoặc tự thu), ghi nguồn và giấy phép; gửi tôi 2–3 phương án nghe thử (WAV) để chọn TRƯỚC khi đưa vào game. Bản được chọn: đánh 3 tiếng tại khung kẻng (Map01C3Layout.json mục "kieng"), nhỏ dần theo khoảng cách, đặt vào Resources/OperationsAudio.
4. Giọng đọc: gửi tôi bản nghe thử từng câu để duyệt trước khi đưa vào game. Làm đúng quy trình hiện có. Câu bộ đàm phải có hiệu ứng radio như các câu bộ đàm sẵn có. Với 3 câu chờ thu lại: thay file giọng, đặt match = caption, xóa "pendingVoice" ở cả ba file, cập nhật hash/thời lượng trong manifest theo đúng cách các câu trước đã làm.
5. Test: Map01StoryVoiceSupplementTests (8 câu Map01Remaining: thời lượng khớp manifest trong ±0,035 s, mono 48 kHz, phát đúng thứ tự); theo mẫu Map01OperationsTests.AllOperationDialogueHasExactCaptionAndCorrectAudioChannel cho câu mới; RingKieng thật sự phát tiếng kẻng; C3MissionTests.

XONG KHI: kẻng có tiếng, các câu đã chọn có giọng và phụ đề khớp, 3 câu chờ thu lại đã có giọng mới, test đạt (có số liệu), có file nghe thử gửi tôi, credits dùng không vượt mức tôi duyệt. Chưa commit khi chưa hỏi tôi.
```

---

## 4. Hùng ôm tay phải khi đi (thay dáng khập khiễng)

```
Bạn là animator kỹ thuật kiêm lập trình viên Unity của ShadowVale. Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Ở Map 1, sau khi được cởi trói, Hùng đi về hầm với dáng của người trúng đạn ở tay phải (tay trái ôm hoặc đỡ cánh tay phải), khớp với màn hướng dẫn, thay cho dáng đi khập khiễng hiện nay. Chưa thay khi tôi chưa duyệt.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Cốt truyện (Docs/Tutorial.md, Tutorial_Plan.md mục 2): Hùng trúng đạn tay phải, ôm tay chạy, bị đánh ngất, bị kéo về bến B. Câu sau khi cởi trói ở Map 1 đã nói "trúng đạn tay phải" (Map01Rescue.cs:187). Tutorial_Plan.md mục 2 vẫn ghi Map 1 "đi khập khiễng sau khi được cứu" (tài liệu của dev2): đổi xong thì báo tôi để cập nhật.
- Màn hướng dẫn không có clip ôm tay thật: TutorialCaptureCutscene ghép tư thế ôm tay bằng IK trên clip chạy ("chưa phải motion capture riêng", Docs/Tutorial.md); cú trúng đạn dùng Hung_TrungDan.fbx.
- Map 1, Map01HungVisual.cs: LimpSpeed = 1.8 (dòng 43) là tốc độ hộ tống của Hùng (Map01PlayerInteraction.cs gán companion.speed = LimpSpeed); tham số animator "LimpRate" (khoảng dòng 213) tăng tốc clip khi bị giục đi nhanh để chân không trượt. Animator: Assets/_Project/Art/Characters/Animations/Controllers/AC_Hung.controller (state "Hung locomotion", "Hung wounded"). Xem thêm Docs/HungVisual.md.
- Clip: Assets/_Project/Art/Characters/NPCs/Animations/Hung_DiKhapKhieng.fbx (đi khập khiễng), Hung_BiTroi.fbx, Hung_DungDay.fbx, Hung_TrungDan.fbx. Nguồn Blender: D:\DO_AN_GAME\chuyen_dong\Hung_DiKhapKhieng.blend (và Hung_BiTroi, Hung_DungDay, Hung_TrungDan).
- Texture vết thương: chuyen_dong\Hung_Textures_VetThuong\texture_pbr_20250901_wounds.png. CHƯA XÁC MINH vết thương vẽ ở tay hay chân: mở ra kiểm. Nếu đang ở chân thì hỏi tôi có đổi không (không tự vẽ lại).
- Test liên quan: ForestFlowTests.HungOnlyFollowsDuringTheEscortThenStaysAtTheBase (kiểm Hùng đi đúng LimpSpeed), HungVisualTests (đang lỗi sẵn ở dòng 44 "He kneels", xem prompt 10: đừng nhầm là do bạn).

VIỆC CẦN LÀM
1. Học trước: video thực tế người bị thương ở cánh tay đi bộ (tay nào đỡ, vai có co không, nhịp bước, thân có nghiêng không); phần đi bộ trong The Animator's Survival Kit; bài nói/video về hoạt ảnh di chuyển và đồng đội bị thương trong game (ví dụ "Ellie: Buddy AI in The Last of Us", "Animation Driven Locomotion for Smoother Navigation", link ở mục 0). Ghi link và mốc thời gian; chỉ dẫn nguồn đã thật sự xem.
2. Hỏi tôi chốt: bỏ hẳn khập khiễng hay vừa ôm tay vừa hơi tập tễnh; tốc độ giữ 1,8 m/s hay đổi (đổi thì nhịp hộ tống và các đợt truy kích ở Map01Rescue thay đổi theo); có sửa texture vết thương không.
3. KHUNG XƯƠNG, KHÔNG TỰ QUYẾT. Hùng có khung xương riêng (xem Hung_DiKhapKhieng.blend; màn hướng dẫn dùng PlayerHung, variant của Player với avatar Hùng). Cần thêm/đổi xương (xương xoắn cẳng tay, băng đeo tay…) hay dùng clip/rig ngoài thì báo tôi: cần ở đâu, vì sao, phương án, hệ quả. Chờ tôi chọn.
4. DEMO TRONG BLENDER: chép Hung_DiKhapKhieng.blend thành file làm việc mới (ví dụ Hung_OmTay_Demo_<ngày>.blend), làm clip đi lặp ôm tay phải. Đo arm_twist.py (khuỷu sạch dưới khoảng 10°) và hand_zoom.py (tay trái không xuyên tay phải). Mở trong cửa sổ Blender mới cho tôi xem; render mp4 và ảnh nhiều góc; kèm tự phê bình. Không đụng file gốc. Chỉ khi tôi nói "duyệt" mới xuất sang Unity.
5. Sau khi duyệt: xuất clip, thay vào AC_Hung (giữ LimpRate hay đổi tên tham số thì hỏi tôi), giữ tốc độ đã chốt. Quay video trong Unity (bằng test, không sửa scene) cảnh Hùng đi theo Nam về hầm.
6. Test: sửa ForestFlowTests.HungOnlyFollowsDuringTheEscortThenStaysAtTheBase nếu tốc độ đổi; thêm kiểm clip mới có trong AC_Hung; chạy StoryAnimationTests và các test hộ tống Hùng.

XONG KHI: dáng đi ôm tay được tôi duyệt trong Blender rồi mới vào game, test đạt (có số liệu). Chưa commit khi chưa hỏi tôi.
```

---

## 5. Chơi thử và tinh chỉnh AI chỉ huy C3

```
Bạn là game designer chiến đấu kiêm lập trình viên AI của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Trận đánh với chỉ huy trại C3 vừa khó vừa công bằng và đọc được ý đồ. Bạn đo, quay video, đề xuất con số; tôi quyết.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Chỉ huy có mặt ở nhà chỉ huy C3 từ đầu map (Map01Quest.EnsureCommander) và chạy BossBehaviour của dev2 (Scripts/Gameplay/Enemies/Boss/BossBehaviour.cs): đổi chỗ nấp, ném lựu đạn vào người chơi nấp lâu, gọi viện ở 50% máu, bắn theo nhịp ló ra – núp (PeekCycle), chỉ huy lính đánh gọng kìm, lính mất tinh thần khi hắn chết.
- Luật riêng của C3 (commit 13e45699):
  - chỉ chọn chỗ nấp trong hàng rào C3 (BossBehaviour.AllowedPosition → Map01C3Mission.InsideFence; hàng rào x 50–86, z 42,5–73,5 trong Map01C3Layout.json);
  - mọi lệnh di chuyển của FSM bị chặn ở hàng rào (Map01ConfinedBody, Map01C3Mission.ClampIntoFence);
  - gọi viện: lính C3 chưa giao chiến tới trước (tối đa reinforce_count), rồi kẻng đánh thức lính ngủ, lính chạy theo dây điện thoại (Map01C3Reinforcements, Map01C3Mission.CallReinforcements). Không sinh lính mới.
- Bản đồ chiến thuật Map 1 bake lại 17/10 (commit cc79df56): 477 nút, 210 chỗ nấp; trong hàng rào C3 có 32 nút, 30 nút là chỗ nấp. Bake lại bằng menu "ShadowVale/AI/Bake Map 1 Tactical Graph (with C3 cover)" hoặc -executeMethod ShadowVale.Map01.Editor.Map01TacticalGraphBake.BakeHeadless.
- Con số: Assets/_Project/Map01/Generated/Map01Content.json, mục boss_commander: max_hp 600, move_speed 3.6, vision 18 m / 120°, hearing 18 m, weapon smg_compact; khối "boss" có relocate_interval_seconds 3.5, relocate_damage_fraction 0.15, relocate_min_distance 6, relocate_max_distance 22, relocate_min_player_distance 8, grenade_camp_seconds 4, grenade_camp_radius 6, grenade_cooldown_seconds 10, grenade_range 24, grenade_radius 4.5, grenade_damage 35, grenade_fuse_seconds 1.2, grenade_noise_radius 30, reinforce_hp_threshold 0.5, reinforce_count 3, reinforce_radius 80. Hằng số trong BossBehaviour.cs (dòng 42–60): CoverTimeoutSeconds 10, EngagedMemorySeconds 15, MinSuppressSeconds 2.5, CoverPace 1.15, BehindHisMenFactor 1.75, AimConeDegrees 8, DuckDistance 1.2. CHƯA XÁC MINH Map01Content.json được sinh từ đâu (thư mục "Generated" nhưng chưa thấy công cụ sinh): tìm và hỏi tôi trước khi sửa.
- Công cụ quan sát: phím F8 bảng log AI, F7 lớp phủ AI (Scripts/Debugging/AiDebugConsole.cs). Sự kiện trên EventBus: BossRelocatedEvent, GrenadeThrownEvent, GrenadeExplodedEvent, BossReinforcementsEvent, BossOrderEvent (pincer, push, morale_break). Bộ đếm BossBehaviour.Relocations, GrenadesThrown, Pushes.
- Luật cũ không được phá: Map01C3Mission (điểm danh, cảnh giác, kẻng, không đuổi quá 40 m ngoài rào, dao từ sau lưng chỉ làm chỉ huy mất 35% máu); C3MissionTests 9/9 và BossIntegrationTests đang đạt.

VIỆC CẦN LÀM
1. Học trước: Docs/Architecture/AI-Coordination.md, BossBehaviour.cs, BossDirector.cs, BossRelocation.cs, PeekCycle.cs, Map01C3Mission.cs; bài nói/tài liệu về AI trùm và chọn vị trí chiến thuật (Matthew Jack, "Tactical Position Selection"; GDC về nhận biết của lính trong Splinter Cell: Blacklist; link ở mục 0). Tìm thêm phân tích về các trận đấu chỉ huy/trùm trong game bắn súng góc nhìn thứ ba và lén lút. Ghi nguồn thật.
2. Quay ít nhất 3 lượt đánh trong Unity (bằng test hoặc scene thử, không sửa scene thật): (a) Nam tấn công thẳng từ cổng Nam; (b) Nam bắn từ ổ A (106, 22) rồi vào trại; (c) Nam lén vào, giết dần rồi mới đánh chỉ huy. Ghi số liệu mỗi lượt: số lần đổi chỗ nấp và quãng chạy, số lựu đạn và sát thương lên Nam, lúc gọi viện và ai trả lời, thời gian hạ chỉ huy, máu Nam còn lại, chỉ huy có lần nào ra khỏi rào không, có lần nào đứng im giữa trống vì không tìm được chỗ nấp không.
3. Phân tích như một designer: đọc được không (người chơi biết hắn sắp ném lựu đạn?), công bằng không, có khai thác được không (đứng một chỗ hắn bất lực?), có lỗi hình (chạy xuyên vật, kẹt tường, nấp sai phía).
4. Đề xuất chỉnh: con số trong boss_commander, chỗ nấp C3 trong Map01C3Layout.json mục "cover", và nếu cần thì luật trong Map01 (không sửa AI dùng chung nếu không cần; nếu cần thì hỏi tôi). Trình bày bảng "trước/sau" và lý do. CHỜ TÔI DUYỆT.
5. Áp dụng phần được duyệt; bake lại bản đồ chiến thuật nếu đổi chỗ nấp; quay lại 3 lượt để so.
6. Test: BossIntegrationTests, C3MissionTests, AiIntegrationTests, ShadowVale.Tests.EditMode (nếu đụng AI chung). Thêm test cho điều chỉnh mới nếu là luật.

XONG KHI: có video + số liệu trước/sau, chỉnh sửa đã được tôi duyệt, test đạt (có số liệu). Chưa commit khi chưa hỏi tôi.
```

---

## 6. Bắn được Mosin

```
Bạn là lập trình viên gameplay kiêm animator kỹ thuật của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Nam cầm, ngắm qua ống ngắm PU, bắn và nạp đạn khẩu Mosin trong Map 1. Mục đích chính: người chơi bắn tỉa lính trên tháp canh C3 từ ổ bắn A.

HIỆN TRẠNG (đã kiểm ngày 17/10 trên nhánh này; tự xác minh lại, ghi file:dòng)
- Dữ liệu: Assets/_Project/Map01/Generated/Map01Content.json, mục rifle_mosin: class "sniper", damage 95, fire_rate 0.7, range 80, ammo_type "ammo_sniper", magazine_size 5, reload_seconds 5.0, durability_max 110, durability_per_shot 1.0, noise_radius 30. ForestInventory.cs:99 mô tả đạn "nạp từng viên (ống ngắm che khe kẹp đạn)" và dòng 134 ghi "Bắn Mosin: chưa có".
- Ô vũ khí: phím 1 súng dài (AK hoặc Mosin cùng ô Primary, Map01Inventory.Bag.cs:49 SlotOf), 2 K-54, 3 dao, 4 đồ ném.
- Game đang chặn rút Mosin và K-54: Map01Inventory.Bag.cs:57 Drawable() chỉ nhận rifle_standard và knife; khoảng dòng 242 báo "chưa có hoạt ảnh cầm (bản thiết kế đang chờ duyệt)". Scripts/Gameplay/Combat/WeaponKind.cs: Unarmed/Knife/Rifle; giá trị này là tham số Animator nên chỉ được THÊM VÀO CUỐI.
- Đạn, tiếng nổ, độ mòn gắn với AK: Map01Mission.cs (TryConsumeRound/ReserveRounds/DrawRounds dùng "ammo_rifle", khoảng dòng 206–216); Map01Inventory.Condition.cs (HasCondition nhận cả rifle_mosin và pistol_k54).
- Lính bắn giờ qua EnemyFeedback (tiếng nghe trong 65 m quanh Nam). Tiếng súng của Nam: CombatAudio.
- Mô hình: Assets/_Project/Art/Environment/Map01Items/Meshes/Item_rifle_mosin.fbx (và Item_pistol_k54.fbx) mới dùng cho đồ nằm dưới đất. Tự kiểm cách AK gắn vào tay: Weapon.cs, WeaponGripConfig, WeaponAnchor trên Player.prefab, W_AK47.
- Thiết kế hoạt ảnh K-54/Mosin CHƯA ĐƯỢC DUYỆT:
  - trang thiết kế: https://claude.ai/artifact/8ETzLw1huXP7oxgGdspmjG;
  - file làm việc D:\DO_AN_GAME\chuyen_dong\Nam_ThietKe_K54_Mosin_2026-10-16.blend (actions Nam_K54_ThietKe, Nam_Mosin_ThietKe); ngoài ra có Nam_Mosin_K54_Blocking_2026-10-17.blend và _v2;
  - dữ liệu cầm súng: chuyen_dong\thiet_ke_k54_mosin\ (k54_hold.json, mosin_hold.json); script blender_scripts\k54_mosin_lib.py, design_mosin_aim.py, design_k54_mosin_keys.py;
  - điểm yếu đã biết: cổ tay khi cầm Mosin vặn khoảng 59°; động tác kéo khóa nòng mới ở mức phác; ngón cái phải ôm K-54 còn lún vào báng (đo 17/10 bằng k54_grip_test.py: đốt giữa ngón cái lún 9,3 mm, đầu ngón cái lệch 7,2 mm);
  - thiết kế đeo AK sau lưng và bao K-54 ở hông (chuyen_dong\thiet_ke_deo_nem\) cũng chưa duyệt.
- Bối cảnh C3: ổ bắn A ở (106, 22), cách sàn tháp khoảng 36 m. Lính tháp đứng ở (82; 48,55) vì mái tháp thấp che giữa sàn; sàn cao 12,53. Tiếng Mosin vang 30 m nên bắn từ ổ A thì trại không nghe. C3MissionTests.NestASeesTheTowerPlatformBeyondTheMosinsReport kiểm đường ngắm này. Khẩu Mosin trinh sát nằm ở vai đồi Đông Nam (Map01C3Mission, CachePoint), xuất hiện từ lệnh điểm 3.

VIỆC CẦN LÀM
1. Học trước: tài liệu kỹ thuật thật về Mosin M91/30 và ống ngắm PU (cách cầm, áp má, kéo khóa nòng, nạp qua kẹp hoặc từng viên); video bắn Mosin thật (đứng, quỳ, nằm; nhịp kéo khóa nòng); cách các game bắn tỉa góc nhìn thứ ba làm hoạt ảnh và chế độ ống ngắm (bài nói GDC, phân tích). Ghi link và mốc thời gian; chỉ dẫn nguồn đã thật sự xem.
2. Hỏi tôi đã duyệt thiết kế hoạt ảnh chưa (gửi link trang thiết kế). Nếu chưa: chỉ sửa các điểm yếu trên bản sao, làm demo Blender để tôi xem, KHÔNG đưa vào game.
3. Hỏi tôi chốt: ống ngắm PU che màn hình hay chỉ zoom; nạp từng viên hay nạp kẹp ("ống ngắm che khe kẹp đạn" là giả thuyết chưa có nguồn: tìm nguồn thật hoặc nói rõ chưa xác minh); có làm K-54 cùng đợt không; AK ở đâu khi Nam cầm Mosin (cùng ô Primary).
4. KHUNG XƯƠNG, KHÔNG TỰ QUYẾT. Item_rifle_mosin.fbx không có xương. Muốn khóa nòng chuyển động hay gắn súng vào tay theo cách mới (xương phụ, đổi WeaponAnchor) thì báo tôi: cần ở đâu, các phương án (tách lưới khóa nòng thành vật riêng / thêm xương / chỉ chuyển động bằng tay Nam), hệ quả. Chờ tôi chọn.
5. DEMO TRONG BLENDER: dựng clip cầm, ngắm, bắn, kéo khóa nòng, nạp đạn trên file làm việc mới (ví dụ Nam_Mosin_Demo_<ngày>.blend). Mở trong cửa sổ Blender mới; render mp4 và ảnh nhiều góc, cận hai bàn tay bốn phía (hand_zoom.py); đo vặn khớp (arm_twist.py) và độ xuyên vật; kèm tự phê bình. Chỉ khi tôi nói "duyệt" mới xuất thử vào chuyen_dong\xuat_thu_unity, và chỉ thay asset trong game khi tôi bảo.
6. Code: thêm loại vũ khí vào CUỐI WeaponKind; cho Mosin rút được; tách đạn, tiếng nổ, sát thương, tốc độ bắn, băng đạn, thời gian nạp, độ mòn theo khẩu đang cầm, đọc từ content; ống ngắm; HUD (Map01Hud.Combat.cs: số viên ammo_sniper, súng hỏng). AK phải chạy y như cũ.
7. Test mới (tối thiểu): rút được Mosin; bắn trừ ammo_sniper, không trừ ammo_rifle; tiếng nổ 30 m; số phát hạ một lính thường (đọc máu lính thật trong code, đừng giả định một phát chết); mỗi phát mòn 1 điểm, 0% không bắn; nạp đúng kiểu đã chốt; bắn từ ổ A trúng lính tháp mà trại C3 không báo động. Chạy lại: LoadoutTests, DurabilityTests, AimAtCrosshairTests, ForestFlowTests.FiringWorksAfterBagMapAndWeaponSwitches, C3MissionTests, StoryAnimationTests nếu đổi Animator controller.

XONG KHI: Mosin bắn được; demo Blender và clip được tôi duyệt trước khi vào game; test đạt (có số liệu); AK không hỏng gì. Chưa commit khi chưa hỏi tôi.
```

---

## 7. Ba lính ngủ trong doanh trại C3

```
Bạn là lập trình viên gameplay kiêm animator kỹ thuật của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Ba lính dự bị của trại C3 nằm ngủ trên giường trong hai dãy nhà, người chơi nhìn thấy được. Họ thức dậy theo đúng luật hiện có, bật dậy rồi ra cửa chiến đấu.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Map01C3Mission.cs:
  - MakeReserve() tạo bản sao lính "C3 sleeper 1..3" dưới "C3 / mission reserve"; lúc đầu TẮT (SetActive(false)), người chơi không thấy, không nằm trong mission.Enemies.
  - Wake(): bật lên, Repost ra cửa, AddEnemy, Alert.
  - Luật thức: kẻng (RingKieng) đánh thức cả 3; CallReinforcements: còn dùi kẻng thì cả 3, đã tháo dùi thì 1 người sau 8 s; tiếng súng hoặc tiếng động từ 25 m trở lên trong 10 m quanh chỗ nằm (OnNoise, sleeperHearMeters 10).
  - Trạng thái lưu trong State.sleepersAwake.
  - Từ commit 13e45699, khi chỉ huy gọi viện (BossBehaviour ở 50% máu) thì Map01C3Reinforcements gọi CallReinforcements: lính ngủ thức theo đúng luật trên.
- Map01C3Layout.json mục "sleepers": lính 1 và 2 ở dãy Tây (cửa (56,9; 57,2), chỗ nằm (56,9; 61) và (56,9; 63)); lính 3 ở dãy Đông (cửa (79,1; 57,2), chỗ nằm (79,1; 61)).
- Scene có giường trong art ("Bed", "Bed slat / …", "Bunk up", "COLLIDER_Cot"); CHƯA XÁC MINH cái nào trong hai dãy nhà C3: tìm theo toạ độ. Art C3 được gộp mesh (static batching): renderer nằm ở "LOD1 / static material batches", collider COLLIDER_* nằm dưới nhóm nhà.
- Lính chạy FSM của dev2 (Map01EnemyController + EnemyBrain). Controller lính: Assets/_Project/Art/Characters/Animations/Controllers/AC_Enemy.controller. Thư mục Art/Characters/Animations/Enemy KHÔNG có clip nằm ngủ hay ngồi dậy. Nguồn Blender: chuyen_dong\Dich_LinhDich.blend, bảng clip clip_maps\linh_dich.json, xuất bằng export_unity_clips.py.
- Map01CinematicPose (dùng giữ tư thế xác trong bụi, xem HoldBushCorpse trong Map01EnemyController.cs) là một cách phát clip lên lính có sẵn.

VIỆC CẦN LÀM
1. Học trước, gửi bảng tham khảo: cách lính ngủ trong doanh trại dã chiến (giường gỗ, chiếu, võng; súng để đâu khi ngủ); động tác thật khi người đang ngủ giật mình bật dậy (video, có mốc thời gian); cách các game lén lút làm lính ngủ (nhịp thở, cách bị đánh thức, người chơi đọc trạng thái lính thế nào; xem "School of Stealth" và GDC Splinter Cell ở mục 0). Chỉ dẫn nguồn đã thật sự xem.
2. Tìm giường thật trong hai dãy nhà C3 (vị trí, độ cao mặt giường, hướng). Chỉnh "inside" trong JSON cho khớp. KHÔNG sửa scene.
3. Hỏi tôi chốt: Nam dùng dao hạ lính đang ngủ được không và có tính là hạ lặng lẽ không; lính ngủ có ngáy/phát âm không; bước chân của Nam có làm lính thức không (hiện luật 10 m áp cho mọi tiếng động đủ lớn); lính dậy cầm súng ra ngay hay mất vài giây vơ súng.
4. KHUNG XƯƠNG, KHÔNG TỰ QUYẾT: tư thế nằm/bật dậy cần thêm/đổi xương, súng/chăn/gối có xương, hay dùng clip/rig ngoài (Mixamo…) thì báo tôi: ở đâu, vì sao, phương án, hệ quả. Chờ tôi chọn.
5. DEMO TRONG BLENDER: clip nằm ngủ (lặp, có nhịp thở) và clip giật mình bật dậy rời giường trên file làm việc mới (ví dụ Dich_Ngu_Demo_<ngày>.blend, chép từ Dich_LinhDich.blend), kèm giường mô phỏng đúng kích thước giường thật đo từ scene (người nằm khớp mặt giường, không lơ lửng, không lún). Mở cửa sổ Blender mới; render mp4, ảnh nhiều góc; kèm tự phê bình. Chỉ khi tôi nói "duyệt" mới xuất sang Unity.
6. Code: khi C3 bắt đầu, đặt 3 lính nằm trên giường (hiện ra, không vào Enemies, không nhìn/bắn; nếu tôi duyệt đòn dao thì có collider để đâm); Wake() phát clip bật dậy rồi Repost ra cửa như cũ; không đổi số liệu hay luật thức khi chưa đồng ý; lưu/tải: đang ngủ tải lại vẫn nằm, đã thức không quay về giường. Lính đang ngủ không được tham gia điều phối nhóm (SquadCoordinator) hay bị BossBehaviour gọi như lính rảnh: kiểm cả hai. Quay video trong Unity (bằng test, không sửa scene) cảnh ba lính nằm và cảnh bật dậy.
7. Test: mở rộng C3MissionTests: lính ngủ nhìn thấy được, nằm đúng giường; đang ngủ không phát hiện Nam đứng cạnh; thức theo kẻng, tiếng động, lệnh gọi viện (cả gọi viện của BossBehaviour); lưu/tải đúng. Chạy lại C3MissionTests, BossIntegrationTests, Map01OperationsTests (đếm lính điểm 3), ForestFlowTests.GuardDamageFollowsMap01Balance.

XONG KHI: ba lính nằm đúng giường, thức đúng luật; demo Blender được tôi duyệt trước khi vào game; test đạt (có số liệu). Chưa commit khi chưa hỏi tôi.
```

---

## 8. Lính phát hiện xác

```
Bạn là game designer kiêm lập trình viên AI lính canh của ShadowVale (Unity), chuyên thể loại lén lút. Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Lính nhìn thấy xác đồng đội chưa được giấu thì phản ứng: lại gần kiểm tra, rồi cảnh giác hoặc báo động. Để việc chọn chỗ hạ lính và giấu xác có ý nghĩa.

HIỆN TRẠNG (đã kiểm ngày 17/10 trên nhánh này; tự xác minh lại, ghi file:dòng)
- Hệ thống này CHƯA có.
- Lính Map 1 (Map01EnemyController) chạy FSM dùng chung của dev2: EnemyBrain + 6 trạng thái trong Assets/_Project/Scripts/AI/Fsm/States (Patrol, Investigate, SpotPlayer, TakeCover, Engage, Retreat); trí nhớ trong EnemyBlackboard (Memory: Suspicion, EngagedUntil, LastKnownPlayerPosition…). Docs/Architecture/AI-Coordination.md mô tả kiến trúc. Code AI chung thuộc chủ dev2 (mục 0, ranh giới 3).
- Nhìn: Map01EnemyController.CanSeePlayer (VisionSensor của dev2 + che bởi bụi Map01SightCover, khói Map01Smoke, vật cản). Nghe: Hear(position, radius, NoiseKind) với ShadowVale.AI.Perception.NoiseKind {Other, Footstep, Landing, Gunshot, Stone, Grenade}. Các hàm BeginOperationCombat, Alert (Map01EnemyController.cs khoảng dòng 448–458), ReturnToPost, StandDown, Brain.BeginInvestigation.
- Xác lính: nằm tại chỗ, có ForestPoint để lục đồ, súng rơi cạnh. Hạ bằng đòn kéo vào bụi (Map01BushTakedown) thì xác giữ trong bụi (HoldBushCorpse, silentKind 1): coi như đã giấu.
- Hệ thống liên quan, không được phá:
  - Map01Rescue: luật xử bắn Hùng (CanExecuteCaptive dòng 35, ReportDetection dòng 103; Map01DetectionCause chỉ có Sight và Gunshot, Map01RescueLayout.cs:60);
  - Map01C3Mission: điểm danh bộ đàm, cảnh giác (Wary), kẻng, chỉ huy BossBehaviour;
  - Map01Story: lính bảo vệ điểm 1 và 2; SquadCoordinator điều phối lính đang giao chiến.
- Lưu ý: 12 test nhóm cứu Hùng đang lỗi sẵn (prompt 10). Đừng nhầm là do bạn.

VIỆC CẦN LÀM
1. Học trước, gửi bảng tham khảo: cách các game lén lút làm lính phát hiện xác (Hitman, Metal Gear Solid V, Mark of the Ninja, Splinter Cell…): tầm phát hiện, các bước phản ứng, báo hiệu cho người chơi, xác giấu kiểu gì thì an toàn. Đọc/xem GDC "Modeling AI Perception and Awareness in Splinter Cell: Blacklist" và "School of Stealth" (mục 0), cùng tài liệu FSM của dev2. Ghi link và mốc thời gian; chỉ dẫn nguồn đã thật sự xem.
2. Đề xuất thiết kế và HỎI TÔI chốt: thấy xác thì làm gì ở TỪNG nơi (bến giữ Hùng: có kích hoạt xử bắn Hùng không? rất nhạy, BẮT BUỘC hỏi; các điểm 1–2; trại C3: cảnh giác hay đánh kẻng); tầm phát hiện; xác trong bụi/trong nhà có tính là giấu không; có thêm vác và giấu xác không (chỉ làm khi tôi muốn).
3. Đề xuất cách cài vào kiến trúc: ưu tiên làm trong Map01 (ví dụ qua IEnemyTactics hoặc Memory.BeginInvestigation hiện có); nếu cần thêm vào FSM/perception chung của dev2 thì nêu rõ phần thêm, chứng minh không đổi hành vi map khác, và HỎI TÔI trước.
4. Động tác phản ứng: trước hết dùng clip lính có sẵn (Enemy_Startled, Enemy_Search_LookAround…; tự kiểm tên trong AC_Enemy). Cần clip mới thì làm DEMO TRONG BLENDER trên file làm việc chép từ Dich_LinhDich.blend, mở cho tôi xem, render nhiều góc, kèm tự phê bình; chỉ xuất khi tôi duyệt; cần thêm/đổi khung xương thì hỏi tôi, KHÔNG TỰ QUYẾT.
5. Code: phát hiện xác dùng chung luật nhìn (nón, tầm, bụi, khói, vật cản); mỗi xác chỉ bị phát hiện một lần; lưu được trạng thái; không phá luật cũ. Quay video trong Unity (bằng test/scene thử) cảnh lính phát hiện xác ở từng nơi, gửi tôi xem trước khi chốt.
6. Test: xác trong nón nhìn → phản ứng đúng như chốt; xác sau vật cản/trong bụi → không phản ứng; mỗi xác một lần; lưu/tải đúng. Chạy lại: RescueTests, ScoutingTests, C3MissionTests, BossIntegrationTests, Map01OperationsTests, GuardApproachTests, và ShadowVale.Tests.EditMode nếu đụng AI chung.

XONG KHI: hành vi đúng như đã chốt ở từng nơi, test đạt (có số liệu), không hồi quy ở cứu Hùng và C3. Chưa commit khi chưa hỏi tôi.
```

---

## 9. Đánh dấu lính bằng ống nhòm

```
Bạn là game designer kiêm lập trình viên gameplay/HUD của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Nhìn lính qua ống nhòm đủ lâu thì lính đó được đánh dấu trên HUD, để người chơi lên kế hoạch đột kích, nhất là ở trại C3.

HIỆN TRẠNG (đã kiểm ngày 17/10 trên nhánh này; tự xác minh lại, ghi file:dòng)
- Ống nhòm: Map01Scouting.cs (class Map01Scouting : MonoBehaviour, IBinoculars; giữ F; HoldBinoculars, Binoculars, Eye). CHỈ bật được khi quest.Stage từ ScoutStage (3) đến BossStage (7) (Map01Scouting.cs:163). Camera: ThirdPersonCamera.SetBinoculars. HUD ống nhòm: Map01Hud.Scouting.cs. Màn hướng dẫn có ống nhòm riêng (TutorialScouting, cùng interface IBinoculars): không được làm hỏng.
- Ống nhòm đang dùng để quan sát sĩ quan ở điểm 3: Map01Story.ObserveCommander (dòng 208), CampObservationQualifies (dòng 225: phải đứng yên, cách 18–120 m, lệch không quá 35°). KHÔNG được làm hỏng.
- Ghi chép ba trại bằng ống nhòm đã tắt trong luồng nhiệm vụ mới; có test xác nhận.
- HUD vẽ bằng IMGUI (Map01Hud.OnGUI → DrawHud). Có minimap (Map01Minimap). Lính chạy FSM của dev2; F7/F8 là lớp phủ/log AI (Scripts/Debugging).

VIỆC CẦN LÀM
1. Học trước, gửi bảng tham khảo: cơ chế đánh dấu địch bằng ống nhòm trong Far Cry, Metal Gear Solid V, Sniper Elite, Ghost Recon…: thời gian ngắm, hình dấu, dấu xuyên tường hay không, thông tin kèm, cách tránh rối màn hình; hướng dẫn trợ năng về HUD/độ tương phản (Game Accessibility Guidelines, mục 0). Ghi link và mốc thời gian; chỉ dẫn nguồn đã thật sự xem.
2. Vẽ phác 2–3 kiểu dấu (ảnh mô phỏng trên ảnh chụp thật của C3 trong game) cho tôi chọn TRƯỚC khi code.
3. Hỏi tôi chốt: ngắm bao lâu thì đánh dấu; dấu xuyên tường hay chỉ khi thấy lính; dấu tồn tại bao lâu (tới khi lính chết?); có hiện trên minimap không; có mở ống nhòm ở giai đoạn cứu Hùng không (hiện chỉ giai đoạn 3–7); có đánh dấu được chỉ huy C3 không; lính ngủ (prompt 7) có đánh dấu được không.
4. Code và HUD: kiểu chữ, màu theo HUD hiện có; lưu/tải trạng thái đánh dấu. Quay video trong Unity (bằng test, không sửa scene) cảnh đánh dấu lính ở C3 qua ống nhòm, gửi tôi xem.
5. Test: ngắm đủ lâu thì đánh dấu; ngắm lệch, quá xa hoặc bị che thì không; lính chết thì mất dấu; lưu/tải giữ dấu; Map01OperationsTests.OfficerNeedsDistantBinocularsAndRestoresCombatBeforeDiscovery, ScoutingTests.BinocularsLookFromNamsEyesButNoLongerLogCamps và TutorialSceneTests.HoldingFRecordsTheActualVisibleSupplyCache vẫn đạt.

XONG KHI: đánh dấu chạy đúng như đã chốt, có ảnh chụp HUD gửi tôi duyệt, test đạt (có số liệu). Chưa commit khi chưa hỏi tôi.
```

---

## 10. Điều tra và sửa 12 test nhóm cứu Hùng / đá / HUD đang lỗi sẵn

```
Bạn là kỹ sư kiểm thử kiêm lập trình viên gameplay của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Với từng test dưới đây, tìm ra test đã lỗi thời (game đổi đúng ý, test chưa đổi) hay game có lỗi thật (test đúng, game sai). Báo tôi, rồi sửa đúng phía sau khi tôi duyệt. Phần cứu Hùng là phần cốt truyện quan trọng nhất của Map 1: không được "sửa test cho xanh" khi game đang sai.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- 12 test này lỗi y hệt nhau trên thinh gốc 513968c5, dev2 gốc a953eafe và nhánh này, tức là đã lỗi từ trước khi gộp dev2. 11 test khác cùng nhóm (cùng file) vẫn đạt. Danh sách (file:dòng, thông báo):
  1. QuickRescueTests.FarStoneAndAwayDetectionRallyEnemiesWithoutKillingHungAndSaveKeepsAlarm: QuickRescueTests.cs:43 Assert.IsTrue(R.CombatAlarm) → False.
  2. RescueApproachTests.FortyMetreIntroPreemptsGuardAndStonesAreFiniteSavedLoot: RescueApproachTests.cs:38 "The guard must trigger introduction before evaluating player sight" (mission.Cinematic && rescue.IntroSeen) → False.
  3. RescueApproachTests.SideBushHintIsReadyAndUsesActualPullAction: RescueApproachTests.cs:77 (TrySpecialMelee / bush.Active / bush.Victim) → False.
  4. RescueBushTests.IntroAndExecutionStayBoundAndPresentDeathBeforeFailure: RescueBushTests.cs:62 Expected Phase.Alarm, was Captive.
  5. RescueBushTests.BushSuccessAndEscapeKeepEnemyAliveUntilFinisherAndRestoreControls: RescueBushTests.cs:190 "Overseer away from the hostage rallies combat, never executes Hung" (R.CombatAlarm) → False.
  6. RescueBushTests.IntroSkipAndRetryKeepSeenFlagAndBushEscOnlyPauses: RescueBushTests.cs:231 (PlaceBush / bush.TryBegin(R.Squad[1])) → False.
  7. RescueCompatibilityTests.KnifeRejectsRangeFrontAndPhysicalObstructionThenKillsOverseerLast: RescueCompatibilityTests.cs:51 đứng sau lính 1,9 m mà CanSilentTakedown() vẫn True.
  8. RescueVisualTests.RecordRescueAndRealEscortAndNaturalShelterReturn: RescueVisualTests.cs:111 "Scripted escort must reach shelter alive" → R.Failed True.
  9. HungVisualTests.ModelAnimatesAndRescueNavigationSurvives: HungVisualTests.cs:44 "He kneels": đầu cao 1,72 m so với gốc, cần dưới 1,3 m.
  10. StoneSiteTests.SavedSitesKeepToThePlacementRulesOnTheMapAsItIs: StoneSiteTests.cs:107 "Site 17 (Boulder) at (91.11, 20.83, 44.27) is not on walkable ground".
  11. StoneThrowTests.AGuardWhoHearsAStoneGoesToLookThenBackToHisPost: StoneThrowTests.cs:162 lính dừng cách chỗ đá rơi khoảng 7,1 m, cần dưới 2,5 m.
  12. ForestHudTests.ObjectiveGuidePreviewScreenshots: ForestHudTests.cs:62 "Need a route long enough to look down": guide.Route.Count = 0.
- Gợi ý nơi bắt đầu (CHƯA XÁC MINH, phải tự kiểm): art Map 1 đã đổi (Map1_ArtRefresh_v1, dốc lối vào hầm mới của Tài), luồng nhiệm vụ đã chuyển sang do chỉ huy giao việc (commit 87fb393a, 0e1b2f52), lính đã chuyển sang FSM dev2 với khoảng dừng điều tra riêng (EnemyTuning.InvestigateArriveDistance), cảnh giới thiệu 40 m của bến B (Map01Rescue, introRadius).
- Tài liệu: Docs/Map1.md (bến B, luật đường cứu Hùng), Docs/HungVisual.md, Docs/Map01_Interaction_Review.md, Docs/CombatFeedback.md.

VIỆC CẦN LÀM
1. Học trước: đọc các tài liệu trên, git log -p của từng file test và của code nó kiểm (để biết test được viết cho hành vi nào, ngày nào, và cái gì đổi sau đó). Đọc về chẩn đoán test lỗi và test không ổn định (Martin Fowler "Eradicating Non-Determinism in Tests", mục 0).
2. Với TỪNG test: chạy riêng 2 lần, đọc log, đặt giả thuyết, kiểm bằng log/điểm dừng/test phụ, tìm commit làm nó lỗi (git bisect giữa các commit của thinh nếu cần; mỗi lần build là một lượt Unity, hãy ước thời gian trước). Ghi kết luận: "test lỗi thời" / "game có lỗi" / "chập chờn", kèm bằng chứng.
3. Gửi tôi bảng kết luận, mỗi test kèm phương án sửa (sửa test hay sửa game) và ảnh hưởng tới cốt truyện/gameplay. Những gì liên quan luật cứu Hùng (xử bắn, báo động, cảnh giới thiệu, đòn kéo vào bụi) BẮT BUỘC chờ tôi duyệt.
4. Sửa theo bảng đã duyệt. Không nới điều kiện assert chỉ để test xanh; nếu đổi con số thì giải thích vì sao con số mới đúng với thiết kế.
5. Chạy lại: 23 test của các file QuickRescueTests, RescueApproachTests, RescueBushTests, RescueCompatibilityTests, RescueVisualTests, HungVisualTests, StoneSiteTests, StoneThrowTests, cộng ForestHudTests và GuardApproachTests. Báo số đạt/lỗi.

XONG KHI: 12 test có kết luận có bằng chứng; phần tôi duyệt đã sửa; test đạt (có số liệu) mà không làm lỗi test khác. Chưa commit khi chưa hỏi tôi.
```

---

## 11. Viết lại 7 test giọng đọc lỗi thời

```
Bạn là kỹ sư kiểm thử của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
DialogueVoiceTests kiểm đúng catalog giọng hiện tại (66 câu) và giữ nguyên ý đồ kiểm của từng test.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Commit 8762773f (nhánh thinh, 16/10) thay catalog 26 câu bằng 66 câu nhưng không sửa test. 7 test lỗi trên thinh, dev2 và nhánh này:
  - BriefingUsesAlignedVoicesAndHungCarriesSupplies (DialogueVoiceTests.cs:18): cần Caption("m1_story_02") chứa "tiếp tế", nhưng id này không còn. Dòng 20–23 còn kiểm lời cũ của Hùng ("đưa hàng tiếp tế", "Chúng tưởng") theo id m1_rescue_thanks không còn tồn tại; lời đó đã đổi theo màn hướng dẫn (commit 47907937, id m1_rescue_freed).
  - EveryStoryLineHasVietnameseAudioAndOnlyRadioIsFiltered (:27): cần 26 câu, có 66; và chỉ coi m1_radio_order/m1_radio_reply là bộ đàm.
  - PauseAndNewSpeakerDoNotOverlap (:40), RadioCueDoesNotReplayOrSelectDryVoice (:72), RadioReplyWaitsForOrderAndSkipStopsSpeech (:52, NullReference): dùng m1_radio_reply/m1_radio_order không còn.
  - OpeningFinishesWithoutRepeatingBriefing, OpeningSkipDoesNotQueueAnotherBriefing (:92): phụ thuộc cảnh mở đầu, LÀM SAU prompt 2.
- Tài liệu: Docs/Map01_DialogueVoiceCoverage.md (độ phủ giọng), SourceArt/Dialogue/Map01Revision20261015/retired-runtime-cues.json (các câu đã bỏ), Docs/Map01_DialogueRevision_20261015.md, SourceArt/Dialogue/KIEM-CHUNG.md.
- 3 câu đang chờ thu lại có "match" trống và trường "pendingVoice" (prompt 3): test phải chấp nhận trạng thái này (câu chờ thu lại không được phát giọng cũ) và tự đổi đúng khi câu được thu lại.

VIỆC CẦN LÀM
1. Học trước: đọc các tài liệu trên và git log -p của DialogueVoiceTests.cs, voice-catalog.json, DialogueVoice.cs để hiểu từng test được viết để bắt lỗi gì. Đọc tài liệu về viết test hồi quy tốt (ví dụ Martin Fowler, mục 0).
2. Với từng test: nêu ý đồ gốc (bắt lỗi gì), cách giữ ý đồ đó với catalog mới (id thay thế nào, câu bộ đàm nào hiện là "radio": true, tổng số câu lấy từ đâu thay vì viết cứng), và kiểm thêm "pendingVoice". Gửi tôi bảng trước khi sửa.
3. Sửa test (không sửa catalog hay âm thanh, trừ khi tìm ra lỗi thật: khi đó báo tôi).
4. Chạy DialogueVoiceTests, Map01StoryVoiceSupplementTests, Map01OperationsTests.AllOperationDialogueHasExactCaptionAndCorrectAudioChannel. Báo số liệu.

XONG KHI: 5 test (không tính 2 test mở đầu) đạt với ý đồ giữ nguyên; 2 test mở đầu được sửa theo quyết định của prompt 2 hoặc ghi rõ đang chờ. Chưa commit khi chưa hỏi tôi.
```

---

## 12. Làm ổn định 4 test chập chờn

```
Bạn là kỹ sư kiểm thử Unity của ShadowVale. Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
4 test dưới đây lúc đạt lúc lỗi trên cùng một code. Làm cho chúng cho kết quả ổn định, đúng ý đồ, không che lỗi thật.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- CombatFeedbackIntegrationTests.SprintToggleAndWallCollisionUseActualMovementForAccuracy (CombatFeedbackIntegrationTests.cs:56): scene trống, nhấn W sau 0,25 s game cần PlanarSpeed > 2,7. Cùng một code chạy 2 lần liên tiếp: lần đạt (4,5 s), lần lỗi (3,7 s, tốc độ 0). Nghi phụ thuộc nhịp khung hình/nhịp editor (yield return null chờ một nhịp editor).
- GuardApproachTests.CrouchedRearApproachGivesTimeForOneKnifeKill (GuardApproachTests.cs:50): đạt trong lượt chạy cả bộ trên dev2 gốc, nhưng lỗi khi chạy riêng trên cả dev2 gốc và nhánh này: phụ thuộc thứ tự hoặc nhịp.
- TutorialSceneTests.NewGameChoiceCanStartTheTutorial (TutorialSceneTests.cs:29, "Tutorial not ready: playing=True, scene=Map00_Tutorial"): đạt khi chạy cả bộ (18 s), lỗi khi chạy riêng trên cả dev2 gốc và nhánh này (26–45 s). Chờ màn hướng dẫn sẵn sàng bị hết giờ.
- TutorialSceneTests.ReturnPatrolWaitsForTheBranchAndThenCaptureStarts: một lượt vượt giới hạn 180000 ms; chạy riêng thì đạt (72 s).
- Code test và màn hướng dẫn thuộc dev2 (chủ dev2 viết); sửa test của họ thì giữ ý đồ và báo tôi để chuyển cho họ.

VIỆC CẦN LÀM
1. Học trước: Martin Fowler "Eradicating Non-Determinism in Tests" và Google Testing Blog "Flaky Tests at Google…" (mục 0); tài liệu Unity Test Framework về UnityTest/EnterPlayMode/Timeout và Input System Testing (InputTestFixture) đúng phiên bản dự án (mục 0, và Library/PackageCache/com.unity.inputsystem@*/Documentation~/Testing.md). Ghi nguồn đã đọc thật.
2. Tái hiện: chạy riêng mỗi test ít nhất 5 lần, và chạy theo thứ tự cả file; ghi tỉ lệ lỗi, thời gian, log. Không có tỉ lệ lỗi đo được thì chưa được kết luận.
3. Tìm nguyên nhân gốc (phụ thuộc khung hình, thời gian thực, thứ tự test, trạng thái tĩnh còn sót, thiết bị input còn sót, scene khởi động, tải chậm…). Ghi bằng chứng.
4. Sửa bằng cách đúng: chờ theo điều kiện (polling có hạn giờ) thay vì chờ số khung hình cố định; đo theo thời gian game; dọn trạng thái trong SetUp/TearDown; dùng InputTestFixture nếu hợp. KHÔNG tắt test, không chỉ tăng thời gian chờ mà không hiểu vì sao, không nới assert làm mất ý đồ. Nếu nguyên nhân là lỗi game thật (ví dụ màn hướng dẫn tải chậm bất thường) thì báo tôi.
5. Chứng minh: sau khi sửa, chạy riêng mỗi test 10 lần và cả file 2 lần; báo số lần đạt.

XONG KHI: 4 test đạt 10/10 lần chạy riêng và đạt khi chạy cả file, có giải thích nguyên nhân gốc. Chưa commit khi chưa hỏi tôi.
```

---

## 13. Telemetry: cập nhật hợp đồng dữ liệu cho mã giai đoạn mới

```
Bạn là lập trình viên telemetry của ShadowVale (Unity). Trước khi làm gì, đọc và tuân thủ mục 0 trong file Docs/Handoff/SauGopDev2_ViecConLai_Prompts.md của thư mục D:\DO_AN_GAME\ShadowVale_DevAI (nhánh thinh-ai-c3-dev2). Cần gì thì hỏi tôi, không được bịa.

MỤC TIÊU
Phía nhận dữ liệu biết mã giai đoạn nhiệm vụ đã đổi tên, dữ liệu cũ và mới đọc được cùng nhau, và tài liệu hợp đồng nói đúng.

HIỆN TRẠNG (đã kiểm ngày 17/10; tự xác minh lại, ghi file:dòng)
- Commit 173e340b đổi Map01Quest.StageIds (giai đoạn 3–8): scout_camps → op1_supplies, report_scouting → report_supplies, destroy_camps → op2_radio, report_camps → report_radio, defeat_commander → op3_commander, report_commander → report_retreat. Số thứ tự giai đoạn (và định dạng lưu game) không đổi. Sự kiện objective_completed gửi tên mới từ commit này; phiên chơi cũ mang tên cũ. Người dùng chọn đổi tên, trong khi chủ dev2 trước đó cố ý giữ tên cũ "vì là định dạng dữ liệu nghiên cứu".
- Hợp đồng: Docs/Contracts/README.md, Docs/Contracts/telemetry_session.sample.json (sinh từ test TelemetrySessionTests.TheJsonMatchesTheBackendContract). Kiến trúc: Docs/Architecture/AI-Coordination.md (backend ASP.NET Core POST /api/v1/telemetry/sessions; svl-bench; sidecar svl-solver). Backend và svl-bench KHÔNG nằm trong repo này: CHƯA XÁC MINH ở đâu và ai giữ. HỎI TÔI.
- Docs/SRS/RequirementsBaseline.md (G10, phần nghiên cứu: capture rate, escape time, coordination score) nói về mục đích dữ liệu.

VIỆC CẦN LÀM
1. Học trước: đọc các tài liệu trên, ShadowVale.Telemetry (Scripts/Telemetry), test Telemetry trong Assets/Tests/EditMode/Telemetry. Tìm đọc tài liệu về đổi tên trường/giá trị trong dữ liệu sự kiện mà không vỡ phân tích (schema versioning, bảng ánh xạ); ghi nguồn thật.
2. Đề xuất cách tương thích, HỎI TÔI chọn, ví dụ: tăng schema_version; thêm bảng ánh xạ tên cũ → mới trong Docs/Contracts; gửi kèm cả chỉ số giai đoạn (đã có "index") để phía phân tích nhóm theo số.
3. Soạn sẵn ghi chú cho chủ dev2 (tiếng Việt, ngắn): đổi gì, từ commit nào, ánh xạ, việc họ cần làm phía backend/svl-bench. Không tự gửi cho ai.
4. Cập nhật Docs/Contracts/README.md (và sample nếu schema đổi), chạy TelemetrySessionTests, TelemetryUploadTests, TelemetryIntegrationTests. Báo số liệu.

XONG KHI: tài liệu hợp đồng đúng, test đạt, có ghi chú gửi chủ dev2 để tôi chuyển. Chưa commit khi chưa hỏi tôi.
```
