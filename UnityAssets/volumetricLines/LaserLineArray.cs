
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Based on the Volumetric lines algorithm by Sebastien Hillaire
/// https://web.archive.org/web/20111202022753/http://sebastien.hillaire.free.fr/index.php?option=com_content&view=article&id=57&Itemid=74
/// </summary>
namespace QuantumScatter
{

    [Serializable]
    public struct LineSegment
    {
        public Vector3 start;
        public Vector3 end;
        public LineSegment(Vector3 start, Vector3 end)
        {
            this.start = start;
            this.end = end;
        }
    }
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class LaserLineArray : MonoBehaviour
    {
        // Used to compute the average value of all the Vector3's components:
        private readonly Vector3 Average = new Vector3(1f / 3f, 1f / 3f, 1f / 3f);

        #region parameters
        /// <summary>
        /// Light saber factor
        /// </summary>
        [SerializeField]
        [Range(0.0f, 1.0f)]
        private float _lightSaberEffect;
        private bool _hasSaberEffect = false;
        /// <summary>
        /// Get or set the light saber factor of this volumetric line's _material
        /// </summary>
        public float LightSaberEffect
        {
            get { return _lightSaberEffect; }
            set
            {
                _lightSaberEffect = value;
                if (_material != null)
                {
                    _material.SetFloat("_LightSaberFactor", _lightSaberEffect);
                }
            }
        }
        /// <summary>
        /// Line Array
        /// </summary>
        [SerializeField]
        private List <LineSegment> lines = new List<LineSegment>();
        /// <summary>
        /// Line Length
        /// </summary>
        public List <LineSegment> Lines
        {   get => lines;
            set
            {
                lines = value;
                BuildMesh();
            }
        }
        [SerializeField, Range(0f, 0.1f)]//, FieldChangeCallback(nameof(LineWidth))]
        private float lineWidth = 0.03f;
        public float LineWidth
        {
            get => lineWidth;
            set
            {
                //Debug.Log(string.Format("{0}: lineWidth {1:F2}", gameObject.name, value));
                lineWidth = value;
                if (_material != null)
                {
                    _material.SetFloat("_LineWidth", lineWidth);
                }
                CalculateBounds();
            }
        }

        /// <summary>
        /// This GameObject's specific _material
        /// </summary>
        [SerializeField]
        private Material _material;
        /// <summary>
        /// This GameObject's _mesh filter
        /// </summary>
        private MeshFilter _meshFilter;
        private Mesh _mesh;

        /// <summary>
        /// Template material
        /// </summary>
        [SerializeField]
        private Material templateMaterial;
        #endregion

        #region properties


        [SerializeField]
        public Color lineColour = Color.cyan;

        private Color currentColour = Color.white;
        [SerializeField, Range(0f, 1f)]
        private float alpha = 1;

        public Color LineColour
        {
            get => lineColour;
            set
            {
                lineColour = value;
                if (_material != null)
                    _material.color = lineColour;
            }
        }

        private float _alpha = -1;
        public float Alpha
        {
            get => alpha;
            set
            {
                //Debug.Log(string.Format("{0}: alpha {1:F2}", gameObject.name, value));
                alpha = value;
                if (_material != null && _alpha != alpha)
                {
                    _material.SetFloat("_Intensity", alpha);
                    _alpha = alpha;
                }
            }
        }

        /// <summary>
        /// Gets or sets the template material.
        /// Setting this will only have an impact once. 
        /// Subsequent changes will be ignored.
        /// </summary>
        public Material TemplateMaterial
        {
            get { return templateMaterial; }
            set { templateMaterial = value; }
        }

        #endregion
        #region mesh calculations
        private bool CalculateBounds()
        {
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;
            if (lines.Count > 0)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    min = new Vector3(
                        Mathf.Min(min.x, lines[i].start.x),
                        Mathf.Min(min.y, lines[i].start.y),
                        Mathf.Min(min.z, lines[i].start.z)
                    );
                    max = new Vector3(
                        Mathf.Max(max.x, lines[i].start.x),
                        Mathf.Max(max.y, lines[i].start.y),
                        Mathf.Max(max.z, lines[i].start.z)
                    );
                    min = new Vector3(
                        Mathf.Min(min.x, lines[i].end.x),
                        Mathf.Min(min.y, lines[i].end.y),
                        Mathf.Min(min.z, lines[i].end.z)
                    );
                    max = new Vector3(
                        Mathf.Max(max.x, lines[i].end.x),
                        Mathf.Max(max.y, lines[i].end.y),
                        Mathf.Max(max.z, lines[i].end.z)
                    );
                }
            }
            Bounds bounds = new Bounds();
            bounds.min = min;
            bounds.max = max;
            _mesh.bounds.SetMinMax(min, max);
            return true;
        }

        /// <summary>
        /// Updates the bounds of this line according to the current properties, 
        /// which there are: start point, end point, line width, scaling of the object.
        /// </summary>

        /// <summary>
        /// Sets the start and end points - updates the data of the Mesh.
        /// </summary>
        /// 
        //[SerializeField]
        private Vector3[] _vertexPositions;
        private Vector3[] _otherPositions;

        private int appendVertices(int idx, Vector3 start, Vector3 end)
        {
            for (int i = 0; i < 4; i++, idx++)
            {
                _vertexPositions[idx] = start;
                _otherPositions[idx] = end;
            }
            for (int i = 0; i < 4; i++, idx++)
            {
                _vertexPositions[idx] = end;
                _otherPositions[idx] = start;
            }
            return idx;
        }

        int prevVertexCount = -1;
        [SerializeField]
        int vertexCount = 0;
        public void BuildMesh()
        {
            int lineCount =  (lines != null) ? lines.Count : 0;
            vertexCount = lineCount * 8;
            if (vertexCount != prevVertexCount)
            {
                _vertexPositions = new Vector3[vertexCount];
                _otherPositions = new Vector3[vertexCount];
            }
            int vertIdx = 0;
            for (int i = 0; i < lineCount; i++)
                vertIdx = appendVertices(vertIdx, lines[i].start, lines[i].end);
            if (_mesh == null)
                return;
            if (prevVertexCount != vertexCount)
                _mesh.Clear();
            _mesh.vertices = _vertexPositions;
            _mesh.normals = _otherPositions;
            if (prevVertexCount != vertexCount)
                initUVs(vertexCount);
            prevVertexCount = vertexCount;
            CalculateBounds();
        }

        private bool initUVs(int numVertices)
        {
            if (_mesh == null)
                return false;
            Vector2[] uvs = new Vector2[numVertices];
            Vector2[] uv2 = new Vector2[numVertices];
            int lineCount = (lines != null) ? lines.Count : 0;
            int t = 0;
            int o = 0;
            for (int i = 0; i < lineCount; i++)
            {
                uvs[t++] = new Vector2(1.0f, 1.0f);
                uvs[t++] = new Vector2(1.0f, 0.0f);
                uvs[t++] = new Vector2(0.5f, 1.0f);
                uvs[t++] = new Vector2(0.5f, 0.0f);
                uvs[t++] = new Vector2(0.5f, 0.0f);
                uvs[t++] = new Vector2(0.5f, 1.0f);
                uvs[t++] = new Vector2(0.0f, 0.0f);
                uvs[t++] = new Vector2(0.0f, 1.0f);

                uv2[o++] = new Vector2(1.0f, 1.0f);
                uv2[o++] = new Vector2(1.0f, -1.0f);
                uv2[o++] = new Vector2(0.0f, 1.0f);
                uv2[o++] = new Vector2(0.0f, -1.0f);
                uv2[o++] = new Vector2(0.0f, 1.0f);
                uv2[o++] = new Vector2(0.0f, -1.0f);
                uv2[o++] = new Vector2(1.0f, 1.0f);
                uv2[o++] = new Vector2(1.0f, -1.0f);
            }
            _mesh.uv = uvs;
            _mesh.uv2 = uv2;
            int idx = 0;
            int[] indices = new int[lineCount * 18];
            for (int i = 0; i < lineCount; i++)
            {
                int offs = i * 8;
                // 2, 1, 0,
                indices[idx++] = offs + 2; indices[idx++] = offs + 1; indices[idx++] = offs + 0;
                // 3, 1, 2,
                indices[idx++] = offs + 3; indices[idx++] = offs + 1; indices[idx++] = offs + 2;
                // 4, 3, 2,
                indices[idx++] = offs + 4; indices[idx++] = offs + 3; indices[idx++] = offs + 2;
                // 5, 4, 2,
                indices[idx++] = offs + 5; indices[idx++] = offs + 4; indices[idx++] = offs + 2;
                // 4, 5, 6,
                indices[idx++] = offs + 4; indices[idx++] = offs + 5; indices[idx++] = offs + 6;
                // 6, 5, 7
                indices[idx++] = offs + 6; indices[idx++] = offs + 5; indices[idx++] = offs + 7;
            }
            _mesh.SetIndices(indices, MeshTopology.Triangles, 0);
            return true;
        }

        /// <summary>
        /// Calculates the (approximated) _LineScale factor based on the object's scale.
        /// </summary>
        private float CalculateLineScale()
        {
            return Vector3.Dot(transform.lossyScale, Average);
        }

        private void UpdateLineScale()
        {
            if (_material != null)
            {
                _material.SetFloat("_LineScale", CalculateLineScale());
            }
        }

        /// <summary>
        /// Sets all _material properties (color, width, light saber factor, start-, endpos)
        /// </summary>
        private void SetAllMaterialProperties()
        {
            if (_material != null)
            {
                _material.color = lineColour;
                _material.SetFloat("_Intensity", alpha);
                _material.SetFloat("_LineWidth", lineWidth);
                if (_hasSaberEffect)
                    _material.SetFloat("_LightSaberFactor", _lightSaberEffect);
                UpdateLineScale();
            }
        }


        #endregion
        #region events

#if UNITY_EDITOR
        private void OnValidate()
        {
            SetAllMaterialProperties();
        }
#endif

        private void Awake()
        {
            _meshFilter = GetComponent<MeshFilter>();
            _mesh = new Mesh();
            _meshFilter.mesh = _mesh;
            MeshRenderer mr = GetComponent<MeshRenderer>();
            mr.material = templateMaterial;
            _material = mr.material;
        }
        private void Start()
        {
            BuildMesh();
            SetAllMaterialProperties();
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            foreach (LineSegment line in lines)
            {
                Gizmos.DrawLine(gameObject.transform.TransformPoint(line.start), gameObject.transform.TransformPoint(line.end));
            }
        }

        #endregion
    }
}