using System.Collections.Generic;
using UnityEngine;


namespace WaveParticleSim
{
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshFilter))]
    // A very basig plane generator adapted from ZeroKelvinTutorials
    public class PlaneGenerated : MonoBehaviour
    {
        [SerializeField]
        private Vector2 dimensions = Vector2.zero;

        public Vector2 Dimensions
        {
            get => dimensions;
            set
            {
                if ((!isInitialized) || dimensions != value)
                {
                    isInitialized = CalculatePlaneDefinition();
                    if (isInitialized)
                        AssignPlane();
                }
                dimensions = value;
            }
        }

        [SerializeField]
        private Vector2Int resolution = Vector2Int.zero;
        public Vector2Int Resolution
        {
            get => resolution;
            set
            {
                if ((!isInitialized) || resolution != value)
                {
                    isInitialized = CalculatePlaneDefinition();
                    if (isInitialized)
                        AssignPlane();
                }
                resolution = value;
            }
        }


        public Material material;
        bool isInitialized = false;

        Mesh theMesh;
        MeshFilter mf;

        List<Vector3> vertices;
        List<Vector2> uvs;
        List<int> triangles;

        bool AssignPlane()
        {
            if (mf == null)
                mf = GetComponent<MeshFilter>();
            if (mf == null)
                return false;
            theMesh = new();
            if (vertices.Count >= 65535)
                theMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            theMesh.vertices = vertices.ToArray();
            theMesh.triangles = triangles.ToArray();
            theMesh.uv = uvs.ToArray();
            //theMesh.RecalculateNormals();
            mf.mesh = theMesh;
            return true;
        }
        bool CalculatePlaneDefinition()
        {
            if ((resolution.x <= 0) || (resolution.y <= 0) || (dimensions.x <= 0) || (dimensions.y <= 0))
                return false;
            vertices = new List<Vector3>();
            uvs = new List<Vector2>();
            float xPitch = dimensions.x / resolution.x;
            float yPitch = dimensions.y / resolution.y;
            float xOffset = dimensions.x / 2;
            float yOffset = dimensions.y / 2;
            for (int y = 0; y < resolution.y + 1; y++)
            {
                for (int x = 0; x < resolution.x + 1; x++)
                {
                    vertices.Add(new Vector3(xOffset - x * xPitch, 0, yOffset - y * yPitch));
                    uvs.Add(new Vector2(x * xPitch / dimensions.x, y * yPitch / dimensions.y));
                }
            }
//Debug.Log("Vertex Count: " + vertices.Count);

            triangles = new List<int>();
            for (int row = 0; row < resolution.y; row++)
            {
                for (int col = 0; col < resolution.x; col++)
                {
                    int i = row * resolution.x + row + col;
                    // First Triangle
                    triangles.Add(i);
                    triangles.Add(i + 1 + resolution.x);
                    triangles.Add(i + 2 + resolution.x);
                    // Second Triangle
                    triangles.Add(i);
                    triangles.Add(i + 2 + resolution.x);
                    triangles.Add(i + 1);
                }
            }
           // Debug.Log("Triangle Count: " + triangles.Count);
            return true;
        }

        /*
        private void Start()
        {
            if (mf != null)
            {
                CalculatePlaneDefinition(dimensions, Resolution);
                AssignPlane();
            }
        }
        */

        void Awake()
        {
            mf = GetComponent<MeshFilter>();
            if (mf != null)
            {
                CalculatePlaneDefinition();
                AssignPlane();
            }
        }
    }
}