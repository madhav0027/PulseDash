using System.Collections.Generic;
using UnityEngine;

namespace PulseDash
{
    public class TrackSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BeatConductor beatConductor;
        [SerializeField] private GameObject hazardWallPrefab;
        [SerializeField] private GameObject beatGatePrefab;

        [Header("Track Layout")]
        [SerializeField] private float laneWidth = 3f;
        [SerializeField] private float spawnZ = 60f;
        [SerializeField] private float hitZ = 0f;
        [SerializeField] private float despawnZ = -8f;
        [SerializeField] private float beatsAheadToSpawn = 4f;

        [Header("Pooling")]
        [SerializeField] private int initialPoolSizePerType = 12;

        private struct ActiveItem
        {
            public GameObject gameObject;
            public SpawnType type;
            public float targetBeat;
            public int lane;
            public bool resolved;
        }

        private readonly Queue<GameObject> _hazardPool = new();
        private readonly Queue<GameObject> _gatePool = new();
        private readonly List<ActiveItem> _activeItems = new();

        private int _nextEventIndex;

        private void Awake()
        {
            PrewarmPool(hazardWallPrefab, _hazardPool, initialPoolSizePerType);
            PrewarmPool(beatGatePrefab, _gatePool, initialPoolSizePerType);
        }

        private void PrewarmPool(GameObject prefab, Queue<GameObject> pool, int count)
        {
            if (prefab == null) return;
            for (int i = 0; i < count; i++)
            {
                GameObject obj = Instantiate(prefab, transform);
                obj.SetActive(false);
                pool.Enqueue(obj);
            }
        }

        public void ResetSpawner()
        {
            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ReturnToPool(_activeItems[i].gameObject, _activeItems[i].type);
            }
            _activeItems.Clear();
            _nextEventIndex = 0;
        }

        private void Update()
        {
            if (beatConductor == null || !beatConductor.IsPlaying) return;

            BeatMapSO map = beatConductor.CurrentBeatMap;
            if (map == null) return;

            float currentBeat = beatConductor.SongPositionInBeats;

            // Spawn upcoming events
            while (_nextEventIndex < map.events.Count &&
                   map.events[_nextEventIndex].beat <= currentBeat + beatsAheadToSpawn)
            {
                SpawnEvent(map.events[_nextEventIndex]);
                _nextEventIndex++;
            }

            // Move & despawn active items using beat progress
            float unitsPerBeat = (spawnZ - hitZ) / Mathf.Max(0.1f, beatsAheadToSpawn);

            for (int i = _activeItems.Count - 1; i >= 0; i--)
            {
                ActiveItem item = _activeItems[i];
                float beatsRemaining = item.targetBeat - currentBeat;
                float z = hitZ + beatsRemaining * unitsPerBeat;

                Vector3 pos = item.gameObject.transform.position;
                pos.z = z;
                item.gameObject.transform.position = pos;

                if (z <= despawnZ)
                {
                    ReturnToPool(item.gameObject, item.type);
                    _activeItems.RemoveAt(i);
                }
            }
        }

        private void SpawnEvent(BeatEvent beatEvent)
        {
            Queue<GameObject> pool = beatEvent.type == SpawnType.HazardWall ? _hazardPool : _gatePool;
            GameObject prefab = beatEvent.type == SpawnType.HazardWall ? hazardWallPrefab : beatGatePrefab;
            if (prefab == null) return;

            GameObject obj = pool.Count > 0 ? pool.Dequeue() : Instantiate(prefab, transform);
            obj.transform.position = new Vector3(beatEvent.lane * laneWidth, 0.5f, spawnZ);
            obj.SetActive(true);

            _activeItems.Add(new ActiveItem
            {
                gameObject = obj,
                type = beatEvent.type,
                targetBeat = beatEvent.beat,
                lane = beatEvent.lane,
                resolved = false
            });
        }

        public bool CheckCollisionAtBeat(int playerLane, float currentBeat, float beatWindow, out SpawnType hitType)
        {
            hitType = SpawnType.HazardWall;

            for (int i = 0; i < _activeItems.Count; i++)
            {
                ActiveItem item = _activeItems[i];
                if (item.resolved || item.lane != playerLane) continue;

                if (Mathf.Abs(item.targetBeat - currentBeat) <= beatWindow)
                {
                    item.resolved = true;
                    _activeItems[i] = item;
                    hitType = item.type;

                    // Hide gate immediately when collected for crisp feedback
                    if (item.type == SpawnType.BeatGate)
                    {
                        item.gameObject.SetActive(false);
                    }
                    return true;
                }
            }
            return false;
        }

        private void ReturnToPool(GameObject obj, SpawnType type)
        {
            obj.SetActive(false);
            if (type == SpawnType.HazardWall) _hazardPool.Enqueue(obj);
            else _gatePool.Enqueue(obj);
        }
    }
}
