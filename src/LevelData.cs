using System;
using System.Collections.Generic;
using System.Drawing;

namespace SuperMarioClone
{
    public sealed class LevelSpec
    {
        public string WorldLabel;
        public string Title;
        public Color SkyColor;
        public string BgmName;
        public bool IsCavern;
        public int TimeLimit;
        public int Width;
        public int Height;
        public TileKind[,] Tiles;
        public List<EnemyEntity> InitialEnemies = new List<EnemyEntity>();
        public List<CoinEntity> InitialCoins = new List<CoinEntity>();
        public List<SceneryProp> Scenery = new List<SceneryProp>();
        public int SpawnTileX;
        public int SpawnTileY;
        public int FlagTileX;
        public int FlagTopTileY;
        public int FlagBottomTileY;
        public int CastleTileX;
        public int CastleGroundTileY;
    }

    public static class LevelData
    {
        public const int TileSize = 16;
        public const int LevelCount = 3;

        public static LevelSpec LoadLevel(int index)
        {
            switch (index)
            {
                case 0:
                    return ParseLevel(
                        "1-1",
                        "MUSHROOM MEADOWS",
                        Color.FromArgb(92, 148, 252),
                        "bgm_overworld",
                        false,
                        300,
                        GetLevel1Map(),
                        true);
                case 1:
                    return ParseLevel(
                        "1-2",
                        "CRYSTAL CAVERN",
                        Color.FromArgb(16, 20, 44),
                        "bgm_cavern",
                        true,
                        300,
                        GetLevel2Map(),
                        false);
                default:
                    return ParseLevel(
                        "1-3",
                        "SKYBRIDGE FORTRESS",
                        Color.FromArgb(56, 32, 82),
                        "bgm_overworld",
                        false,
                        350,
                        GetLevel3Map(),
                        true);
            }
        }

        private static string[] GetLevel1Map()
        {
            // Every row 8 block is 3 tiles above ground (row 11).
            // Every row 4 block sits directly above a row 8 platform (4 tiles above row 8) so ALL ?-blocks are reachable!
            // Pits are 2-3 tiles wide with clean run-up and landing zones.
            return new string[]
            {
                "......................................................................................................................................................",
                "......................................................................................................................................................",
                "....................................oooo......................................................oooo....................................................",
                "......................................................................................................................................................",
                "..................................BB?M?BB...................................................BB?S?BB...................................................",
                "....................................................................................................................................F.................",
                "..................................................ooooo.........................oooo................................................F.................",
                "............................................................................................................................ooo.....F.................",
                "...............?BMB?..............BBBBBBBB.....................BB?BB..........BBUBB...........BBBBBB...........BB?BB..........H.....F.................",
                "..........................PP..............PP............PP........................PP.........................................HH.....F.................",
                "..@...........e.....e.....PP..e...........PP...k........PP....e.....e.............PP...e....k...........e.....e.............HHH.....F.......K.........",
                "GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG..GGGGGGGGGGGGGGGGGGGGGGGGGGG...GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG",
                "DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD..DDDDDDDDDDDDDDDDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
            };
        }

        private static string[] GetLevel2Map()
        {
            // Spacious cavern (1-tile ceiling on row 0), crystal scenery, Koopa shell bowling lanes, reachable 2-tier ? blocks
            return new string[]
            {
                "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC.....................",
                "......................................................................................................................................................",
                "..............................ooooooo....................................................oooo.........................................................",
                "......................................................................................................................................................",
                "............................BB?M?BB....................................................BB?S?BB........................................................",
                ".................................................oooo.........................................................oooo.................F..................",
                "...................................................................................................................................F..................",
                "...................................................................................................................................F..................",
                "..........B?M?B.............BBBBBBBB...........BB?BB....................BB?BB..........BBBBBBB..........B?M?B...............H......F..................",
                ".......................PP.............PP...................PP.....................................PP.......................HH......F..................",
                "..@.........e.....k....PP...e.........PP..e....k...........PP....e.....e....k.....................PP...e.....k............HHH......F.......K..........",
                "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC..CCCCCCCCCCCCCCCCCCCCCCCCCCC...CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC",
                "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC..CCCCCCCCCCCCCCCCCCCCCCCCCCC...CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC",
            };
        }

        private static string[] GetLevel3Map()
        {
            // Skybridge Fortress: elevated stone/brick bridges, reachable 2-tier ?-blocks, max 3-tile gaps, clean final staircase
            return new string[]
            {
                "......................................................................................................................................................",
                "......................................................................................................................................................",
                "............................oooo..........................................................oooo........................................................",
                "......................................................................................................................................................",
                ".........................BB?S?BB.......................................................BB?M?BB........................................................",
                "...............................................oooo...........................................................oooo..................F.................",
                "....................................................................................................................................F.................",
                "............................................................................................................................ooo.....F.................",
                "............B?M?B........BBBBBBBB.....HHHHH............BBBBBB.......HHHHHH.............BBBBBBB.........BB?UBB...............H.......F.................",
                "....................PP.......................................PP...................................PP.......................HH.......F.................",
                "..@......e.....k....PP....e..........e.....k...........e.....PP..k........e.....e.............k...PP......e.......H.......HHH.......F.......K.........",
                "GGGGGGGGGGGGGGGGGGGGGGG...GGGGGGGGGGGGGGGGGGG...GGGGGGGGGGGGGGGGGGGGGGG...GGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGGG",
                "DDDDDDDDDDDDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
            };
        }

