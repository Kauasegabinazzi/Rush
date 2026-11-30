using Rush.Race;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rush.Presentation
{
    public class GooWave : MonoBehaviour
    {
        [SerializeField] private CollapseRun run;
        [SerializeField] private Transform pathRoot;
        [SerializeField] private Material gooMaterial;

        [Header("Flood")]
        [SerializeField, Min(4f)] private float width = 110f;
        [SerializeField, Min(0.5f)] private float rowSpacing = 2f;
        [SerializeField, Min(0.5f)] private float columnSpacing = 3f;
        [SerializeField] private float lift = 0.9f;

        [Header("Front blobs")]
        [SerializeField, Min(0)] private int blobCount = 10;
        [SerializeField] private Vector2 blobSize = new Vector2(7f, 15f);
        [SerializeField, Min(0f)] private float blobBob = 1f;

        private static readonly int ProgressId = Shader.PropertyToID("_GooProgress");
        private static readonly int ClipId = Shader.PropertyToID("_ClipByProgress");

        private TrackPath path;
        private Terrain terrain;
        private MeshRenderer flood;
        private MaterialPropertyBlock block;
        private Transform[] blobs;
        private float[] blobSides;
        private float[] blobSizes;
        private float[] blobPhases;

        private void Start()
        {
            if (run == null || pathRoot == null || pathRoot.childCount < 2 || gooMaterial == null)
            {
                enabled = false;
                return;
            }

            terrain = Terrain.activeTerrain;
            path = new TrackPath(ReadPath());
            block = new MaterialPropertyBlock();
            BuildFlood();
            BuildBlobs();
        }

        private void LateUpdate()
        {
            float front = run.WaveProgress;

            flood.GetPropertyBlock(block);
            block.SetFloat(ProgressId, front);
            block.SetFloat(ClipId, 1f);
            flood.SetPropertyBlock(block);

            MoveBlobs(front);
        }

        private Vector3[] ReadPath()
        {
            var points = new Vector3[pathRoot.childCount];
            for (int i = 0; i < points.Length; i++)
                points[i] = pathRoot.GetChild(i).position;
            return points;
        }

        private void BuildFlood()
        {
            int rows = Mathf.CeilToInt(path.Length / rowSpacing) + 1;
            int columns = Mathf.CeilToInt(width / columnSpacing) + 1;
            var vertices = new Vector3[rows * columns];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[(rows - 1) * (columns - 1) * 6];

            for (int r = 0; r < rows; r++)
            {
                float along = Mathf.Min(r * rowSpacing, path.Length);
                Vector3 center = path.PointAt(along);
                Vector3 right = RightAt(along);

                for (int c = 0; c < columns; c++)
                {
                    float offset = -width * 0.5f + c * (width / (columns - 1));
                    Vector3 point = center + right * offset;
                    point.y = Ground(point) + lift;

                    int index = r * columns + c;
                    vertices[index] = transform.InverseTransformPoint(point);
                    uvs[index] = new Vector2(along, c / (columns - 1f));
                }
            }

            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < columns - 1; c++)
                {
                    int a = r * columns + c;
                    int b = a + columns;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "GooFlood" };
            if (vertices.Length > 65000)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject("GooFlood");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            flood = go.AddComponent<MeshRenderer>();
            flood.sharedMaterial = gooMaterial;
            flood.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildBlobs()
        {
            blobs = new Transform[blobCount];
            blobSides = new float[blobCount];
            blobSizes = new float[blobCount];
            blobPhases = new float[blobCount];

            var noClip = new MaterialPropertyBlock();
            noClip.SetFloat(ClipId, 0f);

            for (int i = 0; i < blobCount; i++)
            {
                GameObject blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                blob.name = $"GooBlob_{i}";
                Destroy(blob.GetComponent<Collider>());
                blob.transform.SetParent(transform, false);

                var blobRenderer = blob.GetComponent<MeshRenderer>();
                blobRenderer.sharedMaterial = gooMaterial;
                blobRenderer.shadowCastingMode = ShadowCastingMode.Off;
                blobRenderer.SetPropertyBlock(noClip);

                float lane = blobCount > 1 ? i / (blobCount - 1f) : 0.5f;
                blobs[i] = blob.transform;
                blobSides[i] = (lane - 0.5f) * width * 0.8f + Random.Range(-3f, 3f);
                blobSizes[i] = Random.Range(blobSize.x, blobSize.y);
                blobPhases[i] = Random.Range(0f, Mathf.PI * 2f);
            }
        }

        private void MoveBlobs(float front)
        {
            float time = Time.time;
            for (int i = 0; i < blobs.Length; i++)
            {
                float size = blobSizes[i];
                float along = front - size * 0.3f;
                Vector3 point = PointExtended(along) + RightAt(along) * blobSides[i];
                float bob = Mathf.Sin(time * 1.7f + blobPhases[i]) * blobBob;
                point.y = Ground(point) + lift + size * 0.15f + bob;

                float breathe = 1f + Mathf.Sin(time * 2.3f + blobPhases[i]) * 0.06f;
                blobs[i].position = point;
                blobs[i].localScale = new Vector3(size * breathe, size * 0.6f / breathe, size * breathe);
            }
        }

        private Vector3 PointExtended(float along)
        {
            if (along >= 0f)
                return path.PointAt(along);

            Vector3 start = path.PointAt(0f);
            Vector3 direction = path.PointAt(1f) - start;
            direction.y = 0f;
            return start + direction.normalized * along;
        }

        private Vector3 RightAt(float along)
        {
            Vector3 forward = path.PointAt(Mathf.Max(0f, along) + 1f) - path.PointAt(Mathf.Max(0f, along - 1f));
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            return Vector3.Cross(Vector3.up, forward.normalized);
        }

        private float Ground(Vector3 point)
        {
            return terrain != null ? terrain.SampleHeight(point) + terrain.transform.position.y : point.y;
        }
    }
}
