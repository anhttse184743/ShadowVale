### Báo cáo kết quả: Băng tay phải của Hùng ở Map 2
- **Tác nhân thực hiện**: Claude, 12/12/2026
- **Phạm vi**: bữa cơm Đêm 1 (N1_01), đi tuần đêm, sau khi tải save, cảnh thay băng (D1_02)
- **Kết luận**: băng đã ôm sát tay áo ở cả bốn trường hợp. Động tác của chị Lành và Hùng trong cảnh thay băng không đổi.

**Nguyên nhân**
- Băng cũ là một ống tròn cứng, một bán kính, đặt theo đường xương vai–khuỷu. Tay áo thật không tròn và không nằm giữa đường xương đó, nên ống hở miệng và lệch, nhìn như cái cốc.
- Vì vậy lỗi không nằm ở lần đo lúc t >= 4 hay bán kính mặc định 0,057: đo đúng bán kính thì ống vẫn hở.
- Cảnh thay băng cũng bị, nhưng tay chị Lành che bớt.

**Cách sửa** (`Assets/_Project/Map02/Runtime/Map02ChapterDayOne.Bandage.cs`)
- Băng được quấn theo đúng mặt tay áo trên lưới gốc của Hùng, rồi gắn vào chính các xương của tay áo (`WindDressing`). Tay áo đi đâu băng theo đó, không phụ thuộc tư thế hay cảnh trước.
- Sau khi tải save, băng được dựng lại ngay, không cần số đo từ cảnh thay băng.
- Bề ngoài: thấy rõ từng vòng quấn; hai đầu thu gọn, không còn góc vuông như giấy cắt. Cuộn băng vì thế ngắn hơn bản cũ một chút.
- Chỗ đặt tay của chị Lành vẫn dùng cách tính cũ. Cỡ Hùng 1,0803 giữ nguyên.

**Số đo: khe hở giữa băng và tay áo (cm)**

| Đoạn | Trung bình trước | Trung bình sau | 95% điểm dưới, trước | 95% điểm dưới, sau |
|---|---|---|---|---|
| Vừa tải save | 1,55 | 0,68 | 2,98 | 1,44 |
| Bữa cơm | 1,73 | 0,72 | 3,83 | 1,98 |
| Đi tuần | 1,69 | 0,82 | 3,12 | 2,32 |
| Thay băng | 1,78 | 0,47 | 3,49 | 1,24 |

Điểm hở lớn nhất sau khi sửa vẫn 2,8–5,2 cm. Các điểm lớn mà tôi xem vị trí đều ở phía nách, sát thân, camera trong cảnh không thấy.

**Kiểm thử Unity**: 9/9 đạt (`test_lien_quan.xml`), gồm bài chơi trọn Ngày 1 + Đêm 1 ở tốc độ thật.
- Sau lượt này tôi thêm một câu kiểm vào `Map02BandageQaTests.cs` (băng phải gắn vào xương tay áo và hiện đủ sau khi tải save). Chạy lại riêng bài này: đạt 1/1 (`test_cau_kiem_moi.xml`).

**Bằng chứng**
- `video_truoc_sau.mp4`: trên là trước, dưới là sau, tốc độ thật. Hai khung bên phải là camera cận có thêm đèn để soi; đoạn tải save và đi tuần dùng camera đi theo Hùng thay cho camera người chơi.
- `meal-two-shot_sau.png`: đúng khung hình đã báo lỗi, chụp lại. `so_sanh_*.jpg`: ảnh trước/sau.
- `khe_ho_truoc.csv`, `khe_ho_sau.csv`: số đo từng mốc. `ZzBangTayHungTests.cs.txt`: bài quay và đo, đã gỡ khỏi Assets.

**Giới hạn còn lại**
- Nhìn cận từ phía sau vẫn thấy một đốm áo khoảng 1 cm lộ qua băng ở gần nách, vì phần áo đó đi theo thân chứ không theo tay. Bữa cơm không quay góc này; lúc đi tuần máy radio che gần hết.

**Trạng thái**: người dùng đã duyệt 12/12/2026. Đã commit trên nhánh `thinh`.
