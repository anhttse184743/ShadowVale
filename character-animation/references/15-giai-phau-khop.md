# Giải phẫu khớp: mỗi khớp xoay được bao nhiêu, theo trục nào

Đây là nền tảng để animation **không nghịch vật lý**. Trước khi xoay bất kỳ xương nào, biết khớp đó thuộc loại gì và giới hạn của nó.

## 1. Ba loại khớp quan trọng với animator
| Loại | Bậc tự do | Ví dụ | Hệ quả khi animate |
|---|---|---|---|
| **Bản lề** (hinge) | 1 trục gập | khuỷu tay, gối, đốt 2 và 3 của ngón (PIP, DIP), đốt cuối ngón cái (IP) | Chỉ gập/duỗi trên **một trục**. Gập ngang hoặc xoắn = sai. Duỗi quá chỉ vài độ. |
| **Lồi cầu / hai trục** | 2 trục, gần như không xoắn | cổ tay, khớp gốc ngón (MCP), cổ chân | Gập + nghiêng sang bên, **không tự xoắn**: xoắn cổ tay thật ra đến từ cẳng tay. |
| **Cầu–ổ chảo** (ball) | 3 trục | vai, hông | Xoay mọi hướng nhưng có giới hạn; xoắn vai/hông có tầm riêng. |
| Cột sống, cổ | chia nhỏ qua nhiều đốt | Spine, Spine1, Spine2, Neck | Tổng tầm lớn nhưng **mỗi đốt chỉ một phần**: chia đều cho các xương spine, không dồn vào một xương. |

Nguồn: video của Doodley "Animating ARMS (FK vs IK)": cẳng tay chỉ gập vào/ra, không xoắn; khi bạn xoắn tay, chuyển động bắt đầu từ cánh tay trên. Video của Filip Animation: rig tốt chỉ mở **một kênh xoay** cho đốt ngón, các kênh khác bị khoá.

