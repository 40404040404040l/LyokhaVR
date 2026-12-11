using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LyokhaVR
{
    /// <summary>The two screens mounted on the courtyard recycling kiosk.</summary>
    public sealed class TradeKiosk : MonoBehaviour
    {
        [SerializeField] CourtyardSession session;
        [SerializeField] Transform leftBoard;
        [SerializeField] Transform rightBoard;

        const int RowsPerBoard = 3;
        readonly Row[] rows = new Row[2 * RowsPerBoard];
        readonly TMP_Text[] status = new TMP_Text[2];
        TMP_FontAsset font;
        AudioSource audioSource;
        AudioClip click;
        string feedback;
        float feedbackUntil;
        XRPokeInteractor[] hands = Array.Empty<XRPokeInteractor>();
        float nextHandScan;

        sealed class Row
        {
            public TMP_Text Name;
            public TMP_Text Caption;
            public UnityEngine.UI.Button Button;
            public string ItemId;
            public TradePushButton Push;
            public Action<XRPokeInteractor> Press;
        }

        bool CanUse => session.CanTrade && !session.MenuOpen && !session.Rules.State.IsFinished
            && Vector3.Dot(leftBoard.forward, session.PlayerRoot.position - leftBoard.position) < 0;

        void Start()
        {
            if (!session || !leftBoard || !rightBoard)
            {
                enabled = false;
                return;
            }

            font = SpatialUI.CreateFont();
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = .8f;
            audioSource.minDistance = .6f;
            click = Resources.Load<AudioClip>("TactileUI/KeyClick");
            BuildBoard(leftBoard, 0);
            BuildBoard(rightBoard, 1);
            Refresh();
        }

        void BuildBoard(Transform mount, int board)
        {
            var screen = new GameObject("TradeScreen", typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)screen.transform;
            rect.SetParent(mount, false);
            rect.sizeDelta = new Vector2(800, 660);
            rect.localScale = Vector3.one * .001f;
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = session.View;

            SpatialUI.Box("PaintedSteel", rect, Vector2.zero, Vector2.one, new Color(.09f, .125f, .105f));
            SpatialUI.Box("HeaderPlate", rect, new Vector2(.025f, .825f), new Vector2(.975f, .975f),
                new Color(.78f, .73f, .57f));
            var title = SpatialUI.Label("Title", rect, font, board == 0 ? "КАРМАНЫ  1–3" : "КАРМАНЫ  4–6",
                49, new Vector2(.06f, .835f), new Vector2(.94f, .965f));
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = new Color(.18f, .13f, .08f);

            for (int slot = 0; slot < RowsPerBoard; slot++)
            {
                int index = board * RowsPerBoard + slot;
                float top = .802f - .215f * slot;
                SpatialUI.Box("ItemStrip" + index, rect, new Vector2(.03f, top - .196f), new Vector2(.97f, top),
                    new Color(.15f, .20f, .16f));
                var name = SpatialUI.Label("FindName" + index, rect, font, "", 40,
                    new Vector2(.065f, top - .181f), new Vector2(.55f, top - .012f));
                name.alignment = TextAlignmentOptions.MidlineLeft;
                name.enableAutoSizing = true;
                name.fontSizeMin = 30;
                name.fontSizeMax = 43;
                name.color = new Color(.95f, .91f, .78f);

                var button = SpatialUI.Button("SellKioskItem" + index, rect, font, "",
                    () => Sell(index), new Vector2(.575f, top - .179f), new Vector2(.945f, top - .018f));
                var caption = button.GetComponentInChildren<TMP_Text>();
                caption.fontSize = 34;
                caption.alignment = TextAlignmentOptions.Center;
                rows[index] = new Row { Name = name, Caption = caption, Button = button };
            }

            status[board] = SpatialUI.Label("Status", rect, font, "", 33,
                new Vector2(.06f, .027f), new Vector2(.94f, .148f));
            status[board].alignment = TextAlignmentOptions.MidlineLeft;
            status[board].color = new Color(.91f, .86f, .68f);
            Canvas.ForceUpdateCanvases();
            for (int i = board * RowsPerBoard; i < (board + 1) * RowsPerBoard; i++)
            {
                var row = rows[i];
                var button = row.Button;
                row.Push = button.gameObject.AddComponent<TradePushButton>();
                row.Push.Build(button);
                row.Press = hand => Click(row, hand);
                if (!session.Demo.VRMode)
                {
                    Vector2 size = ((RectTransform)button.transform).rect.size;
                    var collider = button.gameObject.AddComponent<BoxCollider>();
                    collider.center = new Vector3(0, 0, -43);
                    collider.size = new Vector3(size.x, size.y, 5);
                }
            }
        }

        void LateUpdate()
        {
            if (session.Demo.VRMode && hands.Length < 2 && Time.unscaledTime >= nextHandScan)
            {
                hands = session.PlayerRoot.GetComponentsInChildren<XRPokeInteractor>(true);
                nextHandScan = Time.unscaledTime + .5f;
            }
            Refresh();
            foreach (var row in rows) row.Push.Tick(hands, row.Press);
        }

        void Refresh()
        {
            var inventory = session.Rules.State.Inventory;
            bool canUse = CanUse;
            // Keep a find in its slot as long as it is carried. An adjacent item never
            // slides under a controller that is still in contact with a sold key.
            foreach (var row in rows)
            {
                if (row.ItemId == null) continue;
                bool present = false;
                foreach (var item in inventory)
                    if (item.Id == row.ItemId) { present = true; break; }
                if (!present) row.ItemId = null;
            }

            foreach (var item in inventory)
            {
                if (Array.Exists(rows, row => row.ItemId == item.Id)) continue;
                var slot = Array.Find(rows, row => row.ItemId == null);
                if (slot != null) slot.ItemId = item.Id;
            }

            foreach (var row in rows)
            {
                ItemInstance find = null;
                if (row.ItemId != null)
                    foreach (var item in inventory)
                        if (item.Id == row.ItemId) { find = item; break; }

                bool saleable = find != null && find.Price > 0 && find.Category != ItemCategory.Special;
                UpdateText(row.Name, find?.Name ?? "—");
                UpdateText(row.Caption, saleable ? $"ПРОДАТЬ\n{find.Price} руб." : find == null ? "—" : "НЕ СДАЁТСЯ");
                row.Button.interactable = canUse && saleable;
            }

            UpdateText(status[0], $"НА РУКАХ  {session.Rules.State.Cash} руб.");
            UpdateText(status[1], Time.unscaledTime < feedbackUntil ? feedback :
                !session.CanTrade ? "Подойди к пункту" :
                inventory.Count == 0 ? "Карманы пусты" : session.Demo.VRMode ? "Нажми рукой" : "Наведи прицел и нажми ЛКМ");
        }

        static void UpdateText(TMP_Text label, string value)
        {
            if (label.text != value) label.text = value;
        }

        void Sell(int index)
        {
            var row = rows[index];
            if (!CanUse || !row.Button.interactable || row.ItemId == null) return;
            if (!session.Sell(row.ItemId)) return;

            row.ItemId = null;
            feedback = session.Demo.Message;
            feedbackUntil = Time.unscaledTime + 2.5f;
        }

        public bool TryDesktopClick(Collider target)
        {
            var button = target.GetComponent<UnityEngine.UI.Button>();
            var row = button ? Array.Find(rows, candidate => candidate.Button == button) : null;
            if (row == null) return false;
            if (row.ItemId != null && button.interactable && CanUse)
            {
                row.Push.AnimateMouseClick();
                Click(row, null);
            }
            return true;
        }

        void Click(Row row, XRPokeInteractor hand)
        {
            if (!CanUse || row.ItemId == null || !row.Button.interactable) return;
            row.Button.onClick.Invoke();
            if (row.ItemId != null) return;
            if (click) audioSource.PlayOneShot(click, .45f);
            if (hand) hand.GetComponentInParent<HapticImpulsePlayer>()?.SendHapticImpulse(.23f, .055f);
        }

        void OnDestroy()
        {
            if (font) Destroy(font);
        }
    }
}
