using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace LyokhaVR
{
    /// <summary>Inventory, trading and session lifecycle composed around physical rummaging.</summary>
    public sealed class CourtyardSession : MonoBehaviour
    {
        public PhysicalRummageDemo Demo;
        public PhysicalRummageItem[] FindObjects;
        public Transform PlayerRoot, SalePoint;
        public Transform TradePanelAnchor;
        public TicketStand TicketStand;
        public Transform ShopPoint;
        public BoxCollider SaleVolume, ShopVolume;
        public Camera View;
        public float SaleRadius = 2.6f;
        public int LayoutSeed;
        public InventoryTradeMenu Menu { get; private set; }
        public SuitcaseInventory Suitcase { get; private set; }
        public CourtyardAudio Audio { get; private set; }
        public CourtyardVoices Voices { get; private set; }
        public Light Flashlight { get; private set; }
        public bool MenuOpen => Menu && Menu.IsOpen;
        public bool CanTrade => SaleVolume ? SaleVolume.bounds.Contains(PlayerRoot.position + Vector3.up * .5f) :
            SalePoint && Vector3.Distance(PlayerRoot.position, SalePoint.position) <= SaleRadius;
        public bool CanShop => ShopVolume ? ShopVolume.bounds.Contains(PlayerRoot.position + Vector3.up * .5f) :
            ShopPoint && Vector3.Distance(PlayerRoot.position, ShopPoint.position) <= SaleRadius;
        public string PoliceMessage { get; set; } = "При предупреждении полиции прячься в отмеченной зоне.";
        public GameRules Rules => Demo.Rules;
        InputAction menuAction, lampAction;
        NearFarInteractor[] hands;
        bool[] farCasting;
        LocomotionProvider[] providers;
        bool[] providerStates;
        TMPro.TextMeshPro[] worldLabels;
        bool[] labelStates;
        bool healthEndingShown;
        PlayerHealthFeedback healthFeedback;
        double runStarted;
        Vector3 spawn;
        Quaternion spawnRotation;

        public void PrepareFinds()
        {
#if UNITY_EDITOR
            bool testWallet = Demo.Config && Demo.Config.SpawnTestWalletInEditor;
#else
            bool testWallet = false;
#endif
            if (!testWallet)
            {
                foreach (var item in FindObjects.Where(i => i && i.FixedKind && i.Kind == ItemKind.Wallet))
                    Destroy(item.gameObject);
                FindObjects = FindObjects.Where(i => i && !(i.FixedKind && i.Kind == ItemKind.Wallet)).ToArray();
            }
            var seed = LayoutSeed == 0 ? UnityEngine.Random.Range(1, int.MaxValue) : LayoutSeed;
            LayoutSeed = seed;
            var random = new System.Random(seed);
            var tradable = FindObjects.Where(x => !x.FixedKind && x.Kind != ItemKind.Medkit && x.Kind != ItemKind.Battery).ToArray();
            foreach (var item in tradable) item.Kind = ContainerLoot.RollKind(random);
            foreach (var item in FindObjects) PrepareFind(item);
        }

        static void PrepareColor(PhysicalRummageItem item)
        {
            if (item.PreserveAppearance) return;
            var color = item.Kind == ItemKind.Medkit ? new Color(.8f,.18f,.17f) : item.Kind == ItemKind.Battery ? new Color(.2f,.55f,.8f) :
                item.Kind == ItemKind.Bottle ? new Color(.2f,.6f,.35f) : item.Kind == ItemKind.Can ? new Color(.65f,.72f,.75f) : new Color(.85f,.61f,.2f);
            var properties = new MaterialPropertyBlock(); properties.SetColor("_BaseColor", color);
            foreach (var renderer in item.GetComponentsInChildren<Renderer>()) renderer.SetPropertyBlock(properties);
        }
        void PrepareFind(PhysicalRummageItem item)
        {
            item.Demo = Demo; item.Valuable = true; PrepareColor(item);
            item.name = "Find_" + item.Kind;
        }
        public void RegisterFind(PhysicalRummageItem item)
        {
            TrackFind(item, Rules.SpawnGroundItem(item.Kind).Items[0].Id);
        }
        public void TrackPurchasedItem(PhysicalRummageItem item, string id) => TrackFind(item, id);
        void TrackFind(PhysicalRummageItem item, string id)
        {
            PrepareFind(item); item.ItemId = id;
            // Keep stored objects so dropping an earlier batch restores that exact physical object.
            FindObjects = FindObjects.Concat(new[] { item }).ToArray();
        }
        public void InitializeContainers()
        {
            var random = new System.Random(LayoutSeed);
            foreach (var container in FindObjectsByType<RandomContainerLoot>().OrderBy(c => c.transform.position.z))
                container.Initialize(this, random.Next());
        }

        void Start()
        {
            runStarted = Time.unscaledTimeAsDouble;
            spawn = PlayerRoot.position; spawnRotation = PlayerRoot.rotation;
            Menu = gameObject.AddComponent<InventoryTradeMenu>(); Menu.Initialize(this);
            Suitcase = gameObject.AddComponent<SuitcaseInventory>();
            Suitcase.Initialize(this);
            Audio = gameObject.AddComponent<CourtyardAudio>();
            Voices = GetComponent<CourtyardVoices>();
            if (Voices) Voices.Initialize(this);
            PlayerRoot.gameObject.AddComponent<PlayerFootsteps>().Initialize(
                () => !MenuOpen && !Rules.State.IsFinished && !GameSceneFlow.IsTransitioning);
            healthFeedback = View.gameObject.AddComponent<PlayerHealthFeedback>();
            healthFeedback.Initialize(this);
            var lamp = new GameObject("SearchFlashlight"); lamp.transform.SetParent(View.transform, false);
            lamp.transform.localPosition = new Vector3(.025f,-.015f,.04f);
            Flashlight = lamp.AddComponent<Light>(); Flashlight.type = LightType.Spot;
            Flashlight.range = 18; Flashlight.spotAngle = 58; Flashlight.innerSpotAngle = 32;
            Flashlight.intensity = 5; Flashlight.renderMode = LightRenderMode.ForcePixel; Flashlight.shadows = LightShadows.None; Flashlight.enabled = false;
            hands = PlayerRoot.GetComponentsInChildren<NearFarInteractor>(true);
            farCasting = hands.Select(h=>h.enableFarCasting).ToArray();
            providers = PlayerRoot.GetComponentsInChildren<LocomotionProvider>(true);
            providerStates = providers.Select(p=>p.enabled).ToArray();
            worldLabels = FindObjectsByType<TMPro.TextMeshPro>();
            labelStates = worldLabels.Select(t=>t.enabled).ToArray();
            menuAction = new InputAction("Inventory",InputActionType.Button,"<XRController>{LeftHand}/primaryButton");
            lampAction = new InputAction("Flashlight",InputActionType.Button,"<XRController>{RightHand}/primaryButton");
            menuAction.performed += OnMenu; lampAction.performed += OnLamp;
            menuAction.Enable(); lampAction.Enable();
            Demo.SetMessage("Ночь. " + (Demo.VRMode ? "A" : "F") + " — фонарик. Сдавай находки под аркой. Билет домой продаётся на стойке во дворе.");
        }
        void OnMenu(InputAction.CallbackContext context) => ToggleMenu();
        void OnLamp(InputAction.CallbackContext context) => ToggleFlashlight();
        public void ToggleMenu()
        {
            if (!Menu || Rules.State.IsFinished) return;
            Suitcase.Toggle();
        }
        public void SetMenu(bool open)
        {
            if (Rules.State.IsFinished && !open) return;
            if (Suitcase) Suitcase.SetOpen(false);
            if (!Menu || MenuOpen == open) return;
            var motor = PlayerRoot.GetComponent<DesktopMotor>();
            if (motor) motor.ReleaseCarry();
            Menu.Show(open);
            // Authored world signs use an overlay SDF material. Hide those labels
            // while a panel is open so they cannot draw through its background.
            for(int i=0;i<worldLabels.Length;i++)if(worldLabels[i])worldLabels[i].enabled=!open&&labelStates[i];
            if (!Demo.VRMode) { Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = open; }
            for (int i=0;i<hands.Length;i++) hands[i].enableFarCasting = open || farCasting[i];
            for (int i=0;i<providers.Length;i++) providers[i].enabled = !open && providerStates[i];
        }
        public void ToggleFlashlight()
        {
            var result = Rules.SetFlashlight(!Rules.State.FlashlightOn); Demo.SetMessage(result.Message);
        }
        public void OpenShop()
        {
            if (Rules.State.IsFinished) return;
            if (!CanShop) { Demo.SetMessage("Для покупки подойди к освещённому магазину."); return; }
            Demo.SetMessage("Возьми товар с полки: GRIP / ЛКМ. TRIGGER / E — купить в инвентарь.");
        }
        public bool BuyFood() { Demo.SetMessage("Возьми еду с полки, затем TRIGGER / E — купить в карман."); return false; }
        public bool BuyBattery() { Demo.SetMessage("Возьми батарейку с полки, затем TRIGGER / E — купить в карман."); return false; }
        public void GoToMainMenu() => GameSceneFlow.Travel(GameSceneFlow.MainMenu(Demo.VRMode), Demo.VRMode);
        public bool Sell(string id)
        {
            if (!CanTrade) { Demo.SetMessage("Продажа доступна только возле стойки приёма."); return false; }
            var result = Rules.SellItem(id); Demo.SetMessage(result.Message); return result.Success;
        }
        public bool Use(string id)
        {
            var result = Rules.Use(id);
            Demo.SetMessage(result.Message);
            if (result.Success && result.Items.Count > 0)
            {
                var item = result.Items[0];
                if (item.Kind == ItemKind.Food) Audio.PlayConsumption(item.IsDrink);
                if (item.IsIntoxicating) healthFeedback.Intoxicate();
            }
            return result.Success;
        }
        internal bool BuyTicket(TicketStand stand)
        {
            if (!TicketStand || stand != TicketStand || !stand.CanUse || GameSceneFlow.IsTransitioning) return false;
            var result = Rules.BuyTicket();
            Demo.SetMessage(result.Message);
            if (!result.Success) return false;

            Suitcase.SetOpen(false);
            int seconds = (int)(Time.unscaledTimeAsDouble - runStarted);
            GameSceneFlow.GoHome(Demo.VRMode, new VictorySummary(seconds, Rules.State, -result.CashDelta));
            return true;
        }
        public bool Drop(string id)
        {
            var direction = Vector3.ProjectOnPlane(View.transform.forward,Vector3.up).normalized;
            var position = View.transform.position + direction * .55f;
            if (Physics.SphereCast(View.transform.position,.13f,direction,out var hit,.55f,1,QueryTriggerInteraction.Ignore)) position=hit.point-direction*.15f;
            return RestoreInventoryItem(id, position) != null;
        }

        public PhysicalRummageItem RestoreInventoryItem(string id, Vector3 position, Quaternion? rotation = null)
        {
            var physical = FindObjects.FirstOrDefault(item => item && item.ItemId == id);
            if (!physical || !Rules.Drop(id).Success) return null;
            if (rotation.HasValue) physical.transform.rotation = rotation.Value;
            physical.RestoreToWorld(position);
            return physical;
        }

        public void EndPoliceSearch(string message)
        {
            if (Rules.State.IsFinished) return;
            SetMenu(false);
            Rules.CaughtByPolice();
            PoliceMessage = message;
            Demo.SetMessage(message);
            var motor = PlayerRoot.GetComponent<DesktopMotor>();
            if (motor) motor.ReleaseCarry();
            // Release real XR grips while retaining the controller UI ray for Restart.
            foreach (var item in FindObjectsByType<PhysicalRummageItem>()) Release(item);
            for (int i = 0; i < providers.Length; i++) providers[i].enabled = false;
            GameSceneFlow.Arrest(Demo.VRMode, message);
        }
        static void Release(PhysicalRummageItem item)
        {
            if (!item || !item.Grab) return;
            foreach (var hand in item.Grab.interactorsSelecting.ToArray())
                item.Grab.interactionManager.SelectExit(hand, item.Grab);
        }
        public void RestartGame()
        {
            if (!Rules.State.IsFinished || GameSceneFlow.IsTransitioning) return;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        public void Arrest()
        {
            var result = Rules.Arrest(true); Demo.SetMessage(result.Message);
            SetMenu(false);
            var motor = PlayerRoot.GetComponent<DesktopMotor>();
            if (motor) motor.Teleport(spawn,spawnRotation);
            else
            {
                var character = PlayerRoot.GetComponent<CharacterController>();
                if(character)character.enabled=false;
                PlayerRoot.SetPositionAndRotation(spawn,spawnRotation);
                if(character)character.enabled=true;
            }
            PoliceMessage = "Штраф получен. Ты снова у начала двора; можно продолжать.";
        }
        void Update()
        {
            if (Rules == null) return;
            var hunger = Rules.TickSurvival(Time.deltaTime);
            if (hunger.HealthDelta < 0) Demo.SetMessage(hunger.Message);
            if (!healthEndingShown && Rules.State.Ending == Ending.Health)
            {
                healthEndingShown = true;
                PoliceMessage = "Сил больше нет. Чтобы выжить, покупай еду в магазине.";
                SetMenu(true);
                foreach (var item in FindObjectsByType<PhysicalRummageItem>()) Release(item);
            }
            Rules.TickFlashlight(Time.deltaTime);
            if (Flashlight) Flashlight.enabled = Rules.State.FlashlightOn;
        }
        void OnDestroy()
        {
            menuAction?.Dispose(); lampAction?.Dispose();
            for(int i=0;providers!=null&&i<providers.Length;i++)if(providers[i])providers[i].enabled=providerStates[i];
        }
    }
}
