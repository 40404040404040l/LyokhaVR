using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using LyokhaVR;
public static class BuildWalletReturn
{
    const string Output="Assets/_Project/Art/WalletParts/";
    static Vector3Int Key(Vector3 v)=>new Vector3Int(Mathf.RoundToInt(v.x*100000),Mathf.RoundToInt(v.y*100000),Mathf.RoundToInt(v.z*100000));
    static Mesh SaveMesh(string name,Mesh source,Transform basis,int[] triangles)
    {
        var used=triangles.Distinct().ToArray();var map=used.Select((v,i)=>new{v,i}).ToDictionary(x=>x.v,x=>x.i);
        var v=source.vertices;var n=source.normals;var uv=source.uv;
        var mesh=new Mesh{name=name};mesh.vertices=used.Select(i=>basis.TransformPoint(v[i])).ToArray();
        mesh.uv=used.Select(i=>uv[i]).ToArray();mesh.normals=used.Select(i=>basis.TransformDirection(n[i])).ToArray();mesh.triangles=triangles.Select(i=>map[i]).ToArray();mesh.RecalculateBounds();
        string path=Output+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static void Part(GameObject parent,string name,Mesh mesh,Material material)
    {var go=new GameObject(name);go.layer=6;go.transform.SetParent(parent.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;}
    public static object Geometry()
    {
        Directory.CreateDirectory(Output);AssetDatabase.Refresh();
        string oldPath="Assets/_Project/Art/RealTrash/RealTrash_25.fbx",newPath="Assets/_Project/Art/CompleteTrash/CompleteTrash_106.fbx";
        var imports=new[]{oldPath,newPath}.Select(p=>(ModelImporter)AssetImporter.GetAtPath(p)).ToArray();foreach(var i in imports){i.isReadable=true;i.SaveAndReimport();}
        var old=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(oldPath));
        var full=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(newPath));
        try
        {
            var a=old.GetComponentInChildren<MeshFilter>();var b=full.GetComponentInChildren<MeshFilter>();
            var walletPositions=new HashSet<Vector3Int>(a.sharedMesh.vertices.Select(v=>Key(a.transform.TransformPoint(v))));
            var vertices=b.sharedMesh.vertices.Select(v=>b.transform.TransformPoint(v)).ToArray();var tri=b.sharedMesh.triangles;
            var body=new List<int>();var cash=new List<int>();
            for(int t=0;t<tri.Length;t+=3)
            {
                var target=walletPositions.Contains(Key(vertices[tri[t]]))&&walletPositions.Contains(Key(vertices[tri[t+1]]))&&walletPositions.Contains(Key(vertices[tri[t+2]]))?body:cash;
                target.Add(tri[t]);target.Add(tri[t+1]);target.Add(tri[t+2]);
            }
            if(body.Count<500||cash.Count<30||cash.Count>tri.Length/2)throw new Exception("Unexpected wallet/cash mesh partition: "+body.Count+" / "+cash.Count);
            var bodyMesh=SaveMesh("WalletBody",b.sharedMesh,b.transform,body.ToArray());var cashMesh=SaveMesh("WalletMoney",b.sharedMesh,b.transform,cash.ToArray());
            var report=new{bodyTriangles=body.Count/3,cashTriangles=cash.Count/3,bodySize=bodyMesh.bounds.size.ToString("F4"),cashSize=cashMesh.bounds.size.ToString("F4"),cashCenter=cashMesh.bounds.center.ToString("F4")};
            Directory.CreateDirectory("Verification/WalletReturn");File.WriteAllText("Verification/WalletReturn/geometry.json",Newtonsoft.Json.JsonConvert.SerializeObject(report));return report;
        }
        finally{UnityEngine.Object.DestroyImmediate(old);UnityEngine.Object.DestroyImmediate(full);foreach(var i in imports){i.isReadable=false;i.SaveAndReimport();}AssetDatabase.SaveAssets();}
    }
    public static object Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before building.");
        var bodyMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Output+"WalletBody.asset");var cashMesh=AssetDatabase.LoadAssetAtPath<Mesh>(Output+"WalletMoney.asset");
        if(!bodyMesh||!cashMesh)throw new Exception("Run Geometry first.");
        var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/CompleteTrash/Materials/CompleteTrash_106_Material.mat");
        const string prefab="Assets/_Project/Prefabs/CompleteTrash/CompleteTrash_106.prefab";
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/CourtyardDesktop.unity");
        var background=UnityEngine.Object.FindAnyObjectByType<ShopShelfProduct>().InformationBackground;
        var root=PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            foreach(var child in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
            Part(root,"WalletBody",bodyMesh,material);var money=new GameObject("WalletMoney");money.layer=6;money.transform.SetParent(root.transform,false);
            Part(money,"MoneyVisual",cashMesh,material);
            var box=money.AddComponent<BoxCollider>();box.center=cashMesh.bounds.center;box.size=Vector3.Max(cashMesh.bounds.size,new Vector3(.014f,.014f,.014f));box.isTrigger=false;
            var rb=money.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
            var cashGrab=money.AddComponent<XRGrabInteractable>();cashGrab.colliders.Clear();cashGrab.colliders.Add(box);var pull=money.AddComponent<WalletCashPull>();
            var walletGrab=root.GetComponent<XRGrabInteractable>();if(!walletGrab)walletGrab=root.AddComponent<XRGrabInteractable>();walletGrab.colliders.Clear();walletGrab.colliders.Add(root.GetComponent<Collider>());walletGrab.selectMode=InteractableSelectMode.Single;
            // Money protrudes from the nearest long edge of the actual authored wallet.
            money.transform.localPosition=Vector3.up*.012f;pull.PullDirection=Vector3.up;
            var wallet=root.GetComponent<PhysicalWallet>();if(!wallet)wallet=root.AddComponent<PhysicalWallet>();wallet.Cash=pull;wallet.InformationBackground=background;
            PrefabUtility.SaveAsPrefabAsset(root,prefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        Directory.CreateDirectory("Assets/_Project/Art/WalletParts/Materials");AssetDatabase.Refresh();
        var matte=AssetDatabase.LoadAssetAtPath<Material>(Output+"Materials/MailboxMatte.mat");
        if(!matte){matte=new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));AssetDatabase.CreateAsset(matte,Output+"Materials/MailboxMatte.mat");}
        matte.SetColor("_BaseColor",new Color(.43f,.46f,.44f,1));matte.SetColor("_SpecColor",new Color(.015f,.015f,.015f,1));matte.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(matte);
        var glow=AssetDatabase.LoadAssetAtPath<Material>(Output+"Materials/MailboxSlotGlow.mat");
        if(!glow){glow=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(glow,Output+"Materials/MailboxSlotGlow.mat");}
        glow.SetColor("_BaseColor",new Color(.16f,.9f,.58f,1));EditorUtility.SetDirty(glow);
        int[] suffix={169,168,166,179,178,177,176};int[] apartments={901,902,904,801,802,803,804};
        foreach(string mode in new[]{"Desktop","VR"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Courtyard"+mode+".unity");
            foreach(var oldReceiver in UnityEngine.Object.FindObjectsByType<MailboxReturn>())UnityEngine.Object.DestroyImmediate(oldReceiver.gameObject);
            // XRI creates a persistent EventSystem in the VR menu. Inventory also creates one when loading the yard directly.
            if(mode=="VR")foreach(var events in UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>())UnityEngine.Object.DestroyImmediate(events.gameObject);
            var renderers=UnityEngine.Object.FindObjectsByType<Renderer>();
            foreach(var r in renderers.Where(r=>r.name.StartsWith("Mailbox")))r.sharedMaterial=matte;
            for(int i=0;i<suffix.Length;i++)
            {
                var lid=renderers.First(r=>r.name=="Mailbox Lid."+suffix[i]);var b=lid.bounds;
                var slot=new GameObject("WalletMailbox_"+apartments[i]);slot.transform.position=new Vector3(b.center.x,b.max.y+.012f,b.min.z-.035f);
                var trigger=slot.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.size=new Vector3(.265f,.105f,.15f);
                var mailbox=slot.AddComponent<MailboxReturn>();mailbox.Apartment=apartments[i];
                var strip=GameObject.CreatePrimitive(PrimitiveType.Cube);strip.name="CorrectMailboxHighlight";UnityEngine.Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(slot.transform,false);strip.transform.localPosition=new Vector3(0,0,.025f);strip.transform.localScale=new Vector3(.245f,.012f,.003f);strip.GetComponent<Renderer>().sharedMaterial=glow;mailbox.Highlight=strip;strip.SetActive(false);
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        var config=AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Settings/CourtyardConfig.asset");config.WalletReturnReward=50;config.Find(ItemKind.Wallet).Name="Кошелёк";EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenuDesktop.unity");
        return new{mailboxes=apartments,walletPrefab=prefab,returnReward=50};
    }
}
