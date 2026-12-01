using UnityEngine.Rendering.Universal;

namespace LyokhaVR
{
    /// <summary>URP owns the XR-safe color copy and Render Graph pass. Only the player's camera opts in.</summary>
    public sealed class HealthFeedbackRendererFeature : FullScreenPassRendererFeature
    {
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!renderingData.cameraData.camera.TryGetComponent<PlayerHealthFeedback>(out var feedback)
                || !feedback.isActiveAndEnabled || !feedback.HasEffect) return;
            // Bind the session's material without modifying the renderer asset's authored reference.
            var authored = passMaterial;
            passMaterial = feedback.EffectMaterial;
            try { base.AddRenderPasses(renderer, ref renderingData); }
            finally { passMaterial = authored; }
        }
    }
}
