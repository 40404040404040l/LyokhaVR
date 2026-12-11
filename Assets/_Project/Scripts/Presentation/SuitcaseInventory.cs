using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LyokhaVR
{
    public sealed class SuitcaseInventory : MonoBehaviour
    {
        const int Capacity = 6;
        const float OpenAngle = 106f;
        const float AimDistance = 2.4f;
        static readonly Color StrapColor = new Color(.23f, .20f, .13f);
        static readonly Color FocusColor = new Color(.94f, .67f, .22f);

        CourtyardSession session;
        SuitcaseVisual visual;
        Transform contents;
        TextMeshPro tooltip;
        TMP_FontAsset font;
        readonly List<Slot> slots = new List<Slot>();
        readonly List<(Slot slot, IXRSelectInteractor hand)> grabs = new List<(Slot, IXRSelectInteractor)>();
        MaterialPropertyBlock tint;
        NearFarInteractor[] hands;
        bool[] previousFar, previousActivate;
        Slot desktopAim, highlighted;
        float angle;

        public bool IsOpen { get; private set; }
        public Transform CaseRoot => visual.Root;

        sealed class Slot : IXRSelectFilter
        {
            public int Index;
            public string Id;
            public ItemInstance Data;
            public BoxCollider Collider;
            public GameObject Holder;
            public MeshRenderer Strap;
            public XRSimpleInteractable Interactable;
            public bool canProcess => true;

            public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable target)
                => Vector3.Distance(interactor.transform.position, Collider.ClosestPoint(interactor.transform.position)) <= .23f;
        }

        public void Initialize(CourtyardSession owner)
        {
            session = owner;
            tint = new MaterialPropertyBlock();
            visual = new SuitcaseVisual(transform);
            contents = SuitcaseVisual.Node("Contents", visual.Root, Vector3.zero);
            font = SpatialUI.CreateFont();
            tooltip = new GameObject("SuitcaseFindHint").AddComponent<TextMeshPro>();
            tooltip.transform.SetParent(transform, false);
            tooltip.font = font;
            tooltip.fontSize = .29f;
            tooltip.enableAutoSizing = true;
            tooltip.fontSizeMin = .21f;
            tooltip.fontSizeMax = .29f;
            tooltip.rectTransform.sizeDelta = new Vector2(.38f, .116f);
            tooltip.alignment = TextAlignmentOptions.Center;
            tooltip.color = new Color(1, .95f, .82f);
            tooltip.outlineWidth = .16f;
            tooltip.raycastTarget = false;
            SuitcaseVisual.Part(tooltip.transform, "HintBacking", Vector3.forward * .009f,
                new Vector3(.40f, .126f, .012f), "Rubber");
            tooltip.gameObject.SetActive(false);

            hands = owner.PlayerRoot.GetComponentsInChildren<NearFarInteractor>(true);
            previousFar = new bool[hands.Length];
            previousActivate = new bool[hands.Length];
        }

        public void Toggle() => SetOpen(!IsOpen);

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            if (open)
            {
                if (session.Rules.State.IsFinished || !TryPlace())
                {
                    session.Demo.SetMessage("Нужно немного больше места перед собой, чтобы раскрыть чемодан.");
                    return;
                }
                angle = 0;
                visual.Lid.localRotation = Quaternion.identity;
                visual.Root.gameObject.SetActive(true);
                contents.gameObject.SetActive(true);
                for (int i = 0; i < hands.Length; i++)
                {
                    previousFar[i] = hands[i].enableFarCasting;
                    previousActivate[i] = hands[i].allowHoveredActivate;
                    hands[i].enableFarCasting = true;
                    hands[i].allowHoveredActivate = true;
                }
            }
            else
            {
                ClearContents();
                contents.gameObject.SetActive(false);
                for (int i = 0; i < hands.Length; i++)
                {
                    if (!hands[i]) continue;
                    hands[i].enableFarCasting = previousFar[i];
                    hands[i].allowHoveredActivate = previousActivate[i];
                }
            }
            IsOpen = open;
        }

        bool TryPlace()
        {
            var view = session.View.transform;
            var forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .1f) forward = session.PlayerRoot.forward;
            var yaw = Quaternion.LookRotation(forward);
            var origin = view.position;
            origin.y = Mathf.Max(session.PlayerRoot.position.y + .60f, view.position.y - .42f);
            bool found = false;
            for (float distance = 1.02f; distance >= .50f; distance -= .12f)
            {
                var center = origin + forward * distance;
                var shellCenter = center + Vector3.up * .20f;
                if (Physics.Linecast(origin, center, 1, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.CheckBox(shellCenter, new Vector3(.44f, .27f, .295f), yaw, 1, QueryTriggerInteraction.Ignore)) continue;
                visual.Root.SetPositionAndRotation(center, yaw * Quaternion.Euler(-8, 0, 0));
                found = true;
                break;
            }
            return found;
        }

        void LateUpdate()
        {
            if (visual == null || !visual.Root.gameObject.activeSelf) return;
            angle = Mathf.MoveTowards(angle, IsOpen ? OpenAngle : 0, Time.unscaledDeltaTime * 430f);
            visual.Lid.localRotation = Quaternion.Euler(angle, 0, 0);
            if (!IsOpen)
            {
                if (angle <= 0) visual.Root.gameObject.SetActive(false);
                return;
            }
            if (angle < 70) return;

            for (int i = 0; i < grabs.Count; i++)
                FinishGrab(grabs[i].slot, grabs[i].hand);
            grabs.Clear();
            if (!IsOpen) return;

            SyncContents();
            var focus = session.Demo.VRMode
                ? slots.FirstOrDefault(s => s.Interactable && s.Interactable.isHovered)
                : desktopAim;
            ShowFocus(focus);
        }

        void SyncContents()
        {
            var inventory = session.Rules.State.Inventory;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                var slot = slots[i];
                if (inventory.Any(item => item.Id == slot.Id)) continue;
                RemoveSlot(slot);
                slots.RemoveAt(i);
            }
            foreach (var item in inventory)
            {
                if (slots.Any(slot => slot.Id == item.Id)) continue;
                for (int index = 0; index < Capacity; index++)
                {
                    if (slots.Any(slot => slot.Index == index)) continue;
                    AddItem(item, index);
                    break;
                }
            }

        }

        void AddItem(ItemInstance data, int index)
        {
            var position = new Vector3((index % 3 - 1) * .247f, .024f, (index / 3 == 0 ? -.110f : .113f));
            var slot = CreateSlot("Stored_" + data.Kind, position, data);
            slot.Index = index;
            var item = session.FindObjects.FirstOrDefault(candidate => candidate && candidate.ItemId == data.Id);
            if (item)
            {
                var model = SuitcaseVisual.Node("FindModel", slot.Holder.transform, Vector3.zero);
                Bounds bounds = CopyVisual(item, model);
                slot.Collider.center = Vector3.up * (bounds.size.y * .5f + .016f);
                slot.Collider.size = new Vector3(Mathf.Max(.078f, bounds.size.x + .028f), Mathf.Max(.065f, bounds.size.y + .033f),
                    Mathf.Max(.082f, bounds.size.z + .028f));
            }
            else slot.Collider.enabled = false;

            slot.Strap = SuitcaseVisual.Part(slot.Holder.transform, "ElasticStrap", new Vector3(0, .008f, -.074f),
                new Vector3(.20f, .017f, .029f), "Fabric");
            TactileGeometry.Tint(slot.Strap, StrapColor, tint);
            for (int direction = -1; direction <= 1; direction += 2)
                SuitcaseVisual.Part(slot.Holder.transform, "StrapFastener", new Vector3(direction * .093f, .016f, -.074f),
                    new Vector3(.024f, .015f, .033f), "TerminalMetal");
            slots.Add(slot);
        }

        Slot CreateSlot(string name, Vector3 position, ItemInstance data)
        {
            var holder = SuitcaseVisual.Node(name, contents, position).gameObject;
            holder.layer = 6;
            var collider = holder.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            var slot = new Slot { Id = data?.Id, Data = data, Collider = collider, Holder = holder };
            if (session.Demo.VRMode)
            {
                var target = holder.AddComponent<XRSimpleInteractable>();
                slot.Interactable = target;
                target.RegisterCollider(collider);
                target.selectFilters.Add(slot);
                target.selectEntered.AddListener(args => grabs.Add((slot, args.interactorObject)));
                target.activated.AddListener(_ => Use(slot));
            }
            return slot;
        }

        static Bounds CopyVisual(PhysicalRummageItem item, Transform model)
        {
            float layFlat = item.Kind == ItemKind.Bottle || item.Kind == ItemKind.PlasticBottle ||
                item.Kind == ItemKind.Battery || item.Kind == ItemKind.Wallet ? 90f : 0f;
            var orientation = Quaternion.Euler(0, 0, layFlat);
            var sourceToCase = Matrix4x4.Rotate(orientation) * item.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            bool found = false;
            foreach (var filter in item.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh || !filter.TryGetComponent(out MeshRenderer original)) continue;
                bool visible = original.enabled;
                for (var node = filter.transform; node && node != item.transform; node = node.parent)
                    visible &= node.gameObject.activeSelf;
                if (!visible) continue;

                var pose = sourceToCase * filter.transform.localToWorldMatrix;
                var display = SuitcaseVisual.Node(filter.name, model, pose.GetColumn(3));
                display.gameObject.layer = 2;
                display.localRotation = pose.rotation;
                display.localScale = pose.lossyScale;
                display.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = display.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = original.sharedMaterials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var block = new MaterialPropertyBlock();
                original.GetPropertyBlock(block);
                renderer.SetPropertyBlock(block);

                var b = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = pose.MultiplyPoint3x4(corner);
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            var size = bounds.size;
            var fit = Mathf.Min(1, .19f / Mathf.Max(.01f, size.x), .145f / Mathf.Max(.01f, size.z), .135f / Mathf.Max(.01f, size.y));
            model.localScale = Vector3.one * fit;
            model.localPosition = -bounds.center * fit + Vector3.up * (.016f + bounds.extents.y * fit);
            return new Bounds(Vector3.zero, size * fit);
        }

        public void AimDesktop(Ray ray, float obstructionDistance)
        {
            desktopAim = null;
            if (!IsOpen || angle < 70) return;
            float nearest = Mathf.Min(AimDistance, obstructionDistance);
            foreach (var slot in slots) Test(slot);

            void Test(Slot slot)
            {
                if (!slot.Collider.enabled || !slot.Collider.Raycast(ray, out var hit, nearest)) return;
                nearest = hit.distance;
                desktopAim = slot;
            }
        }

        public void ClearDesktopAim() => desktopAim = null;

        public bool TryTakeDesktop(out PhysicalRummageItem item)
        {
            item = null;
            var selected = desktopAim;
            if (!IsOpen || selected == null) return false;
            item = Take(selected);
            return true;
        }

        public bool TryUseDesktop() => IsOpen && desktopAim != null && Use(desktopAim);

        void FinishGrab(Slot slot, IXRSelectInteractor hand)
        {
            if (!slot.Interactable || !slot.Interactable.interactorsSelecting.Contains(hand)) return;
            var manager = slot.Interactable.interactionManager;
            manager.SelectExit(hand, slot.Interactable);
            var near = hand as NearFarInteractor;
            var item = Take(slot);
            if (!item || !near || near.hasSelection || !near.isSelectActive || !item.Grab) return;
            Physics.SyncTransforms();
            if (manager.IsSelectPossible(hand, item.Grab))
                manager.SelectEnter(hand, item.Grab);
        }

        PhysicalRummageItem Take(Slot slot)
        {
            if (!slot.Holder || !slot.Holder.activeSelf) return null;
            var position = slot.Holder.transform.position + Vector3.up * .09f;
            var rotation = visual.Root.rotation;
            var item = session.RestoreInventoryItem(slot.Id, position, rotation);
            if (item) slot.Holder.SetActive(false);
            return item;
        }

        bool Use(Slot slot)
        {
            if (!IsOpen || !slot.Holder || !slot.Holder.activeSelf) return false;
            if (!CanUse(slot.Data)) return false;
            if (session.Use(slot.Id)) slot.Holder.SetActive(false);
            return true;
        }

        static bool CanUse(ItemInstance item) => item != null &&
            (item.IsTrashFood || item.Kind == ItemKind.Food || item.Kind == ItemKind.Medkit || item.Kind == ItemKind.Battery);

        void ShowFocus(Slot focus)
        {
            if (focus != highlighted)
            {
                if (highlighted != null && highlighted.Strap) TactileGeometry.Tint(highlighted.Strap, StrapColor, tint);
                highlighted = focus;
                if (focus?.Strap) TactileGeometry.Tint(focus.Strap, FocusColor, tint);
            }
            if (focus == null || !focus.Holder.activeSelf)
            {
                tooltip.gameObject.SetActive(false);
                return;
            }
            var item = focus.Data;
            string text = item.Name + "\n" + (item.Price > 0 && item.Category != ItemCategory.Special ? $"В киоске: {item.Price} руб." : "Киоск не принимает");
            if (CanUse(item))
            {
                string action = item.IsDrink ? "выпить" : item.IsTrashFood || item.Kind == ItemKind.Food ? "съесть" : "использовать";
                text += (session.Demo.VRMode ? "\nКурок — " : "\nE — ") + action;
            }
            if (tooltip.text != text) tooltip.text = text;
            tooltip.transform.position = focus.Collider.bounds.center + Vector3.up * .18f;
            tooltip.transform.rotation = Quaternion.LookRotation(tooltip.transform.position - session.View.transform.position);
            tooltip.gameObject.SetActive(true);
        }

        void RemoveSlot(Slot slot)
        {
            if (desktopAim == slot) desktopAim = null;
            if (highlighted == slot) highlighted = null;
            slot.Holder.SetActive(false);
            Destroy(slot.Holder);
        }

        void ClearContents()
        {
            grabs.Clear();
            foreach (var slot in slots) RemoveSlot(slot);
            slots.Clear();
            tooltip.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (font) Destroy(font);
            if (visual != null && visual.Root)
                foreach (var filter in visual.Root.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh && filter.sharedMesh.name == "Batched tactile trim") Destroy(filter.sharedMesh);
        }
    }
}
