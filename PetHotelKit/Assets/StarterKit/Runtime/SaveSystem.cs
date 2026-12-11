using System;
using UnityEngine;

namespace GameKit
{
    /// <summary>
    /// Saada save system: koi bhi [Serializable] class JSON bana kar PlayerPrefs mein.
    /// Istemaal:
    ///   [Serializable] class MySave { public int ver = 1; public float cash = 500; }
    ///   var save = SaveSystem.Load&lt;MySave&gt;("MyGame_Save");   // na mile to new MySave()
    ///   SaveSystem.Save("MyGame_Save", save);
    /// Naye fields add karo to "ver" badha kar Load ke baad purane save ko migrate karo.
    /// </summary>
    public static class SaveSystem
    {
        public static T Load<T>(string key) where T : class, new()
        {
            if (!PlayerPrefs.HasKey(key)) return new T();
            try { return JsonUtility.FromJson<T>(PlayerPrefs.GetString(key)) ?? new T(); }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] Save kharab tha, naya bana: " + e.Message); return new T(); }
        }

        public static void Save<T>(string key, T data)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static void Delete(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        public static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        /// <summary>Offline kamai: kitne second bahar rahe (cap ke saath).</summary>
        public static float SecondsAway(long lastTime, float capSeconds = 7200f)
            => lastTime <= 0 ? 0f : Mathf.Clamp(Now - lastTime, 0, capSeconds);

        /// <summary>Daily bonus: aaj pehli baar? streak (1..maxDays) wapas deta hai, warna 0.</summary>
        public static int DailyStreak(ref string lastDay, ref int streak, int maxDays = 7)
        {
            string today = DateTime.Now.ToString("yyyyMMdd");
            if (lastDay == today) return 0;
            string yesterday = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
            streak = lastDay == yesterday ? Mathf.Min(streak + 1, maxDays) : 1;
            lastDay = today;
            return streak;
        }
    }
}
