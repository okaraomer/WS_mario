#!/usr/bin/env python3
"""
Procedural 16-bit style pixel-art PNG sprite and 8-bit chiptune WAV audio generator
for Super Plumber Bros. (zero external dependencies - Python stdlib only).
"""
import math
import os
import random
import struct
import wave
import zlib

ROOT_DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IMG_DIR = os.path.join(ROOT_DIR, "assets", "images")
AUDIO_DIR = os.path.join(ROOT_DIR, "assets", "audio")

os.makedirs(IMG_DIR, exist_ok=True)
os.makedirs(AUDIO_DIR, exist_ok=True)


def _png_chunk(tag: bytes, data: bytes) -> bytes:
    chunk = tag + data
    return struct.pack(">I", len(data)) + chunk + struct.pack(">I", zlib.crc32(chunk) & 0xFFFFFFFF)


def save_png(filename: str, grid, palette: dict):
    height = len(grid)
    width = len(grid[0]) if height else 0
    raw = bytearray()
    for row in grid:
        raw.append(0)
        if len(row) != width:
            raise ValueError(f"{filename}: row length {len(row)} != {width}")
        for ch in row:
            r, g, b, a = palette.get(ch, (0, 0, 0, 0))
            raw.extend((r, g, b, a))

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    png_bytes = (
        b"\x89PNG\r\n\x1a\n"
        + _png_chunk(b"IHDR", ihdr)
        + _png_chunk(b"IDAT", zlib.compress(bytes(raw), 9))
        + _png_chunk(b"IEND", b"")
    )
    path = os.path.join(IMG_DIR, filename)
    with open(path, "wb") as f:
        f.write(png_bytes)


def make_grid(w: int, h: int, fill: str = "."):
    return [list(fill * w) for _ in range(h)]


def paint_rect(grid, x: int, y: int, w: int, h: int, ch: str):
    gh, gw = len(grid), len(grid[0])
    for yy in range(max(0, y), min(gh, y + h)):
        for xx in range(max(0, x), min(gw, x + w)):
            grid[yy][xx] = ch


# Rich 16-bit style color palette with highlights and shadows
PAL = {
    ".": (0, 0, 0, 0),
    "K": (20, 18, 28, 255),      # Deep outline
    "W": (254, 254, 254, 255),   # Pure white highlight
    "R": (236, 48, 38, 255),     # Bright red
    "r": (172, 24, 22, 255),     # Shadow red
    "S": (254, 204, 156, 255),   # Skin light
    "s": (222, 152, 98, 255),    # Skin shadow
    "B": (46, 112, 238, 255),    # Overall royal blue
    "b": (26, 66, 168, 255),     # Overall shadow blue
    "H": (138, 76, 32, 255),     # Rich brown
    "h": (86, 44, 16, 255),      # Deep brown
    "Y": (254, 218, 56, 255),    # Bright gold
    "y": (212, 148, 22, 255),    # Amber gold
    "O": (250, 132, 32, 255),    # Vibrant orange
    "G": (52, 192, 64, 255),     # Lush green
    "g": (28, 128, 42, 255),     # Deep green
    "L": (146, 238, 88, 255),    # Lime highlight
    "T": (206, 118, 64, 255),    # Terracotta brick
    "t": (148, 72, 32, 255),     # Brick shadow
    "D": (104, 62, 34, 255),     # Dirt dark
    "C": (198, 212, 228, 255),   # Stone / cloud shadow
    "c": (120, 134, 156, 255),   # Dark stone
    "P": (250, 228, 182, 255),   # Cream / warm highlight
    "Q": (96, 184, 252, 255),    # Crystal / sky accent
    "q": (46, 112, 198, 255),    # Deep crystal blue
    "M": (196, 92, 248, 255),    # Magic crystal violet
}

PAL_FIRE = dict(PAL)
PAL_FIRE["R"] = (252, 252, 252, 255)
PAL_FIRE["r"] = (206, 212, 224, 255)
PAL_FIRE["B"] = (232, 46, 34, 255)
PAL_FIRE["b"] = (164, 22, 20, 255)


# ---------------------------------------------------------------------------
# Hero Sprites (Outlined, expressive 16x16 Small & 16x24 Big/Fire)
# ---------------------------------------------------------------------------
SMALL_IDLE = [
    "....KKKKKKKK....",
    "...KRRRRRRRRK...",
    "..KRRRRWWRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "...KSSSSSSSSK...",
    "..KRRBBRRRRKK...",
    ".KRRRBBBRRRRRK..",
    ".KSSKBYBBYBKSSK.",
    ".KSSKBBBBBBKSSK.",
    "..KKKBBBBBBKKK..",
    "...KBBB..BBBK...",
    "..KHHHK..KHHHK..",
    ".KHHHHK..KHHHHK.",
]

SMALL_WALK1 = [
    "....KKKKKKKK....",
    "...KRRRRRRRRK...",
    "..KRRRRWWRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "...KSSSSSSSSK...",
    "..KRRBBRRRRK....",
    ".KSSKBBBBBBKSSK.",
    ".KSSKBYBBYBKSSK.",
    "..KKKBBBBBBKKK..",
    "...KBBBB.BBBK...",
    "..KHHHK...KHHHK.",
    ".KHHHHK....KHHK.",
    "................",
]

