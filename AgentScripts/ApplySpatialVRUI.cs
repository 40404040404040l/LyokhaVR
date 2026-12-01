using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using LyokhaVR;
public static class ApplySpatialVRUI
{
 public static object Apply()
 {
  var original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
  var results=new System.Collections.Generic.List<object>();
  foreach(var name in new[]{"CourtyardDesktop","CourtyardVR"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+name+".unity");
   var s=Object.FindAnyObjectByType<CourtyardSession>();
   var anchor=s.SalePoint.Find("TradePanelAnchor");
   if(!anchor){anchor=new GameObject("TradePanelAnchor").transform;anchor.SetParent(s.SalePoint,false);}
   anchor.localPosition=new Vector3(0,1.5f,.42f);anchor.localRotation=Quaternion.Euler(0,180,0);anchor.localScale=Vector3.one;
   s.TradePanelAnchor=anchor;
   var sign=s.SalePoint.GetComponentInChildren<TMPro.TextMeshPro>();
   if(sign){sign.text="ПРИЁМ НАХОДОК\n"+(s.Demo.VRMode?"X — открыть приём":"I / Tab — открыть приём");sign.transform.localPosition=new Vector3(0,2.1f,.43f);sign.rectTransform.sizeDelta=new Vector2(1.8f,.3f);sign.fontSize=.48f;}
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
   results.Add(new{name,anchor=anchor.position.ToString(),rotation=anchor.eulerAngles.ToString()});
  }
  foreach(var name in new[]{"MainMenuDesktop","MainMenuVR","DetentionDesktop","DetentionVR"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+name+".unity");
   var room=Object.FindAnyObjectByType<DetentionRoom>();
   var anchor=room.transform.Find("RoomMenuAnchor");
   if(!anchor){anchor=new GameObject("RoomMenuAnchor").transform;anchor.SetParent(room.transform,false);}
   var position=room.IsMainMenu
    ? room.PlayerRoot.position+room.PlayerRoot.forward*.60f+Vector3.up*1.48f
    : new Vector3(0,1.35f,.04f);
   anchor.SetPositionAndRotation(position,Quaternion.LookRotation(position-room.View.transform.position,Vector3.up));room.MenuAnchor=anchor;
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  }
  if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);
  return results;
 }
}
