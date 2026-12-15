using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using System;
using System.Collections.Generic;

namespace StinkyMan.Entities
{
    public class Player : GameObject
    {
        public float Speed { get; set; } = 160f;
        public float StinkMeter { get; set; } = 100f;
        public float MaxStink { get; set; } = 100f;
        public bool HasBadBreath { get; set; } = false;
        /// <summary>Pet Propulsif (donjon 2) : dash Maj/K, i-frames, recharge 0,8 s, gratuit.</summary>
        public bool HasDash { get; set; } = false;
        public int Croutes { get; set; } = 0;
        /// <summary>Grappin-Liane de Moisissure (donjon 3) : touche L.</summary>
        public bool HasGrapple { get; set; } = false;
        /// <summary>Charge Roquefort Sismique (donjon 4) : touche F.</summary>
        public bool HasCharge { get; set; } = false;
        /// <summary>Bombes Camembert (donjon 4) : touche B, stock max 9.</summary>
        public bool HasBombes { get; set; } = false;
        public int BombCount { get; set; } = 0;
        /// <summary>Pelle de la forge de Bruno : 0 aucune, 1 rouillée, 2 chantier, 3 dorée.</summary>
        public int PelleLevel { get; set; } = 0;
        /// <summary>Aura Camouflage de Poubelle (donjon 5) : touche G, 4 s,
        /// caméras aveugles, ennemis/projectiles ralentis (stase fermentée).</summary>
        public bool HasAura { get; set; } = false;
        public float AuraTimer { get; private set; } = 0f;
        public float AuraCooldown { get; private set; } = 0f;
        public bool IsAuraActive => AuraTimer > 0f;
        public const float AuraDuration = 4f;
        public const float AuraCooldownMax = 8f;
        public float AuraCooldownRatio => AuraCooldown > 0f
            ? MathHelper.Clamp(1f - AuraCooldown / AuraCooldownMax, 0f, 1f) : 1f;
        public float PelleDamageMultiplier => PelleLevel >= 3 ? 2f : PelleLevel == 2 ? 1.5f : 1f;
        public Vector2 Facing => facing;
        public bool IsCharging => chargeTimer > 0f;
        public Vector2 ChargeDir => chargeDir;
        public float ChargeCooldown { get; private set; } = 0f;
        public const float ChargeCooldownMax = 1.2f;
        public const float ChargeDuration = 0.28f;
        public const float ChargeSpeed = 700f;
        private float chargeTimer = 0f;
        private Vector2 chargeDir = new Vector2(0, 1);
        /// <summary>Vol au grappin (géré par Room) : i-frames, franchit les fossés.</summary>
        public bool IsGrappling { get; set; } = false;
        public bool IsDashing => dashTimer > 0f;
        public float DashCooldownRatio => DashCooldown > 0f
            ? MathHelper.Clamp(1f - DashCooldown / DashCooldownMax, 0f, 1f) : 1f;
        public float DashCooldown { get; private set; } = 0f;
        public const float DashCooldownMax = 0.8f;
        public const float DashDuration = 0.22f;
        public const float DashSpeed = 620f;
        private float dashTimer = 0f;
        private Vector2 dashDir = new Vector2(0, 1);
        private Vector2 facing = new Vector2(0, 1);
        public int KeyCount { get; set; } = 0;
        public int Capsules { get; set; } = 0;
        public int Sodas { get; set; } = 0;
        public float SodaBoostTimer { get; set; } = 0f;
        public bool SodaBoosted => SodaBoostTimer > 0f;
        private KeyboardState prevKeys;
        public bool CheeseAmbushCleared { get; set; } = false;
        public List<StinkyCloud> ActiveClouds { get; } = new List<StinkyCloud>();

        private int frameWidth, frameHeight, currentFrame = 0, currentDirection = 0;
        private double animationTimer = 0;
        private Texture2D cloudTexture;
        private SoundEffect burpSound;
        private Random rng = new Random();

