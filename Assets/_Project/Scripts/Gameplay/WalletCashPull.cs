using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
namespace LyokhaVR
{
    [RequireComponent(typeof(Rigidbody),typeof(BoxCollider),typeof(XRGrabInteractable))]
    public sealed class WalletCashPull : MonoBehaviour, IXRSelectFilter
    {
        public Vector3 PullDirection=Vector3.forward;
        public float PullDistance=.06f;
        public bool BeingPulled => desktopPull || (grab && grab.isSelected);
        public bool canProcess => isActiveAndEnabled;
        PhysicalWallet owner;
        XRGrabInteractable grab;
        IXRSelectInteractor hand;
        Vector3 rest,handStart;
        bool desktopPull;
        void Awake()
        {
            grab=GetComponent<XRGrabInteractable>();grab.movementType=XRBaseInteractable.MovementType.Kinematic;grab.trackPosition=false;grab.trackRotation=false;grab.throwOnDetach=false;grab.unparentTransformOnGrab=false;
            grab.selectMode=InteractableSelectMode.Single;grab.selectFilters.Add(this);
            grab.selectEntered.AddListener(OnGrab);grab.selectExited.AddListener(OnRelease);
            var body=GetComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            rest=transform.localPosition;
        }
        public void Initialize(PhysicalWallet wallet){owner=wallet;rest=transform.localPosition;Physics.IgnoreCollision(GetComponent<Collider>(),wallet.GetComponent<Collider>());Sync();}
        public bool Process(IXRSelectInteractor candidate,IXRSelectInteractable target)
        {
            if(!owner||!owner.Held||owner.Returning||owner.Data==null||owner.Data.WalletCashTaken||owner.Session.MenuOpen)return false;
            if(!owner.Item.Grab.interactorsSelecting.Any(h=>h!=candidate)||owner.Item.Grab.interactorsSelecting.Contains(candidate))return false;
            return Vector3.Distance(candidate.GetAttachTransform(grab).position,GetComponent<Collider>().bounds.ClosestPoint(candidate.GetAttachTransform(grab).position))<.13f;
        }
        void OnGrab(SelectEnterEventArgs args)
        {hand=args.interactorObject;handStart=owner.transform.InverseTransformPoint(hand.GetAttachTransform(grab).position);}
        void OnRelease(SelectExitEventArgs args){hand=null;transform.localPosition=rest;}
        void LateUpdate()
        {
            if(!owner||owner.Data==null)return;
            Sync();if(!gameObject.activeSelf||desktopPull)return;
            if(hand!=null)
            {
                if(!owner.Held||owner.Returning||owner.Session.MenuOpen){Release();return;}
                var local=owner.transform.InverseTransformPoint(hand.GetAttachTransform(grab).position);
                float distance=Mathf.Max(0,Vector3.Dot(local-handStart,PullDirection.normalized));
                transform.localPosition=rest+PullDirection.normalized*Mathf.Min(distance,PullDistance);
                if(distance>=PullDistance&&owner.CreditCash()){Release();gameObject.SetActive(false);}
            }
        }
        void Sync(){if(owner.Data!=null&&owner.Data.WalletCashTaken&&gameObject.activeSelf){Release();gameObject.SetActive(false);}}
        public bool PullOnDesktop()
        {
            if(desktopPull||!owner||!owner.Held||owner.Data==null||owner.Data.WalletCashTaken)return false;
            StartCoroutine(DesktopPull());return true;
        }
        IEnumerator DesktopPull()
        {
            desktopPull=true;
            for(float t=0;t<1;t+=Time.deltaTime/.25f)
            {
                if(!owner.Held||owner.Session.MenuOpen){desktopPull=false;transform.localPosition=rest;yield break;}
                transform.localPosition=rest+PullDirection.normalized*PullDistance*Mathf.SmoothStep(0,1,t);yield return null;
            }
            bool paid=owner.CreditCash();desktopPull=false;
            if(paid)gameObject.SetActive(false);else transform.localPosition=rest;
        }
        public void Release()
        {
            if(grab)foreach(var selector in grab.interactorsSelecting.ToArray())grab.interactionManager.SelectExit(selector,grab);
            hand=null;transform.localPosition=rest;
        }
        void OnDisable(){hand=null;desktopPull=false;transform.localPosition=rest;}
        void OnDestroy(){if(grab){grab.selectEntered.RemoveListener(OnGrab);grab.selectExited.RemoveListener(OnRelease);}}
    }
}
