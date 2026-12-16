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

        // ---- Sens, mémoire, réactions (chantier IA) ----
        // Chaque espèce règle ses propres sens : rayon de détection, durée
        // de mémoire de la dernière position connue, et réaction à l'Aura
        // Camouflage (odeur de benne) : +1 attiré (bêtes de crasse : rats,
        // mouches, blobs — la benne, c'est chez eux), -1 trompé (techno et
        // humains PurifyCorp : capteurs d'odeur saturés, nez dégoûté),
        // 0 insensible (boss à nez royal, plantes, tourelles à visée lente
        // gèrent l'aura dans leur propre IA).
        protected virtual float SenseRadius => 340f;
        protected virtual float MemoryDuration => 3f;
        protected virtual int AuraReaction => 0;
        /// <summary>Vrai tant que l'ennemi sait où est StinkyMan (vu, senti
        /// ou blessé récemment) ; sinon il cherche la dernière position
        /// connue, puis retourne à son territoire.</summary>
        public bool IsAlerted => alertTimer > 0f;
        protected Vector2 LastKnownPlayerPos { get; private set; }
        /// <summary>Vitesse estimée du joueur : les tireurs intelligents
        /// visent devant lui, les bêtes foncent sur sa position actuelle.</summary>
        protected Vector2 PlayerVelocity { get; private set; } = Vector2.Zero;
        private float alertTimer = 0f;
        private int prevHealth = -1;
        private Vector2 prevPlayerPos;
        private bool hasPrevPlayerPos = false;

        protected bool PlayerHiddenByAura(Player player) =>
            player.IsAuraActive && AuraReaction < 0
            && Vector2.Distance(Position, player.Position) > 80f;

        /// <summary>Position visée par un tireur qui anticipe (lead en s).</summary>
        protected Vector2 PredictedPlayerPos(float leadSeconds) =>
            LastKnownPlayerPos + PlayerVelocity * leadSeconds;

        /// <summary>Réaction propre à l'espèce quand elle perd de la vie,
        /// quelle que soit la source (rot, bombe, charge, caisse) :
        /// fuite, dispersion, enragement, changement de phase...</summary>
        protected virtual void OnHealthLost(int amount, Player player) { }

        /// <summary>Faiblesse/résistance au rot selon le nuage : bulles de
        /// coca qui dissolvent mousse et fromage, filtre qui se bouche...</summary>
        protected virtual float RotDamageMultiplier(StinkyCloud cloud) => 1f;

        // ---- Équilibrage boss (retour Michael 2026-12-15 : « on peut
        // rester devant et roter, il meurt en 10 s ») ----
        // Le jet de rot envoie un nuage toutes les 0,045 s (8-18 dégâts) :
        // à bout portant, ~170-290 dégâts/s bruts. Aucun boss ne doit
        // encaisser ça plein pot hors de sa fenêtre de vulnérabilité.
        // Les multiplicateurs de boss sont donc fractionnaires (armure
        // 0,03-0,10, fenêtre 0,28-0,50) et la fraction est conservée
        // dans une banque : pas d'arrondi à 1 par nuage (22/s = encore
        // un tanking viable), pas de dégâts perdus non plus.
        private float rotDamageBank = 0f;

        /// <summary>Dégâts de rot réellement encaissés pour ce nuage,
        /// fraction reportée sur les nuages suivants.</summary>
        protected int ScaledRotDamage(StinkyCloud cloud, float multiplier)
        {
            rotDamageBank += cloud.Damage * multiplier;
            int dealt = (int)rotDamageBank;
            rotDamageBank -= dealt;
            return dealt;
        }

        /// <summary>Dégâts de contact (RoomHelper) : les boss cognent
        /// plus fort que la piétaille, mais jamais pendant leur fenêtre
        /// de vulnérabilité (surchauffe/sonné/fatigué) : le joueur doit
        /// pouvoir rester collé à roter quand il a bien joué.</summary>
        /// <summary>Recul sous le jet de rot : 1 pour la piétaille,
        /// ~0,1 pour les boss (masse).</summary>
        protected virtual float RotPushFactor => 1f;
        public virtual int ContactDamageAmount => 10;
        public virtual bool SuppressContactDamage => false;

        /// <summary>Obstacles solides de la salle (rectangles pleins des
        /// props + obstacles), fournis par Room avant chaque Update :
        /// sert aux lignes de vue (aspiration bloquée par un pilier...).
        /// Null hors salle (cinématiques) = rien ne bloque.</summary>
        public System.Collections.Generic.List<Rectangle> SightBlockers { get; set; }

        /// <summary>Vrai si un obstacle solide coupe le segment
        /// from->to (test segment/rectangle, Liang-Barsky). Les
        /// rectangles sont rétrécis de 4 px : frôler un coin ne bloque
        /// pas, se cacher franchement derrière, si.</summary>
        protected bool LineBlocked(Vector2 from, Vector2 to)
        {
            if (SightBlockers == null) return false;
            foreach (var r in SightBlockers)
            {
                var rect = r;
                rect.Inflate(-4, -4);
                if (rect.Width <= 0 || rect.Height <= 0) continue;
                if (SegmentIntersectsRect(from, to, rect)) return true;
            }
            return false;
        }

        private static bool SegmentIntersectsRect(Vector2 a, Vector2 b, Rectangle r)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            float tMin = 0f, tMax = 1f;
            // Quatre demi-plans : gauche, droite, haut, bas
            float[] p = { -dx, dx, -dy, dy };
            float[] q = { a.X - r.Left, r.Right - a.X, a.Y - r.Top, r.Bottom - a.Y };
            for (int i = 0; i < 4; i++)
            {
                if (System.Math.Abs(p[i]) < 0.0001f)
                {
                    if (q[i] < 0f) return false;
                }
                else
                {
                    float t = q[i] / p[i];
                    if (p[i] < 0f) { if (t > tMax) return false; if (t > tMin) tMin = t; }
                    else { if (t < tMin) return false; if (t < tMax) tMax = t; }
                }
            }
            return tMax >= tMin;
        }

        private void UpdateSenses(float dt, Player player)
        {
            if (hasPrevPlayerPos && dt > 0f)
            {
                Vector2 vel = (player.Position - prevPlayerPos) / dt;
                if (vel.Length() > 700f) vel = Vector2.Zero; // téléportation de salle
                PlayerVelocity = PlayerVelocity * 0.55f + vel * 0.45f;
            }
            prevPlayerPos = player.Position;
            hasPrevPlayerPos = true;

            // Toute perte de vie alerte et localise l'agresseur, même dos tourné
            if (prevHealth >= 0 && Health < prevHealth && IsActive)
            {
                alertTimer = MemoryDuration;
                LastKnownPlayerPos = player.Position;
                OnHealthLost(prevHealth - Health, player);
            }
            prevHealth = Health;

            float dist = Vector2.Distance(Position, player.Position);
            float radius = SenseRadius;
            if (player.IsAuraActive)
                radius *= AuraReaction > 0 ? 1.55f : AuraReaction < 0 ? 0.35f : 1f;
            if (dist <= radius || dist < 64f)
            {
                alertTimer = MemoryDuration;
                LastKnownPlayerPos = player.Position;
            }
            else if (alertTimer > 0f) alertTimer -= dt;
        }

        // ---- Esquive de nuage de rot (espèces vives/intelligentes) ----
        private float dodgeTimer = 0f, dodgeCooldown = 0f;
        private Vector2 dodgeDir = Vector2.Zero;

        /// <summary>Pas de côté quand un rot offensif fonce droit sur soi.
        /// À appeler seulement dans les états où l'espèce peut réagir
        /// (jamais pendant un télégraphe de boss : la fenêtre doit rester
        /// honnête). Retourne vrai si le déplacement d'esquive a eu lieu.</summary>
        protected bool UpdateDodge(float dt, Player player, float speed,
            float cooldown = 1.7f)
        {
            if (dodgeCooldown > 0f) dodgeCooldown -= dt;
            if (dodgeTimer > 0f)
            {
                dodgeTimer -= dt;
                Position += dodgeDir * speed * dt;
                return true;
            }
            if (dodgeCooldown > 0f) return false;
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive) continue;
                Vector2 toMe = Hitbox.Center.ToVector2() - cloud.Position;
                float dist = toMe.Length();
                if (dist < 18f || dist > 135f || cloud.Velocity.Length() < 60f)
                    continue;
                Vector2 cloudDir = cloud.Velocity / cloud.Velocity.Length();
                if (Vector2.Dot(cloudDir, toMe / dist) < 0.72f) continue;
                Vector2 perp = new Vector2(-cloudDir.Y, cloudDir.X);
                dodgeDir = perp * (Vector2.Dot(perp, toMe) >= 0f ? 1f : -1f);
                dodgeTimer = 0.22f;
                dodgeCooldown = cooldown;
                Position += dodgeDir * speed * dt;
                return true;
            }
            return false;
        }

        /// <summary>Transition de phase de boss : vrai une seule fois quand
        /// la phase augmente, pour ouvrir une fenêtre honnête (rugissement,
        /// recalibrage) au lieu d'enchaîner sans respirer.</summary>
        protected bool CheckPhaseChange(int phase, ref int lastPhase)
        {
            if (phase <= lastPhase) return false;
            lastPhase = phase;
            return true;
        }

        protected static Vector2 DirTo(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            return d.Length() > 0.01f ? d / d.Length() : Vector2.Zero;
        }

        /// <summary>Animation 4 directions commune aux IA réécrites.</summary>
        protected void Animate(GameTime gameTime, Vector2 dir, int frameMs)
        {
            if (dir != Vector2.Zero)
                currentDirection = System.Math.Abs(dir.X) > System.Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= frameMs)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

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

            UpdateSenses(dt, player);
            if (StunTimer > 0f) StunTimer -= dt;
            else UpdateBehavior(gameTime, player);
            CheckStinkDamage(player);
            UpdateProjectiles(gameTime, player);
        }

        protected abstract void UpdateBehavior(GameTime gameTime, Player player);

        /// <summary>Plaque de bouclier segmentée au-dessus de la tête :
        /// bord sombre, 3 segments rivetés, jamais un rectangle plein
        /// qui cache le visage (F9 19h35, garde élite).</summary>
        protected void DrawShieldPlate(SpriteBatch spriteBatch, int y, Color color)
        {
            var hb = Hitbox;
            int w = hb.Width + 6, x = hb.X - 3;
            spriteBatch.Draw(Assets.Pixel, new Rectangle(x - 1, y - 1, w + 2, 11),
                new Color(25, 32, 40));
            int seg = w / 3;
            for (int i = 0; i < 3; i++)
            {
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(x + i * seg + 1, y, seg - 2, 9), color);
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(x + i * seg + seg / 2 - 1, y + 3, 3, 3),
                    new Color(40, 50, 62));
            }
        }

        protected virtual void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;

            GameSounds.PlayEnemyHit(GetType().Name);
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
                    Health -= ScaledRotDamage(cloud, RotDamageMultiplier(cloud));
                    hitFlashTimer = 0.18f;
                    OnHurt();

                    // Recul proportionnel : un boss blindé ne se fait pas
                    // pousser dans un coin par un jet de rot (22 nuages/s)
                    Vector2 push = Position - player.Position;
                    if (push != Vector2.Zero)
                    {
                        push.Normalize();
                        Position += push * 10f * RotPushFactor;
                    }

                    cloud.IsActive = false;

                    if (Health <= 0)
                    {
                        IsActive = false;
                        GameSounds.PlayEnemyDie(GetType().Name);
                        break;
                    }
                }
            }
        }

        /// <summary>Hitbox de base proportionnelle au sprite, plafonnée :
        /// les petits ennemis gardent 32x24, un boss à Scale 0,72
        /// (sprite ~184 px) fait 72x48 à la base, pas 32x24 ni tout
        /// le sprite (les rots doivent toucher le corps, pas l'air).</summary>
        public override Rectangle Hitbox
        {
            get
            {
                int width = System.Math.Clamp(
                    (int)(frameWidth * Scale * 0.42f), 32, 72);
                int height = System.Math.Clamp(
                    (int)(frameHeight * Scale * 0.28f), 24, 48);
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