        private static LevelSpec ParseLevel(
            string worldLabel,
            string title,
            Color skyColor,
            string bgmName,
            bool isCavern,
            int timeLimit,
            string[] rows,
            bool addSkyScenery)
        {
            int height = rows.Length;
            int width = 0;
            for (int r = 0; r < height; r++)
            {
                if (rows[r].Length > width) width = rows[r].Length;
            }

            LevelSpec spec = new LevelSpec
            {
                WorldLabel = worldLabel,
                Title = title,
                SkyColor = skyColor,
                BgmName = bgmName,
                IsCavern = isCavern,
                TimeLimit = timeLimit,
                Width = width,
                Height = height,
                Tiles = new TileKind[width, height],
                SpawnTileX = 2,
                SpawnTileY = 10,
                FlagTileX = width - 16,
                FlagTopTileY = 5,
                FlagBottomTileY = 10,
                CastleTileX = width - 9,
                CastleGroundTileY = 11
            };

            bool flagFound = false;
            for (int y = 0; y < height; y++)
            {
                string row = rows[y];
                for (int x = 0; x < width; x++)
                {
                    char ch = x < row.Length ? row[x] : '.';
                    switch (ch)
                    {
                        case 'G':
                            spec.Tiles[x, y] = isCavern ? TileKind.Cavern : TileKind.Ground;
                            break;
                        case 'D':
                            spec.Tiles[x, y] = isCavern ? TileKind.Cavern : TileKind.Dirt;
                            break;
                        case 'C':
                            spec.Tiles[x, y] = TileKind.Cavern;
                            break;
                        case 'B':
                            spec.Tiles[x, y] = TileKind.Brick;
                            break;
                        case 'H':
                            spec.Tiles[x, y] = TileKind.Hard;
                            break;
                        case '?':
                            spec.Tiles[x, y] = TileKind.QuestionCoin;
                            break;
                        case 'M':
                            spec.Tiles[x, y] = TileKind.QuestionPowerup;
                            break;
                        case 'U':
                            spec.Tiles[x, y] = TileKind.Question1Up;
                            break;
                        case 'S':
                            spec.Tiles[x, y] = TileKind.QuestionStar;
                            break;
                        case 'P':
                            bool isTop = (y == 0) || (x >= rows[y - 1].Length || rows[y - 1][x] != 'P');
                            bool isLeft = (x == 0) || (row[x - 1] != 'P');
                            if (isTop && isLeft) spec.Tiles[x, y] = TileKind.PipeTL;
                            else if (isTop) spec.Tiles[x, y] = TileKind.PipeTR;
                            else if (isLeft) spec.Tiles[x, y] = TileKind.PipeBL;
                            else spec.Tiles[x, y] = TileKind.PipeBR;
                            break;
                        case 'o':
                            spec.InitialCoins.Add(new CoinEntity
                            {
                                X = x * TileSize,
                                Y = y * TileSize
                            });
                            break;
                        case 'e':
                            spec.InitialEnemies.Add(new EnemyEntity
                            {
                                Kind = EnemyKind.Goomba,
                                X = x * TileSize + 1,
                                Y = y * TileSize + 1,
                                VX = -36f
                            });
                            break;
                        case 'k':
                            spec.InitialEnemies.Add(new EnemyEntity
                            {
                                Kind = EnemyKind.Koopa,
                                X = x * TileSize + 1,
                                Y = y * TileSize + 1,
                                VX = -40f
                            });
                            break;
                        case '@':
                            spec.SpawnTileX = x;
                            spec.SpawnTileY = y;
                            break;
                        case 'F':
                            spec.FlagTileX = x;
                            if (!flagFound)
                            {
                                spec.FlagTopTileY = y;
                                flagFound = true;
                            }
                            spec.FlagBottomTileY = y;
                            break;
                        case 'K':
                            spec.CastleTileX = x;
                            spec.CastleGroundTileY = y + 1;
                            break;
                    }
                }
            }

            if (addSkyScenery)
            {
                for (int x = 3; x < width - 16; x += 20)
                {
                    spec.Scenery.Add(new SceneryProp
                    {
                        Sprite = "bg_cloud",
                        X = x * TileSize,
                        Y = ((x % 40 == 3) ? 1.3f : 2.5f) * TileSize,
                        Parallax = 0.50f
                    });
                    spec.Scenery.Add(new SceneryProp
                    {
                        Sprite = "bg_hill",
                        X = (x + 2) * TileSize,
                        Y = 11 * TileSize - 24,
                        Parallax = 0.85f
                    });
                    spec.Scenery.Add(new SceneryProp
                    {
                        Sprite = "bg_bush",
                        X = (x + 11) * TileSize,
                        Y = 11 * TileSize - 16,
                        Parallax = 1.0f
                    });
                }
            }
            else
            {
                // Cavern crystal props along the floor
                for (int x = 6; x < width - 20; x += 17)
                {
                    if (spec.Tiles[x, 11] != TileKind.Empty && spec.Tiles[x, 10] == TileKind.Empty)
                    {
                        spec.Scenery.Add(new SceneryProp
                        {
                            Sprite = "bg_crystal",
                            X = x * TileSize,
                            Y = 11 * TileSize - 16,
                            Parallax = 1.0f
                        });
                    }
                }
            }

            return spec;
        }
    }
}
