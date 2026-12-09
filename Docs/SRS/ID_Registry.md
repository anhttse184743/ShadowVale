# ShadowVale — Bảng mã định danh chung cho bộ report SEP490 · SET490

Bản nháp 04/12/2026. Trạng thái: **đề xuất, chờ nhóm duyệt**. Đây là nguồn duy nhất cho mã PB, OBJ, WF, UC, BR, FR, UI, NS, NFR, ADR, TC dùng trong Report 1–7.

Căn cứ: Report 1 (Project Introduction), Report 2 (PMP) mục 1.2, Report 3 SRS Revision 1.1 (28/10/2026), `Docs/SRS/RequirementsBaseline.md`. Câu quy tắc và tên UC viết bằng tiếng Anh để dán thẳng vào report.

Các mục đánh dấu **[chờ 0.2]** phụ thuộc quyết định phạm vi với giảng viên hướng dẫn (góc nhìn 2.5D hay third-person, backend Python FastAPI hay ASP.NET Core, Safe Camp/trade, số lớp vũ khí). Các mục **[cần số]** phải điền con số thật trước khi đưa vào report.

---

## 0. Quy tắc dùng mã

| Tiền tố | Ý nghĩa | Report định nghĩa | Report dẫn lại | Định dạng |
|---|---|---|---|---|
| PB | Vấn đề nghiệp vụ cần giải quyết | R1 mục 5 | R3 mục 1 | PB-01 |
| OBJ | Mục tiêu dự án | R1 mục 5 / R2 mục 1.2 | R3 mục 1, R7 | OBJ-01 |
| FE | Tính năng chính (đang dùng ở R1 6.1) | R1 | R3 mục 1, R2 1.2 | FE-01 |
| WF | Workflow nghiệp vụ lõi | R1 mục 5 | R3 4.1, R4 sequence | WF-01 |
| UC | Use case | R3 4.2 | R4, R5, R6 | UC-01 |
| BR | Quy tắc nghiệp vụ | R3 mục 3 | R3 4.1–4.4, R5 | BR-01 |
| FR | Yêu cầu chức năng | R3 4.3 | R4, R5 | FR-G01 (G game, A AI, C content, W web, I integration) |
| UI | Màn hình | R3 mục 5 | R6 | UI-01 |
| NS | Chức năng không có màn hình | R3 4.5 | R4 | NS-01 |
| NFR | Yêu cầu phi chức năng | R3 mục 7 | R5 | NFR-01 |
| AI | Yêu cầu AI có ngưỡng đo (không có trong danh sách tiền tố của checklist; thêm vì R3 mục 4.6 cần mã để R5 dẫn) | R3 mục 4.6 | R5 | AI-01 |
| ADR | Quyết định kiến trúc | R4 | R3 mục 8 (chỉ dẫn, không lặp nội dung) | ADR-01 |
| TC | Test case | R5 | R3 mục 9 | TC-C03-01 (TC-<mã FR>-<số>) |

1. Mã đã cấp không đổi nghĩa và không dùng lại. Mục bị bỏ hoặc bị gộp ghi **Deprecated → mã thay thế**.
2. Vì R3 rev 1.1 đã nộp với UC-01…UC-38 và BR-01…BR-25, bảng này **giữ số cũ**; UC/BR bị gộp được đánh dấu Deprecated, UC/BR mới lấy số tiếp theo. Danh sách sẽ có khoảng trống số, đó là chủ ý để truy vết.
3. Thêm, đổi hoặc bỏ mã: sửa file này trước, rồi mới sửa report. Mỗi lần sửa ghi vào mục 12.

---

## 1. PB — Vấn đề nghiệp vụ (R1 mục 5)

| Mã | Vấn đề | Nguồn trong R1 hiện tại |
|---|---|---|
| PB-01 | Enemy squads built from FSMs and greedy rules are predictable and easy to exploit. | R1 §2 đoạn 1 |
| PB-02 | Game content is hard-coded, so every balance change needs a new build. | R1 §2 đoạn 3; §4 "designers cannot change enemy parameters or loot without a new build" |
| PB-03 | Balancing decisions are made by intuition instead of real play data. | R1 §2 đoạn 3; §4 "no evidence to decide whether a smarter coordinator actually changes player outcomes" |
| PB-04 | There is no common testbed to compare classical and quantum-inspired coordination on identical instances and content versions. | R1 §4 đoạn cuối; "Summary of the gap" (b) |

## 2. OBJ — Mục tiêu (tách từ "Overall objective" của R2 1.2)

| Mã | Mục tiêu | Giải quyết |
|---|---|---|
| OBJ-01 | Deliver a playable single-player stealth-survival demo with 2–3 maps within 15 weeks. | — |
| OBJ-02 | Coordinate enemy squads with a QUBO-based engine and interchangeable classical and quantum/quantum-inspired solvers. | PB-01, PB-04 |
| OBJ-03 | Provide a web platform to author, validate, review and publish game content without rebuilding the game. | PB-02 |
| OBJ-04 | Collect anonymous telemetry and present gameplay and AI analytics. | PB-03 |
| OBJ-05 | Produce a reproducible experimental study that answers research questions RQ1–RQ5. | PB-04 |

Các chỉ tiêu chất lượng trong R2 1.2 (coverage, số lỗi, 90% đúng hạn) là mục tiêu quản lý dự án, giữ ở R2, không cấp mã OBJ.

## 3. FE → OBJ / PB (R1 6.1)

Nếu template mới không có FE thì nội dung FE chuyển vào phạm vi R1 mục 5 và ánh xạ thẳng sang OBJ.

| FE | Tóm tắt | OBJ | PB | Ghi chú |
|---|---|---|---|---|
| FE-01 | Game, combat 5–6 lớp vũ khí, cover, durability, repair | OBJ-01 | — | Sửa "2.5D isometric" [chờ 0.2] |
| FE-02 | Noise, line of sight, silent takedown | OBJ-01 | — | |
| FE-03 | Inventory, crafting, loot, skill, Safe Camp | OBJ-01 | — | Safe Camp/trade [chờ 0.2] |
| FE-04 | FSM sáu trạng thái, boss | OBJ-01, OBJ-02 | PB-01 | |
| FE-05 | QUBO trong 120 ms, fallback greedy | OBJ-02 | PB-01 | |
| FE-06 | Solver hoán đổi qua một interface | OBJ-02 | PB-04 | Mã solver không có tabu search (`registry.py`: greedy, brute, exact, ga, sa, sqa, qiea, qaoa, qpu dự kiến). R1 FE-06 và R2 WBS 4.2 sửa theo mã, ô vàng chờ giảng viên duyệt bỏ tabu |
| FE-07 | Web soạn, kiểm tra, duyệt, xuất bản nội dung | OBJ-03 | PB-02 | |
| FE-08 | Game tải bundle, chạy offline bằng cache/built-in | OBJ-03 | PB-02 | |
| FE-09 | Telemetry và biểu đồ phân tích | OBJ-04 | PB-03 | |
| FE-10 | Benchmark, replay, so sánh biến thể AI | OBJ-05 | PB-03, PB-04 | |

