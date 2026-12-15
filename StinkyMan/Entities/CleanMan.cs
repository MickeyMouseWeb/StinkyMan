using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    public class CleanMan : Enemy
    {
        private float attackTimer = 0f;

        public CleanMan(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 200;
            Speed = 85f;
            Scale = 0.28f;
        }

        protected override void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;

            GameSounds.CleanManHurt?.Play();
            hurtSoundCooldown = 0.5f;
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
                frameWidth,
                frameHeight);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector2 dir = player.Position - Position;

            if (dir != Vector2.Zero)
            {
                dir.Normalize();
                Position += dir * Speed * dt;

                int walkDir = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3)
                    : (dir.Y < 0 ? 1 : 0);

                AnimateWalk(gameTime, walkDir);
            }

            attackTimer += dt;

            if (attackTimer >= 1.4f)
            {
                Vector2 aim = player.Hitbox.Center.ToVector2() - Hitbox.Center.ToVector2();
                if (aim != Vector2.Zero) aim.Normalize();

                Projectiles.Add(new EnemyProjectile(
                    projectileTexture,
                    Hitbox.Center.ToVector2(),
                    aim * 190f,
                    1.8f,
                    18,
                    Color.Cyan));

                GameSounds.CleanManShoot?.Play();
                attackTimer = 0f;
            }
        }
    }
}