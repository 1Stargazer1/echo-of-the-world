using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Map;
using Core;

namespace UI
{
    /// <summary>
    /// World map display. Builds room tiles for each visited room and positions
    /// a player marker at the current location.
    /// </summary>
    public class MapScreen : MonoBehaviour
    {
        [SerializeField] private RectTransform mapContent;
        [SerializeField] private ScrollRect    scrollRect;
        [SerializeField] private MapData[]     allZones;
        [SerializeField] private Image         roomPrefab;
        [SerializeField] private GameObject    playerMarker;
        [SerializeField] private TextMeshProUGUI zoneNameLabel;

        [SerializeField] private float mapScale = 50f;   // pixels per Unity unit
        [SerializeField] private float minZoom  = 0.5f;
        [SerializeField] private float maxZoom  = 2.5f;

        private float _zoom = 1f;

        private void OnEnable()
        {
            BuildMap();
            UpdatePlayerMarker();
        }

        public void BuildMap()
        {
            if (mapContent == null) return;

            // Clear old tiles
            foreach (Transform child in mapContent)
                Destroy(child.gameObject);

            var reveal = ServiceLocator.Get<MapReveal>();

            foreach (var zone in allZones)
            {
                if (zone == null) continue;
                foreach (var room in zone.rooms)
                {
                    if (reveal != null && !reveal.IsVisited(room.roomID)) continue;

                    var tile = Instantiate(roomPrefab, mapContent);
                    tile.color = zone.zoneColor;

                    var rt = tile.rectTransform;
                    rt.anchoredPosition = new Vector2(room.mapBounds.x, room.mapBounds.y) * mapScale;
                    rt.sizeDelta        = new Vector2(room.mapBounds.width, room.mapBounds.height) * mapScale;
                }
            }
        }

        public void UpdatePlayerMarker()
        {
            if (playerMarker == null) return;
            // Position marker at current room centre (use WorldStateManager to find current room)
            playerMarker.SetActive(true);
        }

        public void ZoomIn()  => SetZoom(_zoom + 0.25f);
        public void ZoomOut() => SetZoom(_zoom - 0.25f);

        private void SetZoom(float z)
        {
            _zoom = Mathf.Clamp(z, minZoom, maxZoom);
            if (mapContent != null)
                mapContent.localScale = Vector3.one * _zoom;
        }
    }
}
