using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using LyokhaVR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
public static class ApplyRestoredTrash
{
 const string Art="Assets/_Project/Art/RestoredTrash/",Prefabs="Assets/_Project/Prefabs/CompleteTrash/";
 static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
 static void RendererSettings(GameObject go){foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=6;foreach(var r in go.GetComponentsInChildren<Renderer>(true)){r.receiveShadows=false;r.shadowCastingMode=ShadowCastingMode.Off;}}
 static Texture2D Texture(string path,bool normal=false,bool linear=false)
 {
  if(string.IsNullOrEmpty(path))return null;path=Art+path;
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
  importer.sRGBTexture=!normal&&!linear;importer.mipmapEnabled=true;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;
  importer.maxTextureSize=normal||linear?1024:2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.compressionQuality=90;
  importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 static Material MakeMaterial(JObject row)
 {
  string name=(string)row["name"],path=Art+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}else m.shader=Shader.Find("Universal Render Pipeline/Lit");
  bool glass=(bool)row["glass"];var c=(JArray)row["color"];var color=new Color((float)c[0],(float)c[1],(float)c[2],glass?.22f:1);
  m.SetColor("_BaseColor",color);m.SetTexture("_BaseMap",Texture((string)row["baseTexture"]));
  m.SetFloat("_WorkflowMode",1);m.SetTexture("_MetallicGlossMap",Texture((string)row["metalSmooth"],false,true));m.EnableKeyword("_METALLICSPECGLOSSMAP");
  bool mapped=!string.IsNullOrEmpty((string)row["metalSmooth"]);
  m.SetFloat("_Metallic",mapped?1:(float)row["metallic"]);m.SetFloat("_Smoothness",mapped?1:(float)row["smoothness"]);m.SetFloat("_SmoothnessTextureChannel",0);
  if(!mapped)m.DisableKeyword("_METALLICSPECGLOSSMAP");
  var normal=Texture((string)row["normalTexture"],true);m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",glass?.25f:.60f);if(normal)m.EnableKeyword("_NORMALMAP");else m.DisableKeyword("_NORMALMAP");
  m.SetFloat("_ReceiveShadows",0);m.EnableKeyword("_RECEIVE_SHADOWS_OFF");m.SetFloat("_Cull",glass?2:0);
  m.SetFloat("_Surface",glass?1:0);m.SetFloat("_Blend",0);m.SetFloat("_ZWrite",glass?0:1);
  m.SetFloat("_SrcBlend",(int)BlendMode.One);m.SetFloat("_DstBlend",glass?(int)BlendMode.OneMinusSrcAlpha:(int)BlendMode.Zero);
  m.SetFloat("_SrcBlendAlpha",(int)BlendMode.One);m.SetFloat("_DstBlendAlpha",glass?(int)BlendMode.OneMinusSrcAlpha:(int)BlendMode.Zero);
  m.SetOverrideTag("RenderType",glass?"Transparent":"Opaque");m.renderQueue=glass?(int)RenderQueue.Transparent:-1;
  if(glass)m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
  m.SetFloat("_BlendModePreserveSpecular",glass?1:0);if(glass)m.EnableKeyword("_ALPHAPREMULTIPLY_ON");else m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.DisableKeyword("_ALPHATEST_ON");m.SetShaderPassEnabled("ShadowCaster",false);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
 }
 static Mesh SaveWorldMesh(string name,MeshFilter[] parts)
 {
  var mesh=new Mesh{name=name};var combine=new List<CombineInstance>();
  foreach(var f in parts)for(int i=0;i<f.sharedMesh.subMeshCount;i++)combine.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=i,transform=f.transform.localToWorldMatrix});
  mesh.CombineMeshes(combine.ToArray(),false,true);mesh.RecalculateBounds();if(mesh.uv.Length==mesh.vertexCount)mesh.RecalculateTangents();
  // The supplied cash atlas maps the exposed flap to a blank corner. Rebuild a thin
  // folded bundle with the supplied banknote print; keep its separate grab object/GUID.
  if(name=="WalletMoney")
  {
   mesh.Clear();var vertices=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
   for(int bill=0;bill<3;bill++)for(int half=0;half<2;half++)
   {
    int n=vertices.Count;float z0=-.043f+half*.043f+bill*.0015f,z1=z0+.043f;
    float x0=.001f+bill*.0007f+(half==0?.0015f:0),x1=.001f+bill*.0007f+(half==0?0:.0015f);
    float y=.008f+bill*.002f;
    vertices.AddRange(new[]{new Vector3(x0,y,z0),new Vector3(x1,y,z1),new Vector3(x1,y+.043f,z1),new Vector3(x0,y+.043f,z0)});
    float u0=half*.5f,u1=u0+.5f;
    uv.AddRange(new[]{new Vector2(u0,0),new Vector2(u1,0),new Vector2(u1,1),new Vector2(u0,1)});
    triangles.AddRange(new[]{n,n+2,n+1,n,n+3,n+2});
    // A real reverse face keeps the paper lit and its print readable from either hand.
    int back=vertices.Count;
    for(int j=0;j<4;j++){vertices.Add(vertices[n+j]-Vector3.right*.00015f);var t=uv[n+j];uv.Add(new Vector2(1-t.x,t.y));}
    triangles.AddRange(new[]{back,back+1,back+2,back,back+2,back+3});
   }
   mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.RecalculateTangents();
  }
  string path="Assets/_Project/Art/WalletParts/"+name+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;}AssetDatabase.CreateAsset(mesh,path);return mesh;
 }
 static void Wallet(GameObject root,GameObject source)
 {
  foreach(var child in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
  var bodyParts=source.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="WalletBody").ToArray();var cashParts=source.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="MoneyVisual").ToArray();
  if(bodyParts.Length==0||cashParts.Length==0)throw new Exception("Wallet source parts missing");
  var bodyMesh=SaveWorldMesh("WalletBody",bodyParts);var cashMesh=SaveWorldMesh("WalletMoney",cashParts);
  var body=new GameObject("WalletBody",typeof(MeshFilter),typeof(MeshRenderer));body.transform.SetParent(root.transform,false);body.GetComponent<MeshFilter>().sharedMesh=bodyMesh;body.GetComponent<MeshRenderer>().sharedMaterials=bodyParts.SelectMany(f=>f.GetComponent<Renderer>().sharedMaterials).ToArray();
  var cash=new GameObject("WalletMoney");cash.transform.SetParent(root.transform,false);cash.transform.localPosition=Vector3.up*.025f;
  var visual=new GameObject("MoneyVisual",typeof(MeshFilter),typeof(MeshRenderer));visual.transform.SetParent(cash.transform,false);visual.GetComponent<MeshFilter>().sharedMesh=cashMesh;visual.GetComponent<MeshRenderer>().sharedMaterials=cashParts.SelectMany(f=>f.GetComponent<Renderer>().sharedMaterials).ToArray();
  var box=cash.AddComponent<BoxCollider>();box.center=cashMesh.bounds.center;box.size=Vector3.Max(cashMesh.bounds.size,Vector3.one*.012f);
  var rb=cash.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
  var grab=cash.AddComponent<XRGrabInteractable>();grab.colliders.Clear();grab.colliders.Add(box);
  var pull=cash.AddComponent<WalletCashPull>();pull.PullDirection=Vector3.up;pull.PullDistance=.06f;
  root.GetComponent<PhysicalWallet>().Cash=pull;
  var bodyBox=root.GetComponent<BoxCollider>();bodyBox.center=bodyMesh.bounds.center;bodyBox.size=Vector3.Max(bodyMesh.bounds.size,Vector3.one*.008f);
  var item=root.GetComponent<PhysicalRummageItem>();item.HasInspectionPose=true;item.InspectionEuler=new Vector3(0,90,0);
  RendererSettings(root);
 }
 public static object Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
  AssetDatabase.AllowAutoRefresh();AssetDatabase.Refresh();Directory.CreateDirectory(Art+"Materials");AssetDatabase.Refresh();
  var data=JObject.Parse(File.ReadAllText(Art+"surfaces.json"));var materials=new Dictionary<string,Material>();
  foreach(JObject row in data["materials"])materials.Add((string)row["name"],MakeMaterial(row));
  var report=new List<object>();
  foreach(JObject row in data["products"])
  {
   string name=(string)row["name"],model=Art+name+".fbx";
   var importer=(ModelImporter)AssetImporter.GetAtPath(model);importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.isReadable=true;
   importer.importNormals=ModelImporterNormals.Import;importer.importTangents=ModelImporterTangents.CalculateMikk;
   foreach(var pair in materials)importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key),pair.Value);
   importer.SaveAndReimport();
   if(name.EndsWith("085")||name.EndsWith("086"))continue;
   string path=Prefabs+name+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
   try
   {
    var item=root.GetComponent<PhysicalRummageItem>();
    if(name.EndsWith("106"))
    {
     var source=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model));try{Wallet(root,source);}finally{UnityEngine.Object.DestroyImmediate(source);}
    }
    else
    {
     foreach(var child in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
     var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model));visual.name="RestoredVisual";visual.transform.SetParent(root.transform,false);
     if(name.EndsWith("057")){visual.transform.localRotation=Quaternion.LookRotation(Vector3.up,Vector3.right);item.HasInspectionPose=true;item.InspectionEuler=Vector3.zero;}
     RendererSettings(root);var b=BoundsOf(root);var box=root.GetComponent<BoxCollider>();box.center=root.transform.InverseTransformPoint(b.center);box.size=Vector3.Max(b.size,Vector3.one*.008f);
    }
    var bounds=BoundsOf(root);if(bounds.size.magnitude>2)throw new Exception("Bad world scale: "+name+" "+bounds.size);
    PrefabUtility.SaveAsPrefabAsset(root,path);report.Add(new{name,size=bounds.size.ToString("F4"),materials=root.GetComponentsInChildren<Renderer>().Sum(r=>r.sharedMaterials.Length)});
   }
   finally{PrefabUtility.UnloadPrefabContents(root);}
   if(!name.EndsWith("106")){importer.isReadable=false;importer.SaveAndReimport();}
  }
  AssetDatabase.SaveAssets();Directory.CreateDirectory("Verification/VisualAudit");File.WriteAllText("Verification/VisualAudit/restored.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{sourceMeshes=198,prefabs=report.Count,materials=materials.Count,items=report},Newtonsoft.Json.Formatting.Indented));return new{prefabs=report.Count,materials=materials.Count};
 }
}
