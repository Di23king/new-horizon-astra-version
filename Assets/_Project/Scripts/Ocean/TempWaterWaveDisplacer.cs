using UnityEngine;
using UnityEngine.Rendering;

namespace NewHorizon.Ocean
{
    /// <summary>
    /// [TEMP] CPU-смещение вершин тестовой водной поверхности волной Герстнера.
    /// Нужен, чтобы уже на Этапе 1 видеть живую воду и проверять математику волн.
    /// Этап 2: визуал переходит к GPU-шейдеру NH_Water — Stage2GraphicsSetup
    /// выставляет AnimateOnCpu=false (сетка строится, коллайдер остаётся плоским,
    /// вершины больше не анимируются на CPU). Компонент убирается на Этапе 6.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(OceanSimulation))]
    public class TempWaterWaveDisplacer : MonoBehaviour
    {
        [SerializeField] int segments = 120;
        [SerializeField] float size = 250f;

        [Tooltip("Этап 2: false — визуал делает GPU-шейдер воды; сетка и коллайдер строятся как раньше.")]
        [SerializeField] bool animateOnCpu = true;

        /// <summary>Этап 2: false = GPU-шейдер анимирует волну, CPU только строит сетку.</summary>
        public bool AnimateOnCpu
        {
            get => animateOnCpu;
            set => animateOnCpu = value;
        }

        MeshFilter _filter;
        OceanSimulation _sim;
        Mesh _mesh;
        Vector3[] _vertices;

        void Awake()
        {
            _filter = GetComponent<MeshFilter>();
            _sim = GetComponent<OceanSimulation>();

            // Сетка строится в метрах (size), поэтому масштаб трансформа сбрасывается:
            // иначе локальная сетка 250 м умножилась бы на scale примитива.
            transform.localScale = Vector3.one;

            BuildGrid();
            ApplyStaticCollider();
        }

        void BuildGrid()
        {
            segments = Mathf.Clamp(segments, 8, 400);
            size = Mathf.Max(20f, size);

            int vertsPerSide = segments + 1;
            _vertices = new Vector3[vertsPerSide * vertsPerSide];
            var uvs = new Vector2[_vertices.Length];
            var triangles = new int[segments * segments * 6];

            float half = size * 0.5f;
            float step = size / segments;

            for (int z = 0; z <= segments; z++)
            {
                for (int x = 0; x <= segments; x++)
                {
                    int i = z * vertsPerSide + x;
                    _vertices[i] = new Vector3(-half + x * step, 0f, -half + z * step);
                    uvs[i] = new Vector2((float)x / segments, (float)z / segments);
                }
            }

            int t = 0;
            for (int z = 0; z < segments; z++)
            {
                for (int x = 0; x < segments; x++)
                {
                    int i = z * vertsPerSide + x;
                    triangles[t++] = i;
                    triangles[t++] = i + vertsPerSide;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + vertsPerSide;
                    triangles[t++] = i + vertsPerSide + 1;
                }
            }

            _mesh = new Mesh
            {
                name = "OceanTestGrid",
                indexFormat = IndexFormat.UInt32
            };
            _mesh.vertices = _vertices;
            _mesh.uv = uvs;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            _filter.sharedMesh = _mesh;
        }

        void ApplyStaticCollider()
        {
            // Плоский коллайдер по той же сетке (без волн) — игрок ходит стабильно.
            // Волновая физика плота подключается на Этапе 4 (плавучесть).
            var meshCollider = GetComponent<MeshCollider>();
            if (meshCollider == null) meshCollider = gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = null; // сброс перед присвоением, чтобы Unity перестроила физику
            meshCollider.sharedMesh = _mesh;
        }

        void LateUpdate()
        {
            if (!animateOnCpu) return;
            if (_sim == null || _vertices == null || _mesh == null) return;

            for (int i = 0; i < _vertices.Length; i++)
            {
                _vertices[i] = _sim.SampleDisplacedPosition(_vertices[i]);
            }

            _mesh.vertices = _vertices;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
