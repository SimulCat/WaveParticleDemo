using UnityEngine;
/// <summary>
///  Adapted from Spontaneous Simulations youtube example for a compute shader version of the wave equation
/// </summary>

namespace QuantumScatter
{

    [RequireComponent(typeof(MeshRenderer))]

    public class WaveManager : MonoBehaviour
    {
        enum WaveDisplayMode
        {
            Amplitude = 0,
            AmplitudeSquared,
            Energy,
            Velocity,
            VSquared
        }
        [SerializeField] CRTQuantumUI particleSim;
        private MeshRenderer waveMesh;
        [SerializeField]
        private ComputeShader waveCompute;
        [SerializeField]
        private CustomRenderTexture obstaclesTex;
        [Header("Slits")]
        [SerializeField]
        private WaveSlitControls gratingControl;
        [SerializeField]
        private Material tankMaterial;
        [SerializeField]
        private Color TankHeightColour = Color.white;
        [SerializeField]
        private Color TankAmpSqColour = Color.blue;
        [SerializeField]
        private Color TankFlowColour = Color.red;

        [Header("Stimulus")]
        [Tooltip("X=pos,Y=length")]
        public Vector2Int EffectXY;
        [SerializeField]
        private Vector4 effect;
        [SerializeField]
        private Vector4 effectPhase;
        [Range(0f, 3f), SerializeField]
        float frequency = 0.5f;
        [Range(1, 10), SerializeField]
        int pulseLength = 10;
        [SerializeField] bool isPulsed = false;

        [Header("Controls")]
        [SerializeField] SyncedSlider freqSlider;
        [SerializeField] float maxFrequency = 3f;
        [SerializeField] float minFrequency = 0.5f;
        public float MaxFrequency { get => maxFrequency; }
        public float MinFrequency { get => minFrequency; private set => minFrequency = value; }
        float LambdaPixels { get => waveSpeedPixels / Mathf.Clamp(frequency, minFrequency, maxFrequency); }

        public float WaveSpeed
        {
            get
            {
                return (waveSpeedPixels * dimensions.x) / resolution.x;
            }
        }

        [SerializeField] SyncedSlider waveStrengthSlider;
        [SerializeField] SyncedSlider intensitySlider;
        [SerializeField] SyncedToggleGroup selectDisplayMode;
        [SerializeField] SyncedToggle togglePulsed;


        private RenderTexture WnState, Wnm1State, Wnp1State, WRender, WDisplacement;

        [SerializeField]
        private Vector2 dimensions = new(2.4f, 1.5f);
        public Vector2 Dimensions { get => dimensions; set { dimensions = value; } }
        [SerializeField]
        private Vector2Int resolution = new(2048, 1280);
        public Vector2Int Resolution { get => resolution; private set { resolution = value; } }

        [SerializeField]
        Material waveMaterial;
        [SerializeField]
        Material obstacleMaterial;
       // IMenuClick vectorDisplay;

        [SerializeField]
        WaveDisplayMode displayMode = WaveDisplayMode.Amplitude;
        private WaveDisplayMode DisplayMode
        {
            get => displayMode;
            set
            {
                //Debug.Log("Display Mode: " + value);
                displayMode = value;
                UpdateTank();
            }
        }

        [SerializeField, Range(1f, 6f)]
        private float colourIntensity = 3;

        public float ColourIntensity
        {
            get => colourIntensity;
            set
            {
                if (colourIntensity != value)
                {
                    colourIntensity = value;
                }
            }
        }

        [SerializeField, ColorUsage(true, true)]
        Color WaveColour = Color.magenta;
        [SerializeField, ColorUsage(true, true)]
        Color BaseColour = Color.magenta;
        [SerializeField, ColorUsage(true, true)]
        Color VelocityColour = Color.cyan;
        [SerializeField, Range(0f, 1f)]
        float waveStrength = 0.3f;
        public float WaveStrength
        {
            get => waveStrength;
            set
            {
                if (waveStrength != value)
                {
                    if (waveMaterial != null)
                        waveMaterial.SetFloat("_WaveStrength", waveStrength / 10f);
                    waveStrength = value;
                }
            }
        }

