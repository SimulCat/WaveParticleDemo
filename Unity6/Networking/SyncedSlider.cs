
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if FUSION_2_0_OR_NEWER
using Fusion;
#endif
namespace QuantumScatter
{
    [RequireComponent(typeof(Slider))]
    public class SyncedSlider : MonoBehaviour, ISliderInterface
    {
        [SerializeField]
        public NetworkTransform networkTransform;
        [SerializeField]
        private Transform syncedTransform;
        [SerializeField, HideInInspector]
        private Slider mySlider;
        [Header("Smoothing settings")]
        [SerializeField, Range(0f, 5f), Tooltip("Apply damping by setting above zero")]
        private float smoothRate = 4f;
        [SerializeField, Range(0.001f, 0.01f), Tooltip("Smooth threshold")]
        float smoothThreshold = 0.003f;
        [Header("Title and Value Text")]
        [SerializeField]
        private TextMeshProUGUI sliderLabel;
        [SerializeField]
        private TextMeshProUGUI _sliderType;
        [SerializeField]
        private bool hideLabel = false;
        [SerializeField]
        private bool unitsInteger = false;
        [SerializeField]
        private bool displayInteger = false;
        [SerializeField]
        private string _valueSuffix;
        [SerializeField]
        private float _value;

        [SerializeField]
        private float displayScale = 1;

        [SerializeField]
        private float maxValue = 1;
        [SerializeField]
        private float minValue = 0;

        [SerializeField]
        private bool interactable = true;
        [SerializeField]
        bool debug = false;

        [Header("Just to see values in the inspector")]

        [SerializeField] private float _syncedValue;
        [SerializeField] private float _reportedValue;

        [SerializeField] private float _syncedCursorPos;
        [SerializeField] private float _sliderPos;

        [SerializeField]
        private NetworkObject networkObject;

        private bool HasAuthority
        {
            get
            {
                if (networkObject == null || !networkObject.IsValid)
                    return true;
                return networkObject.HasStateAuthority;
            }
        }
        private bool RequestStateAuthority()
        {
            if (HasAuthority)
                return true;
            networkObject.RequestStateAuthority();
            return networkObject.HasStateAuthority;
        }

