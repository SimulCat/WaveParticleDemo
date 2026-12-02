using UnityEngine;
using TMPro;

namespace WaveParticleSim
{
    public class WaveDisplayUI : MonoBehaviour
    {
        [Tooltip("Wave Display Mesh")]
        public MeshRenderer thePanel;
        [SerializeField] private SyncedToggleGroup selectPausePlay;
        [SerializeField] bool playSim;

        [Header("Display Mode")]
        [SerializeField] private SyncedToggleGroup selectDisplayMode;
        [SerializeField] public int displayMode;

        [SerializeField] private float frequency;
        [SerializeField] private SyncedSlider frequencySlider;

        [SerializeField] private float contrast = 40f;
        [SerializeField] SyncedSlider contrastSlider;

        [Header("Mode Colours")]
        [SerializeField]
        private Color flowColour = Color.magenta;

        [Header("Serialized for monitoring in Editor")]
        [SerializeField]
        private Material matSimDisplay = null;
        [SerializeField, Tooltip("Check to invoke CRT Update")]
        private bool iHaveDisplayMaterial = false;
        //[SerializeField]

        private float prevVisibility = -1;

        public Color FlowColour
        {
            get => flowColour;
            set
            {
                flowColour = value;
                if (iHaveDisplayMaterial)
                    matSimDisplay.SetColor("_ColorFlow", flowColour);
            }
        }
        private void reviewContrast()
        {
            if (!iHaveDisplayMaterial)
                return;
            float targetViz = (contrast / 50);
            if (targetViz == prevVisibility)
                return;
            prevVisibility = targetViz;
            matSimDisplay.SetFloat("_Brightness", targetViz);
        }

        public float Contrast
        {
            get => contrast;
            set
            {
                contrast = value;
                reviewContrast();
            }
        }
        private void UpdateFrequency()
        {
            if (iHaveDisplayMaterial)
                matSimDisplay.SetFloat("_Frequency", playSim ? frequency : 0f);
        }

        public float Frequency
        {
            get => frequency;
            set
            {
                frequency = value;
                UpdateFrequency();
            }
        }

        public bool PlaySim
        {
            get => playSim;
            set
            {
                playSim = value;
                UpdateFrequency();
            }
        }
        private void updateDisplayTxture(int displayMode)
        {
            if (!iHaveDisplayMaterial)
            {
#if UNITY_EDITOR
                Debug.LogWarning(gameObject.name + ": no Display material");
#endif
                return;
            }
            //Debug.Log(gameObject.name + "updateDisplayTxture(Mode 2#" + displayMode.ToString() + ")");
            matSimDisplay.SetFloat("_ShowCRT", displayMode >= 0 ? 1f : 0f);
            matSimDisplay.SetFloat("_ShowReal", displayMode == 0 || displayMode == 1 || displayMode >= 4 ? 1f : 0f);
            matSimDisplay.SetFloat("_ShowImaginary", displayMode == 2 || displayMode == 3 || displayMode >= 4 ? 1f : 0f);
            matSimDisplay.SetFloat("_ShowSquare", displayMode == 1 || displayMode == 3 || displayMode == 5 ? 1f : 0f);
        }
        private int DisplayMode
        {
            get => displayMode;
            set
            {
                displayMode = value;
                updateDisplayTxture(displayMode);
            }
        }


        private void Awake()
        {
            if (frequencySlider != null)
            {
                frequencySlider.ValueSuffix = "Hz";
                frequencySlider.DisplayScale = 1f;
                frequencySlider.SetLimits(-2f, 2f);
                frequencySlider.SetValue(frequency);
            }
            if (selectDisplayMode != null)
            {
                selectDisplayMode.State = displayMode;
            }
            if (selectPausePlay != null)
            {
                selectPausePlay.State =  PlaySim ? 1 : 0;
            }
            if (contrastSlider != null)
            {
                contrastSlider.ValueSuffix = "%";
                contrastSlider.DisplayScale = 1f;
                contrastSlider.DisplayInteger = true;
                contrastSlider.SetLimits(1f, 100f);
                contrastSlider.SetValue(contrast);
            }
            if (thePanel != null)
                matSimDisplay = thePanel.material;
            iHaveDisplayMaterial = matSimDisplay != null;
            if (iHaveDisplayMaterial)
                frequency = matSimDisplay.GetFloat("_Frequency");
        }
        void Start()
        {
            if (frequencySlider != null)
            {
                frequencySlider.onValueChanged.AddListener((value) => { Frequency = value; });
            }
            if (selectPausePlay != null)
            {
                selectPausePlay.OnSelectionChanged.AddListener((value) => { PlaySim = value > 0; });
            }
            if(selectDisplayMode != null)
            {
                selectDisplayMode.OnSelectionChanged.AddListener((value) => { DisplayMode = value; });
            }
            Contrast = contrast;
            Frequency = frequency;

            PlaySim = playSim;
            if (contrastSlider != null)
            {
                contrastSlider.onValueChanged.AddListener((value) => { Contrast = value; });
            }
            if (iHaveDisplayMaterial && displayMode < 0)
            {
                int dMode = Mathf.RoundToInt(matSimDisplay.GetFloat("_ShowReal")) > 0 ? 1 : 0;
                dMode += Mathf.RoundToInt(matSimDisplay.GetFloat("_ShowImaginary")) > 0 ? 2 : 0;

                int nSq = Mathf.RoundToInt(matSimDisplay.GetFloat("_ShowSquare")) > 0 ? 1 : 0;
                switch (dMode)
                {
                    case 1:
                        displayMode = nSq;
                        break;
                    case 2:
                        displayMode = 2 + nSq;
                        break;
                    case 3:
                        displayMode = 4 + nSq;
                        break;
                    default:
                        displayMode = 0;
                        break;
                }
            }
            DisplayMode = displayMode;
        }
    }
}