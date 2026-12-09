"""Nguồn hình mục 1 của Report 4: deployment/kiến trúc và package diagram.

Chạy:  python Docs/SRS/diagrams/r4_structure.py
Kết quả: r4_architecture.png, r4_pkg_backend.png, r4_pkg_frontend.png, r4_pkg_unity.png, r4_pkg_solver.png.
Tên project, assembly, thư mục và phụ thuộc lấy từ mã nguồn (csproj, asmdef, import Python) ngày 06/12/2026.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from design_kit import Diagram, FILL_EXT, FILL_IFACE, F_NAME, F_ROW  # noqa: E402


def architecture():
    d = Diagram(1400, 760, "deployment", "ShadowVale system")
    pc = d.node(40, 70, 640, 420, "Player PC (Windows)", "device")
    game = d.component(70, 140, 300, 120, "ShadowVale game client", "Unity 6000.3.24f1",
                       lines=["Map 1, Map 2, enemy AI, greedy solver,", "content loader, telemetry, save"])
    side = d.component(410, 140, 240, 120, "Solver sidecar", "Python FastAPI",
                       lines=["127.0.0.1:8001", "GA, SA, SQA, QIEA, QAOA (NumPy)"])
    files = d.component(70, 320, 300, 140, "Local files", "artifact",
                        fill="white", lines=["Save slots (manual 1-3, quick, exit)", "Telemetry disk queue",
                                             "Cached content bundle + checksum"])
    br = d.node(40, 570, 640, 150, "Web browser", "device")
    spa = d.component(70, 625, 580, 80, "ShadowVale web platform (React SPA)", "React 19 + TypeScript, Vite",
                      lines=[])
    srv = d.node(780, 70, 580, 420, "Application server", "execution environment")
    api = d.component(810, 140, 520, 150, "ShadowVale Web API", "ASP.NET Core .NET 10",
                      lines=["ShadowVale.API (controllers, JWT, X-Game-Key)", "ShadowVale.BLL (services, validators)",
                             "ShadowVale.DAL (EF Core repositories)", "ShadowVale.Contracts (bundle, game DTO)"])
    dbn = d.node(780, 570, 580, 150, "Database server", "device")
    db = d.component(810, 625, 520, 80, "PostgreSQL, schema shadowvale", "database", fill=FILL_IFACE, lines=[])
    # luồng
    d.link([game.side("r", 0.5), side.side("l", 0.5)], label="HTTP POST /solve (budget + 40 ms)", at=(510, 285),
           maxw=300, end="filled")
    d.link([game.side("b", 0.5), files.side("t", 0.5)], start="filled", end="filled", label="read / write",
           at=(220, 290))
    d.link([game.side("t", 0.85), (325, 126), (725, 126), (725, 181), api.side("l", 0.27)], end="filled")
    d.c.text_block(590, 112, ["HTTPS /api/game/*  X-Game-Key", "(content manifest, bundle, sessions)"], F_ROW,
                   bg=True)
    d.link([spa.side("r", 0.5), (730, 665), (730, 260), api.side("l", 0.8)], end="filled",
           label="HTTPS /api/*  JWT + refresh token", at=(730, 530), maxw=150)
    d.link([api.side("b", 0.85), db.side("t", 0.85)], end="filled", label="EF Core / Npgsql", at=(1252, 450))
    d.save("r4_architecture.png")


def pkg_backend():
    d = Diagram(1400, 640, "pkg", "Web backend (ASP.NET Core)")
    api = d.package(40, 60, 420, 200, "ShadowVale.API",
                    items=["Controllers", "Authentication (JWT, X-Game-Key)", "Middlewares (problem+json, limits)",
                           "Extensions (service registration)", "OpenApi", "Options"])
    bll = d.package(530, 60, 420, 250, "ShadowVale.BLL",
                    items=["Services (+ Services/Content)", "Interfaces", "Validators", "DTOs", "Mappings",
                           "Schemas (content bundle schema)", "Exceptions", "Seeding", "Constants", "Options"],
                    cols=2)
    dal = d.package(530, 380, 420, 200, "ShadowVale.DAL",
                    items=["Entities", "Data (ShadowValeDbContext, Configurations)", "Repositories (+ Interfaces)",
                           "Queries", "Migrations"])
    con = d.package(1020, 60, 340, 160, "ShadowVale.Contracts",
                    items=["Content (bundle schema 1.0)", "Game (session, manifest DTO)", "Telemetry"])
    tst = d.package(40, 380, 420, 200, "tests",
                    items=["ShadowVale.BLL.Tests (xUnit)", "ShadowVale.IntegrationTests (xUnit, PostgreSQL)",
                           "admin_api_smoke.py"], fill="white")
    d.link([api.side("r", 0.5), bll.side("l", 0.37)], dash=(8, 5), label="«use»")
    d.link([bll.side("b", 0.5), dal.side("t", 0.5)], dash=(8, 5), label="«use»")
    d.link([api.side("t", 0.8), (376, 44), (1190, 44), con.side("t", 0.5)], dash=(8, 5), label="«use»", at=(800, 44))
    d.link([bll.side("r", 0.4), con.side("l", 0.6)], dash=(8, 5), label="«use»")
    d.link([tst.side("r", 0.5), dal.side("l", 0.5)], dash=(8, 5), label="«test»")
    d.link([tst.side("t", 0.5), api.side("b", 0.5)], dash=(8, 5), label="«test»")
    d.save("r4_pkg_backend.png")


def pkg_frontend():
    d = Diagram(1400, 560, "pkg", "Web frontend (React SPA)")
    pages = d.package(40, 60, 300, 150, "pages / layouts / routes",
                      items=["routes (react-router 7)", "layouts", "pages: admin, common, marketing, public"])
    feats = d.package(400, 60, 600, 240, "features",
                      items=["auth (LoginPage, AccessPage, RoleHome)", "content (ContentPage, workflow, validation)",
                             "releases (ReleasesPage, ReviewsPage)", "gameDelivery (publish panel)",
                             "changeReports", "analytics (AnalyticsPage)", "administration (UsersPage, RolesPage)",
                             "dashboard", "shared (NumericControl, format)"], cols=2)
    ctx = d.package(40, 300, 300, 200, "contexts / hooks",
                    items=["AuthContext", "useAuth", "WorkspaceProvider", "GameDeliveryProvider"])
    svc = d.package(400, 370, 600, 130, "services",
                    items=["api/axiosClient (base URL, bearer token; clears the session on 401)", "auth/authService",
                           "storage/storageService"])
    shared = d.package(1060, 60, 300, 200, "components / types / config",
                       items=["components (LoginForm, modal, ui)", "types", "config (environment, demo)"])
    ext = d.rect(1060, 380, 300, 90, fill=FILL_EXT)
    d.c.text_block(1210, 425, ["ShadowVale Web API", "/api/* (HTTPS, JSON)"], F_NAME)
    d.link([pages.side("r", 0.5), feats.side("l", 0.3)], dash=(8, 5), label="«use»")
    d.link([feats.side("b", 0.5), svc.side("t", 0.5)], dash=(8, 5), label="«use»")
    d.link([pages.side("b", 0.5), ctx.side("t", 0.5)], dash=(8, 5), label="«use»")
    d.link([ctx.side("r", 0.75), svc.side("l", 0.5)], dash=(8, 5), label="«use»")
    d.link([feats.side("r", 0.4), shared.side("l", 0.5)], dash=(8, 5), label="«use»")
    d.link([svc.side("r", 0.5), ext.side("l", 0.5)], end="filled", label="HTTP")
    d.save("r4_pkg_frontend.png")


def pkg_unity():
    d = Diagram(1400, 720, "pkg", "Game client (Unity assemblies)")
    W, H = 220, 70
    pos = {
        "Map02": (60, 60), "Map01": (60, 200), "Debugging": (1120, 60),
        "Bootstrap": (590, 60),
        "UI": (320, 200), "Gameplay": (590, 200), "Telemetry": (860, 200),
        "AI": (590, 340), "Content": (860, 340), "Persistence": (320, 340),
        "Networking": (860, 480), "Core": (460, 610), "Data": (760, 610),
    }
    desc = {
        "Map02": "Map 2 chapters, cutscenes", "Map01": "Map 1 mission, save, rescue",
        "Debugging": "dev overlays", "Bootstrap": "GameBootstrap, scene flow",
        "UI": "HUD, menus, inventory UI", "Gameplay": "player, weapons, inventory",
        "Telemetry": "session, disk queue, upload", "AI": "EnemyBrain, SquadCoordinator, solvers",
        "Content": "ContentService, bundle cache", "Persistence": "save envelope",
        "Networking": "BackendClient", "Core": "events, services", "Data": "definitions, DTO",
    }
    box = {}
    for k, (x, y) in pos.items():
        box[k] = d.package(x, y, W, H, f"ShadowVale.{k}", items=d.c.wrap(desc[k], W - 16, F_ROW))
    dep = [("Map02", "Map01"), ("Map01", "UI"), ("Bootstrap", "Gameplay"), ("Bootstrap", "UI"),
           ("Bootstrap", "Telemetry"), ("UI", "Gameplay"), ("Gameplay", "AI"), ("Gameplay", "Persistence"),
           ("Gameplay", "Telemetry"), ("Telemetry", "Content"), ("AI", "Content"), ("Content", "Networking"),
           ("Telemetry", "AI"), ("AI", "Networking")]
    for a, b in dep:
        A, B = box[a], box[b]
        if abs(A.cy - B.cy) < 5:
            pts = [A.side("r" if B.cx > A.cx else "l"), B.side("l" if B.cx > A.cx else "r")]
        elif abs(A.cx - B.cx) < 5:
            pts = [A.side("b" if B.cy > A.cy else "t"), B.side("t" if B.cy > A.cy else "b")]
        else:
            pts = [A.side("b" if B.cy > A.cy else "t", 0.7 if B.cx > A.cx else 0.3),
                   B.side("t" if B.cy > A.cy else "b", 0.3 if B.cx > A.cx else 0.7)]
        d.link(pts, dash=(8, 5))
    d.note(60, 360, 230, "Every assembly also depends on ShadowVale.Core and ShadowVale.Data (arrows omitted). "
                         "Debugging depends on all runtime assemblies. Map01 also uses Gameplay, AI, Content, "
                         "Bootstrap and Telemetry; Map02 also uses the same assemblies except Bootstrap.")
    d.save("r4_pkg_unity.png")


def pkg_solver():
    d = Diagram(1400, 520, "pkg", "Solver service (svl_solver)")
    W, H = 250, 80
    pos = {"api": (80, 60), "tools": (400, 60), "bench": (720, 60), "external": (1060, 200),
           "instances": (720, 200), "solvers": (60, 200), "qubo": (480, 340), "model": (840, 340)}
    desc = {"api": "FastAPI app: /health, /variants, /solve; schemas", "tools": "command-line tools",
            "bench": "benchmark runner, statistics", "external": "external instance formats",
            "instances": "scenario generator", "solvers": "greedy, brute, exact, ga, sa, sqa, qiea, qaoa; registry",
            "qubo": "QUBO builder, penalty terms", "model": "problem model"}
    box = {k: d.package(x, y, W, H, k, items=d.c.wrap(desc[k], W - 16, F_ROW))
           for k, (x, y) in pos.items()}
    dep = [("api", "solvers"), ("api", "qubo"), ("tools", "api"), ("tools", "solvers"), ("bench", "instances"),
           ("bench", "external"), ("bench", "solvers"), ("solvers", "qubo"), ("instances", "qubo"),
           ("instances", "model"), ("external", "model"), ("qubo", "model")]
    for a, b in dep:
        A, B = box[a], box[b]
        if abs(A.cy - B.cy) < 5:
            pts = [A.side("r" if B.cx > A.cx else "l"), B.side("l" if B.cx > A.cx else "r")]
        else:
            pts = [A.side("b" if B.cy > A.cy else "t", 0.7 if B.cx > A.cx else 0.3),
                   B.side("t" if B.cy > A.cy else "b", 0.3 if B.cx > A.cx else 0.7)]
        d.link(pts, dash=(8, 5))
    d.note(80, 360, 330, "tools also imports instances and model; bench also imports model. "
                         "The QPU solver is planned and not implemented.")
    d.save("r4_pkg_solver.png")


if __name__ == "__main__":
    architecture()
    pkg_backend()
    pkg_frontend()
    pkg_unity()
    pkg_solver()
    print("ok")
