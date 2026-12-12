using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if FUSION_2_0_OR_NEWER
using Fusion;
#endif
namespace QuantumScatter
{
    [RequireComponent(typeof(ToggleGroup))]
    public class SyncedToggleGroup : MonoBehaviour
    {

        [SerializeField] ToggleGroup togGroup;
        [SerializeField] int groupCount;
        [SerializeField, Tooltip("Whether toggles in the groups can be switched off")]
        private bool allowSwitchOff = true;

        [SerializeField] toggleEvent[] toggles;
        [SerializeField] private UnityEvent<int> onSelectionChanged;

        public UnityEvent<int> OnSelectionChanged { get => onSelectionChanged; }
        [SerializeField]
        NetworkTransform syncedXfrm;
        [SerializeField]
        private Transform syncedTransform = null;

        [Header("Just here to see in inspector")]
        [SerializeField]
        private int _localState = -1;
        [SerializeField]
        private int _reportedState = -1;
        [SerializeField]
        private NetworkObject networkObject;
        [SerializeField]
        private bool hasAuthority = false;
        private bool HasAuthority
        {
            get
            {
#if FUSION_2_0_OR_NEWER
                if (syncedXfrm != null)
                {
                    if (syncedXfrm.IsValid)
                    {

                        hasAuthority = syncedXfrm.HasStateAuthority;
                        if (debug) DebugUI.Log($"{gameObject.name}: Check State Authority: got {hasAuthority}");
                        return hasAuthority;
                    }
                    return true;
                }
                return false;
#else
                return true;
#endif
            }
        }

        private bool RequestNetAuthority()
        {
#if FUSION_2_0_OR_NEWER
            if (HasAuthority)
                return true;
            if (syncedXfrm != null)
            {
                if (syncedXfrm.IsValid)
                {
                    if (debug)
                        DebugUI.Log($"{gameObject.name}: Check State Authority: got {hasAuthority}");
                    networkObject.RequestStateAuthority();
                    bool result = HasAuthority;
                    if (debug)
                        DebugUI.Log($"{gameObject.name}: Requested State Authority: got {result}");
                    return result;
                }
                if (debug)
                    DebugUI.LogWarning($"{gameObject.name}: RequestNetAuthority: syncedXfrm is not valid");
            }
#endif
            return true;
        }

        private void checkNetworkObjects()
        {
#if FUSION_2_0_OR_NEWER
            if (networkObject == null)
                networkObject = GetComponentInChildren<NetworkObject>();

            if (syncedXfrm == null)
            {
                syncedXfrm = GetComponentInChildren<NetworkTransform>();
            }
            if (syncedXfrm == null)
            {
                Debug.LogWarning($"{gameObject.name}: No syncedXfrm found");
            }
            else
            {
                syncedTransform = syncedXfrm.transform;
                networkObject = syncedXfrm.GetComponent<NetworkObject>();
            }
            if (networkObject == null)
            {
                Debug.LogWarning($"{gameObject.name}: No NetworkObject found");
            }
#else
            if (syncedTransform == null)
            {
                syncedTransform = new GameObject($"{gameObject.name}_SyncedTransform").transform;
            }
#endif
        }
        [SerializeField]
        private bool debug = false;
        private bool interactable = true;
        public bool Interactable
        {
            get => interactable;
            set
            {
                interactable = value;
                for (int i = 0; i < toggles.Length; i++)
                {
                    if (toggles[i] == null)
                        continue;
                    toggles[i].interactable = interactable;
                }
            }
        }
        public int State
        {
            get => _reportedState;
            set
            {
                bool changed = value != _localState;
                _localState = value;
                _reportedState = value;
                SyncedState = value;
                if (changed)
                {
                    refreshToggles(value);
                }
            }
        }

