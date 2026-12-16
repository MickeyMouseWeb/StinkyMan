using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Rat de fromage : gourmand obsédé. Il ne zigzague pas
    /// comme le rat d'égout : il approche en feinte, pas de côté sec à
    /// mi-distance, puis bond rectiligne verrouillé. Le coca et l'Aura
    /// le rendent fou : plus vite, feinte sautée, bond prévisible.
    /// Blessé, il ne fuit pas : il contre-bondit. Faiblesse : dash
    /// latéral pendant le bond, rot quand il est verrouillé.</summary>
    public class RatFromage : Rat
    {
        private enum State { Approach, Feint, Lunge, Recover }
        private State state = State.Approach;
        private float timer = 0f;
        private Vector2 lungeDir = Vector2.Zero;
        private float feintSign = 1f;

        protected override float SenseRadius => 380f;
        protected override float MemoryDuration => 3.5f;

        public RatFromage(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 70;
            Speed = 165f;
            Scale = 0.60f; // feuille 512
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            // Pas de panique chez le gourmand : contre-bond immédiat
            if (state == State.Approach || state == State.Recover)
            {
                lungeDir = DirTo(Position, player.Position);
                state = State.Lunge;
                timer = 0f;
            }
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            bool fou = player.SodaBoostTimer > 0f || player.IsAuraActive;
            Vector2 target = IsAlerted ? LastKnownPlayerPos : player.Position;
            Vector2 toward = DirTo(Position, target);
            float dist = Vector2.Distance(Position, target);
            Vector2 dir = toward;

            if (!IsAlerted)
            {
                // Renifle les miettes en rond, sans foncer sur personne
                dir = new Vector2((float)Math.Cos(timer * 1.4f),
                                  (float)Math.Sin(timer * 1.1f));
                Position += dir * Speed * 0.32f * dt;
            }
            else switch (state)
            {
                case State.Approach:
                    Position += toward * Speed * (fou ? 1.25f : 0.92f) * dt;
                    if (dist < (fou ? 190f : 150f) && timer > 0.5f)
                    {
                        feintSign = -feintSign;
                        state = fou ? State.Lunge : State.Feint;
                        if (fou) lungeDir = toward;
                        timer = 0f;
                    }
                    break;
                case State.Feint: // pas de côté sec, puis bond
                    dir = new Vector2(-toward.Y, toward.X) * feintSign;
                    Position += dir * Speed * 1.5f * dt;
                    if (timer > 0.32f)
                    {
                        lungeDir = DirTo(Position, player.Position);
                        state = State.Lunge;
                        timer = 0f;
                    }
                    break;
                case State.Lunge: // verrouillé : dash latéral = esquive
                    dir = lungeDir;
                    Position += dir * 385f * dt;
                    if (timer > 0.42f) { state = State.Recover; timer = 0f; }
                    break;
                case State.Recover: // souffle, vulnérable
                    dir = Vector2.Zero;
                    if (timer > 0.65f) { state = State.Approach; timer = 0f; }
                    break;
            }

            Position = new Vector2(
                MathHelper.Clamp(Position.X, 38, Game1.VirtualWidth - 100),
                MathHelper.Clamp(Position.Y, 64, Game1.VirtualHeight - 100));
            Animate(gameTime, dir, state == State.Lunge ? 55 : 100);
        }
    }

    /// <summary>Chauve-souris : chasse à l'écholocation. Elle ne plonge
    /// que sur un StinkyMan qui bouge (ou tout proche) ; immobile ou sous
    /// Aura, elle tourne en cercles confus de plus en plus larges.
    /// Blessée, elle s'affole en vol erratique vers le plafond.
    /// Faiblesse : s'arrêter / Aura pour la semer, rot pendant le piqué
    /// verrouillé.</summary>
    public class ChauveSouris : Enemy
    {
        private enum State { Circle, Dive, Panic }
        private State state = State.Circle;
        private float timer = 0f;
        private float confused = 0f;
        private Vector2 diveDir = Vector2.Zero;
        private readonly Vector2 home;

        protected override float SenseRadius => 420f;
        protected override float MemoryDuration => 2f;
        protected override int AuraReaction => -1; // écho brouillé par la benne

        public ChauveSouris(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 35;
            Speed = 120f;
            Scale = 0.22f;
            home = pos;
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
            Vector2 toPlayer = player.Position - Position;
            float dist = toPlayer.Length();
            Vector2 dir = Vector2.Zero;
            bool playerMoving = PlayerVelocity.Length() > 45f;
            bool hears = IsAlerted && (playerMoving || dist < 95f)
                         && !PlayerHiddenByAura(player);

            switch (state)
            {
                case State.Panic:
                    dir = DirTo(Position, home + new Vector2(0, -40));
                    Vector2 perpP = new Vector2(-dir.Y, dir.X);
                    Position += (dir + perpP * (float)Math.Sin(timer * 19f))
                                * Speed * 1.8f * dt;
                    if (timer > 0.9f) { state = State.Circle; timer = 0f; }
                    break;
                case State.Dive: // verrouillé sur l'écho reçu
                    dir = diveDir;
                    Position += dir * 340f * dt;
                    if (timer > 0.55f) { state = State.Circle; timer = 0f; }
                    break;
                case State.Circle:
                    confused = hears ? 0f : Math.Min(confused + dt, 3f);
                    Vector2 center = IsAlerted ? LastKnownPlayerPos : home;
                    float radius = 120f + confused * 55f;
                    float angle = timer * 2.5f;
                    Vector2 orbit = center + new Vector2(
                        (float)Math.Cos(angle), (float)Math.Sin(angle) * 0.7f) * radius;
                    dir = DirTo(Position, orbit);
                    Position += dir * Speed * (hears ? 1.25f : 0.85f) * dt;
                    if (hears && timer > 2.2f && dist < 320f && dist > 45f)
                    {
                        diveDir = DirTo(Position,
                            player.Position + PlayerVelocity * 0.18f);
                        state = State.Dive;
                        timer = 0f;
                    }
                    break;
            }

            Position = new Vector2(
                MathHelper.Clamp(Position.X, 36, Game1.VirtualWidth - 92),
                MathHelper.Clamp(Position.Y, 58, Game1.VirtualHeight - 92));
            Animate(gameTime, dir, state == State.Dive ? 45 : 80);
        }
    }

    /// <summary>Mouche toxique : artilleuse volante. Contrairement à la
    /// mouche de décharge, elle ne colle jamais : elle tient 200-260 px,
    /// strafe, crache en anticipant la course, et recule en crachant si
    /// StinkyMan charge/dashe vers elle. Le coca l'excite (crachats plus
    /// rapides). Faiblesse : la coincer au mur, dash à travers son tir
    /// puis rot à bout portant.</summary>
    public class MoucheToxique : Mouche
    {
        private float timer = 0f;
        private float shootTimer = 1.4f;
        private float strafeSign = 1f;
        private readonly Vector2 home;

        protected override float SenseRadius => 430f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => 1;

        public MoucheToxique(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 40;
            Speed = 92f;
            Scale = 0.24f;
            home = pos;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            strafeSign = -strafeSign;
            shootTimer = Math.Min(shootTimer, 0.7f); // crachat de panique
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            shootTimer -= dt;
            Vector2 toward = DirTo(Position, player.Position);
            float dist = Vector2.Distance(Position, player.Position);
            Vector2 dir;

            if (!IsAlerted)
            {
                Vector2 rond = home + new Vector2(
                    (float)Math.Cos(timer * 1.6f) * 70f,
                    (float)Math.Sin(timer * 2.2f) * 40f);
                dir = DirTo(Position, rond);
                Position += dir * Speed * 0.65f * dt;
            }
            else
            {
                bool playerRush = (player.IsDashing || player.IsCharging)
                    && Vector2.Dot(player.IsCharging ? player.ChargeDir : player.Facing,
                                   DirTo(player.Position, Position)) > 0.6f;
                Vector2 perp = new Vector2(-toward.Y, toward.X) * strafeSign;
                if (dist < 195f || playerRush)
                    dir = -toward + perp * 0.4f;      // recule en gardant l'angle
                else if (dist > 265f)
                    dir = toward + perp * 0.35f;      // se replace à portée
                else
                    dir = perp;                        // strafe à distance de tir
                if (dir.Length() > 0) dir.Normalize();
                Position += dir * Speed * (playerRush ? 1.7f : 1.15f) * dt;

                if (shootTimer <= 0f && dist < 360f && dist > 70f)
                {
                    Vector2 aim = DirTo(Position, PredictedPlayerPos(0.32f));
                    Projectiles.Add(new EnemyProjectile(projectileTexture,
                        Position + new Vector2(20, 20), aim * 235f, 2.5f, 12,
                        new Color(110, 225, 55)));
                    shootTimer = player.SodaBoostTimer > 0f ? 1.6f : 2.3f;
                }
            }

            Position += new Vector2(0, (float)Math.Sin(timer * 9f) * 14f * dt);
            Position = new Vector2(
                MathHelper.Clamp(Position.X, 36, Game1.VirtualWidth - 96),
                MathHelper.Clamp(Position.Y, 60, Game1.VirtualHeight - 96));
            Animate(gameTime, dir, 75);
        }
    }

    /// <summary>Araignée de crasse : embuscade au plafond. Elle sent les
    /// vibrations : un dash ou une charge la fait descendre de loin, l'Aura
    /// (odeur de benne, proie sans intérêt) la laisse pendre sauf à bout
    /// portant. Au sol elle avance par à-coups et crache sa toile en
    /// anticipant la course ; blessée au sol, elle remonte se mettre à
    /// l'abri puis redescend. Faiblesse : la faire descendre à vide avec
    /// un dash, rot pendant la remontée.</summary>
    public class AraigneeCrasse : Enemy
    {
        private enum State { Ceiling, Dropping, Hunting, Rising }
        private State state = State.Ceiling;
        private float timer = 0f;
        private float webTimer = 2f;
        private readonly Vector2 home;

        protected override float SenseRadius => 300f;
        protected override float MemoryDuration => 4f;
        protected override int AuraReaction => -1;

        public AraigneeCrasse(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 55;
            Speed = 105f;
            Scale = 0.26f;
            home = pos;
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            // Blessée au sol : elle remonte à son fil, puis redescendra
            if (state == State.Hunting) state = State.Rising;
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
                    // Pend au plafond, se balance, attend le passage.
                    // Vibrations (dash/charge) : elle descend de loin.
                    // Aura : proie sans intérêt, sauf collée dessous.
                    Position = home + new Vector2((float)Math.Sin(timer * 1.6f) * 14f, 0);
                    float dropRadius = (player.IsDashing || player.IsCharging) ? 235f
                        : player.IsAuraActive ? 72f : 150f;
                    if (dist < dropRadius) { state = State.Dropping; timer = 0f; }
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
                        Vector2 aim = DirTo(Position, PredictedPlayerPos(0.3f));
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

    /// <summary>Fromage vivant : saute vers StinkyMan seulement s'il le
    /// sent (sinon il somnole en sautillant sur place), se divise en deux
    /// minis à sa mort (Room). Les minis, eux, paniquent : premier saut
    /// loin du joueur, puis ils reviennent. Les bulles de coca le font
    /// fondre (dégâts x2). L'Aura l'attire comme une cave d'affinage.</summary>
    public class FromageVivant : Enemy
    {
        private float hopTimer = 0f;
        private Vector2 hopDir = Vector2.Zero;
        public bool IsMini { get; set; } = false;
        public bool SplitDone { get; set; } = false;
        private bool miniPanicked = false;

        protected override float SenseRadius => 330f;
        protected override float MemoryDuration => 3f;
        protected override int AuraReaction => 1;
        protected override float RotDamageMultiplier(StinkyCloud cloud) =>
            cloud.Style == CloudStyle.SodaBubbles ? 2f : 1f;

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
                Vector2 toPlayer;
                if (!IsAlerted)
                    toPlayer = new Vector2((float)Math.Cos(hopTimer * 2.3f),
                                           (float)Math.Sin(hopTimer * 1.9f)) * 0.35f;
                else if (IsMini && !miniPanicked)
                {
                    // Naissance paniquée : premier saut loin de StinkyMan
                    miniPanicked = true;
                    toPlayer = DirTo(player.Position, Position);
                }
                else toPlayer = DirTo(Position, LastKnownPlayerPos);
                // Vise légèrement à côté, imprévisible
                float angle = (float)(new Random().NextDouble() - 0.5) * 0.7f;
                hopDir = new Vector2(
                    toPlayer.X * (float)Math.Cos(angle) - toPlayer.Y * (float)Math.Sin(angle),
                    toPlayer.X * (float)Math.Sin(angle) + toPlayer.Y * (float)Math.Cos(angle));
                currentDirection = Math.Abs(hopDir.X) > Math.Abs(hopDir.Y)
                    ? (hopDir.X < 0 ? 2 : 3) : (hopDir.Y < 0 ? 1 : 0);
            }
            if (phase >= 0.7f)
                Position += hopDir * Speed * (IsMini ? 1.3f : 1f) * (IsAlerted ? 1f : 0.4f) * dt;
            currentFrame = phase < 0.7f ? 0 : (phase < 0.88f ? 1 : 2);
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }
    }
}

