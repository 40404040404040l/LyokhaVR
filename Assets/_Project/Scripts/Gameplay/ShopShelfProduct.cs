using TMPro;
using UnityEngine;
namespace LyokhaVR
{
    /// <summary>Grip is inspection only. Trigger/E buys the held item into inventory.</summary>
    [RequireComponent(typeof(PhysicalRummageItem))]
    public sealed class ShopShelfProduct : MonoBehaviour
    {
        public CourtyardSession Session;
        public bool Battery;
        public bool Drink;
        public bool Intoxicating;
        public string ProductName;
        public int Price = 40, Healing = 3;
        public Material InformationBackground;
        public bool Sold { get; private set; }
        public bool Held => item && ((item.Grab && item.Grab.isSelected) || (desktop && desktop.CarriedBody == item.Body));
        public TMP_Text InspectionLabel { get; private set; }
        PhysicalRummageItem item;
        DesktopMotor desktop;
        Vector3 shelfPosition;
        Quaternion shelfRotation;
        float returnAt;
        Transform informationPlate;
        bool wasHeld;
        void Start()
        {
            if (!Session) Session = FindAnyObjectByType<CourtyardSession>();
            Price = Battery ? Session.Demo.Config.ShopBatteryPrice : Session.Demo.Config.FoodPrice;
            Healing = Session.Demo.Config.FoodHealing;
            item = GetComponent<PhysicalRummageItem>(); item.Demo = Session.Demo;
            desktop = Session.PlayerRoot.GetComponent<DesktopMotor>();
            shelfPosition = transform.position; shelfRotation = transform.rotation;
            item.Body.isKinematic = true;
            var label = new GameObject("HeldProductDetails");
            InspectionLabel = label.AddComponent<TextMeshPro>();
            InspectionLabel.font = Session.Demo.StatusText.font;
            InspectionLabel.fontSize = .29f; InspectionLabel.color = Color.white;
            InspectionLabel.alignment = TextAlignmentOptions.Center;
            InspectionLabel.rectTransform.sizeDelta = new Vector2(.58f,.26f);
            InspectionLabel.raycastTarget = false;
            InspectionLabel.outlineWidth = .18f; InspectionLabel.outlineColor = Color.black;
            if (InformationBackground)
            {
                var plate = GameObject.CreatePrimitive(PrimitiveType.Quad); plate.name = "ProductInfoBackground";
                Destroy(plate.GetComponent<Collider>()); plate.layer = 2;
                informationPlate = plate.transform;
                plate.transform.SetParent(InspectionLabel.transform, false);
                plate.transform.localPosition = Vector3.forward * .008f;
                plate.transform.localScale = new Vector3(.65f,.29f,1);
                plate.GetComponent<Renderer>().sharedMaterial = InformationBackground;
            }
            InspectionLabel.gameObject.SetActive(false);
        }
        public bool PurchaseToInventory()
        {
            if (Sold) return Session.Demo.TryStore(item);
            if (!Held || !Session || Session.MenuOpen || Session.Rules.State.IsFinished) return false;
            if (!Session.CanShop) { Session.Demo.SetMessage("Купить товар можно только внутри магазина."); return false; }
            var result = Session.Rules.BuyInventoryProduct(Battery ? ItemKind.Battery : ItemKind.Food, ProductName, Price, Healing, drink: Drink, intoxicating: Intoxicating);
            Session.Demo.SetMessage(result.Message);
            if (!result.Success) return false;
            Sold = true; item.Kind = Battery ? ItemKind.Battery : ItemKind.Food;
            Session.TrackPurchasedItem(item, result.Items[0].Id);
            if (desktop && desktop.CarriedBody == item.Body) desktop.ReleaseCarry();
            item.MarkStored(); InspectionLabel.gameObject.SetActive(false);
            return true;
        }
        void LateUpdate()
        {
            bool held = Held;
            if (!Sold)
            {
                if (held) { item.Body.isKinematic = false; returnAt = 0; }
                else if (wasHeld) returnAt = Time.time + .35f;
                if (returnAt > 0 && Time.time >= returnAt)
                {
                    if (!item.Body.isKinematic) item.Body.linearVelocity = item.Body.angularVelocity = Vector3.zero;
                    item.Body.isKinematic = true;
                    item.Body.position = shelfPosition; item.Body.rotation = shelfRotation;
                    returnAt = 0;
                }
            }
            wasHeld = held;
            bool show = held && !Sold && !Session.MenuOpen;
            if (InspectionLabel)
            {
                InspectionLabel.gameObject.SetActive(show);
                if (show)
                {
                    var bounds = GetComponent<Collider>().bounds;
                    var labelUp = Session.Demo.VRMode ? Vector3.up : Session.View.transform.up;
                    InspectionLabel.transform.position = bounds.center + labelUp * (bounds.extents.y + .15f);
                    InspectionLabel.transform.rotation = Quaternion.LookRotation(InspectionLabel.transform.position - Session.View.transform.position);
                    InspectionLabel.text = ProductName + "\n" + Price + " руб.  ·  " + (Battery ? "+ заряд" : "+" + Healing + " HP") +
                        (Session.Demo.VRMode ? "\nTRIGGER — купить в карман" : "\nE — купить в карман");
                    if (informationPlate)
                    {
                        InspectionLabel.ForceMeshUpdate();
                        informationPlate.localScale = new Vector3(Mathf.Min(.64f, InspectionLabel.preferredWidth + .05f), InspectionLabel.preferredHeight + .04f, 1);
                    }
                }
            }
        }
        public void PrepareDesktopGrab() { item.Body.isKinematic = false; }
        void OnDisable() { if (InspectionLabel) InspectionLabel.gameObject.SetActive(false); }
        void OnDestroy() { if (InspectionLabel) Destroy(InspectionLabel.gameObject); }
    }
}