        private void checkNetworkObjects()
        {
            if (networkTransform == null)
                networkTransform = GetComponentInChildren<NetworkTransform>();
            if (networkTransform != null)
            {
                syncedTransform = networkTransform.transform;
                if (networkObject == null)
                    networkObject = networkTransform.GetComponent<NetworkObject>();
            }
            if (networkObject == null)
            {
                if (debug) DebugUI.LogWarning($"{gameObject.name}: No NetworkObject found");
            }
        }
        // Event to report synced value changes
        [SerializeField]
        public UnityEvent<float> onValueChanged;
        public UnityEvent<float> OnValueChanged
        {
            get => onValueChanged;
        }
        // Event to report pointer state
        public UnityEvent<bool> onPointerMovement;
        public UnityEvent<bool> OnPointerMovement
        {
            get => onPointerMovement;
        }
        // Flag to indicate if the pointer is currently down
        private bool _pointerIsMoving = false;
        public bool PointerIsMoving
        {
            get => _pointerIsMoving;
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
                if (started)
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

        public bool DisplayInteger
        {
            get => displayInteger;
            set
            {
                displayInteger = value;
                UpdateLabel();
            }
        }
        private float SyncedCursorPos
        {
            get => _syncedCursorPos;
            set
            {
                _syncedCursorPos = value;
                SyncedValue = Mathf.Lerp(minValue, maxValue, _syncedCursorPos);
                if (_sliderPos != value)
                {
                    _sliderPos = _syncedCursorPos;
                    mySlider.SetValueWithoutNotify(_syncedCursorPos);
                }
            }
        }

        private float SyncedValue
        {
            get => _syncedValue;
            set
            {
                if (_syncedValue != value)
                {
                    _syncedValue = value;
                    if (smoothRate <= 0 && _reportedValue != _syncedValue)
                        ReportedValue = _syncedValue;
                }
                UpdateLabel();
            }
        }
        private float SliderPos
        {
            get => _sliderPos;
            set
            {
                _sliderPos = value;
                if (started)
                {
                    if (mySlider.value != value)
                        mySlider.SetValueWithoutNotify(value);
                    RequestStateAuthority();
                    setSyncedValue(value);
                }
            }
        }
        public void SetValue(float value)
        {
            _value = value;
            _syncedValue = value;
            _reportedValue = value;
            if (!started)
                return;
            float cursorPos = Mathf.Clamp01(Mathf.InverseLerp(minValue, maxValue, value));
            setSyncedValue(cursorPos);
        }

        public void SetLimits(float min, float max)
        {
            minValue = min;
            maxValue = max;
        }
        public string TypeText
        {
            get
            {
                if (_sliderType == null)
                    return "";
                return _sliderType.text;
            }
            set
            {
                if (_sliderType == null)
                    return;
                _sliderType.text = value;
            }
        }
        public string ValueSuffix
        {
            get => _valueSuffix;
            set
            {
                _valueSuffix = value;
                UpdateLabel();
            }
        }
        private void UpdateLabel()
        {
            if (sliderLabel == null || hideLabel)
                return;
            float displayValue = _syncedValue * displayScale;
            if (displayInteger)
                displayValue = Mathf.RoundToInt(displayValue);
            if (unitsInteger || displayInteger)
                sliderLabel.text = string.Format("{0}{1}", (int)displayValue, ValueSuffix);
            else
                sliderLabel.text = string.Format("{0:0.0}{1}", displayValue, ValueSuffix);
        }

        public float MaxValue
        {
            get => maxValue;
            set
            {
                maxValue = value;
            }
        }
        public float MinValue
        {
            get => minValue;
            set
            {
                minValue = value;
            }
        }

        private void setSyncedValue(float value)
        {
            if (networkTransform != null && syncedTransform != null)
            {
                Quaternion newRotation = Quaternion.Euler(0f, value * 180f, 0f); // Assuming full range of the slider is +- 1
                if (!networkTransform.IsValid)
                    syncedTransform.rotation = newRotation;
                else
                    networkTransform.Teleport(null, newRotation);
            }
        }

        private void OnSliderValue(float value)
        {

            if (value != SliderPos)
            {
                SliderPos = value;
            }
        }

        public float ReportedValue
        {
            get => _reportedValue;
            private set
            {
                _reportedValue = value;
                OnValueChanged.Invoke(_reportedValue);
            }
        }

        public void onPointer(bool value)
        {
            // Main purpose of pointer on slider is to grab network Authority
            RequestStateAuthority();
        }

        private float smthVel = 0;
        [SerializeField]
        private bool isSmoothing = false;
        private void Update()
        {
            if (syncedTransform != null)
            {
                if (syncedTransform.hasChanged)
                { // Check if the rigidbody has moved from its last synced position
                    syncedTransform.hasChanged = false;
                    float pos = syncedTransform.rotation.eulerAngles.y;
                    pos = pos > 180f ? 360 - pos : pos;
                    pos /= 180f; // Convert +- 180 to +1 to -1 range
                    SyncedCursorPos = Mathf.Clamp01(pos);
                }
            }
            if (smoothRate <= 0f || _reportedValue == SyncedValue)
                return;
            if (Mathf.Abs(_reportedValue - _syncedValue) > smoothThreshold)
            {
                if (!isSmoothing)
                    OnPointerMovement.Invoke(true);
                isSmoothing = true;
                ReportedValue = Mathf.SmoothDamp(_reportedValue, _syncedValue, ref smthVel, 0.1f * smoothRate);
            }
            else
            {
                ReportedValue = _syncedValue;
                if (isSmoothing)
                {
                    isSmoothing = false;
                    OnPointerMovement.Invoke(false);
                }
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (mySlider == null)
            {
                Debug.Log($"{gameObject.name} no Slider set");
                mySlider = GetComponent<Slider>();            
            }
            if (networkTransform == null)
            {
                networkTransform = GetComponentInChildren<NetworkTransform>();
                if (networkTransform != null)
                {
                    syncedTransform = networkTransform.transform;
                    networkObject = networkTransform.GetComponent<NetworkObject>();
                }
            }
        }

#endif

        private bool started = false;
        public void Awake()
        {
            checkNetworkObjects();
            if (onValueChanged == null)
                onValueChanged = new UnityEvent<float>();
            if (onPointerMovement == null)
                onPointerMovement = new UnityEvent<bool>();
            mySlider = GetComponent<Slider>();
            mySlider.onValueChanged.AddListener(OnSliderValue);
            if (sliderLabel != null)
                sliderLabel.gameObject.SetActive(!hideLabel);
            mySlider.interactable = interactable;
            mySlider.minValue = 0f;
            mySlider.maxValue = 1f;
        }
        public void Start()
        {
            float cursorPos = Mathf.Clamp01(Mathf.InverseLerp(minValue, maxValue, _value));
            mySlider.SetValueWithoutNotify(cursorPos);
            if (syncedTransform != null)
            {
                setSyncedValue(cursorPos);
                syncedTransform.hasChanged = true;
            }
            mySlider.interactable = interactable;
            UpdateLabel();
            started = true;
        }
    }
}
