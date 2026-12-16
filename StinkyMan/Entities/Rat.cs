using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    /// <summary>Rat d'égout : bête de territoire qui chasse au nez.
    /// Zigzag imprévisible vers la dernière position sentie ; s'il perd
    /// l'odeur, il renifle sur place puis rentre chez lui. Blessé, il
    /// détale en sens inverse (scatter) ; presque mort, il fuit dès que
    /// StinkyMan colle. L'Aura (odeur de benne) l'attire de loin : c'est
    /// un parfum de maison pour lui. Faiblesse : rot pendant sa fuite
    /// rectiligne, ou l'attirer en groupe avec l'Aura puis roter en zone.</summary>
    public class Rat : Enemy
    {
        private float zigzagTimer = 0f;
        private readonly Vector2 home;
        protected float ScatterTimer { get; set; } = 0f;
        private Vector2 scatterDir = Vector2.Zero;

        protected override float SenseRadius => 320f;
        protected override float MemoryDuration => 2.5f;
        protected override int AuraReaction => 1; // la benne l'attire

        public Rat(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 30;
            Speed = 135f;
            Scale = 0.40f; // feuille 512
            home = startPosition;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            // Panique : détale à l'opposé de l'agresseur, en ligne droite
            ScatterTimer = 0.45f;
            scatterDir = DirTo(player.Position, Position);
            if (scatterDir == Vector2.Zero) scatterDir = new Vector2(1, 0);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            zigzagTimer += dt;
            Vector2 dir;

            if (ScatterTimer > 0f)
            {
                ScatterTimer -= dt;
                dir = scatterDir;
                Position += dir * Speed * 1.55f * dt;
            }
            else if (Health <= 12 && Vector2.Distance(Position, player.Position) < 95f
                     && IsAlerted)
            {
                // Presque mort : la peur gagne, il fuit vers son territoire
                dir = DirTo(player.Position, home == Position ? Position + new Vector2(1, 0) : home);
                if (dir == Vector2.Zero) dir = DirTo(player.Position, Position);
                Position += dir * Speed * 1.3f * dt;
            }
            else if (IsAlerted)
            {
                // Fonce en zigzag vers la dernière odeur connue ; arrivé
                // sans retrouver StinkyMan, il renifle en petit cercle.
                Vector2 toTarget = LastKnownPlayerPos - Position;
                float dist = toTarget.Length();
                if (dist > 26f)
                {
                    toTarget.Normalize();
                    Vector2 perp = new Vector2(-toTarget.Y, toTarget.X);
                    dir = toTarget + perp * (float)Math.Sin(zigzagTimer * 9f) * 0.7f;
                    dir.Normalize();
                    Position += dir * Speed * dt;
                }
                else
                {
                    dir = new Vector2((float)Math.Cos(zigzagTimer * 6f),
                                      (float)Math.Sin(zigzagTimer * 6f));
                    Position += dir * Speed * 0.4f * dt;
                }
            }
            else
            {
                // Patrouille de territoire autour de son coin
                Vector2 wander = home + new Vector2(
                    (float)Math.Sin(zigzagTimer * 0.7f) * 85f,
                    (float)Math.Cos(zigzagTimer * 0.53f) * 55f);
                dir = DirTo(Position, wander);
                Position += dir * Speed * 0.35f * dt;
            }

            Position = new Vector2(
                MathHelper.Clamp(Position.X, 36, Game1.VirtualWidth - 90),
                MathHelper.Clamp(Position.Y, 62, Game1.VirtualHeight - 90));
            Animate(gameTime, dir, ScatterTimer > 0f ? 60 : 110);
        }
    }
}