## 2. Tầm vận động (ROM) — giá trị lâm sàng phổ biến
Tổng hợp từ các bảng chuẩn (AAOS và các bảng tham chiếu lâm sàng, Queen's University, Eaton Hand, nghiên cứu đo trên người). Các nguồn chênh nhau vài độ; dùng như **trần cứng**. Chuyển động bình thường nên nằm trong ~70–80% tầm; chỉ chạm trần khi gắng sức, đau, bị đánh.

| Khớp | Chuyển động | Tầm (độ) |
|---|---|---|
| Vai | gập trước / duỗi sau | 0–180 / 0–60 |
| | dạng ngang | 0–180 |
| | xoay trong / xoay ngoài | 0–70 / 0–90 |
| Khuỷu | gập | 0–150 (duỗi quá tối đa ~5–10) |
| Cẳng tay | sấp / ngửa (xoắn) | 0–80 / 0–80 (tổng ~160, chia cho cẳng tay + twist bone) |
| Cổ tay | gập / duỗi | 0–80 / 0–70 |
| | nghiêng quay / nghiêng trụ | 0–20 / 0–30 |
| Ngón tay (trỏ–út) MCP | gập / duỗi quá | 0–90 / 0–20 (trỏ < 90, tăng dần về út) |
| | dạng–khép (xoè) | ~±20 |
| PIP (đốt giữa) | gập | 0–100…110 (không duỗi quá đáng kể) |
| DIP (đốt cuối) | gập / duỗi quá | 0–80 / 0–30 (duỗi quá khi ấn đầu ngón lên mặt phẳng) |
| Ngón cái CMC (gốc) | gập / dạng | ~0–45…50 / ~0–60, có xoay đối chiếu |
| Ngón cái MCP | gập / duỗi quá | 0–55…60 / 0–40 |
| Ngón cái IP | gập / duỗi quá | 0–80 / 0–30 |
| Hông | gập / duỗi | 0–120 / 0–30 |
| | dạng / khép | 0–45 / 0–30 |
| | xoay trong / ngoài | 0–45 / 0–45 |
| Gối | gập | 0–135…150 (duỗi quá ~0–5) |
| Cổ chân | gập mu / gập lòng | 0–20 / 0–50 |
| | nghiêng trong / ngoài | 0–35 / 0–15 |
| Cổ | gập / ngửa / nghiêng / xoay | ~0–50 / 0–60 / 0–45 / 0–70 |
| Thân (ngực–thắt lưng) | gập / ngửa / nghiêng / xoay | ~0–80 / 0–25 / 0–35 / 0–45 (chia cho các đốt) |

## 3. Quy tắc gập ngón tay (từ AnimSchool, Alessandro Camporota)
- Tay thả lỏng: độ cong chủ yếu ở **đốt 1 và 2**; đốt 3 (gần đầu ngón) chỉ cong nhiều khi **có lực** (nắm, bóp).
- Khi nắm thành nắm đấm: đốt gốc đóng trước, **đốt đầu ngón gần như không động cho tới cuối**, rồi "chốt" lại ở mấy khung cuối. Khi bóp chặt, khớp gốc hơi trồi về trước.
- Ngón út đóng **trước** và mở **sau cùng**; độ lệch giữa các ngón **không quá 1 khung** (lệch nhiều trông kỳ).
- Ngón tay ấn lên mặt phẳng: các ngón **xoè ra**, đốt đầu **gập ngược** (DIP duỗi quá) để thể hiện lực ép. Đây là trường hợp duỗi quá **hợp lệ**.
- Bàn tay khi xoè ngón: lòng bàn tay cũng rộng ra (xương bàn tay); nắm chặt: ngón út hạ thấp hơn ngón trỏ (CGDive "Easy Hand Rig").

## 4. Thiết lập trong Blender để KHÔNG thể sai
1. **Bone roll đồng nhất**: mọi đốt ngón cong theo **cùng một trục cục bộ** (ví dụ X), cùng chiều (Grant Abbitt; Pierrick Picaut; CGDive). Kiểm tra: Armature ▸ Viewport Display ▸ Axes; chọn cả ba đốt, pivot "Individual Origins", R X X → ngón phải cong vào lòng bàn tay, không nghiêng ngang. Sai → Edit Mode, Ctrl+R chỉnh roll; hoặc Shift+N ▸ "3D Cursor" để trục Z chĩa về phía đặt con trỏ (Picaut).
2. **Chuỗi xương có độ cong sẵn**: ngón tay/khuỷu/gối trong rest pose phải hơi cong về hướng gập, nếu không IK/Rigify không biết gập chiều nào (CGDive "Fingers bend the wrong way"). Ngón thẳng tuyệt đối khi nhìn từ trên xuống.
3. **Khoá trục**: đốt 2–3 của ngón chỉ mở trục gập; khoá các trục khác (Transform Locks hoặc Limit Rotation).
4. **Limit Rotation** (Bone Constraint): Owner Space = **Local Space**; nhập Min/Max theo bảng trên (lưu ý Blender đo −180…180, chọn đúng dấu chiều gập); bật "Affect Transform" để khi xoay tay không vượt được giới hạn (video "Everything about Limit rotation"). Ràng buộc này chặn cả script đặt giá trị lố.
5. Với IK: thêm **IK limits** trên từng xương trong tab Bone ▸ Inverse Kinematics (khoá X/Z, đặt tầm), dùng pole target đặt đúng phía, xa khớp (Picaut: trục X của xương gốc chĩa vào pole thì không cần chỉnh pole angle).

## 5. Đo khớp bằng script
Dùng `scripts/check_joint_limits.py`. Script tách xoay của mỗi xương thành **xoắn** (quanh trục dài) và **gập** (phần còn lại), tự tìm trục gập chính của khớp bản lề, rồi báo:
- gập quá tầm, xoắn quá tầm;
- khớp bản lề bị **gập ngang** (khuỷu/gối/đốt ngón bẻ sang bên);
- **gập ngược** quá mức cho phép;
- **pop**: vận tốc góc vọt lên so với các khung lân cận;
- `--source` so với clip gốc (Mixamo) để biết lỗi do khâu chỉnh sửa gây ra hay có sẵn.
Ví dụ thật (clip nạp đạn của Nam sau khi script "tay bám súng"): khuỷu tay trái bị gập ngang tới ~45° ở 54 khung trong khi Mixamo gốc gần như 0 → chính bước chỉnh tay đã làm khuỷu phi vật lý.
