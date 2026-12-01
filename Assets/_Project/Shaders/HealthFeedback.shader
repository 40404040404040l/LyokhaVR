Shader "LyokhaVR/Health Feedback"
{
    Properties
    {
        _RedStrength("Red edge opacity", Range(0, 0.5)) = 0
        _BlurStrength("Peripheral blur", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "HealthFeedback"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ STEREO_INSTANCING_ON STEREO_MULTIVIEW_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _RedStrength;
                float _BlurStrength;
            CBUFFER_END
            half4 ReadColor(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                half4 color = ReadColor(uv);
                // Screen-space mask is the same for each eye; neither eye samples the other slice.
                float2 p = input.positionCS.xy / _ScaledScreenParams.xy * 2.0 - 1.0;
                float contour = sin(p.x * 17.0 + sin(p.y * 9.0)) * sin(p.y * 15.0 + p.x * 4.0) * 0.065;
                float edge = smoothstep(0.30 + contour, 1.28 + contour, dot(p, p));
                if (_BlurStrength > 0.001 && edge > 0.001)
                {
                    float2 stepUV = float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1.0) * 0.003;
                    half3 blur = color.rgb * 4.0;
                    blur += (ReadColor(uv + float2(stepUV.x, 0)).rgb + ReadColor(uv - float2(stepUV.x, 0)).rgb
                           + ReadColor(uv + float2(0, stepUV.y)).rgb + ReadColor(uv - float2(0, stepUV.y)).rgb) * 2.0;
                    blur += ReadColor(uv + stepUV).rgb + ReadColor(uv - stepUV).rgb
                          + ReadColor(uv + float2(stepUV.x, -stepUV.y)).rgb + ReadColor(uv + float2(-stepUV.x, stepUV.y)).rgb;
                    color.rgb = lerp(color.rgb, blur / 16.0, edge * _BlurStrength);
                }
                half3 blood = half3(0.43, 0.012, 0.022) * (0.82 + contour);
                color.rgb = lerp(color.rgb, blood, saturate(edge * _RedStrength));
                return color;
            }
            ENDHLSL
        }
    }
}
