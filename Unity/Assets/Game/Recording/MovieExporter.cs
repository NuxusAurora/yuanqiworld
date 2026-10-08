using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace YuanQi3D.Recording
{
    public sealed class MovieExporter : MonoBehaviour
    {
        private readonly List<double> times = new List<double>();
        private readonly StringBuilder log = new StringBuilder();
        private MovieAudioCapture audio;
        private Process encoder;
        private string executable;
        private bool paused;
        private double started, pauseStart, pauseDuration;
        private StreamWriter frameLog;
        public bool Capturing { get; private set; }
        public bool Encoding => encoder != null;
        public string Folder { get; private set; }
        public string MoviePath { get; private set; }
        public string Error { get; private set; }
        public bool Succeeded { get; private set; }
        public int FrameCount => times.Count;

        public static string FindFfmpeg(string configured = null)
        {
            if (!string.IsNullOrWhiteSpace(configured))
            {
                string path=Path.GetFullPath(configured.Trim().Trim('"'));
                if (!File.Exists(path)) throw new FileNotFoundException("未找到 FFmpeg，请在导出设置填写可执行文件路径。",path);
                return path;
            }
            foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(folder)) continue;
                string path=Path.Combine(folder.Trim('"'),Application.platform==RuntimePlatform.WindowsPlayer || Application.platform==RuntimePlatform.WindowsEditor ? "ffmpeg.exe" : "ffmpeg");
                if (File.Exists(path)) return path;
            }
            throw new FileNotFoundException("未找到 FFmpeg，请在导出设置填写 ffmpeg.exe 路径。");
        }
        public void Begin(Camera camera,string outputRoot,string ffmpeg)
        {
            if (Capturing || Encoding) throw new InvalidOperationException("上一条录制尚未结束。");
            executable=FindFfmpeg(ffmpeg);
            Folder=Path.Combine(Path.GetFullPath(outputRoot),"take-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
            Directory.CreateDirectory(Folder);
            MoviePath=Path.Combine(Folder,"movie.mp4"); times.Clear(); Error=null; Succeeded=false; paused=false; pauseDuration=0;
            if (camera.GetComponent<AudioListener>() == null) throw new InvalidOperationException("舞台相机缺少 AudioListener。");
            audio=camera.gameObject.AddComponent<MovieAudioCapture>(); audio.Begin(Path.Combine(Folder,"audio.wav"));
            frameLog=new StreamWriter(Path.Combine(Folder,"frame-times.csv")); frameLog.WriteLine("frame,seconds");
            started=Time.realtimeSinceStartupAsDouble; Capturing=true;
            StartCoroutine(Capture());
        }
        private IEnumerator Capture()
        {
            while (Capturing)
            {
                yield return new WaitForEndOfFrame();
                if (!Capturing || paused) continue;
                Texture2D texture=null;
                try
                {
                    double time=Time.realtimeSinceStartupAsDouble-started-pauseDuration;
                    texture=ScreenCapture.CaptureScreenshotAsTexture();
                    if (texture==null || texture.width<2) throw new InvalidOperationException("未捕获到可见的 Player 画面。");
                    File.WriteAllBytes(Path.Combine(Folder,$"frame-{times.Count:D6}.jpg"),texture.EncodeToJPG(92));
                    frameLog.WriteLine(times.Count+","+time.ToString("F6",CultureInfo.InvariantCulture)); times.Add(time);
                }
                catch (Exception ex) { Error=ex.Message; Capturing=false; CloseCapture(); }
                finally { if (texture!=null) Destroy(texture); }
            }
        }
        public void SetPaused(bool value)
        {
            if (!Capturing || paused==value) return;
            if (value) pauseStart=Time.realtimeSinceStartupAsDouble;
            else pauseDuration+=Time.realtimeSinceStartupAsDouble-pauseStart;
            paused=value; if (audio!=null) audio.Paused=value;
        }
        private void CloseCapture()
        { frameLog?.Dispose(); frameLog=null; if (audio!=null) audio.Finish(); }
        public void Finish()
        {
            if (!Capturing) return;
            Capturing=false; CloseCapture();
            try
            {
                if (times.Count<2) throw new InvalidOperationException("录制少于两帧，原始数据已保留。");
                if (audio.Error!=null || audio.SampleBytes==0) throw new InvalidOperationException("游戏声音采集失败："+(audio.Error ?? "没有收到音频样本"));
                var concat=new StringBuilder("ffconcat version 1.0\n");
                for (int i=0;i<times.Count;i++)
                {
                    concat.AppendLine($"file 'frame-{i:D6}.jpg'");
                    concat.AppendLine("duration "+(i+1<times.Count ? Math.Max(.001,times[i+1]-times[i]) : 1.0/30).ToString("F6",CultureInfo.InvariantCulture));
                }
                concat.AppendLine($"file 'frame-{times.Count-1:D6}.jpg'");
                File.WriteAllText(Path.Combine(Folder,"frames.ffconcat"),concat.ToString(),new UTF8Encoding(false));
                double duration=times[times.Count-1]-times[0]+1.0/30;
                string trim=times[0].ToString("F6",CultureInfo.InvariantCulture);
                string args="-hide_banner -loglevel warning -n -f concat -safe 0 -i frames.ffconcat -i audio.wav "+
                    "-vf scale=trunc(iw/2)*2:trunc(ih/2)*2:in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p -af atrim=start="+trim+",asetpts=PTS-STARTPTS,alimiter=limit=0.8:level=0:latency=1,volume=0.5,apad "+
                    "-c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p -color_range tv -colorspace bt709 -color_primaries bt709 -color_trc bt709 -r 30 -c:a aac -b:a 192k -t "+
                    duration.ToString("F6",CultureInfo.InvariantCulture)+" -movflags +faststart movie.mp4";
                encoder=new Process { StartInfo=new ProcessStartInfo(executable,args) { WorkingDirectory=Folder,
                    UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true } };
                log.Clear();
                encoder.ErrorDataReceived += (_,e) => { if(e.Data!=null) lock(log) log.AppendLine(e.Data); };
                encoder.OutputDataReceived += (_,e) => { if(e.Data!=null) lock(log) log.AppendLine(e.Data); };
                encoder.Start(); encoder.BeginErrorReadLine(); encoder.BeginOutputReadLine();
            }
            catch (Exception ex) { Error=ex.Message; encoder?.Dispose(); encoder=null; }
            finally { if(audio!=null) Destroy(audio); audio=null; }
        }
        private void Update()
        {
            if (encoder==null || !encoder.HasExited) return;
            encoder.WaitForExit();
            int exit=encoder.ExitCode;
            lock(log) File.WriteAllText(Path.Combine(Folder,"ffmpeg.log"),log.ToString());
            Succeeded=exit==0 && File.Exists(MoviePath) && new FileInfo(MoviePath).Length>0;
            if (!Succeeded) Error="MP4 导出失败，退出码 "+exit+"；原始帧、声音和日志已保留："+Folder;
            encoder.Dispose(); encoder=null;
        }
        public void Abort()
        {
            Capturing=false; StopAllCoroutines(); CloseCapture();
            if(audio!=null) Destroy(audio); audio=null;
            if(encoder!=null) { if(!encoder.HasExited) encoder.Kill(); encoder.Dispose(); encoder=null; }
        }
        private void OnDestroy() => Abort();
    }
}
