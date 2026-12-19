using UnityEngine;

namespace NewHorizon.Ocean
{
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class OceanMeshGenerator : MonoBehaviour
    {
        [SerializeField] private float size = 260f;
        [SerializeField, Range(16, 160)] private int resolution = 120;

        private Mesh _generatedMesh;

        private void OnEnable()
        {
            BuildMeshIfNeeded();
        }

        public void BuildMeshIfNeeded()
        {
            MeshFilter mf = GetComponent<MeshFilter>();
            if (mf == null) return;

            if (_generatedMesh != null && mf.sharedMesh == _generatedMesh) return;

            int vertsPerSide = resolution + 1;
            int vertCount = vertsPerSide * vertsPerSide;

            var vertices = new Vector3[vertCount];
            var normals = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var triangles = new int[resolution * resolution * 6];

            float halfSize = size * 0.5f;
            float step = size / resolution;

            for (int z = 0; z < vertsPerSide; z++)
            {
                for (int x = 0; x < vertsPerSide; x++)
                {
                    int idx = z * vertsPerSide + x;
                    float wx = -halfSize + x * step;
                    float wz = -halfSize + z * step;
                    vertices[idx] = new Vector3(wx, 0f, wz);
                    normals[idx] = Vector3.up;
                    uvs[idx] = new Vector2((float)x / resolution, (float)z / resolution);
                }
            }

            int tri = 0;
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    int bl = z * vertsPerSide + x;
                    int br = bl + 1;
                    int tl = bl + vertsPerSide;
                    int tr = tl + 1;

                    triangles[tri++] = bl;
                    triangles[tri++] = tl;
                    triangles[tri++] = tr;

                    triangles[tri++] = bl;
                    triangles[tri++] = tr;
                    triangles[tri++] = br;
                }
            }

            _generatedMesh = new Mesh
            {
                name = "NH_OceanSurfaceMesh",
                indexFormat = vertCount > 65535
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16
            };
            _generatedMesh.vertices = vertices;
            _generatedMesh.normals = normals;
            _generatedMesh.uv = uvs;
            _generatedMesh.triangles = triangles;
            _generatedMesh.RecalculateBounds();

            mf.sharedMesh = _generatedMesh;
        }
    }
}
