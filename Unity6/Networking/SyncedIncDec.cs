using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if FUSION_2_OR_NEWER
using Fusion;
#endif
namespace QuantumScatter
{
    public class SyncedIncDec : MonoBehaviour
    {
        [SerializeField] NetworkTransform networkedXfrm;
        [SerializeField] Transform syncedTransform;
        [SerializeField] Button IncButton;
        [SerializeField] Button DecButton;

        [SerializeField] int _value = 0;
        [SerializeField] int minValue = 0;
        [SerializeField] int maxValue = 10;

        [SerializeField]
        private UnityEvent<int> onValue;

        public UnityEvent<int> OnValue
        {
            get => onValue;
        }

        [Header("Just here to see in inspector")]
        [SerializeField]
        private int _reportedValue = -1;

        [SerializeField]
        private NetworkObject networkObject;
        [SerializeField]
        private bool hasAuthority = false;
        private bool HasAuthority
        {
            get
            {
                if (networkObject != null && networkObject.IsValid)
                {
                    hasAuthority = networkObject.HasStateAuthority;
                    return hasAuthority;
                }
                return false;
            }
        }
        private bool RequestNetAuthority()
        {
            if (HasAuthority)
                return true;
            if (networkObject != null && networkObject.IsValid)
            {
                networkObject.RequestStateAuthority();
                bool result = HasAuthority;
                if (debug)
                    DebugUI.Log($"{gameObject.name}: Requested State Authority: got {result}");
                return result;
            }
            return true;
        }

        private void checkNetworkObjects()
        {
            if (networkObject == null)
                networkObject = GetComponentInChildren<NetworkObject>();
            if (networkObject != null)
            {
                networkedXfrm = networkObject.GetComponent<NetworkTransform>();
                if (networkedXfrm == null)
                {
                    DebugUI.LogWarning($"{gameObject.name}: No NetworkTransform found");
                }
                else
                {
                    syncedTransform = networkedXfrm.transform;
                    if (debug)
                        DebugUI.Log($"{gameObject.name}: NetworkTransform {networkedXfrm.name}");
                }
            }
            if (networkObject == null)
            {
                DebugUI.LogWarning($"{gameObject.name}: No NetworkObject found");
            }
            else
                if (debug)
                    DebugUI.Log($"{gameObject.name}: NetworkObject {networkObject.name}");

        }

        [SerializeField]
        private bool debug = true;
        private bool started = false;

        public int Value
        {
            get => _reportedValue;
            set
            {
                if (!started)
                {
                    _value = value;
                    _reportedValue = value;
                }
            }
        }

        public int MinValue
        {
            get => minValue;
            set
            {
                if (value < -179)
                    value = 179;
                minValue = value;
            }
        }
        public int MaxValue
        {
            get => maxValue;
            set
            {
                if (value > 179)
                    value = 179;
                maxValue = value;
            }
        }

        private int xfrmValue
        {
            get
            {
                if (syncedTransform == null)
                    return _value;
                return Mathf.RoundToInt(syncedTransform.eulerAngles.y);
            }
            set
            {
                if (syncedTransform == null)
                    return;
                Vector3 angles = new Vector3(0, value, 0);
                syncedTransform.eulerAngles = angles;
                if (networkedXfrm != null && networkedXfrm.IsValid)
                    networkedXfrm.Teleport(null, Quaternion.Euler(angles));
            }
        }

        public void onPointerEnter()
        {
            if (!HasAuthority)
                RequestNetAuthority();
        }

        public void incValue()
        {
            int incValue = Mathf.Clamp(_value + 1, minValue, maxValue);
            if (_reportedValue != incValue)
            {
                xfrmValue = incValue;
                if (debug)
                    DebugUI.Log($"{gameObject.name}:IncDec + to {incValue}");
            }
        }

        public void decValue()
        {
            int decValue = Mathf.Clamp(_value - 1, minValue, maxValue);
            if (_reportedValue != decValue)
            {
                xfrmValue = decValue;
                if (debug)
                    DebugUI.Log($"{gameObject.name}:IncDec - to {decValue}");
            }
        }
        void Awake()
        {
            if (onValue == null)
                onValue = new UnityEvent<int>();
            if (networkObject == null)
            {
                networkObject = GetComponentInChildren<NetworkObject>();
            }
            checkNetworkObjects();
            if (networkedXfrm == null)
            {
                DebugUI.LogWarning($"{gameObject.name}: No NetworkTransform found");
            }
            else
            {
                if (debug)
                    DebugUI.Log($"{gameObject.name}: NetworkTransform {networkedXfrm.name}");
                xfrmValue = _value;
            }
        }


        public void Start()
        {
            xfrmValue = _reportedValue;
            started = true;
        }

        void OnEnable()
        {
            if (IncButton != null)
                IncButton.onClick.AddListener(incValue);
            if (DecButton != null)
                DecButton.onClick.AddListener(decValue);
        }

        void OnDisable()
        {
            if (IncButton != null)
                IncButton.onClick.RemoveListener(incValue);
            if (DecButton != null)
                DecButton.onClick.RemoveListener(decValue);
        }

        // Update is called once per frame
        void Update()
        {
            if (syncedTransform != null)
            {
                if (syncedTransform.hasChanged)
                { // Check if the rigidbody has moved from its last synced position
                    syncedTransform.hasChanged = false;
                    int newValue = Mathf.Clamp(Mathf.RoundToInt(syncedTransform.eulerAngles.y) % 360, minValue, maxValue);
                    if (debug)
                        DebugUI.Log($"{gameObject.name} Update: <br>   EulerAngles.y={syncedTransform.eulerAngles.y} newValue={newValue}");
                    if (newValue != _value)
                    {
                        if (debug)
                            DebugUI.Log($"newValue{newValue} != _value={_value}");
                        _value = newValue; // Update the local state
                    }
                    if (_reportedValue != _value)
                    {
                        onValue.Invoke(newValue); // Invoke the event with the new state
                        _reportedValue = newValue; // Update the reported state
                    }
                }
            }
        }
    }
}