SMALL_WALK2 = [
    "....KKKKKKKK....",
    "...KRRRRRRRRK...",
    "..KRRRRWWRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "...KSSSSSSSSK...",
    "..KRRBBRRRRRK...",
    "..KRRBBBBBBKSSK.",
    "...KKBYBBYBKSSK.",
    "....KBBBBBBKKK..",
    "....KBBB.BBBK...",
    "...KHHHK..KHHHK.",
    "...KHHHHK.KHHHK.",
    "................",
]

SMALL_JUMP = [
    "....KKKKKKKKSSK.",
    "...KRRRRRRRRSSK.",
    "..KRRRRWWRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "..KSSSSSSSSK....",
    ".KSSKBBBRRRRK...",
    ".KSSKBYBBYBK....",
    "..KKKBBBBBBBK...",
    "...KBBBB..BBBK..",
    "..KHHHK....KHHK.",
    ".KHHHK......KK..",
    "................",
    "................",
]

BIG_IDLE = [
    "....KKKKKKKK....",
    "...KRRRRRRRRK...",
    "..KRRRRWWRRRRK..",
    "..KRRRRRRRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "...KSSSSSSSSK...",
    "..KRRRRRRRRRRK..",
    ".KRRRBBBRRRRRK..",
    ".KRRRBBBBBRRRK..",
    ".KSSKBBBBBBKSSK.",
    ".KSSKBYBBYBKSSK.",
    ".KSSKBBBBBBKSSK.",
    "..KKKBBBBBBKKK..",
    "...KBBBBBBBBK...",
    "...KBBBBBBBBK...",
    "...KBBBB.BBBBK..",
    "...KBBB...BBBK..",
    "..KHHHK...KHHHK.",
    "..KHHHK...KHHHK.",
    ".KHHHHK...KHHHHK",
    ".KKKKKK...KKKKKK",
]

BIG_WALK1 = [
    "....KKKKKKKK....",
    "...KRRRRRRRRK...",
    "..KRRRRWWRRRRK..",
    "..KRRRRRRRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "...KSSSSSSSSK...",
    "..KRRRRRRRRRK...",
    ".KRRRBBBRRRRK...",
    ".KSSKRBBBBRRK...",
    ".KSSKBBBBBBKSSK.",
    "..KKKBYBBYBKSSK.",
    "...KBBBBBBBBKKK.",
    "...KBBBBBBBBK...",
    "..KBBBB..BBBBK..",
    "..KHHHK...KBBBK.",
    ".KHHHHK....KHHHK",
    ".KKKKKK....KKKKK",
    "................",
    "................",
    "................",
    "................",
]

BIG_WALK2 = [
    "....KKKKKKKK....",
    "...KRRRRRRRRK...",
    "..KRRRRWWRRRRK..",
    "..KRRRRRRRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "...KSSSSSSSSK...",
    "..KRRRRRRRRRK...",
    ".KRRRBBBRRRRK...",
    "..KRRBBBBRRKSSK.",
    "...KKBBBBBBKSSK.",
    "....KBYBBYBKKK..",
    "....KBBBBBBK....",
    "...KBBBBBBBBK...",
    "...KBBBB.BBBK...",
    "...KBBBB..KHHHK.",
    "...KHHHK..KHHHHK",
    "..KHHHHK..KKKKKK",
    "..KKKKKK........",
    "................",
    "................",
    "................",
]

BIG_JUMP = [
    "....KKKKKKKKSSK.",
    "...KRRRRRRRRSSK.",
    "..KRRRRWWRRRRK..",
    "..KRRRRRRRRRRK..",
    "..KHHHSSSKKSSK..",
    ".KHSHSSSSKKSSK..",
    ".KHSHHSSSSSSSK..",
    ".KHHSSSSKKKKK...",
    "..KSSSSSSSSK....",
    ".KRRRBBBRRRRK...",
    ".KSSKBBBBRRK....",
    ".KSSKBYBBYBK....",
    "..KKKBBBBBBBK...",
    "...KBBBBBBBBK...",
    "...KBBBB.BBBBK..",
    "..KBBBB...BBBK..",
    "..KHHHK....KHHHK",
    ".KHHHHK....KHHHK",
    ".KKKKKK....KKKKK",
    "................",
    "................",
    "................",
    "................",
    "................",
]


def generate_heroes():
    save_png("hero_idle.png", SMALL_IDLE, PAL)
    save_png("hero_walk1.png", SMALL_WALK1, PAL)
    save_png("hero_walk2.png", SMALL_WALK2, PAL)
    save_png("hero_jump.png", SMALL_JUMP, PAL)

    save_png("hero_big_idle.png", BIG_IDLE, PAL)
    save_png("hero_big_walk1.png", BIG_WALK1, PAL)
    save_png("hero_big_walk2.png", BIG_WALK2, PAL)
    save_png("hero_big_jump.png", BIG_JUMP, PAL)

    save_png("hero_fire_idle.png", BIG_IDLE, PAL_FIRE)
    save_png("hero_fire_walk1.png", BIG_WALK1, PAL_FIRE)
    save_png("hero_fire_walk2.png", BIG_WALK2, PAL_FIRE)
    save_png("hero_fire_jump.png", BIG_JUMP, PAL_FIRE)


