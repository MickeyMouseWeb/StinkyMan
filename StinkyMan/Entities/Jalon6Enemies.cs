using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>VacuumBot MK-II blindé (jalon 6) : coque frontale impénétrable
    /// au rot. Patrouille, télégraphe en aspirant (tire StinkyMan s'il est
    /// aligné), charge ; sonné contre un mur. Le Grappin-Liane arrache son
    /// bouclier : vulnérable de face ensuite. Dos toujours vulnérable.</summary>
    public class VacuumMK2 : Enemy
    {
        private enum State { Patrol, Telegraph, Charge, Stunned }
        private State state = State.Patrol;
        private float timer = 0f;
        private Vector2 chargeDir = Vector2.Zero;
        private Vector2 facing = new Vector2(0, 1);
        public bool ShieldDown { get; private set; } = false;
        public bool IsStunned => state == State.Stunned || IsStunnedByGrapple;
        private float clogTimer = 0f;
        private readonly Vector2 home;

        protected override float RotPushFactor => 0.2f;
        public override int ContactDamageAmount => 13;
        public override bool SuppressContactDamage => IsStunned;
        protected override float SenseRadius => 500f;
        protected override float MemoryDuration => 3.5f;
        protected override int AuraReaction => -1;

        public VacuumMK2(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 150; Speed = 74f; Scale = 0.34f;
            Tint = new Color(150, 176, 205); // acier bleuté PurifyCorp
            home = pos;
        }

        public override void GrappleStun()
        {
            ShieldDown = true; // le grappin arrache le bouclier
            base.GrappleStun();
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive || !cloud.Hitbox.Intersects(Hitbox))
                    continue;
                Vector2 toPlayer = player.Position - Position;
                if (toPlayer.Length() > 0) toPlayer.Normalize();
                bool fromBehind = Vector2.Dot(facing, toPlayer) < -0.25f;
                cloud.IsActive = false;
                // Coca : même bloqué par la coque, il bouche le filtre
                if (cloud.Style == CloudStyle.SodaBubbles)
                    clogTimer = Math.Max(clogTimer, 2.6f);
                if (ShieldDown || IsStunned || fromBehind)
                {
                    // Fenêtre x0,45 (coca x0,55) : même bouclier arraché,
                    // rester devant à roter prend du temps et des coups
                    Health -= ScaledRotDamage(cloud,
                        cloud.Style == CloudStyle.SodaBubbles ? 0.55f : 0.45f);
                    hitFlashTimer = 0.18f;
                    OnHurt();
                    if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
                }
                else GameSounds.PlayEnemyHit(GetType().Name); // clang sur la coque MK-II
            }
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            if (clogTimer > 0f) clogTimer -= dt;
            float clogFactor = clogTimer > 0f ? 0.45f : 1f;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            Vector2 dir = toPlayer;
            switch (state)
            {
                case State.Patrol:
                    if (!IsAlerted)
                    {
                        // Ronde de secteur, capteur au repos
                        Vector2 waypoint = home + new Vector2(
                            (float)Math.Sin(timer * 0.4f) * 110f,
                            (float)Math.Cos(timer * 0.3f) * 65f);
                        dir = DirTo(Position, waypoint);
                        facing = dir != Vector2.Zero ? dir : facing;
                        Position += dir * Speed * 0.5f * clogFactor * dt;
                        break;
                    }
                    facing = toPlayer;
                    if (dist > 150f) Position += toPlayer * Speed * clogFactor * dt;
                    else Position += new Vector2(-toPlayer.Y, toPlayer.X) * Speed * 0.55f * clogFactor * dt;
                    if (timer > 2.2f && dist > 120f && dist < 480f)
                    { state = State.Telegraph; timer = 0f; }
                    break;
                case State.Telegraph: // aspire : tire le joueur aligné, vise
                    facing = toPlayer;
                    if (dist < 340f)
                        player.ExternalPull -= toPlayer * 46f;
                    Position += new Vector2((float)Math.Sin(timer * 44f) * 1.4f, 0);
                    if (timer > 0.65f)
                    { chargeDir = toPlayer; facing = chargeDir; state = State.Charge; timer = 0f; }
                    break;
                case State.Charge:
                    dir = chargeDir;
                    Vector2 next = Position + chargeDir * 430f * clogFactor * dt;
                    bool hitWall = next.X < 46 || next.X > Game1.VirtualWidth - 130
                                || next.Y < 74 || next.Y > Game1.VirtualHeight - 130;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 46, Game1.VirtualWidth - 130),
                        MathHelper.Clamp(next.Y, 74, Game1.VirtualHeight - 130));
                    if (hitWall || timer > 0.95f)
                    {
                        state = hitWall ? State.Stunned : State.Patrol;
                        timer = 0f;
                        if (hitWall) GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Stunned:
                    dir = Vector2.Zero;
                    if (timer > 2.2f) { state = State.Patrol; timer = 0f; }
                    break;
            }
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Charge ? 50 : state == State.Stunned ? 400 : 110;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive) return;
            var hb = Hitbox;
            if (!ShieldDown) // plaque de bouclier frontale visible
                DrawShieldPlate(spriteBatch, hb.Y - 48, new Color(110, 140, 175));
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(24, -14), Color.Gold);
        }
    }

    /// <summary>Ferrailleur : rat de casse en zigzag qui lance des débris à
    /// distance ; blessé, il fuit vers un coin, puis revient enragé.</summary>
    public class Ferrailleur : Enemy
    {
        private float timer = 0f;
        private float throwTimer = 1.4f;
        private float fleeTimer = 0f;
        private readonly Random rng = new Random();

        protected override float SenseRadius => 440f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => 1;

        public Ferrailleur(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 62; Speed = 132f; Scale = 0.24f;
            Tint = new Color(214, 158, 110); // rouille
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            fleeTimer = 1.1f; // détalage vers un coin, puis retour enragé
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt; throwTimer -= dt;
            if (fleeTimer > 0f) fleeTimer -= dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            if (IsAlerted && fleeTimer <= 0f && UpdateDodge(dt, player, 250f, 1.8f))
            {
                Animate(gameTime, toPlayer, 70);
                return;
            }
            bool fleeing = fleeTimer > 0f
                || (Health < 22 && dist < 130f);
            Vector2 dir;
            if (fleeing)
            {
                dir = -toPlayer;
                Position += dir * Speed * 1.35f * dt;
            }
            else
            {
                Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
                dir = toPlayer + perp * (float)Math.Sin(timer * 5.2f) * 0.85f;
                if (dir.Length() > 0) dir.Normalize();
                float want = dist > 190f ? 1f : dist < 120f ? -0.6f : 0.25f;
                Position += dir * Speed * want * dt;
                if (throwTimer <= 0f && dist > 130f && dist < 430f && IsAlerted)
                {
                    throwTimer = 2.1f + (float)rng.NextDouble() * 0.8f;
                    // Débris lancé devant la course de StinkyMan
                    Vector2 aim = DirTo(Hitbox.Center.ToVector2(),
                        PredictedPlayerPos(0.34f) + new Vector2(24, 30));
                    Projectiles.Add(new EnemyProjectile(projectileTexture,
                        Hitbox.Center.ToVector2(), aim * 265f, 1.8f, 9,
                        new Color(190, 140, 90)));
                    GameSounds.PlayEnemyHit(GetType().Name);
                }
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 104),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 104));
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 80) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Blob géant : saute vers StinkyMan (ombre télégraphiée par le
    /// squash), onde au sol à l'atterrissage, fatigué et vulnérable après.
    /// Le rot ne le blesse vraiment que fatigué ou étourdi.</summary>
    public class BlobGeant : Enemy
    {
        private enum State { Slide, Crouch, Jump, Tired }
        private State state = State.Slide;
        private float timer = 0f;
        private Vector2 jumpFrom, jumpTo;
        public bool IsTired => state == State.Tired || IsStunnedByGrapple;
        private readonly Vector2 home;

        protected override float RotPushFactor => 0.15f;
        public override int ContactDamageAmount => 14;
        public override bool SuppressContactDamage => IsTired;
        protected override float SenseRadius => 470f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => 1;

        public BlobGeant(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 240; Speed = 58f; Scale = 0.52f;
            Tint = new Color(170, 235, 180);
            home = pos;
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive || !cloud.Hitbox.Intersects(Hitbox))
                    continue;
                cloud.IsActive = false;
                // Fatigué = fenêtre x0,45 (coca x0,55, dissolution) ;
                // sinon la mousse absorbe presque tout (x0,05)
                bool soda = cloud.Style == CloudStyle.SodaBubbles;
                Health -= ScaledRotDamage(cloud,
                    IsTired ? (soda ? 0.55f : 0.45f) : 0.05f);
                hitFlashTimer = 0.18f;
                OnHurt();
                if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
            }
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            switch (state)
            {
                case State.Slide:
                    if (!IsAlerted)
                    {
                        // Flaque dormante : glisse lentement autour de son coin
                        Vector2 drift = home + new Vector2(
                            (float)Math.Sin(timer * 0.5f) * 70f,
                            (float)Math.Cos(timer * 0.38f) * 45f);
                        Position += DirTo(Position, drift) * Speed * 0.4f * dt;
                        break;
                    }
                    if (dist > 90f) Position += toPlayer * Speed * dt;
                    if (timer > 2.0f && dist > 110f && dist < 440f)
                    { state = State.Crouch; timer = 0f; }
                    break;
                case State.Crouch: // s'écrase, vise : dasher hors de la zone
                    if (timer > 0.6f)
                    {
                        jumpFrom = Position; jumpTo = player.Position;
                        state = State.Jump; timer = 0f;
                    }
                    break;
                case State.Jump:
                    float t = MathHelper.Clamp(timer / 0.55f, 0f, 1f);
                    Position = Vector2.Lerp(jumpFrom, jumpTo, t);
                    if (t >= 1f)
                    {
                        state = State.Tired; timer = 0f;
                        GameSounds.PlayEnemyHit(GetType().Name);
                        if (Vector2.Distance(player.Position, Position) < 96f)
                            player.TakeDamage(14, Position);
                    }
                    break;
                case State.Tired: // fenêtre de rot plein dégâts
                    if (timer > 2.0f) { state = State.Slide; timer = 0f; }
                    break;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 150),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 150));
            currentDirection = Math.Abs(toPlayer.X) > Math.Abs(toPlayer.Y)
                ? (toPlayer.X < 0 ? 2 : 3) : (toPlayer.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Jump ? 45 : state == State.Tired ? 380 : 140;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (IsActive && state == State.Crouch)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(52, -18), Color.OrangeRed);
            if (IsActive && IsTired)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(40, -14), Color.Gold);
        }
    }

    /// <summary>Boss donjon 3 : Écraseur Compactor-X, 3 phases.
    /// 1) Charge télégraphiée, coque frontale (grappin arrache le bouclier).
    /// 2) Électro-aimant : attire StinkyMan, invoque des ferrailleurs.
    /// 3) Écrasement sauté (onde au sol, dash) puis sonné vulnérable.</summary>
    public class CompactorX : Enemy
    {
        public const int MaxHealth = 680;
        private enum State { Stalk, Telegraph, Charge, Magnet, Crouch, Jump, Stunned }
        private State state = State.Stalk;
        private float timer = 0f;
        private Vector2 chargeDir = Vector2.Zero;
        private Vector2 facing = new Vector2(0, 1);
        private Vector2 jumpFrom, jumpTo;
        public bool ShieldDown { get; private set; } = false;
        public bool WantsSummon { get; private set; } = false;
        private bool summoned = false;
        public int Phase => Health > MaxHealth * 2 / 3 ? 1 : Health > MaxHealth / 3 ? 2 : 3;
        public bool IsStunned => state == State.Stunned || IsStunnedByGrapple;
        private int lastPhase = 1;

        protected override float SenseRadius => 1000f;
        protected override int AuraReaction => -1;
        protected override float RotPushFactor => 0.1f;
        public override int ContactDamageAmount => 16;
        public override bool SuppressContactDamage => IsStunned;

        public CompactorX(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = MaxHealth; Speed = 70f; Scale = 0.66f;
            Tint = new Color(205, 130, 110);
        }

        public override void GrappleStun()
        {
            ShieldDown = true;
            base.GrappleStun();
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive || !cloud.Hitbox.Intersects(Hitbox))
                    continue;
                Vector2 toPlayer = player.Position - Position;
                if (toPlayer.Length() > 0) toPlayer.Normalize();
                bool fromBehind = Vector2.Dot(facing, toPlayer) < -0.25f;
                cloud.IsActive = false;
                // Coca aspiré pendant l'électro-aimant : court-circuit,
                // il se sonne tout seul, fenêtre de rot plein dégâts
                if (state == State.Magnet && cloud.Style == CloudStyle.SodaBubbles)
                {
                    state = State.Stunned;
                    timer = 0f;
                    Health -= ScaledRotDamage(cloud, 0.30f);
                    hitFlashTimer = 0.18f;
                    OnHurt();
                    if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
                    continue;
                }
                if (ShieldDown || IsStunned || fromBehind || Phase < 3)
                {
                    // Bouclier arraché/sonné/dos = fenêtre x0,30 ; de face
                    // phases 1-2 = chip x0,04 ; phase 3 de face = clang.
                    // Même sans bouclier, tanking devant = contact 16.
                    Health -= ScaledRotDamage(cloud,
                        (ShieldDown || IsStunned || fromBehind) ? 0.30f : 0.04f);
                    hitFlashTimer = 0.18f;
                    OnHurt();
                    if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
                }
                else GameSounds.PlayEnemyHit(GetType().Name);
            }
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            if (CheckPhaseChange(Phase, ref lastPhase) && state != State.Stunned)
            {
                state = State.Stunned; // recalibrage : fenêtre honnête
                timer = 1.5f;
                GameSounds.PlayEnemyHit(GetType().Name);
            }
            switch (state)
            {
                case State.Stalk:
                    facing = toPlayer;
                    if (dist > 170f) Position += toPlayer * Speed * dt;
                    if (timer > (Phase == 3 ? 1.5f : 2.1f))
                    {
                        timer = 0f;
                        state = Phase == 2 && !summoned ? State.Magnet
                            : Phase == 3 && dist > 150f ? State.Crouch
                            : State.Telegraph;
                    }
                    break;
                case State.Telegraph:
                    facing = toPlayer;
                    Position += new Vector2((float)Math.Sin(timer * 46f) * 1.8f, 0);
                    if (timer > 0.65f)
                    { chargeDir = toPlayer; facing = chargeDir; state = State.Charge; timer = 0f; }
                    break;
                case State.Charge:
                    Vector2 next = Position + chargeDir * 460f * dt;
                    bool hitWall = next.X < 46 || next.X > Game1.VirtualWidth - 190
                                || next.Y < 74 || next.Y > Game1.VirtualHeight - 190;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 46, Game1.VirtualWidth - 190),
                        MathHelper.Clamp(next.Y, 74, Game1.VirtualHeight - 190));
                    if (hitWall || timer > 1.0f)
                    {
                        state = hitWall ? State.Stunned : State.Stalk; timer = 0f;
                        if (hitWall) GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Magnet: // électro-aimant : attire, puis invoque
                    facing = toPlayer;
                    // Aura : odeur de benne, l'aimant perd sa prise de moitié.
                    // Un obstacle solide entre les deux coupe l'aimant.
                    if (dist > 90f && !LineBlocked(Hitbox.Center.ToVector2(),
                            player.Hitbox.Center.ToVector2()))
                        player.ExternalPull -= toPlayer * (player.IsAuraActive ? 55f : 115f);
                    if (timer > 2.2f)
                    {
                        summoned = true; WantsSummon = true;
                        state = State.Stalk; timer = 0f;
                    }
                    break;
                case State.Crouch:
                    facing = toPlayer;
                    if (timer > 0.6f)
                    { jumpFrom = Position; jumpTo = player.Position; state = State.Jump; timer = 0f; }
                    break;
                case State.Jump:
                    float t = MathHelper.Clamp(timer / 0.55f, 0f, 1f);
                    Position = Vector2.Lerp(jumpFrom, jumpTo, t);
                    if (t >= 1f)
                    {
                        state = State.Stunned; timer = 0f;
                        GameSounds.PlayEnemyHit(GetType().Name);
                        if (Vector2.Distance(player.Position, Position) < 120f)
                            player.TakeDamage(16, Position);
                    }
                    break;
                case State.Stunned:
                    if (timer > 2.4f) { state = State.Stalk; timer = 0f; }
                    break;
            }
            currentDirection = Math.Abs(facing.X) > Math.Abs(facing.Y)
                ? (facing.X < 0 ? 2 : 3) : (facing.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Charge || state == State.Jump ? 45
                : state == State.Stunned ? 400 : 115;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public bool ConsumeSummon()
        {
            if (!WantsSummon) return false;
            WantsSummon = false;
            return true;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive) return;
            var hb = Hitbox;
            if (!ShieldDown)
                DrawShieldPlate(spriteBatch, hb.Y - 70, new Color(150, 90, 70));
            if (state == State.Magnet)
                spriteBatch.DrawString(Assets.GameFont, "AIMANT !",
                    Position + new Vector2(30, -24), Color.Cyan);
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(60, -16), Color.Gold);
        }
    }

    /// <summary>Boss donjon 4 : Hydre de Mousse Détergente, 3 phases.
    /// 1) Éventail de projectiles de mousse. 2) Acide qui monte (Room lit
    /// AcidRising) + invocation de blobs. 3) Charge glissante dans le mur,
    /// sonnée. Les Bombes Camembert font double dégâts (Room).</summary>
    public class HydreMousse : Enemy
    {
        public const int MaxHealth = 640;
        private enum State { Slide, Spit, Telegraph, Charge, Stunned }
        private State state = State.Slide;
        private float timer = 0f;
        private float spitTimer = 1.2f;
        private Vector2 chargeDir = Vector2.Zero;
        public bool WantsSummon { get; private set; } = false;
        private bool summoned = false;
        public int Phase => Health > MaxHealth * 2 / 3 ? 1 : Health > MaxHealth / 3 ? 2 : 3;
        /// <summary>Phase 2+ : l'acide monte par vagues dans l'arène.</summary>
        private float acidTimer = 0f;
        public bool AcidRising => Phase >= 2 && (int)(acidTimer * 0.35f) % 2 == 0;
        public bool IsStunned => state == State.Stunned || IsStunnedByGrapple;
        private int lastPhase = 1;

        protected override float SenseRadius => 1000f;
        protected override int AuraReaction => -1;
        protected override float RotPushFactor => 0.1f;
        public override int ContactDamageAmount => 15;
        public override bool SuppressContactDamage => IsStunned;
        // Mousse détergente : elle absorbe le rot (x0,07, coca x0,12 —
        // les bulles dissolvent un peu). Sonnée (mur, phase, grappin) =
        // fenêtre x0,32 (coca x0,40). Bombes Camembert x2 via Room.
        protected override float RotDamageMultiplier(StinkyCloud cloud)
        {
            bool soda = cloud.Style == CloudStyle.SodaBubbles;
            if (IsStunned) return soda ? 0.40f : 0.32f;
            return soda ? 0.12f : 0.07f;
        }

        public HydreMousse(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = MaxHealth; Speed = 62f; Scale = 0.64f;
            Tint = new Color(190, 240, 200);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            // BUG corrigé 2026-12-15 : timer/spitTimer n'étaient jamais
            // incrémentés, l'Hydre ne crachait ni ne chargeait jamais et
            // on pouvait rester devant à roter jusqu'à sa mort.
            timer += dt;
            spitTimer -= dt;
            acidTimer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            if (CheckPhaseChange(Phase, ref lastPhase) && state != State.Stunned)
            {
                state = State.Stunned; // têtes qui se disputent : fenêtre
                timer = 1.5f;
                GameSounds.PlayEnemyHit(GetType().Name);
            }
            switch (state)
            {
                case State.Slide:
                    if (dist > 190f) Position += toPlayer * Speed * dt;
                    else Position += new Vector2(-toPlayer.Y, toPlayer.X) * Speed * 0.7f * dt;
                    if (Phase >= 2 && !summoned && timer > 3f)
                    { summoned = true; WantsSummon = true; }
                    // Phase 3 : la charge glissante passe avant le crachat,
                    // sinon le crachat (2,4 s) la préemptait toujours et
                    // la fenêtre « sonnée contre un mur » n'arrivait jamais
                    if (Phase == 3 && timer > 2.6f && dist > 150f)
                    { state = State.Telegraph; timer = 0f; }
                    else if (spitTimer <= 0f && dist < 520f)
                    { state = State.Spit; timer = 0f; }
                    break;
                case State.Spit: // éventail de mousse détergente
                    if (timer > 0.45f)
                    {
                        // Anticipe la course ; sous Aura, crache sur la
                        // dernière odeur connue (à côté si on a bougé)
                        Vector2 aimDir = PlayerHiddenByAura(player)
                            ? DirTo(Position, LastKnownPlayerPos)
                            : DirTo(Position, PredictedPlayerPos(0.3f));
                        if (aimDir == Vector2.Zero) aimDir = toPlayer;
                        for (int i = -2; i <= 2; i++)
                        {
                            float a = (float)Math.Atan2(aimDir.Y, aimDir.X) + i * 0.24f;
                            Projectiles.Add(new EnemyProjectile(projectileTexture,
                                Hitbox.Center.ToVector2(),
                                new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 255f,
                                2.2f, 11, new Color(170, 245, 190)));
                        }
                        GameSounds.PlayEnemyHit(GetType().Name);
                        spitTimer = Phase == 3 ? 1.7f : 2.4f;
                        state = State.Slide; timer = 0f;
                    }
                    break;
                case State.Telegraph:
                    Position += new Vector2((float)Math.Sin(timer * 42f) * 1.6f, 0);
                    if (timer > 0.6f)
                    { chargeDir = toPlayer; state = State.Charge; timer = 0f; }
                    break;
                case State.Charge:
                    Vector2 next = Position + chargeDir * 440f * dt;
                    bool hitWall = next.X < 46 || next.X > Game1.VirtualWidth - 190
                                || next.Y < 74 || next.Y > Game1.VirtualHeight - 190;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 46, Game1.VirtualWidth - 190),
                        MathHelper.Clamp(next.Y, 74, Game1.VirtualHeight - 190));
                    if (hitWall || timer > 1.0f)
                    {
                        state = hitWall ? State.Stunned : State.Slide; timer = 0f;
                        if (hitWall) GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Stunned:
                    if (timer > 2.4f) { state = State.Slide; timer = 0f; }
                    break;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 190),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 190));
            currentDirection = Math.Abs(toPlayer.X) > Math.Abs(toPlayer.Y)
                ? (toPlayer.X < 0 ? 2 : 3) : (toPlayer.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Charge ? 45 : state == State.Stunned ? 400 : 130;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public bool ConsumeSummon()
        {
            if (!WantsSummon) return false;
            WantsSummon = false;
            return true;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive) return;
            if (state == State.Spit)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(70, -18), Color.LightGreen);
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(56, -16), Color.Gold);
        }
    }
}
