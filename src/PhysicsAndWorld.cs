using System;
using System.Collections.Generic;
using System.Drawing;

namespace SuperMarioClone
{
    public sealed class InputState
    {
        public bool Left;
        public bool Right;
        public bool JumpHeld;
        public bool JumpJustPressed;
        public bool RunHeld;
        public bool FireJustPressed;
    }

    public sealed class GameWorld
    {
        public const int ViewWidthPx = 320;   // 20 tiles * 16px
        public const int ViewHeightPx = 208;  // 13 tiles * 16px
        public const int RenderScale = 3;     // 960 x 624 window

        private readonly AssetManager _assets;
        private readonly Random _rng = new Random(1337);

        public int CurrentLevelIndex { get; private set; }
        public LevelSpec Level { get; private set; }
        public GamePhase Phase { get; set; }

        public PlayerEntity Player { get; private set; }
        public List<EnemyEntity> Enemies { get; private set; }
        public List<ItemEntity> Items { get; private set; }
        public List<CoinEntity> Coins { get; private set; }
        public List<FireballEntity> Fireballs { get; private set; }
        public List<BlockBounce> Bounces { get; private set; }
        public List<CoinPopup> CoinPopups { get; private set; }
        public List<Particle> Particles { get; private set; }
        public List<FloatingText> Texts { get; private set; }

        public float CameraX { get; private set; }
        public int Score { get; private set; }
        public int CoinCount { get; private set; }
        public int Lives { get; private set; }
        public float TimeRemaining { get; private set; }
        public float GlobalAnimTimer { get; private set; }
        public float LevelBannerTimer { get; private set; }

        // Flagpole clear animation state
        private float _flagY;
        private float _clearTimer;
        private int _clearSubStage; // 0 = sliding down pole, 1 = walking to castle, 2 = tally wait

        public float FlagY
        {
            get { return _flagY; }
        }

        public GameWorld(AssetManager assets)
        {
            _assets = assets;
            Enemies = new List<EnemyEntity>();
            Items = new List<ItemEntity>();
            Coins = new List<CoinEntity>();
            Fireballs = new List<FireballEntity>();
            Bounces = new List<BlockBounce>();
            CoinPopups = new List<CoinPopup>();
            Particles = new List<Particle>();
            Texts = new List<FloatingText>();
            Phase = GamePhase.Title;
            ResetNewGame(0);
            Phase = GamePhase.Title;
        }

        public void ResetNewGame(int startLevelIndex)
        {
            Score = 0;
            CoinCount = 0;
            Lives = 3;
            CurrentLevelIndex = Math.Max(0, Math.Min(LevelData.LevelCount - 1, startLevelIndex));
            LoadCurrentLevel(PowerState.Small);
            Phase = GamePhase.Playing;
            _assets.Audio.PlayBgm(Level.BgmName);
        }

        public void LoadCurrentLevel(PowerState preservePower)
        {
            Level = LevelData.LoadLevel(CurrentLevelIndex);
            Player = new PlayerEntity
            {
                X = Level.SpawnTileX * LevelData.TileSize,
                Y = Level.SpawnTileY * LevelData.TileSize - (preservePower == PowerState.Small ? 0f : 9f),
                Power = preservePower
            };

            Enemies.Clear();
            foreach (EnemyEntity e in Level.InitialEnemies)
            {
                Enemies.Add(new EnemyEntity
                {
                    Kind = e.Kind,
                    X = e.X,
                    Y = e.Y,
                    VX = e.VX
                });
            }

            Coins.Clear();
            foreach (CoinEntity c in Level.InitialCoins)
            {
                Coins.Add(new CoinEntity { X = c.X, Y = c.Y });
            }

            Items.Clear();
            Fireballs.Clear();
            Bounces.Clear();
            CoinPopups.Clear();
            Particles.Clear();
            Texts.Clear();

            CameraX = 0f;
            TimeRemaining = Level.TimeLimit;
            LevelBannerTimer = 2.2f;
            _flagY = Level.FlagTopTileY * LevelData.TileSize + 8f;
            _clearTimer = 0f;
            _clearSubStage = 0;
        }

        public void Update(float dt, InputState input)
        {
            GlobalAnimTimer += dt;

            if (Phase == GamePhase.Title || Phase == GamePhase.Paused ||
                Phase == GamePhase.GameOver || Phase == GamePhase.Victory)
            {
                return;
            }

            if (Phase == GamePhase.DeadDelay)
            {
                Player.DeathTimer += dt;
                Player.VY += 520f * dt;
                Player.Y += Player.VY * dt;
                UpdateVisualEffects(dt);

                if (Player.DeathTimer >= 1.85f)
                {
                    Lives--;
                    if (Lives <= 0)
                    {
                        Phase = GamePhase.GameOver;
                        _assets.Audio.StopBgm();
                        _assets.Audio.PlaySfx("sfx_gameover");
                    }
                    else
                    {
                        LoadCurrentLevel(PowerState.Small);
                        Phase = GamePhase.Playing;
                        _assets.Audio.PlayBgm(Level.BgmName);
                    }
                }
                return;
            }

            if (Phase == GamePhase.LevelClear)
            {
                UpdateLevelClear(dt);
                UpdateVisualEffects(dt);
                return;
            }

            // Playing phase
            if (LevelBannerTimer > 0f) LevelBannerTimer = Math.Max(0f, LevelBannerTimer - dt);
            TimeRemaining -= dt;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                KillPlayer();
                return;
            }

