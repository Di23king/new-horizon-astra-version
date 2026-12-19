using UnityEngine;

namespace NewHorizon.Raft
{
    public class RaftFoundationTile : MonoBehaviour
    {
        public const float TileSize = 2.0f;

        [SerializeField] private Vector2Int gridCoord;
        [SerializeField] private float maxDurability = 100f;
        [SerializeField] private float currentDurability = 100f;

        public Vector2Int GridCoord => gridCoord;
        public float MaxDurability => maxDurability;
        public float CurrentDurability => currentDurability;

        public void Initialize(Vector2Int coord, Material woodMaterial = null)
        {
            gridCoord = coord;
            currentDurability = maxDurability;
            transform.localPosition = new Vector3(coord.x * TileSize, 0f, coord.y * TileSize);
            transform.localRotation = Quaternion.identity;

            if (woodMaterial != null)
            {
                foreach (var renderer in GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = woodMaterial;
                }
            }
        }

        public void ApplyDamage(float amount)
        {
            if (amount <= 0f) return;
            currentDurability = Mathf.Max(0f, currentDurability - amount);
        }

        public void Repair(float amount)
        {
            if (amount <= 0f) return;
            currentDurability = Mathf.Min(maxDurability, currentDurability + amount);
        }

        public static RaftFoundationTile CreateStarterTile(Transform parent, Vector2Int coord, Material woodMat)
        {
            var tileGo = new GameObject($"RaftTile_{coord.x}_{coord.y}");
            tileGo.transform.SetParent(parent, false);
            tileGo.tag = "Raft";

            var box = tileGo.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, 0f);
            box.size = new Vector3(TileSize, 0.24f, TileSize);

            // Build plank deck visuals (4 planks per 2x2 tile for tactile detail)
            const int plankCount = 4;
            float plankWidth = (TileSize - 0.08f) / plankCount;
            for (int i = 0; i < plankCount; i++)
            {
                var plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plank.name = $"Plank_{i}";
                DestroyImmediateIfNeeded(plank.GetComponent<Collider>());
                plank.transform.SetParent(tileGo.transform, false);
                float offsetX = -TileSize * 0.5f + plankWidth * 0.5f + 0.04f + i * plankWidth;
                plank.transform.localPosition = new Vector3(offsetX, 0.04f, 0f);
                plank.transform.localScale = new Vector3(plankWidth * 0.92f, 0.08f, TileSize * 0.98f);
                if (woodMat != null) plank.GetComponent<Renderer>().sharedMaterial = woodMat;
            }

            // Crossbeams underneath for buoyancy feel
            for (int b = -1; b <= 1; b += 2)
            {
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = $"FloatLog_{b}";
                DestroyImmediateIfNeeded(beam.GetComponent<Collider>());
                beam.transform.SetParent(tileGo.transform, false);
                beam.transform.localPosition = new Vector3(0f, -0.08f, b * 0.65f);
                beam.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                beam.transform.localScale = new Vector3(0.22f, TileSize * 0.48f, 0.22f);
                if (woodMat != null) beam.GetComponent<Renderer>().sharedMaterial = woodMat;
            }

            var tile = tileGo.AddComponent<RaftFoundationTile>();
            tile.Initialize(coord, woodMat);
            return tile;
        }

        private static void DestroyImmediateIfNeeded(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
