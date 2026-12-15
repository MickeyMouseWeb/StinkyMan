using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Mouche de décharge : vole en sinusoïde autour de StinkyMan, pique au contact.</summary>
    public class Mouche : Enemy
    {
        private float flightTimer = 0f;

        public Mouche(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 20;
            Speed = 95f;
            Scale = 0.18f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            flightTimer += dt;

            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            Vector2 dir = Vector2.Zero;
            if (dist > 30f)
            {
                toPlayer.Normalize();
                Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
                dir = toPlayer + perp * (float)Math.Sin(flightTimer * 5f) * 0.9f;
                dir.Normalize();
                Position += dir * Speed * dt;
            }
            // Petit rebond vertical de vol
            Position += new Vector2(0, (float)Math.Sin(flightTimer * 10f) * 18f * dt);

            currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                ? (dir.X < 0 ? 2 : 3)
                : (dir.Y < 0 ? 1 : 0);

            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 70)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            SourceRectangle = new Rectangle(currentFrame * frameWidth, currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }
}
