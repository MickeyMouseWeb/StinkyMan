using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>ParfumGirl (mob) : dégoûtée, elle garde ses distances.
    /// Elle patrouille son secteur, recule en hurlant si StinkyMan colle,
    /// strafe à mi-distance et vaporise en anticipant sa course. Elle
    /// esquive les rots d'un pas de côté. L'Aura (odeur de benne) la
    /// repousse et lui fait perdre sa cible : elle ne tire plus qu'à
    /// bout portant. Faiblesse : la coincer contre un mur, ou Aura +
    /// approche tranquille.</summary>
    public class ParfumGirl : Enemy
    {
        private float shootTimer = 0.9f;
        private float retreatTimer = 0f;
        private readonly float patrolCenterX;
        private const float PatrolRange = 110f;

        protected override float SenseRadius => 400f;
        protected override float MemoryDuration => 3.5f;
        protected override int AuraReaction => -1;

        public ParfumGirl(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 60;
            Speed = 78f;
            patrolCenterX = startPosition.X;
        }

        protected override void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;
            GameSounds.ParfumGirlEw?.Play();
            hurtSoundCooldown = 0.55f;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            retreatTimer = 0.7f; // recul dégoûté, puis elle revaporise
            shootTimer = Math.Min(shootTimer, 0.55f);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            shootTimer -= dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            Vector2 dir = Vector2.Zero;
            bool hidden = PlayerHiddenByAura(player);

            if (IsAlerted && UpdateDodge(dt, player, 200f, 2.3f))
            {
                Animate(gameTime, DirTo(Position, player.Position), 90);
                return;
            }

            if (retreatTimer > 0f)
            {
                retreatTimer -= dt;
                dir = DirTo(player.Position, Position);
                Position += dir * Speed * 1.7f * dt;
            }
            else if (IsAlerted && !hidden)
            {
                Vector2 toward = DirTo(Position, player.Position);
                Vector2 perp = new Vector2(-toward.Y, toward.X);
                if (dist < 125f) dir = -toward;                       // trop près : fuite
                else if (dist > 255f) dir = toward;                   // trop loin : approche
                else dir = perp * (Math.Sin(shootTimer * 2.1f) >= 0 ? 1f : -1f); // strafe
                float speed = dist < 125f ? Speed * 1.45f : Speed;
                Position += dir * speed * dt;
            }
            else if (hidden && dist < 300f)
            {
                // Odeur de benne insupportable : elle s'éloigne sans tirer
                dir = DirTo(player.Position, Position);
                Position += dir * Speed * 1.2f * dt;
            }
            else
            {
                // Patrouille de secteur, demi-tour aux bornes
                float t = (float)gameTime.TotalGameTime.TotalSeconds;
                dir = new Vector2(Math.Sin(t * 0.55f + patrolCenterX) >= 0 ? 1 : -1, 0);
                if (Position.X < patrolCenterX - PatrolRange) dir = new Vector2(1, 0);
                else if (Position.X > patrolCenterX + PatrolRange) dir = new Vector2(-1, 0);
                Position += dir * Speed * 0.75f * dt;
            }

            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 104),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 104));

            // Vaporise en anticipant la course, seulement si elle le voit
            if (IsAlerted && !hidden && dist < 330f && dist > 55f && shootTimer <= 0f)
            {
                Vector2 aim = DirTo(Hitbox.Center.ToVector2(),
                    PredictedPlayerPos(0.28f) + new Vector2(24, 30));
                Projectiles.Add(new EnemyProjectile(
                    projectileTexture, Hitbox.Center.ToVector2(),
                    aim * 150f, 1.5f, 12, Color.HotPink));
                GameSounds.ParfumSpray?.Play();
                shootTimer = 1.9f;
            }
            Animate(gameTime, dir != Vector2.Zero ? dir : DirTo(Position, player.Position), 150);
        }
    }
}