# ---------------------------------------------------------------------------
# Enemies
# ---------------------------------------------------------------------------
GOOMBA_1 = [
    ".....KKKKKK.....",
    "...KKHHHHHHKK...",
    "..KHHHTTTTHHHK..",
    ".KHHHHHHHHHHHHK.",
    ".KHHKKHHHHKKHHK.",
    "KHHHKWKKKKWKHHHK",
    "KHHHKWKKKKWKHHHK",
    "KHHHHHHHHHHHHHHK",
    "KHHHHhHHHHhHHHHK",
    ".KHHHHHHHHHHHHK.",
    "..KKPPPPPPPPKK..",
    "..KPPPPPPPPPPK..",
    "..KPPPPPPPPPPK..",
    ".KHHHK....KHHHK.",
    "KHHHHK....KHHHK.",
    "KKKKKK....KKKK..",
]

GOOMBA_2 = [
    ".....KKKKKK.....",
    "...KKHHHHHHKK...",
    "..KHHHTTTTHHHK..",
    ".KHHHHHHHHHHHHK.",
    ".KHHKKHHHHKKHHK.",
    "KHHHKWKKKKWKHHHK",
    "KHHHKWKKKKWKHHHK",
    "KHHHHHHHHHHHHHHK",
    "KHHHHhHHHHhHHHHK",
    ".KHHHHHHHHHHHHK.",
    "..KKPPPPPPPPKK..",
    "..KPPPPPPPPPPK..",
    "..KPPPPPPPPPPK..",
    ".KHHHK....KHHHK.",
    ".KHHHK....KHHHHK",
    "..KKKK....KKKKKK",
]

GOOMBA_FLAT = [
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "................",
    "...KKKKKKKKKK...",
    ".KKHHHHHHHHHHKK.",
    "KHHKWHHHHHHKWHHK",
    "KHHHHHHHHHHHHHHK",
    "KPPPPPPPPPPPPPPK",
    ".KKHHKK..KKHHKK.",
    "..KKKK....KKKK..",
    "................",
]

KOOPA_1 = [
    ".....KKKKKK.....",
    "....KGGGGGGK....",
    "...KGGGKWKGGK...",
    "...KGGGKWKGGK...",
    "....KPPPPPPK....",
    "....KPPPPP......",
    "..KKGGGGGGGGK...",
    ".KGGLLLLLGGGGK..",
    ".KGGLGGGGLGGGK..",
    "KGGGLLLLLGGGGGK.",
    "KGGGGGGGGGGGGGK.",
    "KPPPPPPPPPPPPPK.",
    ".KKPPPPPPPPPPK..",
    "..KPPPK..KPPPK..",
    ".KYYYK....KYYYK.",
    "KYYYYK....KYYYYK",
]

KOOPA_2 = [
    ".....KKKKKK.....",
    "....KGGGGGGK....",
    "...KGGGKWKGGK...",
    "...KGGGKWKGGK...",
    "....KPPPPPPK....",
    "....KPPPPP......",
    "..KKGGGGGGGGK...",
    ".KGGLLLLLGGGGK..",
    ".KGGLGGGGLGGGK..",
    "KGGGLLLLLGGGGGK.",
    "KGGGGGGGGGGGGGK.",
    "KPPPPPPPPPPPPPK.",
    ".KKPPPPPPPPPPK..",
    "...KPPK..KPPK...",
    "..KYYYK..KYYYK..",
    ".KYYYYK...KYYYYK",
]

KOOPA_SHELL = [
    "................",
    "................",
    "....KKKKKKKK....",
    "..KKGGGGGGGGKK..",
    ".KGGGLLLLLLGGGK.",
    "KGGGLGGGGGGLGGGK",
    "KGGGLLLLLLLLGGGK",
    "KGGGLGGGGGGLGGGK",
    "KGGGGGGGGGGGGGGK",
    "KPPPPPPPPPPPPPPK",
    ".KPPPPPPPPPPPPK.",
    "..KKKKKKKKKKKK..",
    "................",
    "................",
    "................",
    "................",
]


def generate_enemies():
    save_png("goomba_1.png", GOOMBA_1, PAL)
    save_png("goomba_2.png", GOOMBA_2, PAL)
    save_png("goomba_flat.png", GOOMBA_FLAT, PAL)
    save_png("koopa_1.png", KOOPA_1, PAL)
    save_png("koopa_2.png", KOOPA_2, PAL)
    save_png("koopa_shell.png", KOOPA_SHELL, PAL)


