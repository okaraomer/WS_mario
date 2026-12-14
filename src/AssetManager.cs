using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace SuperMarioClone
{
    public sealed class AssetManager : IDisposable
    {
        private readonly Dictionary<string, Bitmap> _sprites = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Bitmap> _flipped = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        public AudioEngine Audio { get; private set; }
        public string AssetsRoot { get; private set; }

        public int SpriteCount
        {
            get { return _sprites.Count; }
        }

        public AssetManager(bool headlessAudio)
        {
            Audio = new AudioEngine(headlessAudio);
            AssetsRoot = ResolveAssetsPath();
            LoadSprites(Path.Combine(AssetsRoot, "images"));
            Audio.LoadDirectory(Path.Combine(AssetsRoot, "audio"));
        }

        private static string ResolveAssetsPath()
        {
            string[] candidates = new string[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets"),
                Path.Combine(Directory.GetCurrentDirectory(), "assets"),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\assets")),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\assets"))
            };

            foreach (string dir in candidates)
            {
                if (Directory.Exists(dir))
                {
                    return dir;
                }
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets");
        }

        private void LoadSprites(string imgDir)
        {
            if (!Directory.Exists(imgDir)) return;
            string[] files = Directory.GetFiles(imgDir, "*.png");
            foreach (string file in files)
            {
                string key = Path.GetFileNameWithoutExtension(file);
                using (Bitmap raw = new Bitmap(file))
                {
                    Bitmap copy = new Bitmap(raw.Width, raw.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(copy))
                    {
                        g.DrawImageUnscaled(raw, 0, 0);
                    }
                    _sprites[key] = copy;

                    Bitmap flip = (Bitmap)copy.Clone();
                    flip.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    _flipped[key] = flip;
                }
            }
        }

        public Bitmap GetSprite(string name, bool flipX = false)
        {
            Bitmap bmp;
            Dictionary<string, Bitmap> table = flipX ? _flipped : _sprites;
            if (table.TryGetValue(name, out bmp))
            {
                return bmp;
            }
            return null;
        }

        public void Dispose()
        {
            foreach (Bitmap bmp in _sprites.Values) bmp.Dispose();
            foreach (Bitmap bmp in _flipped.Values) bmp.Dispose();
            _sprites.Clear();
            _flipped.Clear();
            if (Audio != null) Audio.Dispose();
        }
    }
}