        // Gestion du rot progressif (durée limitée tant qu'on maintient appuyé)
        private bool isBurping = false;
        private bool canStartBurp = true;
        private float burpHoldTime = 0f;
        private const float MaxBurpDuration = 2.0f;
        private float burpSpawnTimer = 0f;
        private float passiveTrailTimer = 0f;

        private float invincibilityTimer = 0f;
        private Vector2 knockbackVelocity = Vector2.Zero;

        public override Rectangle Hitbox
        {
            get
            {
                int width = 24;
                int height = 18;
                int offsetX = (int)((frameWidth * Scale - width) / 2);
                int offsetY = (int)(frameHeight * Scale - height - 4);
                return new Rectangle((int)Position.X + offsetX, (int)Position.Y + offsetY, width, height);
            }
        }

        public Player(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd, SoundEffect burpSound)
            : base(spriteSheet, startPosition)
        {
            frameWidth = spriteSheet.Width / 4;
            frameHeight = spriteSheet.Height / 4;
            SourceRectangle = new Rectangle(0, 0, frameWidth, frameHeight);
            Scale = 0.25f;
            this.burpSound = burpSound;
            cloudTexture = TextureFactory.CreateSoftCircle(gd, 36);
        }

        public void TakeDamage(int amount, Vector2 attackerPosition)
        {
            if (invincibilityTimer > 0f) return;

            StinkMeter = MathHelper.Max(0, StinkMeter - amount);
            invincibilityTimer = 0.9f;
            GameSounds.PlayerHurt?.Play();

            Vector2 pushDir = Hitbox.Center.ToVector2() - attackerPosition;
            if (pushDir == Vector2.Zero) pushDir = new Vector2(0, 1);
            pushDir.Normalize();
            knockbackVelocity = pushDir * 260f;
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (invincibilityTimer > 0f) invincibilityTimer -= dt;
            if (DashCooldown > 0f) DashCooldown -= dt;
            if (ChargeCooldown > 0f) ChargeCooldown -= dt;
            if (AuraTimer > 0f) AuraTimer -= dt;
            if (AuraCooldown > 0f) AuraCooldown -= dt;

            if (knockbackVelocity != Vector2.Zero)
            {
                Position += knockbackVelocity * dt;
                knockbackVelocity *= 0.85f;
                if (knockbackVelocity.Length() < 10f) knockbackVelocity = Vector2.Zero;
            }

            KeyboardState kstate = Keyboard.GetState();

            // Canette de soda (touche C) : boost du rot pendant 20 secondes
            if (SodaBoostTimer > 0f) SodaBoostTimer -= dt;
            if (kstate.IsKeyDown(Keys.C) && prevKeys.IsKeyUp(Keys.C) && Sodas > 0 && HasBadBreath)
            {
                Sodas--;
                SodaBoostTimer = 20f;
                burpSound?.Play(1f, 0.3f, 0f);
            }
            // Pet Propulsif : Maj (ou K). Espace reste le rot, aucun conflit.
            bool dashPressed = (kstate.IsKeyDown(Keys.LeftShift) || kstate.IsKeyDown(Keys.RightShift)
                                || kstate.IsKeyDown(Keys.K))
                               && prevKeys.IsKeyUp(Keys.LeftShift) && prevKeys.IsKeyUp(Keys.RightShift)
                               && prevKeys.IsKeyUp(Keys.K);
            bool chargePressed = kstate.IsKeyDown(Keys.F) && prevKeys.IsKeyUp(Keys.F);
            // Aura Camouflage de Poubelle (G) : odeur de benne, stase fermentée
            if (kstate.IsKeyDown(Keys.G) && prevKeys.IsKeyUp(Keys.G) &&
                HasAura && AuraCooldown <= 0f && AuraTimer <= 0f)
            {
                AuraTimer = AuraDuration;
                AuraCooldown = AuraCooldownMax;
                burpSound?.Play(0.8f, -0.5f, 0f);
                Vector2 body = Position + new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.55f);
                for (int i = 0; i < 10; i++)
                    ActiveClouds.Add(new StinkyCloud(cloudTexture,
                        body + new Vector2((float)(rng.NextDouble() - 0.5) * 70,
                                           (float)(rng.NextDouble() - 0.5) * 50),
                        new Vector2(0, -18f), 1.1f, 0, false, 0.4f, 0.7f));
            }
            prevKeys = kstate;
            MouseState mstate = Mouse.GetState();
            Vector2 movement = Vector2.Zero;

