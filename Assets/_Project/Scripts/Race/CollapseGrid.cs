using UnityEngine;

namespace Rush.Race
{
    public class CollapseGrid : MonoBehaviour
    {
        [SerializeField] private Vector2 size = new Vector2(80f, 80f);
        [SerializeField, Min(0.5f)] private float tileSize = 4f;
        [SerializeField, Min(0.1f)] private float thickness = 1f;
        [SerializeField, Min(0f)] private float gap = 0.05f;
        [SerializeField] private Material material;

        private void Awake()
        {
            int countX = Mathf.RoundToInt(size.x / tileSize);
            int countZ = Mathf.RoundToInt(size.y / tileSize);

            Vector3 corner = transform.position - new Vector3(size.x, 0f, size.y) * 0.5f;

            for (int x = 0; x < countX; x++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tile.name = $"Tile_{x}_{z}";
                    tile.transform.SetParent(transform);
                    tile.transform.position = corner + new Vector3((x + 0.5f) * tileSize, -thickness * 0.5f, (z + 0.5f) * tileSize);
                    tile.transform.localScale = new Vector3(tileSize - gap, thickness, tileSize - gap);

                    if (material != null)
                        tile.GetComponent<MeshRenderer>().sharedMaterial = material;

                    tile.AddComponent<CollapsePiece>();
                }
            }
        }
    }
}
