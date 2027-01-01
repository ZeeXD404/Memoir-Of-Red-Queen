using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using RedQueen.Systems.Core;
using RedQueen.Systems.Events;

namespace RedQueen.Systems.Save
{
    public interface ISaveParticipant
    {
        string ParticipantId { get; }
        void WriteToSave(GameSaveData data);
        void ReadFromSave(GameSaveData data);
    }

    public sealed class AtomicJsonSaveService : ISaveService
    {
        private readonly string _rootDirectory;
        private readonly List<ISaveParticipant> _participants = new List<ISaveParticipant>();
        public GameSaveData LastLoadedData { get; private set; }

        public AtomicJsonSaveService(string rootDirectory)
        {
            _rootDirectory = rootDirectory;
            Directory.CreateDirectory(_rootDirectory);
        }

        public void RegisterParticipant(ISaveParticipant participant)
        {
            if (participant != null && !_participants.Contains(participant))
            {
                _participants.Add(participant);
            }
        }

        public void UnregisterParticipant(ISaveParticipant participant)
        {
            _participants.Remove(participant);
        }

        public bool HasSaveSlot(int slotIndex)
        {
            string primary = GetSlotPath(slotIndex, ".json");
            string backup = GetSlotPath(slotIndex, ".bak");
            return File.Exists(primary) || File.Exists(backup);
        }

        public bool SaveSlot(int slotIndex)
        {
            var data = new GameSaveData
            {
                saveVersion = SaveIntegrity.CurrentSchemaVersion,
                savedAtUtc = DateTime.UtcNow.ToString("O")
            };

            for (int i = 0; i < _participants.Count; i++)
            {
                _participants[i].WriteToSave(data);
            }

            return WriteSaveData(slotIndex, data);
        }

        public bool WriteSaveData(int slotIndex, GameSaveData data)
        {
            if (slotIndex < 0 || data == null)
            {
                return false;
            }

            string primaryPath = GetSlotPath(slotIndex, ".json");
            string tmpPath = GetSlotPath(slotIndex, ".tmp");
            string bakPath = GetSlotPath(slotIndex, ".bak");

            try
            {
                string payloadJson = JsonUtility.ToJson(data, prettyPrint: true);
                var envelope = new SaveEnvelope
                {
                    schemaVersion = SaveIntegrity.CurrentSchemaVersion,
                    sha256 = SaveIntegrity.ComputeSha256Hex(payloadJson),
                    payloadJson = payloadJson
                };

                string wrappedJson = JsonUtility.ToJson(envelope, prettyPrint: true);
                File.WriteAllText(tmpPath, wrappedJson, Encoding.UTF8);

                if (!TryReadAndValidate(tmpPath, out _, out string verifyError))
                {
                    throw new IOException($"Post-write verification failed: {verifyError}");
                }

                if (File.Exists(primaryPath))
                {
                    File.Copy(primaryPath, bakPath, overwrite: true);
                    File.Delete(primaryPath);
                }

                File.Move(tmpPath, primaryPath);
                LastLoadedData = data;
                EventBus.Global.Publish(new SaveCompletedEvent(slotIndex, true, false, "Saved successfully."));
                return true;
            }
            catch (Exception ex)
            {
                if (File.Exists(tmpPath))
                {
                    File.Delete(tmpPath);
                }

                EventBus.Global.Publish(new SaveCompletedEvent(slotIndex, false, false, ex.Message));
                return false;
            }
        }

        public bool LoadSlot(int slotIndex)
        {
            if (!TryLoadRawData(slotIndex, out GameSaveData loaded, out string message))
            {
                EventBus.Global.Publish(new SaveCompletedEvent(slotIndex, false, true, message));
                return false;
            }

            LastLoadedData = loaded;
            for (int i = 0; i < _participants.Count; i++)
            {
                _participants[i].ReadFromSave(loaded);
            }

            EventBus.Global.Publish(new SaveCompletedEvent(slotIndex, true, true, message));
            return true;
        }

        public bool TryLoadRawData(int slotIndex, out GameSaveData data, out string message)
        {
            string primaryPath = GetSlotPath(slotIndex, ".json");
            string bakPath = GetSlotPath(slotIndex, ".bak");

            if (TryReadAndValidate(primaryPath, out data, out string primaryErr))
            {
                message = "Loaded primary save slot.";
                return true;
            }

            if (TryReadAndValidate(bakPath, out data, out string bakErr))
            {
                message = $"Primary save corrupted ({primaryErr}); recovered from backup.";
                return true;
            }

            data = null;
            message = $"Save load failed. Primary: {primaryErr} | Backup: {bakErr}";
            return false;
        }

        public void DeleteSlot(int slotIndex)
        {
            foreach (string ext in new[] { ".json", ".tmp", ".bak" })
            {
                string path = GetSlotPath(slotIndex, ext);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        private bool TryReadAndValidate(string path, out GameSaveData data, out string error)
        {
            data = null;
            if (!File.Exists(path))
            {
                error = "File missing.";
                return false;
            }

            try
            {
                string raw = File.ReadAllText(path, Encoding.UTF8);
                SaveEnvelope envelope = JsonUtility.FromJson<SaveEnvelope>(raw);
                if (!SaveIntegrity.ValidateEnvelope(envelope, out error))
                {
                    return false;
                }

                data = JsonUtility.FromJson<GameSaveData>(envelope.payloadJson);
                if (data == null)
                {
                    error = "Deserialized save payload was null.";
                    return false;
                }

                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private string GetSlotPath(int slotIndex, string extension)
        {
            return Path.Combine(_rootDirectory, $"slot_{slotIndex}{extension}");
        }
    }
}