            UpdatePlayer(dt, input);
            UpdateItems(dt);
            UpdateEnemies(dt);
            UpdateFireballs(dt);
            UpdateCoins();
            UpdateVisualEffects(dt);
            UpdateCamera();
            CheckFlagpole();
        }

        private void UpdateLevelClear(float dt)
        {
            float poleBottomY = (Level.FlagBottomTileY + 1) * LevelData.TileSize - Player.Height;
            float flagBottomY = Level.FlagBottomTileY * LevelData.TileSize;

            if (_clearSubStage == 0)
            {
                bool doneSlide = true;
                if (Player.Y < poleBottomY)
                {
                    Player.Y = Math.Min(poleBottomY, Player.Y + 115f * dt);
                    doneSlide = false;
                }
                if (_flagY < flagBottomY)
                {
                    _flagY = Math.Min(flagBottomY, _flagY + 115f * dt);
                    doneSlide = false;
                }
                if (doneSlide)
                {
                    _clearSubStage = 1;
                    Player.FacingRight = true;
                }
            }
            else if (_clearSubStage == 1)
            {
                float castleDoorX = (Level.CastleTileX + 1.5f) * LevelData.TileSize;
                Player.VX = 62f;
                Player.X += Player.VX * dt;
                Player.AnimTimer += dt;
                if (Player.AnimTimer >= 0.12f)
                {
                    Player.AnimTimer = 0f;
                    Player.WalkFrame = 1 - Player.WalkFrame;
                }
                if (Player.X >= castleDoorX)
                {
                    _clearSubStage = 2;
                    _clearTimer = 0f;
                    int timeBonus = (int)TimeRemaining * 10;
                    if (timeBonus > 0)
                    {
                        Score += timeBonus;
                        AddText(Player.X, Player.Y - 12, "TIME +" + timeBonus, Color.Gold);
                    }
                }
            }
            else
            {
                _clearTimer += dt;
                if (_clearTimer >= 1.5f)
                {
                    if (CurrentLevelIndex + 1 < LevelData.LevelCount)
                    {
                        CurrentLevelIndex++;
                        LoadCurrentLevel(Player.Power);
                        Phase = GamePhase.Playing;
                        _assets.Audio.PlayBgm(Level.BgmName);
                    }
                    else
                    {
                        Phase = GamePhase.Victory;
                        _assets.Audio.StopBgm();
                    }
                }
            }
        }

        private void UpdatePlayer(float dt, InputState input)
        {
            if (Player.InvulnTimer > 0f) Player.InvulnTimer = Math.Max(0f, Player.InvulnTimer - dt);
            if (Player.StarTimer > 0f) Player.StarTimer = Math.Max(0f, Player.StarTimer - dt);
            if (Player.FireCooldown > 0f) Player.FireCooldown = Math.Max(0f, Player.FireCooldown - dt);

            float maxSpeed = input.RunHeld ? 158f : 112f;
            float accel = Player.OnGround ? 540f : 360f;
            float friction = Player.OnGround ? 620f : 140f;

            if (input.Left && !input.Right)
            {
                if (Player.VX > 0f && Player.OnGround) Player.VX -= friction * 1.5f * dt;
                else Player.VX -= accel * dt;
                if (Player.VX < -maxSpeed) Player.VX = -maxSpeed;
                Player.FacingRight = false;
            }
            else if (input.Right && !input.Left)
            {
                if (Player.VX < 0f && Player.OnGround) Player.VX += friction * 1.5f * dt;
                else Player.VX += accel * dt;
                if (Player.VX > maxSpeed) Player.VX = maxSpeed;
                Player.FacingRight = true;
            }
            else
            {
                if (Math.Abs(Player.VX) <= friction * dt) Player.VX = 0f;
                else Player.VX -= Math.Sign(Player.VX) * friction * dt;
            }

            if (Player.OnGround)
            {
                Player.CoyoteTimer = 0.10f;
                Player.StompCombo = 0;
            }
            else
            {
                Player.CoyoteTimer = Math.Max(0f, Player.CoyoteTimer - dt);
            }

            if (input.JumpJustPressed) Player.JumpBufferTimer = 0.12f;
            else Player.JumpBufferTimer = Math.Max(0f, Player.JumpBufferTimer - dt);

            if (Player.JumpBufferTimer > 0f && Player.CoyoteTimer > 0f)
            {
                float speedBonus = Math.Abs(Player.VX) > 110f ? 20f : 0f;
                Player.VY = -(355f + speedBonus);
                Player.OnGround = false;
                Player.CoyoteTimer = 0f;
                Player.JumpBufferTimer = 0f;
                _assets.Audio.PlaySfx("sfx_jump");
                SpawnDust(Player.X + Player.Width * 0.5f, Player.Y + Player.Height);
            }

            // Variable jump height (short hop when releasing early)
            if (!input.JumpHeld && Player.VY < -115f)
            {
                Player.VY += 1550f * dt;
            }

            // Fireball shooting
            if (Player.Power == PowerState.Fire && input.FireJustPressed && Player.FireCooldown <= 0f && Fireballs.Count < 3)
            {
                Player.FireCooldown = 0.22f;
                Fireballs.Add(new FireballEntity
                {
                    X = Player.FacingRight ? Player.X + Player.Width : Player.X - 6f,
                    Y = Player.Y + 8f,
                    VX = Player.FacingRight ? 235f : -235f,
                    VY = 20f
                });
                _assets.Audio.PlaySfx("sfx_fireball");
            }

            // Gravity
            Player.VY = Math.Min(400f, Player.VY + 760f * dt);

            // Move & collide X
            MovePlayerX(dt);
            // Move & collide Y
            MovePlayerY(dt);

            // Walk animation
            if (Player.OnGround && Math.Abs(Player.VX) > 12f)
            {
                Player.AnimTimer += dt * (Math.Abs(Player.VX) / 85f);
                if (Player.AnimTimer >= 0.12f)
                {
                    Player.AnimTimer = 0f;
                    Player.WalkFrame = 1 - Player.WalkFrame;
                }
            }
            else
            {
                Player.WalkFrame = 0;
            }

            // Pit death
            if (Player.Y > Level.Height * LevelData.TileSize + 18f)
            {
                KillPlayer();
            }
        }

