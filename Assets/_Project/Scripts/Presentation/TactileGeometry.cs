using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace LyokhaVR
{
    /// <summary>Small reusable beveled meshes and shared materials for physical UI.</summary>
    public static class TactileGeometry
    {
        static Mesh box;
        public static Material Material(string name)
        {
            var material=Resources.Load<Material>("TactileUI/"+name);
            // Explicitly enable the local variant when constructing backlit keys at runtime.
            if(material&&(name=="Key"||name=="Paper"))material.EnableKeyword("_EMISSION");
            return material;
        }
        public static Mesh BoxMesh
        {
            get
            {
                if (box) return box;
                var vertices = new List<Vector3>(); var triangles = new List<int>(); var uv = new List<Vector2>();
                var points = new[] { new Vector2(-.44f,-.5f), new Vector2(.44f,-.5f), new Vector2(.5f,-.44f), new Vector2(.5f,.44f),
                    new Vector2(.44f,.5f),new Vector2(-.44f,.5f),new Vector2(-.5f,.44f),new Vector2(-.5f,-.44f) };
                for (int ring = 0; ring < 4; ring++)
                    foreach (var p in points) { var a = p * (ring == 0 || ring == 3 ? .93f : 1); vertices.Add(new Vector3(a.x,a.y,ring == 0 ? -.5f : ring == 1 ? -.40f : ring == 2 ? .40f : .5f)); uv.Add(p + Vector2.one * .5f); }
                for (int ring = 0; ring < 3; ring++) for (int i = 0; i < 8; i++)
                { int a = ring * 8 + i, b = ring * 8 + (i+1)%8; triangles.AddRange(new[] {a,b,b+8,a,b+8,a+8}); }
                for (int i = 1; i < 7; i++) { triangles.AddRange(new[] {0,i+1,i}); triangles.AddRange(new[] {24,24+i,25+i}); }
                box = new Mesh { name = "Beveled tactile housing" }; box.SetVertices(vertices); box.SetUVs(0,uv); box.SetTriangles(triangles,0); box.RecalculateNormals(); box.RecalculateBounds();
                return box;
            }
        }
        public static MeshRenderer Part(string name, Transform parent, Vector3 position, Vector3 size, string material)
        {
            var go = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer)); go.layer = 2; go.transform.SetParent(parent,false);
            go.transform.localPosition = position; go.transform.localScale = size;
            go.GetComponent<MeshFilter>().sharedMesh = BoxMesh;
            var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = Material(material);
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; return renderer;
        }
        public static void Tint(Renderer renderer, Color color, MaterialPropertyBlock block)
        { block.SetColor("_BaseColor",color); renderer.SetPropertyBlock(block); }

        // Decorative bolts, seams and scratches share just a few draw calls per panel.
        public static void Combine(Transform parent)
        {
            foreach (var group in parent.GetComponentsInChildren<MeshFilter>().GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial).ToArray())
            {
                var originals = group.ToArray(); var mesh = new Mesh { name = "Batched tactile trim" };
                mesh.CombineMeshes(originals.Select(f=>new CombineInstance { mesh=f.sharedMesh,transform=parent.worldToLocalMatrix*f.transform.localToWorldMatrix }).ToArray());
                var go = new GameObject("Trim_" + group.Key.name,typeof(MeshFilter),typeof(MeshRenderer));go.layer=2;go.transform.SetParent(parent,false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=group.Key;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                foreach(var original in originals) { original.gameObject.SetActive(false); Object.Destroy(original.gameObject); }
            }
        }
    }
}
