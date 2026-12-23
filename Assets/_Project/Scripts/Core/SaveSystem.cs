using System;
using System.IO;
using System.Text;
using AuraWorld.Data;
using UnityEngine;

namespace AuraWorld.Core
{
    /// <summary>
    /// Atomik JSON tabanlı kalıcı kayıt/yükleme sistemi.
    /// .tmp dosyasına yazar, doğrular, eski kaydı .bak olarak yedekler ve yerine taşır.
    /// </summary>
    public static class SaveSystem
    {
        public const int CurrentSchemaVersion = 1;
        public const string DefaultFileName = "aura_world_save.json";

        public static string GetSavePath(string fileName = DefaultFileName)
        {
            return Path.Combine(Application.persistentDataPath, fileName);
        }

        public static bool Save(SaveData data, string customFullPath = null)
        {
            if (data == null)
            {
                Debug.LogError("[SaveSystem] Boş SaveData kaydedilemez.");
                return false;
            }

            string path = string.IsNullOrEmpty(customFullPath) ? GetSavePath() : customFullPath;
            string tmpPath = path + ".tmp";
            string bakPath = path + ".bak";

            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                data.schemaVersion = CurrentSchemaVersion;
                data.savedUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(tmpPath, json, Encoding.UTF8);

                if (File.Exists(path))
                {
                    File.Copy(path, bakPath, overwrite: true);
                    File.Delete(path);
                }

                File.Move(tmpPath, path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveSystem] Kayıt hatası: {ex.Message}");
                TryDelete(tmpPath);
                return false;
            }
        }

        public static SaveData Load(out string statusMessage, string customFullPath = null)
        {
            string path = string.IsNullOrEmpty(customFullPath) ? GetSavePath() : customFullPath;
            string bakPath = path + ".bak";

            if (TryReadAndValidate(path, out var primary))
            {
                statusMessage = "Kayıt başarıyla yüklendi.";
                return primary;
            }

            if (TryReadAndValidate(bakPath, out var backup))
            {
                statusMessage = "Ana kayıt okunamadı; yedek (.bak) kayıt geri yüklendi.";
                return backup;
            }

            statusMessage = File.Exists(path)
                ? "Kayıt dosyası bozuk; yeni oyun başlatıldı."
                : "Kayıt bulunamadı; yeni oyun başlatıldı.";
            return null;
        }

        public static bool Delete(string customFullPath = null)
        {
            string path = string.IsNullOrEmpty(customFullPath) ? GetSavePath() : customFullPath;
            bool removed = TryDelete(path);
            TryDelete(path + ".bak");
            TryDelete(path + ".tmp");
            return removed;
        }

        private static bool TryReadAndValidate(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return false;

                var parsed = JsonUtility.FromJson<SaveData>(json);
                if (parsed == null || parsed.schemaVersion <= 0 || parsed.schemaVersion > CurrentSchemaVersion)
                {
                    return false;
                }

                data = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Dosya okunamadı ({path}): {ex.Message}");
                return false;
            }
        }

        private static bool TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Dosya silinemedi ({path}): {ex.Message}");
            }
            return false;
        }
    }
}