        private void MovePlayerX(float dt)
        {
            Player.X += Player.VX * dt;
            if (Player.X < CameraX)
            {
                Player.X = CameraX;
                if (Player.VX < 0f) Player.VX = 0f;
            }
            float maxWorldX = Level.Width * LevelData.TileSize - Player.Width;
            if (Player.X > maxWorldX)
            {
                Player.X = maxWorldX;
                if (Player.VX > 0f) Player.VX = 0f;
            }

            int top = (int)Math.Floor((Player.Y + 1f) / LevelData.TileSize);
            int bottom = (int)Math.Floor((Player.Y + Player.Height - 1f) / LevelData.TileSize);

            if (Player.VX > 0f)
            {
                int rightTile = (int)Math.Floor((Player.X + Player.Width) / LevelData.TileSize);
                for (int ty = top; ty <= bottom; ty++)
                {
                    if (IsSolidAt(rightTile, ty))
                    {
                        Player.X = rightTile * LevelData.TileSize - Player.Width - 0.01f;
                        Player.VX = 0f;
                        break;
                    }
                }
            }
            else if (Player.VX < 0f)
            {
                int leftTile = (int)Math.Floor(Player.X / LevelData.TileSize);
                for (int ty = top; ty <= bottom; ty++)
                {
                    if (IsSolidAt(leftTile, ty))
                    {
                        Player.X = (leftTile + 1) * LevelData.TileSize + 0.01f;
                        Player.VX = 0f;
                        break;
                    }
                }
            }
        }

        private void MovePlayerY(float dt)
        {
            Player.Y += Player.VY * dt;
            Player.OnGround = false;

            int left = (int)Math.Floor((Player.X + 1f) / LevelData.TileSize);
            int right = (int)Math.Floor((Player.X + Player.Width - 1f) / LevelData.TileSize);

            if (Player.VY >= 0f)
            {
                int bottomTile = (int)Math.Floor((Player.Y + Player.Height) / LevelData.TileSize);
                for (int tx = left; tx <= right; tx++)
                {
                    if (IsSolidAt(tx, bottomTile))
                    {
                        Player.Y = bottomTile * LevelData.TileSize - Player.Height;
                        Player.VY = 0f;
                        Player.OnGround = true;
                        break;
                    }
                }
            }
            else
            {
                int topTile = (int)Math.Floor(Player.Y / LevelData.TileSize);
                bool hitLeft = IsSolidAt(left, topTile);
                bool hitRight = IsSolidAt(right, topTile);

                if (hitLeft || hitRight)
                {
                    // Corner-bump nudge forgiveness
                    if (hitLeft && !hitRight && (left + 1) * LevelData.TileSize - Player.X <= 4.5f)
                    {
                        Player.X = (left + 1) * LevelData.TileSize + 0.01f;
                        return;
                    }
                    if (hitRight && !hitLeft && (Player.X + Player.Width) - right * LevelData.TileSize <= 4.5f)
                    {
                        Player.X = right * LevelData.TileSize - Player.Width - 0.01f;
                        return;
                    }

                    Player.Y = (topTile + 1) * LevelData.TileSize + 0.01f;
                    Player.VY = 0f;

                    int centerTile = (int)Math.Floor((Player.X + Player.Width * 0.5f) / LevelData.TileSize);
                    int targetX = IsSolidAt(centerTile, topTile) ? centerTile : (hitLeft ? left : right);
                    HitBlockFromBelow(targetX, topTile);
                }
            }
        }

