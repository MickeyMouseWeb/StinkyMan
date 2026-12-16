using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Drone caméra PurifyCorp (jalon 7) : orbite autour de son
    /// ancre en scannant, télégraphe un flash, fonce en piqué sur la
    /// position visée, puis recule se recharger. L'Aura le rend myope :
    /// il orbite sans jamais piquer.</summary>
    public class DroneCamera : Enemy
    {
        private enum State { Orbit, Telegraph, Dive, Retreat }
        private State state = State.Orbit;
        private float timer = 0f;
        private readonly Vector2 anchor;
        private Vector2 diveTarget;
        private readonly Random rng = new Random();

        protected override float SenseRadius => 470f;
        protected override float MemoryDuration => 3.5f;
        protected override int AuraReaction => -1;

        public DroneCamera(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 70; Speed = 120f; Scale = 0.22f;
            Tint = new Color(170, 215, 235); // acier PurifyCorp
            anchor = pos;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            Vector2 dir = toPlayer;
            switch (state)
            {
                case State.Orbit:
                    // Mémoire : il scanne autour de la dernière odeur connue
                    // (sous Aura, il cherche là où StinkyMan a disparu)
                    Vector2 scanCenter = IsAlerted ? LastKnownPlayerPos : anchor;
                    Vector2 orbit = scanCenter + new Vector2(
                        (float)Math.Cos(timer * 1.7f) * 86f,
                        (float)Math.Sin(timer * 2.3f) * 44f);
                    dir = orbit - Position;
                    if (dir.Length() > 0) dir.Normalize();
                    Position += dir * Speed * dt;
                    if (timer > 2.4f && dist < 330f && !player.IsAuraActive)
                    { state = State.Telegraph; timer = 0f; }
                    break;
                case State.Telegraph: // flash de visée : dasher ou Aura
                    dir = toPlayer;
                    // Charge Roquefort frontale : l'optique sature, il décroche
                    if (player.IsCharging && dist < 230f
                        && Vector2.Dot(player.ChargeDir, DirTo(player.Position, Position)) > 0.6f)
                    { state = State.Retreat; timer = 0f; break; }
                    Position += new Vector2((float)Math.Sin(timer * 50f) * 1.2f, 0);
                    if (timer > 0.55f)
                    {
                        diveTarget = player.Position;
                        state = State.Dive; timer = 0f;
                        GameSounds.CleanManShoot?.Play(0.6f, 0.5f, 0f);
                    }
                    break;
                case State.Dive:
                    dir = diveTarget - Position;
                    if (dir.Length() > 0) dir.Normalize();
                    Position += dir * 460f * dt;
                    if (timer > 0.55f || Vector2.Distance(Position, diveTarget) < 26f)
                    { state = State.Retreat; timer = 0f; }
                    break;
                case State.Retreat:
                    dir = anchor - Position;
                    if (dir.Length() > 0) dir.Normalize();
                    Position += dir * Speed * 1.3f * dt;
                    if (timer > 1.4f) { state = State.Orbit; timer = 0f; }
                    break;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 104),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 104));
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Dive ? 40 : state == State.Telegraph ? 300 : 70;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive) return;
            if (state == State.Telegraph)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(20, -18), Color.Cyan);
            // OEil rouge de détection d'odeur
            var hb = Hitbox;
            spriteBatch.Draw(Assets.Pixel, new Rectangle(hb.Center.X - 3, hb.Y - 26, 6, 6),
                playerSeen ? Color.Red : new Color(120, 40, 40));
        }
        private bool playerSeen => state == State.Telegraph || state == State.Dive;
    }

    /// <summary>Garde d'élite Purify (jalon 7) : bouclier frontal
    /// impénétrable au rot (grappin/charge l'arrachent), avance à portée,
    /// rafale aérosol de 3 tirs, pas de côté, enragé sous 1/3 de vie.</summary>
    public class GardeElite : Enemy
    {
        private float timer = 0f;
        private float burstTimer = 1.6f;
        private int burstLeft = 0;
        private float burstGap = 0f;
        private Vector2 facing = new Vector2(0, 1);
        public bool ShieldDown { get; private set; } = false;
        private readonly Random rng = new Random();

        protected override float RotPushFactor => 0.25f;
        public override int ContactDamageAmount => 13;
        protected override float SenseRadius => 540f;
        protected override float MemoryDuration => 4f;
        protected override int AuraReaction => -1;

        public GardeElite(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 180; Speed = 86f; Scale = 0.30f;
            Tint = new Color(205, 225, 240);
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
                if (ShieldDown || IsStunnedByGrapple || fromBehind)
                {
                    // Fenêtre x0,45 : bouclier arraché ne veut pas dire
                    // mort en 1 s de rot collé devant (rafales en retour)
                    Health -= ScaledRotDamage(cloud, 0.45f);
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
            timer += dt; burstTimer -= dt;
            // Sous Aura, il fait face à la dernière odeur connue :
            // son dos (et son bouclier) se contournent enfin
            bool hidden = PlayerHiddenByAura(player);
            Vector2 target = hidden ? LastKnownPlayerPos : player.Position;
            Vector2 toPlayer = target - Position;
            float dist = Vector2.Distance(Position, player.Position);
            if (toPlayer.Length() > 0) toPlayer.Normalize();
            facing = toPlayer;
            bool enraged = Health < 60;
            if (IsAlerted && UpdateDodge(dt, player, 245f, enraged ? 1.2f : 1.7f))
            {
                Animate(gameTime, facing, 90);
                return;
            }
            float speed = Speed * (enraged ? 1.45f : 1f);
            Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
            Vector2 move = dist > 210f ? toPlayer
                : dist < 130f ? -toPlayer * 0.7f
                : perp * (float)Math.Sin(timer * 1.9f);
            if (move.Length() > 0) move.Normalize();
            Position += move * speed * dt;
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 110),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 110));

            if (burstLeft > 0)
            {
                burstGap -= dt;
                if (burstGap <= 0f)
                {
                    burstGap = 0.16f; burstLeft--;
                    // Visée anticipée ; sous Aura, tir sur la mémoire, dispersé
                    Vector2 aimPoint = hidden
                        ? LastKnownPlayerPos + new Vector2(24, 30)
                        : PredictedPlayerPos(0.3f) + new Vector2(24, 30);
                    Vector2 aim = DirTo(Hitbox.Center.ToVector2(), aimPoint);
                    float spread = (float)(rng.NextDouble() - 0.5)
                        * (hidden ? 0.45f : 0.14f);
                    float a = (float)Math.Atan2(aim.Y, aim.X) + spread;
                    Projectiles.Add(new EnemyProjectile(projectileTexture,
                        Hitbox.Center.ToVector2(),
                        new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 250f,
                        1.9f, 12, new Color(170, 225, 245)));
                    GameSounds.CleanManShoot?.Play(0.55f, 0.2f, 0f);
                }
            }
            else if (burstTimer <= 0f && dist < 460f && IsAlerted)
            {
                burstLeft = enraged ? 5 : 3;
                burstGap = 0f;
                burstTimer = enraged ? 1.9f : 2.6f;
            }
            currentDirection = Math.Abs(facing.X) > Math.Abs(facing.Y)
                ? (facing.X < 0 ? 2 : 3) : (facing.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= (enraged ? 80 : 120))
            { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive || ShieldDown) return;
            DrawShieldPlate(spriteBatch, Hitbox.Y - 50, new Color(140, 175, 205));
        }
    }

    /// <summary>Tourelle aérosol (jalon 7) : fixe, vise lentement,
    /// éventail de 5 jets, puis recharge vulnérable (rot plein dégâts ;
    /// blindée sinon). Charge/bombe = dégâts pleins via Room.</summary>
    public class TourelleAerosol : Enemy
    {
        private float timer = 0f;
        private float aimAngle = MathHelper.PiOver2;
        public bool Reloading => timer > 2.9f;

        protected override float RotPushFactor => 0.1f;
        public override int ContactDamageAmount => 12;
        public override bool SuppressContactDamage => Reloading;
        protected override float SenseRadius => 560f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => -1;

        public TourelleAerosol(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 130; Speed = 0f; Scale = 0.32f;
            Tint = new Color(190, 205, 220);
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive || !cloud.Hitbox.Intersects(Hitbox))
                    continue;
                cloud.IsActive = false;
                // Recharge = fenêtre x0,5 ; blindée sinon x0,06
                Health -= ScaledRotDamage(cloud,
                    (Reloading || IsStunnedByGrapple) ? 0.5f : 0.06f);
                hitFlashTimer = 0.18f;
                OnHurt();
                if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
            }
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            bool hidden = PlayerHiddenByAura(player);
            float dist = Vector2.Distance(Position, player.Position);
            // Visée anticipée lente ; sous Aura, elle cherche l'odeur de
            // benne en balayant, et ne tire qu'à bout portant
            Vector2 aimPoint = hidden
                ? LastKnownPlayerPos
                : PredictedPlayerPos(0.28f);
            Vector2 toPlayer = aimPoint + new Vector2(24, 30)
                - Hitbox.Center.ToVector2();
            float want = hidden && !IsAlerted
                ? aimAngle + (float)Math.Sin(timer * 0.9f) * 0.8f * dt
                : (float)Math.Atan2(toPlayer.Y, toPlayer.X);
            float diff = MathHelper.WrapAngle(want - aimAngle);
            aimAngle += MathHelper.Clamp(diff, -1.1f * dt, 1.1f * dt); // visée lente : on la contourne
            bool canFire = IsAlerted && dist < 490f && (!hidden || dist < 175f);
            if (timer >= 2.9f && timer - dt < 2.9f && canFire)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float a = aimAngle + i * 0.22f;
                    Projectiles.Add(new EnemyProjectile(projectileTexture,
                        Hitbox.Center.ToVector2(),
                        new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 235f,
                        2.2f, 11, new Color(245, 190, 220)));
                }
                GameSounds.ParfumSpray?.Play(0.8f, 0f, 0f);
            }
            if (timer > 4.4f) timer = 0f;
            currentDirection = Math.Abs(Math.Cos(aimAngle)) > Math.Abs(Math.Sin(aimAngle))
                ? (Math.Cos(aimAngle) < 0 ? 2 : 3) : (Math.Sin(aimAngle) < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= (Reloading ? 380 : 140))
            { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive) return;
            var hb = Hitbox;
            // Canon orienté + voyant de recharge
            Vector2 tip = hb.Center.ToVector2() +
                new Vector2((float)Math.Cos(aimAngle), (float)Math.Sin(aimAngle)) * 34f;
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle((int)tip.X - 5, (int)tip.Y - 5, 10, 10),
                Reloading ? Color.Gold : Color.Red);
            if (Reloading)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(24, -16), Color.Gold);
        }
    }

    /// <summary>Boss donjon 5 : ParfumGirl & son Escadron Aérosol, 3 phases.
    /// 1) Dash parfumé entre deux points + éventail. 2) Invoque l'escadron
    /// (Room) + anneau de parfum. 3) Charge + spirale, sonnée contre un mur.</summary>
    public class ParfumGirlBoss : Enemy
    {
        public const int MaxHealth = 620;
        private enum State { Stalk, Telegraph, Dash, Spray, Stunned }
        private State state = State.Stalk;
        private float timer = 0f;
        private float sprayTimer = 1.4f;
        private Vector2 dashDir = Vector2.Zero;
        public bool WantsSummon { get; private set; } = false;
        private bool summoned = false;
        public int Phase => Health > MaxHealth * 2 / 3 ? 1 : Health > MaxHealth / 3 ? 2 : 3;
        public bool IsStunned => state == State.Stunned || IsStunnedByGrapple;
        private int lastPhase = 1;

        protected override float SenseRadius => 1000f;
        protected override int AuraReaction => -1;
        protected override float RotPushFactor => 0.2f;
        public override int ContactDamageAmount => 14;
        public override bool SuppressContactDamage => IsStunned;
        // Nuage de parfum protecteur : le rot glisse dessus (x0,10).
        // Sonnée (mur, recoiffage de phase, grappin) = fenêtre x0,34.
        protected override float RotDamageMultiplier(StinkyCloud cloud) =>
            IsStunned ? 0.34f : 0.10f;

        public ParfumGirlBoss(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = MaxHealth; Speed = 96f; Scale = 0.42f;
            Tint = new Color(255, 210, 230);
        }

        protected override void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;
            GameSounds.ParfumGirlEw?.Play();
            hurtSoundCooldown = 0.55f;
        }

        private void SprayFan(Vector2 toPlayer, int count, float spread, float speed)
        {
            float baseA = (float)Math.Atan2(toPlayer.Y, toPlayer.X);
            for (int i = 0; i < count; i++)
            {
                float a = baseA + (count == 1 ? 0 : -spread / 2f + spread * i / (count - 1));
                Projectiles.Add(new EnemyProjectile(projectileTexture,
                    Hitbox.Center.ToVector2(),
                    new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * speed,
                    2.3f, 12, Color.HotPink));
            }
            GameSounds.ParfumSpray?.Play();
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt; sprayTimer -= dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            if (CheckPhaseChange(Phase, ref lastPhase) && state != State.Stunned)
            {
                state = State.Stunned; // elle se recoiffe : fenêtre honnête
                timer = 1.5f;
                GameSounds.ParfumGirlEw?.Play();
            }
            switch (state)
            {
                case State.Stalk:
                    // Danseuse : esquive les rots en phases 1-2, plus en
                    // phase 3 où la rage remplace la grâce
                    if (Phase < 3 && UpdateDodge(dt, player, 270f, 1.6f))
                        break;
                    if (Phase >= 2 && !summoned && timer > 2.5f)
                    { summoned = true; WantsSummon = true; }
                    Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
                    Vector2 move = dist > 230f ? toPlayer
                        : dist < 140f ? -toPlayer : perp * (float)Math.Sin(timer * 2.2f);
                    if (move.Length() > 0) move.Normalize();
                    Position += move * Speed * (Phase == 3 ? 1.35f : 1f) * dt;
                    if (sprayTimer <= 0f && dist < 520f)
                    { state = State.Spray; timer = 0f; }
                    else if (timer > (Phase == 3 ? 1.8f : 2.6f) && dist > 150f)
                    { state = State.Telegraph; timer = 0f; }
                    break;
                case State.Spray:
                    if (timer > 0.4f)
                    {
                        // Sous Aura, elle vaporise l'odeur de benne, pas StinkyMan
                        Vector2 sprayDir = PlayerHiddenByAura(player)
                            ? DirTo(Position, LastKnownPlayerPos) : toPlayer;
                        if (sprayDir == Vector2.Zero) sprayDir = toPlayer;
                        if (Phase == 2) SprayFan(sprayDir, 9, MathHelper.TwoPi * 0.92f, 205f);
                        else SprayFan(sprayDir, Phase == 3 ? 7 : 5,
                            player.IsAuraActive ? 1.5f : 0.95f, 250f);
                        sprayTimer = Phase == 3 ? 1.8f : 2.5f;
                        state = State.Stalk; timer = 0f;
                    }
                    break;
                case State.Telegraph:
                    Position += new Vector2((float)Math.Sin(timer * 46f) * 1.6f, 0);
                    if (timer > 0.55f) { dashDir = toPlayer; state = State.Dash; timer = 0f; }
                    break;
                case State.Dash:
                    Vector2 next = Position + dashDir * 480f * dt;
                    bool hitWall = next.X < 46 || next.X > Game1.VirtualWidth - 140
                                || next.Y < 74 || next.Y > Game1.VirtualHeight - 140;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 46, Game1.VirtualWidth - 140),
                        MathHelper.Clamp(next.Y, 74, Game1.VirtualHeight - 140));
                    if (hitWall || timer > 0.8f)
                    {
                        state = hitWall ? State.Stunned : State.Stalk; timer = 0f;
                        if (hitWall) GameSounds.ParfumGirlEw?.Play();
                    }
                    break;
                case State.Stunned:
                    if (timer > 2.4f) { state = State.Stalk; timer = 0f; }
                    break;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 140),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 140));
            currentDirection = Math.Abs(toPlayer.X) > Math.Abs(toPlayer.Y)
                ? (toPlayer.X < 0 ? 2 : 3) : (toPlayer.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Dash ? 45 : state == State.Stunned ? 400 : 100;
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
            if (state == State.Spray || state == State.Telegraph)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(40, -18), Color.HotPink);
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(34, -16), Color.Gold);
        }
    }

    /// <summary>Boss final : Baron Von Eau-de-Cologne dans son mécha
    /// stérilisateur, 3 phases. 1) Aspiration + charge, bouclier frontal
    /// (grappin l'arrache). 2) Pluie aérosol + drones invoqués (Room).
    /// 3) Saut-onde de stérilisation (dash pour traverser) + spirale,
    /// sonné vulnérable. Tous les pouvoirs servent.</summary>
    public class BaronVonEauDeCologne : Enemy
    {
        public const int MaxHealth = 920;
        private enum State { Stalk, Telegraph, Charge, Vacuum, Rain, Crouch, Jump, Stunned }
        private State state = State.Stalk;
        private float timer = 0f;
        private float rainTimer = 2f;
        private float spiralAngle = 0f;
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
        public override int ContactDamageAmount => 18;
        public override bool SuppressContactDamage => IsStunned;

        public BaronVonEauDeCologne(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = MaxHealth; Speed = 66f; Scale = 0.72f;
            Tint = new Color(255, 238, 200);
        }

        public override void GrappleStun()
        {
            ShieldDown = true;
            base.GrappleStun();
        }

        protected override void OnHurt()
        {
            if (hurtSoundCooldown > 0f) return;
            GameSounds.CleanManHurt?.Play();
            hurtSoundCooldown = 0.5f;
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
                // Coca aspiré par le mécha pendant l'aspiration : le filtre
                // royal se bouche, le Baron se sonne (fenêtre plein dégâts)
                if (state == State.Vacuum && cloud.Style == CloudStyle.SodaBubbles)
                {
                    state = State.Stunned;
                    timer = 0f;
                    Health -= ScaledRotDamage(cloud, 0.28f);
                    hitFlashTimer = 0.18f;
                    OnHurt();
                    if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
                    continue;
                }
                if (ShieldDown || IsStunned || fromBehind || Phase >= 2)
                {
                    // Bouclier arraché/sonné/dos = fenêtre x0,28 ; de face
                    // phases 2-3 = chip x0,04 ; phase 1 de face = clang.
                    // Aspirer de face expose au contact 18.
                    Health -= ScaledRotDamage(cloud,
                        (ShieldDown || IsStunned || fromBehind) ? 0.28f : 0.04f);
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
            timer += dt; rainTimer -= dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            if (CheckPhaseChange(Phase, ref lastPhase) && state != State.Stunned)
            {
                state = State.Stunned; // le mécha recalibre : fenêtre honnête
                timer = 1.6f;
                GameSounds.PlayEnemyHit(GetType().Name);
            }
            switch (state)
            {
                case State.Stalk:
                    // Sous Aura, le mécha fait face à la dernière odeur :
                    // le dos du Baron devient enfin accessible
                    facing = PlayerHiddenByAura(player)
                        ? DirTo(Position, LastKnownPlayerPos) : toPlayer;
                    if (facing == Vector2.Zero) facing = toPlayer;
                    if (dist > 190f) Position += toPlayer * Speed * dt;
                    if (Phase >= 2 && !summoned && timer > 3f)
                    { summoned = true; WantsSummon = true; }
                    if (timer > (Phase == 3 ? 1.6f : 2.2f))
                    {
                        timer = 0f;
                        state = Phase == 1 ? State.Vacuum
                            : Phase == 2 && rainTimer <= 0f ? State.Rain
                            : Phase == 3 && dist > 160f ? State.Crouch
                            : State.Telegraph;
                    }
                    break;
                case State.Vacuum: // aspiration du mécha : dash/grappin pour fuir
                    facing = toPlayer;
                    // Aura : prise de moitié ; coca : court-circuit (voir
                    // dégâts). Un obstacle solide coupe l'aspiration,
                    // comme pour l'Aspirateur Géant.
                    if (dist > 100f && dist < 450f
                        && !LineBlocked(Hitbox.Center.ToVector2(),
                            player.Hitbox.Center.ToVector2()))
                        player.ExternalPull -= toPlayer
                            * (player.IsAuraActive ? 70f : 150f);
                    if (timer > 1.6f) { state = State.Telegraph; timer = 0f; }
                    break;
                case State.Rain: // pluie aérosol en éventail tournant
                    facing = toPlayer;
                    spiralAngle += dt * 2.4f;
                    if ((int)(timer * 6f) != (int)((timer - dt) * 6f))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            float a = spiralAngle + i * MathHelper.TwoPi / 3f;
                            Projectiles.Add(new EnemyProjectile(projectileTexture,
                                Hitbox.Center.ToVector2(),
                                new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 215f,
                                2.6f, 12, new Color(190, 230, 250)));
                        }
                        GameSounds.ParfumSpray?.Play(0.7f, -0.2f, 0f);
                    }
                    if (timer > 2.2f) { rainTimer = 4f; state = State.Stalk; timer = 0f; }
                    break;
                case State.Telegraph:
                    facing = toPlayer;
                    Position += new Vector2((float)Math.Sin(timer * 44f) * 1.8f, 0);
                    if (timer > 0.65f) { chargeDir = toPlayer; facing = chargeDir; state = State.Charge; timer = 0f; }
                    break;
                case State.Charge:
                    Vector2 next = Position + chargeDir * 450f * dt;
                    bool hitWall = next.X < 46 || next.X > Game1.VirtualWidth - 210
                                || next.Y < 74 || next.Y > Game1.VirtualHeight - 210;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 46, Game1.VirtualWidth - 210),
                        MathHelper.Clamp(next.Y, 74, Game1.VirtualHeight - 210));
                    if (hitWall || timer > 1f)
                    {
                        state = hitWall ? State.Stunned : State.Stalk; timer = 0f;
                        if (hitWall) GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Crouch:
                    facing = toPlayer;
                    if (timer > 0.65f)
                    { jumpFrom = Position; jumpTo = player.Position; state = State.Jump; timer = 0f; }
                    break;
                case State.Jump: // onde de stérilisation à l'atterrissage
                    float t = MathHelper.Clamp(timer / 0.55f, 0f, 1f);
                    Position = Vector2.Lerp(jumpFrom, jumpTo, t);
                    if (t >= 1f)
                    {
                        state = State.Stunned; timer = 0f;
                        GameSounds.PlayEnemyHit(GetType().Name);
                        if (Vector2.Distance(player.Position, Position) < 140f)
                            player.TakeDamage(18, Position);
                        for (int i = 0; i < 12; i++)
                        {
                            float a = i * MathHelper.TwoPi / 12f;
                            Projectiles.Add(new EnemyProjectile(projectileTexture,
                                Hitbox.Center.ToVector2(),
                                new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 200f,
                                1.6f, 12, new Color(220, 245, 255)));
                        }
                    }
                    break;
                case State.Stunned:
                    if (timer > 2.6f) { state = State.Stalk; timer = 0f; }
                    break;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 42, Game1.VirtualWidth - 210),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 210));
            currentDirection = Math.Abs(facing.X) > Math.Abs(facing.Y)
                ? (facing.X < 0 ? 2 : 3) : (facing.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Charge || state == State.Jump ? 45
                : state == State.Stunned ? 400 : 120;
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
                DrawShieldPlate(spriteBatch, hb.Y - 86, new Color(210, 180, 110));
            if (state == State.Vacuum)
                spriteBatch.DrawString(Assets.GameFont, "ASPIRATION !",
                    Position + new Vector2(30, -28), Color.Cyan);
            if (state == State.Crouch)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(80, -24), Color.OrangeRed);
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(70, -20), Color.Gold);
        }
    }
}
