using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LyokhaVR;
public static class PreserveMedicalSupplies
{
 public static object Run()
 {
  const string path="Assets/_Project/Prefabs/MedicalKit.prefab";
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  if(!prefab)
  {
   var red=Mat("MedicalCaseRed",new Color(.65f,.035f,.035f));var white=Mat("MedicalCaseCross",new Color(.95f,.94f,.87f));var black=Mat("MedicalCaseHandle",new Color(.055f,.06f,.065f));
   var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="MedicalKit";go.transform.localScale=Vector3.one;
   var mesh=Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);mesh.name="MedicalKitCase";var verts=mesh.vertices;for(int i=0;i<verts.Length;i++)verts[i]=Vector3.Scale(verts[i],new Vector3(.22f,.14f,.08f));mesh.vertices=verts;mesh.RecalculateBounds();
   AssetDatabase.CreateAsset(mesh,"Assets/_Project/Art/Generated/MedicalKitCase.asset");go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=red;go.GetComponent<BoxCollider>().size=new Vector3(.22f,.18f,.08f);
   foreach(float side in new[]{-1f,1f}){Part("CrossHorizontal",go.transform,new Vector3(0,0,side*.041f),new Vector3(.08f,.02f,.003f),white);Part("CrossVertical",go.transform,new Vector3(0,0,side*.041f),new Vector3(.02f,.08f,.003f),white);}
   Part("HandleTop",go.transform,new Vector3(0,.104f,0),new Vector3(.10f,.012f,.025f),black);foreach(float side in new[]{-1f,1f})Part("HandleSide",go.transform,new Vector3(side*.045f,.084f,0),new Vector3(.012f,.04f,.025f),black);
   var body=go.AddComponent<Rigidbody>();body.mass=.35f;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   var item=go.AddComponent<PhysicalRummageItem>();item.Kind=ItemKind.Medkit;item.Valuable=true;item.PreserveAppearance=true;foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=6;
   prefab=PrefabUtility.SaveAsPrefabAsset(go,path);Object.DestroyImmediate(go);
  }
  foreach(var sceneName in new[]{"CourtyardDesktop","CourtyardVR"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/"+sceneName+".unity");var s=Object.FindAnyObjectByType<CourtyardSession>();
   foreach(var old in Object.FindObjectsByType<PhysicalRummageItem>().Where(i=>i.Kind==ItemKind.Medkit))Object.DestroyImmediate(old.gameObject);
   var kits=new[]{new Vector3(-6.2f,.20f,3.1f),new Vector3(9.3f,.20f,18.8f),new Vector3(6.5f,.20f,28.5f)}.Select(p=>{var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.name="MedicalSupply";go.transform.position=p;var item=go.GetComponent<PhysicalRummageItem>();item.Demo=s.Demo;return item;}).ToArray();
   s.FindObjects=s.FindObjects.Where(i=>i).Concat(kits).ToArray();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenuDesktop.unity");return new{preservedMedkits=3,trashPlaceholders=0};
 }
 static Material Mat(string name,Color color){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",.35f);AssetDatabase.CreateAsset(m,"Assets/_Project/Art/Generated/"+name+".mat");return m;}
 static void Part(string name,Transform parent,Vector3 pos,Vector3 scale,Material material){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=material;Object.DestroyImmediate(o.GetComponent<Collider>());}
}
