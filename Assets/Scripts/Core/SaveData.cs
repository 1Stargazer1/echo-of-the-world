using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// Type-safe key/value store used as the data carrier for <see cref="ISaveable"/>.
    /// Each registered <see cref="ISaveable"/> builds one of these in <c>CaptureState()</c>
    /// and reads from it in <c>RestoreState()</c>.
    /// <para>
    /// Values survive JSON round-trips through Newtonsoft.Json serialization in
    /// <see cref="SaveSystem"/>. Primitive types (int, float, bool, string) are
    /// restored exactly. Complex types use <c>JToken.ToObject&lt;T&gt;()</c> on
    /// the way back.
    /// </para>
    /// </summary>
    [Serializable]
    [JsonObject(MemberSerialization.OptIn)]
    public class SaveData
    {
        [JsonProperty("d")]
        private Dictionary<string, object> _values = new Dictionary<string, object>();

        /// <summary>Store <paramref name="value"/> under <paramref name="key"/>.</summary>
        public void Set(string key, object value)
        {
            _values[key] = value;
        }

        /// <summary>
        /// Retrieve a value and cast it to <typeparamref name="T"/>.
        /// Returns <paramref name="defaultValue"/> if the key is absent or conversion fails.
        /// Handles Newtonsoft.Json's <c>JToken</c> automatically after deserialization.
        /// </summary>
        public T Get<T>(string key, T defaultValue = default)
        {
            if (!_values.TryGetValue(key, out object raw))
                return defaultValue;

            if (raw is T direct)
                return direct;

            if (raw is JToken token)
            {
                try { return token.ToObject<T>(); }
                catch { return defaultValue; }
            }

            try
            {
                return (T)Convert.ChangeType(raw, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }

        /// <summary>Returns <c>true</c> if an entry exists for <paramref name="key"/>.</summary>
        public bool Has(string key) => _values.ContainsKey(key);

        /// <summary>
        /// Raw access to the underlying dictionary.
        /// For serialization/debugging only; prefer <see cref="Get{T}"/> for reads.
        /// </summary>
        public IReadOnlyDictionary<string, object> RawValues => _values;
    }
}
