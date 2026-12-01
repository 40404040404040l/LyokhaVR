using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using LyokhaVR;

public static class SplitSmallDebris
{
    const string Art="Assets/_Project/Art/RestoredTrash/";
    const string Output="Assets/_Project/Art/SeparateDebris/";
    const string Prefabs="Assets/_Project/Prefabs/SeparateDebris/";
    sealed class Part
    {
        public Mesh Source;
        public Transform Transform;
        public int[] Triangles;
        public Bounds Bounds;
        public Material Material;
    }
    static int Root(int[] parent,int i) { while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}return i; }
    static List<Part> Parts(GameObject go)
    {
        var result=new List<Part>();
        foreach(var filter in go.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=filter.sharedMesh;var vertices=mesh.vertices;
            var parent=Enumerable.Range(0,vertices.Length).ToArray();
            var welded=new Dictionary<Vector3Int,int>();
            for(int i=0;i<vertices.Length;i++)
            {
                var p=filter.transform.TransformPoint(vertices[i]);var key=new Vector3Int(Mathf.RoundToInt(p.x*1000000),Mathf.RoundToInt(p.y*1000000),Mathf.RoundToInt(p.z*1000000));
                if(welded.TryGetValue(key,out int previous))parent[Root(parent,i)]=Root(parent,previous);else welded[key]=i;
            }
            var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3){parent[Root(parent,triangles[i])]=Root(parent,triangles[i+1]);parent[Root(parent,triangles[i])]=Root(parent,triangles[i+2]);}
            var groups=new Dictionary<int,List<int>>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                int root=Root(parent,triangles[i]);if(!groups.ContainsKey(root))groups[root]=new List<int>();
                groups[root].Add(triangles[i]);groups[root].Add(triangles[i+1]);groups[root].Add(triangles[i+2]);
            }
            foreach(var g in groups.Values)
            {
                var bounds=new Bounds(filter.transform.TransformPoint(vertices[g[0]]),Vector3.zero);
                foreach(int v in g)bounds.Encapsulate(filter.transform.TransformPoint(vertices[v]));
                result.Add(new Part{Source=mesh,Transform=filter.transform,Triangles=g.ToArray(),Bounds=bounds,Material=filter.GetComponent<Renderer>().sharedMaterial});
            }
        }
        // Combine touching parts of a single butt/cap (filter, paper, ash), preserving separate neighbouring pieces.
        bool changed=true;
        while(changed)
        {
            changed=false;
            for(int i=0;i<result.Count&&!changed;i++)for(int j=i+1;j<result.Count;j++)
            {
                if(result[i].Source!=result[j].Source)continue;
                var b=result[i].Bounds;b.Expand(.0006f);
                if(!b.Intersects(result[j].Bounds))continue;
                result[i].Triangles=result[i].Triangles.Concat(result[j].Triangles).ToArray();result[i].Bounds.Encapsulate(result[j].Bounds);
                result.RemoveAt(j);changed=true;break;
            }
        }
        return result;
    }
    public static object Inspect()
    {
        var reports=new List<object>();
        foreach(string id in new[]{"085","086"})
        {
            string path=Art+"CompleteTrash_"+id+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;importer.SaveAndReimport();
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try {var parts=Parts(go);reports.Add(new{id,count=parts.Count,parts=parts.Select(p=>new{vertices=p.Triangles.Distinct().Count(),size=new[]{p.Bounds.size.x,p.Bounds.size.y,p.Bounds.size.z},center=new[]{p.Bounds.center.x,p.Bounds.center.y,p.Bounds.center.z}}).ToArray()});}
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        return Newtonsoft.Json.JsonConvert.SerializeObject(reports);
    }
    public static object Apply()
    {
        System.IO.Directory.CreateDirectory(Output);System.IO.Directory.CreateDirectory(Prefabs);AssetDatabase.Refresh();
        var reports=new List<object>();
        foreach(string id in new[]{"085","086"})
        {
            string path=Art+"CompleteTrash_"+id+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;importer.SaveAndReimport();
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                var parts=Parts(go);int index=0,triangles=0;
                foreach(var part in parts)
                {
                    string name=(id=="085"?"CigaretteButt_":"BottleCap_")+(index++).ToString("00");
                    int[] used=part.Triangles.Distinct().ToArray();var map=used.Select((v,i)=>new{v,i}).ToDictionary(p=>p.v,p=>p.i);
                    var source=part.Source;var v=source.vertices;var uv=source.uv;var normals=source.normals;
                    var mesh=new Mesh{name=name};mesh.vertices=used.Select(i=>part.Transform.TransformPoint(v[i])-part.Bounds.center).ToArray();
                    if(uv.Length==v.Length)mesh.uv=used.Select(i=>uv[i]).ToArray();
                    if(normals.Length==v.Length)mesh.normals=used.Select(i=>part.Transform.TransformDirection(normals[i])).ToArray();
                    mesh.triangles=part.Triangles.Select(i=>map[i]).ToArray();if(normals.Length!=v.Length)mesh.RecalculateNormals();mesh.RecalculateBounds();if(mesh.uv.Length==mesh.vertexCount)mesh.RecalculateTangents();triangles+=mesh.triangles.Length/3;
                    string meshPath=Output+name+".asset";
                    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                    if(existing){EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,meshPath);
                    var piece=new GameObject(name);piece.layer=6;piece.AddComponent<MeshFilter>().sharedMesh=mesh;piece.AddComponent<MeshRenderer>().sharedMaterial=part.Material;
                    var box=piece.AddComponent<BoxCollider>();box.center=mesh.bounds.center;box.size=Vector3.Max(mesh.bounds.size,Vector3.one*.002f);box.contactOffset=.0005f;
                    var body=piece.AddComponent<Rigidbody>();body.mass=id=="085"?.003f:.006f;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.solverIterations=8;
                    var item=piece.AddComponent<PhysicalRummageItem>();item.RubbishGroup="SmallDebris";item.Valuable=false;item.PreserveAppearance=true;
                    PrefabUtility.SaveAsPrefabAsset(piece,Prefabs+name+".prefab");UnityEngine.Object.DestroyImmediate(piece);
                }
                reports.Add(new{id,pieces=parts.Count,triangles});
            }
            finally {UnityEngine.Object.DestroyImmediate(go);importer.isReadable=false;importer.SaveAndReimport();}
        }
        AssetDatabase.SaveAssets();return Newtonsoft.Json.JsonConvert.SerializeObject(reports);
    }
}
