using System;
using System.Drawing;
using System.Windows.Forms;

namespace SuperMarioClone
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool smokeTest = false;
            string snapshotDir = null;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--smoke-test", StringComparison.OrdinalIgnoreCase))
                {
                    smokeTest = true;
                }
                else if (string.Equals(args[i], "--snapshot-dir", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                {
                    snapshotDir = args[++i];
                }
            }

            if (smokeTest)
            {
                return RunSmokeTest(snapshotDir);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (AssetManager assets = new AssetManager(false))
            {
                GameWorld world = new GameWorld(assets);
                using (GameForm form = new GameForm(assets, world))
                {
                    Application.Run(form);
                }
            }
            return 0;
        }

        private static int RunSmokeTest(string snapshotDir)
        {
            using (AssetManager assets = new AssetManager(true))
            {
                if (assets.SpriteCount < 45)
                {
                    Console.Error.WriteLine("Expected >= 45 PNG sprites, found: " + assets.SpriteCount);
                    return 2;
                }
                if (assets.Audio.LoadedCount < 12)
                {
                    Console.Error.WriteLine("Expected >= 12 WAV sounds, found: " + assets.Audio.LoadedCount);
                    return 3;
                }

                GameWorld world = new GameWorld(assets);

                // Verify standing full-hold jump reaches >= 78px (~4.88 tiles)
                world.ResetNewGame(0);
                world.Update(1f / 60f, new InputState());
                float baseY = world.Player.Y;
                float minY = baseY;
                world.Update(1f / 60f, new InputState { JumpHeld = true, JumpJustPressed = true });
                for (int f = 0; f < 55; f++)
                {
                    world.Update(1f / 60f, new InputState { JumpHeld = true });
                    if (world.Player.Y < minY) minY = world.Player.Y;
                }
                float jumpHeightPx = baseY - minY;
                if (jumpHeightPx < 78f)
                {
                    Console.Error.WriteLine("Jump height too low: " + jumpHeightPx);
                    return 6;
                }
                Console.WriteLine(string.Format("Standing Jump Height OK: {0:F1}px ({1:F2} tiles)", jumpHeightPx, jumpHeightPx / LevelData.TileSize));

                // Audit all 3 levels for unreachable ?-blocks and impossible gaps
                for (int lvlIdx = 0; lvlIdx < LevelData.LevelCount; lvlIdx++)
                {
                    LevelSpec spec = LevelData.LoadLevel(lvlIdx);
                    int maxGap = 0;
                    int curGap = 0;
                    for (int tx = 0; tx < spec.Width; tx++)
                    {
                        if (spec.Tiles[tx, 11] == TileKind.Empty)
                        {
                            curGap++;
                            if (curGap > maxGap) maxGap = curGap;
                        }
                        else
                        {
                            curGap = 0;
                        }

                        for (int ty = 0; ty < spec.Height; ty++)
                        {
                            TileKind tk = spec.Tiles[tx, ty];
                            if (tk == TileKind.QuestionCoin || tk == TileKind.QuestionPowerup ||
                                tk == TileKind.Question1Up || tk == TileKind.QuestionStar)
                            {
                                if (ty == 0 || spec.Tiles[tx, ty - 1] != TileKind.Empty)
                                {
                                    Console.Error.WriteLine(string.Format("Blocked top above ?-block at level {0} ({1},{2})", spec.WorldLabel, tx, ty));
                                    return 7;
                                }
                                bool hasSupport = false;
                                for (int dx = -1; dx <= 1 && !hasSupport; dx++)
                                {
                                    int sx = tx + dx;
                                    if (sx < 0 || sx >= spec.Width) continue;
                                    for (int dy = 2; dy <= 4; dy++)
                                    {
                                        if (ty + dy < spec.Height && spec.Tiles[sx, ty + dy] != TileKind.Empty)
                                        {
                                            hasSupport = true;
                                            break;
                                        }
                                    }
                                }
                                if (!hasSupport)
                                {
                                    Console.Error.WriteLine(string.Format("Unreachable ?-block at level {0} ({1},{2})", spec.WorldLabel, tx, ty));
                                    return 8;
                                }
                            }
                        }
                    }
                    if (maxGap > 4)
                    {
                        Console.Error.WriteLine(string.Format("Gap too wide ({0} tiles) in level {1}", maxGap, spec.WorldLabel));
                        return 9;
                    }
                    Console.WriteLine(string.Format("Level {0} audit OK: maxGap={1} tiles, all ?-blocks reachable.", spec.WorldLabel, maxGap));
                }

                if (!string.IsNullOrEmpty(snapshotDir))
                {
                    System.IO.Directory.CreateDirectory(snapshotDir);
                    using (GameForm titleForm = new GameForm(assets, world))
                    using (Bitmap titleSnap = titleForm.RenderSnapshot())
                    {
                        titleSnap.Save(System.IO.Path.Combine(snapshotDir, "title.png"), System.Drawing.Imaging.ImageFormat.Png);
                    }
                }

                for (int lvl = 0; lvl < LevelData.LevelCount; lvl++)
                {
                    world.ResetNewGame(lvl);
                    float startX = world.Player.X;

                    InputState moveRight = new InputState
                    {
                        Right = true,
                        RunHeld = true
                    };
                    for (int f = 0; f < 60; f++)
                    {
                        world.Update(1f / 60f, moveRight);
                    }

                    // Jump over first enemy and advance
                    world.Update(1f / 60f, new InputState { Right = true, RunHeld = true, JumpHeld = true, JumpJustPressed = true });
                    for (int f = 0; f < 100; f++)
                    {
                        world.Update(1f / 60f, new InputState { Right = true, RunHeld = true, JumpHeld = true });
                    }

                    if (world.Player.X <= startX)
                    {
                        Console.Error.WriteLine("Player did not advance in level " + lvl);
                        return 4;
                    }

                    using (GameForm form = new GameForm(assets, world))
                    using (Bitmap snap = form.RenderSnapshot())
                    {
                        if (snap.Width != GameWorld.ViewWidthPx || snap.Height != GameWorld.ViewHeightPx)
                        {
                            Console.Error.WriteLine("Unexpected render dimensions.");
                            return 5;
                        }
                        if (!string.IsNullOrEmpty(snapshotDir))
                        {
                            snap.Save(System.IO.Path.Combine(snapshotDir, "level_" + (lvl + 1) + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }

                    Console.WriteLine(string.Format(
                        "Level {0} ({1}) OK - PlayerX={2:F1}, Score={3}, Coins={4}",
                        world.Level.WorldLabel, world.Level.Title, world.Player.X, world.Score, world.CoinCount));
                }

                Console.WriteLine(string.Format(
                    "SMOKE TEST PASSED: {0} sprites, {1} audio clips, {2} levels verified.",
                    assets.SpriteCount, assets.Audio.LoadedCount, LevelData.LevelCount));
            }
            return 0;
        }
    }
}
