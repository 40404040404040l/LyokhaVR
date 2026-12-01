using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Newtonsoft.Json.Linq;
using LyokhaVR;
public static class ApplyGrabAndDenseLoot
{
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop play first");
  string folder="Assets/_Project/Prefabs/RealTrash/";
  var data=JObject.Parse(File.ReadAllText("Assets/_Project/Art/RealTrash/materials.json"));
  foreach(var row in (JArray)data["products"])
  {
   string name=(string)row["name"]; if(AssetDatabase.LoadAssetAtPath<GameObject>(folder+name+".prefab"))continue;
   var go=new GameObject(name);var visual=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/RealTrash/"+name+".fbx"),go.transform);
   var bounds=visual.GetComponentsInChildren<Renderer>().Aggregate(new Bounds(go.transform.position,Vector3.zero),(b,r)=>{b.Encapsulate(r.bounds);return b;});
   var col=go.AddComponent<BoxCollider>();col.center=bounds.center;col.size=Vector3.Max(bounds.size,Vector3.one*.008f);col.contactOffset=.001f;
   var rb=go.AddComponent<Rigidbody>();rb.mass=Mathf.Clamp(bounds.size.x*bounds.size.y*bounds.size.z*60,.025f,1.2f);rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.solverIterations=8;rb.solverVelocityIterations=4;
   var item=go.AddComponent<PhysicalRummageItem>();string kind=(string)row["kind"];item.Valuable=kind!="Junk";item.Kind=item.Valuable?(ItemKind)Enum.Parse(typeof(ItemKind),kind):ItemKind.Scrap;item.PreserveAppearance=true;
   foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=6;
   PrefabUtility.SaveAsPrefabAsset(go,folder+name+".prefab");UnityEngine.Object.DestroyImmediate(go);
  }
  var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{folder.TrimEnd('/')}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<PhysicalRummageItem>()).Where(p=>p).ToArray();
  string platePath="Assets/_Project/Art/Generated/ProductInfoBackground.mat";
  var plate=AssetDatabase.LoadAssetAtPath<Material>(platePath);
  if(!plate){plate=new Material(Shader.Find("Universal Render Pipeline/Unlit"));plate.SetColor("_BaseColor",new Color(.018f,.035f,.045f,1));plate.SetFloat("_Cull",0);AssetDatabase.CreateAsset(plate,platePath);}
  var report=new List<object>();
  foreach(string mode in new[]{"Desktop","VR"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Courtyard"+mode+".unity");
   var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();
   foreach(var old in UnityEngine.Object.FindObjectsByType<HingedDoor>())
   {
    if(old.transform==old.Hinge && old.GetComponent<HingeJoint>())continue;
    var hinge=old.Hinge;var leaf=old.gameObject;float limit=Mathf.Abs(old.OpenAngle);
    UnityEngine.Object.DestroyImmediate(old);
    foreach(var grabOld in leaf.GetComponents<XRGrabInteractable>())UnityEngine.Object.DestroyImmediate(grabOld);
    foreach(var jointOld in leaf.GetComponents<HingeJoint>())UnityEngine.Object.DestroyImmediate(jointOld);
    foreach(var rbOld in leaf.GetComponents<Rigidbody>())UnityEngine.Object.DestroyImmediate(rbOld);
    foreach(var action in leaf.GetComponents<WorldAction>())UnityEngine.Object.DestroyImmediate(action);
    foreach(var col in leaf.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(col);
    var colNew=leaf.AddComponent<BoxCollider>();var mesh=leaf.GetComponent<MeshFilter>();colNew.center=mesh.sharedMesh.bounds.center;colNew.size=mesh.sharedMesh.bounds.size*.97f;colNew.contactOffset=.002f;
    var body=hinge.GetComponent<Rigidbody>();body.isKinematic=false;body.useGravity=false;body.mass=8;body.angularDamping=2;body.linearDamping=.2f;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.solverIterations=16;body.solverVelocityIterations=8;body.maxAngularVelocity=3;
    var joint=hinge.gameObject.AddComponent<HingeJoint>();joint.anchor=Vector3.zero;joint.axis=Vector3.up;joint.autoConfigureConnectedAnchor=false;joint.connectedAnchor=hinge.position;joint.useLimits=true;joint.limits=new JointLimits{min=-limit,max=limit,bounciness=0,contactDistance=2};
    var grab=hinge.gameObject.AddComponent<XRGrabInteractable>();grab.movementType=XRBaseInteractable.MovementType.VelocityTracking;grab.trackPosition=false;grab.trackRotation=false;grab.throwOnDetach=false;grab.useDynamicAttach=true;grab.colliders.Clear();grab.colliders.Add(colNew);
    var door=hinge.gameObject.AddComponent<HingedDoor>();door.Hinge=hinge;door.OpenAngle=limit;
   }
   foreach(var physicalDoor in UnityEngine.Object.FindObjectsByType<HingedDoor>())
   {
    var panel=physicalDoor.GetComponentInChildren<BoxCollider>();var size=panel.size;var scale=panel.transform.lossyScale;
    int axis=size.x*scale.x<size.y*scale.y?0:1;if(size.z*scale.z<size[axis]*scale[axis])axis=2;
    size[axis]=.03f/Mathf.Abs(scale[axis]);panel.size=size;
    var mountRegion=panel.bounds;mountRegion.Expand(.20f);
    physicalDoor.MountColliders=UnityEngine.Object.FindObjectsByType<Collider>().Where(c=>c.attachedRigidbody==null && (c.name.StartsWith("\u041f\u0435\u0442\u043b\u044f") || c.name.StartsWith("\u041a\u043e\u0441\u044f\u043a \u0434\u0432\u0435\u0440\u0438")) && mountRegion.Intersects(c.bounds)).ToArray();
   }
   if(!s.PlayerRoot.GetComponent<PlayerDoorPusher>())s.PlayerRoot.gameObject.AddComponent<PlayerDoorPusher>();
   foreach(var p in UnityEngine.Object.FindObjectsByType<ShopShelfProduct>())
   {
    p.InformationBackground=plate;
    foreach(var a in p.GetComponents<WorldAction>())UnityEngine.Object.DestroyImmediate(a);
    var rb=p.GetComponent<Rigidbody>();if(!rb)rb=p.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;rb.useGravity=true;rb.mass=.2f;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
    var item=p.GetComponent<PhysicalRummageItem>();if(!item)item=p.gameObject.AddComponent<PhysicalRummageItem>();item.Demo=s.Demo;item.Valuable=false;item.PreserveAppearance=true;item.Kind=p.Battery?ItemKind.Battery:ItemKind.Food;
    var source=p.transform.Cast<Transform>().FirstOrDefault(t=>t.GetComponent<Renderer>());p.ProductName=p.Battery?"Батарейка":System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(p.name,@"^ShelfProduct_\d+_",""),@"\.\d+$","");
    p.Healing=p.Battery?0:p.ProductName.StartsWith("Вода")?1:p.ProductName.Contains("Шоколад")||p.ProductName.Contains("Печенье")||p.ProductName.Contains("Сок")?2:3;
    p.Price=p.Battery?20:p.Healing==1?15:p.Healing==2?20:30;
    foreach(var t in p.GetComponentsInChildren<Transform>())t.gameObject.layer=6;
   }
   foreach(var bin in UnityEngine.Object.FindObjectsByType<RandomContainerLoot>())
   {
    bin.FindVariants=prefabs.Where(p=>p.Valuable).ToArray();
    bin.DenseJunkVariants=prefabs.Where(p=>!p.Valuable).ToArray();
    bin.FillFloor=bin.UsefulPositions[0].y-.18f;
    bin.FillRim=bin.InteriorCenter.y+bin.InteriorSize.y*.5f-.15f;
   }
   foreach(var label in UnityEngine.Object.FindObjectsByType<TMPro.TextMeshPro>())
    if(label.name=="ShopInstructions")label.text="Возьми товар с полки\nGRIP / ЛКМ — осмотреть\nTRIGGER / E — купить в карман\nЕду используй из инвентаря";
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   report.Add(new{scene=scene.name,doors=UnityEngine.Object.FindObjectsByType<HingedDoor>().Length,food=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().Length,junkVariants=prefabs.Count(p=>!p.Valuable),findKinds=prefabs.Where(p=>p.Valuable).Select(p=>p.Kind.ToString()).Distinct().ToArray()});
  }
  AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenuDesktop.unity");return report;
 }
}