            if (kstate.IsKeyDown(Keys.Up) || kstate.IsKeyDown(Keys.W)) { movement.Y -= 1; currentDirection = 1; }
            if (kstate.IsKeyDown(Keys.Down) || kstate.IsKeyDown(Keys.S)) { movement.Y += 1; currentDirection = 0; }
            if (kstate.IsKeyDown(Keys.Left) || kstate.IsKeyDown(Keys.A)) { movement.X -= 1; currentDirection = 2; }
            if (kstate.IsKeyDown(Keys.Right) || kstate.IsKeyDown(Keys.D)) { movement.X += 1; currentDirection = 3; }

            if (movement != Vector2.Zero)
            {
                movement.Normalize();
                facing = movement;
            }

            // Dash : direction du déplacement (ou du regard), i-frames courts,
            // nuage de pet derrière, recharge 0,8 s, aucun coût en puanteur.
            if (dashPressed && HasDash && DashCooldown <= 0f && dashTimer <= 0f)
            {
                dashDir = movement != Vector2.Zero ? movement : facing;
                dashTimer = DashDuration;
                DashCooldown = DashCooldownMax;
                invincibilityTimer = Math.Max(invincibilityTimer, DashDuration + 0.05f);
                GameSounds.DashFart?.Play(0.95f, (float)(rng.NextDouble() * 0.24 - 0.12), 0f);
                Vector2 butt = Position + new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.72f);
                for (int i = 0; i < 7; i++)
                    ActiveClouds.Add(new StinkyCloud(cloudTexture, butt - dashDir * (10 + i * 7),
                        -dashDir * (90 + i * 26) + new Vector2((float)(rng.NextDouble() - 0.5) * 60,
                        (float)(rng.NextDouble() - 0.5) * 60), 0.55f, 0, false, 0.30f, 1.15f));
            }
            // Charge Roquefort : ruée sismique (F), i-frames, brise les murs fissurés
            if (chargePressed && HasCharge && ChargeCooldown <= 0f && chargeTimer <= 0f && !IsGrappling)
            {
                chargeDir = movement != Vector2.Zero ? movement : facing;
                chargeTimer = ChargeDuration;
                ChargeCooldown = ChargeCooldownMax;
                invincibilityTimer = Math.Max(invincibilityTimer, ChargeDuration + 0.05f);
                GameSounds.DashFart?.Play(0.9f, -0.35f, 0f);
            }
            if (chargeTimer > 0f)
            {
                chargeTimer -= dt;
                Position += chargeDir * ChargeSpeed * dt;
                currentDirection = Math.Abs(chargeDir.X) > Math.Abs(chargeDir.Y)
                    ? (chargeDir.X < 0 ? 2 : 3) : (chargeDir.Y < 0 ? 1 : 0);
            }
            else if (dashTimer > 0f)
            {
                dashTimer -= dt;
                Position += dashDir * DashSpeed * dt;
                currentDirection = Math.Abs(dashDir.X) > Math.Abs(dashDir.Y)
                    ? (dashDir.X < 0 ? 2 : 3) : (dashDir.Y < 0 ? 1 : 0);
            }
            else if (movement != Vector2.Zero)
            {
                Position += movement * Speed * dt;

                animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
                if (animationTimer >= 150)
                {
                    currentFrame = (currentFrame + 1) % 4;
                    animationTimer = 0;

                    if (currentFrame == 1 || currentFrame == 3)
                        GameSounds.Footstep?.Play(0.45f, 0f, 0f);
                }

                // Aura de puanteur douce autour du corps quand il marche
                passiveTrailTimer += dt;
                if (passiveTrailTimer >= 0.28f)
                {
                    Vector2 bodyCenter = Position + new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.55f);
                    ActiveClouds.Add(new StinkyCloud(cloudTexture, bodyCenter, new Vector2(0, -12f), 0.9f, 0, false, 0.35f, 0.45f));
                    passiveTrailTimer = 0f;
                }
            }
            else
            {
                currentFrame = 0;
            }

            SourceRectangle = new Rectangle(currentFrame * frameWidth, currentDirection * frameHeight, frameWidth, frameHeight);

            // Attaque Haleine Pourrie : progressive tant qu'on maintient appuyé, limitée à 2 secondes max
            bool attackPressed = mstate.LeftButton == ButtonState.Pressed || kstate.IsKeyDown(Keys.Space) || kstate.IsKeyDown(Keys.J);

            if (!attackPressed)
            {
                isBurping = false;
                canStartBurp = true;
            }
            else if (HasBadBreath && canStartBurp && !isBurping)
            {
                isBurping = true;
                canStartBurp = false; // Empêche de relancer automatiquement sans relâcher le bouton
                burpHoldTime = 0f;
                burpSpawnTimer = 0f;
                burpSound?.Play();
            }

            if (isBurping)
            {
                burpHoldTime += dt;
                burpSpawnTimer += dt;

                // Progression de 0.0 (début du rot) à 1.0 (pleine puissance à 2 secondes)
                float maxDuration = SodaBoosted ? MaxBurpDuration * 1.8f : MaxBurpDuration;
                float progress = MathHelper.Clamp(burpHoldTime / maxDuration, 0f, 1f);

                if (burpSpawnTimer >= 0.045f)
                {
                    Vector2 facing = currentDirection switch
                    {
                        0 => new Vector2(0, 1),
                        1 => new Vector2(0, -1),
                        2 => new Vector2(-1, 0),
                        _ => new Vector2(1, 0)
                    };

                    // Légère dispersion latérale qui s'élargit progressivement avec la durée
                    Vector2 perp = new Vector2(-facing.Y, facing.X);
                    float spread = ((float)rng.NextDouble() * 2f - 1f) * (25f + progress * 65f);
                    Vector2 velocity = facing * (170f + progress * 90f) + perp * spread;

                    Vector2 mouthPos = Position + new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.36f) + facing * 12f;
                    float boost = SodaBoosted ? 1.7f : 1f;
                    float startScale = (0.16f + progress * 0.18f) * boost;
                    float growth = (1.1f + progress * 0.9f) * boost;
                    int damage = (int)((8 + progress * 10) * (SodaBoosted ? 2f : 1f) * PelleDamageMultiplier);

                    ActiveClouds.Add(new StinkyCloud(cloudTexture, mouthPos, velocity, 0.65f, damage, true, startScale, growth));
                    burpSpawnTimer = 0f;
                }

                // Coupe le jet une fois les 2 secondes écoulées (il faut relâcher pour roter à nouveau)
                if (burpHoldTime >= (SodaBoosted ? MaxBurpDuration * 1.8f : MaxBurpDuration))
                {
                    isBurping = false;
                }
            }

            for (int i = ActiveClouds.Count - 1; i >= 0; i--)
            {
                ActiveClouds[i].Update(gameTime);
                if (!ActiveClouds[i].IsActive) ActiveClouds.RemoveAt(i);
            }
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
            {
                bool blinkHide = invincibilityTimer > 0f && ((int)(invincibilityTimer * 18) % 2 == 0);
                if (!blinkHide)
                {
                    Color tint = invincibilityTimer > 0f ? Color.Salmon
                        : IsAuraActive ? new Color(150, 235, 130) * 0.62f : Color.White;
                    if (isBurping)
                    {
                        float greenIntensity = MathHelper.Clamp(burpHoldTime / MaxBurpDuration, 0f, 1f);
                        tint = Color.Lerp(tint, new Color(170, 245, 140), 0.35f + greenIntensity * 0.65f);
                    }
                    spriteBatch.Draw(Texture, Position, SourceRectangle, tint, 0f, Vector2.Zero, Scale, SpriteEffects.None, 0f);
                }
            }
            foreach (var cloud in ActiveClouds) cloud.Draw(spriteBatch);
        }

    }
}
