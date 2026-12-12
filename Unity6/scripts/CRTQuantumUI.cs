using UnityEngine;

namespace QuantumScatter
{
    public class CRTQuantumUI : MonoBehaviour
    {
        private enum PlayState
        {
            Off = 0,
            Playing = 1,
            Paused = 2
        }
        [Header("Simulation Components")]
        [SerializeField, Tooltip("CRT to generate probability density")]
        private CustomRenderTexture probabilityCRT;
        [SerializeField, Tooltip("Simulation Panel Dimensions")]
        private Vector3 simSize = new Vector3(2.56f, 1.6f,1f);
        [SerializeField]
        private bool showProbability = true;
        [SerializeField]
        private float probVisPercent = 45f;
        [SerializeField]
        Vector2Int simPixels = new Vector2Int(1024, 640);
        [SerializeField] private string texName = "_MomentumMap";
        [SerializeField] private MeshRenderer particleMeshRend = null;
        [SerializeField] private SlitFrame particleFrame = null;
        [SerializeField] private SlitFrame probabilityFrame = null;
        [SerializeField] private float visibility = 1;


        [Header("Scattering Configuration")]

        [SerializeField, Tooltip("Distribution Points")]
        private int pointsWide = 256;

        [Header("Grating Configuration & Scale")]
        [SerializeField]
        private float gratingDistance = 0;
        [SerializeField, Range(1, 17)]
        private int slitCount = 2;          // SlitCount("Num Sources", float)
        [SerializeField]
        private float slitPitch = 45f;        // "Slit Pitch" millimetre
        [SerializeField]
        private float slitWidth = 12f;        // "Slit Width" millimetres
                                              // Pulsed particles and speed range
        [SerializeField]
        private bool pulseParticles = false;
        [SerializeField, Range(0.01f, 1.5f)]
        private float pulseWidth = 1f;        // particle Pulse width
        [SerializeField, Range(0, 50)]
        private float speedRange = 10f;        // Speed Range Percent

        [SerializeField, Range(1, 10)]
        private float simScale;

        [SerializeField]
        public Color displayColor = Color.cyan;
        [SerializeField]
        public float maxParticleP = 10;
        [SerializeField]
        private float minParticleP = 1;

        public float Visibility
        {
            get => visibility;
            set
            {
                visibility = Mathf.Clamp01(value);
                if (matParticleFlow != null)
                {
                    matParticleFlow.SetFloat("_Visibility", visibility);
                }
                reviewProbVisibility();
            }
        }

        public float MaxParticleP
        {
            get => maxParticleP;
            set
            {
                gratingUpdateRequired |= value != maxParticleP;
                maxParticleP = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_MaxParticleP", maxParticleP);
            }
        }
        public float MinParticleP
        {
            get => minParticleP;
            set
            {
                gratingUpdateRequired |= value != minParticleP;
                minParticleP = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_MinParticleP", minParticleP);
            }
        }

        [SerializeField]
        private float particleP = 1;

        [Header("UI Elements")]
        [SerializeField] SyncedToggleGroup syncedPlayPause = null;
        [SerializeField, Tooltip("Particle demo state")] PlayState particlePlayState = PlayState.Playing;
        private PlayState ParticlePlayState
        {
            get => particlePlayState;
            set
            {
                particlePlayState = value;
                setParticlePlay(particlePlayState);
            }
        }
        [SerializeField] SyncedToggle togPulseParticles;
        [SerializeField] SyncedToggle togProbability;

        [SerializeField] SyncedSlider probVizSlider;
        [SerializeField] SyncedSlider pulseWidthSlider;
        [SerializeField] SyncedSlider speedRangeSlider;
        [SerializeField] bool showDebug = false;