        [Header("Wave parameters")]

        public float CFL = 0.5f;
        float CFLSq = 0.25f;
        float AbsorbFactor = 0.25f;
        public float waveSpeedPixels = 40; // Speed

        float dt; // Time step

        float period = 1;
        float effectTime = 0;
        int effectCycleCount = 0;
        //[SerializeField] 
        private float lambda;
        private float lambdaEffect = 1;
        private float lambdaEffectBar = 1 / Mathf.PI;

        public int PulseLength
        {
            get => pulseLength;
            set => pulseLength = value;
        }
        public float Frequency
        {
            get => frequency;
            set
            {
                value = Mathf.Clamp(value, minFrequency, maxFrequency);
                period = 1 / value;
                if (frequency != value)
                {
                    frequency = value;
                    Lambda = WaveSpeed * period;
                }
            }
        }

        public float lambdaMax;
        private float LambdaMax
        {
            get => lambdaMax;
            set
            {
                lambdaMax = value;
                if (particleSim != null)
                    particleSim.MinParticleP = 1 / lambdaMax;
            }
        }

        private float lambdaMin;
        public float LambdaMin
        {
            get => lambdaMin;
            set
            {
                lambdaMin = Mathf.Max(value, 0.0001f);
                if (particleSim != null)
                    particleSim.MaxParticleP = 1 / lambdaMin;
            }
        }

        public float Lambda
        {
            get => lambda;
            set
            {
                lambda = Mathf.Max(value, 0.0001f);
                if (particleSim != null)
                    particleSim.ParticleP = 1 / lambda;
            }
        }

        public float WaveSpeedPixels
        {
            get => waveSpeedPixels;
            set
            {
                value = Mathf.Clamp(value, 1, 50);
                if (value != waveSpeedPixels)
                {
                    waveSpeedPixels = value;
                }
            }
        }

        public void onIntensityChanged(float value)
        {
            colourIntensity = value;
        }


        void CalcParameters()
        {
            Frequency = frequency;
            lambdaEffect = waveSpeedPixels * period;
            lambdaEffectBar = lambdaEffect / (Mathf.PI * 2);
            CFLSq = CFL * CFL;
            AbsorbFactor = (CFL - 1) / (1 + CFL);
            dt = CFL / waveSpeedPixels;
        }
        private void Awake()
        {
            if (selectDisplayMode != null)
                selectDisplayMode.State = (int)displayMode;
            if (gratingControl != null)
            {
                gratingControl.TankWidth = Dimensions.y;
                gratingControl.TankLength = Dimensions.x;
                //     vectorDisplay = GetComponentInChildren<DisplayWaveVectors>() as IMenuClick;
            }


            if (togglePulsed != null)
            {
                togglePulsed.isOn = isPulsed;
            }
            if (freqSlider != null)
            {
                freqSlider.SetLimits(minFrequency,maxFrequency);
                freqSlider.SetValue(frequency);
            }

            if (waveStrengthSlider != null)
            {
                waveStrengthSlider.SetLimits(0,1);
                waveStrengthSlider.SetValue(waveStrength);
            }

            if (intensitySlider != null)
            {
                intensitySlider.SetLimits(1, 6);
                intensitySlider.SetValue(colourIntensity);
            }

        }

        private void UpdateTank()
        {
            if (tankMaterial == null)
                return;
            Color theColour = TankHeightColour;
            switch (displayMode)
            {
                case WaveDisplayMode.Velocity: // Velocity
                case WaveDisplayMode.VSquared: // Velocity Squared
                case WaveDisplayMode.AmplitudeSquared: // Velocity Squared
                    theColour = TankAmpSqColour;
                    break;
                case WaveDisplayMode.Energy: // Both Squared
                    theColour = TankFlowColour;
                    break;
                default:
                    theColour = TankHeightColour;
                    break;
            }
            tankMaterial.EnableKeyword("_EMISSION");
            tankMaterial.SetColor("_EmissionColor", theColour);
        }

        // Start is called before the first frame update
        private bool isStarted = false;
        public bool IsStarted { get => isStarted; private set => isStarted = value; }