        private void HitBlockFromBelow(int tx, int ty)
        {
            if (tx < 0 || tx >= Level.Width || ty < 0 || ty >= Level.Height) return;
            TileKind kind = Level.Tiles[tx, ty];

            // Collect any coin resting directly above this block
            float blockTopY = ty * LevelData.TileSize;
            float blockLeftX = tx * LevelData.TileSize;
            foreach (CoinEntity c in Coins)
            {
                if (c.Alive && Math.Abs(c.X - blockLeftX) < 12f && Math.Abs((c.Y + LevelData.TileSize) - blockTopY) < 6f)
                {
                    CollectCoin(c);
                }
            }

            // Knock enemies standing on top of the bumped block
            foreach (EnemyEntity e in Enemies)
            {
                if (!e.Alive) continue;
                if (e.X + e.Width > blockLeftX && e.X < blockLeftX + LevelData.TileSize &&
                    Math.Abs((e.Y + e.Height) - blockTopY) <= 4f)
                {
                    DefeatEnemyLaunch(e, 200);
                }
            }

            switch (kind)
            {
                case TileKind.QuestionCoin:
                    Level.Tiles[tx, ty] = TileKind.UsedBlock;
                    AddBounce(tx, ty);
                    AddCoin(1);
                    AddScore(100, blockLeftX + 8, blockTopY - 8);
                    CoinPopups.Add(new CoinPopup
                    {
                        X = blockLeftX,
                        Y = blockTopY - 12,
                        VY = -165f,
                        Life = 0.45f
                    });
                    _assets.Audio.PlaySfx("sfx_coin");
                    break;

                case TileKind.QuestionPowerup:
                    Level.Tiles[tx, ty] = TileKind.UsedBlock;
                    AddBounce(tx, ty);
                    SpawnPowerup(tx, ty, Player.Power == PowerState.Small ? ItemKind.Mushroom : ItemKind.FireFlower);
                    _assets.Audio.PlaySfx("sfx_powerup", 0.55f);
                    break;

                case TileKind.Question1Up:
                    Level.Tiles[tx, ty] = TileKind.UsedBlock;
                    AddBounce(tx, ty);
                    SpawnPowerup(tx, ty, ItemKind.OneUp);
                    _assets.Audio.PlaySfx("sfx_powerup", 0.55f);
                    break;

                case TileKind.QuestionStar:
                    Level.Tiles[tx, ty] = TileKind.UsedBlock;
                    AddBounce(tx, ty);
                    SpawnPowerup(tx, ty, ItemKind.Star);
                    _assets.Audio.PlaySfx("sfx_powerup", 0.55f);
                    break;

                case TileKind.Brick:
                    if (Player.Power != PowerState.Small)
                    {
                        Level.Tiles[tx, ty] = TileKind.Empty;
                        Score += 50;
                        SpawnBrickBreak(tx, ty);
                        _assets.Audio.PlaySfx("sfx_brick");
                    }
                    else
                    {
                        AddBounce(tx, ty);
                        _assets.Audio.PlaySfx("sfx_bump");
                    }
                    break;

                default:
                    _assets.Audio.PlaySfx("sfx_bump");
                    break;
            }
        }

        private void SpawnPowerup(int tx, int ty, ItemKind kind)
        {
            Items.Add(new ItemEntity
            {
                Kind = kind,
                X = tx * LevelData.TileSize + 1f,
                Y = ty * LevelData.TileSize,
                VX = (kind == ItemKind.FireFlower) ? 0f : 56f,
                VY = 0f,
                EmergeRemaining = LevelData.TileSize
            });
        }

        private void UpdateItems(float dt)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                ItemEntity item = Items[i];
                if (!item.Alive)
                {
                    Items.RemoveAt(i);
                    continue;
                }

                if (item.EmergeRemaining > 0f)
                {
                    float step = Math.Min(item.EmergeRemaining, 42f * dt);
                    item.Y -= step;
                    item.EmergeRemaining -= step;
                    continue;
                }

