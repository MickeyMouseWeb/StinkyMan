using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    public class VacuumBot : Enemy
    {
        private float contactDamageCooldown = 0f;
        private SoundEffectInstance vacuumMoveInstance;

        public VacuumBot(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 45;
            Speed = 95f;
            Scale = 0.22f;
            SourceRectangle = new Rectangle(0, 2 * frameHeight, frameWidth, frameHeight);

            if (GameSounds.VacuumMove != null)
            {
                vacuumMoveInstance = GameSounds.VacuumMove.CreateInstance();
                vacuumMoveInstance.IsLooped = true;
                vacuumMoveInstance.Volume = 0.22f;
            }
        }

        public override void Update(GameTime gameTime, Player player)
        {
            if (!IsActive)
            {
                StopMotor();
                return;
            }

            base.Update(gameTime, player);

            if (!IsActive)
                StopMotor();
        }

        protected override void OnHurt()
        {
            // Pas de son générique quand le robot est touché.
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (contactDamageCooldown > 0) contactDamageCooldown -= dt;

            Vector2 toPlayer = player.Position - Position;
            bool isChasing = toPlayer.Length() < 320f && toPlayer != Vector2.Zero;

            if (isChasing)
            {
                toPlayer.Normalize();
                Position += toPlayer * Speed * dt;
            }

            SetVacuumMotor(isChasing);

            foreach (var cloud in player.ActiveClouds)
            {
                if (cloud.IsActive &&
                    !cloud.IsOffensive &&
                    Vector2.Distance(cloud.Position, Hitbox.Center.ToVector2()) < 30f)
                {
                    cloud.IsActive = false;
                    GameSounds.VacuumSuck?.Play();
                }
            }

            if (contactDamageCooldown <= 0 && Hitbox.Intersects(player.Hitbox))
            {
                player.TakeDamage(15, Hitbox.Center.ToVector2());
                contactDamageCooldown = 0.8f;

                if (toPlayer != Vector2.Zero)
                    Position -= toPlayer * 16f;
            }

            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;

            if (animationTimer >= 160)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }

            int row = toPlayer.X < 0 ? 2 : 3;

            SourceRectangle = new Rectangle(
                currentFrame * frameWidth,
                row * frameHeight,
                frameWidth,
                frameHeight);
        }

        private void SetVacuumMotor(bool shouldRun)
        {
            if (vacuumMoveInstance == null) return;

            if (shouldRun)
            {
                if (vacuumMoveInstance.State == SoundState.Stopped)
                    vacuumMoveInstance.Play();
            }
            else if (vacuumMoveInstance.State != SoundState.Stopped)
            {
                vacuumMoveInstance.Stop();
            }
        }

        public void StopMotor()
        {
            if (vacuumMoveInstance != null &&
                vacuumMoveInstance.State != SoundState.Stopped)
            {
                vacuumMoveInstance.Stop();
            }
        }
    }
}