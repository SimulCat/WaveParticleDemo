
using UnityEngine;
using UnityEngine.UI;

namespace WaveParticleSim
{
    public class SyncedTween : MonoBehaviour
    {
        [Header("Linked Behaviours")]
        [SerializeField] GameObject linkedObject;
        [SerializeField] GameObject inverseObject;

        private ITweenClient linkedBehavior;
        private ITweenClient inverseBehavior;

        [SerializeField, Tooltip("Animation Curve")]
        AnimationCurve tweenCurve = AnimationCurve.EaseInOut(0.0f, 0.0f, 1.0f, 1.0f);
        [SerializeField]
        private SyncedToggle stateToggle;
        [SerializeField]
        private SyncedToggle offToggle;
        [SerializeField]
        float easing = 0.75f;


        [SerializeField] //, UdonSynced, FieldChangeCallback(nameof(SyncedState))]
        private bool syncedState = false;
        [SerializeField]
        private bool isPlaying = false;
        [SerializeField]

        private bool prevState;

        private void UpdateToggle()
        {
            if (offToggle == null)
            {
                if (stateToggle != null)
                    stateToggle.SetIsOnWithoutNotify(syncedState);
                return;
            }
            if (SyncedState)
            {
                if (stateToggle != null)
                    stateToggle.SetIsOnWithoutNotify(true);
                return;
            }
            else
            {
                if (offToggle != null)
                    offToggle.SetIsOnWithoutNotify(true);
            }
        }

        private bool SyncedState
        {
            get => syncedState;
            set
            {
                isPlaying |= value != prevState;
                syncedState = value;
                prevState = value;
                UpdateToggle();
            }
        }

        public void setState(bool state)
        {
            SyncedState = state;
            UpdateToggle();
            animationTime = state ? 1 : 0;
            isPlaying = true;
        }

        void SendOutValues(float value)
        {
           if (linkedBehavior != null)
                linkedBehavior.UpdateTween(value);
            if (inverseBehavior == null)
                return;
            float inv = Mathf.Clamp01(1f - value);
            inverseBehavior.UpdateTween(inv);
        }

        float animationTime = 0;

        public void onToggle(bool value)
        {
            if (value != syncedState)
            {
                SyncedState = value;
            }
        }

        private void Update()
        {
            if (!isPlaying)
                return;
            animationTime = Mathf.Clamp01(animationTime + (Time.deltaTime * (syncedState ? easing : -easing)));
            isPlaying = animationTime > 0 && animationTime < 1;
            SendOutValues(tweenCurve.Evaluate(animationTime));
        }

        private void Awake()
        {
            if (linkedObject != null)
                linkedBehavior = linkedObject.GetComponent<ITweenClient>();
            if (inverseObject != null)
                inverseBehavior = inverseObject.GetComponent<ITweenClient>();
            if (stateToggle == null)
                stateToggle = GetComponent<SyncedToggle>();
         
        }
        private void Start()
        {
            if (stateToggle != null)
            {
                stateToggle.OnValueChanged.AddListener(onToggle);
                syncedState = stateToggle.isOn;
            }
            SyncedState = syncedState;
            animationTime = syncedState ? 1f : 0f;
        }
    }
}