namespace StinkyMan.Entities
{
    /// <summary>Mini-boss Rat Alpha : énorme, gratte le sol (télégraphe
    /// honnête) puis charge en ligne verrouillée. Insensible au rot :
    /// seules les 3 caisses poussées le blessent (plan v3, inchangé).
    /// Chaque caisse l'enrage : charge plus rapide, télégraphe plus court,
    /// et à la dernière il feinte un pas de côté avant de charger.
    /// Son nez perce l'Aura. Faiblesse : esquiver la charge, caisse.</summary>
    public class RatAlpha : Rat
    {
        private enum State { Stalk, Telegraph, Charge, Recover }
        private State state = State.Stalk;
        private float timer = 0f;
        private Vector2 chargeDir = Vector2.Zero;
        private bool feinted = false;

        protected override float SenseRadius => 1000f;
        protected override int AuraReaction => 0; // nez de chef de meute
        /// <summary>0, 1 ou 2 caisses reçues (120 PV, 40 par caisse).</summary>
        public int CratesTaken => Health > 80 ? 0 : Health > 40 ? 1 : 2;
        // StunTimer : celui de Enemy (Enemy.Update le décrémente et
        // saute UpdateBehavior) ; ne pas le masquer ici (CS0108)
        public float CrateHitCooldown { get; set; } = 0f;

