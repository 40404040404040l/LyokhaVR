using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LyokhaVR
{
    /// <summary>A physical left-wrist display. Its pose belongs to the hand, never the camera.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class VRWristHUD : MonoBehaviour
    {
        public Transform Watch { get; private set; }
        public GameObject Panel { get; private set; }
        public TMP_Text AlertText { get; private set; }
        public TMP_Text HealthText { get; private set; }
        public TMP_Text TimeText { get; private set; }
        public TMP_Text CashText { get; private set; }
        TimedPoliceSearch search;
        TMP_Text batteryText;
        TMP_FontAsset font;
        UnityEngine.UI.Image screen;
        AudioSource confirmation;
        AudioClip shelterTone;
        int previousZone = -1;
        bool wasHiding;
        static readonly CultureInfo RubleFormat = CultureInfo.GetCultureInfo("ru-RU");
        static readonly Color LcdInk = new Color(.73f, .9f, .69f), LCD = new Color(.055f, .081f, .043f);

        public void Initialize(TimedPoliceSearch owner)
        {
            search = owner; font = SpatialUI.CreateFont();
        }
        void BuildWatch()
        {
            var hand = search.Session.PlayerRoot.GetComponentsInChildren<NearFarInteractor>(true)
                .FirstOrDefault(h => h.GetComponentsInParent<Transform>().Any(t => t.name.Contains("Left")));
            // XRI can finish constructing/reparenting its controllers after session Start.
            if (!hand) return;
            Watch = new GameObject("LeftWristWatch").transform; Watch.SetParent(hand.transform, false);
            Watch.localPosition = new Vector3(0, .045f, -.105f);
            // Canvas faces -Z; the watch face points out of the back of the hand (+Y).
            Watch.localRotation = Quaternion.Euler(90, 0, 0);
            TactileGeometry.Part("Worn rubber strap", Watch, new Vector3(0, 0, .014f), new Vector3(.045f, .150f, .008f), "Rubber");
            TactileGeometry.Part("Loose strap keeper", Watch, new Vector3(0, -.057f, .011f), new Vector3(.055f, .012f, .010f), "TerminalMetal");
            TactileGeometry.Part("Resin case", Watch, new Vector3(0, 0, .008f), new Vector3(.087f, .105f, .018f), "CaseOlive");
            TactileGeometry.Part("Dark bezel", Watch, new Vector3(0, 0, -.0015f), new Vector3(.081f, .098f, .005f), "Rubber");
            TactileGeometry.Part("Side key", Watch, new Vector3(.043f, -.017f, .008f), new Vector3(.006f, .014f, .01f), "TerminalMetal");
            foreach (float x in new[] { -.038f, .038f })
                foreach (float y in new[] { -.045f, .045f })
                    TactileGeometry.Part("Case screw", Watch, new Vector3(x, y, -.004f), Vector3.one * .004f, "Screw");

            var go = new GameObject("WristStatusCanvas", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(Watch, false);
            Panel = go;
            go.transform.localPosition = Vector3.back * .0045f;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(260, 302);
            rect.localScale = Vector3.one * .00029f;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = search.Session.View;
            canvas.sortingOrder = 10;
            screen = SpatialUI.Box("LCD", rect, Vector2.zero, Vector2.one, LCD).GetComponent<UnityEngine.UI.Image>();

            TimeText = Label("Time", "04:00", 26, new Vector2(.065f, .825f), new Vector2(.47f, .975f));
            batteryText = Label("Charge", "120 с", 24, new Vector2(.48f, .825f), new Vector2(.935f, .975f));
            batteryText.alignment = TextAlignmentOptions.MidlineRight;
            SpatialUI.Box("Top divider", rect, new Vector2(.062f, .81f), new Vector2(.938f, .817f), new Color(.44f, .56f, .40f, .55f));
            HealthText = Label("Health", "HP 5/5", 48, new Vector2(.065f, .55f), new Vector2(.935f, .802f));
            CashText = Label("Cash", "0 руб.", 51, new Vector2(.065f, .285f), new Vector2(.935f, .55f));
            CashText.enableAutoSizing = true;
            CashText.fontSizeMin = 29;
            CashText.fontSizeMax = 51;
            SpatialUI.Box("Bottom divider", rect, new Vector2(.062f, .263f), new Vector2(.938f, .27f), new Color(.44f, .56f, .40f, .55f));
            AlertText = Label("Event", "", 25, new Vector2(.065f, .025f), new Vector2(.935f, .243f));
            AlertText.enableAutoSizing = true;
            AlertText.fontSizeMin = 18;
            AlertText.fontSizeMax = 25;
            Crack(rect, new Vector2(.995f,.98f), new Vector2(.898f,.89f), new Vector2(.922f,.82f),
                new Vector2(.854f,.739f), new Vector2(.86f,.69f));
            Crack(rect, new Vector2(.922f,.82f), new Vector2(.978f,.78f), new Vector2(.998f,.72f));
            Crack(rect, new Vector2(.009f,.165f), new Vector2(.089f,.104f), new Vector2(.126f,.107f), new Vector2(.18f,.035f));
            confirmation = search.Session.View.gameObject.AddComponent<AudioSource>();
            confirmation.playOnAwake = false; confirmation.volume = .13f; confirmation.spatialBlend = 0;
            const int rate = 22050; var samples = new float[rate / 5];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                samples[i] = Mathf.Sin(2 * Mathf.PI * (t < .1f ? 660 : 880) * t) * Mathf.Sin(Mathf.PI * i / samples.Length) * .18f;
            }
            shelterTone = AudioClip.Create("Shelter confirmed", samples.Length, 1, rate, false); shelterTone.SetData(samples, 0);
        }
        TMP_Text Label(string name, string value, float size, Vector2 min, Vector2 max)
        {
            var text = SpatialUI.Label(name, Panel.transform, font, value, size, min, max);
            text.color = LcdInk; text.alignment = TextAlignmentOptions.MidlineLeft; return text;
        }
        static void Crack(RectTransform screen, params Vector2[] branch)
        {
            for (int i = 1; i < branch.Length; i++)
            {
                var a = Vector2.Scale(branch[i - 1] - Vector2.one * .5f, screen.sizeDelta);
                var b = Vector2.Scale(branch[i] - Vector2.one * .5f, screen.sizeDelta);
                var segment = SpatialUI.Box("Glass crack", screen, Vector2.one * .5f, Vector2.one * .5f,
                    new Color(.74f, .80f, .70f, .44f));
                segment.anchoredPosition = (a + b) * .5f;
                segment.sizeDelta = new Vector2((b - a).magnitude, 1.65f);
                segment.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }
        }

        void LateUpdate()
        {
            if (!Watch && search) BuildWatch();
            if (!Watch || search.Cycle == null) return;
            var session = search.Session; var state = session.Rules.State;
            bool tracked = XRController.leftHand != null && XRController.leftHand.isTracked.isPressed;
            Watch.gameObject.SetActive(tracked && !state.IsFinished);
            int minute = state.MinuteOfDay;
            TimeText.text = (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
            HealthText.text = "HP " + state.Health + "/" + session.Demo.Config.MaxHealth;
            HealthText.color = state.Health <= 2 ? new Color(1, .43f, .32f) : LcdInk;
            CashText.text = state.Cash.ToString("N0", RubleFormat) + " руб.";
            batteryText.text = Mathf.CeilToInt(state.BatterySeconds) + " с";
            bool hiding = search.Cycle.Phase == PoliceSearchPhase.Hiding, hidden = search.OccupiedZone >= 0;
            screen.color = hiding ? new Color(.13f, .060f, .024f) : LCD;
            AlertText.text = hiding ? "СИРЕНА " + Mathf.CeilToInt((float)search.Cycle.Remaining) + " с\n" + (hidden ? "В УКРЫТИИ" : "ВНЕ УКРЫТИЯ") :
                Time.time < search.OutcomeUntil ? "ПРОВЕРКА ОКОНЧЕНА" : hidden ? "В УКРЫТИИ" : "X — КАРМАНЫ";
            AlertText.color = hiding ? new Color(1, .72f, .38f) : LcdInk;
            if (hiding && hidden && (!wasHiding || previousZone != search.OccupiedZone)) confirmation.PlayOneShot(shelterTone);
            wasHiding = hiding; previousZone = search.OccupiedZone;
        }
        void OnDestroy()
        {
            if (Watch) Destroy(Watch.gameObject);
            if (font) Destroy(font);
            if (confirmation) Destroy(confirmation); if (shelterTone) Destroy(shelterTone);
        }
    }
}