## 4. WF — Workflow lõi (R1 mục 5, vẽ activity ở R3 4.1)

| Mã | Workflow | Swimlane | UC / NS | BR ở điểm rẽ |
|---|---|---|---|---|
| WF-01 | Publish game content and deliver it to the game | Designer, Admin, Web system, Game client | UC-03, UC-16, UC-06, UC-14, UC-15, UC-17, NS-01, NS-02 | BR-01, BR-02, BR-03, BR-04, BR-05, BR-06, BR-23, BR-28, BR-29, BR-45, BR-46, BR-47, BR-48, BR-49, BR-50, BR-54 |
| WF-02 | Coordinate an enemy squad during an encounter | Player, Timer, Game client, Solver service | UC-31, UC-32, UC-30, UC-34, NS-04, NS-05 | BR-07, BR-08, BR-09, BR-10, BR-17, BR-19, BR-21, BR-51, BR-52 |
| WF-03 | Play the campaign and save/load progress | Player, Game client | UC-26, UC-27, UC-28, UC-29 | BR-16, BR-17, BR-18, BR-32, BR-33, BR-35, BR-44, BR-53 |
| WF-04 | Collect and upload telemetry | Game client, Timer, Backend | NS-06, NS-07, NS-08 | BR-11, BR-12, BR-41, BR-42 |
| WF-05 | Analyze gameplay and compare AI methods | Analyst, Designer, Admin, Web system | UC-22, UC-23, UC-24, UC-25 | BR-13, BR-26, BR-27, BR-30, BR-39, BR-40 |

---

## 5. UC — Use case (R3 4.2)

Actor: Player, Guest, Authenticated User (cha của Admin, Designer, Analyst), Admin, Designer, Analyst, Timer, Solver service (hệ thống ngoài) [ranh giới solver chờ chốt ở R1 Context diagram].

### 5.1 Danh sách sau khi gộp (30 UC hiệu lực)

| Mã | Tên mới | Tên ở rev 1.1 | Actor chính | Quan hệ | FR |
|---|---|---|---|---|---|
| UC-01 | Log In to Web Platform | Login | Guest | | FR-W01 |
| UC-02 | Log Out of Web Platform | Logout | Authenticated User | | FR-W05 |
| UC-03 | Author Game Content | Author Game Content (gộp UC-07…13) | Designer | | FR-C01, FR-C07 |
| UC-04 | View Version History | giữ | Designer, Admin | | FR-C05 |
| UC-05 | Compare Content Versions | Compare Game Version | Designer, Admin | extend UC-04 | FR-C08 |
| UC-06 | Submit Content for Review | giữ | Designer | include UC-16 | FR-C09 |
| UC-14 | Review Content Version | Review and Approve Content | Admin | | FR-C03 |
| UC-15 | Publish Content Version | giữ | Admin | include UC-16 | FR-C04 |
| UC-16 | Validate Content Bundle | Validate Content | (không có actor chính, chỉ được include) | | FR-C02 |
| UC-17 | Roll Back Published Version | Rollback Version | Admin | | FR-C06 |
| UC-18 | Manage Web Accounts | Create User (gộp UC-19…21) | Admin | | FR-W02, FR-W09, FR-W10 |
| UC-22 | View Difficulty Heatmap | View Difficulty Heatmaps | Analyst, Designer, Admin | | FR-W11 |
| UC-23 | Analyze Gameplay Metrics | Analyze Gameplay | Analyst, Designer, Admin | | FR-W03, FR-W12 |
| UC-24 | Compare AI Methods | giữ | Analyst, Designer, Admin | | FR-W04 |
| UC-25 | Manage Solver Configurations | Solver Configurations | Analyst, Admin | | FR-W13, FR-A02 |
| UC-26 | Start New Game | giữ | Player | | FR-G01 |
| UC-27 | Load Saved Game | giữ | Player | | FR-G12 |
| UC-28 | Save Game | giữ | Player | | FR-G02 |
| UC-29 | Explore Map | giữ | Player | | FR-G09, FR-G10, FR-G11, FR-G16, FR-A07 |
| UC-30 | Engage Enemies | giữ | Player | | FR-G03, FR-G17 |
| UC-31 | Fight Enemy Squad | giữ | Player | include UC-32 | FR-A01, FR-A06, FR-A07 |
| UC-32 | Coordinate Enemy Squad | Solve Squad Coordination | Timer (replan theo cooldown); Solver service tham gia | được UC-31 include | FR-A02, FR-A03, FR-A04 |
| UC-33 | Perform Silent Takedown | Perform Silent Take Down | Player | | FR-G04 |
| UC-34 | Take Cover | Take Over | Player | | FR-G13 |
| UC-35 | Craft Item | giữ | Player | | FR-G06 |
| UC-36 | Repair Weapon | Repair Weapons | Player | | FR-G15 |
| UC-37 | Trade with NPC | Trade with NPCs | Player | [chờ 0.2] | FR-G08 |
| UC-38 | View Skill Progress | giữ | Player | | FR-G07 |
| UC-39 | Change Own Password | (mới; đã có màn hình W07 và FR-W01) | Authenticated User | | FR-W06 |
| UC-40 | Manage Inventory | (mới; đã có màn hình G05 và FR-G05, rev 1.1 gắn tạm vào UC-29/35/36) | Player | | FR-G05, FR-G14 |

Cần nhóm quyết định: UC-30 và UC-31 có chồng nhau không. Nếu gộp thì UC-31 giữ, UC-30 Deprecated → UC-31.

### 5.2 UC bị gộp (Deprecated)