# ---------------------------------------------------------------------------
# Tiles & Items (Richly Shaded 16x16)
# ---------------------------------------------------------------------------
def generate_tiles_and_items():
    # Lush grassy ground tile
    ground = make_grid(16, 16, "T")
    paint_rect(ground, 0, 0, 16, 4, "G")
    paint_rect(ground, 0, 0, 16, 1, "L")
    paint_rect(ground, 0, 4, 16, 1, "g")
    # Grass tufts hanging onto dirt
    for x in (1, 4, 7, 10, 13):
        ground[4][x] = "G"
        ground[5][x] = "g"
    # Organic dirt pebbles with highlights & shadows
    for y in range(6, 16):
        for x in range(16):
            if (x * 7 + y * 13) % 10 == 0:
                ground[y][x] = "t"
            elif (x * 5 + y * 3) % 13 == 0:
                ground[y][x] = "D"
            elif (x * 3 + y * 11) % 19 == 0:
                ground[y][x] = "P"
    save_png("tile_ground.png", ground, PAL)

    # Sub-ground dirt tile
    dirt = make_grid(16, 16, "T")
    for y in range(16):
        for x in range(16):
            if (x * 7 + y * 13) % 9 == 0:
                dirt[y][x] = "t"
            elif (x * 3 + y * 11) % 13 == 0:
                dirt[y][x] = "D"
            elif (x * 5 + y * 7) % 19 == 0:
                dirt[y][x] = "P"
    save_png("tile_dirt.png", dirt, PAL)

    # Crystal Cavern stone tile
    cavern = make_grid(16, 16, "q")
    paint_rect(cavern, 0, 0, 16, 1, "Q")
    paint_rect(cavern, 0, 1, 16, 2, "B")
    paint_rect(cavern, 0, 3, 16, 1, "b")
    for y in range(4, 16):
        for x in range(16):
            if y in (9, 15) or (y < 9 and x in (0, 8)) or (y >= 9 and x in (4, 12)):
                cavern[y][x] = "K"
            elif (x + y) % 8 == 0:
                cavern[y][x] = "B"
            elif (x * 3 + y * 5) % 17 == 0:
                cavern[y][x] = "b"
    save_png("tile_cavern.png", cavern, PAL)

    # Detailed beveled Brick tile
    brick = make_grid(16, 16, "T")
    for y in range(16):
        for x in range(16):
            if y in (0, 8):
                brick[y][x] = "O"
            elif y in (7, 15):
                brick[y][x] = "K"
            elif y < 7 and x in (0, 8):
                brick[y][x] = "K"
            elif y > 8 and x in (4, 12):
                brick[y][x] = "K"
            elif y in (6, 14):
                brick[y][x] = "t"
            elif (x + y) % 11 == 0:
                brick[y][x] = "P"
    save_png("tile_brick.png", brick, PAL)

    # Hard block (beveled castle stone)
    hard = make_grid(16, 16, "C")
    paint_rect(hard, 0, 0, 16, 1, "K")
    paint_rect(hard, 0, 15, 16, 1, "K")
    paint_rect(hard, 0, 0, 1, 16, "K")
    paint_rect(hard, 15, 0, 1, 16, "K")
    paint_rect(hard, 1, 1, 14, 2, "W")
    paint_rect(hard, 1, 1, 2, 14, "W")
    paint_rect(hard, 1, 13, 14, 2, "c")
    paint_rect(hard, 13, 1, 2, 14, "c")
    for p in ((3, 3), (12, 3), (3, 12), (12, 12)):
        hard[p[1]][p[0]] = "K"
    save_png("tile_hard.png", hard, PAL)

    # Empty used block
    empty = make_grid(16, 16, "t")
    paint_rect(empty, 0, 0, 16, 1, "K")
    paint_rect(empty, 0, 15, 16, 1, "K")
    paint_rect(empty, 0, 0, 1, 16, "K")
    paint_rect(empty, 15, 0, 1, 16, "K")
    paint_rect(empty, 1, 1, 14, 1, "T")
    paint_rect(empty, 1, 1, 1, 14, "T")
    for p in ((2, 2), (13, 2), (2, 13), (13, 13)):
        empty[p[1]][p[0]] = "K"
    save_png("tile_empty.png", empty, PAL)

    # Animated Question block (3 glossy frames)
    q_shape = [
        "..WWWW..",
        ".WW..WW.",
        ".WW..WW.",
        "....WW..",
        "...WW...",
        "...WW...",
        "........",
        "...WW...",
    ]
    for idx, bg in enumerate(("Y", "O", "y"), start=1):
        qb = make_grid(16, 16, bg)
        paint_rect(qb, 0, 0, 16, 1, "K")
        paint_rect(qb, 0, 15, 16, 1, "K")
        paint_rect(qb, 0, 0, 1, 16, "K")
        paint_rect(qb, 15, 0, 1, 16, "K")
        paint_rect(qb, 1, 1, 14, 1, "W")
        paint_rect(qb, 1, 1, 1, 14, "W")
        paint_rect(qb, 1, 14, 14, 1, "t")
        paint_rect(qb, 14, 1, 1, 14, "t")
        for p in ((2, 2), (13, 2), (2, 13), (13, 13)):
            qb[p[1]][p[0]] = "K"
        for sy, srow in enumerate(q_shape):
            for sx, sch in enumerate(srow):
                if sch == "W":
                    qb[5 + sy][5 + sx] = "K"
        for sy, srow in enumerate(q_shape):
            for sx, sch in enumerate(srow):
                if sch == "W":
                    qb[4 + sy][4 + sx] = "W" if idx != 3 else "P"
        save_png(f"tile_q{idx}.png", qb, PAL)

    # Shaded glossy Pipes
    for name, is_top, is_left in [
        ("pipe_tl.png", True, True),
        ("pipe_tr.png", True, False),
        ("pipe_bl.png", False, True),
        ("pipe_br.png", False, False),
    ]:
        pg = make_grid(16, 16, "G")
        if is_top:
            paint_rect(pg, 0, 0, 16, 1, "K")
            paint_rect(pg, 0, 1, 16, 2, "L")
            paint_rect(pg, 0, 14, 16, 2, "K")
            if is_left:
                paint_rect(pg, 0, 0, 1, 16, "K")
                paint_rect(pg, 2, 1, 3, 13, "L")
                paint_rect(pg, 6, 1, 2, 13, "W")
            else:
                paint_rect(pg, 15, 0, 1, 16, "K")
                paint_rect(pg, 10, 1, 5, 13, "g")
        else:
            if is_left:
                paint_rect(pg, 0, 0, 2, 16, ".")
                paint_rect(pg, 2, 0, 1, 16, "K")
                paint_rect(pg, 4, 0, 2, 16, "L")
                paint_rect(pg, 7, 0, 2, 16, "W")
            else:
                paint_rect(pg, 14, 0, 2, 16, ".")
                paint_rect(pg, 13, 0, 1, 16, "K")
                paint_rect(pg, 9, 0, 4, 16, "g")
        save_png(name, pg, PAL)

    coin_frames = [
        [
            ".....KKKKKK.....",
            "....KYYYYYYK....",
            "...KYYWWWWYYK...",
            "...KYWWYYYYYK...",
            "..KYYWY..YYyYK..",
            "..KYYWY..YYyYK..",
            "..KYYWY..YYyYK..",
            "..KYYWY..YYyYK..",
            "..KYYWY..YYyYK..",
            "..KYYWY..YYyYK..",
            "...KYWWYYYYyK...",
            "...KYYyyyyyYK...",
            "....KYYYYYYK....",
            ".....KKKKKK.....",
            "................",
            "................",
        ],
        [
            "......KKKK......",
            ".....KYYYYK.....",
            "....KYWWYYYK....",
            "....KYWYYYYK....",
            "....KYWYYyYK....",
            "....KYWYYyYK....",
            "....KYWYYyYK....",
            "....KYWYYyYK....",
            "....KYWYYyYK....",
            "....KYWYYyYK....",
            "....KYWYYyYK....",
            "....KYYYYyYK....",
            ".....KYYYYK.....",
            "......KKKK......",
            "................",
            "................",
        ],
        [
            ".......KK.......",
            "......KYYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KWYK......",
            "......KYYK......",
            "......KYYK......",
            ".......KK.......",
            "................",
            "................",
        ],
        [
            "......KKKK......",
            ".....KYYYYK.....",
            "....KYYWWYYK....",
            "....KYYYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYWYK....",
            "....KYyYYYYK....",
            ".....KYYYYK.....",
            "......KKKK......",
            "................",
            "................",
        ],
    ]
    for i, cf in enumerate(coin_frames, start=1):
        save_png(f"coin_{i}.png", cf, PAL)

    mushroom = [
        ".....KKKKKK.....",
        "...KKRRRRRRKK...",
        "..KRRWWRRWWWRK..",
        ".KRWWWWRRWWWWRK.",
        ".KRWWWWRRWWWWRK.",
        "KRRRWWRRRRWWWRRK",
        "KRRRRRRRRRRRRRRK",
        "KRWWRRRRRRRRWWRK",
        "KWWWRRRRRRRRWWWK",
        "KWWKKKKKKKKKKWWK",
        ".KKPPPPPPPPPPKK.",
        "...KPPKPPKPPK...",
        "...KPPKPPKPPK...",
        "...KPPPPPPPPK...",
        "....KPPPPPPK....",
        ".....KKKKKK.....",
    ]
    save_png("mushroom.png", mushroom, PAL)

    pal_1up = dict(PAL)
    pal_1up["R"] = (52, 192, 64, 255)
    save_png("mushroom_1up.png", mushroom, pal_1up)

    flower = [
        "....KKKKKKKK....",
        "..KKRRRRRRRRKK..",
        ".KRRWWYYYYWWRRK.",
        ".KRWYYYYYYYYWRK.",
        ".KRRWWYYYYWWRRK.",
        "..KKRRRRRRRRKK..",
        "....KKKKKKKK....",
        ".......KK.......",
        "..KKK..GG..KKK..",
        ".KLLGK.GG.KGLLK.",
        ".KGGLLGGGGLLGGK.",
        "..KKGGGGGGGGKK..",
        "....KKGGGGKK....",
        ".......GG.......",
        "......KGGK......",
        ".......KK.......",
    ]
    save_png("flower.png", flower, PAL)

    star = [
        ".......KK.......",
        "......KYYK......",
        "......KYYK......",
        ".....KYYYYK.....",
        ".KKKKYYYYYYKKKK.",
        "KYYYYYYYYYYYYYYK",
        ".KYYYYKYYKYYYYK.",
        "..KYYYKYYKYYYK..",
        "...KYYYYYYYYK...",
        "...KYYYYYYYYK...",
        "..KYYYYYYYYYYK..",
        "..KYYYYKKYYYYK..",
        ".KYYYKK..KKYYYK.",
        ".KYYK......KYYK.",
        ".KKK........KKK.",
        "................",
    ]
    save_png("star.png", star, PAL)

    fb1 = [
        "..OOOO..",
        ".OYYYYO.",
        "OYWWWWYO",
        "OYWWWWYO",
        "OYYYYYYO",
        ".OORROO.",
        "..OOOO..",
        "........",
    ]
    fb2 = [
        "..RRRR..",
        ".ROYYOR.",
        "RYYWWYYR",
        "RYWWWWYR",
        "RYYWWYYR",
        ".ROYYOR.",
        "..RRRR..",
        "........",
    ]
    save_png("fireball_1.png", fb1, PAL)
    save_png("fireball_2.png", fb2, PAL)

    heart = [
        "................",
        "..KKKK....KKKK..",
        ".KRRRRK..KRRRRK.",
        "KRWWRRRKKRRRRRRK",
        "KRWRRRRRRRRRRRRK",
        "KRRRRRRRRRRRRRRK",
        "KRRRRRRRRRRRRRRK",
        ".KRRRRRRRRRRRRK.",
        "..KRRRRRRRRRRK..",
        "...KRRRRRRRRK...",
        "....KRRRRRRK....",
        ".....KRRRRK.....",
        "......KRRK......",
        ".......KK.......",
        "................",
        "................",
    ]
    save_png("heart.png", heart, PAL)


