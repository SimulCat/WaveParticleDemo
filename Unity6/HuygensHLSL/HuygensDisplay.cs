// This script Controls the running of the experiment
using TMPro;
using UnityEngine;

namespace QuantumScatter
{

    public class HuygensDisplay : MonoBehaviour, IGratingSettingsClient
    {
        [SerializeField, Tooltip("CRT to generate phasemaps")]
        private Material matPhaseCRT;
        [SerializeField, Tooltip("CRT to generate diffraction Image")]
        private Material matImageCRT;
        public Material MatImageCrt { get => matImageCRT; }


        [SerializeField] private int slitCount = 2;
        [SerializeField] private int rowCount = 1;
        [SerializeField] private float slitWidth = 0.0001f;
        [SerializeField] private float slitHeight = 0.0001f;
        [SerializeField] private float slitPitch = 0.0005f;
        [SerializeField] private float rowPitch = 0.0005f;
        [SerializeField] GratingModel slitModel;
        [SerializeField,Tooltip("Distance from slits to screen")]
        private float slitsToScreen = 6.7f;
        [SerializeField,Tooltip("Screen dimensions in model")]
        private Vector2 screenDimensions = Vector2.one;
        [SerializeField,Tooltip("Initial Particle Momentum")]
        private float particleP = 1000; //Units
        [Header("Wavelength/Momentum Units")]
        [SerializeField, Tooltip("Scales control settings in mm to lengths in metres")]
        private float unitsToMetres = 0.001f;
        [SerializeField] private float lambda = 0.001f;
        [SerializeField] private TextMeshProUGUI lblLambda;

        [SerializeField]
        float intensity = 12;
        [SerializeField]
        float intensityMax = 20;
        [SerializeField] private ScatterType scatteringType;

        [SerializeField] private SyncedSlider intensityControl;

        //[SerializeField] private Slider3D evControl;

        [SerializeField] private GiantLaserModel laser;
        [SerializeField] private bool controlsActive = false;
        [SerializeField] private uint controlActivityFlags = 0;
        [SerializeField] private bool debug = false;

        [Tooltip("Set Scattering Shadow, Huygens, or Van Vliet/Duane")]

        [SerializeField] private Transform _targetScreen;
        [SerializeField] private GameObject _screenQuad;

        [SerializeField] private CustomRenderTexture phasePlaneCRT;
        [SerializeField] private CustomRenderTexture imageCRT;
        [SerializeField] private Color laserColour;
        [SerializeField] private Material _screenMaterial;
        private bool crtUpdateRequired = false;
        private bool phaseUpdateRequired = false;
        //private GameObject _rearQuad;

        [SerializeField] private Vector2 _gratingSize;


        private bool _gratingChanged = false;

        public float ScreenOffset
        {
            set
            {
                if (_targetScreen != null)
                {
                    Vector3 pos = _targetScreen.localPosition;
                    pos.x = value;
                    _targetScreen.localPosition = pos;
                }
            }
        }

        public float SlitsToScreen
        {
            get => slitsToScreen;
            set
            {
                if (slitsToScreen != value)
                {
                    if (matImageCRT != null)
                        matImageCRT.SetFloat("_Distance", value);
                    if (matPhaseCRT != null)
                        matPhaseCRT.SetFloat("_Distance", slitsToScreen);
                    crtUpdateRequired = true;
                    phaseUpdateRequired = true;
                }
                slitsToScreen = value;
            }
        }
        // cumulative position expectation functions for magnified image;
/*
        private float LatticeWidth
        {
            get
            {
                if (slitCount <= 0)
                    return 0;
                return (((slitCount - 1) * slitPitch) + slitWidth);
            }
        }

        private float LatticeHeight
        {
            get
            {
                if (rowCount <= 0)
                    return 0;
                return (((rowCount - 1) * rowPitch) + slitHeight);
            }
        }
*/
        public float Intensity
        {
            get => intensity;
            set
            {
                value = Mathf.Clamp(value, 0f, intensityMax);
                intensity = value;
                //if (matImageCRT != null)
                //    matImageCRT.SetFloat("_Visibility", intensity);
                crtUpdateRequired = true;
            }
        }

        public float Lambda
        {
            get => lambda;
            set
            {
                phaseUpdateRequired |= value != lambda;
                lambda = value;
                if (lblLambda != null)
                {
                    lblLambda.text = string.Format("λ={0}{1}", QM.ToEngineeringNotation(lambda), "m");
                }
                if (matPhaseCRT != null)
                    matPhaseCRT.SetFloat("_Wavelength", lambda);
            }
        }

        public float ParticleP
        {
            get => particleP;
            set
            {
                if (value != particleP)
                {
                    particleP = value;
                    Lambda = 1.0f / particleP;
                    crtUpdateRequired = true;
                }
            }
        }