| Mã | Tên ở rev 1.1 | Gộp vào | Lý do |
|---|---|---|---|
| UC-07 | Create Recipe | UC-03 | Tách theo loại dữ liệu |
| UC-08 | Edit Loot Entries | UC-03 | như trên |
| UC-09 | Edit Enemy Stats | UC-03 | như trên |
| UC-10 | Edit Weapons Stats | UC-03 | như trên |
| UC-11 | Edit Skill Stats | UC-03 | như trên |
| UC-12 | Edit Loot tables | UC-03 | như trên |
| UC-13 | Edit Consumables Stats | UC-03 | như trên |
| UC-19 | Update User | UC-18 | Tách theo CRUD |
| UC-20 | Delete User | UC-18 | như trên |
| UC-21 | Restore Previous User | UC-18 | như trên |

Sau khi gộp phải vẽ lại Figure 2 (use case diagram), sửa lỗi "Authenticatior User", và bỏ quan hệ «extend» từ các UC "Edit …" sang "Submit Content for Review". R2 1.2 sửa "100% of 37 use cases" thành 30.

---

## 6. BR — Quy tắc nghiệp vụ (R3 mục 3)

Loại theo phân loại Wiegers: **Fact** (sự thật), **Constraint** (ràng buộc), **Action enabler** (điều kiện kích hoạt hoặc cho phép hành động), **Inference** (suy ra), **Computation** (tính toán).

Nguồn "Quyết định nhóm" nghĩa là quy tắc do nhóm đặt khi thiết kế; cần ghi vào biên bản họp để có nguồn dẫn.

