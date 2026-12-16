using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Rat de meute : encercle StinkyMan à un poste assigné autour
    /// de lui (coordination), fonce par vagues ; si le chef tombe, les
    /// survivants fuient vers les murs et ne mordent plus.</summary>
    public class RatMeute : Rat
    {
        public RatMeute Leader { get; set; }
        public int Slot { get; set; } = 0;
        public bool IsLeader => Leader == null;
        private float timer = 0f;
        public bool Fleeing => !IsLeader && Leader != null && !Leader.IsActive;
        /// <summary>Rage de meute : un membre blessé enrage tout le groupe.</summary>
        public float PackRage { get; set; } = 0f;
        private readonly Vector2 home;

        protected override float SenseRadius => 400f;
        protected override float MemoryDuration => 3.5f;
        protected override int AuraReaction => 1;

        public RatMeute(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 34; Speed = 150f; Scale = 0.42f; // feuille 512
            home = pos;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            // Le cri d'un membre alerte et enrage toute la meute
            if (Leader != null) Leader.PackRage = 3f;
            else PackRage = 3f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            if (PackRage > 0f) PackRage -= dt;
            Vector2 dir;
            // Le chef seul sait esquiver les rots ; la meute suit son alerte
            if (IsLeader && IsAlerted && UpdateDodge(dt, player, 260f, 1.9f))
            {
                Animate(gameTime, DirTo(Position, player.Position), 80);
                return;
            }
            if (Fleeing)
            {
                // Fuite : loin du joueur, vers le coin le plus proche
                Vector2 away = Position - player.Position;
                if (away.Length() > 0) away.Normalize();
                dir = away;
                Position += dir * Speed * 1.25f * dt;
            }
            else
            {
                // Poste d'encerclement : angle propre à chaque rat, rayon
                // qui respire ; le chef reste plus près et donne le tempo.
                float angle = Slot * (MathHelper.TwoPi / 5f) + timer * 0.55f;
                float radius = IsLeader ? 92f : 128f + (float)Math.Sin(timer * 1.7f + Slot) * 26f;
                // Centre d'encerclement : le joueur si senti, la dernière
                // odeur du chef si seul lui l'a repéré, sinon le territoire
                bool packAlerted = IsAlerted || (Leader != null && Leader.IsAlerted);
                Vector2 center = IsAlerted ? player.Position
                    : Leader != null && Leader.IsAlerted ? Leader.LastKnownPlayerPos
                    : home;
                if (!packAlerted) radius *= 0.55f;
                Vector2 post = center + new Vector2(
                    (float)Math.Cos(angle), (float)Math.Sin(angle) * 0.72f) * radius;
                Vector2 toPost = post - Position;
                float dist = toPost.Length();
                dir = dist > 4f ? toPost / dist : Vector2.Zero;
                // Vague : un rat à la fois plonge au contact
                bool myTurn = packAlerted && (int)(timer * 0.9f) % 5 == Slot;
                float rage = (IsLeader ? PackRage : Leader?.PackRage ?? 0f) > 0f ? 1.3f : 1f;
                float speed = (myTurn && dist < 190f ? Speed * 1.7f : Speed) * rage
                              * (packAlerted ? 1f : 0.5f);
                Position += dir * speed * dt;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 40, Game1.VirtualWidth - 110),
                MathHelper.Clamp(Position.Y, 70, Game1.VirtualHeight - 110));
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 95) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Mouche géante : tourne haut, télégraphie son piqué (vibre
    /// sur place), plonge, se pose étourdie au sol (vulnérable), repart.</summary>
    public class MoucheGeante : Enemy
    {
        private enum State { Hover, Telegraph, Dive, Landed }
        private State state = State.Hover;
        private float timer = 0f;
        private Vector2 diveDir = Vector2.Zero;
        private readonly Random rng = new Random();

        protected override float SenseRadius => 470f;
        protected override float MemoryDuration => 2.5f;
        protected override int AuraReaction => 1;

        public MoucheGeante(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 55; Speed = 105f; Scale = 0.38f;
            Tint = new Color(255, 196, 130);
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
                case State.Hover:
                    if (dist > 0) toPlayer.Normalize();
                    Vector2 perp = new Vector2(-toPlayer.Y, toPlayer.X);
                    dir = perp * 0.8f + toPlayer * 0.45f;
                    if (dir.Length() > 0) dir.Normalize();
                    Position += dir * Speed * dt;
                    Position += new Vector2(0, (float)Math.Sin(timer * 9f) * 26f * dt);
                    if (timer > 2.4f && dist < 360f && dist > 70f && IsAlerted)
                    {
                        // Direction verrouillée dès le télégraphe : bouger
                        // pendant qu'elle vibre suffit à lui faire manquer
                        diveDir = DirTo(Position, player.Position);
                        state = State.Telegraph; timer = 0f;
                    }
                    break;
                case State.Telegraph: // vibre, vise : le joueur peut dasher/esquiver
                    Position += new Vector2((float)(rng.NextDouble() - 0.5) * 3f,
                                            (float)(rng.NextDouble() - 0.5) * 3f);
                    if (timer > 0.55f) { state = State.Dive; timer = 0f; }
                    break;
                case State.Dive:
                    dir = diveDir;
                    Position += dir * 430f * dt;
                    if (timer > 0.62f) { state = State.Landed; timer = 0f; }
                    break;
                case State.Landed: // posée, sonnée : fenêtre pour roter
                    if (timer > 1.15f) { state = State.Hover; timer = 0f; }
                    break;
            }
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 40, Game1.VirtualWidth - 130),
                MathHelper.Clamp(Position.Y, 66, Game1.VirtualHeight - 130));
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Landed ? 320 : state == State.Dive ? 45 : 70;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Essaim de mouches d'égout : petit, très rapide, orbite
    /// serrée autour du joueur avec des à-coups imprévisibles.</summary>
    public class Essaim : Enemy
    {
        private float timer = 0f;
        private float scatterTimer = 0f;
        private readonly float phase;
        private readonly Vector2 home;
        private static int counter = 0;

        protected override float SenseRadius => 430f;
        protected override float MemoryDuration => 2f;
        protected override int AuraReaction => 1;

        public Essaim(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 18; Speed = 185f; Scale = 0.14f;
            Tint = new Color(170, 230, 150);
            phase = (counter++ % 7) * 0.9f;
            home = pos;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            scatterTimer = 0.9f; // l'essaim éclate, puis se reforme
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            if (scatterTimer > 0f) scatterTimer -= dt;
            float angle = timer * 2.6f + phase;
            // Aura = odeur de benne : orbite resserrée, collante.
            // Blessée : dispersion large. Sans alerte : ronde au territoire.
            float radius = scatterTimer > 0f ? 165f
                : player.IsAuraActive && IsAlerted ? 54f : 86f;
            Vector2 center = IsAlerted ? LastKnownPlayerPos : home;
            Vector2 orbit = center + new Vector2(
                (float)Math.Cos(angle), (float)Math.Sin(angle) * 0.7f) * radius;
            Vector2 toOrbit = orbit - Position;
            float dist = toOrbit.Length();
            Vector2 dir = dist > 4f ? toOrbit / dist : Vector2.Zero;
            float burst = Math.Sin(timer * 3.1f + phase) > 0.55 ? 1.9f : 0.8f;
            Position += dir * Speed * burst * dt;
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 36, Game1.VirtualWidth - 90),
                MathHelper.Clamp(Position.Y, 62, Game1.VirtualHeight - 90));
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 50) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Plante carnivore : enracinée, mord si on colle ; le rot ne
    /// la blesse pas, il l'endort 6 s (passer pendant qu'elle ronfle).</summary>
    public class PlanteCarnivore : Enemy
    {
        public float SleepTimer { get; private set; } = 0f;
        public override bool IsSleeping => SleepTimer > 0f;
        private float timer = 0f;
        private readonly Vector2 home;

        public PlanteCarnivore(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 999; Speed = 0f; Scale = 0.68f; // feuille 512
            home = pos;
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (cloud.IsActive && cloud.IsOffensive && cloud.Hitbox.Intersects(Hitbox))
                {
                    // Le rot l'endort, il ne la tue pas ; le coca fermente :
                    // sommeil prolongé, fenêtre de passage plus large
                    SleepTimer = cloud.Style == CloudStyle.SodaBubbles ? 9.5f : 6f;
                    cloud.IsActive = false;
                    GameSounds.PlayEnemyHit(GetType().Name);
                }
            }
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            if (SleepTimer > 0f) SleepTimer -= dt;
            // Balancement ; se penche vers le joueur quand il approche
            Vector2 toPlayer = player.Position - Position;
            // Aura : odeur de benne, elle ne reconnaît pas une proie
            float lean = IsSleeping ? 0f
                : MathHelper.Clamp(140f - toPlayer.Length(), 0f, 60f) * 0.12f
                  * (player.IsAuraActive ? 0.25f : 1f);
            Vector2 leanDir = toPlayer.Length() > 0 ? toPlayer / toPlayer.Length() : Vector2.Zero;
            Position = home + leanDir * lean
                + new Vector2((float)Math.Sin(timer * 1.8f) * 3f, 0);
            currentDirection = Math.Abs(toPlayer.X) > Math.Abs(toPlayer.Y)
                ? (toPlayer.X < 0 ? 2 : 3) : (toPlayer.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = IsSleeping ? 420 : toPlayer.Length() < 150f ? 110 : 240;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (IsSleeping && IsActive)
                spriteBatch.DrawString(Assets.GameFont, "Zzz",
                    Position + new Vector2(58, -6), new Color(170, 210, 255));
        }
    }

    /// <summary>Blob de mousse de javel : glisse lentement, rebondit sur les
    /// murs, se divise en deux minis à sa mort (Room gère la division).</summary>
    public class BlobMousse : Enemy
    {
        public bool IsMini { get; set; } = false;
        public bool SplitDone { get; set; } = false;
        private Vector2 vel;
        private float timer = 0f;

        protected override float SenseRadius => 380f;
        protected override int AuraReaction => 1;
        protected override float RotDamageMultiplier(StinkyCloud cloud) =>
            cloud.Style == CloudStyle.SodaBubbles ? 1.6f : 1f; // bulles = dissolution

        public BlobMousse(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 48; Speed = 62f; Scale = 0.30f;
            vel = new Vector2(0.8f, 0.45f);
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            // Glisse dans le courant ; le sucre (nuage passif de coca/dash)
            // l'attire plus fort que StinkyMan : on peut le dérouter
            Vector2 attract = player.Position;
            float pull = 0.35f;
            foreach (var cloud in player.ActiveClouds)
                if (cloud.IsActive && !cloud.IsOffensive
                    && cloud.Style == CloudStyle.PetTrail
                    && Vector2.Distance(cloud.Position, Position) < 230f)
                { attract = cloud.Position; pull = 0.9f; break; }
            Vector2 toPlayer = attract - Position;
            if (toPlayer.Length() > 0) toPlayer.Normalize();
            vel += toPlayer * pull * dt;
            if (vel.Length() > 1f) vel.Normalize();
            Position += vel * Speed * (IsMini ? 1.45f : 1f) * dt;
            // Rebond sur les murs de la salle
            if (Position.X < 44 || Position.X > Game1.VirtualWidth - 120) vel.X = -vel.X;
            if (Position.Y < 72 || Position.Y > Game1.VirtualHeight - 120) vel.Y = -vel.Y;
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 44, Game1.VirtualWidth - 120),
                MathHelper.Clamp(Position.Y, 72, Game1.VirtualHeight - 120));
            currentDirection = Math.Abs(vel.X) > Math.Abs(vel.Y)
                ? (vel.X < 0 ? 2 : 3) : (vel.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= 150) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }

    /// <summary>Rat blindé : armure de boîtes de conserve. Gratte le sol
    /// (télégraphe), charge en ligne ; le rot ne perce que son dos ou
    /// quand il est sonné après avoir foncé dans un mur/obstacle.</summary>
    public class RatBlinde : Enemy
    {
        private enum State { Stalk, Telegraph, Charge, Stunned }
        private State state = State.Stalk;
        private float timer = 0f;
        private Vector2 chargeDir = Vector2.Zero;
        private Vector2 facing = new Vector2(0, 1);
        // Balayage de queue (refait 2026-12-15, F9 23:26 : fini les
        // petits carrés rouges, dégâts seulement quand le fouet de
        // queue touche visiblement le joueur)
        private float sweepAngle = 0f;
        private bool sweepHitDone = false;
        public const float SweepRadiusX = 195f, SweepRadiusY = 150f;
        public bool IsStunned => state == State.Stunned;
        /// <summary>Armure fissurée par le Grappin-Liane : le rot frontal
        /// passe à moitié dégâts ensuite (le dos reste plein dégâts).</summary>
        public bool ArmorCracked { get; private set; } = false;
        protected override float RotPushFactor => 0.25f;
        public override int ContactDamageAmount => 13;
        public override bool SuppressContactDamage => IsStunned;

        protected override float SenseRadius => 400f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => -1;

        public RatBlinde(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 110; Speed = 82f; Scale = 0.68f; // feuille 512
        }

        public override void GrappleStun()
        {
            ArmorCracked = true;
            base.GrappleStun();
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive || !cloud.Hitbox.Intersects(Hitbox))
                    continue;
                // Dos vulnérable : le joueur est derrière lui, ou il est sonné
                Vector2 toPlayer = player.Position - Position;
                if (toPlayer.Length() > 0) toPlayer.Normalize();
                bool fromBehind = Vector2.Dot(facing, toPlayer) < -0.25f;
                cloud.IsActive = false;
                if (IsStunned || fromBehind || ArmorCracked)
                {
                    // Dos/sonné = fenêtre (x0,5), armure fissurée de face
                    // = chip (x0,18) : rester devant à roter ne suffit plus
                    Health -= ScaledRotDamage(cloud,
                        (IsStunned || fromBehind) ? 0.5f : 0.18f);
                    hitFlashTimer = 0.18f;
                    OnHurt();
                    if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
                }
                else GameSounds.PlayEnemyHit(GetType().Name); // clang sur l'armure
            }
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
                case State.Stalk:
                    facing = toPlayer;
                    if (dist > 120f) Position += toPlayer * Speed * dt;
                    if (timer > 1.9f && dist > 110f && dist < 460f)
                    { state = State.Telegraph; timer = 0f; }
                    break;
                case State.Telegraph: // gratte le sol, vise
                    facing = toPlayer;
                    Position += new Vector2((float)Math.Sin(timer * 40f) * 1.6f, 0);
                    if (timer > 0.6f)
                    {
                        chargeDir = toPlayer;
                        // Aura : il charge l'odeur de benne, pas StinkyMan
                        if (PlayerHiddenByAura(player))
                        {
                            float a = (float)Math.Atan2(chargeDir.Y, chargeDir.X) + 0.38f;
                            chargeDir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                        }
                        facing = chargeDir; state = State.Charge; timer = 0f;
                    }
                    break;
                case State.Charge:
                    dir = chargeDir;
                    Vector2 next = Position + chargeDir * 400f * dt;
                    bool hitWall = next.X < 46 || next.X > Game1.VirtualWidth - 130
                                || next.Y < 74 || next.Y > Game1.VirtualHeight - 130;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 46, Game1.VirtualWidth - 130),
                        MathHelper.Clamp(next.Y, 74, Game1.VirtualHeight - 130));
                    if (hitWall || timer > 0.95f)
                    {
                        // Sonné seulement s'il a vraiment foncé dans le mur
                        state = hitWall ? State.Stunned : State.Stalk;
                        timer = 0f;
                        if (hitWall) GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Stunned: // dos offert : roter maintenant
                    dir = Vector2.Zero;
                    if (timer > 2.2f) { state = State.Stalk; timer = 0f; }
                    break;
            }
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Charge ? 55 : state == State.Stunned ? 400 : 120;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (!IsActive) return;
            // Armure dessinée dans la feuille ratBlinde ; étoiles quand sonné
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(24, -14), Color.Gold);
        }
    }

    /// <summary>Boss donjon 2 : le Roi Rat-Gouttière, 3 phases.
    /// 1) Invoque sa meute et traque. 2) Balayage de queue télégraphié
    /// (anneau : dasher à travers avec les i-frames). 3) Charge dans le
    /// mur, sonné et vulnérable. Équilibrage 2026-12-15 : armure
    /// frontale toutes phases (rot de face x0,05, phase 3 = clang, zéro),
    /// dos ou sonné = fenêtre x0,32 (coca x0,40). Contact 15, sauf sonné.</summary>
    public class RoiRatGouttiere : Enemy
    {
        public const int MaxHealth = 520;
        private enum State { Stalk, TelegraphSweep, Sweep, TelegraphCharge, Charge, Stunned }
        private State state = State.Stalk;
        private float timer = 0f;
        private float summonTimer = 2.5f;
        private Vector2 chargeDir = Vector2.Zero;
        private Vector2 facing = new Vector2(0, 1);
        // Balayage de queue (refait 2026-12-15, F9 23:26 : fini les
        // petits carrés rouges, dégâts seulement quand le fouet de
        // queue touche visiblement le joueur)
        private float sweepAngle = 0f;
        private bool sweepHitDone = false;
        public const float SweepRadiusX = 195f, SweepRadiusY = 150f;
        public int Phase => Health > MaxHealth * 2 / 3 ? 1 : Health > MaxHealth / 3 ? 2 : 3;
        public bool IsStunned => state == State.Stunned;
        public bool SweepTelegraphed => state == State.TelegraphSweep;
        private int lastPhase = 1;

        protected override float SenseRadius => 1000f;
        protected override int AuraReaction => 0; // nez royal : l'Aura ne le trompe pas
        protected override float RotPushFactor => 0.1f;
        public override int ContactDamageAmount => 15;
        public override bool SuppressContactDamage => IsStunned;
        public bool Sweeping => state == State.Sweep;

        public RoiRatGouttiere(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = MaxHealth; Speed = 78f; Scale = 1.16f; // feuille 512
        }

        protected override void CheckStinkDamage(Player player)
        {
            foreach (var cloud in player.ActiveClouds)
            {
                if (!cloud.IsActive || !cloud.IsOffensive || !cloud.Hitbox.Intersects(Hitbox))
                    continue;
                Vector2 toPlayer = player.Position - Position;
                if (toPlayer.Length() > 0) toPlayer.Normalize();
                bool fromBehind = Vector2.Dot(facing, toPlayer) < -0.2f;
                cloud.IsActive = false;
                // Armure frontale toutes phases ; phase 3 de face = clang.
                // Dos ou sonné = fenêtre. Coca : les bulles piquent sous
                // sa bedaine (multiplicateur un peu meilleur)
                if (Phase < 3 || IsStunned || fromBehind)
                {
                    bool window = IsStunned || fromBehind;
                    float mult = window
                        ? (cloud.Style == CloudStyle.SodaBubbles ? 0.40f : 0.32f)
                        : 0.05f;
                    Health -= ScaledRotDamage(cloud, mult);
                    hitFlashTimer = 0.18f;
                    OnHurt();
                    if (Health <= 0) { IsActive = false; GameSounds.PlayEnemyDie(GetType().Name); break; }
                }
                else GameSounds.PlayEnemyHit(GetType().Name);
            }
        }

        /// <summary>La salle invoque la meute quand ce minuteur tombe.</summary>
        public bool WantsSummon(float dt)
        {
            if (Phase != 1 || state != State.Stalk) return false;
            summonTimer -= dt;
            if (summonTimer > 0f) return false;
            summonTimer = 7f;
            return true;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            if (dist > 0) toPlayer.Normalize();
            Vector2 dir = toPlayer;
            // Transition de phase : rugissement, fenêtre de rot honnête
            if (CheckPhaseChange(Phase, ref lastPhase) && state != State.Stunned)
            {
                state = State.Stunned;
                timer = 1.7f; // ~0,9 s sonné sur les 2,6 s habituelles
                GameSounds.PlayEnemyHit(GetType().Name);
            }
            switch (state)
            {
                case State.Stalk:
                    facing = toPlayer;
                    if (dist > 130f) Position += toPlayer * Speed * (Phase == 3 ? 1.35f : 1f) * dt;
                    float cycle = Phase == 1 ? 3.4f : Phase == 2 ? 2.8f : 2.4f;
                    if (timer > cycle)
                    {
                        timer = 0f;
                        // Phase 2 : balayage si proche, charge sinon.
                        // Phase 3 : charge surtout. Phase 1 : traque/meute.
                        if (Phase == 2 && dist < 260f) state = State.TelegraphSweep;
                        else if (Phase >= 2 && dist > 110f) state = State.TelegraphCharge;
                    }
                    break;
                case State.TelegraphSweep: // il s'accroupit, queue levée, zone au sol : dash ou fuir
                    facing = toPlayer;
                    Position += new Vector2((float)Math.Sin(timer * 30f) * 1.2f, 0);
                    if (timer > 0.8f)
                    {
                        state = State.Sweep; timer = 0f; sweepHitDone = false;
                        // Le fouet part derrière lui et fait un tour complet
                        sweepAngle = (float)Math.Atan2(-facing.Y, -facing.X);
                        GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Sweep:
                    // Tour complet en 0,6 s ; dégâts seulement au moment
                    // où le fouet de queue passe sur le joueur (angle +
                    // ellipse de portée), i-frames du dash respectées
                    sweepAngle += MathHelper.TwoPi * dt / 0.6f;
                    dir = new Vector2((float)Math.Cos(sweepAngle), (float)Math.Sin(sweepAngle));
                    if (!sweepHitDone)
                    {
                        var c = Hitbox.Center.ToVector2();
                        Vector2 rel = player.Hitbox.Center.ToVector2() - c;
                        float ellipse = (rel.X * rel.X) / (SweepRadiusX * SweepRadiusX)
                                      + (rel.Y * rel.Y) / (SweepRadiusY * SweepRadiusY);
                        float playerAngle = (float)Math.Atan2(rel.Y / SweepRadiusY, rel.X / SweepRadiusX);
                        float diff = Math.Abs(MathHelper.WrapAngle(sweepAngle - playerAngle));
                        if (ellipse > 0.06f && ellipse < 1.1f && diff < 0.38f)
                        {
                            sweepHitDone = true;
                            player.TakeDamage(16, c);
                        }
                    }
                    if (timer > 0.6f) { state = State.Stalk; timer = 0f; }
                    break;
                case State.TelegraphCharge:
                    facing = toPlayer;
                    Position += new Vector2((float)Math.Sin(timer * 38f) * 2f, 0);
                    if (timer > 0.65f)
                    { chargeDir = toPlayer; facing = chargeDir; state = State.Charge; timer = 0f; }
                    break;
                case State.Charge:
                    dir = chargeDir;
                    Vector2 next = Position + chargeDir * 430f * dt;
                    bool hitWall = next.X < 48 || next.X > Game1.VirtualWidth - 190
                                || next.Y < 70 || next.Y > Game1.VirtualHeight - 190;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 48, Game1.VirtualWidth - 190),
                        MathHelper.Clamp(next.Y, 70, Game1.VirtualHeight - 190));
                    if (hitWall || timer > 1.0f)
                    {
                        state = hitWall ? State.Stunned : State.Stalk;
                        timer = 0f;
                        if (hitWall) GameSounds.PlayEnemyHit(GetType().Name);
                    }
                    break;
                case State.Stunned:
                    dir = Vector2.Zero;
                    if (timer > 2.6f) { state = State.Stalk; timer = 0f; }
                    break;
            }
            if (dir != Vector2.Zero)
                currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                    ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            int frameMs = state == State.Charge ? 50 : state == State.Stunned ? 420 : 115;
            if (animationTimer >= frameMs) { currentFrame = (currentFrame + 1) % 4; animationTimer = 0; }
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            // Balayage de queue lisible (F9 23:26) : zone de danger
            // douce au sol pendant le télégraphe, puis fouet de queue
            // rose qui tourne avec traînée de poussière. Aucun carré.
            if (IsActive && (SweepTelegraphed || Sweeping))
            {
                var c = Hitbox.Center.ToVector2();
                if (SweepTelegraphed)
                {
                    float pulse = 0.10f + 0.06f * (float)Math.Sin(timer * 14f);
                    spriteBatch.Draw(Assets.Shadow,
                        new Rectangle((int)(c.X - SweepRadiusX), (int)(c.Y - SweepRadiusY),
                            (int)(SweepRadiusX * 2), (int)(SweepRadiusY * 2)),
                        new Color(200, 40, 30) * pulse);
                    for (int i = 0; i < 48; i++)
                    {
                        float a = i * MathHelper.TwoPi / 48f;
                        var pt = new Vector2(c.X + (float)Math.Cos(a) * SweepRadiusX,
                                             c.Y + (float)Math.Sin(a) * SweepRadiusY);
                        int r = 9;
                        spriteBatch.Draw(Assets.Shadow,
                            new Rectangle((int)pt.X - r, (int)pt.Y - r, r * 2, r * 2),
                            new Color(220, 60, 45) * 0.32f);
                    }
                }
                else
                {
                    // Traînée de poussière sale derrière le fouet
                    for (int k = 14; k >= 0; k--)
                    {
                        float a = sweepAngle - k * 0.10f;
                        var tip = new Vector2(c.X + (float)Math.Cos(a) * SweepRadiusX,
                                              c.Y + (float)Math.Sin(a) * SweepRadiusY);
                        float fade = 1f - k / 15f;
                        int r = (int)(26 * fade) + 6;
                        spriteBatch.Draw(Assets.Shadow,
                            new Rectangle((int)tip.X - r, (int)tip.Y - r, r * 2, r * 2),
                            new Color(120, 130, 70) * (0.30f * fade));
                    }
                    // Le fouet lui-même : queue rose du centre à la pointe
                    // Queue courbée en spirale : la base traîne derrière
                    // la pointe, pas un rayon droit façon laser
                    for (int i = 0; i <= 20; i++)
                    {
                        float t = i / 20f;
                        float a = sweepAngle - (1f - t) * 0.55f;
                        var pt = new Vector2(
                            c.X + (float)Math.Cos(a) * SweepRadiusX * t,
                            c.Y + (float)Math.Sin(a) * SweepRadiusY * t);
                        int r = (int)(14 - 8 * t);
                        spriteBatch.Draw(Assets.Shadow,
                            new Rectangle((int)pt.X - r, (int)pt.Y - r, r * 2, r * 2),
                            new Color(216, 140, 130) * 0.95f);
                    }
                }
            }
            base.Draw(spriteBatch);
            if (!IsActive) return;
            // Pas de couronne (Michael 23:26) : taille + teinte suffisent
            if (IsStunned)
                spriteBatch.DrawString(Assets.GameFont, "* * *",
                    Position + new Vector2(52, -20), Color.Gold);
        }
    }
}
