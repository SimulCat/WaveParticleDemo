Shader "SimulCat/URP/Crystal Model3D"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _Color("Pos Ion Colour",Color) = (0,.7,1.,1.)
        _ColorN("Neg Ion Colour ",Color) = (1,.7,0,1.)
        
        _LatticePitch("Lattice Pitch", Vector) = (0.1,0.1,0.1,0.1)
        _ArraySpacing("Array Spacing", Vector) = (1.0,1.0,1.0,1.0)
        _DecalScale ("Marker Size", Range(0.03,10)) = 2.5
        _LatticeType("Unit Cell: 0=Simple, 1=Ionic, 2=Face Centred, 3=Body Centred", Integer) = 0
        [MaterialToggle]_OriginAtCorner("Cell origin at Corner", Integer) = 0
        [MaterialToggle]_LimitToBase("Limit to Base Cell", Integer) = 1
        _Scale("Scale Lattice",Float) = 0.25
    }

    SubShader
    {
        Tags {  "Queue"="Transparent" 
                "RenderType"="Transparent" 
                "RenderPipeline"="UniversalPipeline"}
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
				uint id : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 positionHCS : SV_POSITION;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
        
            float4 _BaseMap_ST;
            float4 _Color;
            float4 _ColorN;

            float4 _LatticePitch; // Crystal/Reciprocal Lattice Spacing
            float4 _ArraySpacing; // Initial Quad Mesh Spacing
            float _DecalScale;

            int _LatticeType;
            int _OriginAtCorner; // Display Lattice/Reciprocal 0=normal 1=reciprocal
            int _LimitToBase; // Limit to base cell 0=all cells 1=base cell only
            float _Scale;

            CBUFFER_END

            // Cubic Cell reciprocal lattice points start at corner (all three even)
           int2 checkLatticePoint(int3 idx, int latticeType)
            {
                int cubic = (latticeType < 1 || latticeType > 3);
                int ionic = (latticeType == 1);
                int face = (latticeType == 2);
                int body = (latticeType == 3);
                int maxCell = 3;
                maxCell -= (_OriginAtCorner && ((cubic+ionic) > 0)) ? 2 : 0;
                int withinLimit = (int)((_LimitToBase == 0) || 
                    ((abs(idx.x) + abs(idx.y) + abs(idx.z)) <= maxCell));


                int3 offsetToCorner = (_OriginAtCorner) ? int3(-1,-1,-1) : int3(0,0,0);
                idx += offsetToCorner;

                int sum = (abs(idx.x) & 1) + (abs(idx.y) & 1) + (abs(idx.z) & 1);
                int zero = (sum == 0);
                int one = (sum == 1);
                int two = (sum == 2);
                int three = (sum == 3);
                int isPoint = ionic + cubic + face*(three + one) + body*(zero + three);
                isPoint *= withinLimit;

                int notIon = ((cubic + three + ionic*one) > 0);
                return int2(isPoint, notIon);
            }

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                ZERO_INITIALIZE(Varyings,OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                //uint triangleID = IN.id/3;
                float3 centerOffset;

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

                float3 quadCenterInMesh = IN.positionOS.xyz - vertexOffset;
                
                int3 indices = int3(round(quadCenterInMesh/_ArraySpacing.xyz));
                // Now Scale to lattice
                float3 triCentreInModel = indices * _LatticePitch.xyz;


                float markerScale =  _DecalScale;

                IN.positionOS.xyz = triCentreInModel+vertexOffset;
                triCentreInModel *= _Scale;

                vertexOffset *= markerScale; // Scale the quad corner offset to world, now we billboard

                float4 camModelCentre = float4(triCentreInModel,1.0);
                float4 camVertexOffset = float4(vertexOffset,0.0);
                // Three steps in one line
                //      1) Inner step is to use UNITY_MATRIX_MV to get the camera-oriented coordinate of the centre of the billboard.
                //         Here, the xy coords of the billboarded posisitionHCS are always aligned to the camera XY so...
                //      2) Just add the scaled xy model offset to lock the vertex orientation to the camera view.
                //      3) Transform the result by the Projection matrix (UNITY_MATRIX_P) and we now have the billboarded vertex in clip space.

                OUT.positionHCS = mul(UNITY_MATRIX_P,mul(UNITY_MATRIX_MV, camModelCentre) + camVertexOffset);

                int2 pointType = checkLatticePoint(indices,_LatticeType);
                float4 col = _Color * pointType.y + _ColorN * (1-pointType.y);

                float a = -0.0001 + pointType.x;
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