| Mã | Quy tắc (1 câu) | Loại | Nguồn | So với rev 1.1 | Dùng ở |
|---|---|---|---|---|---|
| BR-01 | A content version can be submitted or published only if its bundle passes schema, value-range and same-version reference validation. | Constraint | R1 FE-07 | Bỏ câu thứ hai (chuyển sang BR-03) | FR-C02, FR-C04 |
| BR-02 | Only an Admin can approve, reject, publish or roll back a content version. | Action enabler | R1 FE-07, LI-7 | Thu hẹp: phần quyền khác chuyển sang ma trận phân quyền, BR-26, BR-27 | FR-C03, FR-C04, FR-C06 |
| BR-03 | A version can be published only from the Approved state with a bundle checksum unchanged since validation. | Constraint | R1 FE-07 | Bỏ câu "review bypass" | FR-C04 |
| BR-04 | At most one content version is Published at any time. | Constraint | R1 FE-07 | Câu thứ hai chuyển sang BR-28 | FR-C04, FR-C06 |
| BR-05 | A published content snapshot is never modified; changes require a new Draft or clone. | Constraint | Quyết định nhóm | Gộp thành 1 câu | FR-C01, FR-C05 |
| BR-06 | A game session uses exactly one compatible content snapshot taken from the remote, cached or built-in source. | Constraint | R1 FE-08 | Câu thứ hai chuyển sang BR-29 | FR-I01 |
| BR-07 | Each participating enemy receives exactly one tactical target, and no exclusive target is assigned to two enemies. | Constraint | R1 FE-05 | Viết lại | FR-A01 |
| BR-08 | A coordination request that has no valid plan within 120 ms is solved by the local greedy solver. | Action enabler | R1 FE-05 | Thêm con số 120 ms; phần ghi nhãn chuyển sang BR-10 | FR-A01, FR-A02 |
| BR-09 | A plan that is obsolete or infeasible on arrival is discarded and not applied. | Constraint | Quyết định nhóm | Bỏ câu thứ hai | FR-A01 |
| BR-10 | Every coordination result records the requested solver, the solver actually used and the fallback reason if any. | Fact | R1 FE-10; R2 1.2 "Research quality" | Gộp thành 1 câu | FR-A01, FR-A02 |
| BR-11 | Telemetry stores only anonymous install and session IDs and never names, email addresses, free text or hardware identifiers. | Constraint | R1 FE-09, LI-6 | Giữ ý | FR-I02 |
| BR-12 | Re-uploading an accepted session or event does not duplicate counts, events or coordination results. | Constraint | Quyết định nhóm | Giữ ý | FR-I02 |
| BR-13 | An AI comparison groups only observations with the same content version, data source and solver configuration. | Constraint | R1 FE-10; PB-04 | Câu thứ hai chuyển sang BR-30 | FR-W04 |
| BR-14 | A benchmark run with the same seed and parameters reproduces the same problem instance. | Fact | R2 1.2 "results are reproducible from fixed seeds" | Câu thứ hai trùng OR-1, bỏ | FR-A02 |
| BR-15 | Each web account has exactly one role: Admin, Designer or Analyst. | Constraint | R1 LI-7 | Phần deactivation chuyển sang BR-31 | FR-W01, FR-W02 |
| BR-16 | Tutorial checkpoints never write to campaign save slots. | Constraint | Quyết định nhóm | Câu về envelope chuyển sang mục 6 (interface) | FR-G01, FR-G02 |
| BR-17 | While a dialogue, cinematic, healing, reload or mission lock is active, conflicting player actions are rejected and objectives do not advance. | Constraint | Quyết định nhóm | Giữ ý | FR-G01, FR-G03, FR-G04 |
| BR-18 | On Map 1, manual or quick saving is blocked while an alerted or living guard is within 18 m of the player. | Constraint | Quyết định nhóm | Đưa con số 18 m từ FR-G02 vào; phần Map 2 chuyển sang BR-32, ghi lỗi chuyển sang BR-33 | FR-G02 |
| BR-19 | Inventory, loot, crafting, trade and repair operations never create or remove items except through a committed generation, consumption or exchange. | Constraint | Quyết định nhóm | Giữ ý | FR-G05, FR-G06, FR-G08 |
| BR-20 | A silent takedown requires a living, unaware target approached from behind within [cần số] m with an unobstructed path. | Action enabler | Proposal 3.1.c (theo RequirementsBaseline.md §2); R1 FE-02 | Thêm khoảng cách [cần số]; phần xác chết chuyển sang BR-34 | FR-G04 |
| BR-21 | Shooting XP is awarded for qualifying lethal gun hits, Stealth XP for eligible takedowns and Engineering XP for paid full repairs. | Computation | R1 FE-03 "usage-based skill progression" | Câu thứ hai chuyển sang BR-35 | FR-G07 |
| BR-22 | **Deprecated** → câu phạm vi chuyển sang R1 mục 5 / R3 1.1; quy tắc giao dịch thành BR-36 | — | — | Không phải quy tắc nghiệp vụ | — |
| BR-23 | A content change with a missing or outdated revision number is rejected without any change. | Constraint | Quyết định nhóm | "Rejected reopens Draft" và "rollback is not a status" chuyển sang state machine (R3 4.4) | FR-C01…FR-C06 |
| BR-24 | Web accounts are created only by an Admin; public registration is not available. | Constraint | R1 LI-7 | Phần tự hạ quyền chuyển sang BR-37, thu hồi phiên chuyển sang BR-38 | FR-W01, FR-W02 |
| BR-25 | A new or cloned solver configuration starts inactive. | Constraint | Quyết định nhóm | Phần còn lại chuyển sang BR-39, BR-40 | FR-W04 |
| BR-26 | Only an Admin or Analyst can create, change or activate a solver configuration. | Action enabler | Quyết định nhóm | Tách từ BR-02 | FR-W04 |
| BR-27 | Only an Admin or Analyst can export raw analytics datasets. | Action enabler | Quyết định nhóm | Tách từ BR-02 | FR-W03 |
| BR-28 | Publishing or rolling back a version archives the previously published version. | Inference | R1 FE-07 | Tách từ BR-04 | FR-C04, FR-C06 |
| BR-29 | Invalid remote content never replaces the last valid cached bundle. | Constraint | R1 FE-08 | Tách từ BR-06 | FR-I01 |
| BR-30 | Each AI comparison states whether fallback observations are included or excluded. | Constraint | R1 FE-10 | Tách từ BR-13 | FR-W04 |
| BR-31 | A deactivated account cannot sign in, and its authored content and history are retained. | Constraint | Quyết định nhóm | Tách từ BR-15 | FR-W02 |
| BR-32 | On Map 2, manual or quick saving is blocked during dialogue, reload, healing or chapter locks. | Constraint | Quyết định nhóm | Tách từ BR-18 | FR-G02 |
| BR-33 | A failed save write leaves the previous completed save unchanged. | Constraint | Proposal G02 save/load (RequirementsBaseline.md §3) | Tách từ BR-18 | FR-G02 |
| BR-34 | An action on a dead target awards no XP and no repeat loot. | Constraint | Quyết định nhóm | Tách từ BR-20 | FR-G04, FR-G07 |
| BR-35 | Failing a mission rolls back the Shooting and Stealth XP earned in that attempt, while paid Engineering XP is kept. | Computation | Quyết định nhóm | Tách từ BR-21 | FR-G07 |
| BR-36 | A trade either completes in full or changes neither the inventory nor the payment. | Constraint | R1 FE-03 [chờ 0.2] | Thay BR-22 | FR-G08 |
| BR-37 | An Admin cannot deactivate or demote their own account. | Constraint | Quyết định nhóm | Tách từ BR-24 | FR-W02 |
| BR-38 | Changing an account's role, active state or password revokes all of its active sessions. | Action enabler | Quyết định nhóm | Tách từ BR-24 | FR-W01, FR-W02, FR-W06 |
| BR-39 | A solver configuration referenced by any result cannot be deleted or have its algorithm parameters changed. | Constraint | R1 FE-06 "compared fairly" (Summary of the gap b) | Tách từ BR-25; gộp ý "used configurations cannot be deleted" của FR-W04 | FR-W04 |
| BR-40 | All active solver configurations use the same time budget and QUBO weights. | Constraint | R1 FE-06; Summary of the gap (b) | Tách từ BR-25 | FR-W04 |
| BR-41 | A session upload larger than 2 MiB is rejected as a permanent error. | Constraint | Quyết định nhóm (R3 3.1.4 #8) | Mới, đưa con số vào BR | FR-I02 |
| BR-42 | The client keeps at most 50 pending telemetry sessions and reports every session it drops. | Constraint | Quyết định nhóm (R3 FR-I02, RE-3) | Mới, đưa con số vào BR | FR-I02 |
| BR-43 | The player bag has 40 cells arranged in an 8 by 5 grid. | Fact | Quyết định nhóm (R3 G05, FR-G05) | Mới | FR-G05 |
| BR-44 | The campaign has three manual save slots, one quick slot and one separate exit autosave. | Fact | Quyết định nhóm (R3 FR-G02) | Mới | FR-G02 |
| BR-45 | A content code cannot change after its record is created. | Constraint | Quyết định nhóm (R3 FR-C01 "Codes are immutable after creation") | Mới, cho exception của UC-03 | FR-C01 |
| BR-46 | A content record that another record references cannot be deleted. | Constraint | Quyết định nhóm (R3 FR-C01) | Mới, cho exception của UC-03 | FR-C01 |
| BR-47 | Content can be edited only while its version is Draft or Rejected. | Constraint | Quyết định nhóm (R3 FR-C01) | Mới, guard của state machine | FR-C01, FR-C02 |
| BR-48 | Rejecting a content version requires a non-blank review note. | Constraint | Quyết định nhóm (R3 FR-C03) | Mới | FR-C03 |
| BR-49 | Rolling back a published version requires a non-blank reason. | Constraint | Quyết định nhóm (R3 FR-C04) | Mới | FR-C06 |
| BR-50 | Only a version that was published before can be a rollback target. | Constraint | Quyết định nhóm (R3 FR-C04) | Mới | FR-C06 |
| BR-51 | A weapon whose condition is zero cannot fire until it is repaired. | Constraint | R1 FE-01 (weapon durability and repair) | Mới | FR-G03, FR-G06 |
| BR-52 | The boss calls reinforcements when its health falls below 50%. | Action enabler | Proposal 3.1.c (theo RequirementsBaseline.md §2) | Mới | FR-A01 |
| BR-53 | A save that fails envelope or version validation is never partially restored. | Constraint | Quyết định nhóm (R3 4.1.4) | Mới | FR-G02 |
| BR-54 | A content record is saved only if every field is within its allowed range and every reference points to a record in the same version. | Constraint | Quyết định nhóm (R3 FR-C01) | Mới; BR-01 kiểm cả bundle khi submit/publish, BR-54 kiểm từng bản ghi khi lưu | FR-C01 |

Tổng: 54 mã, 53 hiệu lực (BR-22 Deprecated). BR-45…BR-54 thêm ngày 04/12 khi viết đặc tả UC, để mỗi exception flow có BR dẫn tới.

Không đưa vào BR, chuyển sang R3 mục 8 (Ràng buộc): giới hạn QAOA. R3 ghi "18 qubits in the current solver" còn R1 LI-4 ghi "up to about 20 binary variables"; phải thống nhất một con số.

---

## 7. FR — Yêu cầu chức năng (R3 4.3)

Cập nhật 06/12/2026 khi viết R3 mục 4.3: mỗi FR một ý, nên một số FR cũ được tách. Mã cũ giữ cho phần đầu, phần tách ra lấy mã mới. Tiêu chí Given/When/Then của từng FR nằm trong file docx R3 mục 4.3 (mã FR-xxx.n).

| Mã | Yêu cầu | Ưu tiên | UC | BR | Nguồn gốc |
|---|---|---|---|---|---|
| FR-G01 | The game shall let the player start a new campaign and choose to play or skip the tutorial. | Must | UC-26 | BR-16 | Giữ mã (phần đầu của FR cũ) |
| FR-G09 | The game shall move the character relative to the camera and let the player turn and zoom the camera with the mouse. | Must | UC-29 | BR-17 | Giữ mã (phần đầu của FR cũ) |
| FR-G10 | The game shall advance an objective only when the required interaction succeeds. | Must | UC-29 | BR-17 | Giữ mã (phần đầu của FR cũ) |
| FR-G16 | The game shall move the campaign to Map 2 with the carried campaign state when the Map 1 outcome is committed. | Must | UC-29 | BR-19 | Tách từ FR-G10 (sang Map 2) |
| FR-G11 | The game shall show mission failure feedback and let the player retry from the mission checkpoint. | Must | UC-29 | BR-35 | Tách từ FR-G10 (thất bại nhiệm vụ) |
| FR-G02 | The game shall save campaign progress to one of three manual slots, the quick slot or the exit autosave. | Must | UC-28 | BR-18, BR-32, BR-33, BR-44 | Giữ mã (phần đầu của FR cũ) |
| FR-G12 | The game shall load a compatible save and restore its scene and committed state. | Must | UC-27 | BR-19, BR-35, BR-53 | Tách từ FR-G02 (tải) |
| FR-G03 | The game shall resolve each shot from the equipped weapon's statistics and apply damage only along an unobstructed line of fire. | Must | UC-30 | BR-17, BR-51 | Giữ mã (phần đầu của FR cũ) |
| FR-G17 | The game shall move rounds from the reserve to the magazine without creating ammunition. | Must | UC-30 | BR-17, BR-19 | Tách từ FR-G03 (nạp đạn) |
| FR-G13 | The game shall block enemy shots that hit an obstacle between the enemy and the crouching or prone player. | Must | UC-34 | BR-17 | Tách từ FR-G03 (nấp) |
| FR-G04 | The game shall perform a silent takedown only on a living, unaware target approached from behind within range. | Must | UC-33 | BR-20, BR-34 | Giữ mã (phần đầu của FR cũ) |
| FR-G05 | The game shall let the player move, stack, split, equip and drop items in the bag. | Must | UC-40 | BR-19, BR-43 | Giữ mã (phần đầu của FR cũ) |
| FR-G14 | The game shall add looted items to the bag and place items that do not fit in a recoverable pile at the player's position. | Must | UC-40 | BR-19 | Tách từ FR-G05 (nhặt đồ) |
| FR-G06 | The game shall craft a recipe output after taking the required materials exactly once. | Must | UC-35 | BR-19 | Giữ mã (phần đầu của FR cũ) |
| FR-G15 | The game shall restore weapon condition using materials, within the configured cap for field repair. | Must | UC-36 | BR-19, BR-21, BR-51 | Tách từ FR-G06 (sửa vũ khí) |
| FR-G07 | The game shall award Shooting, Engineering and Stealth XP for qualifying actions and apply each level's bonus. | Must | UC-38 | BR-21, BR-34, BR-35 | Giữ mã (phần đầu của FR cũ) |
| FR-G08 | The game shall exchange items with an available trader only when payment and bag space are both sufficient. | Must [chờ 0.2] | UC-37 | BR-19, BR-36 | Giữ mã (phần đầu của FR cũ) |
| FR-G18 | The game shall let the player change key bindings and keep them after a restart. | Could | — | — | Baseline extension ở rev 1.1 (rebinding) |
| FR-A01 | Each enemy shall run the behaviour states Patrol, Investigate, SpotPlayer, TakeCover, Engage and Retreat. | Must | UC-31 | — | Giữ mã (phần đầu của FR cũ) |
| FR-A07 | Enemies shall detect the player by sight within their view and by noise events, and real occlusion shall block sight. | Must | UC-29, UC-31 | — | Tách từ FR-G04 (phát hiện) |
| FR-A03 | The game shall assign each participating enemy one tactical target by solving a constrained QUBO problem. | Must | UC-32 | BR-07, BR-09 | Tách từ FR-A01 (giao mục tiêu QUBO) |
| FR-A04 | The game shall solve the problem with the local greedy solver when no valid plan arrives within 120 ms. | Must | UC-32 | BR-08, BR-10 | Tách từ FR-A01 (fallback greedy) |
| FR-A02 | The game shall record, for every coordination result, the requested solver, the solver actually used, latency, feasibility and fallback reason. | Must | UC-32, UC-25 | BR-10 | Giữ mã (phần đầu của FR cũ) |
| FR-A06 | The boss shall relocate, throw cover-breaking grenades and call reinforcements when its health falls below 50%. | Must | UC-31 | BR-52 | Tách từ FR-G03 (boss) |
| FR-A05 | The research tools shall regenerate the same problem instance from the same seed and parameters. | Must | — (NS-10) | BR-14 | Tách từ FR-A02 (benchmark) |
| FR-C01 | The web platform shall let a Designer edit the items, weapons, consumables, skills, loot tables, enemy types, maps, recipes and quests of a Draft. | Must | UC-03 | BR-23, BR-45, BR-46, BR-47, BR-54 | Giữ mã (phần đầu của FR cũ) |
| FR-C07 | The web platform shall copy a version into a new Draft with new record IDs and remapped internal references. | Must | UC-03 | BR-05 | Tách từ FR-C05 (clone) |
| FR-C05 | The web platform shall list content versions with their status, author and dates, one page at a time. | Must | UC-04 | — | Giữ mã (phần đầu của FR cũ) |
| FR-C08 | The web platform shall show the field differences between two versions by content code. | Must | UC-05 | BR-45 | Tách từ FR-C05 (so sánh) |
| FR-C02 | The web platform shall check a version's bundle against the schema, value ranges and same-version references and list every error. | Must | UC-16 | BR-01 | Giữ mã (phần đầu của FR cũ) |
| FR-C09 | The web platform shall move a validated, unchanged Draft to InReview and lock its content. | Must | UC-06 | BR-01, BR-47 | Tách từ FR-C02 (nộp duyệt) |
| FR-C03 | The web platform shall let an Admin approve or reject an InReview version with a review note. | Must | UC-14 | BR-02, BR-48 | Giữ mã (phần đầu của FR cũ) |
| FR-C04 | The web platform shall make an Approved version the only Published version and archive the previous one in one transaction. | Must | UC-15 | BR-02, BR-03, BR-04, BR-28 | Giữ mã (phần đầu của FR cũ) |
| FR-C06 | The web platform shall make a previously published version Published again when an Admin gives a reason. | Must | UC-17 | BR-02, BR-05, BR-49, BR-50 | Giữ mã (phần đầu của FR cũ) |
| FR-W01 | The web platform shall sign in an active account with a username or email and a password and open the workspace of its role. | Must | UC-01 | BR-15, BR-31 | Giữ mã (phần đầu của FR cũ) |
| FR-W05 | The web platform shall revoke the current session when the user logs out. | Must | UC-02 | — | Giữ mã (phần đầu của FR cũ) |
| FR-W08 | The web platform shall issue one new access token per valid refresh token and reject a reused refresh token. | Must | — (NS-11) | BR-38 | Tách từ FR-W01 (refresh) |
| FR-W06 | The web platform shall let a signed-in user change their own password after confirming the current one. | Should | UC-39 | BR-38 | Giữ mã (phần đầu của FR cũ) |
| FR-W07 | The web platform shall show forbidden, not-found, loading, empty and recoverable error states. | Should | — | — | Giữ mã (phần đầu của FR cũ) |
| FR-W02 | The web platform shall let an Admin create an account with a unique username and email and exactly one role, and update its details. | Must | UC-18 | BR-15, BR-24, BR-37, BR-38 | Giữ mã (phần đầu của FR cũ) |
| FR-W09 | The web platform shall let an Admin deactivate and reactivate an account while keeping its history. | Must | UC-18 | BR-31, BR-37, BR-38 | Tách từ FR-W02 (khóa/mở) |
| FR-W10 | The web platform shall let an Admin reset another user's password. | Should | UC-18 | BR-38 | Tách từ FR-W02 (đặt lại mật khẩu) |
| FR-W11 | The web platform shall show death and detection events of one map as a heatmap of spatial cells. | Must | UC-22 | BR-11 | Tách từ FR-W03 (heatmap) |
| FR-W03 | The web platform shall show the mission funnel, weapon usage and stealth/combat distribution for the selected filters. | Must | UC-23 | BR-11 | Giữ mã (phần đầu của FR cũ) |
| FR-W12 | The web platform shall export the supported raw analytics datasets as CSV. | Should | UC-23 | BR-27 | Tách từ FR-W03 (xuất CSV) |
| FR-W04 | The web platform shall compare solver outcomes only within the same content version, data source and solver configuration. | Must | UC-24 | BR-10, BR-13, BR-30 | Giữ mã (phần đầu của FR cũ) |
| FR-W13 | The web platform shall let an Analyst or Admin create, clone, activate, rename and deactivate solver configurations. | Must | UC-25 | BR-25, BR-26, BR-39, BR-40 | Tách từ FR-W04 (cấu hình solver) |
| FR-W14 | The web platform shall start a replay run of stored observations. | Could | — | — | Baseline extension ở rev 1.1 (replay launch) |
| FR-I01 | The game shall download the current manifest and published bundle at session start and skip the download when the checksum is unchanged. | Must | — (NS-01) | BR-06 | Giữ mã (phần đầu của FR cũ) |
| FR-I03 | The game shall use the last valid cached bundle, or the built-in content, when the published bundle cannot be used. | Must | — (NS-02) | BR-06, BR-29 | Tách từ FR-I01 (cache/built-in) |
| FR-I04 | The game shall register each online session with the backend and keep a local session ID when offline. | Must | — (NS-06) | BR-11 | Tách từ FR-I02 (đăng ký phiên) |
| FR-I02 | The game shall record allowed telemetry events with a client event ID and anonymous context. | Must | — (NS-07) | BR-11 | Giữ mã (phần đầu của FR cũ) |
| FR-I05 | The game shall upload finished sessions from a disk queue and retry transient failures after a backoff interval. | Must | — (NS-08) | BR-12, BR-41, BR-42 | Tách từ FR-I02 (upload) |

Tổng: 53 FR, trong đó 47 Must (kể cả FR-G08 chờ 0.2), 4 Should (FR-W06, W07, W10, W12), 2 Could (FR-G18, W14).

## 8. UI — Màn hình (R3 mục 5)

| Mã | Màn hình | Mã rev 1.1 | FR | Actor |
|---|---|---|---|---|
| UI-01 | Boot and loading | G01 | FR-I01, FR-I03 | Player |
| UI-02 | Main menu and tutorial choice | G02 | FR-G01, FR-G12 | Player |
| UI-03 | Tutorial | G03 | FR-G01 | Player |
| UI-04 | Map HUD | G04 | FR-A01, FR-A06, FR-A07, FR-G03, FR-G04, FR-G09, FR-G10, FR-G13, FR-G14, FR-G17 | Player |
| UI-05 | Inventory and equipment | G05 | FR-G05, FR-G14 | Player |
| UI-06 | Crafting and repair | G06 | FR-G06, FR-G15 | Player |
| UI-07 | Skills | G07 | FR-G07 | Player |
| UI-08 | Quest journal and maps | G08 | FR-G10 | Player |
| UI-09 | Pause and save/load | G09 | FR-G02, FR-G12 | Player |
| UI-10 | Failure and chapter events | G10 | FR-G11, FR-G16 | Player |
| UI-11 | Login | W01 | FR-W01, FR-W05 | Guest |
| UI-12 | Content authoring | W02 | FR-C01, FR-C02, FR-C09 | Designer |
| UI-13 | Versions and compare | W03 | FR-C04, FR-C05, FR-C06, FR-C07, FR-C08 | Designer, Admin |
| UI-14 | Reviews | W04 | FR-C03 | Admin |
| UI-15 | Users | W05 | FR-W02, FR-W09, FR-W10 | Admin |
| UI-16 | Analytics | W06 | FR-W03, FR-W04, FR-W11, FR-W12, FR-W13 | Analyst, Designer, Admin |
| UI-17 | Change password | W07 | FR-W06 | Authenticated User |
| UI-18 | Access and error states | W08 | FR-W07 | Mọi người dùng web |
| UI-19 | Trader / Safe Camp services | Tách từ P01 | FR-G08 | Player [chờ 0.2] |

P01 "Baseline extensions" không phải màn hình, bỏ. Rebinding và replay launch chỉ cấp mã UI khi được làm.

## 9. NS — Chức năng không màn hình (R3 4.5)

Số thứ tự trùng với 3.1.4 của rev 1.1, nên các ô "NS01–NS08" trong ma trận cũ vẫn đúng.

| Mã | Chức năng | Trigger | FR |
|---|---|---|---|
| NS-01 | Content acquisition | Game client khởi tạo phiên chơi mới | FR-I01 |
| NS-02 | Cache and recovery | NS-01 thất bại hoặc bundle không hợp lệ | FR-I03 |
| NS-03 | Content validation | Designer bấm Validate/Submit; Admin bấm Publish | FR-C02 |
| NS-04 | Squad coordination | Địch phát hiện người chơi, tình huống chiến thuật đổi, hoặc Timer hết cooldown | FR-A02, FR-A03 |
| NS-05 | Solver recovery | Quá 120 ms, solver không phản hồi hoặc trả lời không hợp lệ | FR-A02, FR-A04 |
| NS-06 | Session registration | Bắt đầu phiên chơi khi có mạng | FR-I04 |
| NS-07 | Telemetry pipeline | Mỗi sự kiện gameplay được phép ghi | FR-I02 |
| NS-08 | Session upload | Kết thúc phiên chơi; Timer retry theo backoff | FR-I05 |
| NS-09 | Analytics aggregation | Người dùng web mở hoặc lọc trang Analytics | FR-W03, FR-W04, FR-W11 |
| NS-10 | Research tools | Nhà nghiên cứu chạy benchmark/replay cục bộ | FR-A05 |
| NS-11 | Authentication | Yêu cầu login, refresh, logout | FR-W01, FR-W08 |
| NS-12 | Local persistence | Người chơi lưu, hoặc thoát game (autosave) | FR-G02, FR-G12 |
| NS-13 | Publication history | Publish hoặc rollback được commit | FR-C04, FR-C06 |

## 10. NFR — Yêu cầu phi chức năng (R3 mục 7)

| Mã | Chỉ số và ngưỡng | Từ rev 1.1 |
|---|---|---|
| NFR-01 | Frame rate ≥ 60 FPS at 1920×1080 on the reference PC | PE-1 |
| NFR-02 | Coordination p95 request-to-apply latency ≤ 120 ms; no coordinator-caused frame > 33 ms | PE-2 |
| NFR-03 | Launch to interactive menu ≤ 15 s | PE-3 |
| NFR-04 | API p95 ≤ 500 ms for content CRUD and ≤ 2 s for analytics over 10,000 sessions | PE-4 |
| NFR-05 | Mission starts from built-in or cached content in 100% of backend-unavailable trials ([cần số] lần thử) | RE-1 |
| NFR-06 | 0 unreadable saves after [cần số] interrupted-write trials | RE-5 |
| NFR-07 | Web availability ≥ 99% over the recorded observation window | RE-6 |
| NFR-08 | New Designer changes, validates and submits a weapon stat in ≤ 10 min after a 15-minute walkthrough | UA-1 |

Các mục còn lại của rev 1.1:

| Mã cũ | Chuyển sang |
|---|---|
| UA-2, UA-3 | Tiêu chí chấp nhận của FR-C02, FR-C04, FR-W02 |
| UA-4 | Tiêu chí chấp nhận của FR-G05, FR-G10 (1280×720) |
| UA-5 | FR rebinding (Could) |
| RE-2 | Tiêu chí của FR-A01; BR-08 |
| RE-3 | BR-42 |
| RE-4 | BR-04, BR-28; tiêu chí FR-C04 |
| RE-7 | R5 (tiêu chí phát hành) |
| PE-5, PE-6 | R5 kế hoạch kiểm thử hiệu năng; PE-6 thuộc phạm vi nghiên cứu |
| SE-1, SE-2 | BR-02, BR-26, BR-27, BR-38; tiêu chí FR-W01 |
| SE-3 | R3 mục 8 (ràng buộc HTTPS, CORS) |
| SE-4 | BR-11 |
| SE-5 | Tiêu chí FR-C04, FR-C06 |
| CM-1 | R3 mục 8 (Windows 10+ 64-bit; trình duyệt) |
| CM-2, CM-3, CM-4 | R4 (ADR và thiết kế contract) |

## 10b. AI — Yêu cầu AI (R3 4.6)

Thêm 06/12/2026. AI-01 trùng nội dung với NFR-02 và chỉ dẫn sang NFR-02, không định nghĩa lại. Bảng xử lý khi AI sai hoặc không phản hồi nằm trong docx R3 mục 4.6.2.

| Mã | Yêu cầu | Chỉ số và ngưỡng | Nguồn |
|---|---|---|---|
| AI-01 | Coordination responds in time. | p95 request-to-apply latency ≤ 120 ms; no coordinator-caused frame above 33 ms (defined as NFR-02). | Report 1 FE-05; NFR-02 |
| AI-02 | Every applied plan is feasible. | 100% of applied plans give each participating enemy one target with no shared exclusive target. | BR-07; Report 2 §1.2 |
| AI-03 | Every solver passes the feasibility check on the benchmark. | 100% of benchmark instances solved feasibly or flagged infeasible, per solver. | Report 2 §1.2 |
| AI-04 | The QUBO model matches the objective. | 0 assignments where QUBO energy differs from the objective value. | Report 2 §1.2 |
| AI-05 | Experiments are reproducible. | 100% of reruns with the same seed and parameters produce the same instance. | BR-14; Report 2 §1.2 |
| AI-06 | Every result says which solver produced it. | 100% of coordination results carry the requested solver, actual solver and fallback reason when one applies. | BR-10 |
| AI-07 | Fallback is visible in the results. | Fallback rate reported for every configuration and experiment. [Maximum fallback rate, if the team sets one] | BR-13, BR-30 |
| AI-08 | QAOA stays off the real-time path. | QAOA runs offline only, on instances of at most 18 qubits. | Report 1 LI-3, LI-4 (LI-4 sửa thành 18 qubit ngày 06/12, theo `max_qubits=18` trong shadowvale-solver `svl_solver/solvers/qaoa.py`) |

## 11. ADR và TC

**ADR** (định nghĩa ở R4 bảng 1.8, bản sửa 06/12; R3 mục 8 không ghi lựa chọn công nghệ):

| Mã | Quyết định | Trạng thái |
|---|---|---|
| ADR-01 | Third-person camera thay cho 2.5D isometric trong proposal | [chờ 0.2] |
| ADR-02 | ASP.NET Core Web API + EF Core thay cho Python FastAPI trong proposal | [chờ 0.2] |
| ADR-03 | PostgreSQL cho nội dung, tài khoản và telemetry | Đề xuất |
| ADR-04 | React + TypeScript cho nền tảng web | Đề xuất |
| ADR-05 | Solver chạy dạng Python sidecar cục bộ (127.0.0.1:8001), ngoài vòng quyết định của backend web | Đề xuất |
| ADR-06 | Greedy chạy trong Unity làm đường dự phòng | Đề xuất |
| ADR-07 | QAOA chạy bằng NumPy statevector thay vì Qiskit/Aer như R2 ghi | Đã đối chiếu mã nguồn 06/12 (`qaoa.py`; Qiskit chỉ là gói tùy chọn trong `pyproject.toml`); R2 6.3 đã sửa |

**TC** (định nghĩa ở R5): đặt mã theo dạng `TC-<mã FR>-<số>`, ví dụ `TC-C03-01`. Các kịch bản TC-G01…TC-I02 ở R3 5.6 rev 1.1 trở thành nhóm test case của FR cùng tên. R3 mục 9 chỉ dẫn mã TC, không chép nội dung.

Đã định nghĩa ở R5 bản sửa 06/12 (mục 4):
- 102 test case FR: mỗi tiêu chí `FR-xxx.n` của R3 4.3 thành `TC-xxx-0n` (91 ca); 6 FR Should/Could không có tiêu chí (G18, W06, W07, W10, W12, W14) mỗi FR một ca `-01`; FR-A04 thêm `TC-A04-03`…`TC-A04-07` cho 5 tình huống lỗi solver của R3 4.6.2 (tình huống quá 120 ms đã là `TC-A04-01`).
- Thủ tục đo phi chức năng và AI, mỗi yêu cầu một ca: `TC-NFR01-01`…`TC-NFR08-01`, `TC-AI01-01`…`TC-AI08-01`.
- Mục R3 chuyển sang R5: `TC-PE05-01` (thông lượng 50 lượt tải/phút), `TC-PE06-01` (QAOA ngoại tuyến), `TC-SE03-01` (HTTPS, CORS), `TC-CM01-01` (ma trận Windows/trình duyệt). Ngưỡng lấy nguyên từ R3 rev 1.1.

---

## 12. Việc cần chốt trước khi dùng bảng này

1. Bước 0.2 với giảng viên: góc nhìn, backend, Safe Camp/trade, danh sách lớp vũ khí và solver (R1 có tabu search, R3 không có).
2. Python solver nằm trong hay ngoài ranh giới hệ thống trên Context diagram.
3. Gộp UC-30 với UC-31 hay giữ riêng.
4. Điền các ô [cần số]: tầm takedown (BR-20), số lần thử của NFR-05 và NFR-06.
5. ~~Thống nhất giới hạn QAOA~~ — xong 06/12: 18 qubit theo mã solver, đã sửa R1 LI-4, R2 WBS 4.4, R3 AI-08.
6. Ghi các "Quyết định nhóm" vào biên bản họp để có nguồn dẫn.

## 13. Lịch sử sửa bảng mã

| Ngày | Người sửa | Thay đổi |
|---|---|---|
| 04/12/2026 | (điền tên) | Bản nháp đầu tiên từ R1, R2, R3 rev 1.1 |
| 04/12/2026 | (điền tên) | Thêm BR-45…BR-54; sửa BR-39; UC-03 bỏ include UC-16 (kiểm tra khi lưu là BR-54, không phải kiểm bundle) |
| 06/12/2026 | (điền tên) | Viết lại mục 7 FR: tách thành 53 FR mỗi FR một ý (thêm FR-G11…G18, A03…A07, C07…C09, W08…W14, I03…I05); FR-G14 nay là nhặt đồ (phát hiện người chơi chuyển sang FR-A07) |
| 06/12/2026 | (điền tên) | Thêm tiền tố AI và AI-01…AI-08 khi viết R3 mục 4.6 |
| 06/12/2026 | (điền tên) | Hoàn thành bản sửa R3 đủ mục 1–9 (Docs/SRS/Report3_SRS_BanSua_2026-12-06.docx); không thêm mã mới ngoài AI-xx |
| 06/12/2026 | (điền tên) | Sửa R4 (thiết kế: ADR-01…07 ở bảng 1.8, CSDL 23 bảng, thiết kế chi tiết WF-01…05) và R5 (kế hoạch test; định nghĩa mã TC như mục 11; kết quả test tự động thật ngày 06/12). File: Docs/SRS/Report4_SoftwareDesign_BanSua_2026-12-06.docx, Report5_TestDocumentation_BanSua_2026-12-06.docx; script ở Docs/SRS/report45_build |
| 06/12/2026 | (điền tên) | Sửa R1 (mục 5 mới: 5.1 vision, 5.2 PB/OBJ, 5.3 Context diagram, 5.4 WF, 5.5 FE, 5.6 LI; khai báo AI) và R2 (OBJ + thước đo ở 1.2, 37→30 UC, công nghệ solver theo mã, mục 7 theo dõi và kiểm soát thay đổi, mục 8 chính sách AI). R3 bỏ các ô vàng chờ số mục R1/R2. Không thêm mã mới. File: Docs/SRS/Report1_ProjectIntroduction_BanSua_2026-12-06.docx, Report2_ProjectManagementPlan_BanSua_2026-12-06.docx; script ở Docs/SRS/report12_build |
