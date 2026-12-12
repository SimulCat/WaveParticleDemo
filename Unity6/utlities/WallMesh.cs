using UnityEngine;

namespace QuantumScatter
{
    [RequireComponent(typeof(MeshFilter))]
    public class WallMesh : MonoBehaviour
    {
        [Header("Wall Dimensions")]
        [SerializeField] private float width = 10f;
        [SerializeField] private float length = 10f;
        [SerializeField] private bool noRightWall = false; // If true, the back wall will not be generated (useful for open rooms)
        [SerializeField] private bool addBaseCaps = true; // If true, base caps will be added - turn off to stop z-fighting at floor level
        [SerializeField] private float height = 4f;
        [SerializeField] private float thickness = 0.1f; // 

        [Header("Texture Tiling")]
        [SerializeField] private float uvScaleX = 1f; // Horizontal texture repeats per meter
        [SerializeField] private float uvScaleY = 1f; // Vertical texture repeats per meter

        [Header("Orientation")]
        [SerializeField] private bool faceInside = true; // True for a room interior, False for a building exterior
        private void createWalls()
        {
            if (thickness <= 0f)
                GenerateQuadWalls();
            else
                GenerateThickWalls();
            MeshCollider meshCollider = GetComponent<MeshCollider>();
            if (meshCollider != null)
            {
                meshCollider.sharedMesh = GetComponent<MeshFilter>().sharedMesh;
            }
        }
#if UNITY_EDITOR
        private void OnValidate()
        {
            createWalls();
        }
#endif
        void Start()
        {
            createWalls();
        }

        public void GenerateQuadWalls()
        {
            MeshFilter meshFilter = GetComponent<MeshFilter>();
            Mesh mesh = new Mesh();
            mesh.name = "Procedural_FourWalls";

            // Calculate half dimensions
            float w = width / 2f;
            float l = length / 2f;
            float h = height;

            // 1. Define the 4 corner positions (bottom and top)
            Vector3 b0 = new Vector3(-w, 0, -l); // Front-Left
            Vector3 b1 = new Vector3(w, 0, -l);  // Front-Right
            Vector3 b2 = new Vector3(w, 0, l);   // Back-Right
            Vector3 b3 = new Vector3(-w, 0, l);  // Back-Left

            Vector3 t0 = new Vector3(-w, h, -l);
            Vector3 t1 = new Vector3(w, h, -l);
            Vector3 t2 = new Vector3(w, h, l);
            Vector3 t3 = new Vector3(-w, h, l);

            // 2. Setup Vertices (4 walls * 4 vertices per wall = 16 vertices to allow distinct UVs)
            Vector3[] vertices = new Vector3[]
            {
            // Wall 1: Front (b0 -> b1)
            b0, b1, t0, t1,
            // Wall 2: Right (b1 -> b2)
            b1, b2, t1, t2,
            // Wall 3: Back (b2 -> b3)
            b2, b3, t2, t3,
            // Wall 4: Left (b3 -> b0)
            b3, b0, t3, t0
            };

            // 3. Setup Seamless UVs based on world distance perimeter
            float p0 = 0f;
            float p1 = width;
            float p2 = width + length;
            float p3 = width + length + width;
            float p4 = width + length + width + length;

            Vector2[] uvs = new Vector2[]
            {
            // Wall 1
            new Vector2(p0 * uvScaleX, 0), new Vector2(p1 * uvScaleX, 0), new Vector2(p0 * uvScaleX, h * uvScaleY), new Vector2(p1 * uvScaleX, h * uvScaleY),
            // Wall 2
            new Vector2(p1 * uvScaleX, 0), new Vector2(p2 * uvScaleX, 0), new Vector2(p1 * uvScaleX, h * uvScaleY), new Vector2(p2 * uvScaleX, h * uvScaleY),
            // Wall 3
            new Vector2(p2 * uvScaleX, 0), new Vector2(p3 * uvScaleX, 0), new Vector2(p2 * uvScaleX, h * uvScaleY), new Vector2(p3 * uvScaleX, h * uvScaleY),
            // Wall 4
            new Vector2(p3 * uvScaleX, 0), new Vector2(p4 * uvScaleX, 0), new Vector2(p3 * uvScaleX, h * uvScaleY), new Vector2(p4 * uvScaleX, h * uvScaleY)
            };

            // 4. Setup Triangles (Clockwise vs Counter-Clockwise based on face direction)
            int[] triangles = noRightWall ? new int[18] : new int[24];
            int wallCount = noRightWall ? 3 : 4;
            for (int i = 0; i < wallCount; i++)
            {
                int vOffset = i * 4;
                int tOffset = i * 6;

                if (faceInside)
                {
                    // Triangle 1
                    triangles[tOffset] = vOffset + 0;
                    triangles[tOffset + 1] = vOffset + 1;
                    triangles[tOffset + 2] = vOffset + 2;
                    // Triangle 2
                    triangles[tOffset + 3] = vOffset + 2;
                    triangles[tOffset + 4] = vOffset + 1;
                    triangles[tOffset + 5] = vOffset + 3;
                }
                else
                {
                    // Triangle 1
                    triangles[tOffset] = vOffset + 0;
                    triangles[tOffset + 1] = vOffset + 2;
                    triangles[tOffset + 2] = vOffset + 1;
                    // Triangle 2
                    triangles[tOffset + 3] = vOffset + 2;
                    triangles[tOffset + 4] = vOffset + 3;
                    triangles[tOffset + 5] = vOffset + 1;
                }
            }

            // 5. Assign to mesh
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;

            // 6. Recalculate properties for proper lighting rendering
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            meshFilter.mesh = mesh;
        }

