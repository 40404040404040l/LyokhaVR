using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using Unity.XR.CoreUtils;
using LyokhaVR;
public static class FinalizePadikScenes {
 public static object Run(){
 var profile=AssetDatabase.LoadAssetAtPath<PlayerBodyManipulator>("Assets/_Project/Settings/PlayerBody180.asset");if(!profile){profile=ScriptableObject.CreateInstance<PlayerBodyManipulator>();AssetDatabase.CreateAsset(profile,"Assets/_Project/Settings/PlayerBody180.asset");}profile.EyesToCrown=.12f;EditorUtility.SetDirty(profile);
 foreach(var n in new[]{"MainMenuDesktop","CourtyardDesktop","DetentionDesktop","MainMenuVR","CourtyardVR","DetentionVR"}){
  var sc=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+n+".unity");
  foreach(var a in Object.FindObjectsByType<WorldAction>())if(a.Label!=null)a.Label=a.Label.Replace("₽","руб.");foreach(var t in Object.FindObjectsByType<TMPro.TextMeshPro>())if(t.name=="ShopInstructions")t.text=t.text.Replace("₽","руб.");
  var origin=Object.FindAnyObjectByType<XROrigin>();if(origin){origin.CameraYOffset=1.68f;origin.CameraFloorOffsetObject.transform.localPosition=Vector3.up*1.68f;PrefabUtility.RecordPrefabInstancePropertyModifications(origin);PrefabUtility.RecordPrefabInstancePropertyModifications(origin.CameraFloorOffsetObject.transform);
   foreach(var transformer in Object.FindObjectsByType<XRBodyTransformer>()){var so=new SerializedObject(transformer);so.FindProperty("m_ConstrainedBodyManipulatorObject").objectReferenceValue=profile;so.ApplyModifiedPropertiesWithoutUndo();transformer.constrainedBodyManipulator=profile;typeof(UnityEngine.XR.Interaction.Toolkit.Locomotion.XRBodyTransformer).GetField("m_ConstrainedBodyManipulatorObject",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(transformer,profile);EditorUtility.SetDirty(transformer);PrefabUtility.RecordPrefabInstancePropertyModifications(transformer);}}
  foreach(var cc in Object.FindObjectsByType<CharacterController>()){cc.height=1.8f;cc.center=Vector3.up*.9f;PrefabUtility.RecordPrefabInstancePropertyModifications(cc);if(!origin){var camera=cc.GetComponentInChildren<Camera>();if(camera)camera.transform.localPosition=Vector3.up*1.68f;}}
  EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);
 }
 AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/CourtyardVR.unity");return "Six scenes: 1.80m body, 1.68m nominal eyes, tracked VR head clearance";
 }
}