                if (item.Kind != ItemKind.FireFlower)
                {
                    item.VY = Math.Min(320f, item.VY + 640f * dt);

                    // Horizontal move
                    item.X += item.VX * dt;
                    int top = (int)Math.Floor((item.Y + 1f) / LevelData.TileSize);
                    int bottom = (int)Math.Floor((item.Y + item.Height - 1f) / LevelData.TileSize);
                    if (item.VX > 0f)
                    {
                        int rt = (int)Math.Floor((item.X + item.Width) / LevelData.TileSize);
                        for (int ty = top; ty <= bottom; ty++)
                        {
                            if (IsSolidAt(rt, ty))
                            {
                                item.X = rt * LevelData.TileSize - item.Width - 0.01f;
                                item.VX = -item.VX;
                                break;
                            }
                        }
                    }
                    else if (item.VX < 0f)
                    {
                        int lt = (int)Math.Floor(item.X / LevelData.TileSize);
                        for (int ty = top; ty <= bottom; ty++)
                        {
                            if (IsSolidAt(lt, ty))
                            {
                                item.X = (lt + 1) * LevelData.TileSize + 0.01f;
                                item.VX = -item.VX;
                                break;
                            }
                        }
                    }

                    // Vertical move
                    item.Y += item.VY * dt;
                    int left = (int)Math.Floor((item.X + 1f) / LevelData.TileSize);
                    int right = (int)Math.Floor((item.X + item.Width - 1f) / LevelData.TileSize);
                    if (item.VY >= 0f)
                    {
                        int bt = (int)Math.Floor((item.Y + item.Height) / LevelData.TileSize);
                        for (int tx = left; tx <= right; tx++)
                        {
                            if (IsSolidAt(tx, bt))
                            {
                                item.Y = bt * LevelData.TileSize - item.Height;
                                item.VY = (item.Kind == ItemKind.Star) ? -210f : 0f;
                                break;
                            }
                        }
                    }
                    else
                    {
                        int tt = (int)Math.Floor(item.Y / LevelData.TileSize);
                        for (int tx = left; tx <= right; tx++)
                        {
                            if (IsSolidAt(tx, tt))
                            {
                                item.Y = (tt + 1) * LevelData.TileSize;
                                item.VY = 0f;
                                break;
                            }
                        }
                    }
                }

                if (item.Y > Level.Height * LevelData.TileSize + 32f)
                {
                    item.Alive = false;
                    continue;
                }