# ---------------------------------------------------------------------------
# Rich 16-bit Scenery & Goal Props
# ---------------------------------------------------------------------------
def generate_scenery():
    ftop = [
        "......KKKK......",
        ".....KGLLGK.....",
        "....KGGLLGGK....",
        "....KGGGGGGK....",
        ".....KGGGGK.....",
        "......KKKK......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
        ".......CC.......",
    ]
    save_png("flagpole_top.png", ftop, PAL)

    frod = make_grid(16, 16, ".")
    paint_rect(frod, 7, 0, 2, 16, "C")
    paint_rect(frod, 7, 0, 1, 16, "W")
    save_png("flagpole_rod.png", frod, PAL)

    flag = make_grid(16, 16, ".")
    for y in range(1, 14):
        w = max(2, 15 - y)
        for x in range(16 - w, 16):
            flag[y][x] = "R" if y < 8 else "r"
    paint_rect(flag, 9, 4, 4, 4, "Y")
    save_png("flag.png", flag, PAL)

    # Detailed 48x48 Castle with roof banner and stone trim
    castle = make_grid(48, 48, ".")
    for bx in (14, 20, 26, 32):
        paint_rect(castle, bx, 4, 4, 4, "T")
        paint_rect(castle, bx, 4, 4, 1, "K")
    paint_rect(castle, 14, 8, 20, 14, "T")
    paint_rect(castle, 14, 8, 20, 1, "K")
    # Red banner on top
    paint_rect(castle, 23, 0, 1, 4, "K")
    paint_rect(castle, 24, 0, 5, 3, "R")
    # Windows
    paint_rect(castle, 17, 11, 5, 7, "K")
    paint_rect(castle, 18, 12, 3, 5, "b")
    paint_rect(castle, 26, 11, 5, 7, "K")
    paint_rect(castle, 27, 12, 3, 5, "b")
    # Lower battlements
    for bx in range(4, 44, 6):
        paint_rect(castle, bx, 20, 4, 4, "T")
        paint_rect(castle, bx, 20, 4, 1, "K")
    paint_rect(castle, 4, 24, 40, 24, "T")
    paint_rect(castle, 4, 24, 40, 1, "K")
    for y in range(28, 48, 4):
        for x in range(4, 44):
            castle[y][x] = "t"
    # Archway door with stone trim
    paint_rect(castle, 17, 30, 14, 18, "c")
    paint_rect(castle, 19, 32, 10, 16, "K")
    paint_rect(castle, 21, 30, 6, 2, "K")
    save_png("castle.png", castle, PAL)

    # Fluffy 48x20 Cloud with soft blue-gray under-shading
    cloud = make_grid(48, 20, ".")
    for (cx, cy, rx, ry) in [(12, 12, 9, 6), (24, 8, 11, 7), (36, 12, 9, 6)]:
        for y in range(20):
            for x in range(48):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    cloud[y][x] = "W"
    for y in range(14, 19):
        for x in range(48):
            if cloud[y][x] == "W":
                cloud[y][x] = "C"
    for y in range(1, 19):
        for x in range(1, 47):
            if cloud[y][x] == "." and (
                cloud[y - 1][x] in ("W", "C")
                or cloud[y + 1][x] in ("W", "C")
                or cloud[y][x - 1] in ("W", "C")
                or cloud[y][x + 1] in ("W", "C")
            ):
                cloud[y][x] = "Q"
    save_png("bg_cloud.png", cloud, PAL)

    # Lush rounded 36x16 Bush
    bush = make_grid(36, 16, ".")
    for (cx, cy, rx, ry) in [(9, 11, 7, 4), (18, 8, 9, 6), (27, 11, 7, 4)]:
        for y in range(16):
            for x in range(36):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    bush[y][x] = "G"
    for y in range(2, 15):
        for x in range(2, 34):
            if bush[y][x] == "G" and bush[y - 1][x] == ".":
                bush[y][x] = "L"
                bush[y + 1][x] = "L"
            elif bush[y][x] == "G" and y >= 12:
                bush[y][x] = "g"
    save_png("bg_bush.png", bush, PAL)

    # Classic rounded Spotted Hill (48x24)
    hill = make_grid(48, 24, ".")
    for y in range(3, 24):
        norm = (y - 3) / 21.0
        half_w = int(3 + math.sqrt(norm) * 20)
        for x in range(max(0, 24 - half_w), min(48, 24 + half_w)):
            hill[y][x] = "G" if x < 26 else "g"
        if 0 <= 24 - half_w < 48:
            hill[y][24 - half_w] = "K"
        if 0 <= 24 + half_w - 1 < 48:
            hill[y][24 + half_w - 1] = "K"
    for (sx, sy) in [(17, 12), (28, 15), (21, 18)]:
        paint_rect(hill, sx, sy, 3, 2, "L")
    save_png("bg_hill.png", hill, PAL)

    # Glowing Crystal cluster for Cavern (16x16)
    crystal = make_grid(16, 16, ".")
    for (bx, top_y, w, ch) in [(3, 6, 3, "Q"), (7, 2, 4, "M"), (12, 8, 3, "Q")]:
        paint_rect(crystal, bx, top_y, w, 16 - top_y, ch)
        crystal[top_y][bx + w // 2] = "W"
    save_png("bg_crystal.png", crystal, PAL)


# ---------------------------------------------------------------------------
# 8-bit Chiptune WAV Synthesizer (22050 Hz, 16-bit Mono)
# ---------------------------------------------------------------------------
SAMPLE_RATE = 22050


def write_wav(filename: str, samples):
    path = os.path.join(AUDIO_DIR, filename)
    clipped = [max(-32767, min(32767, int(s * 32767))) for s in samples]
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(struct.pack(f"<{len(clipped)}h", *clipped))


def note_freq(midi: int) -> float:
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def osc_square(phase: float, duty: float = 0.5) -> float:
    return 1.0 if (phase % 1.0) < duty else -1.0


def osc_triangle(phase: float) -> float:
    p = phase % 1.0
    return 4.0 * p - 1.0 if p < 0.5 else 3.0 - 4.0 * p


def synth_sweep(f0: float, f1: float, dur: float, vol: float = 0.4, duty: float = 0.5):
    n = int(SAMPLE_RATE * dur)
    out = []
    phase = 0.0
    for i in range(n):
        t = i / n
        f = f0 + (f1 - f0) * t
        env = min(1.0, i / (SAMPLE_RATE * 0.005)) * (1.0 - t * 0.65)
        phase += f / SAMPLE_RATE
        out.append(osc_square(phase, duty) * env * vol)
    return out


def synth_notes(seq, duty=0.5, vol=0.35, wave_fn=None):
    out = []
    for midi, dur in seq:
        n = int(SAMPLE_RATE * dur)
        if midi is None:
            out.extend([0.0] * n)
            continue
        f = note_freq(midi)
        phase = 0.0
        for i in range(n):
            t = i / max(1, n)
            env = min(1.0, i / (SAMPLE_RATE * 0.004)) * max(0.0, 1.0 - max(0.0, (t - 0.72) / 0.28))
            phase += f / SAMPLE_RATE
            val = wave_fn(phase) if wave_fn else osc_square(phase, duty)
            out.append(val * env * vol)
    return out


def synth_noise(dur: float, vol: float = 0.35, decay: float = 4.0):
    n = int(SAMPLE_RATE * dur)
    rng = random.Random(42)
    out = []
    hold = 0.0
    for i in range(n):
        if i % 3 == 0:
            hold = rng.uniform(-1.0, 1.0)
        t = i / n
        env = math.exp(-decay * t)
        out.append(hold * env * vol)
    return out


def mix_tracks(*tracks):
    length = max(len(t) for t in tracks)
    out = [0.0] * length
    for tr in tracks:
        for i, v in enumerate(tr):
            out[i] += v
    peak = max((abs(v) for v in out), default=1.0)
    if peak > 0.92:
        scale = 0.92 / peak
        out = [v * scale for v in out]
    return out


def generate_audio():
    write_wav("sfx_jump.wav", synth_sweep(260, 690, 0.16, vol=0.38, duty=0.25))
    write_wav("sfx_coin.wav", synth_notes([(83, 0.07), (88, 0.24)], duty=0.5, vol=0.40))
    write_wav("sfx_stomp.wav", mix_tracks(
        synth_sweep(340, 110, 0.11, vol=0.45, duty=0.5),
        synth_noise(0.06, vol=0.25, decay=8.0),
    ))
    write_wav("sfx_brick.wav", mix_tracks(
        synth_noise(0.18, vol=0.45, decay=5.0),
        synth_sweep(210, 75, 0.14, vol=0.35, duty=0.5),
    ))
    write_wav("sfx_bump.wav", synth_sweep(170, 95, 0.09, vol=0.42, duty=0.5))
    write_wav("sfx_powerup.wav", synth_notes([(60, 0.06), (64, 0.06), (67, 0.06), (72, 0.06), (76, 0.06), (79, 0.06), (84, 0.18)], duty=0.25, vol=0.38))
    write_wav("sfx_fireball.wav", synth_sweep(780, 290, 0.09, vol=0.32, duty=0.25))
    write_wav("sfx_hurt.wav", synth_notes([(67, 0.06), (64, 0.06), (60, 0.06), (55, 0.14)], duty=0.5, vol=0.40))
    write_wav("sfx_1up.wav", synth_notes([(64, 0.07), (67, 0.07), (76, 0.07), (72, 0.07), (74, 0.07), (79, 0.16)], duty=0.25, vol=0.38))

    win_lead = [
        (60, 0.10), (64, 0.10), (67, 0.10), (72, 0.10), (76, 0.10), (79, 0.22), (76, 0.22),
        (62, 0.10), (65, 0.10), (69, 0.10), (74, 0.10), (77, 0.10), (81, 0.22), (77, 0.22),
        (64, 0.10), (67, 0.10), (71, 0.10), (76, 0.10), (79, 0.10), (83, 0.30), (84, 0.55),
    ]
    write_wav("sfx_flagpole.wav", synth_notes(win_lead, duty=0.25, vol=0.40))
    write_wav("sfx_gameover.wav", synth_notes([(67, 0.18), (64, 0.18), (60, 0.22), (65, 0.16), (62, 0.16), (59, 0.22), (60, 0.55)], duty=0.5, vol=0.38))

    s = 0.10
    melody = [
        (76, s*2), (76, s*2), (None, s), (76, s*2), (None, s), (72, s), (76, s*2), (79, s*3), (None, s), (67, s*2), (None, s*2),
        (72, s*2), (None, s), (67, s*2), (None, s), (64, s*2), (None, s), (69, s*2), (71, s*2), (70, s), (69, s*2),
        (67, s*1.5), (76, s*1.5), (79, s*1.5), (81, s*2), (77, s), (79, s*2), (76, s*2), (72, s), (74, s), (71, s*2.5),
        (72, s*2), (None, s), (67, s*2), (None, s), (64, s*2), (None, s), (69, s*2), (71, s*2), (70, s), (69, s*2),
        (67, s*1.5), (76, s*1.5), (79, s*1.5), (81, s*2), (77, s), (79, s*2), (76, s*2), (72, s), (74, s), (71, s*2.5),
        (None, s*2), (79, s), (78, s), (77, s), (75, s*2), (76, s*2), (None, s), (68, s), (69, s), (72, s*2), (69, s), (72, s), (74, s*2),
        (None, s*2), (79, s), (78, s), (77, s), (75, s*2), (76, s*2), (None, s), (84, s*2), (84, s), (84, s*3), (None, s*2),
        (76, s*2), (72, s*2), (67, s*2), (None, s), (68, s*2), (69, s*2), (77, s*2), (77, s), (69, s*2), (None, s*2),
    ]
    lead_track = synth_notes(melody, duty=0.25, vol=0.28)
    total_dur = len(lead_track) / SAMPLE_RATE

    bass_pattern = [48, 55, 52, 55, 45, 52, 41, 48, 43, 50, 48, 55, 43, 47, 48, 43]
    bass_seq = []
    step_d = 0.20
    steps = int(total_dur / step_d)
    for i in range(steps):
        bass_seq.append((bass_pattern[i % len(bass_pattern)], step_d))
    bass_track = synth_notes(bass_seq, vol=0.30, wave_fn=osc_triangle)

    drum_track = [0.0] * len(lead_track)
    hit_samples = synth_noise(0.045, vol=0.12, decay=10.0)
    beat_samples = int(SAMPLE_RATE * 0.20)
    for pos in range(0, len(drum_track), beat_samples):
        for j, v in enumerate(hit_samples):
            if pos + j < len(drum_track):
                drum_track[pos + j] += v if (pos // beat_samples) % 2 == 1 else v * 0.35

    write_wav("bgm_overworld.wav", mix_tracks(lead_track, bass_track, drum_track))

    cavern_notes = [
        (48, 0.15), (60, 0.15), (45, 0.15), (57, 0.15), (46, 0.15), (58, 0.15), (None, 0.30),
        (48, 0.15), (60, 0.15), (45, 0.15), (57, 0.15), (46, 0.15), (58, 0.15), (None, 0.30),
        (41, 0.15), (53, 0.15), (38, 0.15), (50, 0.15), (39, 0.15), (51, 0.15), (None, 0.30),
        (43, 0.15), (55, 0.15), (42, 0.15), (54, 0.15), (41, 0.15), (53, 0.15), (None, 0.30),
    ]
    write_wav("bgm_cavern.wav", synth_notes(cavern_notes, vol=0.30, wave_fn=osc_triangle))


if __name__ == "__main__":
    generate_heroes()
    generate_enemies()
    generate_tiles_and_items()
    generate_scenery()
    generate_audio()
    img_count = len([f for f in os.listdir(IMG_DIR) if f.endswith(".png")])
    aud_count = len([f for f in os.listdir(AUDIO_DIR) if f.endswith(".wav")])
    print(f"Generated {img_count} PNG sprites in {IMG_DIR}")
    print(f"Generated {aud_count} WAV audio files in {AUDIO_DIR}")
