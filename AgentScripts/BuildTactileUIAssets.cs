using System;
using System.IO;
using UnityEngine;
using UnityEditor;
public static class BuildTactileUIAssets
{
 const string Root="Assets/_Project/Resources/TactileUI";
 public static object Build()
 {
  Directory.CreateDirectory(Root);
  foreach(var name in new[]{"Metal","Fabric","Paper"})
  {
   const int n=256;var t=new Texture2D(n,n,TextureFormat.RGB24,false);var pixels=new Color[n*n];var random=new System.Random(413+name.Length);
   for(int y=0;y<n;y++)for(int x=0;x<n;x++)
   {
    float a=(float)random.NextDouble();float v=name=="Fabric"?.78f+.08f*((x%4<2?1:0)+(y%4<2?1:0))+.06f*a:name=="Paper"?.88f+.10f*a:.82f+.09f*a+.04f*Mathf.Sin(y*2.9f);
    if(name=="Metal"&&a>.998f)v=.42f;
    pixels[y*n+x]=new Color(v,v,v);
   }
   t.SetPixels(pixels);t.Apply();File.WriteAllBytes(Root+"/"+name+".png",t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
  }
  AssetDatabase.Refresh();
  foreach(var name in new[]{"Metal","Fabric","Paper"})
  {var i=(TextureImporter)AssetImporter.GetAtPath(Root+"/"+name+".png");i.wrapMode=TextureWrapMode.Repeat;i.filterMode=FilterMode.Bilinear;i.mipmapEnabled=true;i.maxTextureSize=256;i.SaveAndReimport();}
  Make("CaseOlive",new Color(.34f,.36f,.22f),"Metal");Make("TerminalMetal",new Color(.29f,.34f,.29f),"Metal");
  Make("Fabric",new Color(.28f,.25f,.16f),"Fabric");Make("Rubber",new Color(.07f,.085f,.07f),null);
  Make("Paper",new Color(.83f,.79f,.62f),"Paper");Make("Key",Color.white,"Paper");
  Make("Screw",new Color(.42f,.41f,.34f),"Metal");Make("Rust",new Color(.32f,.17f,.075f),"Metal");
  Make("Screen",new Color(.025f,.055f,.037f),null,true);Make("Glow",Color.white,null,true);Make("WarmGlow",new Color(1,.72f,.30f),null,true);
  // Short original mechanical switch click; no external sound assets.
  const int rate=22050,count=1800;using(var file=new BinaryWriter(File.Create(Root+"/KeyClick.wav")))
  {
   file.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));file.Write(36+count*2);file.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
   file.Write(16);file.Write((short)1);file.Write((short)1);file.Write(rate);file.Write(rate*2);file.Write((short)2);file.Write((short)16);
   file.Write(System.Text.Encoding.ASCII.GetBytes("data"));file.Write(count*2);var random=new System.Random(56);
   for(int i=0;i<count;i++){float t=(float)i/rate;float envelope=Mathf.Exp(-t*90);float s=((float)random.NextDouble()*2-1)*.65f+Mathf.Sin(t*2*Mathf.PI*780)*.35f;file.Write((short)(Mathf.Clamp(s*envelope,-1,1)*22000));}
  }
  AssetDatabase.Refresh();var audio=(AudioImporter)AssetImporter.GetAtPath(Root+"/KeyClick.wav");audio.forceToMono=true;audio.SaveAndReimport();AssetDatabase.SaveAssets();return new{materials=11,textures=3,audio="Original mechanical click"};
 }
 static void Make(string name,Color color,string texture,bool unlit=false)
 {
  var path=Root+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Simple Lit"));AssetDatabase.CreateAsset(m,path);}
  m.SetColor("_BaseColor",color);if(texture!=null)m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"/"+texture+".png"));
  if(!unlit){m.SetColor("_SpecColor",new Color(.045f,.045f,.035f));m.SetFloat("_Smoothness",.12f);m.SetColor("_EmissionColor",color*(name=="Paper"?.35f:.07f));m.EnableKeyword("_EMISSION");}
  if(name=="Key"||name=="Paper")m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.BakedEmissive;
  EditorUtility.SetDirty(m);
 }
}