        [SerializeField]
        int vIdx = 0;

        public void GenerateThickWalls()
        {
            Mesh mesh = new Mesh();
            mesh.name = "ProceduralThickWalls";

            // 8 points for the footprint layout (4 outer corners, 4 inner corners)
            // Outer loop (0 to 3), Inner loop (4 to 7)
            float hw = width / 2f;
            float hl = length / 2f;
            float ihw = hw - thickness;
            float ihl = hl - thickness;

            Vector3[] basePoints = new Vector3[8];
            Vector3[] vertices;

            // Outer rings (Counter-clockwise looking down)
            basePoints[0] = new Vector3(-hw, 0, -hl);
            basePoints[1] = new Vector3(hw, 0, -hl);
            basePoints[2] = new Vector3(hw, 0, hl);
            basePoints[3] = new Vector3(-hw, 0, hl);

            // Inner rings (Counter-clockwise looking down)
            if (noRightWall)
            {
                // If no rear wall, we will not generate the inner back wall points
                basePoints[4] = new Vector3(-hw, 0, -ihl); // Front-Left Inner
                basePoints[5] = new Vector3(ihw, 0, -ihl);  // Front-Right Inner
                basePoints[6] = new Vector3(ihw, 0, ihl);   // Back-Right Inner (not used)
                basePoints[7] = new Vector3(-hw, 0, ihl);  // Back-Left Inner (not used)
            }
            else
            {
                basePoints[4] = new Vector3(-ihw, 0, -ihl);
                basePoints[5] = new Vector3(ihw, 0, -ihl);
                basePoints[6] = new Vector3(ihw, 0, ihl);
                basePoints[7] = new Vector3(-ihw, 0, ihl);
            }

            // We have 4 faces: Outer, Inner, Top, Bottom.
            // Each face contains 4 walls. Each wall has 4 vertices.
            // 4 faces * 4 walls * 4 vertices = 64 vertices total to ensure crisp, independent face normals.
            vertices = new Vector3[64];
            vIdx = 0;
            Vector2[] uvs = new Vector2[64];

            int numWalls = noRightWall ? 3 : 4;
            // --- 1. OUTER WALLS (Facing outward) ---
            for (int i = 0; i < numWalls; i++)
            {
                int next = (i + 1) % 4;
                vIdx = AddQuad(vertices, uvs, vIdx, basePoints[i], basePoints[next], height);
            }

            // --- 2. INNER WALLS (Facing inward) ---
            for (int i = 0; i < numWalls; i++)
            {
                int next = (i + 1) % 4;
                // Reverse points order to flip face orientation inward
                vIdx = AddQuad(vertices, uvs, vIdx, basePoints[next + 4], basePoints[i + 4], height);
            }

            int numCaps = noRightWall ? 3 : 4;
            // --- 3. TOP CAP (Facing upward) ---
            for (int i = 0; i < numCaps; i++)
            {
                int next = (i + 1) % 4;
                Vector3 p0 = basePoints[i] + Vector3.up * height;
                Vector3 p1 = basePoints[next] + Vector3.up * height;
                Vector3 p2 = basePoints[next + 4] + Vector3.up * height;
                Vector3 p3 = basePoints[i + 4] + Vector3.up * height;

                vIdx = AddCapQuad(vertices, uvs, vIdx, p0, p1, p2, p3);
            }


            if (addBaseCaps)
            {
                for (int i = 0; i < numCaps; i++)
                {
                    int next = (i + 4) % 4; // inverse layout orientation for bottom culling
                    Vector3 p0 = basePoints[i];
                    Vector3 p1 = basePoints[i + 4];
                    Vector3 p2 = basePoints[((i + 1) % 4) + 4];
                    Vector3 p3 = basePoints[(i + 1) % 4];

                    vIdx = AddCapQuad(vertices, uvs, vIdx, p0, p1, p2, p3);
                }
            }

            if (noRightWall)
            {
                // EndCap for the open walls (facing outward)
                vIdx = AddQuad(vertices, uvs, vIdx, basePoints[4], basePoints[0], height);

                vIdx = AddQuad(vertices, uvs, vIdx, basePoints[3], basePoints[7], height);
            }

            // Generate Triangle Index sequence
            int numQuads = vIdx / 4;
            int[] triangles = new int[numQuads * 6];
            int tIdx = 0;
            for (int i = 0; i < numQuads; i++)
            {
                int v = i * 4;
                triangles[tIdx++] = v;
                triangles[tIdx++] = v + 1;
                triangles[tIdx++] = v + 2;

                triangles[tIdx++] = v;
                triangles[tIdx++] = v + 2;
                triangles[tIdx++] = v + 3;
            }

            // Assign to mesh structure
            Vector3[] finalVertices = new Vector3[vIdx];
            Vector2[] finalUVs = new Vector2[vIdx];
            for (int i = 0; i < vIdx; i++)
            {
                finalVertices[i] = vertices[i];
                finalUVs[i] = uvs[i];
            }
            mesh.vertices = finalVertices;
            mesh.uv = finalUVs;
            mesh.triangles = triangles;

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Bind to Unity Game Object
            GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshCollider meshCollider = GetComponent<MeshCollider>();
            if (meshCollider != null)
            {
                meshCollider.sharedMesh = mesh;
            }
        }

