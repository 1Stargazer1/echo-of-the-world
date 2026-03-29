using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// Static service locator for decoupled service access across the project.
    /// Register services once during bootstrapping; retrieve them anywhere without direct Inspector references.
    /// Thread-safe for registration and retrieval.
    /// </summary>
    /// <example>
    /// // Registration (typically in the service's own Awake):
    /// ServiceLocator.Register(this);
    ///
    /// // Retrieval:
    /// var audio = ServiceLocator.Get&lt;AudioManager&gt;();
    ///
    /// // Safe retrieval:
    /// if (ServiceLocator.TryGet&lt;AudioManager&gt;(out var audio))
    ///     audio.PlaySFX("Slash");
    /// </example>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();
        private static readonly object _lock = new object();

        /// <summary>
        /// Register a service instance under its exact type <typeparamref name="T"/>.
        /// Overwrites any existing registration for that type without warning.
        /// </summary>
        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));

            lock (_lock)
            {
                _services[typeof(T)] = service;
            }
        }

        /// <summary>
        /// Retrieve a registered service of type <typeparamref name="T"/>.
        /// If not registered and <paramref name="fallbackToFind"/> is <c>true</c>, attempts
        /// <c>Object.FindObjectOfType&lt;T&gt;()</c> as a fallback and caches the result.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// Thrown if the service is not registered and cannot be found via fallback.
        /// </exception>
        public static T Get<T>(bool fallbackToFind = true) where T : class
        {
            lock (_lock)
            {
                if (_services.TryGetValue(typeof(T), out object service))
                    return (T)service;
            }

            if (fallbackToFind && typeof(UnityEngine.Object).IsAssignableFrom(typeof(T)))
            {
                T found = UnityEngine.Object.FindObjectOfType(typeof(T)) as T;
                if (found != null)
                {
                    Register(found);
                    return found;
                }
            }

            throw new InvalidOperationException(
                $"[ServiceLocator] Service of type '{typeof(T).Name}' is not registered. " +
                "Ensure it is initialized and registered before first access.");
        }

        /// <summary>
        /// Try to retrieve a service without throwing on failure.
        /// </summary>
        /// <param name="service">The resolved service, or <c>null</c> on failure.</param>
        /// <param name="fallbackToFind">Whether to fall back to <c>FindObjectOfType</c>.</param>
        /// <returns><c>true</c> if the service was resolved successfully.</returns>
        public static bool TryGet<T>(out T service, bool fallbackToFind = true) where T : class
        {
            try
            {
                service = Get<T>(fallbackToFind);
                return service != null;
            }
            catch
            {
                service = null;
                return false;
            }
        }

        /// <summary>Returns <c>true</c> if a service of type <typeparamref name="T"/> has been registered.</summary>
        public static bool IsRegistered<T>() where T : class
        {
            lock (_lock)
            {
                return _services.ContainsKey(typeof(T));
            }
        }

        /// <summary>Remove the registration for type <typeparamref name="T"/>.</summary>
        public static void Unregister<T>() where T : class
        {
            lock (_lock)
            {
                _services.Remove(typeof(T));
            }
        }

        /// <summary>
        /// Clear all registered services.
        /// Use during test teardown or full scene resets to prevent stale references.
        /// </summary>
        public static void Clear()
        {
            lock (_lock)
            {
                _services.Clear();
            }
        }
    }
}
