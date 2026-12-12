using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace QuantumScatter
{
    [RequireComponent(typeof(Toggle))]
    public class toggleEvent : MonoBehaviour
    {
        private bool _isOn = false;
        [SerializeField, HideInInspector]
        private Toggle toggle;
        [SerializeField]
        private int toggleIndex = 0;

        [SerializeField] private UnityEvent<int> onValueChanged;

        public UnityEvent<int> OnValueChanged { get => onValueChanged; }
        [SerializeField]
        private bool debug = false;

        public bool Debug { get => debug; set => debug = value; }

        public int ToggleIndex { get => toggleIndex; set => toggleIndex = value; }
        private void OnToggle(bool value)
        {
            _isOn = value;
            if (debug)
            {
                DebugUI.Log($"{gameObject.name} toggle {ToggleIndex} isOn: {isOn}");
            }
            if (value)
            {
                onValueChanged.Invoke(ToggleIndex);
            }
        }

        public ToggleGroup group
        {
            get
            {
                return toggle.group;
            }
            set
            {
                toggle.group = value;
            }
        }
        public bool interactable
        {
            get
            {
                return toggle.interactable;
            }
            set
            {
                toggle.interactable = value;
            }
        }
        public bool isOn
        {
            get
            {
                return _isOn;
            }
            set
            {
                _isOn = value;
                if (toggle.isOn != isOn)
                    toggle.SetIsOnWithoutNotify(isOn);
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (toggle == null)
            {
                toggle = GetComponent<Toggle>();
            }
            ;
        }
#endif
        private void Awake()
        {
            if (toggle == null)
            {
                toggle = GetComponent<Toggle>();
            }
            _isOn = toggle.isOn;
        }
        private void OnEnable()
        {
            _isOn = toggle.isOn;
            toggle.onValueChanged.AddListener((bool value) => OnToggle(value));
        }
        // Update is called once per frame
    }
}
