using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if FUSION_2_0_OR_NEWER
using Fusion;
#endif
namespace QuantumScatter
{
    [RequireComponent(typeof(Toggle))]
    public class SyncedToggle : MonoBehaviour
    {
        [SerializeField]
        Toggle toggle;
        [SerializeField]
        Transform syncedTransform;
        [SerializeField]
        NetworkTransform networkTransform;
        [SerializeField]
        private UnityEvent<bool> onValueChanged;
        public UnityEvent<bool> OnValueChanged
        {
            get => onValueChanged;
        }

        [Header("Just here to see in inspector")]
        [SerializeField]
        private bool _localState = false;
        [SerializeField]
        private bool _reportedState = false;
        [SerializeField]
        private bool _interactable = true;
        public bool Interactable
        {
            get => _interactable;
            set
            {
                _interactable = value;
                if (toggle != null)
                    toggle.interactable = _interactable;
            }
        }
        [SerializeField]
        private NetworkObject networkObject;

        private bool HasStateAuthority
        {
            get
            {
                if (networkObject != null && networkObject.IsValid)
                {
                    return networkObject.HasStateAuthority;
                }
                if (debug) 
                    DebugUI.LogWarning($"{gameObject.name}: HasStateAuthority return true: No NetworkObject found or invalid");
                return true;
            }
        }
        private bool RequestNetAuthority()
        {
            if (HasStateAuthority)
                return true;
            if (networkObject != null)
            {
                networkObject.RequestStateAuthority();
                return networkObject.HasStateAuthority;
            }
            return false;
        }

        private void checkNetworkObjects()
        {
            if (networkTransform == null)
                networkTransform = GetComponentInChildren<NetworkTransform>();
            if (networkTransform != null)
            {
                syncedTransform = networkTransform.transform;
                networkObject = networkTransform.GetComponent<NetworkObject>();
            } 
            if (syncedTransform == null)
            {
                DebugUI.LogWarning($"{gameObject.name} syncedTransform not located");
            }
            if (networkObject == null)
            {
                DebugUI.LogWarning($"{gameObject.name}: No NetworkObject found");
            }
        }
        [SerializeField] bool debug = false;
        public bool isOn
        {
            get => _localState;
            set
            {
                if (_localState != value)
                {
                    if (toggle != null && toggle.isOn != value)
                    {
                        toggle.SetIsOnWithoutNotify(value);
                    }
                    _localState = value;
                }
            }
        }

        public void SetIsOnWithoutNotify(bool value)
        {
            if (syncedTransform != null && TransformState != value)
            {
                syncedTransform.eulerAngles = new Vector3(0, value ? 180 : 0.001f, 0);
                syncedTransform.hasChanged = false;
            }
            if (toggle != null && toggle.isOn != value)
            {
                toggle.SetIsOnWithoutNotify(value);
            }
            _reportedState = value;
        }

        private bool TransformState
        {
            get
            {
                return (((int)syncedTransform.eulerAngles.y) % 360) < 90;
            }
            set
            {
                if (debug)
                    DebugUI.Log(string.Format("{0} TransformState({1})", gameObject.name, value));
                Quaternion newRotation = Quaternion.Euler(0, value ? 180 : 0.001f, 0);
                if (networkTransform != null && networkTransform.IsValid)
                {
                    if (HasStateAuthority)
                    {
                        if (debug)
                            DebugUI.Log($"{gameObject.name} TransformState({value}) Got Authority, Teleporting");
                        networkTransform.Teleport(null, newRotation);
                    }
                    else
                    {
                        if (debug)
                            DebugUI.Log($"{gameObject.name} TransformState({value}) No Authority, Just setting rotation");
                        syncedTransform.rotation = newRotation;
                    }
                }
                else
                {
                    if (debug)
                        DebugUI.Log($"{gameObject.name} TransformState({value}) No Network: Setting rotation");
                    syncedTransform.rotation = newRotation;
                }
            }
        }

#if UNITY_EDITOR

        private void OnValidate()
        {
            if (toggle == null)
                toggle = GetComponent<Toggle>();
            if (syncedTransform == null)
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
        void Awake()
        {
            checkNetworkObjects();
            if (onValueChanged == null)
                onValueChanged = new UnityEvent<bool>();
            if (toggle == null)
                toggle = GetComponent<Toggle>();
            _localState = toggle.isOn;
            _reportedState = _localState;
            if (syncedTransform != null)
            {
                syncedTransform.eulerAngles = new Vector3(0, _localState ? 180 : 0.001f, 0);
                syncedTransform.hasChanged = false;
            }
        }

        public void onPointerEnter()
        {
            if (debug)
                DebugUI.Log($"{gameObject.name} onPointerEnter with authority:{HasStateAuthority}");
            RequestNetAuthority();
        }
        private void onToggleValue(bool isOn)
        {
            RequestNetAuthority();
            TransformState = isOn; // Update the Rigidbody's state
        }
        void OnEnable()
        {
            toggle.onValueChanged.AddListener(onToggleValue);
        }

        void OnDisable()
        {
            toggle.onValueChanged.RemoveListener(onToggleValue);
        }

        // Update is called once per frame
        void Update()
        {
            if (syncedTransform != null)
            {
                if (syncedTransform.hasChanged)
                { // Check if the rigidbody has moved from its last synced position
                    syncedTransform.hasChanged = false;
                    int angleY = (int)syncedTransform.eulerAngles.y % 360;
                    if (debug)
                        DebugUI.Log($"{gameObject.name} SyncedToggle Update: Xfrm hasChanged to {angleY}");
                    bool newValue = angleY > 90;
                    if (newValue != toggle.isOn)
                    {
                        toggle.SetIsOnWithoutNotify(newValue); // Update the toggle state without invoking the event
                    }
                    _localState = newValue; // Update the local state
                    if (_reportedState != _localState)
                    {
                        onValueChanged.Invoke(newValue); // Invoke the event with the new state
                        _reportedState = newValue; // Update the reported state
                    }
                }
            }
        }
    }
}