        //[Header("For tracking in Editor")]
        //[SerializeField, Tooltip("Shown for editor reference, loaded at Start")]
        private Material matProbabilitySim = null;
        //[SerializeField]
        private Material matParticleFlow = null;
        //[SerializeField]
        private float shaderPauseTime = 0;
        //[SerializeField]
        private float shaderBaseTime = 0;
        //[SerializeField]
        private bool shaderPlaying = false;

        private void reviewProbVisibility()
        {
            if (matProbabilitySim == null)
                return;
            float targetViz = visibility * (showProbability ? ProbVisPercent / 10 : 0);
            matProbabilitySim.SetFloat("_Visibility", targetViz);
            if (probabilityFrame != null)
                probabilityFrame.IsVisible = showProbability;
            crtUpdateRequired = true;
        }

        private void reviewPulse()
        {
            if (matParticleFlow == null)
                return;
            float width = pulseParticles ? pulseWidth : -1f;
            matParticleFlow.SetFloat("_PulseWidth", width);
            if (togPulseParticles != null && togPulseParticles.isOn != pulseParticles)
                togPulseParticles.SetIsOnWithoutNotify(pulseParticles);

        }
        public bool ShowProbability
        {
            get => showProbability;
            set
            {
                bool chg = showProbability != value;
                showProbability = value;
                if (probVizSlider != null)
                    probVizSlider.Interactable = showProbability;
                if (chg)
                    reviewProbVisibility();
            }
        }

        public bool PulseParticles
        {
            get => pulseParticles;
            set
            {
                bool chg = pulseParticles != value;
                pulseParticles = value;
                if (togPulseParticles != null && togPulseParticles.isOn != value)
                    togPulseParticles.SetIsOnWithoutNotify(pulseParticles);
                if (pulseWidthSlider != null)
                    pulseWidthSlider.Interactable = pulseParticles;
                if (chg)
                    reviewPulse();
            }
        }

        public float ProbVisPercent
        {
            get => probVisPercent;
            set
            {
                //Debug.Log("ProbvizPct :"+ value);
                probVisPercent = value;
                reviewProbVisibility();
            }
        }

        //[SerializeField]
        bool crtUpdateRequired = false;
        // [SerializeField]
        bool gratingUpdateRequired = false;
        [SerializeField]
        float simPixelScale = 1;


        private void initParticlePlay()
        {
            shaderBaseTime = Time.time;
            shaderPauseTime = shaderBaseTime;
            shaderPlaying = particlePlayState == PlayState.Playing;
            int play = shaderPlaying ? 1 : 0; ;
            if (matParticleFlow != null)
            {
                matParticleFlow.SetFloat("_PauseTime", shaderBaseTime);
                matParticleFlow.SetFloat("_BaseTime", shaderBaseTime);
                matParticleFlow.SetInteger("_Play", play);
                particleMeshRend.enabled = particlePlayState > PlayState.Off;
            }
            //Debug.Log("Init");
        }
        private void setParticlePlay(PlayState playState)
        {
            if (matParticleFlow == null)
                return;
            particleMeshRend.enabled = playState > PlayState.Off;
            if (particleFrame != null)
				particleFrame.IsVisible = playState > PlayState.Off;
            switch (playState)
            {
                case PlayState.Playing:
                    if (!shaderPlaying)
                    {
                        shaderBaseTime += Time.time - shaderPauseTime;
                        matParticleFlow.SetFloat("_BaseTime", shaderBaseTime);
                        matParticleFlow.SetInteger("_Play", 1);
                        shaderPlaying = true;
                        //Debug.Log("Play");
                    }
                    break;
                case PlayState.Paused:
                    if (shaderPlaying)
                    {
                        shaderPauseTime = Time.time;
                        matParticleFlow.SetFloat("_PauseTime", shaderPauseTime);
                        matParticleFlow.SetInteger("_Play", 0);
                        shaderPlaying = false;
                        //Debug.Log("Pause");
                    }
                    break;
                default:
                    return;
            }
        }

