using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YuanQi3D.Audio;

namespace YuanQi3D.Editor
{
    public sealed class GeneratedAudioImporter : AssetPostprocessor
    {
        [Serializable] private sealed class Quality { public int channels; public float duration; }
        [Serializable] private sealed class Provenance { public bool loop; public Quality quality; }

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/GeneratedAudio/", StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            string sidecar = Path.ChangeExtension(assetPath, ".provenance.json");
            var provenance = File.Exists(sidecar) ? JsonUtility.FromJson<Provenance>(File.ReadAllText(sidecar)) : null;
            if (provenance?.quality == null) throw new InvalidOperationException("Import provenance before WAV: " + assetPath);
            bool streaming = provenance.loop || provenance.quality.duration > 8;
            settings.loadType = streaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = streaming ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = .85f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = provenance.quality.channels == 1;
            importer.loadInBackground = false;
        }

        [MenuItem("YuanQi3D/Audio/Validate Imported Cues")]
        public static void ValidateImportedCues()
        {
            AssetDatabase.Refresh();
            var catalog = GeneratedAudioCatalog.Load();
            if (catalog.cues.Select(c => c.id).Distinct().Count() != catalog.cues.Length)
                throw new InvalidOperationException("Duplicate generated cue IDs.");
            foreach (var cue in catalog.cues)
            {
                var clip = Resources.Load<AudioClip>(cue.resource);
                if (clip == null || clip.length <= 0)
                    throw new InvalidOperationException("Missing generated clip: " + cue.id);
                string path = AssetDatabase.GetAssetPath(clip);
                string sidecar = Path.ChangeExtension(path, ".provenance.json");
                if (!File.Exists(sidecar)) throw new InvalidOperationException("Missing provenance: " + cue.id);
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
                    if (hash != cue.sha256) throw new InvalidOperationException("Audio hash mismatch: " + cue.id);
                }
            }
            Debug.Log("YHRS_AUDIO_IMPORT_PASS cues=" + catalog.cues.Length);
        }
    }

    public sealed class GeneratedAudioWindow : EditorWindow
    {
        private Vector2 scroll;
        private GeneratedAudioCatalog catalog;
        private const string CatalogPath = "Assets/Resources/GeneratedAudio/catalog.json";

        [MenuItem("YuanQi3D/Audio/Candidate Library")]
        public static void Open() => GetWindow<GeneratedAudioWindow>("元气音效");

        private void OnEnable() => catalog = GeneratedAudioCatalog.Load();

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("逐层候选在 Python 生成的 review.html 试听。这里试听最终混音；启用后绑定技能事件。pending 表示尚未完成听感验收。", MessageType.Info);
            if (GUILayout.Button("刷新 / 验证导入"))
            {
                GeneratedAudioImporter.ValidateImportedCues();
                catalog = GeneratedAudioCatalog.Load();
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var cue in catalog.cues)
            {
                EditorGUILayout.LabelField(cue.id + " · " + cue.skill + "/" + cue.eventName, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(cue.releaseStatus);
                if (GUILayout.Button("试听最终 WAV"))
                    EditorUtility.OpenWithDefaultApp(Path.GetFullPath(AssetDatabase.GetAssetPath(Resources.Load<AudioClip>(cue.resource))));
                bool enabled = EditorGUILayout.Toggle("在游戏事件中启用", cue.enabled);
                bool reviewed = EditorGUILayout.Toggle("已实际试听通过", cue.listening == "passed");
                if (enabled != cue.enabled || reviewed != (cue.listening == "passed"))
                {
                    cue.enabled = enabled;
                    cue.listening = reviewed ? "passed" : "pending";
                    File.WriteAllText(CatalogPath, JsonUtility.ToJson(catalog, true) + "\n");
                    AssetDatabase.ImportAsset(CatalogPath);
                }
                EditorGUILayout.Space();
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
