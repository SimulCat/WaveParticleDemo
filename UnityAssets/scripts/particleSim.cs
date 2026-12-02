
using UnityEngine;
using UnityEngine.UI;

namespace WaveParticleSim
{
    public class particleSim : MonoBehaviour
    {
        [SerializeField] private ParticleSystem particleEmitter;
        [SerializeField] private WaveSlitControls apertureControl;
        [SerializeField] private WaveManager waveTankManager;
        [SerializeField] private QuantumLookup quantumDistribution;
        [Header("UI Components")]
        [SerializeField]
        private Toggle togglePlay;
        [SerializeField]
        private Toggle toggleStop;
        [SerializeField]
        private Toggle toggleReset;
        [SerializeField]
        private bool particlesPlaying;

        private Transform sourceXfrm;
        private Transform apertureXfrm;

        private Color sourceColour = Color.gray;
        [Header("Frequency")]
        private float frequency = 1.5f;
        [SerializeField]
        private float frequencyMax = 2f;
        [SerializeField]
        private float frequencyMin = 1.0f;
        [SerializeField]
        private float lambdaMin = 1.0f;
        [SerializeField]
        private float freqencyFrac = 1f;
        // Only works if particles travel in decreasing X direction
        [Header("Particle Start Conditions")]
        public float apertureX = -100;
        [SerializeField]
        public float averageSpeed = 0.5f;
        [SerializeField]
        private float particleSpeed = 1;
        private bool isStarted = false;
        Vector3 tankPosition = Vector3.zero;
        [SerializeField]
        private float maxZ = 1;
        [SerializeField]
        private float maxX = 2;

        private int currentSlitCount = 0;
        private float currentSlitWidth = 0;
        private float currentSlitPitch = 0;
        private float currentGratingWidth = -1;
        private void checkSourceDimensions()
        {
            if (!isStarted || (apertureControl == null))
                return;
            if (apertureControl.GratingWidth != currentGratingWidth)
            {
                currentGratingWidth = apertureControl.GratingWidth;
                if (particleEmitter == null)
                    return;
                var shapeModule = particleEmitter.shape;
                if (shapeModule.shapeType == ParticleSystemShapeType.Box)
                {
                    Vector3 shapeScale = shapeModule.scale;
                    shapeScale.x = currentGratingWidth * 1.1f;
                    shapeModule.scale = shapeScale;
                }
            }
            if (quantumDistribution != null)
            {
                float slitPitch = apertureControl.AperturePitch;
                float slitWidth = apertureControl.ApertureWidth;
                int slitCount = apertureControl.ApertureCount;
                float lmin = 0;
                if ((slitCount != currentSlitCount) ||
                    (slitWidth != currentSlitWidth) ||
                    (slitPitch != currentSlitPitch))
                {

                    if (waveTankManager != null)
                    {
                        lmin = waveTankManager.LambdaMin;
                        Debug.Log("Lmin=" + lambdaMin);
                    }
                    //generateSpeckleDistribution();
                    if (quantumDistribution.SetGratingByPitch(slitCount, slitWidth, slitPitch, lmin))
                    {
                        currentSlitPitch = slitPitch;
                        currentSlitWidth = slitWidth;
                        currentSlitCount = slitCount;
                    }
                }

            }
        }
        public bool ParticlesPlaying
        {
            get => particlesPlaying;
            set
            {
                if ((value) && (togglePlay != null) && (!togglePlay.isOn))
                    togglePlay.isOn = true;
                if ((!value) && (toggleStop != null) && (!toggleStop.isOn))
                    toggleStop.isOn = true;
                particlesPlaying = value;
                if (particleEmitter != null)
                {
                    if (particlesPlaying)
                        particleEmitter.Play();
                    else
                        particleEmitter.Pause();
                }
            }
        }

        public void PlayChanged()
        {
            if (togglePlay != null)
            {
                if (togglePlay.isOn)
                {
                    ParticlesPlaying = true;
                }
            }
        }

        public void StopChanged()
        {
            if (toggleStop != null)
            {
                if (toggleStop.isOn)
                    ParticlesPlaying = false;
            }
        }

        public void ResetChanged()
        {
            if (toggleReset != null)
            {
                if (toggleReset.isOn)
                {
                    resetParticles();
                    toggleReset.isOn = false;
                }
            }
        }