        public float ScreenDistance
        {
            get => simSize.x;
            set
            {
                simSize.x = value;
                if (matProbabilitySim != null && matProbabilitySim.HasProperty("_ScreenDistance"))
                    matProbabilitySim.SetFloat("_ScreenDistance", simSize.x * simPixelScale);
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_ScreenDistance", simSize.x);
            }
        }
        public float GratingDistance
        {
            get => gratingDistance;
            set
            {
                gratingDistance = value;
                if (showDebug)
                    DebugUI.Log("GratingDistance=" + value.ToString());
                if (matProbabilitySim != null)
                    matProbabilitySim.SetFloat("_GratingDistance", gratingDistance * simPixelScale);
                if (matParticleFlow != null)
                {
                    matParticleFlow.SetFloat("_GratingDistance", gratingDistance);
                    Vector4 wallLimits = new Vector4(simSize.x, simSize.y/2f, simSize.z/2f, 0f); 
                    matParticleFlow.SetVector("_WallLimits", wallLimits);
                }
                if (particleFrame != null)
                    particleFrame.SlitOffset = gratingDistance;
                if (probabilityFrame != null)
                    probabilityFrame.SlitOffset = gratingDistance;
            }
        }

        public float SimScale
        {
            get => simScale;
            set
            {
                if (value != simScale)
                    crtUpdateRequired = true;
                simScale = value;
                if (matProbabilitySim != null)
                    matProbabilitySim.SetFloat("_Scale", simScale);
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_Scale", simScale);
            }
        }

        float beamWidth = 1;
        private void UpdatebeamWidth()
        {
            beamWidth = Mathf.Max(slitCount - 1, 0) * slitPitch + slitWidth * 1.3f;
            if (matProbabilitySim != null)
                matProbabilitySim.SetFloat("_BeamWidth", beamWidth * simPixelScale);
            if (matParticleFlow != null)
                matParticleFlow.SetFloat("_BeamWidth", beamWidth);
        }
        public int SlitCount
        {
            get => slitCount;
            set
            {
                if (value != slitCount)
                {
                    gratingUpdateRequired = true;
                    crtUpdateRequired = true;
                }
                slitCount = value;
                if (matProbabilitySim != null)
                    matProbabilitySim.SetInteger("_SlitCount", slitCount);
                if (matParticleFlow != null)
                    matParticleFlow.SetInteger("_SlitCount", slitCount);
                if (particleFrame != null)
                    particleFrame.SlitCount = slitCount;
                if (probabilityFrame != null)
                    probabilityFrame.SlitCount = slitCount;
                UpdatebeamWidth();
            }
        }
        public float SlitWidth
        {
            get => slitWidth;
            set
            {
                if (value != slitWidth)
                {
                    gratingUpdateRequired = true;
                    crtUpdateRequired = true;
                }
                slitWidth = value;
                if (matProbabilitySim != null)
                    matProbabilitySim.SetFloat("_SlitWidth", slitWidth * simPixelScale);
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_SlitWidth", slitWidth);
                if(particleFrame != null)
                    particleFrame.SlitWidth = slitWidth;
                if (probabilityFrame != null)
                    probabilityFrame.SlitWidth = slitWidth;
                UpdatebeamWidth();
            }
        }

        public float PulseWidth
        {
            get => pulseWidth;
            set
            {
                value = Mathf.Clamp(value, 0.1f, 2f);
                bool chg = value != pulseWidth;
                pulseWidth = value;
                if (chg)
                    reviewPulse();
            }
        }

        public float SpeedRange
        {
            get => speedRange;
            set
            {
                speedRange = Mathf.Clamp(value, 0, 50);
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_SpeedRange", value / 100f);
            }
        }

