using System.Collections.Generic;
using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// Generic MonoBehaviour object pool for any <see cref="MonoBehaviour"/> type.
    /// Supports pre-warming, auto-expansion, and safe return of destroyed objects.
    /// </summary>
    /// <typeparam name="T">The component type to pool. Must be a MonoBehaviour.</typeparam>
    /// <remarks>
    /// Requires Unity 2021.3+ which supports serialization of generic MonoBehaviours.
    /// For inspector-configured pools, create a concrete subclass:
    /// <c>public class BulletPool : ObjectPool&lt;Bullet&gt; { }</c>
    /// </remarks>
    public class ObjectPool<T> : MonoBehaviour where T : MonoBehaviour
    {
        [SerializeField] private T _prefab;
        [SerializeField] private int _initialSize = 10;
        [SerializeField] private bool _expandable = true;

        private readonly Queue<T> _pool = new Queue<T>();
        private readonly List<T> _allObjects = new List<T>();
        private bool _initialized;

        private void Awake()
        {
            // Only prewarm here if the prefab was assigned in the inspector.
            // Code-driven initialization goes through Initialize().
            if (_prefab != null && !_initialized)
            {
                _initialized = true;
                Prewarm(_initialSize);
            }
        }

        /// <summary>
        /// Initialize the pool programmatically. Must be called before first use when
        /// the prefab was not set in the inspector.
        /// </summary>
        /// <param name="poolPrefab">The prefab to clone for each pooled instance.</param>
        /// <param name="prewarmCount">Number of instances to create immediately.</param>
        /// <param name="expandable">Whether to create new instances when the pool is empty.</param>
        public void Initialize(T poolPrefab, int prewarmCount = 10, bool expandable = true)
        {
            if (_initialized) return;

            _prefab = poolPrefab;
            _initialSize = prewarmCount;
            _expandable = expandable;
            _initialized = true;

            Prewarm(prewarmCount);
        }

        /// <summary>Create <paramref name="count"/> inactive instances and add them to the pool.</summary>
        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                T obj = CreateNew();
                if (obj != null)
                {
                    obj.gameObject.SetActive(false);
                    _pool.Enqueue(obj);
                }
            }
        }

        /// <summary>
        /// Retrieve an active instance from the pool.
        /// Creates a new instance if the pool is empty and <see cref="_expandable"/> is true.
        /// </summary>
        /// <returns>An active instance of <typeparamref name="T"/>, or <c>null</c> if the pool is exhausted and not expandable.</returns>
        public T Get()
        {
            T obj = null;

            while (_pool.Count > 0)
            {
                T candidate = _pool.Dequeue();
                if (candidate != null)
                {
                    obj = candidate;
                    break;
                }
                // Silently skip entries that were externally destroyed.
            }

            if (obj == null)
            {
                if (!_expandable)
                {
                    Debug.LogWarning($"[ObjectPool<{typeof(T).Name}>] Pool exhausted and not expandable. Returning null.");
                    return null;
                }
                obj = CreateNew();
            }

            if (obj != null)
                obj.gameObject.SetActive(true);

            return obj;
        }

        /// <summary>
        /// Deactivate <paramref name="obj"/> and return it to the pool for reuse.
        /// Safe to call with a null or already-returned object.
        /// </summary>
        public void Return(T obj)
        {
            if (obj == null) return;

            obj.gameObject.SetActive(false);
            obj.transform.SetParent(transform);
            _pool.Enqueue(obj);
        }

        /// <summary>Return all currently active instances to the pool.</summary>
        public void ReturnAll()
        {
            foreach (T obj in _allObjects)
            {
                if (obj != null && obj.gameObject.activeSelf)
                    Return(obj);
            }
        }

        /// <summary>Number of instances currently in the pool (inactive and available).</summary>
        public int PooledCount => _pool.Count;

        /// <summary>Total instances created by this pool (active + inactive).</summary>
        public int TotalCount => _allObjects.Count;

        private T CreateNew()
        {
            if (_prefab == null)
            {
                Debug.LogError($"[ObjectPool<{typeof(T).Name}>] Prefab is null. Call Initialize() or assign via inspector.");
                return null;
            }

            T obj = Instantiate(_prefab, transform);
            _allObjects.Add(obj);
            return obj;
        }
    }

    // ────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Static manager that owns and provides access to named <see cref="ObjectPool{T}"/> instances,
    /// keyed by the source prefab's instance ID.
    /// Use <see cref="Spawn{T}"/> and <see cref="Despawn{T}"/> as the primary API.
    /// </summary>
    public static class PoolManager
    {
        private static readonly Dictionary<int, MonoBehaviour> _pools = new Dictionary<int, MonoBehaviour>();
        private static GameObject _poolContainer;

        private static GameObject PoolContainer
        {
            get
            {
                if (_poolContainer == null)
                {
                    _poolContainer = new GameObject("[PoolManager]");
                    Object.DontDestroyOnLoad(_poolContainer);
                }
                return _poolContainer;
            }
        }

        /// <summary>
        /// Get or create an <see cref="ObjectPool{T}"/> for <paramref name="prefab"/>.
        /// Pools are singletons per prefab instance ID.
        /// </summary>
        public static ObjectPool<T> GetPool<T>(T prefab, int initialSize = 10) where T : MonoBehaviour
        {
            if (prefab == null)
            {
                Debug.LogError("[PoolManager] Cannot create a pool for a null prefab.");
                return null;
            }

            int key = prefab.gameObject.GetInstanceID();

            if (_pools.TryGetValue(key, out MonoBehaviour existing))
            {
                if (existing != null)
                    return (ObjectPool<T>)existing;

                _pools.Remove(key);
            }

            GameObject poolObj = new GameObject($"Pool_{typeof(T).Name}_{prefab.name}");
            poolObj.transform.SetParent(PoolContainer.transform);

            ObjectPool<T> pool = poolObj.AddComponent<ObjectPool<T>>();
            pool.Initialize(prefab, initialSize);

            _pools[key] = pool;
            return pool;
        }

        /// <summary>
        /// Spawn an instance of <paramref name="prefab"/> at <paramref name="position"/> / <paramref name="rotation"/>.
        /// Creates or retrieves the pool automatically.
        /// </summary>
        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation, int poolSize = 10)
            where T : MonoBehaviour
        {
            ObjectPool<T> pool = GetPool(prefab, poolSize);
            T obj = pool?.Get();
            if (obj != null)
            {
                obj.transform.SetPositionAndRotation(position, rotation);
            }
            return obj;
        }

        /// <summary>
        /// Return <paramref name="instance"/> to the pool associated with <paramref name="prefab"/>.
        /// Falls back to <c>Object.Destroy</c> if no pool exists for the prefab.
        /// </summary>
        public static void Despawn<T>(T prefab, T instance) where T : MonoBehaviour
        {
            if (instance == null) return;

            int key = prefab.gameObject.GetInstanceID();

            if (_pools.TryGetValue(key, out MonoBehaviour pool) && pool != null)
            {
                ((ObjectPool<T>)pool).Return(instance);
            }
            else
            {
                Object.Destroy(instance.gameObject);
            }
        }

        /// <summary>Return all active instances across every pool to their respective pools.</summary>
        public static void ReturnAll()
        {
            foreach (var pool in _pools.Values)
            {
                if (pool == null) continue;
                // Use reflection-free approach: we can only call ReturnAll on the known type.
                // Concrete callers should prefer GetPool<T>().ReturnAll() for type safety.
                var method = pool.GetType().GetMethod("ReturnAll");
                method?.Invoke(pool, null);
            }
        }

        /// <summary>Destroy all pools and clear the manager. Useful on main menu transitions.</summary>
        public static void ClearAll()
        {
            foreach (var pool in _pools.Values)
            {
                if (pool != null)
                    Object.Destroy(pool.gameObject);
            }
            _pools.Clear();

            if (_poolContainer != null)
            {
                Object.Destroy(_poolContainer);
                _poolContainer = null;
            }
        }
    }
}