        public Color LaserColour
        {
            get => laserColour;
            set
            {
                crtUpdateRequired = laserColour != value;
                laserColour = value;
                if (laser != null)
                {
                    laser.LaserColor = value;
                }
                if (!controlsActive && _screenMaterial != null)
                {
                    _screenMaterial.color = value;
                    if (_screenMaterial.HasProperty("_EmissionColor"))
                        _screenMaterial.SetColor("_EmissionColor", value * 2f);
                }
            }
        }

        public int RowCount
        {
            set
            {
                if (value != rowCount)
                {
                    _gratingChanged = true;
                    crtUpdateRequired = true;
                }

                rowCount = value;
            }
            get { return rowCount; }
        }

        public int SlitCount
        {
            set
            {
                if (value != slitCount)
                {
                    _gratingChanged = true;
                    crtUpdateRequired = true;
                }
                slitCount = value;
            }
            get { return slitCount; }
        }


        public float SlitWidth
        {
            set
            {
                if (slitWidth != value)
                {
                    _gratingChanged = true;
                    crtUpdateRequired = true;
                }
                slitWidth = value;
            }
            get { return slitWidth; }
        }
        public float SlitPitch
        {
            get => slitPitch;
            set
            {
                if (slitPitch != value)
                {
                    crtUpdateRequired = true;
                    _gratingChanged = true;
                }
                //if (matImageCRT != null)
                //    matImageCRT.SetFloat("_SlitPitch", slitPitch);
                slitPitch = value;
            }
        }
        public float SlitHeight
        {
            get => slitHeight;
            set
            {
                if (slitHeight != value)
                {
                    _gratingChanged = true;
                    crtUpdateRequired = true;
                }
                slitHeight = value;
                //if (matImageCRT != null)
                //    matImageCRT.SetFloat("_SlitHeight", slitHeight);
            }
        }

        public float RowPitch
        {
            get => rowPitch; 
            set
            {
                if (rowPitch != value)
                {
                    _gratingChanged = true;
                    crtUpdateRequired = true;
                }
                rowPitch = value;
                //if (matImageCRT != null)
                //    matImageCRT.SetFloat("_RowPitch", rowPitch);
            }
        }

        public void UpdateGratingSettings(int slits, int rows, float slitWide, float slitHigh, float slitInterval, float rowInterval)
        {
            RowCount = rows;
            SlitCount = slits;
            SlitWidth = slitWide * unitsToMetres;
            SlitHeight = slitHigh * unitsToMetres;
            SlitPitch = slitInterval * unitsToMetres;
            RowPitch = rowInterval * unitsToMetres;
            _gratingSize.x = (slitPitch * (slitCount - 1)) + slitWidth;

            if (rowCount <= 0)
                _gratingSize.y = slitPitch;
            else
                _gratingSize.y = (rowPitch * (rowCount - 1)) + slitHeight;
            if (slitModel != null)
                slitModel.UpdateGratingSettings(slits, rows, slitWidth, slitHeight, slitPitch, rowPitch);
        }

        // Calculate scale of fourier transform factor Pi*d/lambda in pixels need (Sinc(Pi*W*sin(theta)/lambda))^2*((Sin(n*Pi*d*(sin(theta))/lambda)/(Sin*Pi*d*(Sin(theta))))^2
        // i.e. how many slitWidth across gives theta where sine(theta) = lambda\d;
        // Then that many pixels needs to be Pi in the transform as that is the first minimum in single slit


        private void setCRTParams()
        {
            if (matImageCRT != null)
            {
                matImageCRT.SetFloat("_Distance", slitsToScreen);
                matImageCRT.SetFloat("_MapWidth", screenDimensions.x*1.25f);
                matImageCRT.SetFloat("_MapHeight", screenDimensions.y*1.25f);
                matImageCRT.SetFloat("_ScreenWidth", screenDimensions.x);
                matImageCRT.SetFloat("_ScreenHeight", screenDimensions.y);
                matImageCRT.SetInteger("_SlitCount", slitCount);
                matImageCRT.SetInteger("_RowCount", rowCount);
                matImageCRT.SetFloat("_SlitWidth", slitWidth);
                matImageCRT.SetFloat("_SlitHeight", slitHeight);
                matImageCRT.SetFloat("_SlitPitch", slitPitch);
                matImageCRT.SetFloat("_RowPitch", rowPitch);
            }
        }

        private void setPhaseCRTParams()
        {
            if (matPhaseCRT != null)
            {
                matPhaseCRT.SetFloat("_Wavelength", lambda);
                matPhaseCRT.SetFloat("_MapWidth", screenDimensions.x * 1.25f);
                matPhaseCRT.SetFloat("_MapHeight", screenDimensions.y * 1.25f);
                matPhaseCRT.SetFloat("_Distance", slitsToScreen);
            }
        }

