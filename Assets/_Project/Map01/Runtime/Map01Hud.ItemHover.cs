using UnityEngine;
using UnityEngine.InputSystem;
using Slot = ShadowVale.Map01.Map01Inventory.Slot;

namespace ShadowVale.Map01
{
    public sealed partial class Map01Hud
    {
        private static readonly Slot[] ItemHoverSlots = { Slot.Primary, Slot.Pistol, Slot.Knife };
        private static readonly Color ItemHoverBackground = new Color(.061f, .073f, .047f, .99f);
        private static readonly Color ItemHoverInset = new Color(.11f, .13f, .08f);
        private static readonly Color ItemHoverTrack = new Color(.20f, .22f, .14f);
        private GUIStyle itemHoverName, itemHoverLabel, itemHoverValue, itemHoverUsageLabel, itemHoverUsage;

        private void DrawInventoryItemHover(float width, float height)
        {
            if (Event.current.type != EventType.Repaint || dragging || menuOpen || askDrop || askSalvage) return;

            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 screenPoint = mouse.position.ReadValue();
            Vector2 cursor = new Vector2(screenPoint.x, Screen.height - screenPoint.y) / HudScale;
            var viewport = new Rect(0, 0, width, height);
            if (!viewport.Contains(cursor)) return;
            var inventoryEdge = InventoryRect(width);

            if (!skillsTab && !fieldCraftTab && BagPlate(width).Contains(cursor))
            {
                for (int i = 0; i < Map01Inventory.BagSize; i++)
                {
                    Rect cellRect = BagCellRect(width, i);
                    if (!cellRect.Contains(cursor)) continue;
                    var cell = inventory.Cell(i);
                    if (cell != null) DrawItemHover(cellRect, inventoryEdge, viewport, cell.id, cell.count, cell.condition);
                    return;
                }
            }

            foreach (var slot in ItemHoverSlots)
            {
                Rect card = SlotCard(width, slot);
                if (!card.Contains(cursor)) continue;
                DrawItemHover(card, inventoryEdge, viewport, inventory.SlotItem(slot), 1, inventory.Condition(slot));
                return;
            }

            Rect throwCard = ThrowCard(width);
            if (!throwCard.Contains(cursor)) return;
            for (int i = 0; i < Map01Inventory.Throwables.Length; i++)
            {
                Rect option = ThrowOption(throwCard, i);
                if (!option.Contains(cursor)) continue;
                string id = Map01Inventory.Throwables[i];
                DrawItemHover(option, inventoryEdge, viewport, id, inventory.Count(id), Map01Inventory.NoCondition);
                return;
            }
            Rect preview = ThrowPreview(throwCard);
            if (preview.Contains(cursor))
                DrawItemHover(preview, inventoryEdge, viewport, inventory.Throwable, inventory.Count(inventory.Throwable), Map01Inventory.NoCondition);
        }

        private void DrawItemHover(Rect anchor, Rect preferredPanelEdge, Rect viewport, string id, int count, float condition)
        {
            if (string.IsNullOrEmpty(id) || count <= 0) return;
            var item = Map01ItemTooltip.Build(id, count, condition, inventory, session: mission);
            ItemHoverStyles();

            const float panelWidth = 374f, padding = 16f, headerHeight = 98f, rowHeight = 36f, footerHeight = 47f;
            var size = new Vector2(panelWidth, headerHeight + item.Stats.Count * rowHeight + footerHeight);
            Rect panel = PositionItemHover(anchor, preferredPanelEdge, viewport, size);
            float left = panel.x + padding, right = panel.xMax - padding, innerWidth = right - left;
            HudBorder(anchor, HudGold, 2);
            HudFill(new Rect(panel.x + 3, panel.y + 5, panel.width, panel.height), new Color(0, 0, 0, .38f));
            HudFill(panel, ItemHoverBackground);
            HudBorder(panel, new Color(.43f, .36f, .21f), 1);
            HudFill(new Rect(panel.x, panel.y, panel.width, 2), HudGold);

            var picture = new Rect(left, panel.y + 14, 108, 70);
            HudFill(picture, ItemHoverInset);
            HudBorder(picture, ItemHoverTrack, 1);
            HudIcon(new Rect(picture.x + 5, picture.y + 4, picture.width - 10, picture.height - 8), id, showAmmoLabel: false);
            GUI.Label(new Rect(picture.xMax + 13, picture.y, right - picture.xMax - 13, picture.height), item.Name, itemHoverName);

            for (int i = 0; i < item.Stats.Count; i++)
            {
                var stat = item.Stats[i];
                float y = panel.y + headerHeight + i * rowHeight;
                GUI.Label(new Rect(left, y, innerWidth, 23), stat.Label, itemHoverLabel);
                GUI.Label(new Rect(left, y, innerWidth, 23), stat.Value, itemHoverValue);
                HudFill(new Rect(left, y + 24, innerWidth, 5), ItemHoverTrack);
                if (stat.Fraction > 0f) HudFill(new Rect(left, y + 24, innerWidth * stat.Fraction, 5), HudGold);
            }

            float footerY = panel.yMax - footerHeight;
            HudFill(new Rect(left, footerY + 3, innerWidth, 1), ItemHoverTrack);
            GUI.Label(new Rect(left, footerY + 8, 87, 30), "Công dụng", itemHoverUsageLabel);
            GUI.Label(new Rect(left + 89, footerY + 8, innerWidth - 89, 30), item.Usage, itemHoverUsage);
        }

        private static Rect PositionItemHover(Rect anchor, Rect preferredPanelEdge, Rect viewport, Vector2 size)
        {
            const float gap = 12f, margin = 10f;
            float minX = viewport.xMin + margin, maxX = viewport.xMax - size.x - margin;
            float x = preferredPanelEdge.xMin - gap - size.x;
            if (x < minX) x = preferredPanelEdge.xMax + gap;
            if (x > maxX) x = anchor.xMax + gap;
            if (x > maxX) x = anchor.xMin - gap - size.x;
            return new Rect(Mathf.Clamp(x, minX, maxX),
                Mathf.Clamp(anchor.yMin, viewport.yMin + margin, viewport.yMax - size.y - margin), size.x, size.y);
        }

        private void ItemHoverStyles()
        {
            if (itemHoverName != null) return;
            itemHoverName = new GUIStyle(hudBody) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            itemHoverLabel = new GUIStyle(hudSmall) { fontSize = 17, wordWrap = false, alignment = TextAnchor.MiddleLeft };
            itemHoverValue = new GUIStyle(itemHoverLabel) { alignment = TextAnchor.MiddleRight, normal = { textColor = HudGold } };
            itemHoverUsageLabel = new GUIStyle(itemHoverLabel) { fontSize = 15, normal = { textColor = HudGold } };
            itemHoverUsage = new GUIStyle(itemHoverLabel) { fontStyle = FontStyle.Bold };
        }
    }
}
