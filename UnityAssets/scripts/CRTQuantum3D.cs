using UnityEngine;
using UnityEngine.UI;

namespace WaveParticleSim
{
    public class CRTQuantum3D : MonoBehaviour
    {
        private enum PlayState
        {
            Off = 0,
            Playing = 1,
            Paused = 2
        }
        [Header("Simulation Components")]
        [SerializeField] private MeshRenderer particleMeshRend = null;
        [SerializeField] private string texName = "_MomentumMap";
        [SerializeField] private float visibility = 1;

        [Header("Scattering Configuration")]
        [SerializeField, Tooltip("Distribution Points")]
        private int pointsWide = 256;
        [Header("Wall Dimensions")]
        [SerializeField]
        private Vector3 wallLimits = new Vector3(5f,2f,1f);
        [Header("Grating Configuration & Scale")]
        [SerializeField]
        private float gratingOffset = 0;
        [SerializeField, Range(1, 7)]
        private int rowCount = 1;        
        [SerializeField, Range(1, 17)]
        private int slitCount = 2;      
        [SerializeField]
        private float slitPitch = 45f;        // "Slit Pitch" millimetre
        [SerializeField]
        private float rowPitch = 45f;        // "Slit Pitch" millimetre
        [SerializeField]
        private float slitWidth = 12f;        // "Slit Width" millimetres
        [SerializeField]
        private float slitHeight = 12f;        // "Slit Width" millimetres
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
            }
        }

        public float MaxParticleP
        {
            get => maxParticleP;
            set
            {
                gratingUpdateRequired |= value != maxParticleP;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_MaxParticleP", maxParticleP);
                maxParticleP = value;
            }
        }
        public float MinParticleP 
        { 
            get => minParticleP;
            set
            {
                gratingUpdateRequired |= value != minParticleP;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_MinParticleP", minParticleP);
                minParticleP = value;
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

        [SerializeField] SyncedSlider pulseWidthSlider;
        [SerializeField] SyncedSlider speedRangeSlider;

        [SerializeField] SyncedSlider slitWidthSlider;
        [SerializeField] SyncedSlider slitHeightSlider;
        [SerializeField] SyncedSlider slitPitchSlider;
        [SerializeField] SyncedSlider rowPitchSlider;


        //[Header("For tracking in Editor")]
        //[SerializeField, Tooltip("Shown for editor reference, loaded at Start")]
        private Material matParticleFlow = null;

        //[SerializeField]
        private float shaderPauseTime = 0;
        //[SerializeField]
        private float shaderBaseTime = 0;
        //[SerializeField]
        private bool shaderPlaying = false;

        private void reviewPulse()
        {
            if (matParticleFlow == null)
                return;
            float width = pulseParticles ? pulseWidth : -1f;
            matParticleFlow.SetFloat("_PulseWidth", width);
            if (togPulseParticles != null && togPulseParticles.isOn != pulseParticles)
                togPulseParticles.SetIsOnWithoutNotify(pulseParticles);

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

        // [SerializeField]
        bool gratingUpdateRequired = false;
        // [SerializeField]

        private void initParticlePlay()
        {
            shaderBaseTime = 0;
            shaderPauseTime = 0;
            if (matParticleFlow != null)
            {
                matParticleFlow.SetFloat("_PauseTime", 0f);
                matParticleFlow.SetFloat("_BaseTime", shaderBaseTime);
                matParticleFlow.SetFloat("_Play", 1f);
            }
            
            shaderPlaying = true;
            //Debug.Log("Init");
        }
        private void setParticlePlay(PlayState playState)
        {
            if (matParticleFlow == null)
                return;
            particleMeshRend.enabled = playState > PlayState.Off;
            switch (playState)
            {
                case PlayState.Playing:
                    if (!shaderPlaying)
                    {
                        shaderBaseTime += Time.timeSinceLevelLoad - shaderPauseTime;
                        matParticleFlow.SetFloat("_BaseTime", shaderBaseTime);
                        matParticleFlow.SetFloat("_Play", 1f);
                        shaderPlaying = true;
                        //Debug.Log("Play");
                    }
                    break;
                case PlayState.Paused:
                    if (shaderPlaying)
                    {
                        shaderPauseTime = Time.timeSinceLevelLoad;
                        matParticleFlow.SetFloat("_PauseTime", shaderPauseTime);
                        matParticleFlow.SetFloat("_Play", 0f);
                        shaderPlaying = false;
                        //Debug.Log("Pause");
                    }
                    break;
                default:
                    return;
            }
        }

        public float GratingOffset
        {
            get => gratingOffset;
            set
            {
                gratingOffset = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_GratingOffset", gratingOffset);
            }
        }

        public Vector3 WallLimits
        {
            get => wallLimits;
            set
            {
                wallLimits = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetVector("_WallLimits", wallLimits);
            }
        }

        public float SimScale
        {
            get => simScale;
            set
            {
                simScale = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_Scale", simScale);
            }
        }

        Vector2 beamWidthHeight = new Vector2(1,1);
        private void UpdatebeamWidth()
        {
            beamWidthHeight = new Vector2 (Mathf.Max(slitCount - 1, 0) * slitPitch + slitWidth * 1.3f, Mathf.Max(rowCount - 1, 0) * rowPitch + slitHeight * 1.3f);
            if (matParticleFlow != null)
            {
                matParticleFlow.SetFloat("_BeamWidth", beamWidthHeight.x);
                matParticleFlow.SetFloat("_BeamHeight", beamWidthHeight.y);
            }
        }

        public int RowCount
        { 
            get => rowCount;
            set
            {
                if (value != rowCount)
                {
                    gratingUpdateRequired = true;
                }
                rowCount = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetInteger("_RowCount",rowCount);
            }
        }
        public int SlitCount
        {
            get => slitCount;
            set
            {
                if (value != slitCount)
                {
                    gratingUpdateRequired = true;
                }
                slitCount = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetInteger("_SlitCount", slitCount);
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
                }
                slitWidth = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_SlitWidth", slitWidth);
                UpdatebeamWidth();
            }
        }
        public float SlitHeight
        {
            get => slitHeight;
            set
            {
                if (value != slitHeight)
                {
                    gratingUpdateRequired = true;
                }
                slitHeight = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_SlitHeight", slitHeight);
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
                }
                slitPitch = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_SlitPitch", slitPitch);
                UpdatebeamWidth();
            }
        }

        public float RowPitch
        {
            get => rowPitch;
            set
            {
                if (value != rowPitch)
                {
                    gratingUpdateRequired = true;
                }
                rowPitch = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_RowPitch", rowPitch);
            }
        }

        private void SetColour()
        {
            float frac = Mathf.InverseLerp(minParticleP, maxParticleP, particleP);
            Color dColour = QM.momentumColour(frac);
        }


        public float ParticleP
        {
            get => particleP;
            set
            {
                particleP = value;
                if (matParticleFlow != null)
                    matParticleFlow.SetFloat("_ParticleP", particleP);
                SetColour();
            }
        }
        public Color DisplayColor
        {
            get => displayColor;
        }

        private bool hasMaterialWithProperty(Material theMaterial, string thePropertyName)
        {
            return (theMaterial != null) && theMaterial.HasProperty(thePropertyName);
        }

        private float sampleDistribution(float spatialK, int apertureCount, float apertureWidth, float aperturePitch)
        {

            float slitPhase = spatialK * apertureWidth;

            float apertureProbSq = Mathf.Abs(slitPhase) > 0.000001f ? Mathf.Sin(slitPhase) / slitPhase : 1.0f;
            apertureProbSq *= apertureProbSq;
            float multiSlitProbSq = 1f;
            if (apertureCount > 1)
            {
                float gratingPhase = spatialK * aperturePitch;
                if (apertureCount == 2)
                    multiSlitProbSq = Mathf.Cos(gratingPhase) * 2;
                else
                {
                    float sinGrPhase = Mathf.Sin(gratingPhase);
                    multiSlitProbSq = (Mathf.Abs(sinGrPhase) < 0.000001f) ? apertureCount : Mathf.Sin(apertureCount * gratingPhase) / sinGrPhase;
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
        private void GenerateSamples(int apertureCount, float apertureWidth, float aperturePitch)
        {
            if (gratingFourierSq == null || gratingFourierSq.Length < pointsWide)
            {
                gratingFourierSq = new float[pointsWide];
                probIntegral = new float[pointsWide + 1];
            }
            float impulse;
            float prob;
            float pi_h = Mathf.PI; // Assume h = 1 for simplicity, so pi_h = π
            float probIntegralSum = 0;
            for (int i = 0; i < pointsWide; i++)
            {
                impulse = (maxParticleP * i) / pointsWide;
                prob = sampleDistribution(impulse * pi_h,apertureCount,apertureWidth,aperturePitch);
                gratingFourierSq[i] = prob;
                probIntegral[i] = probIntegralSum;
                probIntegralSum += prob;
            }
            probIntegral[pointsWide] = probIntegralSum;
            // Scale (Normalize?) Integral to Width of Distribution for building inverse lookup;
            float normScale = (pointsWide - 1) / probIntegral[pointsWide - 1];
            for (int nPoint = 0; nPoint <= pointsWide; nPoint++)
                probIntegral[nPoint] *= normScale;
            //probIntegral[pointsWide] = pointsWide;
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

        public void CopyTextureToShader(string TexKeyword, string MaxPKeywork)
        {
            if (matParticleFlow == null)
                return;
            Color[] texData = new Color[pointsWide + pointsWide];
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

            matParticleFlow.SetTexture(TexKeyword, tex);
            matParticleFlow.SetFloat(MaxPKeywork, maxParticleP); // "Map max momentum", float ) = 1
        }

        public bool CreateTextures()
        {
            if (matParticleFlow != null)
            {
                // Load X and Y scattering function lookups into shader 
                GenerateSamples(slitCount, slitWidth, slitPitch);
                GenerateReverseLookup();
                CopyTextureToShader(texName , "_MapMaxP");
                GenerateSamples(rowCount, slitHeight, rowPitch);
                GenerateReverseLookup();
                CopyTextureToShader(texName + "Y", "_MapMaxPy");
            }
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
                gratingUpdateRequired = false;
                updateTimer += 0.05f;
            }
            else
                updateTimer += 0.01f;
        }

        void Awake()
        {
            if (syncedPlayPause != null)
                syncedPlayPause.State =  (int)particlePlayState;
            if (togPulseParticles != null)
                togPulseParticles.isOn = pulseParticles;
            if (slitWidthSlider != null)
            {
                slitWidthSlider.ValueSuffix = "mm";
                slitWidthSlider.DisplayScale = 0.1f; // Display in millimetres
                slitWidthSlider.SetLimits(0.1f, 20f);
                slitWidthSlider.SetValue(slitWidth);
                slitWidthSlider.Interactable = true;
            }
            if (slitHeightSlider != null)
            {
                slitHeightSlider.ValueSuffix = "mm";
                slitHeightSlider.DisplayScale = 0.1f; // Display in millimetres
                slitHeightSlider.SetLimits(0.1f, 20f);
                slitHeightSlider.SetValue(slitHeight);
                slitHeightSlider.Interactable = true;
            }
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
            if (particleMeshRend != null)
                matParticleFlow = particleMeshRend.material;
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
            if (slitWidthSlider != null)
            {
                slitWidthSlider.OnValueChanged.AddListener((float value) => SlitWidth = value);
            }
            if (slitHeightSlider != null)
            {
                slitHeightSlider.OnValueChanged.AddListener((float value) => SlitHeight = value);
            }
            if (slitPitchSlider != null)
            {
                slitPitchSlider.OnValueChanged.AddListener((float value) => SlitPitch = value);
            }
            if(rowPitchSlider != null)
            {
                rowPitchSlider.OnValueChanged.AddListener((float value) => RowPitch = value);
            }
            //Debug.Log("BScatter Start");
            SlitCount = slitCount;
            SlitWidth = slitWidth;
            SlitPitch = slitPitch;
            RowCount = rowCount;
            SlitHeight = slitHeight;
            RowPitch = rowPitch;
            SimScale = simScale;
            SpeedRange = speedRange;
            PulseParticles = pulseParticles;
            PulseWidth = pulseWidth;
            Visibility = visibility;
            reviewPulse();
            GratingOffset = gratingOffset;
            WallLimits = wallLimits;
            MaxParticleP = maxParticleP;
            MinParticleP = minParticleP;
            ParticleP = particleP;
            gratingUpdateRequired = true;
        }
    }
}