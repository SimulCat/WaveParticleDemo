
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace WaveParticleSim
{
    [RequireComponent(typeof(Slider))]
    public class SliderControl : MonoBehaviour, ISliderInterface
    {
        private Slider mySlider;
        [SerializeField]
        private TextMeshProUGUI sliderLabel;
        [SerializeField]
        private TextMeshProUGUI typeText;
        [SerializeField, Tooltip("Apply damping by setting above zero")]
        private float smoothRate = 2f;
        [SerializeField]
        private bool hideLabel = false;
        [SerializeField]
        private bool unitsInteger = false;
        [SerializeField]
        private bool displayInteger = false;
        [SerializeField]
        private string sliderUnit;
        [SerializeField]
        private float reportedValue;
        [SerializeField]
        private float syncedValue;
        [SerializeField]
        private float displayScale = 1;

        private float targetValue;
        [SerializeField]
        private float maxValue = 1;
        [SerializeField]
        private float minValue = 0;

        [SerializeField]
        private bool interactable = true;
        private bool started = false;
        const float thresholdScale = 0.002f;
        float smoothThreshold = 0.003f;
        private UnityEvent<float> onValueChanged;

        public UnityEvent<float> OnValueChanged
        {
            get => onValueChanged;
        }
        private UnityEvent<bool> onPointerMovement;

        public UnityEvent<bool> OnPointerMovement
        {
            get => onPointerMovement;
        }
        private bool pointerIsDown = false;
        public bool PointerIsMoving
        {
            get => pointerIsDown;
        }

        public bool Interactable
        {
            get
            {
                return interactable;
            }
            set
            {
                interactable = value;
                mySlider.interactable = value;
            }
        }

        public float DisplayScale
        {
            get => displayScale;
            set
            {
                displayScale = value;
                UpdateLabel();
            }
        }

        public void SetValue(float value)
        {
            if (!started)
            {
                syncedValue = value;
                reportedValue = value;
                return;
            }
            mySlider.SetValueWithoutNotify(value);
            SetSmoothingTarget(value);
            if (reportedValue != syncedValue)
                ReportedValue = syncedValue;
        }

        private void updateThreshold()
        {
            smoothThreshold = thresholdScale * Mathf.Max(0.01f, Mathf.Abs(maxValue - minValue));
        }

        public void SetLimits(float min, float max)
        {
            minValue = min;
            maxValue = max;
            mySlider.minValue = minValue;
            mySlider.maxValue = maxValue;
            updateThreshold();
        }
        public string TypeText
        {
            get
            {
                if (typeText == null)
                    return "";
                return typeText.text;
            }
            set
            {
                if (typeText == null)
                    return;
                typeText.text = value;
            }
        }
        public string ValueSuffix
        {
            get => sliderUnit;
            set
            {
                sliderUnit = value;
                UpdateLabel();
            }
        }
        private void UpdateLabel()
        {
            if (sliderLabel == null || hideLabel)
                return;
            float displayValue = syncedValue * displayScale;
            if (displayInteger)
                displayValue = Mathf.RoundToInt(displayValue);
            if (unitsInteger || displayInteger)
                sliderLabel.text = string.Format("{0}{1}", (int)displayValue, sliderUnit);
            else
                sliderLabel.text = string.Format("{0:0.0}{1}", displayValue, sliderUnit);
        }

        public float MaxValue
        {
            get => maxValue;
            set
            {
                maxValue = value;
                mySlider.maxValue = maxValue;
            }
        }
        public float MinValue
        {
            get => minValue;
            set
            {
                minValue = value;
                mySlider.minValue = minValue;
            }
        }

        private void SetSmoothingTarget(float value)
        {
            syncedValue = value;
            targetValue = value;
            if (smoothRate <= 0 && reportedValue != syncedValue)
                ReportedValue = syncedValue;
            UpdateLabel();
        }
        public float SyncedValue
        {
            get => syncedValue;
            set
            {
                if (!pointerIsDown)
                {
                    SetSmoothingTarget(value);
                    mySlider.SetValueWithoutNotify(syncedValue);
                }
            }
        }

        public float ReportedValue
        {
            get => reportedValue;
            private set
            {
                reportedValue = value;
                onValueChanged.Invoke(reportedValue);
            }
        }
        public void onValue(float value)
        {
            SetSmoothingTarget(value);
        }

        public void onPointer(bool value)
        {
            pointerIsDown = value;
            onPointerMovement.Invoke(value);
        }

        private float smthVel = 0;

        public void Update()
        {
            if (smoothRate <= 0f || reportedValue == targetValue)
                return;
            if (Mathf.Abs(reportedValue - targetValue) > smoothThreshold)
                ReportedValue = Mathf.SmoothDamp(reportedValue, targetValue, ref smthVel, 0.02f * smoothRate);
            else
                ReportedValue = targetValue;
        }

        public void subscribeValue(UnityAction<float> call)
        {
            onValueChanged.AddListener(call);
        }
        public void subscribePointer(UnityAction<bool> call)
        {
            onPointerMovement.AddListener(call);
        }


        // Event Unsubscription
        public void unsubscribeValue(UnityAction<float> call)
        {
            onValueChanged.RemoveListener((UnityAction<float>)call);
        }

        public void unsubscribePointer(UnityAction<bool> call)
        {
            onPointerMovement.RemoveListener((UnityAction<bool>)call);
        }

        public void Awake()
        {
            if (onValueChanged == null)
                onValueChanged = new UnityEvent<float>();
            if (onPointerMovement == null)
                onPointerMovement = new UnityEvent<bool>();
            mySlider = GetComponent<Slider>();
            if (sliderLabel != null && hideLabel)
                sliderLabel.text = "";
            mySlider.interactable = interactable;
            mySlider.minValue = minValue;
            mySlider.maxValue = maxValue;
            reportedValue = syncedValue;
            targetValue = syncedValue;
            SetSmoothingTarget(syncedValue);
            mySlider.SetValueWithoutNotify(syncedValue);
        }
        public void Start()
        {
            updateThreshold();
            started = true;
        }
    }
}