        public void checkControlFlag(int nFlag, bool isActive)
        {
            uint mask = (uint)1 << nFlag;
            if (isActive)
                controlActivityFlags |= mask;
            else
                controlActivityFlags &= ~mask;
            bool controlIsActive = (controlActivityFlags != 0);
            if (controlsActive != controlIsActive)
            {
                controlsActive = controlIsActive;
                if (controlsActive)
                {
                    if (holdControls)
                    {
                        if (laser != null)
                        {
                            laser.LaserOn = false;
                        }
                        if (_screenMaterial != null)
                            _screenMaterial.color = Color.clear;
                    }
                }
                else
                {
                    if (laser != null)
                    {
                        laser.LaserOn = true;
                        if (_screenMaterial != null)
                        {
                            _screenMaterial.color = laserColour;
                            if (_screenMaterial.HasProperty("_EmissionColor"))
                                _screenMaterial.SetColor("_EmissionColor", laserColour * 2f);
                        }

                    }
                }
            }
            if (debug)
                DebugUI.Log($"CheckControlFlag: Flag #{nFlag}={isActive} Active={controlsActive} ControlFlags={controlActivityFlags}");
        }


        private void setCRTPass(ScatterType scatterType)
        {
            if (imageCRT == null)
                return;
            crtUpdateRequired |= scatteringType != scatterType;
            scatteringType = scatterType;
            switch (scatterType)
            {
                case ScatterType.Shadow:
                    imageCRT.shaderPass = 1;
                    break;
                case ScatterType.Huygens:
                default:
                    imageCRT.shaderPass = 0;
                    break;
            }
        }
        [SerializeField]
        private bool holdControls = false;
        private static bool _initialized = false;

        private ScatterType _currentScatterType = (ScatterType)(-1);
        void Update()
        {
            if (!_initialized)
                StartUp();
            if (scatteringType != _currentScatterType)
            {
                _currentScatterType = scatteringType;
                setCRTPass(scatteringType);
                crtUpdateRequired = true;
            }
            if (_gratingChanged)
            {
                _gratingChanged = false;
                crtUpdateRequired = true;
            }
            if (phaseUpdateRequired)
            {
                phaseUpdateRequired = false;
                if (phasePlaneCRT != null)
                {
                    setPhaseCRTParams();
                    phasePlaneCRT.Update(1);
                    crtUpdateRequired = true;
                    return;
                }
            }
            if (holdControls && controlsActive)
                return;
            if (crtUpdateRequired)
            {
                setCRTParams();
                crtUpdateRequired = false;
                if (imageCRT != null)
                {
                    imageCRT.Update(1);
                }
            }
        }

        void StartUp()
        {
            SlitWidth = slitWidth;
            SlitHeight = slitHeight;
            Intensity = intensity;
            _initialized = true;
            crtUpdateRequired = true;
        }

        public void Awake()
        {
            if (intensityControl != null)
            {
                intensity = Mathf.Clamp(intensity,0,intensityMax);
                intensityControl.SetLimits(0, intensityMax);
                intensityControl.SetValue(intensity);
            }
            controlActivityFlags = 0;
            if (_targetScreen == null)
                _targetScreen = transform.parent.Find("Target Screen");
            if (_targetScreen != null)
            {
                foreach (Transform tmpXfrm in _targetScreen)
                {
                    if (tmpXfrm.name == "Front" && _screenQuad == null)
                    {
                        _screenQuad = tmpXfrm.gameObject;
                    }
                }
            }

            if (_screenQuad != null)
            {
                screenDimensions = new Vector2(_screenQuad.transform.localScale.x, _screenQuad.transform.localScale.y);
                _screenMaterial = _screenQuad.GetComponent<MeshRenderer>().material;
            }
            // Calculate parameters
            if (imageCRT != null)
            {
                imageCRT.Release();
                if (matImageCRT != null)
                    imageCRT.material = matImageCRT;
                imageCRT.autoGenerateMips = false;
                imageCRT.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                imageCRT.enableRandomWrite = false;
                imageCRT.doubleBuffered = false;
                imageCRT.initializationMode = CustomRenderTextureUpdateMode.OnDemand;
                imageCRT.updateMode = CustomRenderTextureUpdateMode.OnDemand;
                imageCRT.Create();
            }
            if (phasePlaneCRT != null)
            {
                phasePlaneCRT.Release();
                if (matPhaseCRT != null)
                    phasePlaneCRT.material = matPhaseCRT;
                phasePlaneCRT.autoGenerateMips = false;
                phasePlaneCRT.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                phasePlaneCRT.enableRandomWrite = false;
                phasePlaneCRT.doubleBuffered = false;
                phasePlaneCRT.initializationMode = CustomRenderTextureUpdateMode.OnDemand;
                phasePlaneCRT.updateMode = CustomRenderTextureUpdateMode.OnDemand;
                phasePlaneCRT.Create();
            }
            _initialized = false;
        }
        public void Start()
        {
            if (intensityControl != null)
            {
                intensityControl.onValueChanged.AddListener((float v) => Intensity = v);
            } 
            StartUp();
        }
    }
}