        public float SlitPitch
        {
            get => slitPitch;
            set
            {
                if (value != slitPitch)
                {
                    gratingUpdateRequired = true;
                    crtUpdateRequired = true;
                }
                slitPitch = value;
                if (matProbabilitySim != null)
                    matProbabilitySim.SetFloat("_SlitPitch", slitPitch * simPixelScale);
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_SlitPitch", slitPitch);
                if (particleFrame != null)
                    particleFrame.SlitPitch = slitPitch;
                if (probabilityFrame != null)
                    probabilityFrame.SlitPitch = slitPitch;
                UpdatebeamWidth();
            }
        }

        private void SetColour()
        {
            float frac = Mathf.InverseLerp(minParticleP, maxParticleP, particleP);
            Color dColour = QM.momentumColour(frac);
            DisplayColor = dColour;
        }


        public float ParticleP
        {
            get => particleP;
            set
            {
                crtUpdateRequired |= value != particleP;
                particleP = value;
                if (matProbabilitySim != null)
                    matProbabilitySim.SetFloat("_ParticleP", particleP);
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_ParticleP", particleP);
                SetColour();
            }
        }


        public Color DisplayColor
        {
            get => displayColor;
            set
            {
                // Debug.Log(gameObject.name + ": displayColour->" + value.ToString());
                displayColor = value;
                if (matProbabilitySim != null)
                    matProbabilitySim.SetColor("_Color", displayColor);
                if (particleFrame != null)
                    particleFrame.FrameColour = displayColor;
                if (probabilityFrame != null)
                    probabilityFrame.FrameColour = displayColor;
            }
        }

        private bool hasMaterialWithProperty(Material theMaterial, string thePropertyName)
        {
            return (theMaterial != null) && theMaterial.HasProperty(thePropertyName);
        }

        private float sampleDistribution(float spatialK)
        {

            float slitPhase = spatialK * slitWidth;

            float apertureProbSq = Mathf.Abs(slitPhase) > 0.000001f ? Mathf.Sin(slitPhase) / slitPhase : 1.0f;
            apertureProbSq *= apertureProbSq;
            float multiSlitProbSq = 1f;
            if (slitCount > 1)
            {
                float gratingPhase = spatialK * slitPitch;
                if (slitCount == 2)
                    multiSlitProbSq = Mathf.Cos(gratingPhase) * 2;
                else
                {
                    float sinGrPhase = Mathf.Sin(gratingPhase);
                    multiSlitProbSq = (Mathf.Abs(sinGrPhase) < 0.000001f) ? slitCount : Mathf.Sin(slitCount * gratingPhase) / sinGrPhase;
                }
                multiSlitProbSq *= multiSlitProbSq;
            }
            return multiSlitProbSq * apertureProbSq;
        }
        // [SerializeField]
        private float[] gratingFourierSq;
        //[SerializeField]
        private float[] probIntegral;
        //[SerializeField]
        private float[] weightedLookup;
        private void GenerateSamples()
        {
            if (gratingFourierSq == null || gratingFourierSq.Length < pointsWide)
            {
                gratingFourierSq = new float[pointsWide];
                probIntegral = new float[pointsWide + 1];
            }
            float impulse;
            float prob;
            float pi_h = Mathf.PI;
            float probIntegralSum = 0;
            for (int i = 0; i < pointsWide; i++)
            {
                impulse = (maxParticleP * i) / pointsWide;
                prob = sampleDistribution(impulse * pi_h);
                gratingFourierSq[i] = prob;
                probIntegral[i] = probIntegralSum;
                probIntegralSum += prob;
            }
            probIntegral[pointsWide] = probIntegralSum;
            // Scale (Normalize?) Integral to Width of Distribution for building inverse lookup;
            float normScale = (pointsWide - 1) / probIntegral[pointsWide - 1];
            for (int nPoint = 0; nPoint <= pointsWide; nPoint++)
                probIntegral[nPoint] *= normScale;
        }

