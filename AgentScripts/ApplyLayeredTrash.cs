using System;using System.Linq;using System.IO;using Newtonsoft.Json.Linq;using UnityEditor;using UnityEngine;using LyokhaVR;
public static class ApplyLayeredTrash {
 public static object Run(){
 const string art="Assets/_Project/Art/RestoredTrash/";AssetDatabase.Refresh();var data=JObject.Parse(File.ReadAllText(art+"surfaces.json"));int count=0;
 foreach(JObject row in data["materials"].Where(x=>((string)x["name"]).EndsWith("_Layered"))){
 string name=(string)row["name"],model=art+name.Replace("_Layered","")+".fbx";
 var texpath=art+(string)row["baseTexture"];var ti=(TextureImporter)AssetImporter.GetAtPath(texpath);ti.sRGBTexture=true;ti.mipmapEnabled=true;ti.filterMode=FilterMode.Trilinear;ti.anisoLevel=4;ti.maxTextureSize=1024;ti.textureCompression=TextureImporterCompression.CompressedHQ;ti.SaveAndReimport();
 var path=art+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",Color.white);m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texpath));m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.15f);m.SetFloat("_Cull",0);m.SetFloat("_ReceiveShadows",0);m.EnableKeyword("_RECEIVE_SHADOWS_OFF");m.SetShaderPassEnabled("ShadowCaster",false);m.enableInstancing=true;
 var mi=(ModelImporter)AssetImporter.GetAtPath(model);mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name),m);mi.importNormals=ModelImporterNormals.Import;mi.importTangents=ModelImporterTangents.CalculateMikk;mi.SaveAndReimport();
 string prefab="Assets/_Project/Prefabs/CompleteTrash/"+name.Replace("_Layered","")+".prefab";var root=PrefabUtility.LoadPrefabContents(prefab);try{foreach(var t in root.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(t.gameObject);var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model));visual.name="RestoredLayeredVisual";visual.transform.SetParent(root.transform,false);foreach(var t in visual.GetComponentsInChildren<Transform>())t.gameObject.layer=6;foreach(var r in visual.GetComponentsInChildren<Renderer>()){r.receiveShadows=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}PrefabUtility.SaveAsPrefabAsset(root,prefab);}finally{PrefabUtility.UnloadPrefabContents(root);}count++;
 }
 AssetDatabase.SaveAssets();return new{cardboard=count};}
}
