using System;
using UnityEngine;

namespace LDK
{
    public static class LDKPersistence
    {
        private const string Primary = "ldk_unity_v3_save";
        private const string Backup = "ldk_unity_v3_backup";
        public static LDKSave Load()
        {
            LDKSave result;
            if (TryRead(PlayerPrefs.GetString(Primary, ""), out result)) return result;
            if (TryRead(PlayerPrefs.GetString(Backup, ""), out result)) return result;
            return new LDKSave();
        }
        private static bool TryRead(string raw, out LDKSave result)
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
                string previous = PlayerPrefs.GetString(Primary, "");
                if (!string.IsNullOrEmpty(previous)) PlayerPrefs.SetString(Backup, previous);
                PlayerPrefs.SetString(Primary, JsonUtility.ToJson(data));
                PlayerPrefs.Save();
            }
            catch (Exception ex) { Debug.LogError("LDK save failed: " + ex.Message); }
        }
    }
}
