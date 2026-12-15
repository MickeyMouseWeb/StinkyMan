using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Rat de fromage : plus gros, plus rapide, fonce droit.</summary>
    public class RatFromage : Rat
    {
        public RatFromage(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 70;
            Speed = 175f;
            Scale = 0.30f;
        }
    }

    /// <summary>Chauve-souris : tourne en cercle puis plonge sur StinkyMan.</summary>
    public class ChauveSouris : Enemy
    {
        private float timer = 0f;
        private Vector2 diveDir = Vector2.Zero;
        private float diving = 0f;

        public ChauveSouris(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 35;
            Speed = 120f;
            Scale = 0.22f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            Vector2 dir;
            if (diving > 0)
            {
                diving -= dt;
                dir = diveDir;
                Position += dir * 330f * dt;
            }
            else
            {
                if (dist > 0) toPlayer.Normalize();
                Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
                dir = perp + toPlayer * 0.35f;
                dir.Normalize();
                Position += dir * Speed * dt;
                if (timer > 2.6f && dist < 300f && dist > 40f)
                {
                    diveDir = toPlayer;
                    diving = 0.55f;
                    timer = 0f;
                }
            }
            currentDirection = System.Math.Abs(dir.X) > System.Math.Abs(dir.Y)
                ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 80)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Mouche toxique : garde ses distances et crache des projectiles verts.</summary>
    public class MoucheToxique : Mouche
    {
        private float shootTimer = 1.5f;

        public MoucheToxique(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 40;
            Speed = 80f;
            Scale = 0.24f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            base.UpdateBehavior(gameTime, player);
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            shootTimer -= dt;
            Vector2 toPlayer = player.Position - Position;
            if (shootTimer <= 0 && toPlayer.Length() < 340f && toPlayer.Length() > 60f)
            {
                toPlayer.Normalize();
                Projectiles.Add(new EnemyProjectile(projectileTexture,
                    Position + new Vector2(20, 20), toPlayer * 230f, 2.5f, 12,
                    new Color(110, 225, 55)));
                shootTimer = 2.2f;
            }
        }
    }

    /// <summary>Araignée de crasse : immobile au plafond, descend quand on passe
    /// dessous, crache une toile qui ralentit, remonte si on s'éloigne.</summary>
    public class AraigneeCrasse : Enemy
    {
        private enum State { Ceiling, Dropping, Hunting, Rising }
        private State state = State.Ceiling;
        private float timer = 0f;
        private float webTimer = 2f;
        private readonly Vector2 home;

        public AraigneeCrasse(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 55;
            Speed = 105f;
            Scale = 0.26f;
            home = pos;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            Vector2 dir = Vector2.Zero;

            switch (state)
            {
                case State.Ceiling:
                    // Pend au plafond, se balance, attend le passage
                    Position = home + new Vector2((float)Math.Sin(timer * 1.6f) * 14f, 0);
                    if (dist < 150f) state = State.Dropping;
                    break;
                case State.Dropping:
                    Position += new Vector2(0, 260f * dt);
                    if (timer > 0.45f) { state = State.Hunting; timer = 0f; }
                    break;
                case State.Hunting:
                    if (dist > 30f)
                    {
                        dir = toPlayer; dir.Normalize();
                        // Avance par à-coups, comme une vraie araignée
                        float burst = (Math.Sin(timer * 7f) > 0.2) ? 1.5f : 0.25f;
                        Position += dir * Speed * burst * dt;
                    }
                    webTimer -= dt;
                    if (webTimer <= 0 && dist < 300f && dist > 70f)
                    {
                        Vector2 aim = toPlayer; aim.Normalize();
                        Projectiles.Add(new EnemyProjectile(projectileTexture,
                            Position + new Vector2(20, 20), aim * 200f, 2f, 6, Color.White));
                        webTimer = 2.8f;
                    }
                    if (dist > 380f) state = State.Rising;
                    break;
                case State.Rising:
                    Position += (home - Position) * 2.2f * dt;
                    if (Vector2.Distance(Position, home) < 12f) state = State.Ceiling;
                    break;
            }
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= (state == State.Hunting ? 70 : 160))
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Fromage vivant : saute vers le joueur, se divise en deux
    /// petits fromages à sa mort, explose en puanteur quand il est acculé.</summary>
    public class FromageVivant : Enemy
    {
        private float hopTimer = 0f;
        private Vector2 hopDir = Vector2.Zero;
        public bool IsMini { get; set; } = false;
        public bool SplitDone { get; set; } = false;

        public FromageVivant(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 60;
            Speed = 150f;
            Scale = 0.26f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            hopTimer += dt;
            // Cycle : accroupi 0,7 s, saut 0,35 s, atterrissage
            float phase = hopTimer % 1.05f;
            if (phase < dt && hopTimer > dt)
            {
                Vector2 toPlayer = player.Position - Position;
                if (toPlayer.Length() > 0) toPlayer.Normalize();
                // Vise légèrement à côté, imprévisible
                float angle = (float)(new Random().NextDouble() - 0.5) * 0.7f;
                hopDir = new Vector2(
                    toPlayer.X * (float)Math.Cos(angle) - toPlayer.Y * (float)Math.Sin(angle),
                    toPlayer.X * (float)Math.Sin(angle) + toPlayer.Y * (float)Math.Cos(angle));
                currentDirection = Math.Abs(hopDir.X) > Math.Abs(hopDir.Y)
                    ? (hopDir.X < 0 ? 2 : 3) : (hopDir.Y < 0 ? 1 : 0);
            }
            if (phase >= 0.7f)
                Position += hopDir * Speed * (IsMini ? 1.3f : 1f) * dt;
            currentFrame = phase < 0.7f ? 0 : (phase < 0.88f ? 1 : 2);
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }
}

namespace StinkyMan.Entities
{
    /// <summary>Mini-boss Rat Alpha : énorme, charge en ligne droite après
    /// avoir gratté le sol. Sans rot, seule une caisse poussée sur lui le blesse.</summary>
    public class RatAlpha : Rat
    {
        private float timer = 0f;
        private Vector2 chargeDir = Vector2.Zero;
        private float charging = 0f;
        public float StunTimer { get; set; } = 0f;
        public float CrateHitCooldown { get; set; } = 0f;

        public RatAlpha(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 120; Speed = 95f; Scale = 0.42f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            if (CrateHitCooldown > 0) CrateHitCooldown -= dt;
            if (StunTimer > 0) { StunTimer -= dt; return; }
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            Vector2 dir = toPlayer;
            if (charging > 0)
            {
                charging -= dt;
                Position += chargeDir * 340f * dt;
                dir = chargeDir;
            }
            else if (timer > 2.4f && dist > 110f && dist < 420f)
            {
                chargeDir = toPlayer; charging = 0.75f; timer = 0f;
            }
            else Position += toPlayer * Speed * dt;
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 45, Game1.VirtualWidth - 130),
                MathHelper.Clamp(Position.Y, 75, Game1.VirtualHeight - 130));
            currentDirection = System.Math.Abs(dir.X) > System.Math.Abs(dir.Y)
                ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= (charging > 0 ? 60 : 130))
            {
                currentFrame = (currentFrame + 1) % 4; animationTimer = 0;
            }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }
}
