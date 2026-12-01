using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using LyokhaVR;
public static class ApplyEntryStart
{
 const string Scenes="Assets/_Project/Scenes/";
 public static object Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
  var results=new System.Collections.Generic.List<object>();
  foreach(var mode in new[]{"Desktop","VR"})
  {
   var source=EditorSceneManager.OpenScene(Scenes+"Courtyard"+mode+".unity");
   var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();
   var bed=UnityEngine.Object.FindObjectsByType<Renderer>().Single(r=>r.name=="Old abandoned bed.001");
   foreach(var old in session.FindObjects.Where(i=>i&&i.FixedKind).ToArray())UnityEngine.Object.DestroyImmediate(old.gameObject);
   session.FindObjects=session.FindObjects.Where(i=>i).ToArray();
   var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CompleteTrash/CompleteTrash_106.prefab");
   var wallet=(GameObject)PrefabUtility.InstantiatePrefab(prefab);wallet.name="StartupWalletOnBed";
   wallet.transform.rotation=Quaternion.Euler(0,20,0);
   var item=wallet.GetComponent<PhysicalRummageItem>();item.Kind=ItemKind.Wallet;item.FixedKind=true;item.Valuable=true;item.PreserveAppearance=true;item.Demo=session.Demo;
   var target=bed.bounds.center+new Vector3(.30f,0,.15f);
   wallet.transform.position=new Vector3(target.x,bed.bounds.max.y+.025f,target.z);
   Physics.SyncTransforms();var box=wallet.GetComponent<Collider>();wallet.transform.position+=Vector3.up*(bed.bounds.max.y+.025f-box.bounds.min.y);
   session.FindObjects=session.FindObjects.Concat(new[]{item}).ToArray();
   EditorSceneManager.MarkSceneDirty(source);EditorSceneManager.SaveScene(source);
   var spawn=session.PlayerRoot.position;var rotation=session.PlayerRoot.rotation;
   var levelRoots=source.GetRootGameObjects().Where(r=>new[]{"PADIK_Courtyard","CourtyardGround","PADIK_Lights","DaylightVolume","Daylight"}.Contains(r.name)).ToArray();
   var main=EditorSceneManager.OpenScene(Scenes+"MainMenu"+mode+".unity",OpenSceneMode.Additive);SceneManager.SetActiveScene(main);
   var room=main.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DetentionRoom>(true)).Single();
   foreach(var root in main.GetRootGameObjects().Where(r=>r.name=="Supplied_Avtozak_Interior"||r.name=="CabinCollisions"||r.name.StartsWith("CabinCeilingLight")||r.name.StartsWith("MainMenu_PADIK")||r.name=="MainMenu_CourtyardGround"||r.name=="MainMenu_Daylight"||r.name=="MainMenu_DaylightVolume").ToArray())UnityEngine.Object.DestroyImmediate(root);
   foreach(var root in levelRoots)
   {
    var copy=UnityEngine.Object.Instantiate(root);copy.name="MainMenu_"+root.name;
    foreach(var script in copy.GetComponentsInChildren<MonoBehaviour>(true).Where(s=>s&&((s.GetType().Namespace??"").StartsWith("LyokhaVR")||(s.GetType().Namespace??"").StartsWith("UnityEngine.XR.Interaction"))).OrderBy(s=>(s.GetType().Namespace??"").StartsWith("LyokhaVR")?0:1).ToArray())UnityEngine.Object.DestroyImmediate(script);
    foreach(var body in copy.GetComponentsInChildren<Rigidbody>(true)){body.isKinematic=true;body.useGravity=false;}
    if(root.name=="Daylight"){var sun=copy.GetComponent<Light>();sun.intensity=.05f;sun.shadows=LightShadows.None;}
   }
   room.PlayerRoot.SetPositionAndRotation(spawn,rotation);
   // The start menu is in the actual entrance, at the same pose as a new game.
   var anchor=room.MenuAnchor;if(!anchor){anchor=new GameObject("RoomMenuAnchor").transform;anchor.SetParent(room.transform,false);room.MenuAnchor=anchor;}
   var eye=spawn+Vector3.up*1.68f;var position=eye+rotation*Vector3.forward*.60f-Vector3.up*.20f;
   anchor.SetPositionAndRotation(position,Quaternion.LookRotation(position-eye,Vector3.up));
   RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.18f,.21f,.27f);RenderSettings.fog=false;RenderSettings.reflectionIntensity=.08f;
   EditorSceneManager.MarkSceneDirty(main);EditorSceneManager.SaveScene(main);
   results.Add(new{mode,spawn=spawn.ToString(),wallet=wallet.transform.position.ToString(),bed=bed.bounds.center.ToString(),menu=anchor.position.ToString()});
   EditorSceneManager.CloseScene(source,true);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(Scenes+"MainMenuDesktop.unity");return results;
 }
}
