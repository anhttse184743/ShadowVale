import { H1, H2, Text, Link, Stack, useHostTheme } from "cursor/canvas";

const revisions = [
  [
    "Game Unity",
    "a875efd6",
    "https://github.com/anhttse184743/ShadowVale/tree/a875efd63cbb1d0e19ca21016f7273240f5ef9d2"
  ],
  [
    "Web quản trị và API",
    "60eff1f1",
    "https://github.com/dangkhoa31204/ShadowVale_web/tree/60eff1f1b77a9152c7f24f8732c47b702301d0b1"
  ],
  [
    "Solver Python",
    "0011756a",
    "https://github.com/anhttse184743/shadowvale-solver/tree/0011756ae78eebe97ebeedebe4c8d4344b79672d"
  ]
] as const;
const highlights = [
  [
    "Phân biệt nội dung thiết kế và tiến trình thật",
    "Web có Quest Definition, objective, prerequisite và reward. Map 1 dùng stage/cờ và Map 2 dùng task/phase trong gói Unity. Tách hai nhóm này vì web publish hiện chưa điều khiển chung chiến dịch Unity.",
    [
      "quest",
      "questDeps",
      "map1Quest",
      "map2Story",
      "qaLimit"
    ]
  ],
  [
    "Đặt đúng tên cho cấu hình địch",
    "Đổi Enemy Parameters thành Enemy Placement nếu ô thể hiện vị trí, squad, tuyến tuần tra và điều kiện spawn phía web. Thông số archetype/FSM thuộc Enemy Type. Unity Main áp dụng một số thiết lập lên địch và scene đã có.",
    [
      "place",
      "enemy",
      "enemyMap",
      "applies"
    ]
  ],
  [
    "Giữ quy tắc gán bảng loot theo tag",
    "MapLootTable là quan hệ thật ở backend. Nên đổi Loot Assignment thành Map Loot Table và ghi rõ Container Tag. Nếu gộp vào Container, cần bảo toàn thông tin map–tag–bảng. Web cho phép nhiều bảng với cùng map/tag, còn Unity Map 1 giữ hàng được áp cuối. Nếu thiết kế mỗi tag dùng đúng một bảng, thống nhất ràng buộc theo cặp map–tag.",
    [
      "assign",
      "unique",
      "catalog",
      "maploot"
    ]
  ],
  [
    "Tách save cục bộ khỏi người chơi telemetry",
    "Dùng Save Slot → Scene/Map và Save Slot → Gameplay Snapshot. Retry checkpoint nằm trong lần chơi. Telemetry Player đại diện cho cài đặt ẩn danh, còn Designer/Admin/Analyst là vai trò của User trên web.",
    [
      "slots",
      "resume",
      "retry",
      "player",
      "user"
    ]
  ],
  [
    "Thể hiện đúng publish và phần Unity nhận",
    "Bổ sung Parent Content Version, Publication History, Weapon và Consumable. Vũ khí dùng đạn và Enemy Type có thể có vũ khí. Publish tác động vào các trường Unity hỗ trợ như thông số vũ khí, loot, medkit, recipe, Engineering và trade. Quest, spawn mới và điều kiện skill/station tổng quát còn giới hạn.",
    [
      "version",
      "history",
      "weapon",
      "consumable",
      "enemy",
      "qa",
      "qaLimit"
    ]
  ],
  [
    "Vẽ đúng hai ngữ cảnh sử dụng solver",
    "Thêm Solver Configuration được gán tùy chọn vào Game Session. Kết quả squad có cấu hình bắt buộc khi lưu, cùng dấu hiệu fallback. Benchmark ngoại tuyến dùng cấu hình lần chạy và variant của Python. Mã Main được rà chưa xác nhận luồng import CSV benchmark lên web.",
    [
      "session",
      "result",
      "variant",
      "bench",
      "registry",
      "webAnalyticsStore"
    ]
  ],
  [
    "Ghi đúng quyền analytics",
    "Cả ba role trên web xem thống kê tổng hợp. Analyst và Admin xuất dữ liệu chi tiết. Nếu sơ đồ muốn bao quát phân quyền, nối vai trò tới khả năng đọc Analytics thay vì chỉ Telemetry Event.",
    [
      "analytics",
      "role"
    ]
  ]
] as const;
const pipeline = [
  [
    "Web quản trị → API phát hành",
    "Designer thao tác trên nháp. Admin duyệt, publish hoặc rollback. Backend dựng gói versioned cho client game và lưu lịch sử phát hành.",
    [
      "webRoles",
      "history",
      "api"
    ]
  ],
  [
    "API phát hành → Unity",
    "Unity kiểm manifest và checksum, dùng cache hoặc fallback khi cần. Lần Play Mode được ghi ngày 30/11 đã thấy vũ khí, loot, medkit và recipe thay đổi sau publish. Phạm vi xác nhận là các điểm tích hợp có sẵn.",
    [
      "bootstrap",
      "download",
      "qa",
      "webaudit"
    ]
  ],
  [
    "Unity → Web analytics",
    "Unity gửi phiên, event, kết quả squad và encounter stats. API ghi dữ liệu và dashboard tổng hợp theo role. Game Session có thể gắn cài đặt ẩn danh, content version và cấu hình được gán.",
    [
      "upload",
      "api",
      "session",
      "analytics"
    ]
  ],
  [
    "Unity ↔ Solver · Benchmark ngoại tuyến",
    "Game có solver nội bộ và có thể gọi sidecar Python để giải bài toán. Phần benchmark Python lưu kết quả theo dataset/instance, variant và lần lặp ngoài đường chạy telemetry thông thường.",
    [
      "sidecar",
      "suite",
      "bench",
      "exp"
    ]
  ],
  [
    "Danh mục Unity → Web authoring",
    "Web Main còn có luồng lấy/import danh mục làm dữ liệu authoring. Đây là nguồn nhập danh mục, song song với chiều game tải bundle đã publish.",
    [
      "catalog",
      "webaudit"
    ]
  ]
] as const;
const sources = {
  "user": {
    "title": "User và role",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/User.cs#L10"
  },
  "role": {
    "title": "Ba vai trò web",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/UserRole.cs#L3"
  },
  "player": {
    "title": "Định danh lượt cài đặt",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/Player.cs#L3"
  },
  "quest": {
    "title": "Quest của web",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/Quest.cs#L4"
  },
  "reward": {
    "title": "QuestReward của web",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/QuestReward.cs#L4"
  },
  "version": {
    "title": "ContentVersion",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/ContentVersion.cs#L11"
  },
  "history": {
    "title": "ContentPublicationHistory",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/ContentPublicationHistory.cs#L3"
  },
  "map": {
    "title": "Map và SceneKey",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/Map.cs#L4"
  },
  "assign": {
    "title": "MapLootTable",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/MapLootTable.cs#L3"
  },
  "place": {
    "title": "EnemyPlacement",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/EnemyPlacement.cs#L6"
  },
  "enemy": {
    "title": "EnemyType",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/EnemyType.cs#L11"
  },
  "table": {
    "title": "LootTable",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/LootTable.cs#L4"
  },
  "drop": {
    "title": "LootTableEntry",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/LootTableEntry.cs#L4"
  },
  "recipe": {
    "title": "CraftingRecipe",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/CraftingRecipe.cs#L4"
  },
  "ingredient": {
    "title": "CraftingRecipeIngredient",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/CraftingRecipeIngredient.cs#L4"
  },
  "session": {
    "title": "GameSession",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/GameSession.cs#L7"
  },
  "result": {
    "title": "CoordinationResult",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/CoordinationResult.cs#L7"
  },
  "event": {
    "title": "TelemetryEvent",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/TelemetryEvent.cs#L4"
  },
  "solverconfig": {
    "title": "SolverConfiguration",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/SolverConfiguration.cs#L6"
  },
  "weapon": {
    "title": "Weapon",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/Weapon.cs#L4"
  },
  "consumable": {
    "title": "Consumable",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Entities/Consumable.cs#L4"
  },
  "db": {
    "title": "DbContext",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Data/ShadowValeDbContext.cs#L16"
  },
  "unique": {
    "title": "Index của MapLootTable",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Data/Configurations/MapLootTableConfiguration.cs#L12"
  },
  "validation": {
    "title": "Validator của bundle web",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.BLL/Services/ContentBundleValidator.cs#L33"
  },
  "questDeps": {
    "title": "Kiểm tra phụ thuộc nhiệm vụ",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.BLL/Services/ContentBundleValidator.cs#L304"
  },
  "webRoles": {
    "title": "API quản lý các bản nội dung",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.API/Controllers/ContentVersionsController.cs#L34"
  },
  "api": {
    "title": "API dành cho game",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.API/Controllers/GameController.cs#L24"
  },
  "analytics": {
    "title": "Quyền xem và xuất analytics",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.API/Controllers/AnalyticsController.cs#L10"
  },
  "catalog": {
    "title": "API danh mục từ Unity",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.API/Controllers/GameCatalogController.cs#L10"
  },
  "ingest": {
    "title": "Ánh xạ kết quả telemetry khi nhận",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.BLL/Services/GameSessionService.cs#L131"
  },
  "webaudit": {
    "title": "Biên bản QA web → Unity",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/docs/DESIGNER_UNITY_AUDIT_2026-11-30.md#L61"
  },
  "webschema": {
    "title": "Schema objective của web",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/frontend/shadowvale_fe/src/features/content/contracts/content.schema.json#L854"
  },
  "webreadme": {
    "title": "Phạm vi frontend Main",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/frontend/shadowvale_fe/README.md#L60"
  },
  "qa": {
    "title": "Biên bản Play Mode 30/11",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Docs/Reviews/DesignerPublish_20261130/README.md#L13"
  },
  "qaLimit": {
    "title": "Phạm vi gameplay chưa được data-drive",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Docs/Reviews/DesignerPublish_20261130/README.md#L40"
  },
  "buildScenes": {
    "title": "Danh sách scene build",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/ProjectSettings/EditorBuildSettings.asset#L15"
  },
  "map1Quest": {
    "title": "Tiến trình nhiệm vụ Map 1",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01Quest.cs#L157"
  },
  "map1Story": {
    "title": "Snapshot nhiệm vụ Map 1",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01Story.cs#L13"
  },
  "map1Reward": {
    "title": "Trao đồ khi hoàn tất C1",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01Story.cs#L286"
  },
  "map2Story": {
    "title": "Task và phase Map 2",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map02/Runtime/Map02ChapterState.cs#L12"
  },
  "map2Save": {
    "title": "Save và tiến trình Map 2",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map02/Runtime/Map02Mission.cs#L315"
  },
  "slots": {
    "title": "Save slot cục bộ",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/ForestSaveSlots.cs#L11"
  },
  "resume": {
    "title": "Mở lại đúng Unity scene",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/ForestMenu.cs#L199"
  },
  "retry": {
    "title": "Snapshot thử lại",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01SaveSystem.Checkpoints.cs#L7"
  },
  "savePayload": {
    "title": "Nội dung save Map 1",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01SaveSystem.cs#L22"
  },
  "bag": {
    "title": "Slot, số lượng và độ bền",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01Inventory.Bag.cs#L24"
  },
  "xp": {
    "title": "Tiến trình kỹ năng",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Gameplay/Skills/PlayerSkills.cs#L12"
  },
  "skillRun": {
    "title": "Engineering lưu theo lượt",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/SkillCampaignPersistence.cs#L10"
  },
  "mapper": {
    "title": "Mapper của bundle Unity",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Content/BundleV1Mapper.cs#L81"
  },
  "questMap": {
    "title": "Mapper quest của Unity",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Content/BundleV1Mapper.cs#L102"
  },
  "enemyMap": {
    "title": "Mapper placement của Unity",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Content/BundleV1Mapper.cs#L119"
  },
  "applies": {
    "title": "Vũ khí, địch và recipe được áp dụng",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/PublishedContent.cs#L60"
  },
  "craft": {
    "title": "Điều kiện chế tạo thực tế",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/Map01Inventory.cs#L241"
  },
  "maploot": {
    "title": "Áp dụng bảng theo tag trong Map 1",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map01/Runtime/PublishedContent.cs#L171"
  },
  "map2loot": {
    "title": "Loot kho ngầm Map 2",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Map02/Runtime/Map02UndergroundStore.cs#L38"
  },
  "validate": {
    "title": "Unity kiểm Loot Entry và Ingredient",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Content/SchemaValidator.cs#L63"
  },
  "content": {
    "title": "ContentService và dữ liệu dự phòng",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Content/ContentService.cs#L25"
  },
  "bootstrap": {
    "title": "Đọc nội dung trong Unity",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Bootstrap/GameBootstrap.cs#L45"
  },
  "download": {
    "title": "Tải và kiểm checksum bundle",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Content/BundleFetcher.cs#L48"
  },
  "context": {
    "title": "Phiên telemetry Unity",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Telemetry/SessionContext.cs#L7"
  },
  "upload": {
    "title": "Dữ liệu Unity gửi lên",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Telemetry/SessionUploadMapper.cs#L36"
  },
  "variant": {
    "title": "Variant được yêu cầu và fallback",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Telemetry/TelemetrySession.cs#L185"
  },
  "registry": {
    "title": "Danh mục thuật toán Python",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/svl_solver/solvers/registry.py#L17"
  },
  "bench": {
    "title": "Dòng kết quả benchmark",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/svl_solver/bench/runner.py#L38"
  },
  "suite": {
    "title": "Cấu hình suite benchmark",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/experiments/configs/full.yaml#L1"
  },
  "sidecar": {
    "title": "API sidecar giải bài toán",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/svl_solver/api/app.py#L80"
  },
  "solverreadme": {
    "title": "Luồng chạy và xuất benchmark",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/README.md#L45"
  },
  "webEdit": {
    "title": "API chỉnh Quest yêu cầu ít nhất một objective",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.BLL/Services/Content/WorldServices.cs#L397"
  },
  "webContentIndex": {
    "title": "Ràng buộc bản nội dung đang publish",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Data/Configurations/ContentVersionConfiguration.cs#L27"
  },
  "webAnalyticsStore": {
    "title": "Nguồn dữ liệu dashboard scalability",
    "url": "https://github.com/dangkhoa31204/ShadowVale_web/blob/60eff1f1b77a9152c7f24f8732c47b702301d0b1/backend/shadowvale_be/ShadowVale.DAL/Repositories/AnalyticsRepository.cs#L230"
  },
  "unitySolverApply": {
    "title": "Thông số solver Unity áp dụng",
    "url": "https://github.com/anhttse184743/ShadowVale/blob/a875efd63cbb1d0e19ca21016f7273240f5ef9d2/Assets/_Project/Scripts/Telemetry/TelemetryService.cs#L137"
  },
  "solverRequest": {
    "title": "Schema yêu cầu solver Python",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/svl_solver/api/schemas.py#L11"
  },
  "exp": {
    "title": "Kết quả thực nghiệm exp-v2",
    "url": "https://github.com/anhttse184743/shadowvale-solver/blob/0011756ae78eebe97ebeedebe4c8d4344b79672d/experiments/results/exp-v2/README.md#L23"
  }
} as const;
const areaNames = {"Web":"Web và nội dung publish","Game":"Game Unity và bản lưu","Telemetry":"Telemetry và analytics","Solver":"Solver và benchmark"} as const;
const relations = [
  [
    1,
    "Game",
    "Sửa",
    "Story Chapter → Quest Objective",
    "Web lưu objectives bên trong Quest và có Map cho Quest. Hệ nhiệm vụ Unity dùng stage Map 1 hoặc task/phase Map 2. Chuyển quan hệ chương sang lớp chiến dịch Unity, hoặc bỏ khỏi cụm Quest Definition của web.",
    [
      "quest",
      "map1Quest",
      "map2Story"
    ]
  ],
  [
    2,
    "Game",
    "Giới hạn",
    "Quest → Quest Objective",
    "Quan hệ cha–con đúng đối với định nghĩa. API chỉnh Quest yêu cầu ít nhất một objective, nên 1..* phù hợp luồng authoring. Schema JSON và mapper Unity cho phép mảng rỗng, vì vậy cần ghi rõ phạm vi nếu tài liệu mô tả cả import bundle.",
    [
      "quest",
      "webEdit",
      "webschema",
      "questMap"
    ]
  ],
  [
    3,
    "Game",
    "Giới hạn",
    "Story Chapter → Checkpoint",
    "Retry checkpoint thực tế là snapshot trong lượt chơi. Tách điểm vào scene ở menu khỏi snapshot thử lại phát sinh trong chiến dịch.",
    [
      "retry",
      "map2Save"
    ]
  ],
  [
    4,
    "Game",
    "Sửa",
    "Saved Game → Checkpoint",
    "Mỗi slot hợp lệ chứa một payload checkpoint bắt buộc và tên scene. Retry checkpoint riêng có thể xuất hiện bên trong payload. Vẽ 1 snapshot chính cho mỗi slot đã có dữ liệu.",
    [
      "slots",
      "savePayload"
    ]
  ],
  [
    5,
    "Game",
    "Sửa",
    "Saved Game → Quest Progress",
    "Save có lưu tiến trình chiến dịch, dưới dạng stage, cờ, phase hoặc danh sách task hoàn tất tùy map. Đổi tên thành Campaign Progress nếu thể hiện gameplay.",
    [
      "map1Story",
      "map2Save"
    ]
  ],
  [
    6,
    "Game",
    "Sửa",
    "Quest → Quest Progress",
    "Tiến trình Unity chạy theo Map 1/Map 2. Quest định nghĩa trên web có mã riêng và không có đường đọc từ GetQuest vào luồng chơi. Gắn progression vào task/stage Unity.",
    [
      "questMap",
      "map1Quest",
      "map2Story"
    ]
  ],
  [
    7,
    "Game",
    "Giới hạn",
    "Quest → Quest Reward",
    "QuestReward là dữ liệu authoring thật. Phần thưởng C1 lấy từ bảng loot theo tag, còn một số nhiệm vụ Map 2 cộng điểm hậu cần. Gắn nhãn phạm vi web cho quan hệ hiện tại.",
    [
      "reward",
      "map1Reward",
      "map2Save"
    ]
  ],
  [
    8,
    "Game",
    "Khớp",
    "Quest Reward → Item",
    "Mỗi bản ghi QuestReward phía web chỉ một Item và số lượng.",
    [
      "reward",
      "validation"
    ]
  ],
  [
    9,
    "Game",
    "Khớp",
    "Saved Game → Inventory",
    "Snapshot giữ túi, trang bị và dữ liệu kho theo phạm vi map. Có thể ghi rõ ba vai trò dữ liệu nếu cần mô tả save chi tiết.",
    [
      "savePayload",
      "map2Save"
    ]
  ],
  [
    10,
    "Game",
    "Khớp",
    "Inventory → Inventory Entry",
    "Một túi có thể có nhiều slot/stack đã chiếm. Lưu cả vị trí và kích thước stack.",
    [
      "bag"
    ]
  ],
  [
    11,
    "Game",
    "Khớp",
    "Inventory Entry → Item",
    "Một slot biểu diễn loại vật phẩm và số lượng. Độ bền là thông tin có ý nghĩa cho trang bị.",
    [
      "bag"
    ]
  ],
  [
    12,
    "Game",
    "Giới hạn",
    "Saved Game → Skill Progress",
    "Save có kỹ năng. Engineering còn có dữ liệu lưu theo lượt chơi để xử lý sửa chữa và các lần thử.",
    [
      "xp",
      "skillRun"
    ]
  ],
  [
    13,
    "Game",
    "Khớp",
    "Skill → Skill Progress",
    "Định nghĩa kỹ năng và XP của người chơi là hai vai trò dữ liệu phù hợp.",
    [
      "xp",
      "skillRun"
    ]
  ],
  [
    14,
    "Game",
    "Sửa",
    "Player → Saved Game",
    "Save thuộc các slot trên máy. Player của web được nhận diện theo lượt cài đặt ẩn danh. Bỏ hàm ý FK từ Player web sang save Unity.",
    [
      "slots",
      "player"
    ]
  ],
  [
    15,
    "Telemetry",
    "Khớp",
    "Player → Game Session",
    "Backend có PlayerId tùy chọn. Player đại diện lượt cài đặt ẩn danh. Gọi là Telemetry Player hoặc ghi rõ installId.",
    [
      "player",
      "session",
      "context"
    ]
  ],
  [
    16,
    "Web",
    "Khớp",
    "Designer → Content Version",
    "Designer là role của User. Designer tạo/soạn nháp, validate và gửi duyệt. Quan hệ tác giả của bản nội dung là có thật.",
    [
      "webRoles",
      "user",
      "version"
    ]
  ],
  [
    17,
    "Web",
    "Khớp",
    "Admin → Content Version · review",
    "User có role Admin thực hiện approve/reject. Reviewer tùy chọn theo trạng thái của version.",
    [
      "webRoles",
      "version"
    ]
  ],
  [
    18,
    "Web",
    "Giới hạn",
    "Admin → Content Version · publish",
    "Có publish/rollback. Hai hành động được ghi thành lịch sử có người thao tác, thời gian, lý do và phiên bản trước đó. Bổ sung lịch sử nếu cần vẽ vòng đời thật.",
    [
      "webRoles",
      "version",
      "history",
      "webContentIndex"
    ]
  ],
  [
    19,
    "Web",
    "Giới hạn",
    "Content Version → Quest",
    "Bundle lưu Quest Definition và rewards. Quest được parse/index trong Unity nhưng chiến dịch hiện dùng dữ liệu scene, stage và Map02Chapter.json riêng.",
    [
      "quest",
      "questMap",
      "qaLimit"
    ]
  ],
  [
    20,
    "Web",
    "Khớp",
    "Content Version → Item",
    "Item thuộc dữ liệu phiên bản. Bổ sung Weapon và Consumable cùng liên kết vũ khí–đạn để thể hiện những thông số thực sự được game đọc.",
    [
      "db",
      "weapon",
      "consumable",
      "applies"
    ]
  ],
  [
    21,
    "Web",
    "Khớp",
    "Content Version → Map Configuration",
    "Map mang scene key và cấu hình đã đóng gói. Unity áp dụng các quy tắc hỗ trợ vào scene sẵn có.",
    [
      "map",
      "applies",
      "qa"
    ]
  ],
  [
    22,
    "Web",
    "Khớp",
    "Content Version → Enemy Type",
    "Bundle có archetype và thông số. Unity áp dụng thông số tương thích cho loại địch có sẵn.",
    [
      "enemy",
      "applies"
    ]
  ],
  [
    23,
    "Web",
    "Khớp",
    "Content Version → Loot Table",
    "Loot Table là dữ liệu versioned. Biên bản Play Mode xác nhận số lượt roll thay đổi theo bản publish.",
    [
      "table",
      "qa"
    ]
  ],
  [
    24,
    "Web",
    "Khớp",
    "Content Version → Crafting Recipe",
    "Recipe được publish. Unity dùng đầu ra, số lượng, thời gian và nguyên liệu tương thích.",
    [
      "recipe",
      "applies",
      "qa"
    ]
  ],
  [
    25,
    "Web",
    "Giới hạn",
    "Content Version → Skill",
    "Đúng với bundle. Game áp dụng profile kỹ năng hỗ trợ, ví dụ Engineering. Khả năng publish kỹ năng tùy ý có phạm vi giới hạn.",
    [
      "db",
      "qa",
      "qaLimit"
    ]
  ],
  [
    26,
    "Telemetry",
    "Khớp",
    "Content Version → Game Session",
    "Giữ 0..1 ở đầu Content Version. Phiên có thể chạy với nội dung embedded hoặc thiếu ID publish.",
    [
      "session",
      "context",
      "content"
    ]
  ],
  [
    27,
    "Web",
    "Sửa",
    "Map Configuration → Enemy Parameters",
    "Ô đang tên Enemy Parameters, tooltip lại mô tả placement có tọa độ. Web có EnemyPlacement thật. Vẽ Map chứa Enemy Placement ở phía authoring. Phía Unity, chỉ thể hiện cấu hình tác động lên scene sẵn có trong phạm vi được hỗ trợ.",
    [
      "place",
      "enemyMap",
      "applies",
      "qaLimit"
    ]
  ],
  [
    28,
    "Web",
    "Sửa",
    "Enemy Type → Enemy Parameters",
    "Placement tham chiếu một Enemy Type. Các chỉ số archetype/FSM nằm ở Enemy Type. Nếu giữ tên Enemy Parameters để chỉ tuning thì đổi quan hệ sang cấu hình cho loại địch sẵn có.",
    [
      "place",
      "enemy",
      "applies"
    ]
  ],
  [
    29,
    "Web",
    "Giới hạn",
    "Map Configuration → Loot Assignment",
    "Có thực thể backend MapLootTable với map, tag và bảng loot. Bản Unity hiện áp dụng ánh xạ publish cho Map 1. Map 2 có các nguồn loot theo logic riêng.",
    [
      "assign",
      "maploot",
      "map2loot"
    ]
  ],
  [
    30,
    "Web",
    "Giới hạn",
    "Loot Assignment → Loot Table",
    "Mỗi hàng chỉ một bảng. Web hiện khóa tổ hợp map–tag–bảng, nên cùng map/tag có thể có nhiều hàng. Unity Map 1 ghi đè theo tag khi duyệt. Khi muốn một bảng cho một tag, thống nhất khóa cặp map–tag ở cả hai đầu.",
    [
      "assign",
      "unique",
      "validation",
      "maploot"
    ]
  ],
  [
    31,
    "Web",
    "Khớp",
    "Enemy Type → Loot Table",
    "Bảng loot của archetype tùy chọn trong web. Unity có thể giữ bảng mặc định của archetype hiện hữu.",
    [
      "enemy",
      "maploot"
    ]
  ],
  [
    32,
    "Web",
    "Sửa",
    "Loot Table → Loot Entry",
    "Bản publish được Unity chấp nhận phải có ít nhất một entry mỗi bảng. Ghi 1..* cho bundle dùng trong game. Bổ sung số lượt roll vào Loot Table.",
    [
      "table",
      "validate",
      "qa"
    ]
  ],
  [
    33,
    "Web",
    "Khớp",
    "Loot Entry → Item",
    "Entry trỏ Item và có tier, trọng số, khoảng số lượng. Sơ đồ đang có hai thông tin sau, có thể bổ sung tier.",
    [
      "drop",
      "mapper"
    ]
  ],
  [
    34,
    "Web",
    "Khớp",
    "Crafting Recipe → Recipe Ingredient",
    "Recipe mà Unity nhận phải có từ một nguyên liệu trở lên. Mỗi dòng ghi một lượng yêu cầu.",
    [
      "ingredient",
      "validate"
    ]
  ],
  [
    35,
    "Web",
    "Khớp",
    "Recipe Ingredient → Item",
    "Mỗi dòng nguyên liệu tham chiếu một Item.",
    [
      "ingredient",
      "validation"
    ]
  ],
  [
    36,
    "Web",
    "Khớp",
    "Crafting Recipe → Item · produces",
    "Recipe có Item đầu ra và số lượng. Game nhận trường đầu ra cho những recipe phù hợp.",
    [
      "recipe",
      "applies"
    ]
  ],
  [
    37,
    "Web",
    "Giới hạn",
    "Crafting Recipe → Skill · may require",
    "Có trong thiết kế web. Runtime kiểm tra điều kiện chế tại bàn/dã chiến và nguyên liệu. Điều kiện required skill tổng quát vẫn chưa được Unity dùng.",
    [
      "recipe",
      "craft",
      "qaLimit"
    ]
  ],
  [
    38,
    "Telemetry",
    "Khớp",
    "Game Session → Telemetry Event",
    "Một session chứa 0..* event. Event thuộc một session.",
    [
      "event",
      "session",
      "upload"
    ]
  ],
  [
    39,
    "Telemetry",
    "Khớp",
    "Game Session → Coordination Result",
    "Một session chứa 0..* kết quả phối hợp squad. Phiên còn giữ map/source và thống kê encounter.",
    [
      "result",
      "session",
      "upload"
    ]
  ],
  [
    40,
    "Telemetry",
    "Giới hạn",
    "Solver Configuration → Coordination Result",
    "DB web yêu cầu cấu hình cho mỗi kết quả đã lưu. Unity gửi mã variant được yêu cầu và cờ fallback. Thêm quan hệ tùy chọn Solver Configuration được gán cho session. Web trả params tổng quát, còn Unity hiện áp dụng variant, trọng số đã biết và ngân sách thời gian.",
    [
      "result",
      "session",
      "ingest",
      "variant",
      "unitySolverApply",
      "solverRequest"
    ]
  ],
  [
    41,
    "Telemetry",
    "Giới hạn",
    "Solver Algorithm → Solver Configuration",
    "Thuật toán là mã/enum của SolverConfiguration trên web và registry trong Python. Giữ như danh mục khái niệm nếu cần, hoặc biểu diễn bằng thuộc tính algorithm.",
    [
      "solverconfig",
      "registry"
    ]
  ],
  [
    42,
    "Solver",
    "Giới hạn",
    "Experiment → Benchmark Run",
    "Khái niệm đúng cho công cụ nghiên cứu. Suite/config và tập kết quả của Python cần được chú thích là benchmark ngoài luồng telemetry của game/web.",
    [
      "suite",
      "bench",
      "exp",
      "webAnalyticsStore"
    ]
  ],
  [
    43,
    "Solver",
    "Khớp",
    "Benchmark Scenario → Benchmark Run",
    "Mỗi dòng thử nghiệm tham chiếu một instance và lần lặp. Đổi tên thành Benchmark Instance nếu muốn bám tên triển khai.",
    [
      "suite",
      "bench"
    ]
  ],
  [
    44,
    "Solver",
    "Sửa",
    "Solver Configuration → Benchmark Run",
    "Benchmark lưu variant, tham số/ngân sách và dữ liệu thực nghiệm của Python. Đường bắt buộc tới ID cấu hình web khiến người đọc hiểu nhầm. Gắn run với Solver Variant hoặc cấu hình benchmark riêng.",
    [
      "bench",
      "solverconfig",
      "registry"
    ]
  ],
  [
    45,
    "Game",
    "Sửa",
    "Saved Game → Story Chapter",
    "Game khôi phục theo sceneName và payload có trạng thái chiến dịch. Nối Save Slot đến Map/Scene và snapshot. Story Chapter có thể nằm trong luồng chiến dịch.",
    [
      "resume",
      "buildScenes",
      "map2Save"
    ]
  ],
  [
    46,
    "Telemetry",
    "Giới hạn",
    "Analyst → Telemetry Event",
    "Đường nét đứt thể hiện quyền đọc ở mức khái niệm. Cả ba vai trò đọc analytics tổng hợp. Admin/Analyst xuất dữ liệu chi tiết của session, event, encounter và kết quả.",
    [
      "analytics",
      "webRoles",
      "session"
    ]
  ]
] as const;

