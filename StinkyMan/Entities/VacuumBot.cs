using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Aspirateur PurifyCorp : patrouille son secteur au capteur
    /// d'odeur, poursuit la dernière odeur connue, et se laisse distraire
    /// par les nuages d'odeur passive (sillage du pet-dash) qu'il va
    /// aspirer. L'Aura sature son capteur (détection très réduite), les
    /// bulles de coca bouchent son filtre : lent et vulnérable.
    /// Faiblesse : dash pour le distraire, Aura pour passer, coca.</summary>
    public class VacuumBot : Enemy
    {
        private float contactDamageCooldown = 0f;
        private float patrolTimer = 0f;
        private float clogTimer = 0f;
        private Vector2 home;
        private bool homeAnchored = false;

        protected override float SenseRadius => 460f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => -1;
        /// <summary>Filtre bouché par le coca : lent, moteur qui tousse.</summary>
        public bool FilterClogged => clogTimer > 0f;
        /// <summary>Le boss gère le coca autrement (surchauffe prolongée),
        /// pas de texte « filtre bouche » par-dessus « SURCHAUFFE ! ».</summary>
        protected virtual bool ClogOnSoda => true;
        private SoundEffectInstance vacuumMoveInstance;

        public VacuumBot(Texture2D spriteSheet, Vector2 startPosition, GraphicsDevice gd)
            : base(spriteSheet, startPosition, gd)
        {
            Health = 45;
            Speed = 95f;
            Scale = 0.22f;
            home = startPosition;
            SourceRectangle = new Rectangle(0, 2 * frameHeight, frameWidth, frameHeight);

            if (GameSounds.VacuumMove != null)
            {
                vacuumMoveInstance = GameSounds.VacuumMove.CreateInstance();
                vacuumMoveInstance.IsLooped = true;
                vacuumMoveInstance.Volume = 0.22f;
            }
        }

        public override void Update(GameTime gameTime, Player player)
        {
            if (!IsActive)
            {
                DisposeMotor(); // mort : l'instance ne servira plus
                return;
            }

            base.Update(gameTime, player);

            if (!IsActive)
                DisposeMotor();
            else if (IsStunnedByGrapple)
                StopMotor(); // étourdi : moteur coupé, pas disposé
        }

        protected override void OnHurt()
        {
            // Pas de son générique quand le robot est touché.
        }

        protected override float RotDamageMultiplier(StinkyCloud cloud) =>
            cloud.Style == CloudStyle.SodaBubbles ? 1.5f : 1f;

        protected override void CheckStinkDamage(Player player)
        {
            // Les bulles de coca bouchent le filtre avant même les dégâts
            if (ClogOnSoda)
                foreach (var cloud in player.ActiveClouds)
                    if (cloud.IsActive && cloud.IsOffensive
                        && cloud.Style == CloudStyle.SodaBubbles
                        && cloud.Hitbox.Intersects(Hitbox))
                        clogTimer = System.Math.Max(clogTimer, 2.6f);
            base.CheckStinkDamage(player);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (IsActive && FilterClogged && ClogOnSoda)
                spriteBatch.DrawString(Assets.GameFont, "filtre bouche !",
                    Position + new Vector2(-6, -16), Color.Orange);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            // Embuscade CleanMan : né hors écran, déplacé par la
            // cinématique ; son poste de patrouille est là où le combat
            // commence, pas son point de naissance hors de la salle
            if (!homeAnchored)
            {
                homeAnchored = true;
                if (home.X < 60f || home.X > Game1.VirtualWidth - 60f
                    || home.Y < 60f || home.Y > Game1.VirtualHeight - 60f)
                    home = Position;
            }
            if (contactDamageCooldown > 0) contactDamageCooldown -= dt;
            if (clogTimer > 0f) clogTimer -= dt;
            patrolTimer += dt;
            float speed = Speed * (FilterClogged ? 0.42f : 1f);

            Vector2 toPlayer = player.Position - Position;
            float distPlayer = toPlayer.Length();
            Vector2 moveDir = Vector2.Zero;
            bool chasing = false;

            // Distraction : un nuage d'odeur passive proche (sillage du
            // dash) l'attire plus que StinkyMan s'il n'est pas collé à lui
            StinkyCloud distraction = null;
            float bestDistraction = 270f;
            foreach (var cloud in player.ActiveClouds)
            {
                // Seulement le sillage du pet-dash : les anneaux d'Aura
                // ne doivent pas trahir StinkyMan au lieu de le cacher
                if (!cloud.IsActive || cloud.IsOffensive
                    || cloud.Style != CloudStyle.PetTrail) continue;
                float d = Vector2.Distance(cloud.Position, Position);
                if (d < bestDistraction) { bestDistraction = d; distraction = cloud; }
            }

            if (distraction != null && distPlayer > 150f)
            {
                moveDir = DirTo(Position, distraction.Position);
                chasing = true;
            }
            else if (IsAlerted)
            {
                // Poursuit la dernière odeur connue, pas le joueur en direct :
                // casser la ligne d'odeur (Aura, dash) le fait chercher
                Vector2 toTarget = LastKnownPlayerPos - Position;
                if (toTarget.Length() > 24f)
                {
                    moveDir = DirTo(Position, LastKnownPlayerPos);
                    chasing = true;
                }
            }
            else
            {
                // Patrouille de secteur autour de son poste
                Vector2 waypoint = home + new Vector2(
                    (float)System.Math.Sin(patrolTimer * 0.45f) * 120f,
                    (float)System.Math.Cos(patrolTimer * 0.32f) * 70f);
                moveDir = DirTo(Position, waypoint);
                chasing = moveDir != Vector2.Zero;
                speed *= 0.55f;
            }

            if (moveDir != Vector2.Zero)
                Position += moveDir * speed * dt;
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 36, Game1.VirtualWidth - 96),
                MathHelper.Clamp(Position.Y, 62, Game1.VirtualHeight - 96));
            SetVacuumMotor(chasing && !FilterClogged);

            foreach (var cloud in player.ActiveClouds)
            {
                if (cloud.IsActive &&
                    !cloud.IsOffensive &&
                    Vector2.Distance(cloud.Position, Hitbox.Center.ToVector2()) < 30f)
                {
                    cloud.IsActive = false;
                    GameSounds.VacuumSuck?.Play();
                }
            }

            if (contactDamageCooldown <= 0 && Hitbox.Intersects(player.Hitbox))
            {
                player.TakeDamage(15, Hitbox.Center.ToVector2());
                contactDamageCooldown = 0.8f;
                Vector2 back = DirTo(player.Position, Position);
                if (back != Vector2.Zero) Position += back * 16f;
            }

            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 160)
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            int row = (moveDir != Vector2.Zero ? moveDir.X : toPlayer.X) < 0 ? 2 : 3;
            SourceRectangle = new Rectangle(
                currentFrame * frameWidth, row * frameHeight,
                frameWidth, frameHeight);
        }

        protected void SetVacuumMotor(bool shouldRun)
        {
            if (vacuumMoveInstance == null) return;

            if (shouldRun)
            {
                if (vacuumMoveInstance.State == SoundState.Stopped)
                    vacuumMoveInstance.Play();
            }
            else if (vacuumMoveInstance.State != SoundState.Stopped)
            {
                vacuumMoveInstance.Stop();
            }
        }

        public void StopMotor()
        {
            if (vacuumMoveInstance != null &&
                vacuumMoveInstance.State != SoundState.Stopped)
            {
                vacuumMoveInstance.Stop();
            }
        }

        /// <summary>Déchargement de salle / mort : stop + dispose,
        /// idempotent. Pause/game over utilisent StopMotor (reprise).</summary>
        public void DisposeMotor()
        {
            vacuumMoveInstance?.Stop();
            vacuumMoveInstance?.Dispose();
            vacuumMoveInstance = null;
        }
    }
}