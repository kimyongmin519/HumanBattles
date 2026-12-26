using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CoreSystem.Editor.SpriteAlignment
{
    [FilePath("ProjectSettings/SpriteAlignmentSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class SpriteAlignmentSettingsSO : ScriptableSingleton<SpriteAlignmentSettingsSO>
    {
        [Serializable]
        public class Entry
        {
            public string guid;
            public bool included = true;
            public Vector2 waist;
            public bool hasWaist;
            public float uniformScale = 1f;
            public Vector2 offset;
        }

        [Serializable]
        public class ImportBackup
        {
            public string guid;
            public string spriteId;
            public float pixelsPerUnit;
            public Vector2 pivot;
            public UnityEngine.SpriteAlignment alignment;
        }

        public string folder = "Assets/01.Graphics/Characters/Boxer";
        public string referenceGuid;
        public float referencePixelsPerUnit = 1024f;
        public List<Entry> entries = new();
        public List<ImportBackup> backups = new();

        public Entry GetEntry(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return new Entry();
            Entry entry = entries.Find(item => item.guid == guid);
            if (entry != null) return entry;
            entry = new Entry { guid = guid };
            entries.Add(entry);
            return entry;
        }

        public void SaveSettings() => Save(true);
    }
}
