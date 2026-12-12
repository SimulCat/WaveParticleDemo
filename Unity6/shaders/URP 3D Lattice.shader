Shader "Murpheus/URP/Crystal Lattice3D"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _ColourMap("Colour Map", 2D ) = "black" {}
        _LatticePitch("Lattice Pitch", Vector) = (0.1,0.1,0.1,0.1)
        _ArraySpacing("Array Spacing", Vector) = (1.0,1.0,1.0,1.0)
        _DecalScale ("Marker Size", Range(0.03,10)) = 2.5
        _BeamVector ("Beam Vector", Vector) = (1,0,0,0)
        _MaxMinP("Max / Min Momentum", Vector) = (1,0,0,0)
        _LatticeType("Cell Type 0=Simple, 1=Ionic, 2=Face Centred, 3=Body Centred", Integer) = 0
        [MaterialToggle]_OriginAtCorner("Show as Reciprocal",Integer) = 1
        [MaterialToggle]_HighlightEwald("Highlight Ewald Sphere",Integer) = 1
        _Scale("Scale Lattice",Float) = 0.2
    }

    SubShader
    {
        Tags { 
            "Queue"="Transparent" 
            "RenderType"="Transparent" 
            "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            //#include "./include/spectrum_zucconi.hlsl"

            // slightly shorter version for when the scale can be assumed to be uniform all directions.
            //#define ObjectScale length(unity_ObjectToWorld._m00_m10_m20)
            /*
            #define ObjectScaleVec float3( \
                length(unity_ObjectToWorld._m00_m10_m20),\
                length(unity_ObjectToWorld._m01_m11_m21),\
                length(unity_ObjectToWorld._m02_m12_m22))
            */
            struct Attributes
            {
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
				uint id             : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 color        : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;

            sampler2D _ColourMap;

            float4 _LatticePitch; // Crystal/Reciprocal Lattice Spacing
            float4 _ArraySpacing; // Initial Quad Mesh Spacing

            float4 _BeamVector;
            float _DecalScale;
            float4 _MaxMinP;
            int _LatticeType;
            int _HighlightEwald;
            int _OriginAtCorner;
            float _Scale;
            CBUFFER_END


            // Cubic Cell reciprocal lattice points start at corner (all three even)
            int isLatticePoint(int3 idx)
            {
                int isCentre = (idx.x == 0 && idx.y == 0 && idx.z == 0);
                idx += (_OriginAtCorner != 0) ? int3 (-1,-1,-1) : int3(0,0,0);
                int sum = (abs(idx.x) & 1) + (abs(idx.y) & 1) + (abs(idx.z) & 1);

                int ionic = (_LatticeType == 1);
                int cubic = (_LatticeType < 1 || _LatticeType > 3);
                int face = (_LatticeType == 2);
                int body = (_LatticeType == 3);
                int zero = (sum == 0);
                int one = (sum == 1);
                int three = (sum == 3);
                return ionic + cubic + face*(three + one) + body*(three + zero);
            }

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                ZERO_INITIALIZE(Varyings,OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 centerOffset;
                // Calculate the object space offset of the triangle centre from the vertex position
                switch(IN.id%3)
                {
                    case 2:
                        centerOffset = float3(0,0.57735027,0); 
                        break;
                    case 1:
                        centerOffset = float3(-.5,-0.288675135,0);
                        break;
                    default:
                        centerOffset = float3(0.5,-0.288675135,0);
                        break;
                }

                float3 vertexOffset = centerOffset*_ArraySpacing.xyz;

                float3 triCentreInMesh = IN.positionOS.xyz - vertexOffset;
                
                // Get lattice point indices
                int3 indices = int3(round(triCentreInMesh/_ArraySpacing.xyz));
                // Now Scale to lattice
                float3 triCentreInModel = indices * _LatticePitch.xyz;


                float reactionImpulse = length(triCentreInModel);
                float validP = -1. + 2.*(int)(reactionImpulse <= _MaxMinP.x*2.05); // 2.25 to add a smidgen more than 2

                // Now project the X-Ray beam with respect to the lattice point
                float3 normReflect = normalize(reactionImpulse > 0.00001 ? triCentreInModel : _BeamVector.xyz);
                // Check relationship to beam vector (Cosine of lattice vector vs beam)
                float cosineBeamDirection = -dot(normReflect, _BeamVector.xyz);
                float projectedBeamMaxP = _MaxMinP.x*cosineBeamDirection;
                float reactionHalf = reactionImpulse *0.5;
                int inBeam = projectedBeamMaxP >= reactionHalf;
                float specFrac = inBeam * (reactionHalf-_MaxMinP.y)/(_MaxMinP.x-_MaxMinP.y); 
                float markerScale =  (inBeam*(0.5*_HighlightEwald + 0.5) + .5)*_DecalScale;
                float4 colSample = tex2Dlod(_ColourMap,float4(specFrac,0.5,0,0));

                float4 col = inBeam ? colSample : float4(0.35,0.35,0.35, 0.3);
                IN.positionOS.xyz =triCentreInModel+vertexOffset;
                triCentreInModel *= _Scale;

                vertexOffset *= markerScale; // Scale the quad corner offset to world, now we billboard

                //float objScale = ObjectScale;
                float4 camModelCentre = float4((triCentreInModel),1.0);
                float4 camVertexOffset = float4(vertexOffset,0.0);
                // Three steps in one line
                //      1) Inner step is to use UNITY_MATRIX_MV to get the camera-oriented coordinate of the centre of the billboard.
                //         Here, the xy coords of the billboarded vertex are always aligned to the camera XY so...
                //      2) Just add the scaled xy model offset to lock the vertex orientation to the camera view.
                //      3) Transform the result by the Projection matrix (UNITY_MATRIX_P) and we now have the billboarded vertex in clip space.

                OUT.positionHCS = mul(UNITY_MATRIX_P,mul(UNITY_MATRIX_MV, camModelCentre) + camVertexOffset);

                float a = -0.001 + isLatticePoint(indices);
                a *= validP;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.color = float4(col.xyz,1)*a;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                // sample the texture
                half4 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                col.rgb *= IN.color.rgb;
                col.a *= IN.color.a;
                if(col.a < 0)
                {
					clip(-1);
					col = 0;
				}
                return col;
            }
            ENDHLSL
        }
    }
}