        private void GenerateReverseLookup()
        {
            if (weightedLookup == null || weightedLookup.Length < pointsWide)
                weightedLookup = new float[pointsWide];
            // Scale prob distribution to be 0 to pointsWide at max;
            int indexAbove = 0;
            int indexBelow;
            float vmin;
            float vmax = 0;
            float frac;
            float val;
            int lim = pointsWide - 1;
            float norm = maxParticleP / lim;
            for (int i = 0; i <= lim; i++)
            {
                while ((vmax <= i) && (indexAbove <= lim))
                {
                    indexAbove++;
                    vmax = probIntegral[indexAbove];
                }
                vmin = vmax; indexBelow = indexAbove;
                while ((indexBelow > 0) && (vmin > i))
                {
                    indexBelow--;
                    vmin = probIntegral[indexBelow];
                }
                //Debug.Log(string.Format("i:{0}, ixAbove{1}, vmax:{2}, ixBelow:{3}, vmin{4}",i, indexAbove, vmax, indexBelow, vmin));
                if (indexBelow >= indexAbove)
                    val = vmax;
                else
                {
                    frac = Mathf.InverseLerp(vmin, vmax, i);
                    val = Mathf.Lerp(indexBelow, indexAbove, frac);
                }
                weightedLookup[i] = val * norm;///lim;
            }
        }

        public bool CreateTextures()
        {
            simPixelScale = simPixels.x / simSize.x;

            GenerateSamples();

            Color[] texData = new Color[pointsWide + pointsWide];

            if (matProbabilitySim != null)
            {
                var tex = new Texture2D(pointsWide * 2, 1, TextureFormat.RGBAFloat, 0, true);

                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;

                float impulse;
                for (int i = 0; i < pointsWide; i++)
                {
                    impulse = (maxParticleP * i) / pointsWide;

                    float sample = gratingFourierSq[i];
                    float integral = probIntegral[i];
                    texData[pointsWide + i] = new Color(sample, integral, impulse, 1f);
                    texData[pointsWide - i] = new Color(sample, -integral, -impulse, 1f);
                }
                matProbabilitySim.SetFloat("_MapMaxP", maxParticleP); // "Map max momentum", float ) = 1
                matProbabilitySim.SetFloat("_MapMaxI", probIntegral[pointsWide - 1]); // "Map Summed probability", float ) = 1
                texData[0] = new Color(0, -probIntegral[pointsWide - 1], -1, 1f);

                // Normalize
                //float total = texData[pointsWide-1].g;
                //for (int i = 0;i < pointsWide; i++)
                //    texData[i].g /= total;
                tex.SetPixels(0, 0, pointsWide * 2, 1, texData, 0);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.Apply();
                matProbabilitySim.SetTexture(texName, tex);
            }
            if (matParticleFlow != null)
            {
                GenerateReverseLookup();
                texData = new Color[pointsWide];
                float norm = 1f / (pointsWide - 1);
                for (int i = 0; i < pointsWide; i++)
                {
                    float integral = probIntegral[i] * norm;
                    float sample = gratingFourierSq[i];
                    float reverse = weightedLookup[i];
                    texData[i] = new Color(sample, integral, reverse, 1f);
                }
                var tex = new Texture2D(pointsWide, 1, TextureFormat.RGBAFloat, 0, true);
                tex.SetPixels(0, 0, pointsWide, 1, texData, 0);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.Apply();
                matParticleFlow.SetTexture(texName, tex);

                matParticleFlow.SetFloat("_MapMaxP", maxParticleP); // "Map max momentum", float ) = 1
            }
            //Debug.Log(" Created Texture: [" + texName + "]");
            crtUpdateRequired = true;
            return true;
        }


        /*
         * Update and Start
         */
        private float updateTimer = 1;
        private bool init = false;
        private void Update()
        {
            updateTimer -= Time.deltaTime;
            if (updateTimer > 0)
                return;
            if (!init)
            {
                init = true;
                initParticlePlay();
            }
            if (gratingUpdateRequired)
            {
                CreateTextures();
                crtUpdateRequired = true;
                gratingUpdateRequired = false;
                updateTimer += 0.05f;
            }
            else
                updateTimer += 0.01f;
            if (crtUpdateRequired)
            {
                crtUpdateRequired = false;
                if (probabilityCRT != null)
                    probabilityCRT.Update(1);
            }
        }

