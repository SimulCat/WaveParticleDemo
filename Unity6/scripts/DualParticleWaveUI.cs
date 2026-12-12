using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace QuantumScatter
{
    public class DualParticleWaveUI : MonoBehaviour
    {
        [Header("Demo Handlers")]
        [SerializeField]
        CRTQuantumUI particleSim;
        
        [SerializeField]
        private VectorDiagram vectorDrawing;

        [SerializeField]
        CustomRenderTexture waveCRT;
        [SerializeField]
        SlitFrame waveFrame;
        [SerializeField]
        Vector2Int waveCrtSizePx = new Vector2Int(1024, 640);
        [SerializeField]
        Vector2 waveCrtDims = new Vector2(2.56f, 1.6f);
        [SerializeField] private WaveDisplayUI waveDisplayUI;

        [Header("Grating Properties")]
        [SerializeField, Tooltip("Scales control settings in mm to lengths in metres")]
        private float lambdaToMetres = 0.001f;
        [SerializeField] string lambdaUnits = "mm";
        [SerializeField]
        private int slitCount;
        [SerializeField]
        private float slitWidth;
        [SerializeField]
        private float slitPitch;
        [SerializeField, Range(1, 5)]
        private float simScale;
        [SerializeField]
        private float particleMomentum;
        [SerializeField]
        private float lambda;

        //[SerializeField]
        private bool crtUpdateRequired;

        [Header("UI Elements")]
        // UI
        // UI
        [SerializeField] private SyncedSlider pitchSlider;
        [SerializeField] private SyncedSlider widthSlider;
        [SerializeField] private SyncedSlider momentumSlider;
        [SerializeField] private TextMeshProUGUI lblMomentum;
        [SerializeField] private TextMeshProUGUI lblLambda;
        [SerializeField] private SyncedSlider scaleSlider;
        [SerializeField] private float waveSpeed = 10;
        [SerializeField] private SyncedIncDec selectSlitNumber;
        [SerializeField] private TextMeshProUGUI lblSlitCount;

        [Header("Wavelength Range Properties")]
        [SerializeField] private float minLambda = 20;
        [SerializeField] private float maxLambda = 100;
        [Header("Constants"), SerializeField]

        private int MAX_SLITS = 17;

        [Header("Working Value Feedback")]
        [SerializeField] Vector2 minMaxMomentum = new Vector2(1, 10);
        //[SerializeField]
        Material matWaveCRT;
        //[SerializeField]
        private float waveMeshScale = 1; // Scales UI control values for wavelength and grating dimensions to CRT gridpoints units
        [SerializeField]
        Color displayColour;

        public Color DisplayColour
        {
            get => displayColour;
            set
            {
                displayColour = value;
                {
                    if (waveDisplayUI != null)
                        waveDisplayUI.FlowColour = displayColour;
                    if (waveFrame != null)
                        waveFrame.FrameColour = displayColour;
                }
            }
        }
        private void SetColour()
        {
            float frac = Mathf.InverseLerp(minMaxMomentum[0], minMaxMomentum[1], particleMomentum);
            Color dColour = QM.momentumColour(frac);
            DisplayColour = dColour;
        }

        private void updateLambda()
        {
            if (lblLambda != null)
                lblLambda.text = string.Format("λ={0:0.0}{1}", lambda,lambdaUnits);
            if (matWaveCRT != null)
            {
                matWaveCRT.SetFloat("_Lambda", lambda * waveMeshScale);
                crtUpdateRequired = true;
            }
            if (vectorDrawing != null)
                vectorDrawing.Lambda = lambda;
            if (waveDisplayUI != null)
                waveDisplayUI.Frequency = waveSpeed / lambda;
        }

        private void initSimulations()
        {
            minMaxMomentum = new Vector2(1 / (maxLambda * lambdaToMetres), 1 / (minLambda * lambdaToMetres));
            if (particleSim != null)
            {
                particleSim.MaxParticleP = minMaxMomentum[1];
                particleSim.MinParticleP = minMaxMomentum[0];
                particleSim.SimScale = simScale;
            }
            if (matWaveCRT != null)
            {
                matWaveCRT.SetInteger("_SlitCount", slitCount);
                matWaveCRT.SetFloat("_SlitWidth", slitWidth * waveMeshScale);
                matWaveCRT.SetFloat("_SlitPitch", slitPitch * waveMeshScale);
                matWaveCRT.SetFloat("_Scale", simScale);
                waveCRT.Update(1);
            }
            crtUpdateRequired = false;
        }

        public int SlitCount
        {
            get => slitCount;
            set
            {
                if (value < 1)
                    value = 1;
                else if (value > MAX_SLITS)
                    value = MAX_SLITS;
                crtUpdateRequired |= value != slitCount;
                slitCount = value;
                if (lblSlitCount != null)
                    lblSlitCount.text = value.ToString();
                if (vectorDrawing != null)
                    vectorDrawing.SlitCount= slitCount;
                if (particleSim != null)
                    particleSim.SlitCount = slitCount;
                if (matWaveCRT != null)
                    matWaveCRT.SetInteger("_SlitCount", slitCount);
            }
        }

        public float SlitWidth
        {
            get => slitWidth;
            set
            {
                crtUpdateRequired |= value != slitWidth;
                slitWidth = value;
                if (vectorDrawing != null)
                    vectorDrawing.SlitWidth= slitWidth;
                if (particleSim != null)
                    particleSim.SlitWidth = slitWidth * lambdaToMetres;
                if (matWaveCRT != null)
                    matWaveCRT.SetFloat("_SlitWidth", slitWidth * waveMeshScale);
            }
        }

        public float SlitPitch
        {
            get => slitPitch;
            set
            {
                crtUpdateRequired |= value != slitPitch;
                slitPitch = value;
                if (vectorDrawing != null)
                    vectorDrawing.SlitPitch= slitPitch;
                if (particleSim != null)
                    particleSim.SlitPitch = slitPitch * lambdaToMetres;
                if (matWaveCRT != null)
                    matWaveCRT.SetFloat("_SlitPitch", slitPitch * waveMeshScale);
            }
        }

        public float SimScale
        {
            get => simScale;
            set
            {
                crtUpdateRequired |= simScale != value;
                simScale = value;
                if (particleSim != null)
                    particleSim.SimScale = simScale;
                if (matWaveCRT != null)
                    matWaveCRT.SetFloat("_Scale", simScale);
            }
        }

        public float MinLambda
        {
            get => minLambda;
            set
            {
                minLambda = Mathf.Max(value, 10); // !! Hard coded to 10mm
                if (particleSim != null)
                    particleSim.MaxParticleP = 1 / (minLambda * lambdaToMetres);
            }
        }

        // p = 1/lambda * lambdaToMetres

        public float ParticleMomentum
        {
            get => particleMomentum;
            set
            {
                particleMomentum = Mathf.Clamp(value, minMaxMomentum.x, minMaxMomentum.y);
                if (lblMomentum != null)
                    lblMomentum.text = string.Format("p={0:0.0}", particleMomentum);
                Lambda = 1 / (particleMomentum*lambdaToMetres); 

                SetColour();
                if (particleSim != null)
                {
                    particleSim.ParticleP = particleMomentum;
                }
            }
        }
        public float Lambda
        {
            get => lambda;
            set
            {
                lambda = Mathf.Clamp(value, minLambda, maxLambda);
                SetColour();
                updateLambda();
            }
        }

        bool started = false;
        float timeCount = 1;
        private void Update()
        {
            timeCount -= Time.deltaTime;
            if (timeCount > 0)
                return;
            timeCount += 0.0333f;
            if (!crtUpdateRequired)
                return;
            crtUpdateRequired = false;
            if (waveCRT != null)
                waveCRT.Update(1);
            if (started)
                return;
            if (waveDisplayUI != null)
                waveDisplayUI.FlowColour = displayColour;
        }

        private void Awake()
        {
            if (selectSlitNumber != null)
            {
                selectSlitNumber.MinValue = 1;
                selectSlitNumber.MaxValue = MAX_SLITS;
                selectSlitNumber.Value = slitCount;
            }
            if (widthSlider != null)
            {
                widthSlider.MinValue = 10;
                widthSlider.MaxValue = 75;
                widthSlider.SetValue(slitWidth);
            }
            if (pitchSlider != null)
            {
                pitchSlider.MinValue = 40;
                pitchSlider.MaxValue = 300;
                pitchSlider.SetValue(slitPitch);
            }
            if (momentumSlider != null)
            {
                minMaxMomentum = new Vector2(1 / (maxLambda * lambdaToMetres), 1 / (minLambda * lambdaToMetres));
                particleMomentum = Mathf.Clamp(1/(lambda*lambdaToMetres), minMaxMomentum[0], minMaxMomentum[1]);
                momentumSlider.MinValue = minMaxMomentum[0];
                momentumSlider.MaxValue = minMaxMomentum[1];
                momentumSlider.SetValue(particleMomentum);
            }
            if (scaleSlider != null)
            {
                scaleSlider.MinValue = 1;
                scaleSlider.MaxValue = 5;
                scaleSlider.SetValue(simScale);
            }

            if (waveCRT != null)
            {
                matWaveCRT = waveCRT.material;
                waveCrtSizePx = new Vector2Int(waveCRT.width, waveCRT.height);
            }
        }

        void Start()
        {

            if (selectSlitNumber != null)
            {
                selectSlitNumber.OnValue.AddListener((int value) => SlitCount = value);
            }
            if (widthSlider != null)
            {
                widthSlider.OnValueChanged.AddListener((float value) => SlitWidth = value);
            }
            if (pitchSlider != null)
            {
                pitchSlider.OnValueChanged.AddListener((float value) => SlitPitch = value);
            }
            if (momentumSlider != null)
            {
                momentumSlider.OnValueChanged.AddListener((float value) => ParticleMomentum = value);
            }
            if (scaleSlider != null)
            {
                scaleSlider.OnValueChanged.AddListener((float value) => SimScale = value);
            }

            waveMeshScale = lambdaToMetres * waveCrtSizePx.y / (waveCrtDims.y > 0 ? waveCrtDims.y : 1);

            initSimulations();
            if (waveFrame != null)
            {
                waveFrame.SimSize = waveCrtDims;
                waveFrame.FrameColour = displayColour;
            }
            SlitCount = slitCount;
            SlitWidth = slitWidth;
            SlitPitch = slitPitch;
            Lambda = lambda;
            ParticleMomentum = particleMomentum;
            SimScale = simScale;
            SetColour();
        }
    }
}

