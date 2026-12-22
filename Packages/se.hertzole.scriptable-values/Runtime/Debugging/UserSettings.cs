#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_6000_4_OR_NEWER
using EntityId = UnityEngine.EntityId;

#else
using EntityId = System.Int32;
#endif

namespace Hertzole.ScriptableValues.Debugging
{
    internal static partial class UserSettings
    {
        // Used to keep track of temporary objects, like objects used in testing.
        [NoAutoStaticsCleanup]
        private static readonly Dictionary<EntityId, bool> temporaryCollectStackTraces = new Dictionary<EntityId, bool>();

        [NoAutoStaticsCleanup]
        private static UserSettingsData? data;

        private static readonly string dataPath =
            Path.GetFullPath(Application.dataPath + "/../UserSettings/Packages/se.hertzole.scriptable-values/UserSettings.json");

        private static UserSettingsData Data
        {
            get
            {
                if (data.HasValue)
                {
                    return data.Value;
                }

                MakeSurePathExists();

                if (!File.Exists(dataPath))
                {
                    return new UserSettingsData
                    {
                        collectStackTraces = false,
                        collectStackTracesData = new List<CollectStackTracesData>()
                    };
                }

                string json = File.ReadAllText(dataPath, Encoding.UTF8);
                data = JsonUtility.FromJson<UserSettingsData>(json);
                return data.Value;
            }
        }

        public static bool CollectStackTraces
        {
            get { return Data.collectStackTraces; }
            set
            {
                if (Data.collectStackTraces == value)
                {
                    return;
                }

                UserSettingsData localData = Data;
                localData.collectStackTraces = value;
                data = localData;

                SaveData();
            }
        }

#if UNITY_6000_5_OR_NEWER
        [OnCodeDeinitializing]
        private static void OnCodeDeinitializing()
        {
            temporaryCollectStackTraces.Clear();
            data = null;
        }
#endif

        public static bool GetCollectStackTraces(Object obj)
        {
            string guid = GetKey(obj);

            // If the object is not an asset, we use the temporary dictionary.
            if (string.IsNullOrEmpty(guid))
            {
                return temporaryCollectStackTraces.GetValueOrDefault(GetEntityId(obj), false);
            }

            if (Data.TryGetCollectStackTraces(guid, out bool value))
            {
                return value;
            }

            return false;
        }

        public static void SetCollectStackTraces(Object obj, bool value)
        {
            string guid = GetKey(obj);

            // If the object is not an asset, we use the temporary dictionary.
            if (string.IsNullOrEmpty(guid))
            {
                temporaryCollectStackTraces[GetEntityId(obj)] = value;
            }

            Data.SetCollectStackTraces(guid, value);
            SaveData();
        }

        private static string GetKey(Object obj)
        {
            return AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(obj));
        }

        private static void SaveData()
        {
            MakeSurePathExists();

            string json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(dataPath, json, Encoding.UTF8);
        }

        private static void MakeSurePathExists()
        {
            string directoryPath = Path.GetDirectoryName(dataPath);

            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath!);
            }
        }

        private static EntityId GetEntityId(Object obj)
        {
#if UNITY_6000_4_OR_NEWER
            return obj.GetEntityId();
#else
            return obj.GetInstanceID();
#endif
        }

        [Serializable]
        public struct UserSettingsData : IEquatable<UserSettingsData>
        {
            public bool collectStackTraces;
            public List<CollectStackTracesData> collectStackTracesData;

            public bool TryGetCollectStackTraces(string key, out bool value)
            {
                for (int i = 0; i < collectStackTracesData.Count; i++)
                {
                    if (collectStackTracesData[i].key == key)
                    {
                        value = collectStackTracesData[i].value;
                        return true;
                    }
                }

                value = false;
                return false;
            }

            public void SetCollectStackTraces(string key, bool value)
            {
                for (int i = 0; i < collectStackTracesData.Count; i++)
                {
                    if (collectStackTracesData[i].key == key)
                    {
                        collectStackTracesData[i] = new CollectStackTracesData { key = key, value = value };
                        return;
                    }
                }

                collectStackTracesData.Add(new CollectStackTracesData { key = key, value = value });
            }

            /// <inheritdoc />
            public bool Equals(UserSettingsData other)
            {
                if (collectStackTraces != other.collectStackTraces || collectStackTracesData.Count != other.collectStackTracesData.Count)
                {
                    return false;
                }

                for (int i = 0; i < collectStackTracesData.Count; i++)
                {
                    if (!collectStackTracesData[i].Equals(other.collectStackTracesData[i]))
                    {
                        return false;
                    }
                }

                return true;
            }

            /// <inheritdoc />
            public override bool Equals(object obj)
            {
                return obj is UserSettingsData other && Equals(other);
            }

            /// <inheritdoc />
            public override int GetHashCode()
            {
                unchecked
                {
                    return collectStackTraces.GetHashCode() * 397 ^ (collectStackTracesData != null ? collectStackTracesData.GetHashCode() : 0);
                }
            }

            public static bool operator ==(UserSettingsData left, UserSettingsData right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(UserSettingsData left, UserSettingsData right)
            {
                return !left.Equals(right);
            }
        }

        [Serializable]
        public struct CollectStackTracesData : IEquatable<CollectStackTracesData>
        {
            public string key;
            public bool value;

            /// <inheritdoc />
            public bool Equals(CollectStackTracesData other)
            {
                return key == other.key && value == other.value;
            }

            /// <inheritdoc />
            public override bool Equals(object obj)
            {
                return obj is CollectStackTracesData other && Equals(other);
            }

            /// <inheritdoc />
            public override int GetHashCode()
            {
                unchecked
                {
                    return (key != null ? key.GetHashCode() : 0) * 397 ^ value.GetHashCode();
                }
            }

            public static bool operator ==(CollectStackTracesData left, CollectStackTracesData right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(CollectStackTracesData left, CollectStackTracesData right)
            {
                return !left.Equals(right);
            }
        }
    }
}
#endif