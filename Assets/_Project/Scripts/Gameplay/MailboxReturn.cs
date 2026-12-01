using UnityEngine;
namespace LyokhaVR
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class MailboxReturn : MonoBehaviour
    {
        public int Apartment;
        public GameObject Highlight;
        public Vector3 DepositPoint=>transform.position+Vector3.forward*.13f;
        AudioSource confirmation;
        AudioClip chime;
        void Start()
        {
            confirmation=gameObject.AddComponent<AudioSource>();confirmation.playOnAwake=false;confirmation.spatialBlend=.6f;
            confirmation.minDistance=1;confirmation.maxDistance=5;confirmation.volume=.25f;
            const int rate=22050;var samples=new float[rate/3];
            for(int i=0;i<samples.Length;i++){float t=(float)i/rate;samples[i]=Mathf.Sin(t*2*Mathf.PI*(t<.13f?660:880))*Mathf.Exp(-Mathf.Repeat(t,.13f)*15)*Mathf.Clamp01(t*100)*Mathf.Clamp01((1f/3-t)*30)*.4f;}
            chime=AudioClip.Create("Wallet return confirmation",samples.Length,1,rate,false);chime.SetData(samples,0);confirmation.clip=chime;
        }
        void Update()
        {
            bool show=false;
            foreach(var wallet in PhysicalWallet.Active)
            {
                if(wallet&&wallet.Held&&!wallet.Returning&&wallet.Data!=null&&wallet.Data.OwnerApartment==Apartment&&
                    !wallet.Session.MenuOpen&&!wallet.Session.Rules.State.IsFinished&&Vector3.Distance(wallet.transform.position,transform.position)<.75f){show=true;break;}
            }
            if(Highlight)Highlight.SetActive(show);
        }
        void OnTriggerStay(Collider other)
        {
            var wallet=other.GetComponentInParent<PhysicalWallet>();
            if(wallet&&wallet.Data!=null&&wallet.Data.OwnerApartment==Apartment)wallet.ReturnTo(this);
        }
        public void Confirm(){if(confirmation)confirmation.Play();}
        void OnDestroy(){if(chime)Destroy(chime);}
    }
}
