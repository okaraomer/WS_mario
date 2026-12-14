using System;
using System.Collections.Generic;
using System.Drawing;

namespace SuperMarioClone
{
    public enum TileKind
    {
        Empty = 0,
        Ground,
        Dirt,
        Cavern,
        Brick,
        Hard,
        QuestionCoin,
        QuestionPowerup,
        Question1Up,
        QuestionStar,
        UsedBlock,
        PipeTL,
        PipeTR,
        PipeBL,
        PipeBR
    }

    public enum PowerState
    {
        Small = 0,
        Big = 1,
        Fire = 2
    }

    public enum EnemyKind
    {
        Goomba = 0,
        Koopa,
        ShellIdle,
        ShellMoving
    }

    public enum ItemKind
    {
        Mushroom = 0,
        OneUp,
        FireFlower,
        Star
    }

    public enum GamePhase
    {
        Title = 0,
        Playing,
        Paused,
        LevelClear,
        DeadDelay,
        GameOver,
        Victory
    }

    public sealed class PlayerEntity
    {
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public bool FacingRight = true;
        public bool OnGround;
        public float CoyoteTimer;
        public float JumpBufferTimer;
        public PowerState Power = PowerState.Small;
        public float InvulnTimer;
        public float StarTimer;
        public float FireCooldown;
        public float AnimTimer;
        public int WalkFrame;
        public bool Dead;
        public float DeathTimer;
        public int StompCombo;

        public float Width
        {
            get { return 12f; } // Forgiving 12px hitbox on 16px tile
        }

        public float Height
        {
            get { return Power == PowerState.Small ? 15f : 24f; }
        }
    }

    public sealed class EnemyEntity
    {
        public EnemyKind Kind;
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public bool Alive = true;
        public bool Squashed;
        public float SquashedTimer;
        public float AnimTimer;
        public int WalkFrame;
        public float ShellCooldown;
        public bool Activated;

        public float Width { get { return 14f; } }
        public float Height { get { return (Kind == EnemyKind.ShellIdle || Kind == EnemyKind.ShellMoving) ? 13f : 15f; } }
    }

    public sealed class ItemEntity
    {
        public ItemKind Kind;
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public bool Alive = true;
        public float EmergeRemaining;

        public float Width { get { return 14f; } }
        public float Height { get { return 15f; } }
    }

    public sealed class CoinEntity
    {
        public float X;
        public float Y;
        public bool Alive = true;
    }

    public sealed class FireballEntity
    {
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public bool Alive = true;
        public float AnimTimer;
    }

    public sealed class BlockBounce
    {
        public int GridX;
        public int GridY;
        public float OffsetY;
        public float VY;
    }

    public sealed class CoinPopup
    {
        public float X;
        public float Y;
        public float VY;
        public float Life;
    }

    public sealed class Particle
    {
        public float X;
        public float Y;
        public float VX;
        public float VY;
        public float Size;
        public Color Color;
        public float Life;
        public float MaxLife;
        public bool Gravity = true;
    }

    public sealed class FloatingText
    {
        public float X;
        public float Y;
        public string Text;
        public Color Color;
        public float Life;
    }

    public sealed class SceneryProp
    {
        public string Sprite;
        public float X;
        public float Y;
        public float Parallax;
    }
}