                if (Overlaps(Player.X, Player.Y, Player.Width, Player.Height, item.X, item.Y, item.Width, item.Height))
                {
                    item.Alive = false;
                    ApplyItem(item);
                }
            }
        }

        private void ApplyItem(ItemEntity item)
        {
            switch (item.Kind)
            {
                case ItemKind.Mushroom:
                    if (Player.Power == PowerState.Small)
                    {
                        Player.Y -= 9f;
                        Player.Power = PowerState.Big;
                    }
                    AddScore(1000, item.X, item.Y);
                    _assets.Audio.PlaySfx("sfx_powerup");
                    break;

                case ItemKind.FireFlower:
                    if (Player.Power == PowerState.Small)
                    {
                        Player.Y -= 9f;
                    }
                    Player.Power = PowerState.Fire;
                    AddScore(1000, item.X, item.Y);
                    _assets.Audio.PlaySfx("sfx_powerup");
                    break;

                case ItemKind.OneUp:
                    Lives++;
                    AddText(item.X, item.Y - 6, "1UP!", Color.LimeGreen);
                    _assets.Audio.PlaySfx("sfx_1up");
                    break;

                case ItemKind.Star:
                    Player.StarTimer = 9.0f;
                    AddScore(1000, item.X, item.Y);
                    _assets.Audio.PlaySfx("sfx_powerup");
                    break;
            }
        }

        private void UpdateEnemies(float dt)
        {
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                EnemyEntity e = Enemies[i];
                if (!e.Alive)
                {
                    Enemies.RemoveAt(i);
                    continue;
                }

                if (!e.Activated)
                {
                    if (e.X < CameraX + ViewWidthPx + 48f)
                    {
                        e.Activated = true;
                    }
                    else
                    {
                        continue;
                    }
                }

                if (e.Squashed)
                {
                    e.SquashedTimer -= dt;
                    if (e.SquashedTimer <= 0f) e.Alive = false;
                    continue;
                }

                if (e.ShellCooldown > 0f) e.ShellCooldown = Math.Max(0f, e.ShellCooldown - dt);

                e.AnimTimer += dt;
                if (e.AnimTimer >= 0.18f)
                {
                    e.AnimTimer = 0f;
                    e.WalkFrame = 1 - e.WalkFrame;
                }

                e.VY = Math.Min(340f, e.VY + 650f * dt);

                // Move X
                e.X += e.VX * dt;
                if (e.X < 0f)
                {
                    e.X = 0f;
                    e.VX = Math.Abs(e.VX);
                }

                int top = (int)Math.Floor((e.Y + 1f) / LevelData.TileSize);
                int bottom = (int)Math.Floor((e.Y + e.Height - 1f) / LevelData.TileSize);
                if (e.VX > 0f)
                {
                    int rt = (int)Math.Floor((e.X + e.Width) / LevelData.TileSize);
                    for (int ty = top; ty <= bottom; ty++)
                    {
                        if (IsSolidAt(rt, ty))
                        {
                            e.X = rt * LevelData.TileSize - e.Width - 0.01f;
                            e.VX = -e.VX;
                            if (e.Kind == EnemyKind.ShellMoving) _assets.Audio.PlaySfx("sfx_bump", 0.45f);
                            break;
                        }
                    }
                }
                else if (e.VX < 0f)
                {
                    int lt = (int)Math.Floor(e.X / LevelData.TileSize);
                    for (int ty = top; ty <= bottom; ty++)
                    {
                        if (IsSolidAt(lt, ty))
                        {
                            e.X = (lt + 1) * LevelData.TileSize + 0.01f;
                            e.VX = -e.VX;
                            if (e.Kind == EnemyKind.ShellMoving) _assets.Audio.PlaySfx("sfx_bump", 0.45f);
                            break;
                        }
                    }
                }

                // Move Y
                e.Y += e.VY * dt;
                int left = (int)Math.Floor((e.X + 1f) / LevelData.TileSize);
                int right = (int)Math.Floor((e.X + e.Width - 1f) / LevelData.TileSize);
                if (e.VY >= 0f)
                {
                    int bt = (int)Math.Floor((e.Y + e.Height) / LevelData.TileSize);
                    for (int tx = left; tx <= right; tx++)
                    {
                        if (IsSolidAt(tx, bt))
                        {
                            e.Y = bt * LevelData.TileSize - e.Height;
                            e.VY = 0f;
                            break;
                        }
                    }
                }

                if (e.Y > Level.Height * LevelData.TileSize + 32f)
                {
                    e.Alive = false;
                    continue;
                }

                // Moving shell bowls down other enemies
                if (e.Kind == EnemyKind.ShellMoving)
                {
                    for (int j = 0; j < Enemies.Count; j++)
                    {
                        if (i == j) continue;
                        EnemyEntity other = Enemies[j];
                        if (!other.Alive || other.Squashed) continue;
                        if (Overlaps(e.X, e.Y, e.Width, e.Height, other.X, other.Y, other.Width, other.Height))
                        {
                            DefeatEnemyLaunch(other, 400);
                        }
                    }
                }

                // Enemy vs Enemy turn-around
                if (e.Kind == EnemyKind.Goomba || e.Kind == EnemyKind.Koopa)
                {
                    for (int j = i + 1; j < Enemies.Count; j++)
                    {
                        EnemyEntity other = Enemies[j];
                        if (!other.Alive || other.Squashed || other.Kind == EnemyKind.ShellMoving) continue;
                        if (Overlaps(e.X, e.Y, e.Width, e.Height, other.X, other.Y, other.Width, other.Height))
                        {
                            if (e.X < other.X)
                            {
                                e.VX = -Math.Abs(e.VX);
                                other.VX = Math.Abs(other.VX);
                            }
                            else
                            {
                                e.VX = Math.Abs(e.VX);
                                other.VX = -Math.Abs(other.VX);
                            }
                        }
                    }
                }

                // Player vs Enemy interaction
                if (Overlaps(Player.X, Player.Y, Player.Width, Player.Height, e.X, e.Y, e.Width, e.Height))
                {
                    HandlePlayerEnemyCollision(e);
                }
            }
        }

        private void HandlePlayerEnemyCollision(EnemyEntity e)
        {
            if (Player.StarTimer > 0f)
            {
                DefeatEnemyLaunch(e, 400);
                return;
            }

            if (e.Kind == EnemyKind.ShellIdle)
            {
                // Kick shell away from player
                bool kickRight = (Player.X + Player.Width * 0.5f) < (e.X + e.Width * 0.5f);
                e.Kind = EnemyKind.ShellMoving;
                e.VX = kickRight ? 185f : -185f;
                e.ShellCooldown = 0.22f;
                _assets.Audio.PlaySfx("sfx_stomp");
                AddScore(400, e.X, e.Y);
                return;
            }

            bool isStomp = Player.VY > 0f && (Player.Y + Player.Height - Player.VY * 0.04f) <= (e.Y + e.Height * 0.58f);
            if (isStomp)
            {
                Player.VY = -225f;
                Player.OnGround = false;
                Player.StompCombo++;
                int pts = GetComboScore(Player.StompCombo);
                _assets.Audio.PlaySfx("sfx_stomp");

                if (e.Kind == EnemyKind.Goomba)
                {
                    e.Squashed = true;
                    e.SquashedTimer = 0.35f;
                    e.VX = 0f;
                    AddScore(pts, e.X, e.Y);
                }
                else if (e.Kind == EnemyKind.Koopa)
                {
                    e.Kind = EnemyKind.ShellIdle;
                    e.Y += 2f;
                    e.VX = 0f;
                    e.ShellCooldown = 0.20f;
                    AddScore(pts, e.X, e.Y);
                }
                else if (e.Kind == EnemyKind.ShellMoving)
                {
                    e.Kind = EnemyKind.ShellIdle;
                    e.VX = 0f;
                    e.ShellCooldown = 0.20f;
                    AddScore(pts, e.X, e.Y);
                }
                return;
            }

            if (e.Kind == EnemyKind.ShellMoving && e.ShellCooldown > 0f)
            {
                return;
            }

            DamagePlayer();
        }

        private void DefeatEnemyLaunch(EnemyEntity e, int points)
        {
            e.Alive = false;
            AddScore(points, e.X, e.Y);
            _assets.Audio.PlaySfx("sfx_stomp");
            for (int k = 0; k < 6; k++)
            {
                Particles.Add(new Particle
                {
                    X = e.X + 7f,
                    Y = e.Y + 7f,
                    VX = (float)(_rng.NextDouble() * 120.0 - 60.0),
                    VY = -(float)(_rng.NextDouble() * 140.0 + 40.0),
                    Size = 3f,
                    Color = Color.SandyBrown,
                    Life = 0.45f,
                    MaxLife = 0.45f
                });
            }
        }

        private void DamagePlayer()
        {
            if (Player.InvulnTimer > 0f || Player.Dead) return;

            if (Player.Power != PowerState.Small)
            {
                Player.Power = PowerState.Small;
                Player.Y += 9f;
                Player.InvulnTimer = 2.0f;
                _assets.Audio.PlaySfx("sfx_hurt");
                AddText(Player.X, Player.Y - 8, "OUCH!", Color.OrangeRed);
            }
            else
            {
                KillPlayer();
            }
        }

        private void KillPlayer()
        {
            if (Player.Dead) return;
            Player.Dead = true;
            Player.DeathTimer = 0f;
            Player.VX = 0f;
            Player.VY = -230f;
            Phase = GamePhase.DeadDelay;
            _assets.Audio.StopBgm();
            _assets.Audio.PlaySfx("sfx_hurt");
        }

        private void UpdateFireballs(float dt)
        {
            for (int i = Fireballs.Count - 1; i >= 0; i--)
            {
                FireballEntity fb = Fireballs[i];
                if (!fb.Alive)
                {
                    Fireballs.RemoveAt(i);
                    continue;
                }

                fb.AnimTimer += dt;
                fb.VY = Math.Min(260f, fb.VY + 640f * dt);

                fb.X += fb.VX * dt;
                int tx = (int)Math.Floor((fb.X + (fb.VX > 0 ? 7f : 0f)) / LevelData.TileSize);
                int tyMid = (int)Math.Floor((fb.Y + 4f) / LevelData.TileSize);
                if (IsSolidAt(tx, tyMid))
                {
                    SpawnFireBurst(fb.X, fb.Y);
                    fb.Alive = false;
                    continue;
                }

                fb.Y += fb.VY * dt;
                int tyBot = (int)Math.Floor((fb.Y + 7f) / LevelData.TileSize);
                int txMid = (int)Math.Floor((fb.X + 4f) / LevelData.TileSize);
                if (fb.VY > 0f && IsSolidAt(txMid, tyBot))
                {
                    fb.Y = tyBot * LevelData.TileSize - 7f;
                    fb.VY = -155f;
                }

                if (fb.X < CameraX - 16f || fb.X > CameraX + ViewWidthPx + 32f || fb.Y > Level.Height * LevelData.TileSize)
                {
                    fb.Alive = false;
                    continue;
                }

                foreach (EnemyEntity e in Enemies)
                {
                    if (!e.Alive || e.Squashed) continue;
                    if (Overlaps(fb.X, fb.Y, 7f, 7f, e.X, e.Y, e.Width, e.Height))
                    {
                        fb.Alive = false;
                        SpawnFireBurst(fb.X, fb.Y);
                        DefeatEnemyLaunch(e, 200);
                        break;
                    }
                }
            }
        }

        private void UpdateCoins()
        {
            for (int i = Coins.Count - 1; i >= 0; i--)
            {
                CoinEntity c = Coins[i];
                if (!c.Alive)
                {
                    Coins.RemoveAt(i);
                    continue;
                }
                if (Overlaps(Player.X, Player.Y, Player.Width, Player.Height, c.X + 2f, c.Y + 2f, 12f, 12f))
                {
                    CollectCoin(c);
                }
            }
        }

        private void CollectCoin(CoinEntity c)
        {
            c.Alive = false;
            AddCoin(1);
            AddScore(100, c.X, c.Y);
            _assets.Audio.PlaySfx("sfx_coin");
        }

        private void AddCoin(int amount)
        {
            CoinCount += amount;
            if (CoinCount >= 100)
            {
                CoinCount -= 100;
                Lives++;
                _assets.Audio.PlaySfx("sfx_1up");
                AddText(Player.X, Player.Y - 12, "1UP!", Color.LimeGreen);
            }
        }

        private void UpdateVisualEffects(float dt)
        {
            for (int i = Bounces.Count - 1; i >= 0; i--)
            {
                BlockBounce b = Bounces[i];
                b.OffsetY += b.VY * dt;
                b.VY += 540f * dt;
                if (b.OffsetY >= 0f)
                {
                    Bounces.RemoveAt(i);
                }
            }

            for (int i = CoinPopups.Count - 1; i >= 0; i--)
            {
                CoinPopup cp = CoinPopups[i];
                cp.Y += cp.VY * dt;
                cp.VY += 520f * dt;
                cp.Life -= dt;
                if (cp.Life <= 0f) CoinPopups.RemoveAt(i);
            }

            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                Particle p = Particles[i];
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                if (p.Gravity) p.VY += 560f * dt;
                p.Life -= dt;
                if (p.Life <= 0f) Particles.RemoveAt(i);
            }

            for (int i = Texts.Count - 1; i >= 0; i--)
            {
                FloatingText t = Texts[i];
                t.Y -= 26f * dt;
                t.Life -= dt;
                if (t.Life <= 0f) Texts.RemoveAt(i);
            }
        }

        private void UpdateCamera()
        {
            float target = Player.X - ViewWidthPx * 0.38f;
            float maxCam = Math.Max(0f, Level.Width * LevelData.TileSize - ViewWidthPx);
            if (target > CameraX)
            {
                CameraX = Math.Min(maxCam, target);
            }
        }

        private void CheckFlagpole()
        {
            float poleX = Level.FlagTileX * LevelData.TileSize + 6f;
            float poleTopY = Level.FlagTopTileY * LevelData.TileSize;
            float poleBotY = (Level.FlagBottomTileY + 1) * LevelData.TileSize;

            if (Player.X + Player.Width >= poleX && Player.X <= poleX + 6f &&
                Player.Y + Player.Height >= poleTopY && Player.Y <= poleBotY)
            {
                Phase = GamePhase.LevelClear;
                Player.X = poleX - Player.Width + 4f;
                Player.VX = 0f;
                Player.VY = 0f;
                _clearSubStage = 0;

                float heightRatio = 1f - Math.Max(0f, Math.Min(1f, (Player.Y - poleTopY) / Math.Max(1f, poleBotY - poleTopY)));
                int bonus = (int)(200 + Math.Round(heightRatio * 8) * 200);
                AddScore(bonus, Player.X, Player.Y - 8);

                _assets.Audio.StopBgm();
                _assets.Audio.PlaySfx("sfx_flagpole");
            }
        }

        private int GetComboScore(int combo)
        {
            if (combo <= 1) return 100;
            if (combo == 2) return 200;
            if (combo == 3) return 400;
            if (combo == 4) return 800;
            Lives++;
            _assets.Audio.PlaySfx("sfx_1up");
            AddText(Player.X, Player.Y - 14, "1UP!", Color.LimeGreen);
            return 1000;
        }

        private void AddBounce(int gx, int gy)
        {
            Bounces.Add(new BlockBounce { GridX = gx, GridY = gy, OffsetY = 0f, VY = -85f });
        }

        private void AddScore(int pts, float x, float y)
        {
            Score += pts;
            AddText(x, y, pts.ToString(), Color.White);
        }

        private void AddText(float x, float y, string text, Color color)
        {
            Texts.Add(new FloatingText { X = x, Y = y, Text = text, Color = color, Life = 0.85f });
        }

        private void SpawnBrickBreak(int tx, int ty)
        {
            float cx = tx * LevelData.TileSize + 8f;
            float cy = ty * LevelData.TileSize + 8f;
            float[] vxs = new float[] { -75f, 75f, -55f, 55f };
            float[] vys = new float[] { -195f, -195f, -135f, -135f };
            for (int i = 0; i < 4; i++)
            {
                Particles.Add(new Particle
                {
                    X = cx,
                    Y = cy,
                    VX = vxs[i],
                    VY = vys[i],
                    Size = 5f,
                    Color = Color.FromArgb(200, 112, 56),
                    Life = 0.75f,
                    MaxLife = 0.75f
                });
            }
        }

        private void SpawnFireBurst(float x, float y)
        {
            for (int i = 0; i < 6; i++)
            {
                Particles.Add(new Particle
                {
                    X = x + 3f,
                    Y = y + 3f,
                    VX = (float)(_rng.NextDouble() * 110.0 - 55.0),
                    VY = (float)(_rng.NextDouble() * 110.0 - 55.0),
                    Size = 3f,
                    Color = (i % 2 == 0) ? Color.Orange : Color.Yellow,
                    Life = 0.25f,
                    MaxLife = 0.25f,
                    Gravity = false
                });
            }
        }

        private void SpawnDust(float x, float y)
        {
            for (int i = 0; i < 4; i++)
            {
                Particles.Add(new Particle
                {
                    X = x,
                    Y = y - 2f,
                    VX = (float)(_rng.NextDouble() * 60.0 - 30.0),
                    VY = -(float)(_rng.NextDouble() * 35.0 + 10.0),
                    Size = 2.5f,
                    Color = Color.WhiteSmoke,
                    Life = 0.22f,
                    MaxLife = 0.22f,
                    Gravity = false
                });
            }
        }

        public bool IsSolidAt(int tx, int ty)
        {
            if (tx < 0 || tx >= Level.Width) return true;
            if (ty < 0) return false;
            if (ty >= Level.Height) return false;
            return Level.Tiles[tx, ty] != TileKind.Empty;
        }

        private static bool Overlaps(float ax, float ay, float aw, float ah, float bx, float by, float bw, float bh)
        {
            return ax < bx + bw && ax + aw > bx && ay < by + bh && ay + ah > by;
        }
    }
}