        void Awake()
        {
            if (syncedPlayPause != null)
                syncedPlayPause.State =  (int)ParticlePlayState;
            if (togProbability !=null)
                togProbability.isOn = showProbability;
            if (togPulseParticles != null)
                togPulseParticles.isOn = pulseParticles;
            if (probVizSlider != null)
                probVizSlider.SetValue(probVisPercent);
            if (speedRangeSlider != null)
            {
                speedRangeSlider.ValueSuffix = "%";
                speedRangeSlider.DisplayScale = 1f;
                speedRangeSlider.SetLimits(0, 50);
                speedRangeSlider.SetValue(speedRange);
                speedRangeSlider.Interactable = true;
            }
            if (pulseWidthSlider != null)
            {
                pulseWidthSlider.ValueSuffix = "s";
                pulseWidthSlider.DisplayScale = 1f; // Display in seconds
                pulseWidthSlider.SetLimits(0.1f, 2f);
                pulseWidthSlider.SetValue(pulseWidth);
                pulseWidthSlider.Interactable = pulseParticles;
            }
            if (probVizSlider != null)
            {
                probVizSlider.ValueSuffix = "%";
                probVizSlider.DisplayScale = 1f; // Display in percent
                probVizSlider.SetLimits(2, 100);
                probVizSlider.SetValue(probVisPercent);
            }
            simPixelScale = simPixels.x / simSize.x;
            if (probabilityCRT != null)
                matProbabilitySim = probabilityCRT.material;
            if (!hasMaterialWithProperty(matProbabilitySim, texName))
                matProbabilitySim = null;
            if (particleMeshRend != null)
            {
                matParticleFlow = particleMeshRend.material;
                particleMeshRend.enabled = false;
            }
            if (!hasMaterialWithProperty(matParticleFlow, texName))
                matParticleFlow = null;
        }
        void Start()
        {
            if (matParticleFlow != null)
            {
                if (hasMaterialWithProperty(matParticleFlow, "_ColourMap"))
                    QM.loadColourMap(512, "_ColourMap", matParticleFlow);
            }
            if (syncedPlayPause != null)
            {
                syncedPlayPause.OnSelectionChanged.AddListener((int value) => ParticlePlayState = (PlayState)value);
            }
            if (togProbability != null)
            {
                togProbability.OnValueChanged.AddListener((bool value) => ShowProbability = value);
            }
            if (togPulseParticles != null)
            {
                togPulseParticles.OnValueChanged.AddListener((bool value) => PulseParticles = value);
            }
            if (speedRangeSlider != null)
            {
                speedRangeSlider.OnValueChanged.AddListener((float value) => SpeedRange = value);
            }
            if (pulseWidthSlider != null)
            {
                pulseWidthSlider.OnValueChanged.AddListener((float value) => PulseWidth = value);
            }
            if (probVizSlider != null)
            {
                probVizSlider.OnValueChanged.AddListener((float value) => ProbVisPercent = value);
            }
            if (showDebug)
                DebugUI.Log("BScatter Start");
            ShowProbability = showProbability;
            SlitCount = slitCount;
            SlitWidth = slitWidth;
            SlitPitch = slitPitch;
            SimScale = simScale;
            ScreenDistance = simSize.x;
            SpeedRange = speedRange;
            PulseParticles = pulseParticles;
            PulseWidth = pulseWidth;
            Visibility = visibility;
            ProbVisPercent = probVisPercent;
            reviewPulse();
            GratingDistance = gratingDistance;
            MaxParticleP = maxParticleP;
            MinParticleP = minParticleP;
            ParticleP = particleP;
            gratingUpdateRequired = true;
        }
    }
}