using System;
using UnityEngine;

namespace LDK
{
    public static class LDKPersistence
    {
        internal const string Primary = "ldk_unity_v3_save";
        internal const string Backup = "ldk_unity_v3_backup";

        // Storage seam (v4.2.1). The game always uses PlayerPrefs; EditMode tests swap in an
        // in-memory store so they never read or overwrite the player's real Editor save.
        internal interface IStore
        {
            string Get(string key);
            void Set(string key, string value);
            void Flush();
        }
        private sealed class PlayerPrefsStore : IStore
        {
            public string Get(string key) { return PlayerPrefs.GetString(key, ""); }
            public void Set(string key, string value) { PlayerPrefs.SetString(key, value); }
            public void Flush() { PlayerPrefs.Save(); }
        }
        internal static IStore Store = new PlayerPrefsStore();

        public static LDKSave Load()
        {
            LDKSave result;
            if (TryRead(Store.Get(Primary), out result)) return result;
            if (TryRead(Store.Get(Backup), out result)) return result;
            return new LDKSave();
        }
        internal static bool TryRead(string raw, out LDKSave result)
        {
            result = null;
            if (string.IsNullOrEmpty(raw)) return false;
            try
            {
                LDKSave parsed = JsonUtility.FromJson<LDKSave>(raw);
                if (parsed == null || parsed.schema != 3) return false;
                LDKRules.Sanitize(parsed);
                result = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("LDK: unreadable saved progress; trying backup: " + ex.Message);
                return false;
            }
        }
        public static void Save(LDKSave data)
        {
            LDKRules.Sanitize(data);
            try
            {
                string previous = Store.Get(Primary);
                if (!string.IsNullOrEmpty(previous)) Store.Set(Backup, previous);
                Store.Set(Primary, JsonUtility.ToJson(data));
                Store.Flush();
            }
            catch (Exception ex) { Debug.LogError("LDK save failed: " + ex.Message); }
        }
    }
}