        private int AddQuad(Vector3[] verts, Vector2[] uvs, int idx, Vector3 start, Vector3 end, float h)
        {
            verts[idx] = start;
            verts[idx + 1] = start + Vector3.up * h;
            verts[idx + 2] = end + Vector3.up * h;
            verts[idx + 3] = end;

            // Auto tiling based on dimensions
            float widthDist = Vector3.Distance(start, end);
            uvs[idx] = new Vector2(0, 0);
            uvs[idx + 1] = new Vector2(0, h);
            uvs[idx + 2] = new Vector2(widthDist, h);
            uvs[idx + 3] = new Vector2(widthDist, 0);

            return idx + 4;
        }

        private int AddCapQuad(Vector3[] verts, Vector2[] uvs, int idx, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            verts[idx] = p0;
            verts[idx + 1] = p1;
            verts[idx + 2] = p2;
            verts[idx + 3] = p3;

            // Basic flat coordinates mapping for the perimeter caps
            uvs[idx] = new Vector2(p0.x, p0.z);
            uvs[idx + 1] = new Vector2(p1.x, p1.z);
            uvs[idx + 2] = new Vector2(p2.x, p2.z);
            uvs[idx + 3] = new Vector2(p3.x, p3.z);

            return idx + 4;
        }

    }
}
