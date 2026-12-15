using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    public class ParfumGirl : Enemy
    {
        private float patrolTimer = 0f;
        private float shootTimer = 0f;
        private Vector2 moveDir = new Vector2(-1, 0);
        private readonly float patrolCenterX;
        private const float PatrolRange = 110f;

        public ParfumGirl(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 60;
            Speed = 70f;
            patrolCenterX = startPosition.X;
        }

        protected override void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;

            GameSounds.ParfumGirlEw?.Play();
            hurtSoundCooldown = 0.55f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            patrolTimer += dt;
            if (patrolTimer >= 2.2f)
            {
                moveDir = -moveDir;
                patrolTimer = 0f;
            }

            // Ne jamais patrouiller dans un obstacle : demi-tour aux bornes
            if (Position.X < patrolCenterX - PatrolRange) moveDir = new Vector2(1, 0);
            else if (Position.X > patrolCenterX + PatrolRange) moveDir = new Vector2(-1, 0);

            Position += moveDir * Speed * dt;
            currentDirection = moveDir.X < 0 ? 2 : 3;

            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 180)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }

            SourceRectangle = new Rectangle(
                currentFrame * frameWidth,
                currentDirection * frameHeight,
                frameWidth,
                frameHeight);

            // Tire un nuage de parfum rose si StinkyMan est à portée.
            shootTimer += dt;
            float dist = Vector2.Distance(Position, player.Position);

            if (dist < 260f && shootTimer >= 1.8f)
            {
                Vector2 aim = player.Hitbox.Center.ToVector2() - Hitbox.Center.ToVector2();
                if (aim != Vector2.Zero) aim.Normalize();

                Projectiles.Add(new EnemyProjectile(
                    projectileTexture,
                    Hitbox.Center.ToVector2(),
                    aim * 140f,
                    1.4f,
                    12,
                    Color.HotPink));

                GameSounds.ParfumSpray?.Play();
                shootTimer = 0f;
            }
        }
    }
}