        public RatAlpha(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = 120; Speed = 95f; Scale = 0.84f; // feuille 512
        }

        protected override void OnHealthLost(int amount, Player player)
        {
            // Caisse reçue : il repart de zéro, enragé, sans reprendre
            // une charge interrompue par l'étourdissement de Room
            state = State.Stalk;
            timer = 0f;
        }

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            if (CrateHitCooldown > 0) CrateHitCooldown -= dt;
            Vector2 toward = DirTo(Position, player.Position);
            float dist = Vector2.Distance(Position, player.Position);
            Vector2 dir = toward;
            int rage = CratesTaken;

            switch (state)
            {
                case State.Stalk:
                    if (dist > 85f)
                        Position += toward * Speed * (1f + rage * 0.18f) * dt;
                    if (timer > 2.2f - rage * 0.35f && dist > 110f && dist < 440f)
                    {
                        state = State.Telegraph;
                        timer = 0f;
                        feinted = false;
                    }
                    break;
                case State.Telegraph: // gratte le sol, vise : esquivable
                    Position += new Vector2((float)Math.Sin(timer * 40f) * 2.2f, 0);
                    float telegraph = 0.62f - rage * 0.09f;
                    if (rage >= 2 && !feinted && timer > telegraph * 0.55f)
                    {
                        // Dernière phase : feinte latérale avant la charge
                        feinted = true;
                        Vector2 perp = new Vector2(-toward.Y, toward.X);
                        Position += perp * 46f;
                    }
                    if (timer > telegraph)
                    {
                        chargeDir = DirTo(Position, player.Position);
                        state = State.Charge;
                        timer = 0f;
                    }
                    break;
                case State.Charge: // verrouillée, plus rapide à chaque caisse
                    dir = chargeDir;
                    Position += chargeDir * (340f + rage * 45f) * dt;
                    if (timer > 0.75f) { state = State.Recover; timer = 0f; }
                    break;
                case State.Recover: // souffle : fenêtre pour pousser la caisse
                    dir = Vector2.Zero;
                    if (timer > 0.9f - rage * 0.15f) { state = State.Stalk; timer = 0f; }
                    break;
            }

            Position = new Vector2(
                MathHelper.Clamp(Position.X, 45, Game1.VirtualWidth - 130),
                MathHelper.Clamp(Position.Y, 75, Game1.VirtualHeight - 130));
            Animate(gameTime, dir, state == State.Charge ? 55
                : state == State.Telegraph ? 70 : 130);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            base.Draw(spriteBatch);
            if (IsActive && state == State.Telegraph)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(52, -20), Color.Red);
        }
    }
}
