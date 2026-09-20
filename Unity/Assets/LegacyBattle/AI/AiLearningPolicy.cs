using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YuanQi.Battle.AI
{
    public sealed class AiLearningPolicy
    {
        private const int CurrentVersion = 1;
        private const double LearningRate = 0.2d;
        private const double MaximumActionValue = 24d;

        [Serializable]
        private sealed class PolicyData
        {
            public int version = CurrentVersion;
            public int updateCount;
            public List<PolicyEntry> entries = new List<PolicyEntry>();
        }

        [Serializable]
        private sealed class PolicyEntry
        {
            public string stateKey;
            public string actionKey;
            public double value;
            public int visits;
        }

        private readonly Dictionary<string, PolicyEntry> entries =
            new Dictionary<string, PolicyEntry>(StringComparer.Ordinal);

        public int EntryCount => entries.Count;
        public int UpdateCount { get; private set; }

        public double GetActionValue(string stateKey, string actionKey)
        {
            if (string.IsNullOrEmpty(stateKey) || string.IsNullOrEmpty(actionKey))
            {
                return 0d;
            }

            return entries.TryGetValue(CompositeKey(stateKey, actionKey), out PolicyEntry entry)
                ? Math.Max(-MaximumActionValue, Math.Min(MaximumActionValue, entry.value))
                : 0d;
        }

        public bool TryGetActionValue(string stateKey, string actionKey, out double value)
        {
            value = 0d;
            if (string.IsNullOrEmpty(stateKey) || string.IsNullOrEmpty(actionKey) ||
                !entries.TryGetValue(CompositeKey(stateKey, actionKey), out PolicyEntry entry))
            {
                return false;
            }

            value = Math.Max(-MaximumActionValue, Math.Min(MaximumActionValue, entry.value));
            return true;
        }

        public void Update(string stateKey, string actionKey, double reward)
        {
            if (string.IsNullOrEmpty(stateKey))
            {
                throw new ArgumentException("State key is required.", nameof(stateKey));
            }

            if (string.IsNullOrEmpty(actionKey))
            {
                throw new ArgumentException("Action key is required.", nameof(actionKey));
            }

            string key = CompositeKey(stateKey, actionKey);
            if (!entries.TryGetValue(key, out PolicyEntry entry))
            {
                entry = new PolicyEntry { stateKey = stateKey, actionKey = actionKey };
                entries.Add(key, entry);
            }

            double boundedReward = Math.Max(-MaximumActionValue, Math.Min(MaximumActionValue, reward));
            entry.value += LearningRate * (boundedReward - entry.value);
            entry.visits++;
            UpdateCount++;
        }

        public string ExportJson()
        {
            var data = new PolicyData
            {
                updateCount = UpdateCount,
                entries = entries.Values
                    .OrderBy(entry => entry.stateKey, StringComparer.Ordinal)
                    .ThenBy(entry => entry.actionKey, StringComparer.Ordinal)
                    .ToList()
            };
            return JsonUtility.ToJson(data);
        }

        public static AiLearningPolicy ImportJson(string json)
        {
            return TryImportJson(json, out AiLearningPolicy policy)
                ? policy
                : new AiLearningPolicy();
        }

        public static AiLearningPolicy ImportJson(string json, string fallbackJson)
        {
            if (TryImportJson(json, out AiLearningPolicy policy))
            {
                return policy;
            }

            return ImportJson(fallbackJson);
        }

        private static bool TryImportJson(string json, out AiLearningPolicy policy)
        {
            policy = new AiLearningPolicy();
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                PolicyData data = JsonUtility.FromJson<PolicyData>(json);
                if (data == null || data.version != CurrentVersion || data.entries == null)
                {
                    return false;
                }

                foreach (PolicyEntry entry in data.entries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.stateKey) ||
                        string.IsNullOrEmpty(entry.actionKey) ||
                        double.IsNaN(entry.value) || double.IsInfinity(entry.value))
                    {
                        continue;
                    }

                    entry.value = Math.Max(-MaximumActionValue, Math.Min(MaximumActionValue, entry.value));
                    policy.entries[CompositeKey(entry.stateKey, entry.actionKey)] = entry;
                }

                policy.UpdateCount = Math.Max(0, data.updateCount);
                return true;
            }
            catch (ArgumentException)
            {
                policy = new AiLearningPolicy();
                return false;
            }
        }

        private static string CompositeKey(string stateKey, string actionKey) =>
            stateKey + "\u001f" + actionKey;
    }
}
