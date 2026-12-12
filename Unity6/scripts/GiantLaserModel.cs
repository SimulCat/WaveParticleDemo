//Laser Controller

using UnityEngine;
namespace QuantumScatter
{
    public class GiantLaserModel : MonoBehaviour,ILaserControl {

        [Tooltip("Laser Start Point transform.")]
        public Transform StartPoint;

        [Tooltip("Local direction of the Laser from Start Point.")]
        public string LaserDirection = "X";

        //[Tooltip("Enable 2D mode, If off 3D mode is used.")]
        //public bool Use2D = false;

        [Tooltip("Physics Raycast Masking.")]
        public LayerMask LaserMask = 1;

        [Tooltip("Show Beam")]
        [SerializeField] bool laserOn = true;
        public bool LaserOn
        {
            get => laserOn;
            set
            {
                if (laserOn != value)
                {
                    laserOn = value;
                    beamChanged = true;
                }
            }
        }

        public float EndFlareOffset = 0.05f;

        public Transform SourceFlare;
        public Transform MidFlare;
        public Transform EndFlare;
        public Transform ExitLight;

        public bool AddSourceLight = true;
        public bool AddEndLight = true;
        public GameObject[] neonSpirals;

        [SerializeField,ColorUsage(true, true)]
        Color laserColor = Color.yellow;
        private bool colorChanged = false;

        public Color LaserColor
        {
            get => laserColor;
            set
            {
                if (laserColor != value)
                {
                    colorChanged = true;
                    laserColor = value;
                }
                beamChanged |= colorChanged;
            }

        } 

        [Tooltip("Width of Laser.")]
        public float beamThickness = 1.0f;

        [Tooltip("Maximum distance of Laser.")]
        public float LaserDist = 20.0f;

        [SerializeField] LaserArrow laserBeam;
        private Ray ray;
        private Vector3 EndPos;
        private RaycastHit hit;
        //private float ViewAngle;
        private Vector3 LaserDir;
        private bool beamChanged = true;
        private Light SourceLight;

