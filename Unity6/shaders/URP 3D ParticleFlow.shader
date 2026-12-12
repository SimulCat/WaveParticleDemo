Shader "Murpheus/URP/Quantum 3D Particle Scattering"
{
    /* This shader is a URP version of the 3D Particle Scattering shader. It is used to render the quantum scattering particles in the scene. 
    */
    Properties
    {
        _BaseMap ("Particle Texture", 2D) = "white" {}
        _Color("Particle Colour", color) = (1, 1, 1, 1)
        _ColourMap("Colour Map", 2D ) = "black" {}
        _Visibility("Visibility",Range(0.0,1.0)) = 1.0

        // Horizontal Scattering Momentum Frequency Distribution
        _MomentumMap("Momentum X Map", 2D ) = "black" {}
        _MapMaxP("Map max X momentum", float ) = 1

        // Vertical Scattering Momentum Frequency Distribution
        _MomentumMapY("Momentum Map Vertical", 2D ) = "black" {}
        _MapMaxPy("Map max Y momentum", float ) = 1

        _SlitWidth("Slit Width", float) = 0.05
        _SlitHeight("Slit Height", float) = 0.05

        _SlitCount("Num Slits",Integer) = 2
        _RowCount("Num Rows",Integer) = 1

        _SlitPitch("Slit Pitch",float) = 0.3
        _RowPitch("Row Pitch",float) = 0.3

        _BeamWidth("Beam Width", float) = 1
        _BeamHeight("Beam Height", float) = 1

        _GratingDistance("Grating Distance", float) = 0
        _ScreenDistance("Screen Distance", float) = 0
        _WallLimits("Wall Limits", Vector) = (5.0,2.0,1.0)
        [Toggle]
        _DecorateWalls("Decorate Walls", Integer) = 1

        _ParticleP("Particle Momentum", float) = 1
        _MinParticleP("Min Momentum", float) = 1
        _MaxParticleP("Max Momentum", float) = 1
        _MaxVelocity("MaxVelocity", float) = 5
        _SpeedRange("Speed Range fraction",Range(0.0,0.5)) = 0
        _PulseWidth("Pulse Width",float) = 0
        _PulseWidthMax("Max Pulse Width",float) = 1.5
        // Particle Decal Array
        _ArraySpacing("Array Spacing", Vector) = (0.1,0.1,0.1,0)
        // x,y,z count of array w= total.
        _ArrayDimension("Array Dimension", Vector) = (128,80,1,10240)
        _MarkerScale ("Marker Scale", Range(0.01,10)) = 1
        _Scale("Demo Scale",Range(1.0,10.0)) = 1

        // Play Control
        _BaseTime("Base Time Offset", Float)= 0
        _PauseTime("Freeze time",Float) = 0
        _Play("Play Animation", Integer) = 0

    }

    SubShader
    {
        Tags 
        {   
            "Queue"="Transparent" 
            "RenderType"="Transparent" 
            "RenderPipeline"="UniversalPipeline"
			"IgnoreProjector"="True"
			"PreviewType"="Plane"
		}
		LOD 200

        Blend One One
        Cull Off
        Lighting Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "./include/spectrum_zucconi.hlsl"

            struct Attributes
            {
                // The positionOS variable contains the vertex positions in object
                // space.
                float4 positionOS   : POSITION;
                float2 uv           : TEXCOORD0;
                uint id             : SV_VertexID;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                // The positions in this struct must have the SV_POSITION semantic.
                float4 positionHCS  : SV_POSITION;
                float2 uv           : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Color;
            float _Visibility;

            sampler2D _ColourMap;
            sampler2D _MomentumMap;
            float _MapMaxP;
            sampler2D _MomentumMapY;
            float _MapMaxPy;
          
            float _SlitWidth;
            float _SlitHeight;

            int _SlitCount;
            int _RowCount;

            float _SlitPitch;
            float _RowPitch;
            
            float _BeamWidth;
            float _BeamHeight;

            float _GratingDistance;
            float _ScreenDistance;
            float4 _WallLimits;
            bool _DecorateWalls;
            float _ParticleP;
            float _MinParticleP;
            float _MaxParticleP;

            float _MaxVelocity;
            float _PulseWidth;
            float _PulseWidthMax;
            float _SpeedRange;
            float _MapSum;

            float4 _ArraySpacing;
            float4 _ArrayDimension;
            float _MarkerScale;
            float _Scale;

            float _BaseTime;
            float _PauseTime;
            int _Play;

            static const float Tau = 6.28318531f;

            static const float TwoDivPi = 0.636619772367f;
            // 1/Pi
            static const float InvPi =  0.318309886183f;

            CBUFFER_END
            #define MH(U) tex2Dlod(_MomentumMap, float4(U))
            #define MV(U) tex2Dlod(_MomentumMapY, float4(U))

            float4 scatterDirection(float incidentP,float rnd01,float rnd02)
            {
                float fracMaxH = incidentP/_MapMaxP;
                float4 mapMaxH = MH(float4(fracMaxH,0.5,0,0));
                float lookUpH = mapMaxH.y*abs(rnd01);
                float4 sampleH = MH(float4(lookUpH,0.5,0,0));


                float fracMaxV = incidentP/_MapMaxPy;
                float4 mapMaxV = MV(float4(fracMaxV,0.5,0,0));
                float lookUpV = mapMaxV.y*abs(rnd02);
                float4 sampleV = MV(float4(lookUpV,0.5,0,0));

                float pH = sampleH.z*sign(rnd01)/incidentP;
                float pV = sampleV.z*sign(rnd02)/incidentP;

                float2 pScaledHV = float2(pH,pV);
                float pHVsq = dot(pScaledHV,pScaledHV);
              
                int isValid = pHVsq < 1.0;
                pHVsq = clamp(pHVsq,0.0,0.99999);   
                float pFwd = sqrt(1.0-pHVsq);
                return float4(pFwd,pV,pH,isValid);
            }
            /*
            Description:
	            pcg hash function for when all you need is basic integer randomization, not time/spatially structured noise as in snoise.
	            from article by Nathan Reed
	            https://www.reedbeta.com/blog/hash-functions-for-gpu-rendering/
                and source paper
                https://jcgt.org/published/0009/03/02/
            */
            uint pcg_hash(uint input)
            {
                uint state = input * 747796405u + 2891336453u;
                uint word = ((state >> ((state >> 28u) + 4u)) ^ state) * 277803737u;
                return (word >> 22u) ^ word;
            }

            // Hash float from zero to max
            float RandomRange(float rangeMax, uint next)
            {
                float div;
                uint hsh;
                hsh = pcg_hash(next) & 0x7FFFFF;
                div = 0x7FFFFF;
                return rangeMax * ((float) hsh / div);
            }

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                ZERO_INITIALIZE(Varyings,OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                // Calculate the object space offset of the triangle centre from the vertex position
                float3 centerOffset;
                switch(IN.id%3) // Corner is vertex ID % 3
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

                float3 localGridCentre = ((_ArrayDimension.xyz - float3(1.0,1.0,1.0)) * _ArraySpacing.xyz);
                float maxDiagonalDistance = length(localGridCentre);
                localGridCentre *= 0.5; // Align centre

                // Initialize velocity to average velocity
                float particleV = _MaxVelocity*(_ParticleP/_MapMaxP)/_Scale;

                // Calculate the aperture positions and dimensions
                _SlitCount = max(1,_SlitCount);
                _RowCount = max(1,_RowCount);
                // Scaled values of grating dimensions

                float gratingWidth = (_SlitCount-1)*_SlitPitch + _SlitWidth;
                float beamWidth = max (_BeamWidth,(gratingWidth + _SlitWidth*0.5));
                float gratingHeight = (_RowCount-1)*_RowPitch + _SlitHeight;
                float beamHeight = max(_BeamHeight,(gratingHeight + _SlitHeight*0.5));

                // Set slitCenter to left-most position
                float leftSlitCentre = -(_SlitCount - 1)*_SlitPitch*0.5;
                // Set rowCenter to lower-most position
                float lowerSlitCentre = -(_RowCount - 1)*_RowPitch*0.5;

                // Hash the triangle ID to randomize simulation based on vertex ID
                uint idHash = pcg_hash(IN.id/3);
                float hsh01 = (float)(idHash & 0x7FFFFF);
                float div = 0x7FFFFF;
                hsh01 = (hsh01/div);
                float hshPlusMinus = (hsh01*2.0)-1.0;
                // Also hash for particle speed and start position
                float startHashH = RandomRange(1.0,idHash ^ 0xAC3FFF)-0.5;
                float startHashV = RandomRange(1.0,idHash ^ 0xCA37FF)-0.5;
                float speedHash = RandomRange(2.0,idHash >> 3)-1.0;

                // 'Randomly' assign the particle to an aperture
                int nSlit = (idHash >> 8) % _SlitCount;
                // 'Randomly' assign the particle to a row
                int nRow = (idHash >> 10) % _RowCount;

                float slitCenter = leftSlitCentre + (nSlit * _SlitPitch);
                float leftEdge = leftSlitCentre - _SlitWidth*0.5;

                // Find horizontal position across the slits
                float startPosH =  (_GratingDistance > 0.00001) ? (beamWidth * startHashH) : slitCenter + (startHashH * _SlitWidth);
                
                float normPosH = frac((startPosH-leftEdge)/_SlitPitch)*_SlitPitch;
                // check if particle Horiz pos is valid;
                bool validGratingH = (startPosH >= leftEdge) && (startPosH <= (-leftEdge)) && (normPosH <= _SlitWidth);

                float rowCenter = lowerSlitCentre + (nRow * _RowPitch);
                float lowerEdge = lowerSlitCentre - _SlitHeight*0.5;

                // Find Vertical position
                float startPosV =  (_GratingDistance > 0.00001) ? (beamHeight * startHashV) : rowCenter + (startHashV * _SlitHeight);
                
                float normPosV = frac((startPosV-lowerEdge)/_RowPitch)*_RowPitch;
                // check if particle y pos is valid;
                bool validGratingV = (startPosV >= lowerEdge) && (startPosV <= (-lowerEdge)) && (normPosV <= _SlitHeight);

                // Now particle scattering and position
                int hasPulse = (int)(_PulseWidth > 0);
                int continuous = (int)hasPulse == 0;
                float pulseDuration = hasPulse * _PulseWidth;
                float pulseMax = hasPulse * _PulseWidthMax;

                float voffset = 1 + (_SpeedRange * InvPi * asin(speedHash));
                float cyclePeriod = (maxDiagonalDistance/particleV) + pulseMax;
                
                // Divide time by period to get fraction of the cycle.
                float cycles = ((_Play * _Time.y + (1-_Play)*_PauseTime)-_BaseTime)/cyclePeriod;
                float cycleTime = frac(cycles + continuous*hsh01)*cyclePeriod - pulseMax;
                float timeOffset =  pulseDuration * InvPi * asin(hshPlusMinus);

                // Calculate distance travelled
                float trackDistance = (cycleTime + timeOffset)*particleV*voffset;
                bool beforeGrating = (trackDistance <= _GratingDistance);
                float postGratingDist = max(0.0,trackDistance-_GratingDistance);
                bool stuckGrating = ((!validGratingH || !validGratingV) && (!beforeGrating) && (postGratingDist < _GratingDistance*3.0));
                postGratingDist = stuckGrating ? 0.0 : postGratingDist;
                float preGratingDist = min(_GratingDistance,trackDistance);
                // Calculate the particle position based on the time and velocity
                // Start position is offset from the centre of the emission x,y by the grating distance.
                float3 startPos = float3(preGratingDist-(localGridCentre.x),startPosV,startPosH);
                // Now sample the momentum map to get the scattering angle
                float momentumHashH = RandomRange(2, idHash & 0xF0F0F0F0);
                float momentumHashV = RandomRange(2, idHash & 0x0F0F0F0F);
                float particleP = _ParticleP*voffset;
                float momentumFrac = (particleP - _MinParticleP)/(_MaxParticleP-_MinParticleP);
                // Sample the horizontal and vertical momentum maps to obtain the momentum Vector
                float4 sample = scatterDirection(particleP,momentumHashH-1.0,momentumHashV-1.0);
                // Limit the post grating distance to avoid extreme angles taking particles out of bounds
                float screenX = min(_WallLimits.x, _ScreenDistance);
                float postGratingFwdMax = max(screenX - _GratingDistance,0);
                postGratingFwdMax = postGratingFwdMax / clamp(sample.x,0.1,1.0);

                float postGratngVertMax = (_WallLimits.y - sign(sample.y)*startPosV);
                postGratngVertMax = postGratngVertMax/max(abs(sample.y),0.001);
                float postGratingHorizMax = (_WallLimits.z - sign(sample.z)*startPosH);
                postGratingHorizMax = postGratingHorizMax/max(abs(sample.z),0.001);
                postGratingDist = min(postGratingDist, postGratingFwdMax);
                bool stuckWallV = !beforeGrating && postGratingDist > postGratngVertMax;
                bool stuckWallH = !beforeGrating && postGratingDist > postGratingHorizMax;
                postGratingDist = min(postGratingDist, postGratingHorizMax);
               
                // Particle pos with no gravity
                float3 particlePos = startPos + sample.xyz*postGratingDist;
                bool validPos =  (beforeGrating || ((validGratingH && validGratingV) || stuckGrating));
                validPos = validPos && (_DecorateWalls || (!stuckWallH && !stuckWallV));
             
                int posIsInside = (int)validPos;
                // Check inside bounding box
                posIsInside *= floor(sample.w)*int((abs(particlePos.x) < localGridCentre.x) && (abs(particlePos.y) <= localGridCentre.y) 
                                && (abs(particlePos.z) <= localGridCentre.z));
               
                // Update particle position in model to reflect either new position or orgiginal grid position
                float3 triCentreInModel = posIsInside*particlePos + (1-posIsInside)*triCentreInMesh;

                vertexOffset *= _MarkerScale/_Scale;                    // Scale the quad corner offset to world, now we billboard

                IN.positionOS.xyz=triCentreInModel+vertexOffset;

                // billboard the triangle
                float4 camModelCentre = float4(triCentreInModel,1.0);
                float4 camVertexOffset = float4(vertexOffset,0.0);

                // Billboarding in GLSL was Three steps in one line
                //      1) Inner step is to use UNITY_MATRIX_MV to get the camera-oriented coordinate of the centre of the billboard.
                //         Here, the xy coords of the billboarded vertex are always aligned to the camera XY so...
                //      2) Just add the scaled xy model offset to lock the vertex orientation to the camera view.
                //      3) Transform the result by the Projection matrix (UNITY_MATRIX_P) and we now have the billboarded vertex in clip space.

                OUT.positionHCS = mul(UNITY_MATRIX_P,(mul(UNITY_MATRIX_MV, camModelCentre) + camVertexOffset));
                float4 colSample = tex2Dlod(_ColourMap,float4(momentumFrac,0.5,0,0));
                //Standard code
                //OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.color = float4(colSample.rgb,-.5 + posIsInside * 1.5);

                OUT.uv = TRANSFORM_TEX(IN.uv,_BaseMap);
                // Returning the output.
                return OUT;
            }


            half4 frag (Varyings IN) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap, IN.uv);
                col.rgb *= IN.color.rgb;
                col.a = IN.color.a;
                if(col.a < 0)
                {
					clip(-1);
					col = 0;
				}
                col *= _Visibility;
                return col;
            }
            ENDHLSL
        }
    }   
}
 
