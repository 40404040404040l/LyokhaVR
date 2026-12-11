Shader "LyokhaVR/Health Feedback"
{
    Properties
    {
        _RedStrength("Red edge opacity", Range(0, 0.5)) = 0
        _BlurStrength("Peripheral blur", Range(0, 1)) = 0
        _Drunkenness("Intoxication", Range(0, 1)) = 0
        _SwayScale("Sway scale", Range(0, 1)) = 1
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
                float _Drunkenness;
                float _SwayScale;
            CBUFFER_END
            half4 ReadColor(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, saturate(uv));
            }
            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                // Screen-space mask is the same for each eye; neither eye samples the other slice.
                float2 p = input.positionCS.xy / _ScaledScreenParams.xy * 2.0 - 1.0;
                float contour = sin(p.x * 17.0 + sin(p.y * 9.0)) * sin(p.y * 15.0 + p.x * 4.0) * 0.065;
                float edge = smoothstep(0.30 + contour, 1.28 + contour, dot(p, p));
                float intoxicatedEdge = _Drunkenness * smoothstep(0.035, 1.10, dot(p, p));
                bool dizzy = intoxicatedEdge > 0.001;
                float phase = _Time.y * 1.85;
                float2 drift = 0;
                if (dizzy)
                {
                    float2 wave = float2(sin(p.y * 4.7 + phase), sin(p.x * 4.1 - phase * 0.82));
                    float2 swirl = float2(-p.y, p.x) * sin(phase * 0.72);
                    drift = (wave * 0.026 + swirl * 0.036) * intoxicatedEdge * _SwayScale;
                    uv += drift;
                }
                half4 color = ReadColor(uv);
                if (dizzy)
                {
                    float2 fringe = p * intoxicatedEdge * _SwayScale * 0.012;
                    color.r = ReadColor(uv + fringe).r;
                    color.b = ReadColor(uv - fringe).b;
                    half3 afterimage = ReadColor(uv - drift * 1.35 + float2(fringe.x, -fringe.y)).rgb;
                    color.rgb = lerp(color.rgb, afterimage, 0.29 * intoxicatedEdge);
                    half luminance = dot(color.rgb, half3(.2126, .7152, .0722));
                    color.rgb = lerp(color.rgb, max(color.rgb + (color.rgb - luminance) * .50, 0), intoxicatedEdge);
                    float tone = 0.5 + 0.5 * sin(phase * 0.60 + p.x * 1.25);
                    color.rgb += lerp(half3(.076, .008, .116), half3(.008, .071, .097), tone) * intoxicatedEdge;
                }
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
