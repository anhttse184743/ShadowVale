"""Nguồn ERD mục 2 của Report 4 (schema PostgreSQL `shadowvale`, 23 bảng).

Chạy:  python Docs/SRS/diagrams/r4_erd.py
Kết quả: r4_erd_accounts.png, r4_erd_content.png, r4_erd_telemetry.png.
Tên bảng/cột theo quy ước snake_case của EF Core (UseSnakeCaseNamingConvention) trên các entity trong
ShadowVale.DAL/Entities; khóa unique theo HasIndex(...).IsUnique() trong Data/Configurations (06/12/2026).
Ký hiệu crow's foot: thanh đôi = đúng một, vòng + thanh = không hoặc một, chân chim = nhiều.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from design_kit import Diagram  # noqa: E402

AUD = [("", "created_at"), ("", "updated_at")]


def accounts():
    d = Diagram(1400, 560, "erd", "Accounts and publication")
    u = d.entity(40, 70, "users", [("PK", "id"), ("U", "username"), ("U", "email"), ("", "password_hash"),
                                   ("", "full_name"), ("", "role"), ("", "is_active"), ("", "last_login_at")] + AUD)
    rt = d.entity(40, 360, "refresh_tokens", [("PK", "id"), ("FK", "user_id"), ("U", "token_hash"),
                                              ("", "expires_at"), ("", "revoked_at")] + AUD)
    cv = d.entity(500, 70, "content_versions", [
        ("PK", "id"), ("U", "version_no"), ("", "label"), ("", "changelog"), ("FK", "parent_version_id"),
        ("", "status"), ("", "revision (concurrency)"), ("", "schema_version"), ("", "bundle"),
        ("", "bundle_checksum"), ("", "validation_errors"), ("", "validated_at"), ("FK", "authored_by_id"),
        ("", "submitted_at"), ("FK", "reviewed_by_id"), ("", "reviewed_at"), ("", "review_note"),
        ("FK", "published_by_id"), ("", "published_at"), ("", "archived_at")] + AUD, w=230)
    ph = d.entity(1010, 70, "content_publication_history", [
        ("PK", "id"), ("FK", "content_version_id"), ("FK", "previous_version_id"), ("", "action"),
        ("FK", "actor_id"), ("", "reason")] + AUD)
    d.link([u.side("b", 0.5), rt.side("t", 0.5)], start="one", end="zero_many", label="user_id")
    d.link([(u.x + u.w, cv.y + cv.h * 0.1), cv.side("l", 0.1)], start="one", end="zero_many", label="authored_by_id",
           at=(420, cv.y + cv.h * 0.1 - 12))
    d.link([u.side("r", 0.7), (440, u.y + u.h * 0.7), (440, cv.y + cv.h * 0.4), cv.side("l", 0.4)],
           start="zero_one", end="zero_many", label="reviewed_by_id,\npublished_by_id", at=(440, 300), maxw=130)
    d.link([cv.side("b", 0.25), (cv.x + cv.w * 0.25, cv.y + cv.h + 28), (cv.x + cv.w * 0.75, cv.y + cv.h + 28),
            cv.side("b", 0.75)], start="zero_one", end="zero_many", label="parent_version_id",
           at=(cv.cx, cv.y + cv.h + 28))
    d.link([cv.side("r", 0.15), (ph.x, cv.y + cv.h * 0.15)], start="one", end="zero_many",
           label="content_version_id", at=(870, cv.y + cv.h * 0.15 - 12))
    d.link([cv.side("r", 0.35), (900, cv.y + cv.h * 0.35), (900, ph.y + ph.h - 20), (ph.x, ph.y + ph.h - 20)],
           start="zero_one", end="zero_many", label="previous_version_id", at=(960, ph.y + ph.h + 4))
    d.link([u.side("t", 0.5), (u.cx, 46), (ph.cx, 46), ph.side("t", 0.5)], start="zero_one", end="zero_many",
           label="actor_id", at=(800, 46))
    d.note(1010, 330, 340, "A partial unique index (status = 'Published') allows at most one live version; "
                           "publish and rollback take pg_advisory_xact_lock before switching it.")
    d.save("r4_erd_accounts.png")


def content():
    d = Diagram(1820, 1000, "erd", "Content definitions")
    q = d.entity(30, 60, "quests", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"), ("", "title"),
                                    ("", "is_main"), ("", "sort_order"), ("", "objectives"), ("", "reward_xp")])
    qr = d.entity(330, 60, "quest_rewards", [("PK", "id"), ("FK", "quest_id"), ("FK", "item_id"), ("", "quantity")])
    wp = d.entity(640, 60, "weapons", [("PK", "id"), ("FK,U", "item_id"), ("FK", "ammo_item_id"), ("", "class"),
                                       ("", "damage"), ("", "fire_rate"), ("", "magazine_size"),
                                       ("", "max_durability"), ("", "noise_radius")])
    cs = d.entity(960, 60, "consumables", [("PK", "id"), ("FK,U", "item_id"), ("", "heal_hp"),
                                           ("", "restore_stamina"), ("", "use_time_seconds"), ("", "extra_effects")])
    et = d.entity(1260, 60, "enemy_types", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"),
                                            ("", "archetype"), ("", "is_boss"), ("", "max_hp"), ("", "vision_range"),
                                            ("FK", "weapon_id"), ("FK", "loot_table_id"), ("", "fsm_params")])
    cri = d.entity(330, 400, "crafting_recipe_ingredients", [("PK", "id"), ("FK", "recipe_id"), ("FK", "item_id"),
                                                             ("", "quantity")])
    it = d.entity(640, 400, "items", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"), ("", "name"),
                                      ("", "type"), ("", "rarity"), ("", "max_stack"), ("", "weight"),
                                      ("", "base_value"), ("", "stats")])
    lte = d.entity(960, 400, "loot_table_entries", [("PK", "id"), ("FK", "loot_table_id"), ("FK", "item_id"),
                                                    ("", "tier"), ("", "weight"), ("", "min_quantity"),
                                                    ("", "max_quantity")])
    lt = d.entity(1260, 400, "loot_tables", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"),
                                             ("", "name"), ("", "rolls_min"), ("", "rolls_max")])
    ep = d.entity(1560, 400, "enemy_placements", [("PK", "id"), ("FK", "map_id"), ("FK", "enemy_type_id"),
                                                  ("", "squad_tag"), ("", "pos_x, pos_y"), ("", "facing_degrees"),
                                                  ("", "patrol_route")], w=230)
    sk = d.entity(30, 740, "skills", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"), ("", "name"),
                                      ("", "type"), ("", "max_level"), ("", "xp_curve")])
    cr = d.entity(330, 740, "crafting_recipes", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"),
                                                 ("FK", "output_item_id"), ("", "output_quantity"),
                                                 ("FK", "required_skill_id"), ("", "required_skill_level"),
                                                 ("", "station")])
    mlt = d.entity(1260, 740, "map_loot_tables", [("PK", "id"), ("FK", "map_id"), ("FK", "loot_table_id"),
                                                  ("", "container_tag")])
    mp = d.entity(1560, 740, "maps", [("PK", "id"), ("FK", "content_version_id"), ("U*", "code"), ("", "name"),
                                      ("", "scene_key"), ("", "is_safe_camp"), ("", "sort_order")], w=230)
    # quan hệ
    d.link([q.side("r", 0.2), (qr.x, q.y + q.h * 0.2)], start="one", end="zero_many")
    d.link([qr.side("b", 0.5), (qr.cx, 360), (it.x + 30, 360), (it.x + 30, it.y)], start="zero_many", end="one")
    d.link([it.side("t", 0.35), (it.x + it.w * 0.35, wp.y + wp.h)], start="one", end="zero_one", label="item_id",
           at=(it.x + it.w * 0.35, 330))
    d.link([it.side("t", 0.8), (it.x + it.w * 0.8, wp.y + wp.h)], start="zero_one", end="zero_many",
           label="ammo_item_id", at=(it.x + it.w * 0.8, 300))
    d.link([it.side("t", 0.95), (it.x + it.w * 0.95, 372), (cs.x + 40, 372), (cs.x + 40, cs.y + cs.h)], start="one",
           end="zero_one", label="item_id", at=(cs.x + 40, 300))
    y0 = it.y + 60
    d.link([(it.x + it.w, y0), (lte.x, y0)], start="one", end="zero_many")
    d.link([(lt.x, y0), (lte.x + lte.w, y0)], start="one", end="zero_many")
    d.link([(cri.x + cri.w, y0), (it.x, y0)], start="zero_many", end="one")
    d.link([lt.side("t", 0.3), (lt.x + lt.w * 0.3, et.y + et.h)], start="zero_one", end="zero_many",
           label="loot_table_id", at=(lt.x + lt.w * 0.3, 345))
    d.link([wp.side("t", 0.8), (wp.x + wp.w * 0.8, 44), (et.x + 40, 44), (et.x + 40, et.y)], start="zero_one",
           end="zero_many", label="weapon_id", at=(1100, 44))
    d.link([et.side("r", 0.5), (ep.cx, et.y + et.h * 0.5), (ep.cx, ep.y)], start="one", end="zero_many")
    d.link([mp.side("t", 0.5), (mp.cx, ep.y + ep.h)], start="one", end="zero_many")
    d.link([(mp.x, mp.y + 60), (mlt.x + mlt.w, mp.y + 60)], start="one", end="zero_many")
    d.link([lt.side("b", 0.5), (lt.cx, mlt.y)], start="one", end="zero_many")
    d.link([cr.side("t", 0.5), (cr.cx, cri.y + cri.h)], start="one", end="zero_many")
    d.link([it.side("b", 0.4), (it.x + it.w * 0.4, cr.y + 40), (cr.x + cr.w, cr.y + 40)], start="one",
           end="zero_many", label="output_item_id", at=(it.x + it.w * 0.4, 700))
    d.link([(sk.x + sk.w, cr.y + 100), (cr.x, cr.y + 100)], start="zero_one", end="zero_many",
           label="required_skill_id", at=((sk.x + sk.w + cr.x) / 2, cr.y + 84), maxw=90)
    d.note(640, 790, 560, "Tables with a code column belong to one content version: content_version_id references "
                          "content_versions.id (one to many, not drawn). U* = unique together with "
                          "content_version_id. Association tables are unique on their two foreign keys "
                          "(loot_table_entries also on tier; map_loot_tables also on container_tag). Created_at and "
                          "updated_at are omitted.")
    d.save("r4_erd_content.png")


def telemetry():
    d = Diagram(1400, 720, "erd", "Sessions, telemetry and coordination")
    pl = d.entity(40, 60, "players", [("PK", "id"), ("U", "install_id"), ("", "last_seen_at")] + AUD)
    cv = d.entity(40, 260, "content_versions", [("PK", "id"), ("", "version_no"), ("", "status"), ("", "...")])
    sc = d.entity(40, 430, "solver_configurations", [("PK", "id"), ("U", "code"), ("", "name"), ("", "algorithm"),
                                                     ("", "family"), ("", "library"), ("", "params"),
                                                     ("", "qubo_weights"), ("", "time_budget_ms"),
                                                     ("", "is_active")])
    gs = d.entity(470, 60, "game_sessions", [("PK", "id"), ("FK", "player_id"), ("FK", "content_version_id"),
                                             ("FK", "solver_configuration_id"), ("", "source"), ("", "map_code"),
                                             ("", "started_at"), ("", "ended_at"), ("", "outcome"),
                                             ("", "client_version"), ("", "platform"), ("", "stats")] + AUD, w=250)
    te = d.entity(930, 60, "telemetry_events", [("PK", "id (bigint identity)"), ("FK", "session_id"),
                                                ("U*", "client_event_id"), ("", "event_type"), ("", "map_code"),
                                                ("", "pos_x, pos_y"), ("", "occurred_at"), ("", "payload"),
                                                ("", "received_at")])
    cr = d.entity(930, 300, "coordination_results", [
        ("PK", "id"), ("FK", "session_id"), ("FK", "solver_configuration_id"), ("", "map_code"),
        ("", "squad_tag"), ("", "task_type"), ("", "num_agents, num_nodes"), ("", "num_qubo_vars"),
        ("", "objective_value"), ("", "solve_latency_ms"), ("", "within_budget"), ("", "used_fallback"),
        ("", "assignment"), ("", "coordination_score"), ("", "triggered_at")], w=260)
    d.link([pl.side("r", 0.3), (gs.x, pl.y + pl.h * 0.3)], start="zero_one", end="zero_many", label="player_id",
           at=(370, pl.y + pl.h * 0.3 - 12))
    d.link([cv.side("r", 0.5), (380, cv.y + cv.h * 0.5), (380, gs.y + 170), (gs.x, gs.y + 170)], start="zero_one",
           end="zero_many", label="content_version_id", at=(380, 220), maxw=140)
    d.link([sc.side("r", 0.2), (420, sc.y + sc.h * 0.2), (420, gs.y + 220), (gs.x, gs.y + 220)],
           start="zero_one", end="zero_many", label="solver_configuration_id", at=(420, 400), maxw=150)
    d.link([(gs.x + gs.w, te.y + 60), (te.x, te.y + 60)], start="one", end="zero_many", label="session_id",
           at=(825, te.y + 48))
    d.link([gs.side("r", 0.85), (840, gs.y + gs.h * 0.85), (840, cr.y + 60), (cr.x, cr.y + 60)], start="one",
           end="zero_many", label="session_id", at=(840, 330))
    d.link([sc.side("b", 0.5), (sc.cx, 690), (cr.cx, 690), cr.side("b", 0.5)], start="one", end="zero_many",
           label="solver_configuration_id", at=(700, 690))
    d.note(470, 480, 380, "U* = client_event_id is unique together with session_id, so a retried upload cannot "
                          "store an event twice. map_code is a code, not a foreign key to maps. Local save files "
                          "are not stored in this database.")
    d.save("r4_erd_telemetry.png")


if __name__ == "__main__":
    accounts()
    content()
    telemetry()
    print("ok")