        public void resetParticles()
        {
            if (particleEmitter != null)
                particleEmitter.Clear();
        }

        private float timeRemaining = 0.5f;

        private void LateUpdate()
        {
            timeRemaining -= Time.deltaTime;
            if (timeRemaining > 0)
                return;
            timeRemaining += 0.1f;
            if ((apertureX <= 0) || !particlesPlaying)
                return;
            if (particleEmitter != null)
            {
                var numParticles = particleEmitter.particleCount;
                var nUpdated = 0;
                var particles = new ParticleSystem.Particle[numParticles];
                numParticles = particleEmitter.GetParticles(particles);
                for (int i = 0; i < numParticles; i++)
                {
                    Vector3 localPos = particles[i].position - tankPosition;
                    if ((Mathf.Abs(localPos.z) > maxZ) || (localPos.x < -maxX))
                    {
                        particles[i].remainingLifetime = 0;
                        nUpdated++;
                    }
                    else if ((particles[i].startLifetime < 10) && (particles[i].position.x < apertureX))
                    {// At Grating
                        nUpdated++;
                        particles[i].startLifetime = 20f;
                        particles[i].remainingLifetime = 120f;
                        if (quantumDistribution != null)
                        {

                            Vector3 vUpdated;
                            Vector3 unit = Vector3.right;
                            unit.z = (quantumDistribution.RandomImpulseFrac(freqencyFrac)); // * planckValue);
                            unit.x = -Mathf.Sqrt(1 - (unit.z * unit.z));
                            vUpdated = unit * particleSpeed;

                            particles[i].velocity = vUpdated;
                        }
                        // Set Velocity
                        nUpdated++;
                    }
                }
                if (nUpdated > 0)
                {
                    particleEmitter.SetParticles(particles, numParticles);
                }
            }
        }

        private void initialize()
        {
            if ((waveTankManager == null) || (!waveTankManager.IsStarted))
                return;
            Debug.Log("Initializing");
            frequencyMax = waveTankManager.MaxFrequency;
            if (frequencyMax <= 0)
                return;
            frequencyMin = waveTankManager.MinFrequency;
            lambdaMin = waveTankManager.LambdaMin;
            isStarted = true;
        }
        public bool checkFrequency()
        {
            if (waveTankManager == null || (!waveTankManager.IsStarted))
                return false;
            bool changed = (frequencyMax != waveTankManager.MaxFrequency);
            if (!changed)
                changed = (frequencyMin != waveTankManager.MinFrequency);
            if (!changed)
                changed = (lambdaMin != waveTankManager.LambdaMin);
            if (changed)
                initialize();
            if (frequency != waveTankManager.Frequency)
            {
                frequency = waveTankManager.Frequency;
                freqencyFrac = Mathf.Clamp(frequency / frequencyMax, 0f, 1f);
                float rangeFrac = (frequency - frequencyMin) / (frequencyMax - frequencyMin);
                sourceColour = QM.lerpColour(rangeFrac);
                float speedFrac = 2 * frequency / frequencyMax;
                var main = particleEmitter.main;
                if (particleEmitter != null)
                {
                    main.startColor = sourceColour * 1.2f;
                    particleSpeed = averageSpeed * speedFrac;
                    main.startSpeed = particleSpeed;
                }
            }
            return true;
        }

        float timeLeft = 2;
        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft < 0)
            {
                timeLeft = 2;
                if (!isStarted || frequencyMax <= 0)
                    initialize();
                if (!isStarted)
                    return;
                Debug.Log("Check Dimensions & Frequency");
                if (!checkFrequency())
                    return;
                if (frequencyMax <= 0)
                    return;
                checkSourceDimensions();
            }
        }

        void Start()
        {
            if (waveTankManager != null)
            {
                Vector2 tankDimensions = waveTankManager.Dimensions;
                maxZ = tankDimensions.y / 2f;
                maxX = tankDimensions.x / 2f;
                tankPosition = waveTankManager.transform.position;
            }
            if (particleEmitter != null)
            {
                sourceXfrm = particleEmitter.transform;
                var main = particleEmitter.main;
                averageSpeed = main.startSpeed.constant;
            }
            if (apertureControl != null)
                apertureXfrm = apertureControl.transform;
            if (apertureXfrm != null)
                apertureX = apertureXfrm.position.x;
            ParticlesPlaying = particlesPlaying;
        }
    }
}