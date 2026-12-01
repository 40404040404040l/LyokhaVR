using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
namespace LyokhaVR
{
    [RequireComponent(typeof(PhysicalRummageItem))]
    public sealed class PhysicalWallet : MonoBehaviour
    {
        public static readonly HashSet<PhysicalWallet> Active = new HashSet<PhysicalWallet>();
        public WalletCashPull Cash;
        public Material InformationBackground;
        public PhysicalRummageItem Item { get; private set; }
        public CourtyardSession Session => Item && Item.Demo ? Item.Demo.Session : null;
        public ItemInstance Data
        {
            get
            {
                if(data==null&&Session&&Item.ItemId!=null)
                {
                    Session.Rules.State.GroundItems.TryGetValue(Item.ItemId,out data);
                    if(data==null)data=Session.Rules.State.Inventory.FirstOrDefault(i=>i.Id==Item.ItemId);
                }
                return data;
            }
        }
        public bool Held => Item && ((Item.Grab && Item.Grab.isSelected) || (desktop && desktop.CarriedBody==Item.Body));
        public bool CashBeingPulled => Cash && Cash.BeingPulled;
        public bool Returning { get; private set; }
        ItemInstance data;
        DesktopMotor desktop;
        TMP_Text label;
        Transform plate;
        void Awake(){Item=GetComponent<PhysicalRummageItem>();}
        void OnEnable(){Active.Add(this);}
        void Start()
        {
            if(!Session)return;
            desktop=Session.PlayerRoot.GetComponent<DesktopMotor>();
            Item.Grab.colliders.Clear();Item.Grab.colliders.Add(GetComponent<Collider>());
            Item.Grab.selectMode=UnityEngine.XR.Interaction.Toolkit.Interactables.InteractableSelectMode.Single;
            var go=new GameObject("HeldWalletDetails");label=go.AddComponent<TextMeshPro>();
            label.font=Session.Demo.StatusText.font;label.fontSize=.27f;label.color=Color.white;
            label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(.66f,.27f);
            label.raycastTarget=false;label.outlineWidth=.16f;label.outlineColor=Color.black;
            if(InformationBackground)
            {
                var p=GameObject.CreatePrimitive(PrimitiveType.Quad);p.name="WalletInfoBackground";Destroy(p.GetComponent<Collider>());p.layer=2;
                plate=p.transform;plate.SetParent(go.transform,false);plate.localPosition=Vector3.forward*.008f;
                p.GetComponent<Renderer>().sharedMaterial=InformationBackground;
            }
            go.SetActive(false);
            if(!Session.Demo.VRMode)go.transform.localScale=Vector3.one*.65f;
            if(Cash)Cash.Initialize(this);
        }
        void LateUpdate()
        {
            if(!label||!Session)return;
            bool show=Held&&!Returning&&!Session.MenuOpen&&Data!=null&&!Session.Rules.State.IsFinished;
            label.gameObject.SetActive(show);
            if(!show)return;
            var labelUp=Session.Demo.VRMode?Vector3.up:Session.View.transform.up;
            label.transform.position=GetComponent<Collider>().bounds.center+labelUp*(Session.Demo.VRMode?.19f:.13f);
            label.transform.rotation=Quaternion.LookRotation(label.transform.position-Session.View.transform.position);
            label.text="Кошелёк · квартира "+Data.OwnerApartment+"\n"+(Data.WalletCashTaken?"Пустой":"Внутри купюры")+
                (Session.Demo.VRMode?"\nВторая рука: GRIP на купюрах · TRIGGER — в карман":"\nE — вытянуть деньги · R — в карман");
            if(plate){label.ForceMeshUpdate();plate.localScale=new Vector3(Mathf.Min(.74f,label.preferredWidth+.05f),label.preferredHeight+.04f,1);}
        }
        public bool PullCashOnDesktop()
        {
            if(!Cash||!Held||!Session||Session.Demo.VRMode||Returning)return false;
            if(Data==null||Data.WalletCashTaken){Session.Demo.SetMessage("Кошелёк пуст. R — в карман.");return false;}
            return Cash.PullOnDesktop();
        }
        public bool CreditCash()
        {
            if(!Held||Returning||!Session||Session.MenuOpen||Data==null)return false;
            var result=Session.Rules.TakeWalletCash(Item.ItemId);Session.Demo.SetMessage(result.Message);return result.Success;
        }
        public bool ReturnTo(MailboxReturn mailbox)
        {
            if(Returning||!Held||CashBeingPulled||!Session||Session.MenuOpen||Data==null)return false;
            var result=Session.Rules.ReturnWallet(Item.ItemId,mailbox.Apartment);
            if(!result.Success)return false;
            Returning=true;Session.Demo.SetMessage(result.Message);mailbox.Confirm();StartCoroutine(Deposit(mailbox.DepositPoint));return true;
        }
        IEnumerator Deposit(Vector3 target)
        {
            if(Cash)Cash.Release();
            foreach(var hand in Item.Grab.interactorsSelecting.ToArray())Item.Grab.interactionManager.SelectExit(hand,Item.Grab);
            Item.Grab.enabled=false;
            if(desktop&&desktop.CarriedBody==Item.Body)desktop.ReleaseCarry();
            Item.Body.isKinematic=true;Item.Body.useGravity=false;
            foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
            var position=transform.position;var scale=transform.localScale;
            for(float t=0;t<1;t+=Time.deltaTime/.3f)
            {transform.position=Vector3.Lerp(position,target,Mathf.SmoothStep(0,1,t));transform.localScale=Vector3.Lerp(scale,scale*.1f,t);yield return null;}
            Session.FindObjects=Session.FindObjects.Where(i=>i!=Item).ToArray();Destroy(gameObject);
        }
        void OnDisable(){Active.Remove(this);if(label)label.gameObject.SetActive(false);}
        void OnDestroy(){Active.Remove(this);if(label)Destroy(label.gameObject);}
    }
}
