using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>CleanMan en combat : maniaque du contrôle, il ne colle
    /// jamais. Il tient sa distance de tir, strafe, tire des rafales de
    /// désinfectant en anticipant la course, et esquive les rots d'un
    /// pas de côté sec. L'Aura le rend aveugle : il tire sur la dernière
    /// position connue. Sous 1/3 de vie, il perd son calme : plus vite,
    /// rafales de 3. Faiblesse : Aura + contournement, ou charge frontale
    /// pendant sa rafale.</summary>
    public class CleanMan : Enemy
    {
        private float burstTimer = 1.1f;
        private int burstLeft = 0;
        private float burstGap = 0f;
        private float strafeSign = 1f;
        private readonly Random rng = new Random();

        protected override float SenseRadius => 540f;
        protected override float MemoryDuration => 4f;
        protected override int AuraReaction => -1;

        public CleanMan(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 200;
            Speed = 88f;
            Scale = 0.28f;
        }

        protected override void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;
            GameSounds.CleanManHurt?.Play();
            hurtSoundCooldown = 0.5f;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            strafeSign = -strafeSign; // change de sens de strafe, imprévisible
        }

        // Anime la démarche de CleanMan pendant le combat ou les cinématiques.
        public void AnimateWalk(GameTime gameTime, int direction)
        {
            currentDirection = direction;
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 140)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            SourceRectangle = new Rectangle(
                currentFrame * frameWidth,
                currentDirection * frameHeight,
                frameWidth, frameHeight);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            bool enraged = Health <= 66;
            bool hidden = PlayerHiddenByAura(player);
            Vector2 target = hidden ? LastKnownPlayerPos : player.Position;
            Vector2 toTarget = target - Position;
            float dist = toTarget.Length();
            Vector2 toward = DirTo(Position, target);
            Vector2 perp = new Vector2(-toward.Y, toward.X);

            // Esquive de rot, ou pas de côté si StinkyMan charge sur lui
            bool dodged = UpdateDodge(dt, player, 235f, enraged ? 1.1f : 1.6f);
            if (!dodged && player.IsCharging && dist < 210f
                && Vector2.Dot(player.ChargeDir, DirTo(player.Position, Position)) > 0.7f)
            {
                Position += perp * strafeSign * 230f * dt;
                dodged = true;
            }

            if (!dodged)
            {
                Vector2 move = dist > 250f ? toward
                    : dist < 175f ? -toward
                    : perp * strafeSign;
                Position += move * Speed * (enraged ? 1.35f : 1f) * dt;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 110),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 110));

            // Rafales : visée anticipée s'il voit, dernière position sinon
            burstTimer -= dt;
            if (burstLeft > 0)
            {
                burstGap -= dt;
                if (burstGap <= 0f)
                {
                    burstGap = 0.22f;
                    burstLeft--;
                    Vector2 aimPoint = hidden
                        ? LastKnownPlayerPos + new Vector2(24, 30)
                        : PredictedPlayerPos(0.30f) + new Vector2(24, 30);
                    Vector2 aim = DirTo(Hitbox.Center.ToVector2(), aimPoint);
                    float spread = hidden ? (float)(rng.NextDouble() - 0.5) * 0.35f : 0f;
                    float a = (float)Math.Atan2(aim.Y, aim.X) + spread;
                    Projectiles.Add(new EnemyProjectile(
                        projectileTexture, Hitbox.Center.ToVector2(),
                        new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 205f,
                        1.8f, 14, Color.Cyan));
                    GameSounds.CleanManShoot?.Play();
                }
            }
            else if (burstTimer <= 0f && IsAlerted && dist < 480f)
            {
                burstLeft = enraged ? 3 : 2;
                burstGap = 0f;
                burstTimer = enraged ? 1.5f : 2.1f;
            }

            Animate(gameTime, toward, enraged ? 95 : 140);
        }
    }
}
