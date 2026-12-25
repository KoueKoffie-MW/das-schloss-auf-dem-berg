using System;
using System.Collections.Generic;
using UnityEngine;

namespace Schloss
{
    /// <summary>
    /// PlayerPrefs JSON persistence for progress, hero/outfit selection, language, and settings.
    /// Keeps exact field names for backwards-compatibility with existing saves.
    /// </summary>
    internal static class DioramaSaveState
    {
        public const string SaveKey = "das_schloss_unity_v1";

        [Serializable]
        internal class SavePayload
        {
            public int currentDiorama;
            public List<int> unlockedOutfits = new List<int>();
            public int equippedOutfit;
            public int selectedHero;
            public List<string> openedChests = new List<string>();
            public List<string> collectedRoses = new List<string>();
            public List<string> pluckedPatches = new List<string>();
            public List<int> completedDioramas = new List<int>();
            public int timeOfDay;
            public int lang;
            public bool muted;
            public bool freeRoam;
        }

        public static void Save(SavePayload payload)
        {
            if (payload == null) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(payload));
            PlayerPrefs.Save();
        }

        public static SavePayload Load()
        {
            string raw = PlayerPrefs.GetString(SaveKey, "");
            if (string.IsNullOrEmpty(raw)) return null;
            try
            {
                return JsonUtility.FromJson<SavePayload>(raw);
            }
            catch
            {
                return null;
            }
        }
    }
}
