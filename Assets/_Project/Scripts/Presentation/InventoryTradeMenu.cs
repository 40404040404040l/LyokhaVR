using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LyokhaVR
{
    /// <summary>World-anchored pockets and a separate placement at the recycling counter.</summary>
    public sealed class InventoryTradeMenu : MonoBehaviour
    {
        public bool IsOpen { get; private set; }
        public bool IsTrading { get; private set; }
        // Kept for old playtest callers. Shopping now uses physical shelf products.
        public bool IsShop => false;
        public string SelectedId { get; private set; }
        public GameObject Panel { get; private set; }
        public RectTransform Root => root;
        CourtyardSession session;
        RectTransform root;
        TMP_FontAsset font;
        TMP_Text title, stats, detail, result, endingMessage, endingTitle;
        readonly UnityEngine.UI.Button[] slots = new UnityEngine.UI.Button[6];
        UnityEngine.UI.Button sell, use, drop, ticket;
        UnityEngine.UI.Button pocketsTab, tradeTab;
        GameObject endingPanel;
        TactilePanel skin;

        public void Initialize(CourtyardSession owner)
        {
            session = owner; font = SpatialUI.CreateFont();
            var go = new GameObject("InventoryTradeCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            go.transform.SetParent(transform, false); root = go.GetComponent<RectTransform>();
            var canvas = go.GetComponent<Canvas>(); canvas.sortingOrder = 100; canvas.worldCamera = session.View;
            var scaler = go.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            canvas.renderMode = session.Demo.VRMode ? RenderMode.WorldSpace : RenderMode.ScreenSpaceOverlay;
            scaler.uiScaleMode = session.Demo.VRMode ? UnityEngine.UI.CanvasScaler.ScaleMode.ConstantPixelSize : UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            if (session.Demo.VRMode)
            {
                root.sizeDelta = new Vector2(1200, 800); root.localScale = Vector3.one * .00055f;
                var ray = go.AddComponent<TrackedDeviceGraphicRaycaster>(); ray.checkFor3DOcclusion = true; ray.blockingMask = ~(1 << 2); ray.ignoreReversedGraphics = false; ray.checkFor2DOcclusion = false;
            }
            else go.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var events = FindAnyObjectByType<EventSystem>();
            if (!events) events = new GameObject("TradeEventSystem").AddComponent<EventSystem>();
            if (session.Demo.VRMode)
            {
                foreach (var module in events.GetComponents<BaseInputModule>()) if (!(module is XRUIInputModule)) { module.enabled = false; Destroy(module); }
                if (!events.GetComponent<XRUIInputModule>()) events.gameObject.AddComponent<XRUIInputModule>();
            }
            else if (!events.GetComponent<InputSystemUIInputModule>()) events.gameObject.AddComponent<InputSystemUIInputModule>();

            Panel = SpatialUI.Box("InventoryTradePanel", root, new Vector2(.04f, .04f), new Vector2(.96f, .96f), SpatialUI.Background).gameObject;
            var panel = Panel.transform;
            SpatialUI.Box("Accent", panel, new Vector2(.035f, .957f), new Vector2(.965f, .965f), SpatialUI.Accent);
            title = Label("Title", panel, "КАРМАНЫ", 36, new Vector2(.04f, .855f), new Vector2(.50f, .94f));
            pocketsTab = Button("PocketsTab", panel, "Карманы", () => { IsTrading = false; Refresh(); }, new Vector2(.54f, .86f), new Vector2(.74f, .94f));
            tradeTab = Button("TradeTab", panel, "Приём", () => { if (session.CanTrade) { IsTrading = true; Refresh(); } }, new Vector2(.76f, .86f), new Vector2(.96f, .94f));
            stats = Label("Stats", panel, "", 23, new Vector2(.04f, .73f), new Vector2(.96f, .85f));
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i; float x = .04f + i % 2 * .295f, top = .70f - i / 2 * .19f;
                slots[i] = Button("ItemSlot" + i, panel, "Пусто", () => Select(index), new Vector2(x, top - .165f), new Vector2(x + .27f, top));
                var label = slots[i].GetComponentInChildren<TMP_Text>(); label.enableAutoSizing = true; label.fontSizeMin = 21; label.fontSizeMax = 27;
            }
            detail = Label("SelectedItem", panel, "Выбери находку.", 24, new Vector2(.65f, .43f), new Vector2(.96f, .70f));
            sell = Button("SellSelected", panel, "Продать", () => { session.Sell(SelectedId); Refresh(); }, new Vector2(.65f, .295f), new Vector2(.96f, .405f));
            use = Button("UseSelected", panel, "Использовать", () => { session.Use(SelectedId); Refresh(); }, new Vector2(.65f, .295f), new Vector2(.96f, .405f));
            drop = Button("DropSelected", panel, "Достать", () => { session.Drop(SelectedId); Refresh(); }, new Vector2(.65f, .165f), new Vector2(.96f, .275f));
            ticket = Button("BuyTicket", panel, "Купить билет · " + session.Demo.Config.CashGoal + " руб.", session.BuyTicket, new Vector2(.04f, .035f), new Vector2(.61f, .105f));
            result = Label("Feedback", panel, "", 17, new Vector2(.04f, .11f), new Vector2(.61f, .15f));
            result.enableAutoSizing = true; result.fontSizeMin = 14; result.fontSizeMax = 17;
            Button("CloseInventory", panel, "Закрыть", () => session.SetMenu(false), new Vector2(.65f, .035f), new Vector2(.96f, .145f));

            endingPanel = SpatialUI.Box("PoliceGameOverPanel", root, new Vector2(.10f, .18f), new Vector2(.90f, .82f), SpatialUI.Background).gameObject;
            endingTitle = Label("GameOverTitle", endingPanel.transform, "ИГРА ОКОНЧЕНА", 38, new Vector2(.06f, .7f), new Vector2(.94f, .91f));
            endingMessage = Label("GameOverReason", endingPanel.transform, "", 27, new Vector2(.06f, .35f), new Vector2(.94f, .68f));
            Button("RestartGame", endingPanel.transform, "Начать заново", session.RestartGame, new Vector2(.07f, .09f), new Vector2(.49f, .28f));
            Button("MainMenu", endingPanel.transform, "Главное меню", session.GoToMainMenu, new Vector2(.53f, .09f), new Vector2(.93f, .28f));
            if(session.Demo.VRMode)
            {
                Canvas.ForceUpdateCanvases();
                skin=TactilePanel.Attach(Panel,TactilePanelStyle.Organizer);
                TactilePanel.Attach(endingPanel,TactilePanelStyle.Detention);
                VRPanelHands.Ensure(session.PlayerRoot);
            }
            endingPanel.SetActive(false); root.gameObject.SetActive(false);
        }

        public void Show(bool open)
        {
            IsOpen = open; IsTrading = open && !session.Rules.State.IsFinished && session.CanTrade;
            root.gameObject.SetActive(open);
            if (open && session.Demo.VRMode)
            {
                root.localScale = Vector3.one * .00055f;
                if (IsTrading && session.TradePanelAnchor)
                    root.SetPositionAndRotation(session.TradePanelAnchor.position, session.TradePanelAnchor.rotation);
                else
                    PlaceInFront();
            }
            if (open) Refresh();
        }
        void PlaceInFront()
        {
            var gaze = session.View.transform.forward;
            var horizontal = Vector3.ProjectOnPlane(gaze, Vector3.up);
            var level = horizontal.sqrMagnitude < .1f ? session.PlayerRoot.forward : horizontal.normalized;
            var forward = (level + Vector3.up * Mathf.Clamp(gaze.y / Mathf.Max(.25f, horizontal.magnitude), -.65f, .35f)).normalized;
            float distance = .57f;
            // Do not put a readable panel behind a nearby wall. It stays at this pose until reopened.
            // Reserve space for the whole panel, including door frames beside its centre.
            if (Physics.SphereCast(session.View.transform.position, .31f, forward, out var hit, distance + .08f, 1, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(.32f, hit.distance - .08f);
            float scale = Mathf.Min(1, distance / .50f);
            root.localScale = Vector3.one * (.00055f * scale);
            var position = session.View.transform.position + forward * distance - Vector3.up * (.08f * scale);
            position.y = Mathf.Max(session.PlayerRoot.position.y + .12f + .24f * scale, position.y);
            root.SetPositionAndRotation(position, Quaternion.LookRotation(position - session.View.transform.position, Vector3.up));
        }
        public void Select(int index)
        {
            var inventory = session.Rules.State.Inventory;
            SelectedId = index >= 0 && index < inventory.Count ? inventory[index].Id : null; Refresh();
        }
        void Update() { if (IsOpen) Refresh(); }
        void Refresh()
        {
            var state = session.Rules.State;
            Panel.SetActive(!state.IsFinished); endingPanel.SetActive(state.IsFinished);
            if (state.IsFinished)
            {
                bool won = state.Ending == Ending.Ticket;
                endingTitle.text = won ? "БИЛЕТ ДОМОЙ КУПЛЕН" : "ИГРА ОКОНЧЕНА";
                endingMessage.text = session.PoliceMessage;
                var endingSkin = endingPanel.GetComponent<TactilePanel>();
                if (endingSkin && endingSkin.Style != (won ? TactilePanelStyle.MainMenu : TactilePanelStyle.Detention))
                    endingSkin.SetStyle(won ? TactilePanelStyle.MainMenu : TactilePanelStyle.Detention);
                return;
            }
            title.text = IsTrading ? "ПРИЁМ НАХОДОК" : "КАРМАНЫ";
            if(skin&&skin.Style!=(IsTrading?TactilePanelStyle.Recycling:TactilePanelStyle.Organizer))skin.SetStyle(IsTrading?TactilePanelStyle.Recycling:TactilePanelStyle.Organizer);
            title.enableAutoSizing = true; title.fontSizeMin = 29; title.fontSizeMax = 36;
            pocketsTab.gameObject.SetActive(session.CanTrade || IsTrading); tradeTab.gameObject.SetActive(session.CanTrade || IsTrading);
            tradeTab.interactable = session.CanTrade;
            stats.text = $"Место {state.UsedSlots}/{state.Capacity}    •    Билет: {state.Cash}/{session.Demo.Config.CashGoal} руб.    •    HP {state.Health}/{session.Demo.Config.MaxHealth}\nЗаряд фонарика: {Mathf.CeilToInt(state.BatterySeconds)} с";
            ticket.gameObject.SetActive(!IsTrading);
            ticket.interactable = state.Cash >= session.Demo.Config.CashGoal;
            for (int i = 0; i < slots.Length; i++)
            {
                var item = i < state.Inventory.Count ? state.Inventory[i] : null;
                slots[i].interactable = item != null;
                slots[i].GetComponentInChildren<TMP_Text>().text = item == null ? "— пусто —" : item.Name + "\n" + item.Slots + " яч.";
                slots[i].GetComponent<UnityEngine.UI.Image>().color = item != null && item.Id == SelectedId ? SpatialUI.Selection : SpatialUI.Control;
                if(session.Demo.VRMode)
                {
                    var physical=item==null?null:session.FindObjects.FirstOrDefault(x=>x&&x.ItemId==item.Id);
                    slots[i].GetComponent<TactileButton>()?.BindPreview(physical,item?.Id);
                }
            }
            var selected = state.Inventory.FirstOrDefault(x => x.Id == SelectedId);
            if (selected == null) SelectedId = null;
            bool tradable = selected != null && selected.Price > 0 && selected.Category != ItemCategory.Special;
            detail.text = selected == null ? IsTrading ? "Выбери находку для продажи." : "Выбери находку." : selected.Name + "\n" + selected.Slots + " яч.\n" +
                (tradable ? "Цена: " + selected.Price + " руб." : selected.IsTrashFood ? "Можно съесть." : selected.Kind == ItemKind.Wallet ?
                "Верни в ящик кв. " + selected.OwnerApartment + "." + (selected.WalletCashTaken ? "\nКошелёк пуст." : "\nКупюры вытягиваются рукой.") :
                selected.Kind == ItemKind.Medkit ? "Полностью восстановит HP." : selected.Kind == ItemKind.Food ? "Восстановит до " + selected.Healing + " HP." : "Пополнит заряд фонарика.");
            sell.gameObject.SetActive(IsTrading); use.gameObject.SetActive(!IsTrading); drop.gameObject.SetActive(!IsTrading);
            sell.GetComponentInChildren<TMP_Text>().text = tradable ? "Продать · " + selected.Price + " руб." : "Не продаётся";
            sell.interactable = tradable && session.CanTrade;
            use.GetComponentInChildren<TMP_Text>().text = selected != null && (selected.IsTrashFood || selected.Kind == ItemKind.Food) ? "Съесть" : "Использовать";
            use.interactable = selected != null && (selected.IsTrashFood || selected.Kind == ItemKind.Medkit || selected.Kind == ItemKind.Battery || selected.Kind == ItemKind.Food);
            drop.interactable = selected != null;
            result.text = IsTrading && !session.CanTrade ? "Вернись к стойке приёма." : session.Demo.Message;
        }
        TMP_Text Label(string name, Transform parent, string text, float size, Vector2 min, Vector2 max) => SpatialUI.Label(name, parent, font, text, size, min, max);
        UnityEngine.UI.Button Button(string name, Transform parent, string text, Action action, Vector2 min, Vector2 max) => SpatialUI.Button(name, parent, font, text, action, min, max);
        void OnDestroy() { if (root) Destroy(root.gameObject); if (font) Destroy(font); }
    }
}
