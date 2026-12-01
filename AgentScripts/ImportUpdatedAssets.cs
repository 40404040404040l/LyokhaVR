using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
public static class ImportUpdatedAssets {
 public static object Run() {
  AssetDatabase.Refresh();var report=new List<object>();
  foreach(var folder in new[]{"Assets/_Project/Art/PADIK","Assets/_Project/Art/RealTrash"}) {
   if(!File.Exists(folder+"/materials.json")) continue;
   var data=JObject.Parse(File.ReadAllText(folder+"/materials.json"));
   Directory.CreateDirectory(folder+"/Materials");AssetDatabase.Refresh();
   var mapping=new Dictionary<string,Material>();
   foreach(var row in (JArray)data["materials"]) {
    string name=(string)row["name"];string safe=System.Text.RegularExpressions.Regex.Replace(name,@"[^\p{L}\p{N}_. -]","_");
    string path=folder+"/Materials/"+safe+".mat";
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}mat.name=safe;
    var a=(JArray)row["color"];var color=new Color((float)a[0],(float)a[1],(float)a[2],1);
    string texture=(string)row["texture"];
    mat.SetColor("_BaseColor",!string.IsNullOrEmpty(texture)?Color.white:color);
    mat.SetFloat("_Metallic",(float)row["metallic"]);mat.SetFloat("_Smoothness",Mathf.Clamp01(1-(float)row["roughness"]));
    mat.SetFloat("_Cull",0);mat.doubleSidedGI=true;
    if(!string.IsNullOrEmpty(texture))mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+texture));
    if((bool)row["transparent"]){mat.SetFloat("_Surface",1);mat.SetFloat("_SrcBlend",5);mat.SetFloat("_DstBlend",10);mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;var c=mat.GetColor("_BaseColor");c.a=.25f;mat.SetColor("_BaseColor",c);}
    EditorUtility.SetDirty(mat);mapping[name]=mat;
   }
   foreach(var path in Directory.GetFiles(folder,"*.fbx")) {
    var imp=(ModelImporter)AssetImporter.GetAtPath(path);imp.globalScale=1;imp.isReadable=true;imp.importAnimation=false;imp.importCameras=false;imp.importLights=false;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
    foreach(var pair in mapping)imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),pair.Key),pair.Value);
    imp.SaveAndReimport();var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
    var bounds=new Bounds();bool first=true;foreach(var r in model.GetComponentsInChildren<Renderer>()){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}
    report.Add(new{path,size=bounds.size.ToString("F4"),min=bounds.min.ToString("F3"),max=bounds.max.ToString("F3"),renderers=model.GetComponentsInChildren<Renderer>().Length});
   }
  }
  AssetDatabase.SaveAssets();File.WriteAllText("Verification/PADIK/import-report.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
 }
}
