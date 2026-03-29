using System.Collections;
using UnityEngine;

namespace Utilities
{
    /// <summary>
    /// General-purpose extension methods used across the project.
    /// Import the Utilities namespace to access these helpers.
    /// </summary>
    public static class Extensions
    {
        // ── Vector2 ─────────────────────────────────────────────────────────────

        /// <summary>Return a copy of <paramref name="v"/> with the X component replaced by <paramref name="x"/>.</summary>
        public static Vector2 WithX(this Vector2 v, float x) => new Vector2(x, v.y);

        /// <summary>Return a copy of <paramref name="v"/> with the Y component replaced by <paramref name="y"/>.</summary>
        public static Vector2 WithY(this Vector2 v, float y) => new Vector2(v.x, y);

        // ── Vector3 ─────────────────────────────────────────────────────────────

        /// <summary>Return a copy of <paramref name="v"/> with the X component replaced.</summary>
        public static Vector3 WithX(this Vector3 v, float x) => new Vector3(x, v.y, v.z);

        /// <summary>Return a copy of <paramref name="v"/> with the Y component replaced.</summary>
        public static Vector3 WithY(this Vector3 v, float y) => new Vector3(v.x, y, v.z);

        /// <summary>Return a copy of <paramref name="v"/> with the Z component replaced.</summary>
        public static Vector3 WithZ(this Vector3 v, float z) => new Vector3(v.x, v.y, z);

        /// <summary>Convert a <see cref="Vector2"/> to <see cref="Vector3"/> with an optional Z value.</summary>
        public static Vector3 ToVector3(this Vector2 v, float z = 0f) => new Vector3(v.x, v.y, z);

        // ── float ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Re-map a value from one range to another.
        /// Equivalent to Arduino's <c>map()</c> but for floats. Does not clamp output.
        /// </summary>
        /// <example>
        /// float volume = health.Remap(0f, 100f, 0f, 1f);
        /// </example>
        public static float Remap(this float value, float inMin, float inMax, float outMin, float outMax)
        {
            float inRange = inMax - inMin;
            if (Mathf.Approximately(inRange, 0f)) return outMin;
            return outMin + (value - inMin) / inRange * (outMax - outMin);
        }

        /// <summary>Clamp and remap — same as <see cref="Remap"/> but output is clamped to [outMin, outMax].</summary>
        public static float RemapClamped(this float value, float inMin, float inMax, float outMin, float outMax)
        {
            return Mathf.Clamp(value.Remap(inMin, inMax, outMin, outMax), outMin, outMax);
        }

        // ── bool ─────────────────────────────────────────────────────────────────

        /// <summary>Returns <c>1</c> if <c>true</c>, <c>-1</c> if <c>false</c>.</summary>
        public static int ToSign(this bool value) => value ? 1 : -1;

        /// <summary>Returns <c>1f</c> if <c>true</c>, <c>-1f</c> if <c>false</c>.</summary>
        public static float ToSignF(this bool value) => value ? 1f : -1f;

        // ── MonoBehaviour ────────────────────────────────────────────────────────

        /// <summary>
        /// Coroutine helper that waits for the given number of real-time seconds, unaffected by
        /// <c>Time.timeScale</c>. Useful for paused-game animations or menu transitions.
        /// </summary>
        /// <example>
        /// yield return this.WaitForSecondsRealtime(0.5f);
        /// </example>
        public static IEnumerator WaitForSecondsRealtime(this MonoBehaviour _, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        /// <summary>
        /// Coroutine helper that waits for the given number of scaled seconds.
        /// </summary>
        public static IEnumerator WaitForSeconds(this MonoBehaviour _, float seconds)
        {
            yield return new WaitForSeconds(seconds);
        }

        // ── LayerMask ────────────────────────────────────────────────────────────

        /// <summary>
        /// Convert a layer name string to a <see cref="LayerMask"/> bitmask.
        /// Logs a warning and returns 0 if the layer is not defined in the project settings.
        /// </summary>
        public static LayerMask ToLayerMask(this string layerName)
        {
            int layer = LayerMask.NameToLayer(layerName);
            if (layer < 0)
            {
                Debug.LogWarning($"[Extensions] Layer '{layerName}' not found in project settings. Returning empty mask.");
                return 0;
            }
            return 1 << layer;
        }

        // ── GameObject ───────────────────────────────────────────────────────────

        /// <summary>Returns <c>true</c> if this GameObject's layer is included in <paramref name="mask"/>.</summary>
        public static bool IsInLayerMask(this GameObject go, LayerMask mask)
            => ((1 << go.layer) & mask.value) != 0;

        // ── Color ────────────────────────────────────────────────────────────────

        /// <summary>Return a copy of <paramref name="color"/> with the alpha channel set to <paramref name="alpha"/>.</summary>
        public static Color WithAlpha(this Color color, float alpha)
            => new Color(color.r, color.g, color.b, alpha);

        // ── Transform ────────────────────────────────────────────────────────────

        /// <summary>
        /// Destroy all immediate children of <paramref name="parent"/> at end of frame.
        /// Safe to call during iteration.
        /// </summary>
        public static void DestroyChildren(this Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);
        }

        /// <summary>
        /// Destroy all immediate children of <paramref name="parent"/> immediately (editor-safe).
        /// Use in edit-mode or when results are needed in the same frame.
        /// </summary>
        public static void DestroyChildrenImmediate(this Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }
}
