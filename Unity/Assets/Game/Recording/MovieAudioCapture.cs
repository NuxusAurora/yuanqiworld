using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace YuanQi3D.Recording
{
    // Listener filter receives the final game mix. The audio thread never calls scene/UI APIs.
    public sealed class MovieAudioCapture : MonoBehaviour
    {
        private readonly object gate = new object();
        private FileStream stream;
        private int rate, channels = 2;
        private long bytes;
        private byte[] buffer;
        public volatile bool Paused;
        public string Error { get; private set; }
        public long SampleBytes => bytes;
        public void Begin(string path)
        {
            rate = AudioSettings.outputSampleRate;
            lock (gate) { stream = new FileStream(path,FileMode.CreateNew,FileAccess.Write); stream.Write(new byte[44],0,44); }
        }
        private void OnAudioFilterRead(float[] data, int channelCount)
        {
            lock (gate)
            {
                if (stream == null || Paused) return;
                try
                {
                    channels = channelCount;
                    // Preserve floating point headroom; simultaneous game sounds may exceed 0 dBFS.
                    if (buffer == null || buffer.Length < data.Length*4) buffer = new byte[data.Length*4];
                    Buffer.BlockCopy(data,0,buffer,0,data.Length*4);
                    stream.Write(buffer,0,data.Length*4); bytes += data.Length*4;
                }
                catch (Exception ex) { Error=ex.Message; Paused=true; }
            }
        }
        public void Finish()
        {
            lock (gate)
            {
                if (stream == null) return;
                stream.Position=0;
                using (var writer = new BinaryWriter(stream,Encoding.ASCII,true))
                {
                    writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write((int)bytes+36);
                    writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)3);
                    writer.Write((short)channels); writer.Write(rate); writer.Write(rate*channels*4);
                    writer.Write((short)(channels*4)); writer.Write((short)32);
                    writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write((int)bytes);
                }
                stream.Dispose(); stream=null;
            }
        }
        private void OnDestroy() => Finish();
    }
}
