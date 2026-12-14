using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace SuperMarioClone
{
    public sealed class AudioEngine : IDisposable
    {
        private const int SampleRate = 22050;
        private const int BufferSamples = 1024;
        private const int NumBuffers = 3;
        private const int MaxChannels = 12;

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormatEx
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr hWaveOut, int uDeviceID, ref WaveFormatEx lpFormat, IntPtr dwCallback, IntPtr dwInstance, int dwFlags);

        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr hWaveOut, IntPtr lpWaveOutHdr, int uSize);

        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr hWaveOut, IntPtr lpWaveOutHdr, int uSize);

        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr hWaveOut, IntPtr lpWaveOutHdr, int uSize);

        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr hWaveOut);

        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr hWaveOut);

        private sealed class ActiveVoice
        {
            public short[] Data;
            public int Position;
            public bool Loop;
            public float Volume;
        }

        private readonly Dictionary<string, short[]> _sounds = new Dictionary<string, short[]>(StringComparer.OrdinalIgnoreCase);
        private readonly object _lock = new object();
        private readonly List<ActiveVoice> _sfxVoices = new List<ActiveVoice>();
        private ActiveVoice _bgmVoice;
        private string _currentBgmName;

        private IntPtr _waveOut = IntPtr.Zero;
        private Thread _audioThread;
        private volatile bool _running;
        private volatile bool _muted;
        private bool _audioAvailable;

        public bool IsMuted
        {
            get { return _muted; }
            set { _muted = value; }
        }

        public int LoadedCount
        {
            get { return _sounds.Count; }
        }

        public AudioEngine(bool headless)
        {
            if (headless)
            {
                _audioAvailable = false;
                return;
            }

            try
            {
                WaveFormatEx fmt = new WaveFormatEx
                {
                    wFormatTag = 1,
                    nChannels = 1,
                    nSamplesPerSec = SampleRate,
                    wBitsPerSample = 16,
                    nBlockAlign = 2,
                    nAvgBytesPerSec = SampleRate * 2,
                    cbSize = 0
                };

                int res = waveOutOpen(out _waveOut, -1, ref fmt, IntPtr.Zero, IntPtr.Zero, 0);
                if (res == 0 && _waveOut != IntPtr.Zero)
                {
                    _audioAvailable = true;
                    _running = true;
                    _audioThread = new Thread(AudioLoop)
                    {
                        IsBackground = true,
                        Name = "MarioAudioMixer",
                        Priority = ThreadPriority.AboveNormal
                    };
                    _audioThread.Start();
                }
            }
            catch
            {
                _audioAvailable = false;
            }
        }

        public void LoadDirectory(string audioDir)
        {
            if (!Directory.Exists(audioDir)) return;
            string[] files = Directory.GetFiles(audioDir, "*.wav");
            foreach (string file in files)
            {
                string key = Path.GetFileNameWithoutExtension(file);
                short[] pcm = ReadWavPcm(file);
                if (pcm != null && pcm.Length > 0)
                {
                    _sounds[key] = pcm;
                }
            }
        }

        public void PlaySfx(string name, float volume = 0.85f)
        {
            if (_muted || !_audioAvailable) return;
            short[] data;
            if (!_sounds.TryGetValue(name, out data)) return;

            lock (_lock)
            {
                if (_sfxVoices.Count >= MaxChannels)
                {
                    _sfxVoices.RemoveAt(0);
                }
                _sfxVoices.Add(new ActiveVoice
                {
                    Data = data,
                    Position = 0,
                    Loop = false,
                    Volume = volume
                });
            }
        }

        public void PlayBgm(string name, float volume = 0.45f)
        {
            if (_currentBgmName == name && _bgmVoice != null) return;
            _currentBgmName = name;
            short[] data;
            if (!_sounds.TryGetValue(name, out data))
            {
                lock (_lock) { _bgmVoice = null; }
                return;
            }
            lock (_lock)
            {
                _bgmVoice = new ActiveVoice
                {
                    Data = data,
                    Position = 0,
                    Loop = true,
                    Volume = volume
                };
            }
        }

        public void StopBgm()
        {
            _currentBgmName = null;
            lock (_lock)
            {
                _bgmVoice = null;
            }
        }

        private void AudioLoop()
        {
            int byteSize = BufferSamples * 2;
            int hdrSize = Marshal.SizeOf(typeof(WaveHdr));
            IntPtr[] hdrPtrs = new IntPtr[NumBuffers];
            IntPtr[] dataPtrs = new IntPtr[NumBuffers];
            short[] mixBuf = new short[BufferSamples];
            byte[] byteBuf = new byte[byteSize];
            bool[] queued = new bool[NumBuffers];

            try
            {
                for (int i = 0; i < NumBuffers; i++)
                {
                    dataPtrs[i] = Marshal.AllocHGlobal(byteSize);
                    hdrPtrs[i] = Marshal.AllocHGlobal(hdrSize);
                    WaveHdr hdr = new WaveHdr
                    {
                        lpData = dataPtrs[i],
                        dwBufferLength = (uint)byteSize,
                        dwFlags = 0
                    };
                    Marshal.StructureToPtr(hdr, hdrPtrs[i], false);
                    waveOutPrepareHeader(_waveOut, hdrPtrs[i], hdrSize);
                }

                while (_running)
                {
                    bool submitted = false;
                    for (int i = 0; i < NumBuffers; i++)
                    {
                        WaveHdr hdr = (WaveHdr)Marshal.PtrToStructure(hdrPtrs[i], typeof(WaveHdr));
                        const uint WHDR_DONE = 0x00000001;
                        if (!queued[i] || (hdr.dwFlags & WHDR_DONE) != 0)
                        {
                            MixBlock(mixBuf);
                            Buffer.BlockCopy(mixBuf, 0, byteBuf, 0, byteSize);
                            Marshal.Copy(byteBuf, 0, dataPtrs[i], byteSize);
                            waveOutWrite(_waveOut, hdrPtrs[i], hdrSize);
                            queued[i] = true;
                            submitted = true;
                        }
                    }
                    if (!submitted)
                    {
                        Thread.Sleep(10);
                    }
                }
            }
            catch
            {
                // Ignore audio shutdown errors
            }
            finally
            {
                try
                {
                    if (_waveOut != IntPtr.Zero) waveOutReset(_waveOut);
                    for (int i = 0; i < NumBuffers; i++)
                    {
                        if (hdrPtrs[i] != IntPtr.Zero)
                        {
                            if (_waveOut != IntPtr.Zero) waveOutUnprepareHeader(_waveOut, hdrPtrs[i], hdrSize);
                            Marshal.FreeHGlobal(hdrPtrs[i]);
                        }
                        if (dataPtrs[i] != IntPtr.Zero)
                        {
                            Marshal.FreeHGlobal(dataPtrs[i]);
                        }
                    }
                }
                catch { }
            }
        }

        private void MixBlock(short[] output)
        {
            Array.Clear(output, 0, output.Length);
            if (_muted) return;

            lock (_lock)
            {
                for (int i = 0; i < output.Length; i++)
                {
                    float sum = 0f;
                    if (_bgmVoice != null && _bgmVoice.Data.Length > 0)
                    {
                        sum += _bgmVoice.Data[_bgmVoice.Position] * _bgmVoice.Volume;
                        _bgmVoice.Position++;
                        if (_bgmVoice.Position >= _bgmVoice.Data.Length)
                        {
                            _bgmVoice.Position = 0;
                        }
                    }

                    for (int v = _sfxVoices.Count - 1; v >= 0; v--)
                    {
                        ActiveVoice voice = _sfxVoices[v];
                        if (voice.Position < voice.Data.Length)
                        {
                            sum += voice.Data[voice.Position] * voice.Volume;
                            voice.Position++;
                        }
                        if (voice.Position >= voice.Data.Length)
                        {
                            _sfxVoices.RemoveAt(v);
                        }
                    }

                    if (sum > 32767f) sum = 32767f;
                    else if (sum < -32767f) sum = -32767f;
                    output[i] = (short)sum;
                }
            }
        }

        private static short[] ReadWavPcm(string path)
        {
            using (FileStream fs = File.OpenRead(path))
            using (BinaryReader br = new BinaryReader(fs))
            {
                string riff = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (riff != "RIFF") return null;
                br.ReadInt32(); // file size
                string wave = Encoding.ASCII.GetString(br.ReadBytes(4));
                if (wave != "WAVE") return null;

                while (fs.Position < fs.Length - 8)
                {
                    string chunkId = Encoding.ASCII.GetString(br.ReadBytes(4));
                    int chunkSize = br.ReadInt32();
                    if (chunkId == "data")
                    {
                        int count = chunkSize / 2;
                        short[] samples = new short[count];
                        for (int i = 0; i < count; i++)
                        {
                            samples[i] = br.ReadInt16();
                        }
                        return samples;
                    }
                    fs.Seek(chunkSize + (chunkSize & 1), SeekOrigin.Current);
                }
            }
            return null;
        }

        public void Dispose()
        {
            _running = false;
            if (_audioThread != null && _audioThread.IsAlive)
            {
                _audioThread.Join(300);
            }
            if (_waveOut != IntPtr.Zero)
            {
                try { waveOutReset(_waveOut); } catch { }
                try { waveOutClose(_waveOut); } catch { }
                _waveOut = IntPtr.Zero;
            }
        }
    }
}