        private void onSlitsModified(Vector3 value)
        {
            // Update slit CRT image
            float metresToPixels = resolution.x / dimensions.x;
            float pitchPx = value.z * metresToPixels;
            float widthPx = value.y * metresToPixels;
            if (obstacleMaterial != null)
            {
                obstacleMaterial.SetInteger("_SlitCount", Mathf.RoundToInt(value.x));
                obstacleMaterial.SetFloat("_SlitWidth", widthPx);
                obstacleMaterial.SetFloat("_SlitPitch", pitchPx);
                if (gratingControl != null)
                {
                    float slitThick = gratingControl.ApertureThickness*metresToPixels;
                    obstacleMaterial.SetFloat("_SlitThickness", slitThick);
                    float tankHalf = dimensions.x * .5f;
                    float slitOffset = tankHalf - gratingControl.transform.localPosition.x;
                    slitOffset *= metresToPixels;
                    obstacleMaterial.SetFloat("_SlitOffset", slitOffset );
                }
            }
            if (obstaclesTex != null)
            {
                obstaclesTex.Update();
            }
        }
        void Start()
        {
            if (gratingControl != null)
                gratingControl.OnSlitsModified.AddListener(onSlitsModified);
            if (togglePulsed != null)
            {
                togglePulsed.OnValueChanged.AddListener((v) => isPulsed = v);
            }

            if (freqSlider != null)
            {
                freqSlider.OnValueChanged.AddListener((v) => Frequency = v);
            }

            if (waveStrengthSlider != null)
            {
                waveStrengthSlider.OnValueChanged.AddListener((v) => WaveStrength = v);
            }

            if (intensitySlider != null)
            {
                intensitySlider.OnValueChanged.AddListener((v)=> ColourIntensity = v);
            }

            LambdaMin = WaveSpeed / maxFrequency;
            LambdaMax = WaveSpeed / minFrequency;

            if (selectDisplayMode != null)
            {
                selectDisplayMode.OnSelectionChanged.AddListener((int value) => DisplayMode = (WaveDisplayMode)value);
            }
            DisplayMode = displayMode;
            CalcParameters();
            InitializeTexture(ref WRender, resolution);
            InitializeTexture(ref WDisplacement, resolution);
            InitializeTexture(ref WnState, resolution);
            InitializeTexture(ref Wnm1State, resolution);
            InitializeTexture(ref Wnp1State, resolution);

            //obstaclesTex.Create();
            if (obstaclesTex != null)
            {
                //DebugUI.Log($"WaveManager: obstaclesTex found with\nresolution {obstaclesTex.width}x{obstaclesTex.height}");
                obstacleMaterial = obstaclesTex.material;
            }
            else
                DebugUI.LogWarning($"{gameObject.name}-WaveManager: obstaclesTex not found");
            if (waveMesh == null)
                waveMesh = gameObject.GetComponent<MeshRenderer>();
            if (waveMesh != null)
            {
                waveMaterial = waveMesh.material;
                Vector3 planeSize = waveMesh.transform.localScale;

                //waveMaterial.mainTexture = NAbs;
                waveMaterial.mainTexture = WRender;
                waveMaterial.SetFloat("_WaveStrength", waveStrength / 10);

                waveMaterial.SetTexture("_DisplacementTex", WDisplacement);
            }
            isStarted = true;
        }

        void InitializeTexture(ref RenderTexture tex, Vector2Int res)
        {
            // Use a signed normal render texture to allow wave displacement +-
            tex = new RenderTexture(res.x, res.y, 1, UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat)
            {
                enableRandomWrite = true
            };
            tex.Create();
        }

