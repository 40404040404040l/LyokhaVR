using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
public static class InspectImportedPadik {
 public static object Run() {
  var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/PADIK/PADIK.fbx");var o=Object.Instantiate(asset);
  var rows=o.GetComponentsInChildren<Renderer>().Where(r=>r.name.StartsWith("Door")||r.name.StartsWith("Static_")||r.name.Contains("контейнер")||r.name.Contains("container")||r.name.Contains("Skip")||r.name=="Пол"||r.name=="Боковая секция _ дверь.001"||r.name.Contains("Боковая секция")).Select(r=>new{r.name,pos=r.transform.position.ToString("F3"),min=r.bounds.min.ToString("F3"),max=r.bounds.max.ToString("F3"),materials=r.sharedMaterials.Select(m=>m?AssetDatabase.GetAssetPath(m):"null").ToArray()}).ToArray();Object.DestroyImmediate(o);return rows;
 }
}
