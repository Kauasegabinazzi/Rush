using UnityEngine;
using System.Collections.Generic;

namespace Rush.Race
{
    public class TrackBuilder : MonoBehaviour
    {
        [SerializeField] private List<TrackSegment> segments = new List<TrackSegment>();
        [SerializeField, Min(1f)] private float chunkLength = 6f;
        [SerializeField, Min(0.1f)] private float thickness = 1f;
        [SerializeField, Min(0f)] private float overlap = 0.3f;
        [SerializeField] private Material material;
        [SerializeField] private bool buildPieces = true;

        [ContextMenu("Build Track")]
        private void BuildTrack()
        {
            ClearTrack();

            var pieces = new List<TrackPiece>();
            var points = new List<Vector3>();
            TrackLayout.Build(segments, chunkLength, thickness, overlap, pieces, points);

            if (buildPieces)
            {
                Transform piecesRoot = GetOrCreateChild("Pieces");
                for (int i = 0; i < pieces.Count; i++)
                {
                    GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    box.name = $"Piece_{i:000}";
                    box.transform.SetParent(piecesRoot, false);
                    box.transform.localPosition = pieces[i].Center;
                    box.transform.localRotation = pieces[i].Rotation;
                    box.transform.localScale = pieces[i].Size;

                    if (material != null)
                    {
                        box.GetComponent<MeshRenderer>().sharedMaterial = material;
                    }

                    box.AddComponent<CollapsePiece>();
                }
            }

            Transform wayPointsRoot = GetOrCreateChild("Waypoints");
            for (int i = 0; i < points.Count; i++)
            {
                var waypoint = new GameObject($"WP_{i:00}");
                waypoint.transform.SetParent(wayPointsRoot, false);
                waypoint.transform.localPosition = points[i];
            }

            MarkSceneDirty();
        }

        [ContextMenu("Clear Track")]
        private void ClearTrack()
        {
            ClearChildren(transform.Find("Pieces"));
            ClearChildren(transform.Find("Waypoints"));

            MarkSceneDirty();
        }

        private static void ClearChildren(Transform parent)
        {
            if (parent == null)
                return;

            for (int i = parent.childCount - 1; i >= 0; i--)
                DestroyImmediate(parent.GetChild(i).gameObject);
        }

        private Transform GetOrCreateChild(string childName)
        {
            Transform existing = transform.Find(childName);
            if (existing != null)
                return existing;

            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            return child.transform;
        }

        private void MarkSceneDirty()
        {
#if UNITY_EDITOR

            if (!Application.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

#endif
        }
    }
}
