Shader "/SimulCat/URP/LineLightSaber"
{
/* Render a single volumetric line using an additive shader which does not support changing the color
/// 
/// Based on the Volumetric lines algorithm by Sebastien Hillaire
/// https://web.archive.org/web/20111202022753/http://sebastien.hillaire.free.fr/index.php?option=com_content&view=article&id=57&Itemid=74
/// 
/// Thread in the Unity3D Forum:
/// http://forum.unity3d.com/threads/181618-Volumetric-lines
/// 
/// Unity3D port by Johannes Unterguggenberger
/// johannes.unterguggenberger@gmail.com
/// 
/// Thanks to Michael Probst for support during development.
/// 
/// Thanks for bugfixes and improvements to Unity Forum User "Mistale"
/// http://forum.unity3d.com/members/102350-Mistale
/// 
/// Shader code optimization and cleanup by Lex Darlog (aka DRL)
/// http://forum.unity3d.com/members/lex-drl.67487/
/// 
/// Single Pass Stereo Support by Unity Forum User "Abnormalia_"
/// https://forum.unity.com/members/abnormalia_.356336/ 
///
/// Single pass instanced rendering fix by Niel 
/// */ 
    Properties 
    {
        _BaseMap ("Base (RGB)", 2D) = "white" {}
        _LineWidth ("Line Width", Range(0.01, 100)) = 1.0
        _LineScale ("Line Scale", Float) = 1.0
        _LightSaberFactor ("LightSaberFactor", Range(0.0, 1.0)) = 0.9
        _UvBasedLightSaberFactor("UV-Based Light Saber Calculation (Anti-Aliased)", Float) = 0.0
        _Color ("Main Color", Color) = (1,1,1,1)
        _Intensity("Intensity", Range(0.0,2.0)) = 1.0
    }

    SubShader 
    {
        // batching is forcefully disabled here because the shader simply won't work with it:
        Tags 
        {
            "Queue"="Transparent" 
            "RenderType"="Transparent" 
            "RenderPipeline"="UniversalPipeline"
			"IgnoreProjector"="True"
			"PreviewType"="Plane"
		}
        
        Pass 
        {
            Blend One One
            Cull Off
            Lighting Off
            ZWrite Off
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
                
  
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    
            // Property-variables declarations
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;

            float _LineWidth;
            float _LineScale;
            float4 _Color;
            float _Intensity;
            float _LightSaberFactor;
            float _UvBasedLightSaberFactor;
            CBUFFER_END
        // Vertex shader input attributes
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 otherPosOS : NORMAL; // object-space position of the other end
                half2 uv : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;

                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
    
            // Vertex out/fragment in data:
            struct Varyings
            {
                float4 pos : SV_POSITION;
                half2 uv : TEXCOORD0;

                UNITY_VERTEX_OUTPUT_STEREO
            };
    
            // Vertex shader
            Varyings vert (Attributes IN)
            {
                Varyings OUT;

                UNITY_SETUP_INSTANCE_ID(IN);
                ZERO_INITIALIZE(Varyings, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                // Pass on texture coordinates to fragment shader as they are:
                OUT.uv = IN.uv;
        
                // Transform to homogeneous clip space:
                float4 posHCS = TransformObjectToHClip(IN.positionOS.xyz);
                float4 posOtherHCS = TransformObjectToHClip(IN.otherPosOS.xyz);

                // Scale to properly match Unity's world space units:
                // The `projScale` factor also handles different field of view values, which 
                // used to be handled via FOV_SCALING_OFF in previous versions of this asset.
                // Furthermore, `projScale` handles orthographic projection matrices gracefully.
                float projScale = unity_CameraProjection._m11 * 0.5;
                float scaledLineWidth = _LineWidth * _LineScale * projScale;

                float aspectRatio = unity_CameraProjection._m11 / unity_CameraProjection._m00;
                // The line direction in (aspect-ratio corrected) clip space (and scaled by witdh):
                float2 lineDirProj = normalize(
                    posHCS.xy * aspectRatio / posHCS.w - // screen-space pos of current end
                    posOtherHCS.xy * aspectRatio / posOtherHCS.w // screen-space position of the other end
                ) * sign(posHCS.w) * sign(posOtherHCS.w) * scaledLineWidth;
        
                // Offset for our current positionOS:
                float2 offset =
                    IN.texcoord1.x * lineDirProj +
                    IN.texcoord1.y * float2(lineDirProj.y, -lineDirProj.x);

                // Apply (aspect-ratio corrected) offset
                posHCS.x += offset.x / aspectRatio;
                posHCS.y += offset.y;
                OUT.pos = posHCS;

                return OUT;
            }
    
            // Fragment shader
            half4 frag(Varyings IN) : SV_Target
            {
                half4 tx = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);

            #ifdef LIGHT_SABER_MODE_ON
                if (_UvBasedLightSaberFactor > 0.999) 
                {
                    float2 uv2 = IN.uv * 2.0 - 1.0;
                    float c = sqrt(uv2[0] * uv2[0] + uv2[1] * uv2[1]);
                    tx = lerp(tx * _Color, float4(1.0, 1.0, 1.0, tx.a), clamp((1.02 - c - _LightSaberFactor) * 100.0, 0, 1));
                }
                else 
                {
                    tx = tx.a > _LightSaberFactor ? float4(1.0, 1.0, 1.0, tx.a) : tx * _Color;
                }
                return tx * (_Intensity * _Color.a);
            #else
                return (tx * _Color) * _Intensity;
            #endif
            }
            ENDHLSL
        }
    }
}