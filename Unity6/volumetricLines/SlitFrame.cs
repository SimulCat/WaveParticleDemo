using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuantumScatter
{
    public class SlitFrame : MonoBehaviour
    {
        [SerializeField]
        private List <LaserLineArray> laserLineArrays;
        [SerializeField]
        private Vector3 simSize = new Vector3(3.84f, 1.96f,0.5f); // Size of the simulation area in meters
        [SerializeField]
        private float slitWidth = 0.1f; // Width of the slit in meters
        [SerializeField]
        private float slitPitch = 0.2f; // Pitch of the slit in meters
        [SerializeField]
        private float slitOffset = 0.2f; // Distance of the slit from x=0 in meters
        [SerializeField] int slitCount = 0; // Number of slits
        private bool sizeChanged = true;
        [SerializeField]
        private bool slitsChanged = true; // Flag to indicate if slits have changed

        public bool IsVisible
        {
            set
            {
                if (laserLineArrays != null)
                {
                    foreach (var item in laserLineArrays)
                    {
                        if (item != null)
                            item.gameObject.SetActive(value);
                    }
                }
            }
        }
        public Color FrameColour
        {
            set
            {
                if (laserLineArrays != null)
                {
                    foreach (var item in laserLineArrays)
                    {
                        if (item != null)
                            item.LineColour = value;
                    }
                }
            }
        }

        public Vector3 SimSize
        {             
            get => simSize;
            set
            {
                if (simSize != value)
                {
                    simSize = value;
                    sizeChanged = true;
                    initFrames();
                }
            }
        }
        private void initFrames()
        {
            {
                List<LineSegment> lines = new List<LineSegment>();
                Vector2 halfDims = simSize / 2;
                if (!sizeChanged && !slitsChanged)
                    return; // No changes to apply, exit early
                lines.Clear();
                lines.Add(new LineSegment(new Vector2(-halfDims.x, -halfDims.y), new Vector3(halfDims.x, -halfDims.y)));
                lines.Add(new LineSegment(new Vector2(-halfDims.x, halfDims.y), new Vector3(halfDims.x, halfDims.y)));
                lines.Add(new LineSegment(new Vector2(-halfDims.x, -halfDims.y), new Vector3(-halfDims.x, halfDims.y)));
                lines.Add(new LineSegment(new Vector2(halfDims.x, -halfDims.y), new Vector3(halfDims.x, halfDims.y)));
                if ((slitCount > 0) && (slitOffset > 0))
                {
                    float gratingWidth = (slitCount-1) * slitPitch + slitWidth;
                    // Edd end lines
                    float halfGratingWidth = gratingWidth * 0.5f;
                    float slitPos = -halfDims.x + slitOffset;
                    float sideBarLength = simSize.y * 0.5f - halfGratingWidth;
                    lines.Add(new LineSegment(new Vector2(slitPos, -halfDims.y), new Vector2(slitPos, -halfDims.y+sideBarLength)));
                    lines.Add(new LineSegment(new Vector2(slitPos, halfDims.y), new Vector2(slitPos, halfDims.y - sideBarLength)));
                    float barStart = -halfDims.y + sideBarLength + slitWidth;
                    float barLength = slitPitch - slitWidth;
                    for (int i = 1; i < slitCount; i++)
                    {
                        lines.Add(new LineSegment(new Vector2(slitPos, barStart), new Vector2(slitPos, barStart+barLength)));
                        barStart += slitPitch;
                    }
                }
                slitsChanged = false;
                sizeChanged = false;
                if (laserLineArrays != null)
                {
                    foreach (var item in laserLineArrays)
                    {
                        if (item != null)
                            item.Lines = lines;
                    }
                }
            }
        }

        public float SlitWidth
        {
            get => slitWidth;
            set
            {
                slitsChanged |= (slitWidth != value);
                {
                    slitWidth = value;
                }
            }
        }

        public float SlitPitch
        {
            get => slitPitch;
            set
            {
                slitsChanged |= (slitPitch != value);
                {
                    slitPitch = value;
                }
            }
        }
         
        public float SlitOffset
        {
            get => slitOffset;
            set
            {
                slitsChanged |= (slitOffset != value);
                {
                    slitOffset = value;
                }
            }
        }

        public int SlitCount
        {
            get => slitCount;
            set
            {
                slitsChanged |= (slitCount != value);
                {
                    slitCount = value;
                }
            }
        }
#if UNITY_EDITOR
        public void OnValidate()
        {
            if (laserLineArrays == null)
                laserLineArrays = new List<LaserLineArray>();
            if (laserLineArrays.Count == 0)
            {
                LaserLineArray lla =  GetComponent<LaserLineArray>();
                if (lla != null)
                    laserLineArrays.Add(lla);
            }
            initFrames();
        }
#endif
        public void Awake()
        {
            if (laserLineArrays == null)
                laserLineArrays = new List<LaserLineArray>();
        }

        // Start is called before the first frame update
        void Start()
        {

        }

        // Update is called once per frame
        void Update()
        {
            if (slitsChanged || sizeChanged) 
                initFrames();
        }
    }
}
