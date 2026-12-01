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
        TimedPoliceSearch search;
        TMP_Text batteryText;
        TMP_FontAsset font;
        UnityEngine.UI.Image screen;
        AudioSource confirmation;
        AudioClip shelterTone;
        int previousZone = -1;
        bool wasHiding;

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
            Part("Strap", new Vector3(0, 0, .017f), new Vector3(.053f, .19f, .008f));
            Part("WatchCase", new Vector3(0, 0, .009f), new Vector3(.124f, .125f, .018f));
            foreach(var x in new[]{-.057f,.057f})
            {
                TactileGeometry.Part("RaisedBezel",Watch,new Vector3(x,0,-.001f),new Vector3(.007f,.117f,.005f),"CaseOlive");
                foreach(var y in new[]{-.057f,.057f})TactileGeometry.Part("WatchBolt",Watch,new Vector3(x,y,-.004f),Vector3.one*.004f,"Screw");
            }
            foreach(var y in new[]{-.057f,.057f})TactileGeometry.Part("RaisedBezel",Watch,new Vector3(0,y,-.001f),new Vector3(.117f,.007f,.005f),"CaseOlive");
            TactileGeometry.Part("WatchSideButton",Watch,new Vector3(.065f,.025f,.006f),new Vector3(.008f,.017f,.01f),"Rubber");
            var go = new GameObject("WristStatusCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            go.transform.SetParent(Watch, false); Panel = go;
            // Keep the screen in front of the case; coplanar geometry flickers in stereo.
            go.transform.localPosition = Vector3.back * .002f;
            var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(280, 280); rect.localScale = Vector3.one * .00038f;
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = search.Session.View;
            canvas.sortingOrder = 10; go.GetComponent<UnityEngine.UI.CanvasScaler>().dynamicPixelsPerUnit = 2;
            screen = SpatialUI.Box("WatchScreen", rect, Vector2.zero, Vector2.one, SpatialUI.Background).GetComponent<UnityEngine.UI.Image>();
            TimeText = Label("Time", "04:00", 52, new Vector2(.07f, .73f), new Vector2(.93f, .96f));
            HealthText = Label("Health", "HP 5/5", 38, new Vector2(.07f, .52f), new Vector2(.93f, .73f));
            batteryText = Label("Charge", "ЗАРЯД 120 с", 27, new Vector2(.07f, .36f), new Vector2(.93f, .52f));
            SpatialUI.Box("Divider", rect, new Vector2(.07f, .335f), new Vector2(.93f, .343f), SpatialUI.Accent);
            AlertText = Label("Event", "", 27, new Vector2(.07f, .025f), new Vector2(.93f, .32f));
            AlertText.enableAutoSizing = true; AlertText.fontSizeMin = 23; AlertText.fontSizeMax = 29;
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
            text.color = SpatialUI.Accent; text.alignment = TextAlignmentOptions.MidlineLeft; return text;
        }
        void Part(string name, Vector3 position, Vector3 size)
        {
            TactileGeometry.Part(name,Watch,position,size,name=="WatchCase"?"CaseOlive":"Rubber");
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
            HealthText.color = state.Health <= 2 ? new Color(1, .43f, .32f) : SpatialUI.Accent;
            batteryText.text = "ЗАРЯД " + Mathf.CeilToInt(state.BatterySeconds) + " с";
            bool hiding = search.Cycle.Phase == PoliceSearchPhase.Hiding, hidden = search.OccupiedZone >= 0;
            screen.color = hiding ? new Color(.11f, .045f, .025f) : SpatialUI.Background;
            AlertText.text = hiding ? "СИРЕНА " + Mathf.CeilToInt((float)search.Cycle.Remaining) + " с\n" + (hidden ? "В УКРЫТИИ" : "ВНЕ УКРЫТИЯ") :
                Time.time < search.OutcomeUntil ? "Проверка окончена\n" + (state.IsFinished ? "Тебя нашли" : "Можно идти") :
                hidden ? "В УКРЫТИИ" : "X — карманы";
            AlertText.color = hiding ? new Color(1, .72f, .38f) : SpatialUI.Accent;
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
