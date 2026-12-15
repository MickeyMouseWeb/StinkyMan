using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    /// <summary>Boss du donjon fromagerie : l'aspirateur géant de CleanMan.
    /// Charge, aspire le joueur, invoque des mouches à mi-vie.</summary>
    public class BossVacuum : VacuumBot
    {
        public bool SummonedFlies { get; set; } = false;
        private float chargeTimer = 3f;
        private Vector2 chargeDir = Vector2.Zero;
        private float charging = 0f;

        public BossVacuum(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 420;
            Speed = 55f;
            Scale = 0.55f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();

            if (charging > 0)
            {
                charging -= dt;
                Position += chargeDir * 320f * dt;
            }
            else
            {
                // Aspiration : attire le joueur quand il est proche
                if (dist < 260f) player.Position -= toPlayer * 55f * dt;
                Position += toPlayer * Speed * dt;
                chargeTimer -= dt;
                if (chargeTimer <= 0 && dist > 120f)
                {
                    chargeDir = toPlayer;
                    charging = 0.7f;
                    chargeTimer = Health < 210 ? 2.2f : 3.5f;
                }
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 40, Game1.VirtualWidth - 160),
                MathHelper.Clamp(Position.Y, 60, Game1.VirtualHeight - 160));
        }
    }
}
