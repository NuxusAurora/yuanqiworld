using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace YuanQi3D.Audio
{
    /// <summary>Opt-in real Player playback, including disabled candidates. Does not claim listening approval.</summary>
    public sealed class AudioReviewPlayback : MonoBehaviour
    {
        private string output;
        private string current = "Preparing audio review";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfRequested()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-audioReviewOutput");
            if (index < 0 || index + 1 >= args.Length) return;
            var instance = new GameObject("Audio candidate review").AddComponent<AudioReviewPlayback>();
            instance.output = Path.GetFullPath(args[index + 1]);
            DontDestroyOnLoad(instance.gameObject);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(output);
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = .65f;
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            var rows = new StringBuilder("cue,dsp_start,duration,loop,review\n");
            foreach (var cue in GeneratedAudioCatalog.Load().cues)
            {
                current = cue.id;
                var clip = Resources.Load<AudioClip>(cue.resource);
                if (clip == null) throw new InvalidOperationException("Missing review clip " + cue.id);
                clip.LoadAudioData();
                float until = Time.realtimeSinceStartup + 10;
                while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < until) yield return null;
                if (clip.loadState != AudioDataLoadState.Loaded) throw new InvalidOperationException("Audio not loaded " + cue.id);
                source.clip = clip;
                source.loop = cue.loop;
                double start = AudioSettings.dspTime + .1;
                source.PlayScheduled(start);
                rows.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                    "{0},{1:F6},{2:F6},{3},pending\n", cue.id, start, clip.length, cue.loop);
                // A loop is played across its seam once; long loops cap review to 2 full cycles.
                yield return new WaitForSecondsRealtime(.1f + clip.length * (cue.loop ? 2 : 1));
                source.Stop();
                yield return new WaitForSecondsRealtime(.5f);
            }
            File.WriteAllText(Path.Combine(output, "playback.csv"), rows.ToString());
            File.WriteAllText(Path.Combine(output, "result.txt"), "PLAYBACK_COMPLETE; subjective listening pending\n");
            Debug.Log("YHRS_AUDIO_PLAYBACK_COMPLETE");
            Application.Quit(0);
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(20, 20, 700, 90), "Audio review: " + current + "\nLocal AI candidates · listening approval pending");
        }
    }
}
