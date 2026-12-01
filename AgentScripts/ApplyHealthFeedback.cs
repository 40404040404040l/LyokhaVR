using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using LyokhaVR;

public static class ApplyHealthFeedback
{
    public static object Apply()
    {
        if (EditorApplication.isPlaying) throw new Exception("Stop Play first.");
        var shader=Shader.Find("LyokhaVR/Health Feedback");
        if (!shader) throw new Exception("Health shader has not imported.");
        Directory.CreateDirectory("Assets/_Project/Resources");AssetDatabase.Refresh();
        const string materialPath="Assets/_Project/Resources/HealthFeedback.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}
        material.shader=shader;material.SetFloat("_RedStrength",0);material.SetFloat("_BlurStrength",0);EditorUtility.SetDirty(material);
        foreach(string path in new[]{"Assets/Settings/PC_Renderer.asset","Assets/Settings/Mobile_Renderer.asset"})
        {
            var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            var feature=data.rendererFeatures.OfType<HealthFeedbackRendererFeature>().FirstOrDefault();
            if(!feature)
            {
                feature=ScriptableObject.CreateInstance<HealthFeedbackRendererFeature>();feature.name="Player health feedback";
                AssetDatabase.AddObjectToAsset(feature,data);data.rendererFeatures.Add(feature);
            }
            feature.passMaterial=material;feature.fetchColorBuffer=true;feature.requirements=ScriptableRenderPassInput.None;
            feature.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
            feature.bindDepthStencilAttachment=false;feature.SetActive(true);feature.Create();
            EditorUtility.SetDirty(feature);data.SetDirty();EditorUtility.SetDirty(data);
        }
        AssetDatabase.SaveAssets();
        return new{shader=shader.name,shaderSupported=shader.isSupported,renderers=2,material=materialPath};
    }
}