        private void Awake()
        {
            if (!StartPoint)
                StartPoint = gameObject.transform;
        }
        void Start()
        {
            // Make lights as Required
            if (AddSourceLight)
            {
                StartPoint.gameObject.AddComponent<Light>();
                SourceLight = StartPoint.GetComponent<Light>();
                if (SourceLight != null)
                {
                    SourceLight.intensity = gameObject.transform.localScale.y * 0.1f;
                    SourceLight.range = gameObject.transform.localScale.y * 0.1f;
                    SourceLight.color = LaserColor;
                }

                if (AddEndLight)
                {
                    if (EndFlare)
                    {
                        //EndFlare.gameObject.AddComponent<Light>();
                        Light tmp = EndFlare.GetComponent<Light>();
                        //tmp.intensity = gameObject.transform.localScale.y;
                        tmp.range = EndFlareOffset * 2; ;
                    }
                    else { Debug.Log("To use End Light, please assign an End Flare"); }
                }


                if (LaserDirection == "x" || LaserDirection == "y" || LaserDirection == "z" || LaserDirection == "X" || LaserDirection == "Y" || LaserDirection == "Z")
                {
                }
                else
                {
                    Debug.Log("Laser Direction can only be X, Y or Z");
                }
                LaserColor = laserColor;
                colorChanged = true;
                beamChanged = true;
            }//end start
        }
        /////////////////////////////////////
        void LateUpdate()
        {
            if (beamChanged)
            {
                beamChanged = false;
                if (LaserDirection == "x" || LaserDirection == "X")
                {
                    LaserDirection = "X";
                    LaserDir = StartPoint.right;
                }
                else if (LaserDirection == "y" || LaserDirection == "Y")
                {
                    LaserDirection = "Y";
                    LaserDir = StartPoint.up;
                }
                else if (LaserDirection == "z" || LaserDirection == "Z")
                {
                    LaserDirection = "Z";
                    LaserDir = StartPoint.forward;
                }
                else
                {
                    LaserDir = StartPoint.forward;
                }
                if (EndFlare != null)
                    EndFlare.gameObject.SetActive(laserOn);
                if (laserBeam != null)
                {
                    laserBeam.LineWidth = beamThickness;
                    laserBeam.LineColour = LaserColor;
                    laserBeam.gameObject.SetActive(laserOn);
                }
                if (colorChanged)
                {
                    if (neonSpirals != null)
                    {
                        foreach (GameObject sp in neonSpirals)
                        {
                            Renderer rSpiral = sp.GetComponent<Renderer>();
                            if (rSpiral)
                                rSpiral.material.color = LaserColor * 1.5f;
                        }
                    }
                    //Flare Control
                    Light tmp;
                    Color noAlpha = LaserColor;
                    noAlpha.a = 1;
                    if (SourceLight != null)
                    {
                        SourceLight.color = noAlpha;
                        //tmp.range = gameObject.transform.localScale.y * 0.5f;
                        SourceLight.enabled = true;
                    }
                    if (SourceFlare)
                    {
                        if (!SourceFlare.gameObject.activeSelf)
                            SourceFlare.gameObject.SetActive(true);
                        tmp = SourceFlare.GetComponent<Light>();
                        tmp.color = noAlpha;
                        //tmp.range = gameObject.transform.localScale.y * 0.2f;
                        tmp.enabled = true;
                    }
                    if (MidFlare)
                    {
                        if (!MidFlare.gameObject.activeSelf)
                            MidFlare.gameObject.SetActive(true);
                        tmp = MidFlare.GetComponent<Light>();
                        tmp.color = noAlpha;
                        //tmp.range = gameObject.transform.localScale.y * 0.5f;
                        MidFlare.position = transform.position;
                        tmp.enabled = true;
                    }
                    if (ExitLight)
                    {
                        if (!ExitLight.gameObject.activeSelf)
                            ExitLight.gameObject.SetActive(true);
                        tmp = ExitLight.GetComponent<Light>();
                        //tmp.range = gameObject.transform.localScale.y * 0.5f;
                        tmp.color = noAlpha;
                        tmp.enabled = true;
                    }
                    if (EndFlare)
                    {
                        tmp = EndFlare.GetComponent<Light>();
                        tmp.color = LaserColor;
                        tmp.enabled = laserOn;
                    }// end flare        

                    if (laserBeam != null)
                    {
                        if (laserOn)
                        {
                            // laserBeam.Thickness = beamThickness;
                            Color lineColor = LaserColor * 1.5f;
                            lineColor.a = 0.1f;
                            laserBeam.LineColour = lineColor;

                            ray = new Ray(StartPoint.position, LaserDir);
                            //Vector3 NewRay = Vector3(ray.GetPoint);
                            if (Physics.Raycast(ray, out hit, LaserDist, LaserMask))
                            {
                                EndPos = hit.point;
                                EndPos.y = gameObject.transform.position.y;
                                //EndPos = hit.point - StartPoint.localPosition;
                                if (EndFlare && AddEndLight)
                                {
                                    laserBeam.LineLength = Vector3.Distance(laserBeam.transform.position, EndPos);
                                    if (!EndFlare.gameObject.activeSelf)
                                        EndFlare.gameObject.SetActive(true);
                                    if (EndFlareOffset > 0)
                                    {
                                        EndFlare.GetComponent<Light>().enabled = true;
                                        EndFlare.GetComponent<Light>().range = EndFlareOffset * 1.5f;
                                    }
                                    if (EndFlareOffset > 0)
                                        EndFlare.transform.position = hit.point + hit.normal * EndFlareOffset;
                                    else
                                        EndFlare.position = EndPos;
                                }
                            }
                            else
                            {
                                if (AddEndLight && EndFlare)
                                {
                                    EndFlare.GetComponent<Light>().enabled = false;
                                }
                                EndPos = ray.GetPoint(LaserDist);
                            }
                            Vector3 BeamEnd = transform.InverseTransformPoint(EndPos);

                        }
                    }
                    if (SourceLight != null)
                        SourceLight.enabled = AddSourceLight;
                    if (SourceFlare)
                        SourceFlare.GetComponent<Light>().enabled = laserOn;
                    if (AddEndLight)
                    {
                        if (EndFlare)
                        {
                            EndFlare.GetComponent<Light>().enabled = laserOn;
                        }
                    }
                    colorChanged = false;
                }
            }//end Laser On   
        }//end Update

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (laserBeam == null)
                laserBeam = GetComponentInChildren<LaserArrow>();
            if (laserBeam != null)
            {
                laserBeam.LineWidth = beamThickness;
                laserBeam.LineColour = LaserColor;
            }
        }
#endif
    }
}
