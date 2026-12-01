using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using Unity.XR.CoreUtils;
using LyokhaVR;

public static class ApplyPadikUpdate
{
 const string Scenes="Assets/_Project/Scenes/";
 const string Prefabs="Assets/_Project/Prefabs/RealTrash/";
 static Dictionary<string,PhysicalRummageItem> prefabs;
 static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
  prefabs=CreatePrefabs();var reports=new List<object>();
  foreach(bool vr in new[]{false,true}) reports.Add(Build(vr));
  AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(Scenes+"CourtyardDesktop.unity");
  File.WriteAllText("Verification/PADIK/scene-update.json",Newtonsoft.Json.JsonConvert.SerializeObject(reports,Newtonsoft.Json.Formatting.Indented));return reports;
 }
 static Dictionary<string,PhysicalRummageItem> CreatePrefabs()
 {
  Directory.CreateDirectory(Prefabs);AssetDatabase.Refresh();var result=new Dictionary<string,PhysicalRummageItem>();
  var data=JObject.Parse(File.ReadAllText("Assets/_Project/Art/RealTrash/materials.json"));
  foreach(var row in (JArray)data["products"])
  {
   string name=(string)row["name"];var go=new GameObject(name);
   var visual=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/RealTrash/"+name+".fbx"),go.transform);visual.name="Visual";
   var bounds=BoundsOf(visual);var collider=go.AddComponent<BoxCollider>();collider.center=go.transform.InverseTransformPoint(bounds.center);collider.size=Vector3.Max(bounds.size,Vector3.one*.008f);collider.contactOffset=.001f;
   var body=go.AddComponent<Rigidbody>();body.mass=Mathf.Clamp(bounds.size.x*bounds.size.y*bounds.size.z*60,.015f,1.5f);body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.solverIterations=12;body.solverVelocityIterations=6;
   var item=go.AddComponent<PhysicalRummageItem>();string kind=(string)row["kind"];item.Valuable=kind!="Junk";item.Kind=item.Valuable?(ItemKind)Enum.Parse(typeof(ItemKind),kind):ItemKind.Scrap;item.PreserveAppearance=true;
   foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=6;
   var asset=PrefabUtility.SaveAsPrefabAsset(go,Prefabs+name+".prefab");result[name]=asset.GetComponent<PhysicalRummageItem>();UnityEngine.Object.DestroyImmediate(go);
  }
  return result;
 }
 static object Build(bool vr)
 {
  var scene=EditorSceneManager.OpenScene(Scenes+(vr?"CourtyardVR":"CourtyardDesktop")+".unity");
  var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var font=session.Demo.StatusText?session.Demo.StatusText.font:Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
  string[] remove={"Courtyard_Source","PADIK_Courtyard","CourtyardGround","GameplayFixtures","CourtyardNavigation","PolicePatrol","GarbageTruck","GameSession","One_Open_Container","FoodAndBatteryKiosk","NightStreetLights","PADIK_Lights","PADIK_Shop"};
  foreach(var root in scene.GetRootGameObjects().Where(g=>remove.Contains(g.name)||g.name.StartsWith("PhysicalContainer_")||g.name.StartsWith("ScatteredFind_")).ToArray())UnityEngine.Object.DestroyImmediate(root);
  foreach(var old in UnityEngine.Object.FindObjectsByType<PhysicalRummageItem>().ToArray())UnityEngine.Object.DestroyImmediate(old.gameObject);
  session.FindObjects=Array.Empty<PhysicalRummageItem>();session.Demo.Find=null;
  var status=new GameObject("RummageStatus").AddComponent<TextMeshPro>();status.font=font;status.gameObject.SetActive(false);status.transform.SetParent(session.transform,false);session.Demo.StatusText=status;
  var environment=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/PADIK/PADIK.fbx"));environment.name="PADIK_Courtyard";
  PrefabUtility.UnpackPrefabInstance(environment,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
  var bakedBin=environment.GetComponentsInChildren<Transform>().First(t=>t.name=="Courtyard Dumpster");
  foreach(var child in bakedBin.Cast<Transform>().Where(t=>t.name!="Rusty steel container").ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
  foreach(var mf in environment.GetComponentsInChildren<MeshFilter>())if(mf.sharedMesh&&mf.sharedMesh.vertexCount>2)
  {var col=mf.gameObject.AddComponent<MeshCollider>();col.sharedMesh=mf.sharedMesh;mf.gameObject.isStatic=true;}
  var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="CourtyardGround";ground.transform.position=new Vector3(4,-.075f,16.5f);ground.transform.localScale=new Vector3(24,.12f,39);
  var groundMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/PADIK/Materials/CourtyardAsphalt.mat");
  if(!groundMaterial){groundMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));groundMaterial.color=new Color(.18f,.19f,.19f);groundMaterial.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(groundMaterial,"Assets/_Project/Art/PADIK/Materials/CourtyardAsphalt.mat");}
  var sourceGround=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/PADIK/Materials/Cracked asphalt road.mat");if(sourceGround){groundMaterial.CopyPropertiesFromMaterial(sourceGround);groundMaterial.SetTextureScale("_BaseMap",new Vector2(6,10));EditorUtility.SetDirty(groundMaterial);}
  ground.GetComponent<Renderer>().sharedMaterial=groundMaterial;ground.isStatic=true;
  Physics.SyncTransforms();
  var nav=UnityEngine.Object.FindAnyObjectByType<CourtyardNavigation>();nav.Minimum=new Vector2(-8,-3);nav.Maximum=new Vector2(16,36);nav.Scan();
  Vector3 spawn=new Vector3(-5.6f,.04f,2.25f);
  if(Physics.Raycast(new Vector3(spawn.x,1,spawn.z),Vector3.down,out var floor,3,1,QueryTriggerInteraction.Ignore))spawn.y=floor.point.y+.04f;
  var cc=session.PlayerRoot.GetComponent<CharacterController>();cc.height=1.8f;cc.center=Vector3.up*.9f;cc.radius=.22f;cc.skinWidth=.015f;cc.stepOffset=.22f;
  session.PlayerRoot.SetPositionAndRotation(spawn,Quaternion.Euler(0,90,0));session.PlayerRoot.localScale=Vector3.one;
  if(vr)
  {
   var origin=session.PlayerRoot.GetComponent<XROrigin>();origin.CameraYOffset=1.68f;origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*1.68f;
   PrefabUtility.RecordPrefabInstancePropertyModifications(origin);PrefabUtility.RecordPrefabInstancePropertyModifications(origin.CameraFloorOffsetObject.transform);
   var profile=AssetDatabase.LoadAssetAtPath<PlayerBodyManipulator>("Assets/_Project/Settings/PlayerBody180.asset");if(profile)foreach(var transformer in UnityEngine.Object.FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Locomotion.XRBodyTransformer>()){var so=new SerializedObject(transformer);so.FindProperty("m_ConstrainedBodyManipulatorObject").objectReferenceValue=profile;so.ApplyModifiedPropertiesWithoutUndo();transformer.constrainedBodyManipulator=profile;typeof(UnityEngine.XR.Interaction.Toolkit.Locomotion.XRBodyTransformer).GetField("m_ConstrainedBodyManipulatorObject",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(transformer,profile);EditorUtility.SetDirty(transformer);PrefabUtility.RecordPrefabInstancePropertyModifications(transformer);}
   PrefabUtility.RecordPrefabInstancePropertyModifications(cc);PrefabUtility.RecordPrefabInstancePropertyModifications(session.PlayerRoot);
  }
  else session.View.transform.localPosition=Vector3.up*1.68f;
  var all=environment.GetComponentsInChildren<Transform>();
  int doors=0;
  foreach(var leaf in all.Where(t=>t.name=="Door_Steel"||t.name=="Door_Steel.001").ToArray())
  {MakeDoor(leaf,leaf.position,-100);doors++;}
  var shopDoor=all.FirstOrDefault(t=>t.name.StartsWith("Боковая секция")&&t.name.EndsWith(".001"));
  if(shopDoor){var b=shopDoor.GetComponent<Renderer>().bounds;MakeDoor(shopDoor,new Vector3(b.min.x+.025f,b.min.y,b.center.z),-105);doors++;}
  var bins=environment.GetComponentsInChildren<Renderer>().Where(r=>r.name=="Rusty steel container"||r.name=="Rubbish Skip"||r.name=="Rubbish Skip.001").ToArray();
  var binReport=new List<object>();
  foreach(var bin in bins)binReport.Add(ConfigureBin(bin,session,environment.transform));
  var source=environment.GetComponentsInChildren<Transform>();var store=new GameObject("PADIK_Shop");
  var volume=store.AddComponent<BoxCollider>();volume.isTrigger=true;volume.center=new Vector3(8.93f,1.5f,23.6f);volume.size=new Vector3(2.72f,3,4.75f);session.ShopVolume=volume;
  var point=new GameObject("ShopPoint").transform;point.SetParent(store.transform);point.position=new Vector3(8.9f,.16f,23.6f);session.ShopPoint=point;
  int products=BuildProducts(source,store.transform,session,font);
  var battery=prefabs.Values.First(p=>p.Kind==ItemKind.Battery&&p.Valuable);
  for(int i=0;i<4;i++)
  {
   var p=UnityEngine.Object.Instantiate(battery.gameObject,store.transform);p.name="ShelfBattery_"+i;
   UnityEngine.Object.DestroyImmediate(p.GetComponent<PhysicalRummageItem>());UnityEngine.Object.DestroyImmediate(p.GetComponent<Rigidbody>());
   p.transform.position=new Vector3(9.70f-i*.065f,.99f,24.46f);
   var action=p.AddComponent<WorldAction>();action.Id="shop-battery-"+i;action.Label="Батарейка · 20 руб.";
   var product=p.AddComponent<ShopShelfProduct>();product.Session=session;product.Battery=true;
  }
  Label("ShopInstructions",store.transform,new Vector3(9.5f,1.95f,24.8f),Quaternion.Euler(0,-90,0),font,"ЕДА — 30 руб.\nGRIP / ЛКМ: купить и съесть\nБатарейка — 20 руб.",new Vector2(1.3f,.45f),.75f);
  var sale=scene.GetRootGameObjects().First(g=>g.name=="TradePoint");sale.transform.position=ClearPosition(new Vector3(.6f,.05f,4.8f));session.SalePoint=sale.transform;
  var zones=session.GetComponent<TimedPoliceSearch>().Zones;
  foreach(var z in zones)
  {
   z.transform.position=z.name.Contains("Entrance")?spawn:z.name.Contains("Car")?ClearPosition(new Vector3(11.4f,.04f,16.2f)):ClearPosition(new Vector3(4.6f,.04f,3.8f));
   if(z.name.Contains("Entrance")){z.DisplayName="В подъезде";z.Volume.size=new Vector3(2.6f,2.5f,2.6f);z.Volume.center=Vector3.up*1.2f;}
   if(z.Sign)z.Sign.text="УКРЫТИЕ\n"+z.DisplayName;
  }
  ConfigureLights(environment,session);
  Physics.SyncTransforms();nav.Scan();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  return new{scene=scene.path,spawn=spawn.ToString("F3"),bodyHeight=cc.height,eyeHeight=vr?1.68f:session.View.transform.localPosition.y,doors,containers=binReport,shelfFood=products,shelfBatteries=4,walkableCells=nav.WalkableCells};
 }
 static void MakeDoor(Transform leaf,Vector3 pivot,float angle)
 {
  var hinge=new GameObject(leaf.name+"_InteractiveHinge").transform;hinge.SetParent(leaf.parent,true);hinge.position=pivot;hinge.rotation=Quaternion.identity;leaf.SetParent(hinge,true);leaf.gameObject.isStatic=false;
  var rb=hinge.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=false;
  var a=leaf.gameObject.AddComponent<WorldAction>();a.Id="door-"+leaf.name;a.Label="Открыть дверь";
  var door=leaf.gameObject.AddComponent<HingedDoor>();door.Hinge=hinge;door.OpenAngle=angle;
 }
 static object ConfigureBin(Renderer visual,CourtyardSession session,Transform parent)
 {
  var b=visual.bounds;var origin=new GameObject("Loot_"+visual.name).transform;origin.SetParent(parent,true);origin.position=new Vector3(b.center.x,0,b.center.z);
  float bottom=b.min.y+.12f;
  if(Physics.Raycast(new Vector3(b.center.x,b.max.y+.1f,b.center.z),Vector3.down,out var hit,b.size.y+.5f,1,QueryTriggerInteraction.Ignore)&&hit.point.y<b.max.y-.2f)bottom=hit.point.y+.035f;
  var gen=origin.gameObject.AddComponent<RandomContainerLoot>();gen.RefillSeconds=60;gen.FindVariants=prefabs.Values.Where(p=>p.Valuable).ToArray();gen.FindPrefab=gen.FindVariants.First(p=>p.Kind==ItemKind.Scrap);
  gen.InteriorCenter=new Vector3(0,(bottom+b.max.y+.12f)*.5f,0);gen.InteriorSize=new Vector3(b.size.x*.83f,b.max.y+.12f-bottom+.1f,b.size.z*.83f);
  float wx=Mathf.Min(.28f,b.size.x*.20f),wz=Mathf.Min(.35f,b.size.z*.20f);
  gen.UsefulPositions=new[]{new Vector3(-wx,bottom+.18f,-wz),new Vector3(wx,bottom+.18f,-wz),new Vector3(-wx,bottom+.18f,wz),new Vector3(wx,bottom+.18f,wz)};
  var junk=prefabs.Values.Where(p=>!p.Valuable&&p.GetComponent<BoxCollider>().size.x<.40f&&p.GetComponent<BoxCollider>().size.z<.40f).ToArray();
  var placements=new List<RandomContainerLoot.JunkPlacement>();int n=0;
  for(int layer=0;layer<3;layer++)for(int x=0;x<2;x++)for(int z=0;z<3;z++)
  {
   var item=junk[n%junk.Length];float half=item.GetComponent<BoxCollider>().size.y*.5f;
   placements.Add(new RandomContainerLoot.JunkPlacement{Prefab=item,Position=new Vector3((x-.5f)*b.size.x*.34f,Mathf.Min(b.max.y-.08f,bottom+.12f+half+layer*.18f),(z-1)*b.size.z*.22f),Rotation=Quaternion.Euler(0,(n*137)%360,0)});n++;
  }
  gen.Junk=placements.ToArray();if(!session.Demo.Container||session.Demo.Container.name.StartsWith("One_"))session.Demo.Container=origin;
  session.Demo.RimHeight=Mathf.Max(session.Demo.RimHeight,b.max.y);
  return new{name=visual.name,size=b.size.ToString("F3"),floor=bottom,rim=b.max.y,junkSlots=placements.Count};
 }
 static int BuildProducts(Transform[] source,Transform parent,CourtyardSession session,TMP_FontAsset font)
 {
  string[] names={"Вода","Водка","Пиво","Лимонад","Горошек","Какао","Печенье","Сок апельсиновый","Сок яблочный","Чай с жасмином","Чай с самоваром","Шоколад","Пакет • Драже","Пакет • Пряник","Стеклянная банка • Огурчики","Стеклянная банка • Помидоры"};
  var products=source.Where(t=>names.Any(n=>t.name==n||t.name.StartsWith(n+"."))&&t.GetComponent<Renderer>()).ToArray();
  var attached=new HashSet<Transform>();int count=0;
  foreach(var mesh in products)
  {
   var bounds=mesh.GetComponent<Renderer>().bounds;if(bounds.max.y<.4f||bounds.min.y>2.4f)continue;
   var group=new GameObject("ShelfProduct_"+count+"_"+mesh.name);group.transform.SetParent(parent,false);group.transform.position=bounds.center;
   var region=bounds;region.Expand(.025f);
   foreach(var t in source.Where(t=>t&&!attached.Contains(t)&&t.GetComponent<Renderer>()&&!products.Contains(t)).ToArray())
   {var r=t.GetComponent<Renderer>();if(region.Contains(r.bounds.min)&&region.Contains(r.bounds.max)){t.SetParent(group.transform,true);attached.Add(t);}}
   mesh.SetParent(group.transform,true);attached.Add(mesh);
   foreach(var c in group.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
   var collider=group.AddComponent<BoxCollider>();collider.center=group.transform.InverseTransformPoint(bounds.center);collider.size=bounds.size;
   foreach(var t in group.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
   var action=group.AddComponent<WorldAction>();action.Id="shelf-food-"+count;action.Label=mesh.name+" · 30 руб.";
   var product=group.AddComponent<ShopShelfProduct>();product.Session=session;count++;
  }
  return count;
 }
 static Vector3 ClearPosition(Vector3 desired)
 {
  for(int radius=0;radius<5;radius++)foreach(var offset in new[]{Vector3.zero,Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
  {var p=desired+offset*radius;if(Physics.Raycast(p+Vector3.up*1.5f,Vector3.down,out var floor,3,1,QueryTriggerInteraction.Ignore)&&floor.normal.y>.8f){p.y=floor.point.y+.04f;if(!Physics.CheckCapsule(p+Vector3.up*.3f,p+Vector3.up*1.5f,.26f,1,QueryTriggerInteraction.Ignore))return p;}}
  throw new InvalidOperationException("No clear placement near "+desired);
 }
 static void ConfigureLights(GameObject environment,CourtyardSession session)
 {
  var root=new GameObject("PADIK_Lights").transform;var lights=new List<Light>();
  var lamps=environment.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Plafon")).ToArray();
  foreach(var r in lamps){var l=Point(r.name+"_Light",root,r.bounds.center-Vector3.up*.08f,18,8);lights.Add(l);}
  Point("EntryLight",root,new Vector3(-5.6f,2.45f,2.3f),12,4.5f);
  Point("ShopLight",root,new Vector3(8.8f,2.45f,23.6f),18,5);
  var cycle=session.GetComponent<CourtyardDayNight>();cycle.StreetLights=lights.ToArray();cycle.StreetLampBulbs=Array.Empty<Renderer>();
 }
 static Light Point(string name,Transform root,Vector3 pos,float intensity,float range){var l=new GameObject(name).AddComponent<Light>();l.transform.SetParent(root,false);l.transform.position=pos;l.type=LightType.Point;l.intensity=intensity;l.range=range;l.color=new Color(1,.86f,.68f);l.shadows=LightShadows.None;return l;}
 static void Label(string name,Transform parent,Vector3 pos,Quaternion rot,TMP_FontAsset font,string text,Vector2 size,float fontsize)
 {var l=new GameObject(name).AddComponent<TextMeshPro>();l.transform.SetParent(parent,true);l.transform.SetPositionAndRotation(pos,rot);l.font=font;l.text=text;l.fontSize=fontsize;l.alignment=TextAlignmentOptions.Center;l.rectTransform.sizeDelta=size;l.raycastTarget=false;}
}
