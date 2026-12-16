using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    /// <summary>Mouche de décharge : orbite serrée autour de StinkyMan,
    /// puis piqué-éclair en ligne verrouillée et retraite immédiate.
    /// Blessée, elle s'affole et file vers son coin. L'Aura et le coca
    /// (sucre) la rendent collante : orbite plus serrée et piqués plus
    /// fréquents — parfait pour les regrouper puis roter en zone.
    /// Faiblesse : le dash latéral pendant le piqué verrouillé.</summary>
    public class Mouche : Enemy
    {
        private enum State { Orbit, Sting, Retreat, Panic }
        private State state = State.Orbit;
        private float timer = 0f;
        private Vector2 stingDir = Vector2.Zero;
        private readonly Vector2 home;
        private readonly float phase;

        protected override float SenseRadius => 390f;
        protected override float MemoryDuration => 1.6f; // mémoire de mouche
        protected override int AuraReaction => 1;

        public Mouche(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 20;
            Speed = 105f;
            Scale = 0.18f;
            home = startPosition;
            phase = (startPosition.X + startPosition.Y) % 6.28f;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            state = State.Panic;
            timer = 0f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 dir = Vector2.Zero;
            bool sucre = player.SodaBoostTimer > 0f || player.IsAuraActive;

            switch (state)
            {
                case State.Panic: // affolée : file vers son coin en zigzag
                    dir = DirTo(Position, home);
                    Vector2 perpP = new Vector2(-dir.Y, dir.X);
                    Position += (dir + perpP * (float)Math.Sin(timer * 22f) * 0.8f)
                                * Speed * 1.9f * dt;
                    if (timer > 0.8f) { state = State.Orbit; timer = 0f; }
                    break;
                case State.Orbit:
                    if (!IsAlerted)
                    {
                        // Ronde paresseuse autour de son coin de décharge
                        Vector2 rond = home + new Vector2(
                            (float)Math.Cos(timer * 1.9f + phase) * 60f,
                            (float)Math.Sin(timer * 2.6f + phase) * 34f);
                        dir = DirTo(Position, rond);
                        Position += dir * Speed * 0.7f * dt;
                        break;
                    }
                    float radius = sucre ? 58f : 82f;
                    float angle = timer * (sucre ? 4.4f : 3.4f) + phase;
                    Vector2 orbit = player.Position + new Vector2(
                        (float)Math.Cos(angle), (float)Math.Sin(angle) * 0.72f) * radius;
                    dir = DirTo(Position, orbit);
                    Position += dir * Speed * 1.55f * dt;
                    if (timer > (sucre ? 0.85f : 1.25f))
                    {
                        // Piqué verrouillé sur la position actuelle :
                        // bouger latéralement suffit à l'éviter
                        stingDir = DirTo(Position, player.Position);
                        state = State.Sting;
                        timer = 0f;
                    }
                    break;
                case State.Sting:
                    dir = stingDir;
                    Position += dir * 360f * dt;
                    if (timer > 0.34f) { state = State.Retreat; timer = 0f; }
                    break;
                case State.Retreat:
                    dir = DirTo(player.Position, Position);
                    Position += dir * Speed * 1.5f * dt;
                    if (timer > 0.45f) { state = State.Orbit; timer = 0f; }
                    break;
            }

            // Petit rebond vertical de vol
            Position += new Vector2(0, (float)Math.Sin(timer * 10f + phase) * 16f * dt);
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 34, Game1.VirtualWidth - 84),
                MathHelper.Clamp(Position.Y, 60, Game1.VirtualHeight - 84));
            Animate(gameTime, dir, state == State.Sting ? 40 : 70);
        }
    }
}
