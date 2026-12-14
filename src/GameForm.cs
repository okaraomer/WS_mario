using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace SuperMarioClone
{
    public sealed class GameForm : Form
    {
        private readonly AssetManager _assets;
        private readonly GameWorld _world;
        private readonly Bitmap _backBuffer;
        private readonly Graphics _backGfx;
        private readonly Timer _frameTimer;
        private readonly Stopwatch _clock = new Stopwatch();
        private double _lastTimeSec;
        private double _accumulator;

        private readonly HashSet<Keys> _keysDown = new HashSet<Keys>();
        private bool _jumpPrev;
        private bool _firePrev;

        private readonly Font _hudFont = new Font("Consolas", 8.5f, FontStyle.Bold);
        private readonly Font _smallFont = new Font("Lucida Console", 7f, FontStyle.Bold);
        private readonly Font _titleFont = new Font("Consolas", 15f, FontStyle.Bold);
        private readonly Font _subTitleFont = new Font("Consolas", 9.5f, FontStyle.Bold);

        public GameWorld World
        {
            get { return _world; }
        }

        public GameForm(AssetManager assets, GameWorld world)
        {
            _assets = assets;
            _world = world;

            Text = "Super Plumber Bros. - Retro Platformer";
            ClientSize = new Size(GameWorld.ViewWidthPx * GameWorld.RenderScale, GameWorld.ViewHeightPx * GameWorld.RenderScale);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            _backBuffer = new Bitmap(GameWorld.ViewWidthPx, GameWorld.ViewHeightPx, PixelFormat.Format32bppPArgb);
            _backGfx = Graphics.FromImage(_backBuffer);
            _backGfx.InterpolationMode = InterpolationMode.NearestNeighbor;
            _backGfx.PixelOffsetMode = PixelOffsetMode.Half;
            _backGfx.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            _clock.Start();
            _lastTimeSec = 0.0;

            _frameTimer = new Timer();
            _frameTimer.Interval = 15;
            _frameTimer.Tick += OnTick;
            _frameTimer.Start();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            Keys code = keyData & Keys.KeyCode;
            if (code == Keys.Up || code == Keys.Down || code == Keys.Left || code == Keys.Right || code == Keys.Space)
            {
                return true;
            }
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Keys k = e.KeyCode;

            if (!_keysDown.Contains(k))
            {
                _keysDown.Add(k);
                HandleSingleKeyPress(k);
            }
            e.Handled = true;
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            _keysDown.Remove(e.KeyCode);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            _keysDown.Clear();
        }

        private void HandleSingleKeyPress(Keys k)
        {
            if (k == Keys.M)
            {
                _assets.Audio.IsMuted = !_assets.Audio.IsMuted;
                return;
            }

            if (k == Keys.R && _world.Phase != GamePhase.Title)
            {
                _world.ResetNewGame(0);
                return;
            }

            if (k == Keys.P || k == Keys.Escape)
            {
                if (_world.Phase == GamePhase.Playing) _world.Phase = GamePhase.Paused;
                else if (_world.Phase == GamePhase.Paused) _world.Phase = GamePhase.Playing;
                return;
            }

            if (_world.Phase == GamePhase.Title)
            {
                if (k == Keys.Enter || k == Keys.Space || k == Keys.D1 || k == Keys.NumPad1)
                {
                    _world.ResetNewGame(0);
                }
                else if (k == Keys.D2 || k == Keys.NumPad2)
                {
                    _world.ResetNewGame(1);
                }
                else if (k == Keys.D3 || k == Keys.NumPad3)
                {
                    _world.ResetNewGame(2);
                }
                return;
            }

            if (_world.Phase == GamePhase.GameOver || _world.Phase == GamePhase.Victory)
            {
                if (k == Keys.Enter || k == Keys.Space)
                {
                    _world.ResetNewGame(0);
                }
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            double frameDt = now - _lastTimeSec;
            _lastTimeSec = now;
            if (frameDt > 0.05) frameDt = 0.05;

            _accumulator += frameDt;
            const float fixedStep = 1f / 60f;
            int substeps = 0;

            while (_accumulator >= fixedStep && substeps < 4)
            {
                InputState input = ReadInput();
                _world.Update(fixedStep, input);
                _accumulator -= fixedStep;
                substeps++;
            }

            Invalidate();
        }

        private InputState ReadInput()
        {
            bool left = _keysDown.Contains(Keys.Left) || _keysDown.Contains(Keys.A);
            bool right = _keysDown.Contains(Keys.Right) || _keysDown.Contains(Keys.D);
            bool jumpNow = _keysDown.Contains(Keys.Space) || _keysDown.Contains(Keys.Up) || _keysDown.Contains(Keys.W);
            bool runNow = _keysDown.Contains(Keys.ShiftKey) || _keysDown.Contains(Keys.LShiftKey) ||
                          _keysDown.Contains(Keys.RShiftKey) || _keysDown.Contains(Keys.Z) || _keysDown.Contains(Keys.J);
            bool fireNow = runNow || _keysDown.Contains(Keys.ControlKey) || _keysDown.Contains(Keys.X);

            InputState st = new InputState
            {
                Left = left,
                Right = right,
                JumpHeld = jumpNow,
                JumpJustPressed = jumpNow && !_jumpPrev,
                RunHeld = runNow,
                FireJustPressed = fireNow && !_firePrev
            };

            _jumpPrev = jumpNow;
            _firePrev = fireNow;
            return st;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            RenderWorldToBuffer();
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(_backBuffer, 0, 0, ClientSize.Width, ClientSize.Height);
        }

        public Bitmap RenderSnapshot()
        {
            RenderWorldToBuffer();
            return (Bitmap)_backBuffer.Clone();
        }

        private void RenderWorldToBuffer()
        {
            Graphics g = _backGfx;
            LevelSpec lvl = _world.Level;
            float camX = _world.CameraX;

            DrawSkyAndParallax(g, lvl, camX);

            // Scenery background
            foreach (SceneryProp prop in lvl.Scenery)
            {
                Bitmap bmp = _assets.GetSprite(prop.Sprite);
                if (bmp == null) continue;
                float sx = prop.X - camX * prop.Parallax;
                if (sx + bmp.Width < -16 || sx > GameWorld.ViewWidthPx + 16) continue;
                g.DrawImageUnscaled(bmp, (int)Math.Round(sx), (int)Math.Round(prop.Y));
            }

            // Castle
            Bitmap castleBmp = _assets.GetSprite("castle");
            if (castleBmp != null)
            {
                int cx = (int)Math.Round(lvl.CastleTileX * LevelData.TileSize - camX);
                int cy = lvl.CastleGroundTileY * LevelData.TileSize - castleBmp.Height;
                g.DrawImageUnscaled(castleBmp, cx, cy);
            }

            // Flagpole
            int poleScreenX = (int)Math.Round(lvl.FlagTileX * LevelData.TileSize - camX);
            for (int ty = lvl.FlagTopTileY; ty <= lvl.FlagBottomTileY; ty++)
            {
                string spriteName = (ty == lvl.FlagTopTileY) ? "flagpole_top" : "flagpole_rod";
                Bitmap rodBmp = _assets.GetSprite(spriteName);
                if (rodBmp != null)
                {
                    g.DrawImageUnscaled(rodBmp, poleScreenX, ty * LevelData.TileSize);
                }
            }
            Bitmap flagBmp = _assets.GetSprite("flag");
            if (flagBmp != null)
            {
                g.DrawImageUnscaled(flagBmp, poleScreenX - 8, (int)Math.Round(_world.FlagY));
            }

            // Tile Map (visible range only)
            int startCol = Math.Max(0, (int)Math.Floor(camX / LevelData.TileSize) - 1);
            int endCol = Math.Min(lvl.Width - 1, startCol + 22);
            int qFrame = ((int)(_world.GlobalAnimTimer * 5f) % 3) + 1;

            for (int ty = 0; ty < lvl.Height; ty++)
            {
                for (int tx = startCol; tx <= endCol; tx++)
                {
                    TileKind tk = lvl.Tiles[tx, ty];
                    if (tk == TileKind.Empty) continue;

                    string spName = GetTileSpriteName(tk, qFrame);
                    Bitmap tbmp = _assets.GetSprite(spName);
                    if (tbmp == null) continue;

                    float bounceY = 0f;
                    foreach (BlockBounce b in _world.Bounces)
                    {
                        if (b.GridX == tx && b.GridY == ty)
                        {
                            bounceY = b.OffsetY;
                            break;
                        }
                    }

                    int dx = (int)Math.Round(tx * LevelData.TileSize - camX);
                    int dy = (int)Math.Round(ty * LevelData.TileSize + bounceY);
                    g.DrawImageUnscaled(tbmp, dx, dy);
                }
            }

            // Coins
            int coinFrame = ((int)(_world.GlobalAnimTimer * 8f) % 4) + 1;
            Bitmap coinBmp = _assets.GetSprite("coin_" + coinFrame);
            if (coinBmp != null)
            {
                foreach (CoinEntity c in _world.Coins)
                {
                    if (!c.Alive) continue;
                    int dx = (int)Math.Round(c.X - camX);
                    if (dx < -16 || dx > GameWorld.ViewWidthPx + 16) continue;
                    g.DrawImageUnscaled(coinBmp, dx, (int)Math.Round(c.Y));
                }
            }

            // Coin popups
            if (coinBmp != null)
            {
                foreach (CoinPopup cp in _world.CoinPopups)
                {
                    g.DrawImageUnscaled(coinBmp, (int)Math.Round(cp.X - camX), (int)Math.Round(cp.Y));
                }
            }

            // Items
            foreach (ItemEntity item in _world.Items)
            {
                if (!item.Alive) continue;
                string sp = "mushroom";
                if (item.Kind == ItemKind.OneUp) sp = "mushroom_1up";
                else if (item.Kind == ItemKind.FireFlower) sp = "flower";
                else if (item.Kind == ItemKind.Star) sp = "star";

                Bitmap ibmp = _assets.GetSprite(sp);
                if (ibmp != null)
                {
                    g.DrawImageUnscaled(ibmp, (int)Math.Round(item.X - camX), (int)Math.Round(item.Y));
                }
            }

            // Enemies
            foreach (EnemyEntity e in _world.Enemies)
            {
                if (!e.Alive) continue;
                int dx = (int)Math.Round(e.X - camX);
                if (dx < -20 || dx > GameWorld.ViewWidthPx + 20) continue;

                string sp;
                bool flip = e.VX > 0f;
                if (e.Kind == EnemyKind.Goomba)
                {
                    sp = e.Squashed ? "goomba_flat" : ("goomba_" + (e.WalkFrame + 1));
                    flip = false;
                }
                else if (e.Kind == EnemyKind.Koopa)
                {
                    sp = "koopa_" + (e.WalkFrame + 1);
                }
                else
                {
                    sp = "koopa_shell";
                    flip = false;
                }

                Bitmap ebmp = _assets.GetSprite(sp, flip);
                if (ebmp != null)
                {
                    g.DrawImageUnscaled(ebmp, dx, (int)Math.Round(e.Y));
                }
            }

            // Fireballs with warm glow
            int fbFrame = ((int)(_world.GlobalAnimTimer * 14f) % 2) + 1;
            Bitmap fbBmp = _assets.GetSprite("fireball_" + fbFrame);
            if (fbBmp != null)
            {
                foreach (FireballEntity fb in _world.Fireballs)
                {
                    int fx = (int)Math.Round(fb.X - camX);
                    int fy = (int)Math.Round(fb.Y);
                    using (Brush glow = new SolidBrush(Color.FromArgb(90, 255, 160, 40)))
                    {
                        g.FillEllipse(glow, fx - 2, fy - 2, 12, 12);
                    }
                    g.DrawImageUnscaled(fbBmp, fx, fy);
                }
            }

            // Player
            DrawPlayer(g, camX);

            // Particles
            foreach (Particle p in _world.Particles)
            {
                using (Brush br = new SolidBrush(p.Color))
                {
                    g.FillRectangle(br, p.X - camX, p.Y, p.Size, p.Size);
                }
            }

            // Floating Texts
            foreach (FloatingText ft in _world.Texts)
            {
                int fx = (int)Math.Round(ft.X - camX);
                int fy = (int)Math.Round(ft.Y);
                DrawOutlinedText(g, ft.Text, _smallFont, ft.Color, fx, fy);
            }

            // HUD
            DrawHud(g);

            // World intro banner
            if (_world.Phase == GamePhase.Playing && _world.LevelBannerTimer > 0f)
            {
                using (Brush box = new SolidBrush(Color.FromArgb(165, 10, 14, 28)))
                {
                    g.FillRectangle(box, 68, 28, GameWorld.ViewWidthPx - 136, 30);
                }
                using (Pen border = new Pen(Color.Gold, 1f))
                {
                    g.DrawRectangle(border, 68, 28, GameWorld.ViewWidthPx - 136, 30);
                }
                DrawCenteredText(g, "WORLD " + lvl.WorldLabel, _subTitleFont, Color.Gold, 30);
                DrawCenteredText(g, lvl.Title, _smallFont, Color.White, 45);
            }

            // Overlay Screens
            if (_world.Phase == GamePhase.Title) DrawTitleOverlay(g);
            else if (_world.Phase == GamePhase.Paused) DrawCenterBanner(g, "PAUSED", "Press P or ESC to Resume");
            else if (_world.Phase == GamePhase.GameOver) DrawCenterBanner(g, "GAME OVER", "Press ENTER to Try Again");
            else if (_world.Phase == GamePhase.Victory) DrawVictoryOverlay(g);
        }

        private void DrawSkyAndParallax(Graphics g, LevelSpec lvl, float camX)
        {
            Rectangle skyRect = new Rectangle(0, 0, GameWorld.ViewWidthPx, GameWorld.ViewHeightPx);
            if (lvl.IsCavern)
            {
                using (LinearGradientBrush sky = new LinearGradientBrush(
                    skyRect,
                    Color.FromArgb(10, 12, 30),
                    Color.FromArgb(26, 34, 72),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(sky, skyRect);
                }

                // Distant cavern pillars & twinkling crystal dust
                float px = -(camX * 0.22f) % 80f;
                using (Brush pillar = new SolidBrush(Color.FromArgb(90, 20, 26, 56)))
                {
                    for (int x = (int)px - 80; x < GameWorld.ViewWidthPx + 80; x += 80)
                    {
                        g.FillRectangle(pillar, x + 12, 16, 18, 160);
                        g.FillRectangle(pillar, x + 52, 16, 12, 160);
                    }
                }
                for (int i = 0; i < 18; i++)
                {
                    int sx = (int)((i * 53 - camX * 0.15f) % GameWorld.ViewWidthPx + GameWorld.ViewWidthPx) % GameWorld.ViewWidthPx;
                    int sy = 26 + (i * 37) % 130;
                    bool bright = ((int)(_world.GlobalAnimTimer * 3f + i) % 3) == 0;
                    using (Brush dot = new SolidBrush(bright ? Color.FromArgb(160, 110, 210, 255) : Color.FromArgb(75, 180, 120, 255)))
                    {
                        g.FillRectangle(dot, sx, sy, 2, 2);
                    }
                }
            }
            else if (_world.CurrentLevelIndex == 2)
            {
                // Sunset fortress gradient
                using (LinearGradientBrush sky = new LinearGradientBrush(
                    skyRect,
                    Color.FromArgb(30, 16, 60),
                    Color.FromArgb(204, 96, 68),
                    LinearGradientMode.Vertical))
                {
                    ColorBlend blend = new ColorBlend(3);
                    blend.Colors = new Color[]
                    {
                        Color.FromArgb(28, 18, 56),
                        Color.FromArgb(116, 46, 98),
                        Color.FromArgb(228, 116, 68)
                    };
                    blend.Positions = new float[] { 0f, 0.58f, 1f };
                    sky.InterpolationColors = blend;
                    g.FillRectangle(sky, skyRect);
                }

                // Twilight stars
                for (int i = 0; i < 20; i++)
                {
                    int sx = (int)((i * 47 - camX * 0.10f) % GameWorld.ViewWidthPx + GameWorld.ViewWidthPx) % GameWorld.ViewWidthPx;
                    int sy = 20 + (i * 29) % 72;
                    int alpha = (((int)(_world.GlobalAnimTimer * 2.5f + i) % 2) == 0) ? 190 : 90;
                    using (Brush starBr = new SolidBrush(Color.FromArgb(alpha, 255, 240, 200)))
                    {
                        g.FillRectangle(starBr, sx, sy, 1, 1);
                    }
                }

                // Distant purple fortress silhouettes
                DrawParallaxRidge(g, camX * 0.25f, Color.FromArgb(74, 34, 72), Color.FromArgb(52, 22, 54));
            }
            else
            {
                // Crisp sunlit sky gradient
                using (LinearGradientBrush sky = new LinearGradientBrush(
                    skyRect,
                    Color.FromArgb(58, 124, 244),
                    Color.FromArgb(182, 226, 255),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(sky, skyRect);
                }

                // Warm distant rolling hills (parallax)
                DrawParallaxRidge(g, camX * 0.22f, Color.FromArgb(114, 186, 232), Color.FromArgb(88, 162, 112));
            }
        }

        private static void DrawParallaxRidge(Graphics g, float offset, Color farColor, Color midColor)
        {
            float baseShift = -(offset % 120f);
            using (Brush farBr = new SolidBrush(farColor))
            using (Brush midBr = new SolidBrush(midColor))
            {
                for (int x = (int)baseShift - 120; x < GameWorld.ViewWidthPx + 120; x += 120)
                {
                    g.FillEllipse(farBr, x - 10, 122, 95, 76);
                    g.FillEllipse(farBr, x + 55, 134, 85, 64);
                }
                float midShift = -((offset * 1.45f) % 100f);
                for (int x = (int)midShift - 100; x < GameWorld.ViewWidthPx + 100; x += 100)
                {
                    g.FillEllipse(midBr, x, 144, 76, 54);
                    g.FillEllipse(midBr, x + 48, 150, 68, 48);
                }
            }
        }

        private void DrawPlayer(Graphics g, float camX)
        {
            PlayerEntity p = _world.Player;
            if (p.InvulnTimer > 0f && ((int)(_world.GlobalAnimTimer * 20f) % 2 == 0))
            {
                return;
            }

            string prefix = "hero_";
            if (p.Power == PowerState.Big) prefix = "hero_big_";
            else if (p.Power == PowerState.Fire) prefix = "hero_fire_";

            // Rainbow flash during Starman
            if (p.StarTimer > 0f && ((int)(_world.GlobalAnimTimer * 18f) % 3 == 0))
            {
                prefix = "hero_fire_";
            }

            string pose = "idle";
            if (!p.OnGround && !p.Dead) pose = "jump";
            else if (Math.Abs(p.VX) > 10f) pose = (p.WalkFrame == 0) ? "walk1" : "walk2";

            Bitmap bmp = _assets.GetSprite(prefix + pose, !p.FacingRight);
            if (bmp != null)
            {
                int drawX = (int)Math.Round(p.X - camX - 2f);
                int drawY = (int)Math.Round(p.Y - (bmp.Height - p.Height));
                g.DrawImageUnscaled(bmp, drawX, drawY);
            }
        }

        private void DrawHud(Graphics g)
        {
            using (Brush bg = new SolidBrush(Color.FromArgb(155, 10, 14, 24)))
            {
                g.FillRectangle(bg, 0, 0, GameWorld.ViewWidthPx, 17);
            }

            DrawOutlinedText(g, "SCR " + _world.Score.ToString("D6"), _smallFont, Color.White, 5, 4);

            Bitmap miniCoin = _assets.GetSprite("coin_1");
            if (miniCoin != null)
            {
                g.DrawImage(miniCoin, 80, 3, 10, 10);
            }
            DrawOutlinedText(g, "x" + _world.CoinCount.ToString("D2"), _smallFont, Color.Gold, 91, 4);

            DrawOutlinedText(g, "W " + _world.Level.WorldLabel, _smallFont, Color.Cyan, 124, 4);
            DrawOutlinedText(g, "T " + ((int)Math.Ceiling(_world.TimeRemaining)).ToString("D3"), _smallFont,
                _world.TimeRemaining < 50 ? Color.OrangeRed : Color.White, 172, 4);

            Bitmap heart = _assets.GetSprite("heart");
            if (heart != null)
            {
                g.DrawImage(heart, 224, 3, 10, 10);
            }
            DrawOutlinedText(g, "x" + _world.Lives, _smallFont, Color.White, 236, 4);

            string pwr = _world.Player.Power == PowerState.Fire ? "FIRE" :
                         (_world.Player.Power == PowerState.Big ? "BIG" : "SML");
            Color pwrColor = _world.Player.Power == PowerState.Fire ? Color.Orange :
                             (_world.Player.Power == PowerState.Big ? Color.LightGreen : Color.Silver);
            DrawOutlinedText(g, pwr, _smallFont, pwrColor, 264, 4);

            if (_assets.Audio.IsMuted)
            {
                DrawOutlinedText(g, "MUTE", _smallFont, Color.Red, 292, 4);
            }
        }

        private void DrawTitleOverlay(Graphics g)
        {
            using (Brush dim = new SolidBrush(Color.FromArgb(175, 12, 16, 32)))
            {
                g.FillRectangle(dim, 16, 24, GameWorld.ViewWidthPx - 32, GameWorld.ViewHeightPx - 42);
            }
            using (Pen border = new Pen(Color.Gold, 2f))
            {
                g.DrawRectangle(border, 16, 24, GameWorld.ViewWidthPx - 32, GameWorld.ViewHeightPx - 42);
            }

            DrawCenteredText(g, "SUPER PLUMBER BROS.", _titleFont, Color.Gold, 36);
            DrawCenteredText(g, "3 WORLDS  -  8-BIT CHIPTUNE", _smallFont, Color.LightSkyBlue, 60);

            DrawCenteredText(g, "A / D or ARROWS : Move", _smallFont, Color.White, 84);
            DrawCenteredText(g, "SPACE / W / UP  : Jump (Hold=High)", _smallFont, Color.White, 97);
            DrawCenteredText(g, "SHIFT / Z       : Sprint & Fire", _smallFont, Color.White, 110);
            DrawCenteredText(g, "P Pause   M Mute   R Restart", _smallFont, Color.LightGray, 123);

            string prompt = (((int)(_world.GlobalAnimTimer * 2.5f) % 2) == 0)
                ? "PRESS ENTER OR SPACE TO START"
                : ">> PRESS ENTER OR 1 / 2 / 3 <<";
            DrawCenteredText(g, prompt, _subTitleFont, Color.LimeGreen, 148);
            DrawCenteredText(g, "[1] Meadows  [2] Cavern  [3] Fortress", _smallFont, Color.Khaki, 170);
        }

        private void DrawVictoryOverlay(Graphics g)
        {
            using (Brush dim = new SolidBrush(Color.FromArgb(180, 12, 20, 36)))
            {
                g.FillRectangle(dim, 34, 48, GameWorld.ViewWidthPx - 68, 110);
            }
            using (Pen border = new Pen(Color.Gold, 2f))
            {
                g.DrawRectangle(border, 34, 48, GameWorld.ViewWidthPx - 68, 110);
            }
            DrawCenteredText(g, "QUEST COMPLETE!", _titleFont, Color.Gold, 62);
            DrawCenteredText(g, "FINAL SCORE: " + _world.Score, _subTitleFont, Color.White, 94);
            DrawCenteredText(g, "COINS: " + _world.CoinCount + "   LIVES: " + _world.Lives, _smallFont, Color.LightGreen, 114);
            DrawCenteredText(g, "Press ENTER to Play Again", _smallFont, Color.Khaki, 134);
        }

        private void DrawCenterBanner(Graphics g, string title, string subtitle)
        {
            using (Brush dim = new SolidBrush(Color.FromArgb(180, 10, 12, 24)))
            {
                g.FillRectangle(dim, 50, 68, GameWorld.ViewWidthPx - 100, 70);
            }
            using (Pen border = new Pen(Color.White, 1.5f))
            {
                g.DrawRectangle(border, 50, 68, GameWorld.ViewWidthPx - 100, 70);
            }
            DrawCenteredText(g, title, _titleFont, Color.Gold, 80);
            DrawCenteredText(g, subtitle, _smallFont, Color.White, 112);
        }

        private void DrawCenteredText(Graphics g, string text, Font font, Color color, int y)
        {
            SizeF sz = g.MeasureString(text, font);
            int x = (int)Math.Round((GameWorld.ViewWidthPx - sz.Width) * 0.5f);
            DrawOutlinedText(g, text, font, color, x, y);
        }

        private static void DrawOutlinedText(Graphics g, string text, Font font, Color color, int x, int y)
        {
            using (Brush black = new SolidBrush(Color.FromArgb(220, 12, 12, 18)))
            using (Brush fg = new SolidBrush(color))
            {
                g.DrawString(text, font, black, x + 1, y + 1);
                g.DrawString(text, font, fg, x, y);
            }
        }

        private static string GetTileSpriteName(TileKind tk, int qFrame)
        {
            switch (tk)
            {
                case TileKind.Ground: return "tile_ground";
                case TileKind.Dirt: return "tile_dirt";
                case TileKind.Cavern: return "tile_cavern";
                case TileKind.Brick: return "tile_brick";
                case TileKind.Hard: return "tile_hard";
                case TileKind.QuestionCoin:
                case TileKind.QuestionPowerup:
                case TileKind.Question1Up:
                case TileKind.QuestionStar:
                    return "tile_q" + qFrame;
                case TileKind.UsedBlock: return "tile_empty";
                case TileKind.PipeTL: return "pipe_tl";
                case TileKind.PipeTR: return "pipe_tr";
                case TileKind.PipeBL: return "pipe_bl";
                case TileKind.PipeBR: return "pipe_br";
                default: return null;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_frameTimer != null)
                {
                    _frameTimer.Stop();
                    _frameTimer.Dispose();
                }
                if (_backGfx != null) _backGfx.Dispose();
                if (_backBuffer != null) _backBuffer.Dispose();
                _hudFont.Dispose();
                _smallFont.Dispose();
                _titleFont.Dispose();
                _subTitleFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
