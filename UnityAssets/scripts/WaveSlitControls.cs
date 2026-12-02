using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace WaveParticleSim
{
    public class WaveSlitControls : MonoBehaviour
    {
        [SerializeField] CRTQuantumUI particleSim;
        [SerializeField] Transform barPrefab;
        //[SerializeField] Transform borderPrefab;
        [SerializeField] float tankWidth;
        [SerializeField] float tankLength;
        [SerializeField] float barHeight;
        [SerializeField] float barThickness;
        [SerializeField] int apertureCount;

        [SerializeField] float apertureWidth;
        [SerializeField] float aperturePitch;
        [SerializeField] SlitBarrier[] slitBarriers;
        [SerializeField] SyncedIncDec incDecApertureCount;
        [SerializeField] SyncedSlider SlitWidthSlider;
        [SerializeField] SyncedSlider SlitPitchSlider;
        [SerializeField] TextMeshProUGUI labelSlits;
        [SerializeField] private UnityEvent<Vector3> onSlitsModified;
        public UnityEvent<Vector3> OnSlitsModified
        { get => onSlitsModified; }
        
        [Header("Serialized for inspector")]
        [SerializeField]
        float _maxSlitPitch = 0.0f;
        float _minSlitPitch = 0.0f;
        [SerializeField]
        float _minSlitWidth = 0.01f;
        [SerializeField]
        float _maxSlitWidth = 0.01f;
        public float BarHeight { get => barHeight; private set => barHeight = value; }
        void setText(TextMeshProUGUI tmproLabel, string text)
        {
            if (tmproLabel is not null)
                tmproLabel.text = text;
        }

        private void UpdateLabels()
        {
            setText(labelSlits, "# Slits\n" + apertureCount.ToString());
        }

        public float ApertureThickness { get => barThickness; }
        public float AperturePitch
        {
            get => aperturePitch;
            set
            {
                if (value < _maxSlitPitch && value > _minSlitPitch)
                {
                    if (value != aperturePitch)
                    {
                        aperturePitch = value;
                        gratingValid = false;
                    }
                }
            }
        }

        public float ApertureWidth
        {
            get => apertureWidth;
            set
            {
                if (value <= _maxSlitWidth && value >= _minSlitWidth)
                {
                    if (value != apertureWidth)
                    {
                        apertureWidth = value;
                        gratingValid = false;
                    }
                }
            }
        }

        public int ApertureCount
        {
            get => apertureCount;
            set
            {
                value = Mathf.Clamp(value, 1, MAX_SLITS);
                if (value != apertureCount)
                {
                    apertureCount = value;
                    gratingValid = false;
                }
            }
        }
        private void calculateLimits()
        {
            _maxSlitPitch = tankWidth / (MAX_SLITS + 0.25f);
            _minSlitPitch = _maxSlitPitch / 2.5f;
            _maxSlitWidth = _minSlitPitch * 0.95f;
            _minSlitWidth = _maxSlitWidth * 0.2f;
            if (SlitPitchSlider != null)
            {
                SlitPitchSlider.SetLimits(_minSlitPitch, _maxSlitPitch);
                aperturePitch = Mathf.Clamp(aperturePitch, _minSlitPitch, _maxSlitPitch);
                SlitPitchSlider.SetValue(aperturePitch);
            }
            if (SlitWidthSlider != null)
            {
                SlitWidthSlider.SetLimits(_minSlitWidth, _maxSlitWidth);
                SlitWidthSlider.SetValue(apertureWidth);
            }
        }
        //bool borderValid = true;
        bool gratingValid = false;
        public float TankWidth
        {
            get => tankWidth;
            set
            {
                if (tankWidth != value)
                {
                    gratingValid = false;
                }
                tankWidth = value;
                calculateLimits();
            }
        }

        public float TankLength
        {
            get => tankLength;
            set
            {
                tankLength = value;
            }
        }

        // Start is called before the first frame update

        private Transform[] theBars;
        private Transform panelLeft;
        private Transform panelRight;
        private float gratingWidth;
        private float barWidth;
        private float sideBarWidth;

        const int MAX_SLITS = 7;

        public float GratingWidth { get => gratingWidth; private set => gratingWidth = value; }
        public float SideBarWidth { get => sideBarWidth; private set => sideBarWidth = value; }

        Transform LocalFromPrefab(Transform prototype, string name, Transform xfrm)
        {
            Transform result = Instantiate(prototype, xfrm) as Transform;
            if (result != null)
            {
                result.name = name;
                result.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                result.localScale = Vector3.one;
            }
            return result;
        }

        void SetBarSizeAndPosition(Transform bar, float targetWidth, float targetposition, bool isVisible)
        {
            if (bar == null)
                return;
            bar.localScale = new(barThickness, barHeight, targetWidth);
            bar.localPosition = new(0, 0, targetposition);
            bar.gameObject.SetActive(isVisible);
        }

        private float gratingOffset { get => (tankLength / 2) - transform.localPosition.x - barThickness * .5f; }

        private void makeGrating()
        {
            // Set dimensons for the construction of the lattice;
            if ( particleSim != null)
            {
                particleSim.SlitCount = apertureCount;
                particleSim.SlitWidth = apertureWidth;
                particleSim.SlitPitch = aperturePitch;
                particleSim.GratingOffset = gratingOffset;
            }
            if (slitBarriers != null)
            {
                foreach (SlitBarrier sb in slitBarriers)
                {
                    if (sb != null)
                    {
                        sb.ApertureCount = apertureCount;
                        sb.ApertureWidth = apertureWidth;
                        sb.AperturePitch = aperturePitch;
                        sb.BarrierOffset = gratingOffset;
                    }
                }
            }

            if (onSlitsModified != null)
                onSlitsModified.Invoke(new Vector3(apertureCount,ApertureWidth,aperturePitch));
            barWidth = aperturePitch - apertureWidth;

            gratingWidth = (aperturePitch * (apertureCount - 1)) + apertureWidth;
            sideBarWidth = (tankWidth - gratingWidth) / 2.0f;
            if (sideBarWidth < 0)
                sideBarWidth = gratingWidth / 4.0f;

            if (sideBarWidth < 0.05F)
                sideBarWidth = 0.05F;

            // Set up lattice parameters
            float gratingHalfWidth = (gratingWidth / 2.0f);
            float slitDelta = apertureWidth + barWidth;

            // Calculate positions of side and top panels
            float sidePanelPos = gratingHalfWidth + (sideBarWidth / 2.0f);
            /*
            if (barPrefab is not null)
            {
                // Set Scales for the Slit and Block Prefabs
                SetBarSizeAndPosition(panelLeft, sideBarWidth, sidePanelPos, true);
                SetBarSizeAndPosition(panelRight, sideBarWidth, -sidePanelPos, true);

                // Set scale and then position of the first spacer
                float StudOffset = gratingHalfWidth - (apertureWidth + (barWidth / 2.0F));
                for (int nSlit = 0; nSlit < theBars.Length; nSlit++)
                {
                    bool visible = (nSlit + 1) < apertureCount;
                    SetBarSizeAndPosition(theBars[nSlit], barWidth, StudOffset, visible);
                    if (visible)
                        StudOffset -= slitDelta;
                }
            } */
            gratingValid = true;
        }

        /*
        void populateBars()
        {
            theBars ??= new Transform[MAX_SLITS - 1];
            for (int i = 0; i < theBars.Length; i++)
            {
                if (theBars[i] == null)
                {
                    theBars[i] = LocalFromPrefab(barPrefab, "Bar_" + (i + 1).ToString(), transform);
                    theBars[i].position = new Vector3(0, 0, 0);
                    theBars[i].gameObject.SetActive(false);
                }
            }
            if (panelLeft == null)
                panelLeft = LocalFromPrefab(barPrefab, "LeftPanel", transform);
            if (panelRight == null)
                panelRight = LocalFromPrefab(barPrefab, "RightPanel", transform);
            gratingValid = false;
        }
        */
        private void Awake()
        {
            if (onSlitsModified == null)
                onSlitsModified = new UnityEvent<Vector3>();
            if (incDecApertureCount != null)
            {
                incDecApertureCount.MinValue = 1;
                incDecApertureCount.MaxValue = MAX_SLITS;
                incDecApertureCount.Value = apertureCount;
            }
            calculateLimits();
        }

        private void OnEnable()
        {
            if (incDecApertureCount != null)
            {
                incDecApertureCount.OnValue.AddListener((v) => { ApertureCount = (v); });
            }
            if (SlitWidthSlider != null)
            {
                SlitWidthSlider.OnValueChanged.AddListener((v) => { ApertureWidth = v; });
            }
            if (SlitPitchSlider != null)
            {
                SlitPitchSlider.OnValueChanged.AddListener((v) => { AperturePitch = v; });
            }
        }

        private void OnDisable()
        {
            if (incDecApertureCount != null)
            {
                incDecApertureCount.OnValue.RemoveListener((v) => { ApertureCount = (v); }); ;
            }
            if (SlitWidthSlider != null)
            {
                SlitWidthSlider.OnValueChanged.RemoveListener((v) => { ApertureWidth = v; });
            }
            if (SlitPitchSlider != null)
            {
                SlitPitchSlider.OnValueChanged.RemoveListener((v) => { AperturePitch = v; });
            }
        }
        void Start()
        {
            gratingValid = false;
            //setBorders();
        }

        // Update is called once per frame
        void Update()
        {
            //if (!borderValid)
            //    setBorders();
            if (!gratingValid)
            {
                makeGrating();
                UpdateLabels();
            }
        }
    }
}
