using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    public abstract class Enemy : GameObject
    {
        public int Health { get; set; } = 60;
        public float Speed { get; set; } = 70f;
        public List<EnemyProjectile> Projectiles { get; protected set; } = new List<EnemyProjectile>();

        protected Texture2D projectileTexture;
        protected int frameWidth, frameHeight, currentFrame = 0, currentDirection = 0;
        protected double animationTimer = 0;
        protected float hitFlashTimer = 0f;
        protected float hurtSoundCooldown = 0f;
        public string WorldId { get; set; } = null;
        /// <summary>Teinte distinctive par type d'ennemi.</summary>
        public Color Tint { get; set; } = Color.White;
        /// <summary>Endormi (plante au rot) : aucun dégât de contact.</summary>
        public virtual bool IsSleeping => false;
        /// <summary>Étourdissement (grappin, charge, bombe) : immobile, sans contact.</summary>
        public float StunTimer { get; set; } = 0f;
        public bool IsStunnedByGrapple => StunTimer > 0f;
        /// <summary>Grappin-Liane : étourdit ; les blindés perdent leur bouclier.</summary>
        public virtual void GrappleStun() => StunTimer = System.Math.Max(StunTimer, 2f);

        protected Enemy(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice graphicsDevice)
            : base(spriteSheet, startPosition)
        {
            frameWidth = spriteSheet.Width / 4;
            frameHeight = spriteSheet.Height / 4;
            SourceRectangle = new Rectangle(0, 0, frameWidth, frameHeight);
            Scale = 0.25f;
            projectileTexture = Assets.Shadow; // partagée, aucune allocation par ennemi
        }

        public virtual void Update(GameTime gameTime, Player player)
        {
            if (!IsActive) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (hitFlashTimer > 0) hitFlashTimer -= dt;
            if (hurtSoundCooldown > 0f) hurtSoundCooldown -= dt;

            if (StunTimer > 0f) StunTimer -= dt;
            else UpdateBehavior(gameTime, player);
            CheckStinkDamage(player);
            UpdateProjectiles(gameTime, player);
        }

        protected abstract void UpdateBehavior(GameTime gameTime, Player player);

        protected virtual void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;

            GameSounds.EnemyHit?.Play();
            hurtSoundCooldown = 0.28f;
        }

        protected virtual void CheckStinkDamage(Player player)
        {
            // Rat Alpha : fourrure trop épaisse, le rot ne le blesse pas.
            // Seules les caisses poussées le blessent (plan v3).
            if (this is RatAlpha) return;
            foreach (var cloud in player.ActiveClouds)
            {
                if (cloud.IsActive && cloud.IsOffensive && cloud.Hitbox.Intersects(this.Hitbox))
                {
                    Health -= cloud.Damage;
                    hitFlashTimer = 0.18f;
                    OnHurt();

                    Vector2 push = Position - player.Position;
                    if (push != Vector2.Zero)
                    {
                        push.Normalize();
                        Position += push * 10f;
                    }

                    cloud.IsActive = false;

                    if (Health <= 0)
                    {
                        IsActive = false;
                        GameSounds.EnemyDie?.Play();
                        break;
                    }
                }
            }
        }

        public override Rectangle Hitbox
        {
            get
            {
                int width = 32;
                int height = 24;
                int offsetX = (int)((frameWidth * Scale - width) / 2);
                int offsetY = (int)(frameHeight * Scale - height);

                return new Rectangle(
                    (int)Position.X + offsetX,
                    (int)Position.Y + offsetY,
                    width,
                    height);
            }
        }

        private void UpdateProjectiles(GameTime gameTime, Player player)
        {
            for (int i = Projectiles.Count - 1; i >= 0; i--)
            {
                Projectiles[i].Update(gameTime);

                if (Projectiles[i].IsActive && Projectiles[i].Hitbox.Intersects(player.Hitbox))
                {
                    player.TakeDamage(Projectiles[i].StinkDamage, Projectiles[i].Position);
                    Projectiles[i].IsActive = false;
                }

                if (!Projectiles[i].IsActive)
                    Projectiles.RemoveAt(i);
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
            {
                Color tint = hitFlashTimer > 0 ? Color.LightGreen : Tint;

                spriteBatch.Draw(
                    Texture,
                    Position,
                    SourceRectangle,
                    tint,
                    0f,
                    Vector2.Zero,
                    Scale,
                    SpriteEffects.None,
                    0f);
            }

            foreach (var proj in Projectiles)
                proj.Draw(spriteBatch);
        }

    }
}