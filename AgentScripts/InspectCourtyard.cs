using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LyokhaVR;
public static class InspectCourtyard {
 public static object Run() {
  var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/CourtyardDesktop.unity");
  var s=Object.FindAnyObjectByType<CourtyardSession>();
  var data=new { roots=scene.GetRootGameObjects().Select(g=>new {g.name,pos=g.transform.position.ToString("F3"),scale=g.transform.localScale.ToString("F3"),children=g.transform.childCount,components=g.GetComponents<Component>().Select(c=>c.GetType().Name).ToArray()}),player=s.PlayerRoot.name,eye=s.View.transform.localPosition.ToString("F3"),containers=Object.FindObjectsByType<RandomContainerLoot>().Select(c=>new{c.name,pos=c.transform.position.ToString("F3")}), height=s.PlayerRoot.GetComponent<CharacterController>().height };
  File.WriteAllText("Verification/PADIK/original-scene.json",Newtonsoft.Json.JsonConvert.SerializeObject(data,Newtonsoft.Json.Formatting.Indented));return data;
 }
}