        void DisplayWaves()
        {
            int kernel = waveCompute.FindKernel("CSRender");
            if (kernel >= 0)
            {
                waveCompute.SetInt("displayMode", (int)displayMode);
                waveCompute.SetVector("waveColour", (Vector4)(WaveColour * colourIntensity));
                waveCompute.SetVector("baseColour", (Vector4)(BaseColour * colourIntensity));
                waveCompute.SetVector("velocityColour", (Vector4)(VelocityColour * colourIntensity));
                waveCompute.SetFloat("lambdaEffectBar", lambdaEffectBar);

                waveCompute.SetTexture(kernel, "obstaclesTex", obstaclesTex);
                waveCompute.SetTexture(kernel, "WnState", WnState);
                waveCompute.SetTexture(kernel, "Wnp1State", Wnp1State);
                waveCompute.SetTexture(kernel, "WRender", WRender);
                waveCompute.SetTexture(kernel, "WDisplacement", WDisplacement);
                waveCompute.Dispatch(kernel, resolution.x / 8, resolution.y / 8, 1);
            }
        }

        void UpdateWaves(float dt)
        {
            effectTime += dt;
            effectPhase.w = 1;
            if (effectTime > period)
            {
                effectTime -= period;
                effectPhase.w = 0;
                effectCycleCount++;
            }
            effectPhase.z = Mathf.Sin(effectTime * 2 * Mathf.PI * frequency);
            if (effectCycleCount >= 2 * pulseLength)
                effectCycleCount = 0;
            if (isPulsed)
            {
                if (effectCycleCount > pulseLength)
                    effectPhase.z = 0;
            }
            //waveCompute.SetFloat("dispersion", dispersion);
            waveCompute.SetFloat("CFLSquared", CFLSq);
            waveCompute.SetFloat("CFLAbsorb", AbsorbFactor);
            waveCompute.SetFloat("CFL", CFL);

            waveCompute.SetVector("resolution", new Vector4(resolution.x, resolution.y, 0, 0));
            waveCompute.SetVector("effect", effect);
            waveCompute.SetVector("effectPhase", effectPhase);

            int kernel = waveCompute.FindKernel("CSAbsorb");
            waveCompute.SetTexture(kernel, "WnState", WnState);
            waveCompute.SetTexture(kernel, "Wnp1State", Wnp1State);
            waveCompute.SetTexture(kernel, "obstaclesTex", obstaclesTex);
            waveCompute.Dispatch(kernel, resolution.x / 8, resolution.y / 8, 1);

            Graphics.CopyTexture(WnState, Wnm1State);
            Graphics.CopyTexture(Wnp1State, WnState);

            kernel = waveCompute.FindKernel("CSMain");
            waveCompute.SetTexture(kernel, "Wnm1State", Wnm1State);
            waveCompute.SetTexture(kernel, "WnState", WnState);
            waveCompute.SetTexture(kernel, "Wnp1State", Wnp1State);
            waveCompute.Dispatch(kernel, resolution.x / 8, resolution.y / 8, 1);
        }
        double waveTime = 0;
        double updateTime = 0;
        float prevFrequency = -1;
        float prevcPixels = -1;
        float currentGratingWidth = 0;
        float intervalTime = 0;
        void Update()
        {
            if (!gameObject.activeSelf)
                return;
            float delta = Time.deltaTime;
            waveTime += delta;
            intervalTime -= delta;
            if (intervalTime < 0)
            {
                intervalTime = 0.33f;
                if ((prevFrequency != frequency) || (prevcPixels != waveSpeedPixels))
                {
                    CalcParameters();
                    prevFrequency = frequency;
                    prevcPixels = waveSpeedPixels;
                    period = 1 / frequency;
                    Lambda = WaveSpeed * period;
                }
                effect.x = EffectXY.x;
                if (gratingControl != null)
                {
                    if (currentGratingWidth != gratingControl.GratingWidth)
                    {
                        currentGratingWidth = gratingControl.GratingWidth;
                        int effectLen = Mathf.FloorToInt(Mathf.Clamp01(currentGratingWidth / Dimensions.y) * Resolution.y);
                        effect.y = Mathf.Floor(Mathf.Clamp(Resolution.y / 2 - (effectLen / 2 + (3 * LambdaPixels)), 0, Resolution.y / 2));
                        effect.z = Resolution.y - effect.y;
                    }
                }
                else
                {
                    effect.y = 0;
                    effect.z = Resolution.y - 1;
                }
            }
            while (updateTime < waveTime)
            {
                updateTime += dt;
                UpdateWaves(dt);
            }
            DisplayWaves();
        }
    }
}