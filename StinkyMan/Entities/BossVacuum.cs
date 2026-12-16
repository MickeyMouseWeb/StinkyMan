using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>Boss du donjon fromagerie : l'Aspirateur Géant de CleanMan.
    /// Refonte 2026-12-15 (retour Michael : « on peut rester devant et
    /// roter, il meurt en 10 s »). Cycle lisible, toujours le même :
    /// 1) POURSUITE : il se déplace vers StinkyMan (orbitale à portée,
    ///    recrache des débris en phase 2+).
    /// 2) ASPIRATION télégraphiée (0,85 s, « ASPIRATION ! », cône dessiné,
    ///    direction verrouillée à la fin du télégraphe) puis aspiration
    ///    puissante 2,6 s : elle attire StinkyMan dans le cône, sauf si un
    ///    obstacle solide de la salle (pilier, meules, tonneaux...) coupe
    ///    la ligne boss->joueur — se cacher derrière bloque tout. Il
    ///    avance lentement pendant l'aspiration. Aspiré jusqu'au contact :
    ///    dégâts + éjection, il s'étouffe sur StinkyMan (pas de soft-lock).
    /// 3) SURCHAUFFE 2,4-3 s : moteur coupé, immobile, vapeur — LA fenêtre
    ///    de dégâts (rot x0,34, coca x0,42 ; hors surchauffe le filtre/
    ///    armure ne laisse passer que x0,035, roter devant ne sert à rien).
    /// 4) CHARGE télégraphiée (double en phase 3), puis retour en poursuite.
    /// Contact : 16 dégâts, sauf pendant la surchauffe (fenêtre honnête).
    /// Le grappin ne le sonne qu'à moitié (masse) mais ouvre aussi la fenêtre.</summary>
    public class BossVacuum : VacuumBot
    {
        public bool SummonedFlies { get; set; } = false;
        public const int MaxHealth = 480;
        private enum State { Stalk, SuckTelegraph, Suck, Overheat, Telegraph, Charge }
        private State state = State.Stalk;
        private float timer = 0f;
        private float spitTimer = 3f;
        private int chargesLeft = 1;
        private Vector2 chargeDir = Vector2.Zero;
        private Vector2 suckDir = new Vector2(0, 1); // verrouillée au télégraphe
        private float suckSoundTimer = 0f;
        public int Phase => Health > MaxHealth * 2 / 3 ? 1
            : Health > MaxHealth / 3 ? 2 : 3;
        public bool IsOverheated => state == State.Overheat;
        /// <summary>Aspiration en cours (télégraphe ou active) : lu par les tests/HUD.</summary>
        public bool IsSucking => state == State.Suck;
        public bool SuckTelegraphed => state == State.SuckTelegraph;

        protected override float SenseRadius => 1000f;
        protected override int AuraReaction => 0; // capteur géant : l'Aura ne suffit pas
        protected override float RotPushFactor => 0.1f; // masse
        protected override bool ClogOnSoda => false;
        public override int ContactDamageAmount => 16;
        public override bool SuppressContactDamage => IsOverheated;

        // Équilibrage : jet de rot ~170-290 dégâts/s bruts à bout portant.
        // Fenêtre surchauffe ~3 s collé dessus : ~170 dégâts par cycle,
        // donc ~3 cycles propres. Hors fenêtre : ~6-10 dégâts/s de chip,
        // et le contact + l'aspiration punissent le tanking devant.
        public const float OverheatRotMultiplier = 0.34f;
        public const float OverheatSodaMultiplier = 0.42f;
        public const float ArmorRotMultiplier = 0.035f;
        public const float ArmorSodaMultiplier = 0.05f;
        public const float SuckRange = 470f;
        public const float SuckConeCos = 0.45f; // ~63° de demi-angle

        public BossVacuum(Texture2D sheet, Vector2 pos, GraphicsDevice gd) : base(sheet, pos, gd)
        {
            Health = MaxHealth;
            Speed = 74f;
            Scale = 0.55f;
        }

        public override void GrappleStun() =>
            StunTimer = Math.Max(StunTimer, 1.1f); // trop lourd pour 2 s

        protected override float RotDamageMultiplier(StinkyCloud cloud)
        {
            bool soda = cloud.Style == CloudStyle.SodaBubbles;
            // Fenêtre : surchauffe, ou sonné au grappin/charge dans un mur
            if (IsOverheated || IsStunnedByGrapple)
                return soda ? OverheatSodaMultiplier : OverheatRotMultiplier;
            return soda ? ArmorSodaMultiplier : ArmorRotMultiplier;
        }

        protected override void CheckStinkDamage(Player player)
        {
            // Coca pendant la surchauffe : le filtre se bouche pour de bon,
            // la fenêtre dure plus longtemps (timer recule)
            if (IsOverheated)
                foreach (var cloud in player.ActiveClouds)
                    if (cloud.IsActive && cloud.IsOffensive
                        && cloud.Style == CloudStyle.SodaBubbles
                        && cloud.Hitbox.Intersects(Hitbox))
                        timer = Math.Max(0f, timer - 0.8f);
            base.CheckStinkDamage(player);
        }

        /// <summary>Force d'aspiration à cette distance : plus on est près,
        /// plus ça arrache (vitesse joueur 160 px/s, dash 620). À 150 px
        /// on ne s'en sort pas en courant droit devant ; de côté, hors du
        /// cône, ou derrière un obstacle, on est tranquille.</summary>
        public static float SuckStrength(float dist) =>
            MathHelper.Clamp(430f - dist * 0.55f, 150f, 360f);

        protected override void UpdateBehavior(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;
            Vector2 bossCenter = Hitbox.Center.ToVector2();
            Vector2 playerCenter = player.Hitbox.Center.ToVector2();
            Vector2 toPlayer = playerCenter - bossCenter;
            float dist = toPlayer.Length();
            Vector2 toward = dist > 0.01f ? toPlayer / dist : new Vector2(0, 1);
            Vector2 dir = toward;

            switch (state)
            {
                case State.Stalk:
                    spitTimer -= dt;
                    // Poursuite active : il vient chercher StinkyMan, puis
                    // orbite à portée d'aspiration au lieu de se coller
                    float speed = Speed * (Phase == 3 ? 1.3f : 1f);
                    if (dist > 190f)
                        Position += toward * speed * dt;
                    else if (dist < 120f)
                        Position -= toward * speed * 0.55f * dt;
                    else
                        Position += new Vector2(-toward.Y, toward.X)
                            * speed * 0.6f * dt;
                    // Phase 2+ : recrache les débris aspirés en éventail
                    if (Phase >= 2 && spitTimer <= 0f && dist > 170f && dist < 520f)
                    {
                        spitTimer = Phase == 3 ? 2.8f : 3.6f;
                        float baseA = (float)Math.Atan2(toward.Y, toward.X);
                        for (int i = -2; i <= 2; i++)
                        {
                            float a = baseA + i * 0.21f;
                            Projectiles.Add(new EnemyProjectile(projectileTexture,
                                bossCenter,
                                new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 240f,
                                2f, 12, new Color(190, 175, 150)));
                        }
                        GameSounds.VacuumSuck?.Play(0.8f, -0.5f, 0f);
                    }
                    if (timer > (Phase == 3 ? 2.0f : 2.5f))
                    {
                        state = State.SuckTelegraph;
                        timer = 0f;
                        GameSounds.BossVacuumSuck?.Play(0.9f, -0.35f, 0f);
                    }
                    break;

                case State.SuckTelegraph:
                    // Moteur qui monte dans les tours, il vise : le cône
                    // dessiné suit le joueur, puis se verrouille
                    suckDir = toward;
                    dir = toward;
                    Position += new Vector2((float)Math.Sin(timer * 46f) * 2f, 0);
                    if (timer > 0.85f)
                    {
                        state = State.Suck;
                        timer = 0f;
                        suckSoundTimer = 0f;
                        GameSounds.BossVacuumSuck?.Play(1f, 0.1f, 0f);
                    }
                    break;

                case State.Suck:
                    dir = suckDir;
                    // Il avance lentement dans l'axe verrouillé : rester
                    // caché derrière le même pilier finit par ne plus suffire
                    Position += suckDir * 34f * dt;
                    suckSoundTimer -= dt;
                    if (suckSoundTimer <= 0f)
                    {
                        suckSoundTimer = 0.9f;
                        GameSounds.BossVacuumSuck?.Play(0.75f, 0.25f, 0f);
                    }
                    bool inCone = Vector2.Dot(suckDir, toward) > SuckConeCos;
                    bool hidden = LineBlocked(bossCenter, playerCenter);
                    if (!player.IsDashing && !player.IsGrappling
                        && inCone && !hidden && dist < SuckRange && dist > 40f)
                        player.ExternalPull -= toward * SuckStrength(dist);
                    // Aspiré jusqu'à la bouche : dégâts, éjection par le
                    // knockback, et il s'étouffe -> surchauffe immédiate.
                    // Jamais coincé dans la bouche (invincibilité + recul).
                    if (dist < 88f && Hitbox.Intersects(player.Hitbox))
                    {
                        player.TakeDamage(16, bossCenter);
                        GameSounds.BossOverheat?.Play();
                        state = State.Overheat;
                        timer = 0f;
                        break;
                    }
                    if (timer > (Phase == 3 ? 3.0f : 2.6f))
                    {
                        // Le moteur a forcé : surchauffe, fenêtre de rot
                        GameSounds.BossOverheat?.Play();
                        state = State.Overheat;
                        timer = 0f;
                    }
                    break;

                case State.Overheat: // fenêtre de rot : vapeur, moteur coupé
                    dir = Vector2.Zero;
                    float overheat = Phase == 1 ? 3.0f : Phase == 2 ? 2.7f : 2.4f;
                    if (timer > overheat)
                    {
                        chargesLeft = Phase == 3 ? 2 : 1;
                        state = State.Telegraph;
                        timer = 0f;
                    }
                    break;

                case State.Telegraph: // charge : ! , il vise
                    dir = toward;
                    Position += new Vector2((float)Math.Sin(timer * 46f) * 2f, 0);
                    if (timer > 0.6f)
                    {
                        chargeDir = toward;
                        state = State.Charge;
                        timer = 0f;
                    }
                    break;

                case State.Charge:
                    dir = chargeDir;
                    Vector2 next = Position + chargeDir * (Phase == 3 ? 385f : 340f) * dt;
                    bool hitWall = next.X < 40 || next.X > Game1.VirtualWidth - 180
                                || next.Y < 66 || next.Y > Game1.VirtualHeight - 180;
                    Position = new Vector2(
                        MathHelper.Clamp(next.X, 40, Game1.VirtualWidth - 180),
                        MathHelper.Clamp(next.Y, 66, Game1.VirtualHeight - 180));
                    if (hitWall || timer > 0.68f)
                    {
                        chargesLeft--;
                        if (chargesLeft > 0 && !hitWall)
                        { state = State.Telegraph; timer = 0f; }
                        else if (hitWall)
                        {
                            // Foncé dans le mur : sonné, mini-fenêtre bonus
                            StunTimer = Math.Max(StunTimer, 1.2f);
                            GameSounds.PlayEnemyHit(GetType().Name);
                            state = State.Stalk;
                            timer = 0f;
                        }
                        else { state = State.Stalk; timer = 0f; }
                    }
                    break;
            }

            Position = new Vector2(
                MathHelper.Clamp(Position.X, 40, Game1.VirtualWidth - 160),
                MathHelper.Clamp(Position.Y, 60, Game1.VirtualHeight - 160));

            SetVacuumMotor(!IsOverheated);
            animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (animationTimer >= (state == State.Charge ? 70 : IsOverheated ? 380 : 140))
            {
                currentFrame = (currentFrame + 1) % 4;
                animationTimer = 0;
            }
            int row = (dir != Vector2.Zero ? dir.X : toward.X) < 0 ? 2 : 3;
            SourceRectangle = new Rectangle(
                currentFrame * frameWidth, row * frameHeight,
                frameWidth, frameHeight);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            // Cône d'aspiration : traits convergents animés vers la bouche.
            // Télégraphe = pâle et lent (on voit où ça va aspirer),
            // aspiration = vif et rapide. Dessiné sous le sprite.
            if (IsActive && (SuckTelegraphed || IsSucking))
            {
                Vector2 mouth = Hitbox.Center.ToVector2();
                float baseA = (float)Math.Atan2(suckDir.Y, suckDir.X);
                float t = (float)timer;
                Color col = IsSucking
                    ? new Color(170, 225, 255) * 0.75f
                    : new Color(170, 225, 255) * 0.35f;
                for (int i = -3; i <= 3; i++)
                {
                    float a = baseA + i * 0.20f;
                    Vector2 ray = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                    for (int k = 0; k < 5; k++)
                    {
                        // Les traits filent vers la bouche pendant l'aspiration
                        float frac = IsSucking
                            ? 1f - ((t * 1.6f + k * 0.2f) % 1f)
                            : 0.25f + k * 0.18f;
                        Vector2 p = mouth + ray * (60f + frac * 330f);
                        int size = IsSucking ? 9 : 7;
                        spriteBatch.Draw(Assets.Pixel,
                            new Rectangle((int)p.X - size / 2, (int)p.Y - 3, size, 6),
                            col);
                    }
                }
            }
            base.Draw(spriteBatch);
            if (!IsActive) return;
            if (state == State.Telegraph)
                spriteBatch.DrawString(Assets.GameFont, "!",
                    Position + new Vector2(58, -22), Color.Red);
            if (SuckTelegraphed || IsSucking)
                spriteBatch.DrawString(Assets.GameFont, "ASPIRATION !",
                    Position + new Vector2(18, -24), Color.Cyan);
            if (IsOverheated)
            {
                spriteBatch.DrawString(Assets.GameFont, "SURCHAUFFE !",
                    Position + new Vector2(16, -22), Color.Orange);
                // Vapeur qui s'échappe du moteur coupé
                var hb = Hitbox;
                for (int i = 0; i < 3; i++)
                {
                    float ph = (timer * 1.4f + i * 0.33f) % 1f;
                    Vector2 p = new Vector2(hb.Center.X - 24 + i * 24,
                        hb.Y - 30 - ph * 44f);
                    int size = 12 + (int)(ph * 16f);
                    spriteBatch.Draw(Assets.Shadow,
                        new Rectangle((int)p.X - size / 2, (int)p.Y - size / 2, size, size),
                        Color.White * (0.35f * (1f - ph)));
                }
            }
        }
    }
}
