using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LyokhaVR
{
    /// <summary>Physical keycap on the existing uGUI action. Poke, ray and mouse share one click.</summary>
    public sealed class TactileButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public Transform Cap { get; private set; }
        public float Depression => Cap ? Mathf.Clamp01((Cap.localPosition.z + 12) / 12) : 0;
        public bool Highlighted => hovered != null && hovered.Count > 0;
        UnityEngine.UI.Button button;
        UnityEngine.UI.Image hitImage;
        TMP_Text label;
        RectTransform pressRoot;
        MeshRenderer key, indicator;
        System.Action<PointerEventData> feedback;
        XRPokeFollowAffordance follow;
        MaterialPropertyBlock block;
        HashSet<int> hovered;
        bool rayDown, slot, built;
        float flashUntil;
        Transform preview;
        string previewId;
        public void Build(TactilePanel owner, System.Action<PointerEventData> onClickFeedback = null)
        {
            block = new MaterialPropertyBlock(); hovered = new HashSet<int>();
            feedback = owner ? owner.Feedback : onClickFeedback; button = GetComponent<UnityEngine.UI.Button>(); hitImage = GetComponent<UnityEngine.UI.Image>();
            slot = name.StartsWith("ItemSlot"); label = GetComponentInChildren<TMP_Text>(true);
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            var rect = (RectTransform)transform; var size = rect.rect.size;
            TactileGeometry.Part("KeySocket",transform,new Vector3(0,0,8),new Vector3(size.x+8,size.y+8,14),"Rubber");
            pressRoot = new GameObject("RayPress",typeof(RectTransform)).GetComponent<RectTransform>(); pressRoot.SetParent(transform,false);
            pressRoot.anchorMin=Vector2.zero;pressRoot.anchorMax=Vector2.one;pressRoot.offsetMin=pressRoot.offsetMax=Vector2.zero;
            var cap = new GameObject("MovingKeycap",typeof(RectTransform));cap.transform.SetParent(pressRoot,false);Cap=cap.transform;
            var capRect=(RectTransform)Cap;capRect.anchorMin=Vector2.zero;capRect.anchorMax=Vector2.one;capRect.offsetMin=capRect.offsetMax=Vector2.zero;
            Cap.localPosition = new Vector3(0,0,-12);
            key=TactileGeometry.Part("BeveledKey",Cap,new Vector3(0,0,5),new Vector3(size.x-6,size.y-6,14),"Key");
            indicator=TactileGeometry.Part("KeyIndicator",Cap,new Vector3(-size.x*.5f+9,0,-3),new Vector3(4,size.y*.55f,1),"Glow");
            label.transform.SetParent(Cap,false); label.rectTransform.localPosition = new Vector3(label.rectTransform.localPosition.x,label.rectTransform.localPosition.y,-3);
            var invisible=cap.AddComponent<UnityEngine.UI.Image>();invisible.color=Color.clear;invisible.raycastTarget=false;button.targetGraphic=invisible;
            // XRI uses the Canvas plane as the pressed stop; key starts 12 reference pixels in front.
            follow=gameObject.AddComponent<XRPokeFollowAffordance>();follow.pokeFollowTransform=Cap;
            follow.clampToMaxDistance=true;follow.maxDistance=12;follow.applyIfChildIsTarget=true;follow.smoothingSpeed=20;
            if(slot)
            {
                label.rectTransform.anchorMax=new Vector2(.94f,.76f);
                var number=SpatialUI.Label("PocketNumber",Cap,label.font,(int.Parse(name.Substring(8))+1).ToString("00"),18,new Vector2(.83f,.68f),new Vector2(.96f,.94f));
                number.color=new Color(.55f,.57f,.42f);
                var p=number.rectTransform.localPosition;p.z=-3;number.rectTransform.localPosition=p;
            }
            built=true;
        }
        public void OnPointerEnter(PointerEventData e) { hovered?.Add(e.pointerId); }
        public void OnPointerExit(PointerEventData e) { hovered?.Remove(e.pointerId); rayDown=false; }
        public void OnPointerDown(PointerEventData e)
        { if(button.interactable && !(e is TrackedDeviceEventData data && data.interactor is XRPokeInteractor))rayDown=true; }
        public void OnPointerUp(PointerEventData e) { rayDown=false; }
        public void OnPointerClick(PointerEventData e)
        {
            if(!button.interactable)return;
            flashUntil=Time.unscaledTime+.12f;
            feedback?.Invoke(e);
        }
        void LateUpdate()
        {
            if(!built)return;
            bool enabled=button.IsInteractable();bool selected=slot&&hitImage.color.r==SpatialUI.Selection.r;
            bool lit=enabled&&(Highlighted||selected||Time.unscaledTime<flashUntil);
            var c=hitImage.color;if(c.a!=0){c.a=0;hitImage.color=c;}
            Color face=slot?new Color(.22f,.27f,.16f):name.StartsWith("Sell")?new Color(.76f,.50f,.12f):
                name=="QuitGame"||name=="MainMenu"?new Color(.43f,.20f,.12f):new Color(.74f,.71f,.53f);
            if(!enabled)face=slot?new Color(.105f,.13f,.085f):new Color(.26f,.28f,.22f);
            else if(lit)face=Color.Lerp(face,new Color(.62f,.77f,.36f),.35f);
            // Keep key legends readable at night without flattening the lit bevels.
            block.SetColor("_EmissionColor",face*(enabled?.40f:.08f));
            TactileGeometry.Tint(key,face,block);
            TactileGeometry.Tint(indicator,lit?new Color(.65f,1,.27f):enabled?new Color(.20f,.28f,.12f):new Color(.07f,.08f,.055f),block);
            label.color=slot?enabled?new Color(.90f,.88f,.71f):new Color(.43f,.46f,.34f):enabled?new Color(.10f,.13f,.075f):new Color(.50f,.52f,.42f);
            float target=rayDown?12:0;
            var p=pressRoot.localPosition;p.z=Mathf.Lerp(p.z,target,1-Mathf.Exp(-Time.unscaledDeltaTime*30));pressRoot.localPosition=p;
        }
        public void BindPreview(PhysicalRummageItem source,string id)
        {
            if(!built||previewId==id)return;previewId=id;
            if(preview){preview.gameObject.SetActive(false);Destroy(preview.gameObject);}
            label.rectTransform.anchorMin=new Vector2(source ? .32f : .06f,.08f);
            if(!source)return;
            var holder=new GameObject("FindMiniature").transform;holder.SetParent(Cap,false);preview=holder;
            holder.localPosition=new Vector3(-((RectTransform)transform).rect.width*.30f,0,-48);
            holder.localRotation=Quaternion.Euler(-12,25,-8);
            var content=new GameObject("Model").transform;content.SetParent(holder,false);
            bool first=true;Bounds bounds=default;
            foreach(var filter in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if(!filter.sharedMesh||!filter.GetComponent<MeshRenderer>())continue;
                bool active=true;for(var t=filter.transform;t&&t!=source.transform;t=t.parent)if(!t.gameObject.activeSelf)active=false;
                if(!active)continue;
                var matrix=source.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                var b=filter.sharedMesh.bounds;
                for(int i=0;i<8;i++)
                {
                    var v=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
                }
                var go=new GameObject(filter.name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=2;go.transform.SetParent(content,false);
                go.transform.localPosition=matrix.GetColumn(3);go.transform.localRotation=matrix.rotation;go.transform.localScale=matrix.lossyScale;
                go.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
                var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterials=filter.GetComponent<MeshRenderer>().sharedMaterials;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            }
            float scale=75/Mathf.Max(.001f,Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z)));
            content.localScale=Vector3.one*scale;content.localPosition=-bounds.center*scale;
        }
        void OnDisable()
        { hovered?.Clear();rayDown=false;if(pressRoot)pressRoot.localPosition=Vector3.zero;if(Cap)Cap.localPosition=new Vector3(0,0,-12); }
    }
}
