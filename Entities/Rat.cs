using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Rat d'égout : rapide, fonce en zigzag quand StinkyMan approche.</summary>
    public class Rat : Enemy
    {
        private float zigzagTimer = 0f;
        private readonly Random rng = new Random();

        public Rat(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 30;
            Speed = 135f;
            Scale = 0.20f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            zigzagTimer += dt;

            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            Vector2 dir;
            if (dist < 300f && dist > 4f)
            {
                toPlayer.Normalize();
                // Zigzag perpendiculaire, imprévisible
                Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
                dir = toPlayer + perp * (float)Math.Sin(zigzagTimer * 9f) * 0.7f;
                dir.Normalize();
                Position += dir * Speed * dt;
            }
            else
            {
                dir = new Vector2((float)Math.Sin(zigzagTimer * 0.7f), (float)Math.Cos(zigzagTimer * 0.5f));
                Position += dir * Speed * 0.35f * dt;
            }

            currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                ? (dir.X < 0 ? 2 : 3)
                : (dir.Y < 0 ? 1 : 0);

            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 110)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            SourceRectangle = new Rectangle(currentFrame * frameWidth, currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }
}