        private int SyncedState
        {
            get
            {
                if (syncedTransform == null)
                    return _localState;
                return Mathf.RoundToInt(syncedTransform.eulerAngles.y) % 360;
            }
            set
            {
                if (syncedTransform == null)
                {
                    DebugUI.LogWarning($"{gameObject.name}: syncedTransform not set, cannot update SyncedState");
                    return;
                }
                Vector3 newEuler = new Vector3(0, value, 0);
                if (syncedXfrm == null || !syncedXfrm.IsValid)
                {
                    syncedTransform.eulerAngles = newEuler;
                    return;
                }
                if (HasAuthority)
                {
                    syncedXfrm.Teleport(null, Quaternion.Euler(newEuler));
                    if (debug)
                        DebugUI.Log($"{gameObject.name}: SyncedState set to {value} and updated syncedXfrm");
                }
                else
                {
                    if (debug)
                        DebugUI.Log($"{gameObject.name}: SyncedState set to {value} but no authority to update syncedXfrm");
                }
            }
        }

#if UNITY_EDITOR
        public void OnValidate()
        {
            if (toggles == null)
            {
                toggles = new toggleEvent[0];
            }
            if (togGroup == null)
            {
                togGroup = GetComponent<ToggleGroup>();
            }
            if (togGroup != null)
            {
                groupCount = togGroup.GetComponentsInChildren<Toggle>().Length;
            }
            if (syncedXfrm != null)
            {
                syncedTransform = syncedXfrm.transform;
            }
        }
#endif
        public void onPointerEnter()
        {
            if (!HasAuthority)
            {
                if (debug)
                    DebugUI.Log($"{gameObject.name}: onPointerEnter => no authority, requesting");
                RequestNetAuthority();
            }
        }
        public void OnValueChanged(int toggleIndex)
        {
            if (debug)
                DebugUI.Log($"{gameObject.name}: OnValueChanged(index={toggleIndex}");
            if (!HasAuthority)
            {
                if (debug)
                    DebugUI.Log($"{gameObject.name}: OnValueChanged => no authority, requesting");
                RequestNetAuthority();
            }
            if (toggleIndex < 0 || toggleIndex >= toggles.Length)
            {
                DebugUI.LogError($"{gameObject.name}: OnValueChanged => toggleIndex {toggleIndex} out of range");
                return;
            }
            int clickedValue = groupCount > 0 ? toggleIndex % groupCount : toggleIndex;
            if (debug)
                DebugUI.Log($"{gameObject.name}: OnValueChanged => clicked {clickedValue} currently {_localState}");
            if (clickedValue != SyncedState)
            {
                SyncedState = clickedValue;
            }
        }
        void Awake()
        {
            if (debug)
                DebugUI.Log($"{gameObject.name}: SyncedToggleGroup Awake()");
            checkNetworkObjects();
            if (syncedXfrm != null)
            {
                Vector3 newEuler = new Vector3(0, _localState, 0);
                syncedTransform.eulerAngles = newEuler;
                syncedTransform.hasChanged = false;
            }
            if (toggles == null || toggles.Length == 0)
            {
                DebugUI.LogWarning($"{gameObject.name}: No toggles assigned to SyncedToggleGroup.");
            }
        }

        void Start()
        {
            if (debug)
                DebugUI.Log($"{gameObject.name}: SyncedToggleGroup Start() _localState={_localState}");
            int requiredValue = Mathf.Max(_localState, 0);
            for (int i = 0; i < toggles.Length; i++)
            {
                if (toggles[i] == null)
                {
                    DebugUI.LogError($"{gameObject.name}:Toggle at index {i} is null.");
                    continue;
                }
                toggles[i].ToggleIndex = i;
                toggles[i].OnValueChanged.AddListener((int value) => OnValueChanged(value));
                if (toggles[i].group!=null)
                    toggles[i].group.allowSwitchOff = allowSwitchOff;
                bool requiredState = (i == requiredValue);
                toggles[i].isOn = requiredState;
                toggles[i].Debug = false;
            }
            refreshToggles(requiredValue);
            _localState = requiredValue;
            if (debug)
                DebugUI.Log($"{gameObject.name}: SyncedToggleGroup Started _localState={_localState}");
        }
        private void refreshToggles(int groupIndex)
        {
            toggleEvent tog;
            if (debug)
                DebugUI.Log($"{gameObject.name}: refreshToggles(groupIndex={groupIndex})");
            for (int i = 0; i < toggles.Length; i++)
            {
                tog = toggles[i];
                if (tog == null)
                    continue;
                int indexInGroup = groupCount > 0 ? i % groupCount : i;
                bool requiredTogState = indexInGroup == groupIndex;
                if (requiredTogState && !tog.isOn)
                    tog.isOn = true; // Set any matching toggle state without invoking the event
                if (!requiredTogState && tog.isOn)
                    tog.isOn = false; // Update the previous toggle state without invoking the event
            }
        }

        // Update is called once per frame
        void Update()
        {
            if (syncedTransform == null || !syncedTransform.hasChanged)
                return; // If the syncedTransform is not set or changed, do nothing
            syncedTransform.hasChanged = false;
            int newValue = Mathf.RoundToInt(syncedTransform.eulerAngles.y) % 360;
            if (newValue != _localState)
            {
                if (debug)
                    DebugUI.Log($"{gameObject.name}Update _localstate to {newValue} when _localState was{_localState}");
                _localState = newValue; // Update the local state
            }
            if (_reportedState != newValue)
            {
                if (debug)
                    DebugUI.Log($"{gameObject.name}: Update detected change in syncedTransform to {newValue} from {_reportedState}");
                refreshToggles(newValue);
                onSelectionChanged.Invoke(newValue); // Invoke the event with the new state
                _reportedState = newValue; // Update the reported state
            }
        }
    }
}
