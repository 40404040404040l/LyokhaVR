using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace LyokhaVR
{
    /// <summary>Spawns real rigidbodies and refills only after all useful objects leave the volume.</summary>
    public sealed class RandomContainerLoot : MonoBehaviour
    {
        [Serializable]
        public struct JunkPlacement
        {
            public PhysicalRummageItem Prefab;
            public Vector3 Position;
            public Quaternion Rotation;
        }
        public PhysicalRummageItem FindPrefab;
        public PhysicalRummageItem[] FindVariants;
        public Vector3 InteriorCenter = new Vector3(0, .8f, 0);
        public Vector3 InteriorSize = new Vector3(1.4f, .9f, .88f);
        public Vector3[] UsefulPositions;
        public JunkPlacement[] Junk;
        public PhysicalRummageItem[] DenseJunkVariants;
        public PhysicalRummageItem[] TrashFoodVariants;
        public float FillFloor, FillRim;
        public int SpawnedJunkCount { get; private set; }
        public float RefillSeconds = 60;
        public CourtyardSession Session { get; private set; }
        public ContainerRefillClock Clock { get; private set; }
        public int Generation { get; private set; }
        public ItemKind[] LastBatch { get; private set; }
        public int UsefulCount => Session.FindObjects.Count(ContainsUseful);
        System.Random random;
        NearFarInteractor[] hands;
        DesktopMotor desktop;
        static readonly Vector3[] Slots = {
            new Vector3(-.28f,.445f,-.18f), new Vector3(.28f,.445f,-.18f),
            new Vector3(-.28f,.445f,.18f), new Vector3(.28f,.445f,.18f)
        };

        public void Initialize(CourtyardSession session, int seed)
        {
            Session = session; random = new System.Random(seed);
            Clock = new ContainerRefillClock(RefillSeconds);
            hands = session.PlayerRoot.GetComponentsInChildren<NearFarInteractor>(true);
            desktop = session.PlayerRoot.GetComponent<DesktopMotor>();
            Fill();
        }

        public bool Contains(Vector3 position)
        {
            var p = transform.InverseTransformPoint(position);
            p -= InteriorCenter;
            var half = InteriorSize * .5f;
            return Mathf.Abs(p.x) < half.x && Mathf.Abs(p.z) < half.z && Mathf.Abs(p.y) < half.y;
        }
        bool ContainsUseful(PhysicalRummageItem item) => item && item.IsContainerReward && !item.Stored &&
            item.gameObject.activeInHierarchy && Contains(item.Body.worldCenterOfMass);

        void Update()
        {
            if (Session == null || Session.Rules.State.IsFinished) return;
            if (Clock.Tick(Time.deltaTime, UsefulCount > 0) && !OccupiedForRefill()) Fill();
        }

        bool OccupiedForRefill()
        {
            // Never materialize a new stack through a hand or an object being held in the bin.
            if (Contains(Session.View.transform.position) || Contains(Session.PlayerRoot.position + Vector3.up * .6f)) return true;
            if (hands.Any(h => h && Contains(h.transform.position))) return true;
            if (desktop && desktop.CarriedBody && Contains(desktop.CarriedBody.worldCenterOfMass)) return true;
            return FindObjectsByType<PhysicalRummageItem>().Any(i => Contains(i.Body.worldCenterOfMass) && i.Grab && i.Grab.isSelected);
        }

        void FillDenseHeap()
        {
            const float cell = .035f;
            int nx = Mathf.Max(2, Mathf.FloorToInt(InteriorSize.x / cell));
            int nz = Mathf.Max(2, Mathf.FloorToInt(InteriorSize.z / cell));
            var heights = new float[nx,nz];
            for (int x=0;x<nx;x++) for (int z=0;z<nz;z++) heights[x,z] = FillFloor;
            var junk = DenseJunkVariants.Where(p=>p && p.RubbishGroup!="SmallDebris").ToArray();
            var bags = junk.Where(p=>p.RubbishGroup=="Bag").ToArray();
            var boxes = junk.Where(p=>p.RubbishGroup=="Box").ToArray();
            var other = junk.Where(p=>p.RubbishGroup!="Bag" && p.RubbishGroup!="Box").ToArray();
            var foodKinds = TrashFoodVariants == null ? Array.Empty<ItemKind>() : TrashFoodVariants.Where(p=>p).Select(p=>p.Kind).Distinct().ToArray();
            var foodBatch = foodKinds.Length==0 ? Array.Empty<ItemKind>() : Enumerable.Range(0,random.Next(2,6)).Select(i=>foodKinds[random.Next(foodKinds.Length)]).ToArray();
            var spawnBatch = LastBatch.Concat(foodBatch).OrderBy(k=>random.Next()).ToArray();
            var allFinds = (FindVariants ?? Array.Empty<PhysicalRummageItem>()).Concat(TrashFoodVariants ?? Array.Empty<PhysicalRummageItem>()).Where(p=>p).ToArray();
            var depths = Enumerable.Range(0,spawnBatch.Length).Select(i=>(float)random.NextDouble()*.9f+.02f).OrderBy(d=>d).ToArray();
            float fillHeight = FillFloor;
            var deferred = new System.Collections.Generic.List<ItemKind>();
            int valuableIndex = 0, failures = 0; SpawnedJunkCount = 0;
            for (int index=0;index<500 && failures<35;index++)
            {
                bool useful = valuableIndex<spawnBatch.Length && (fillHeight>=Mathf.Lerp(FillFloor,FillRim,depths[valuableIndex]) || failures>15);
                ItemKind kind = useful ? spawnBatch[valuableIndex] : ItemKind.Scrap;
                int mix = random.Next(100);
                var ordinary = mix<38 ? bags : mix<60 ? boxes : other;
                var choices = useful ? allFinds.Where(p=>p.Kind==kind).ToArray() : ordinary.Length>0 ? ordinary : junk;
                if (choices.Length==0) { if (useful) valuableIndex++; continue; }
                var prefab = choices[random.Next(choices.Length)];
                var box = prefab.GetComponent<BoxCollider>();
                var rotation = useful ? FindRotation(kind) : Quaternion.Euler(0,90*random.Next(4),0);
                var xAxis=rotation*Vector3.right*box.size.x;var yAxis=rotation*Vector3.up*box.size.y;var zAxis=rotation*Vector3.forward*box.size.z;
                Vector3 size = new Vector3(Mathf.Abs(xAxis.x)+Mathf.Abs(yAxis.x)+Mathf.Abs(zAxis.x),
                    Mathf.Abs(xAxis.y)+Mathf.Abs(yAxis.y)+Mathf.Abs(zAxis.y),Mathf.Abs(xAxis.z)+Mathf.Abs(yAxis.z)+Mathf.Abs(zAxis.z));
                int wx = Mathf.CeilToInt((size.x+.008f)/cell), wz = Mathf.CeilToInt((size.z+.008f)/cell);
                float best=float.MaxValue, baseY=0; int px=-1,pz=-1;
                for (int attempt=0;attempt<100;attempt++)
                {
                    if(wx>nx || wz>nz) break;
                    int x=random.Next(nx-wx+1),z=random.Next(nz-wz+1);
                    float low=float.MaxValue, high=FillFloor;
                    for(int xx=x;xx<x+wx;xx++)for(int zz=z;zz<z+wz;zz++) { high=Mathf.Max(high,heights[xx,zz]);low=Mathf.Min(low,heights[xx,zz]); }
                    if(high+size.y>FillRim+.035f)continue;
                    float targetHeight=useful?Mathf.Lerp(FillFloor,FillRim,depths[valuableIndex]):FillFloor;
                    float score=(useful?Mathf.Abs(high-targetHeight):high)+(high-low)*(useful?1f:.3f)+(float)random.NextDouble()*.025f;
                    if(score<best){best=score;px=x;pz=z;baseY=high;}
                }
                if(px<0){if(useful){deferred.Add(kind);valuableIndex++;failures=0;}else failures++;continue;}
                failures=0;
                for(int x=px;x<px+wx;x++)for(int z=pz;z<pz+wz;z++)heights[x,z]=baseY+size.y+.003f;
                float sumHeight=0;foreach(float height in heights)sumHeight+=height;fillHeight=sumHeight/(nx*nz);
                var center = new Vector3(InteriorCenter.x+(px+wx*.5f-nx*.5f)*cell,baseY+size.y*.5f+.002f,
                    InteriorCenter.z+(pz+wz*.5f-nz*.5f)*cell);
                var worldRot=transform.rotation*rotation;
                var position=transform.TransformPoint(center)-worldRot*box.center;
                var item=Instantiate(prefab,position,worldRot,transform);
                item.Body.position=position;item.Body.rotation=worldRot;item.Demo=Session.Demo;
                if(useful)
                {
                    item.Kind=kind;Session.RegisterFind(item);valuableIndex++;
                    if(!Session.Demo.Find)Session.Demo.Find=item;
                }
                else {item.Valuable=false;SpawnedJunkCount++;}
            }
            // Large finds that cannot fit a packed layer settle on top without stopping the junk fill.
            var pending = deferred.Concat(spawnBatch.Skip(valuableIndex)).ToArray();float stackHeight=0;
            foreach(var kind in pending)
            {
                var choices=allFinds.Where(p=>p.Kind==kind).ToArray();if(choices.Length==0)continue;
                var prefab=choices[random.Next(choices.Length)];var rotation=FindRotation(kind);
                var size=prefab.GetComponent<BoxCollider>().size;
                float height=Mathf.Abs((rotation*Vector3.right*size.x).y)+Mathf.Abs((rotation*Vector3.up*size.y).y)+Mathf.Abs((rotation*Vector3.forward*size.z).y);
                var local=new Vector3(InteriorCenter.x+((float)random.NextDouble()-.5f)*InteriorSize.x*.35f,
                    FillRim+.04f+height*.5f+stackHeight,InteriorCenter.z+((float)random.NextDouble()-.5f)*InteriorSize.z*.35f);
                stackHeight+=height+.05f;
                var item=Instantiate(prefab,transform.TransformPoint(local),transform.rotation*rotation,transform);item.Kind=kind;Session.RegisterFind(item);
            }
            // Scatter individual small debris rather than placing a whole rigid cluster in the heap.
            var debris=DenseJunkVariants.Where(p=>p&&p.RubbishGroup=="SmallDebris").ToArray();
            if(debris.Length>0)
            for(int i=0,count=random.Next(10,19);i<count;i++)
            {
                var prefab=debris[random.Next(debris.Length)];int x=random.Next(1,nx-1),z=random.Next(1,nz-1);
                var local=new Vector3(InteriorCenter.x+(x-nx*.5f)*cell,heights[x,z]+.04f+i*.003f,InteriorCenter.z+(z-nz*.5f)*cell);
                var item=Instantiate(prefab,transform.TransformPoint(local),transform.rotation*Quaternion.Euler(0,random.Next(360),0),transform);
                item.Demo=Session.Demo;item.Valuable=false;SpawnedJunkCount++;
            }
        }

        Quaternion FindRotation(ItemKind kind) => Quaternion.Euler(kind==ItemKind.Bottle||kind==ItemKind.Battery||kind==ItemKind.LargeScrap?90:0,random.Next(360),0);

        void Fill()
        {
            // Replace only rubbish still inside. Thrown objects and every useful item survive.
            foreach (var item in FindObjectsByType<PhysicalRummageItem>().Where(i => !i.IsContainerReward && !i.Stored && i.Body && !i.GetComponent<ShopShelfProduct>() && i.Demo == Session.Demo && Contains(i.Body.worldCenterOfMass)))
            {
                if(item.Valuable)
                {
                    Session.Rules.RemoveGroundItem(item.ItemId);
                    Session.FindObjects=Session.FindObjects.Where(i=>i!=item).ToArray();
                }
                item.gameObject.SetActive(false); Destroy(item.gameObject);
            }
            LastBatch = ContainerLoot.RollBatch(random);
            if (DenseJunkVariants != null && DenseJunkVariants.Length > 0)
            {
                FillDenseHeap(); Generation++; Clock.Reset(); return;
            }
            var slots = UsefulPositions != null && UsefulPositions.Length >= 4 ? UsefulPositions.ToArray() : Slots.ToArray();
            for (int i = slots.Length - 1; i > 0; i--)
            { int j = random.Next(i + 1); (slots[i], slots[j]) = (slots[j], slots[i]); }
            for (int i = 0; i < LastBatch.Length; i++)
            {
                var position = transform.TransformPoint(slots[i % slots.Length] + Vector3.up * (i / slots.Length) * .08f);
                var variants = FindVariants == null ? Array.Empty<PhysicalRummageItem>() : FindVariants.Where(p => p && p.Kind == LastBatch[i]).ToArray();
                var prefab = variants.Length > 0 ? variants[random.Next(variants.Length)] : FindPrefab;
                var item = Instantiate(prefab, position, transform.rotation, transform);
                item.Body.position = position; item.Body.rotation = transform.rotation;
                item.Kind = LastBatch[i]; Session.RegisterFind(item);
                if (!Session.Demo.Find) Session.Demo.Find = item;
            }
            foreach (var placement in Junk)
            {
                if (random.NextDouble() < .22) continue;
                var position = transform.TransformPoint(placement.Position);
                var rotation = transform.rotation * placement.Rotation;
                var item = Instantiate(placement.Prefab, position, rotation, transform);
                item.name = placement.Prefab.name;
                item.Body.position = position; item.Body.rotation = rotation;
                item.Demo = Session.Demo; item.Valuable = false;
            }
            Generation++; Clock.Reset();
        }
    }
}
