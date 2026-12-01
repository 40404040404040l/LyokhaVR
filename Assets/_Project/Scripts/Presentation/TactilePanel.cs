using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace LyokhaVR
{
    public enum TactilePanelStyle { Organizer, Recycling, MainMenu, Detention }

    /// <summary>A worn physical enclosure around the existing live game UI.</summary>
    public sealed class TactilePanel : MonoBehaviour
    {
        public TactilePanelStyle Style { get; private set; }
        public XRGrabInteractable HandleGrab { get; private set; }
        public BoxCollider HandleCollider { get; private set; }
        MeshRenderer shell, lamp;
        Transform legs, trim;
        AudioSource audio;
        AudioClip click;
        MaterialPropertyBlock block;
        bool built;

        public static TactilePanel Attach(GameObject panel,TactilePanelStyle style)
        {
            var canvas=panel.GetComponentInParent<Canvas>();
            if(!canvas||canvas.renderMode!=RenderMode.WorldSpace)return null;
            var skin=panel.AddComponent<TactilePanel>();skin.Build(style,canvas);return skin;
        }
        void Build(TactilePanelStyle style,Canvas canvas)
        {
            block=new MaterialPropertyBlock();
            var rect=(RectTransform)transform;float w=rect.rect.width,h=rect.rect.height;
            var backdrop=GetComponent<UnityEngine.UI.Image>();if(backdrop)backdrop.color=Color.clear;
            shell=TactileGeometry.Part("ThickHousing",transform,new Vector3(0,0,40),new Vector3(w+36,h+36,72),"CaseOlive");
            trim=new GameObject("BatchedPanelDetails").transform;trim.SetParent(transform,false);
            Part("RubberBorder",new Vector3(0,0,50),new Vector3(w+56,h+56,62),"Rubber");
            // Fabric centre and metal edges give the organizer visible depth even from the side.
            Part("InsetFabric",new Vector3(0,-h*.06f,4),new Vector3(w*.94f,h*.75f,5),"Fabric");
            var title=transform.Find("Title")??transform.Find("GameOverTitle");
            if(title){var t=(RectTransform)title;Part("PaperTitlePlate",new Vector3(0,t.localPosition.y,-1),new Vector3(w*.94f,t.rect.height+8,7),"Paper");}
            var stats=transform.Find("Stats")??transform.Find("Description");
            if(stats){var t=(RectTransform)stats;Part("StatsScreen",new Vector3(t.localPosition.x,t.localPosition.y,-1),new Vector3(t.rect.width+8,t.rect.height+6,7),"Screen");}
            var detail=transform.Find("SelectedItem");
            if(detail){var t=(RectTransform)detail;Part("DetailScreen",new Vector3(t.localPosition.x,t.localPosition.y,-1),new Vector3(t.rect.width+8,t.rect.height+6,7),"Screen");}
            // Replace generic top line with a protected light strip under the edge of the housing.
            Part("HeaderLightShield",new Vector3(0,h*.493f,-5),new Vector3(w*.85f,16,16),"Rubber");
            Part("WarmHeaderStrip",new Vector3(0,h*.493f,-15),new Vector3(w*.83f,4,2),"WarmGlow");
            for(int ix=-1;ix<=1;ix+=2)for(int iy=-1;iy<=1;iy+=2)
            {
                var p=new Vector3(ix*(w*.5f-5),iy*(h*.5f-5),-4);
                Part("CornerGuard",p+Vector3.forward*8,new Vector3(43,43,25),"Rubber");
                Part("Bolt",p,new Vector3(15,15,6),"Screw");
                Part("BoltSlot",p+Vector3.back*3.3f,new Vector3(9,2,1),"Rubber");
                Part("BoltSlotCross",p+Vector3.back*3.4f,new Vector3(2,9,1),"Rubber");
            }
            var random=new System.Random(343);
            for(int i=0;i<18;i++)
            {
                float x=(i%2==0?-1:1)*(w*.5f-25),y=((float)random.NextDouble()-.5f)*h*.80f;
                Part("EdgeWear",new Vector3(x,y,2),new Vector3(4+(float)random.NextDouble()*10,2,1),i%3==0?"Rust":"Paper");
            }
            // Handle is outside every UI hit rectangle, so gripping it cannot press a menu key.
            float hy=-h*.5f-190;
            Part("HandleLeft",new Vector3(-150,hy+70,12),new Vector3(22,240,34),"Rubber");
            Part("HandleRight",new Vector3(150,hy+70,12),new Vector3(22,240,34),"Rubber");
            Part("HandleGrip",new Vector3(0,hy-25,12),new Vector3(300,25,34),"Rubber");
            TactileGeometry.Combine(trim);
            legs=new GameObject("CounterMount").transform;legs.SetParent(transform,false);
            TactileGeometry.Part("MountLeft",legs,new Vector3(-w*.30f,-h*.5f-114,32),new Vector3(26,235,45),"TerminalMetal");
            TactileGeometry.Part("MountRight",legs,new Vector3(w*.30f,-h*.5f-114,32),new Vector3(26,235,45),"TerminalMetal");
            lamp=TactileGeometry.Part("StatusLamp",transform,new Vector3(w*.47f,h*.49f,-22),new Vector3(24,24,28),"Glow");

            foreach(var text in GetComponentsInChildren<TMP_Text>(true))
            {
                if(text.GetComponentInParent<UnityEngine.UI.Button>())continue;
                var p=text.rectTransform.localPosition;p.z=-7;text.rectTransform.localPosition=p;
                text.color=text.name=="Title"||text.name=="GameOverTitle"?new Color(.12f,.14f,.08f):new Color(.84f,.89f,.64f);
            }
            var oldAccent=transform.Find("Accent");if(oldAccent)oldAccent.gameObject.SetActive(false);
            foreach(var button in GetComponentsInChildren<UnityEngine.UI.Button>(true))button.gameObject.AddComponent<TactileButton>().Build(this);
            var body=canvas.GetComponent<Rigidbody>();if(!body)body=canvas.gameObject.AddComponent<Rigidbody>();
            body.useGravity=false;body.isKinematic=true;
            var handle=new GameObject("PanelGripHandle");handle.layer=6;handle.transform.SetParent(transform,false);handle.transform.localPosition=new Vector3(0,hy-8,12);
            HandleCollider=handle.AddComponent<BoxCollider>();HandleCollider.isTrigger=true;HandleCollider.size=new Vector3(340,80,70);
            HandleGrab=canvas.GetComponent<XRGrabInteractable>();
            if(!HandleGrab)HandleGrab=canvas.gameObject.AddComponent<XRGrabInteractable>();
            HandleGrab.enabled=false;
            HandleGrab.useDynamicAttach=true;HandleGrab.matchAttachPosition=true;HandleGrab.matchAttachRotation=true;HandleGrab.throwOnDetach=false;
            HandleGrab.movementType=XRBaseInteractable.MovementType.Kinematic;
            if(!HandleGrab.colliders.Contains(HandleCollider))HandleGrab.colliders.Add(HandleCollider);
            HandleGrab.enabled=true;
            var light=new GameObject("PanelTaskLight").AddComponent<Light>();light.transform.SetParent(transform,false);
            light.transform.localPosition=new Vector3(0,h*.30f,-170);light.type=LightType.Point;light.color=new Color(1,.85f,.58f);
            light.range=.70f;light.intensity=.045f;light.shadows=LightShadows.None;
            // Feedback stays audible even if the clicked button closes or hides this panel.
            if(canvas.worldCamera)
            {
                audio=canvas.worldCamera.gameObject.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=0;audio.volume=.28f;
                click=Resources.Load<AudioClip>("TactileUI/KeyClick");
            }
            built=true;SetStyle(style);
        }
        void Part(string name,Vector3 p,Vector3 size,string material)=>TactileGeometry.Part(name,trim,p,size,material);
        public void SetStyle(TactilePanelStyle style)
        {
            if(!built)return;Style=style;
            bool terminal=style==TactilePanelStyle.Recycling;
            shell.sharedMaterial=TactileGeometry.Material(terminal||style==TactilePanelStyle.Detention?"TerminalMetal":"CaseOlive");
            var centre=trim.Find("Trim_Fabric");if(centre)centre.GetComponent<MeshRenderer>().sharedMaterial=TactileGeometry.Material(terminal?"TerminalMetal":"Fabric");
            legs.gameObject.SetActive(terminal);HandleCollider.enabled=!terminal;
            // A mounted recycling terminal stays bolted down. Portable boards can be repositioned.
            HandleGrab.enabled=!terminal;
        }
        void LateUpdate()
        {
            if(!lamp)return;
            Color color=Style==TactilePanelStyle.Detention?new Color(.85f,.10f,.035f)*(.65f+.35f*Mathf.Sin(Time.unscaledTime*4)):
                Style==TactilePanelStyle.Recycling?new Color(1,.65f,.12f):new Color(.45f,.85f,.20f);
            TactileGeometry.Tint(lamp,color,block);
        }
        public void Feedback(PointerEventData e)
        {
            if(audio&&click)audio.PlayOneShot(click);
            if(e is TrackedDeviceEventData tracked&&tracked.interactor is Component hand)
                hand.GetComponentInParent<HapticImpulsePlayer>()?.SendHapticImpulse(.22f,.045f);
        }
        void OnDestroy()
        {
            if(audio)Destroy(audio);
            if(trim)foreach(var filter in trim.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh&&filter.sharedMesh.name=="Batched tactile trim")Destroy(filter.sharedMesh);
        }
    }
}