type Source = keyof typeof sources;
type AnalysisEntry = readonly [string, string, readonly Source[]];

function Sources({ ids }: { ids: readonly Source[] }) {
  return <div style={{ display: "flex", flexWrap: "wrap", gap: "4px 12px", marginTop: 6 }}>
    {ids.map(id => <Link key={id} href={sources[id].url}>{sources[id].title}</Link>)}
  </div>;
}

function Analysis({ entries }: { entries: readonly AnalysisEntry[] }) {
  const { stroke } = useHostTheme();
  return <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(min(100%, 260px), 1fr))", gap: 20 }}>
    {entries.map(([heading, description, ids]) => <article key={heading}
      style={{ borderTop: `1px solid ${stroke.secondary}`, paddingTop: 8 }}>
      <Text weight="semibold">{heading}</Text>
      <Text>{description}</Text>
      <Sources ids={ids} />
    </article>)}
  </div>;
}

export default function ShadowValeErdReview() {
  const { stroke } = useHostTheme();
  return <main style={{ padding: 20 }}>
    <Stack gap={4}>
      <H1>Conceptual ERD của ShadowVale</H1>
      <Text>Đối chiếu 33 thực thể và 46 quan hệ với Main của game Unity, web quản trị và solver Python.</Text>
      <div style={{ display: "flex", flexWrap: "wrap", gap: "4px 12px" }}>
        {revisions.map(([name, revision, href]) => <Link key={revision} href={href}>{name} · {revision}</Link>)}
        <Link href="https://drive.google.com/file/d/1G8NywjYZ_f0QB1QH4zuZtSNtIML-k-lB/view?usp=sharing">Bản ERD trên Drive</Link>
      </div>
      <H2>Các chỉnh sửa quan trọng</H2>
      <Analysis entries={highlights} />
      <H2>Luồng dữ liệu qua ba repo</H2>
      <Analysis entries={pipeline} />
      <H2>Đối chiếu từng quan hệ</H2>
      <Text>22 khớp · 14 có giới hạn · 10 cần sửa</Text>
      {(Object.keys(areaNames) as (keyof typeof areaNames)[]).map(group => <section key={group}>
        <Text weight="semibold">{areaNames[group]}</Text>
        {relations.filter(row => row[1] === group).map(([number, , status, name, description, ids]) => <details key={number}
          style={{ borderTop: `1px solid ${stroke.secondary}`, paddingBlock: 6 }}>
          <summary style={{ cursor: "pointer" }}>{String(number).padStart(2, "0")} · {name} · {status}</summary>
          <Text>{description}</Text>
          <Sources ids={ids} />
        </details>)}
      </section>)}
      <Text>Đọc sơ đồ gốc, mã nguồn và bằng chứng QA đã lưu trong repo. Các phát hiện dựa trên ba commit Main xác nhận trực tiếp với GitHub. Báo cáo này không có lượt chạy mới trên Unity, web hoặc môi trường triển khai.</Text>
    </Stack>
  </main>;
}
