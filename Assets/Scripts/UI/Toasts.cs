using System;
using UnityEngine;

namespace GamblersParadise.UI
{
    /// <summary>Short on-screen messages ("Room cleared!"). Call from client code; the HUD displays them.</summary>
    public static class Toasts
    {
        /// <summary>(message, seconds)</summary>
        public static event Action<string, float> Shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Shown = null;

        public static void Show(string message, float seconds = 2.5f)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (Shown == null) Debug.Log($"[Toast] {message}");
            else Shown.Invoke(message, seconds);
        }
    }
}
