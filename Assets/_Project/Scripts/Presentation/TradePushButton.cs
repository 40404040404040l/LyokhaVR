using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LyokhaVR
{
    /// <summary>A kiosk key that fires only after a controller pushes it through its travel.</summary>
    public sealed class TradePushButton : MonoBehaviour
    {
        // Dimensions are in board units, at 1 mm per unit.
        const float RestFace = -42;
        const float Travel = 25;
        const float ClickDepth = 22;
        const float ReleaseDepth = 5;

        struct HandPress
        {
            public bool Armed;
            public bool Clicked;
        }

        UnityEngine.UI.Button action;
        Transform cap;
        MeshRenderer key;
        TMPro.TMP_Text caption;
        MaterialPropertyBlock tint;
        Vector2 face;
        HandPress[] press = new HandPress[0];
        float mouseUntil;

        public float Depression { get; private set; }

        public void Build(UnityEngine.UI.Button button)
        {
            action = button;
            action.transition = UnityEngine.UI.Selectable.Transition.None;
            var hitImage = GetComponent<UnityEngine.UI.Image>();
            hitImage.raycastTarget = false;
            hitImage.color = Color.clear;
            action.targetGraphic = null;

            var size = ((RectTransform)transform).rect.size;
            face = size - new Vector2(20, 16);
            TactileGeometry.Part("SteelBezel", transform, new Vector3(0, 0, -3),
                new Vector3(size.x, size.y, 20), "TerminalMetal");
            TactileGeometry.Part("RecessedSocket", transform, new Vector3(0, 0, -13),
                new Vector3(size.x - 8, size.y - 6, 12), "Rubber");

            cap = new GameObject("MovingPlunger", typeof(RectTransform)).transform;
            cap.SetParent(transform, false);
            var area = (RectTransform)cap;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            area.localPosition = new Vector3(0, 0, RestFace);
            key = TactileGeometry.Part("MoldedKeycap", cap, new Vector3(0, 0, 12),
                new Vector3(face.x, face.y, 28), "Key");
            caption = GetComponentInChildren<TMPro.TMP_Text>();
            caption.transform.SetParent(cap, false);
            var position = caption.rectTransform.localPosition;
            position.z = -4;
            caption.rectTransform.localPosition = position;
            tint = new MaterialPropertyBlock();
        }

        public void AnimateMouseClick() => mouseUntil = Time.unscaledTime + .13f;

        public void Tick(XRPokeInteractor[] hands, System.Action<XRPokeInteractor> onClick)
        {
            if (press.Length != hands.Length) press = new HandPress[hands.Length];
            float depth = Time.unscaledTime < mouseUntil ? Travel : 0;
            for (int i = 0; i < hands.Length; i++)
            {
                var hand = hands[i];
                if (!hand || !hand.isActiveAndEnabled)
                {
                    press[i] = default;
                    continue;
                }

                var local = transform.InverseTransformPoint(hand.GetAttachTransform(null).position);
                if (Mathf.Abs(local.x) > face.x * .5f || Mathf.Abs(local.y) > face.y * .5f)
                {
                    press[i] = default;
                    continue;
                }

                float pushed = local.z - RestFace;
                if (pushed <= -ReleaseDepth)
                {
                    press[i].Armed = action.interactable;
                    press[i].Clicked = false;
                }
                if (!press[i].Armed) continue;

                // The cap stays down while held, even if this sale emptied the slot.
                depth = Mathf.Max(depth, Mathf.Clamp(pushed, 0, Travel));
                if (pushed >= ClickDepth && !press[i].Clicked && action.interactable)
                {
                    press[i].Clicked = true;
                    onClick(hand);
                }
            }

            var position = cap.localPosition;
            position.z = Mathf.Lerp(position.z, RestFace + depth, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 42));
            cap.localPosition = position;
            Depression = Mathf.Clamp01((position.z - RestFace) / Travel);
            var color = action.interactable ? new Color(.82f, .52f, .14f) : new Color(.29f, .31f, .25f);
            tint.SetColor("_EmissionColor", color * (action.interactable ? .33f : .10f));
            TactileGeometry.Tint(key, color, tint);
            caption.color = action.interactable ? new Color(.10f, .10f, .065f) : new Color(.66f, .67f, .56f);
        }
    }
}
