using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Newtonsoft.Json.Linq;
using LyokhaVR;
public static class ApplyCompleteTrash
{
 const string Art="Assets/_Project/Art/CompleteTrash/",Prefabs="Assets/_Project/Prefabs/CompleteTrash/";
 static void Diffuse(Material m,Texture tex)
 {
  m.shader=Shader.Find("Universal Render Pipeline/Simple Lit");m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",Color.white);
  m.SetColor("_SpecColor",new Color(.04f,.04f,.04f,1));m.SetFloat("_Smoothness",.12f);m.SetFloat("_Cull",0);m.SetFloat("_Surface",0);m.SetFloat("_ZWrite",1);
  m.SetFloat("_SrcBlend",1);m.SetFloat("_DstBlend",0);m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.renderQueue=-1;EditorUtility.SetDirty(m);
 }
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
  Directory.CreateDirectory(Art+"Materials");Directory.CreateDirectory(Prefabs);AssetDatabase.Refresh();
  var data=JObject.Parse(File.ReadAllText(Art+"materials.json"));var prefabs=new List<PhysicalRummageItem>();
  foreach(var row in (JArray)data["products"])
  {
   string name=(string)row["name"],matName=name+"_Material",path=Art+"Materials/"+matName+".mat";
   var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));AssetDatabase.CreateAsset(material,path);}
   Diffuse(material,AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"Textures/"+name+"_Albedo.png"));
   var importer=(ModelImporter)AssetImporter.GetAtPath(Art+name+".fbx");importer.globalScale=1;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.isReadable=false;
   importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),matName),material);importer.SaveAndReimport();
   var go=new GameObject(name);var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".fbx"));visual.transform.SetParent(go.transform,false);
   var renderers=visual.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
   var box=go.AddComponent<BoxCollider>();box.center=bounds.center;box.size=Vector3.Max(bounds.size,Vector3.one*.008f);box.contactOffset=.001f;
   var rb=go.AddComponent<Rigidbody>();rb.mass=Mathf.Clamp(bounds.size.x*bounds.size.y*bounds.size.z*55,.025f,1.8f);rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.solverIterations=8;rb.solverVelocityIterations=4;
   var item=go.AddComponent<PhysicalRummageItem>();string kind=(string)row["kind"];item.Valuable=kind!="Junk";item.Kind=item.Valuable?(ItemKind)Enum.Parse(typeof(ItemKind),kind):ItemKind.Scrap;item.RubbishGroup=(string)row["category"];item.PreserveAppearance=true;
   foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=6;
   prefabs.Add(PrefabUtility.SaveAsPrefabAsset(go,Prefabs+name+".prefab").GetComponent<PhysicalRummageItem>());UnityEngine.Object.DestroyImmediate(go);
  }
  // The shop still uses the small battery from the previous catalogue.
  foreach(string guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/_Project/Art/RealTrash/Materials"}))
  {var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));Diffuse(m,m.GetTexture("_BaseMap"));}
  foreach(string path in new[]{"Assets/Settings/PC_RPAsset.asset","Assets/Settings/Mobile_RPAsset.asset"})
  {var asset=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>(path);var so=new SerializedObject(asset);so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue=8;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(asset);}
  var scenes=new List<object>();
  foreach(string mode in new[]{"Desktop","VR"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Courtyard"+mode+".unity");
   foreach(var bin in UnityEngine.Object.FindObjectsByType<RandomContainerLoot>())
   {bin.FindVariants=prefabs.Where(p=>p.IsContainerReward).ToArray();bin.TrashFoodVariants=prefabs.Where(p=>p.Kind==ItemKind.TrashApple||p.Kind==ItemKind.TrashBread).ToArray();bin.FindPrefab=bin.FindVariants.First(p=>p.Kind==ItemKind.Scrap);bin.DenseJunkVariants=prefabs.Where(p=>!p.Valuable).ToArray();}
   var cycle=UnityEngine.Object.FindAnyObjectByType<CourtyardDayNight>();foreach(var light in cycle.StreetLights){light.enabled=true;light.intensity=5;light.range=6;}
   foreach(var light in UnityEngine.Object.FindObjectsByType<Light>().Where(l=>l.name=="EntryLight"||l.name=="ShopLight"))light.intensity=5;
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);scenes.Add(new{scene=scene.name,variants=prefabs.Count,lights=cycle.StreetLights.Length});
  }
  AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenuDesktop.unity");
  Directory.CreateDirectory("Verification/CompleteTrash");var report=new{sourceMeshes=(int)data["sourceMeshCount"],coveredMeshes=(int)data["coveredMeshCount"],models=prefabs.Count,scenes};
  File.WriteAllText("Verification/CompleteTrash/import.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
