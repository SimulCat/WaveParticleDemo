#ifndef VOL_LINE_SINGLE_LINE_SHADER_INC
#define VOL_LINE_SINGLE_LINE_SHADER_INC
    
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
#ifdef LIGHT_SABER_MODE_ON
    float _LightSaberFactor;
    int _UvBasedLightSaberFactor;
#endif
    CBUFFER_END
    // Vertex shader input attributes
    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 otherPosOS : NORMAL; // object-space position of the other end
        half2 texcoord : TEXCOORD0;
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
        OUT.uv = IN.texcoord;
        
        // Transform to homogeneous clip space:
        float4 csPos = TransformObjectToHClip(IN.positionOS.xyz);
        float4 csPos_other = TransformObjectToHClip(IN.otherPosOS.xyz);

        // Scale to properly match Unity's world space units:
        // The `projScale` factor also handles different field of view values, which 
        // used to be handled via FOV_SCALING_OFF in previous versions of this asset.
        // Furthermore, `projScale` handles orthographic projection matrices gracefully.
        float projScale = unity_CameraProjection._m11 * 0.5;
        float scaledLineWidth = _LineWidth * _LineScale * projScale;

        float aspectRatio = unity_CameraProjection._m11 / unity_CameraProjection._m00;
        // The line direction in (aspect-ratio corrected) clip space (and scaled by witdh):
        float2 lineDirProj = normalize(
            csPos.xy * aspectRatio / csPos.w - // screen-space pos of current end
            csPos_other.xy * aspectRatio / csPos_other.w // screen-space position of the other end
        ) * sign(csPos.w) * sign(csPos_other.w) * scaledLineWidth;
        
        // Offset for our current positionOS:
        float2 offset =
            IN.texcoord1.x * lineDirProj +
            IN.texcoord1.y * float2(lineDirProj.y, -lineDirProj.x);

        // Apply (aspect-ratio corrected) offset
        csPos.x += offset.x / aspectRatio;
        csPos.y += offset.y;
        OUT.pos = csPos;

        return OUT;
    }
    
    // Fragment shader
    half4 frag(Varyings IN) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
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
    
#endif
