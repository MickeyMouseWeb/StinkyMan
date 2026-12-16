using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using System;
using System.Collections.Generic;

namespace StinkyMan.Entities
{
    /// <summary>StinkyMan. CONTRÔLES (chantier B, demande Michael
    /// 2026-12-15) :
    /// - Déplacement : ZQSD / WASD / flèches.
    /// - Rot (attaque de base) : CLIC GAUCHE maintenu (Espace ou J en secours).
    /// - Outil actif équipé : CLIC DROIT pour l'utiliser (X en secours
    ///   clavier unique). Fini Maj/K, F, G, C, L, B : une seule façon
    ///   d'utiliser l'équipement actif.
    /// - Changer d'outil actif : MOLETTE souris (deux sens), Tab ou
    ///   clic molette. L'outil équipé est montré en gros dans le HUD
    ///   (case « clic droit » en haut à droite, nom + recharge).
    /// - Tout nouvel outil débloqué s'équipe automatiquement ; la
    ///   canette de coca, elle, ne vole jamais la place (loot fréquent).
    /// - VISÉE SOURIS (précision Michael) : rot au clic gauche et outil
    ///   au clic droit partent vers la souris (direction continue, pas
    ///   seulement 4 axes) ; le sprite se tourne vers elle. Au clavier
    ///   (Espace/J, X), direction du personnage comme avant — une
    ///   souris garée dans un coin ne détourne pas le jeu clavier.
    ///   Souris collée sur StinkyMan (&lt; 28 px virtuels) : direction
    ///   du personnage, pas de visée instable.</summary>
    public class Player : GameObject
    {
        public float Speed { get; set; } = 160f;
        public float StinkMeter { get; set; } = 100f;
        public float MaxStink { get; set; } = 100f;
        public bool HasBadBreath { get; set; } = false;
        /// <summary>Pet Propulsif (donjon 2) : outil actif clic droit,
        /// dash i-frames, recharge 0,8 s, gratuit.</summary>
        public bool HasDash { get; set; } = false;
        public int Croutes { get; set; } = 0;
        /// <summary>Grappin-Liane de Moisissure (donjon 3) : outil actif
        /// clic droit (effet exécuté par Room via Equipment.RequestGrapple).</summary>
        public bool HasGrapple { get; set; } = false;
        /// <summary>Bottes Roquefort Sismiques (donjon 4) : outil actif clic droit, activation 10 s, déplacement libre, casse/pousse au contact. HasCharge gardé pour la sauvegarde.</summary>
        public bool HasCharge { get; set; } = false;
        /// <summary>Bombes Camembert (donjon 4) : outil actif clic droit,
        /// stock max 9 (pose exécutée par Room via Equipment.RequestBomb).</summary>
        public bool HasBombes { get; set; } = false;
        public int BombCount { get; set; } = 0;
        /// <summary>Pelle de la forge de Bruno : 0 aucune, 1 rouillée, 2 chantier, 3 dorée.</summary>
        public int PelleLevel { get; set; } = 0;
        /// <summary>Aura Camouflage de Poubelle (donjon 5) : outil actif
        /// clic droit, 4 s, caméras aveugles, ennemis/projectiles
        /// ralentis (stase fermentée).</summary>
        public bool HasAura { get; set; } = false;
        public float AuraTimer { get; private set; } = 0f;
        public float AuraCooldown { get; private set; } = 0f;
        public bool IsAuraActive => AuraTimer > 0f;
        public const float AuraDuration = 4f;
        public const float AuraCooldownMax = 8f;
        public float AuraCooldownRatio => AuraCooldown > 0f
            ? MathHelper.Clamp(1f - AuraCooldown / AuraCooldownMax, 0f, 1f) : 1f;
        public float PelleDamageMultiplier => !Equipment.PelleEquipped ? 1f
            : PelleLevel >= 3 ? 2f : PelleLevel == 2 ? 1.5f : 1f;
        /// <summary>Vitesse réelle : bottes de vase équipées = +14 %.</summary>
        public float MoveSpeed => Speed * (Equipment.BootsActive ? 1.14f : 1f) * (IsCharging ? 1.45f : 1f);
        public Vector2 Facing => facing;
        public bool IsCharging => chargeTimer > 0f;
        public Vector2 ChargeDir => chargeDir;
        public float ChargeCooldown { get; private set; } = 0f;
        public const float ChargeCooldownMax = 4f;
        public const float ChargeDuration = 10f; // bottes actives 10 s
        public float BootsTimer => chargeTimer;
        private float bootsStepTimer = 0f;
        private float chargeTimer = 0f;
        private Vector2 chargeDir = new Vector2(0, 1);
        /// <summary>Vol au grappin (géré par Room) : i-frames, franchit les fossés.</summary>
        public bool IsGrappling { get; set; } = false;
        /// <summary>Aspiration des boss/robots (px/s, accumulée par les
        /// ennemis après ResolveMovement) : consommée par Room AVANT la
        /// résolution de collisions du frame suivant, jamais en direct
        /// dans un mur ou un fossé.</summary>
        public Vector2 ExternalPull { get; set; } = Vector2.Zero;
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
        // Dernière direction de DÉPLACEMENT (pas la visée souris) :
        // Pet et Charge partent toujours par là (demande Michael).
        private Vector2 lastMoveDir = new Vector2(0, 1);
        public int KeyCount { get; set; } = 0;
        public int Capsules { get; set; } = 0;
        public int Sodas { get; set; } = 0;
        public float SodaBoostTimer { get; set; } = 0f;
        public bool SodaBoosted => SodaBoostTimer > 0f;
        private KeyboardState prevKeys;
        private MouseState prevMouse;
        private bool mouseInit = false;
        public bool CheeseAmbushCleared { get; set; } = false;
        public List<StinkyCloud> ActiveClouds { get; } = new List<StinkyCloud>();

        // ---- Outil actif (clic droit) : état d'animation/feedback ----
        /// <summary>1 → 0 après un changement d'outil : le HUD fait
        /// pulser la case clic droit.</summary>
        public float ToolSwitchPulse { get; private set; } = 0f;
        /// <summary>1 → 0 quand l'utilisation est refusée (recharge,
        /// stock vide, déjà boosté) : secousse + flash rouge HUD.</summary>
        public float ToolRefusePulse { get; private set; } = 0f;
        private ActiveTool useAnimTool = ActiveTool.None;
        private float useAnimTimer = 0f;
        private float useAnimDuration = 0.3f;
        private int prevOwnedMask = 0;
        private bool ownedMaskInit = false;
        private float auraRingTimer = 0f;
        private float sodaBubbleTimer = 0f;
        private float ghostTimer = 0f;
        private float grappleTrailTimer = 0f;
        // Images rémanentes du pet/charge : on VOIT la vitesse
        private readonly List<(Vector2 pos, Rectangle src, Color tint, float life)> ghosts =
            new List<(Vector2, Rectangle, Color, float)>();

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
        private Vector2 burpDir = new Vector2(0, 1); // direction du jet (souris ou personnage)
        private float passiveTrailTimer = 0f;

        private float invincibilityTimer = 0f;
        private Vector2 knockbackVelocity = Vector2.Zero;

        // ---- Poussée lourde (Michael 2026-12-15) : Room signale
        // l'effort chaque frame, le joueur montre qu'il force. ----
        private float pushEffortTimer = 0f;   // > 0 tant que Room pousse
        private float pushEffortTime = 0f;    // durée cumulée de l'effort
        private Vector2 pushEffortDir = new Vector2(0, 1);
        private bool pushEffortHeavy = false; // bloc métal vs caisse bois
        private bool pushEffortMoving = false;
        private float pushScrapeTimer = 0f;
        private float pushGruntTimer = 0f;
        private float pushFartTimer = 0f;
        public bool IsPushing => pushEffortTimer > 0f;

        /// <summary>Room pousse un objet lourd : arc-bouté, tremblement,
        /// grognements, petits pets d'effort, frottement bois/métal.
        /// moving=false = objet coincé, il force dans le vide.</summary>
        public void NotifyPushEffort(Vector2 dir, bool heavy, bool moving, float dt)
        {
            bool starting = pushEffortTimer <= 0f;
            pushEffortTimer = 0.12f;
            pushEffortDir = dir;
            pushEffortHeavy = heavy;
            pushEffortMoving = moving;
            pushEffortTime += dt;
            FaceTowards(dir);
            // Jambes qui poussent : pas lent et pesant, pas la marche libre
            currentFrame = (int)(pushEffortTime * 3.2f) % 2 == 0 ? 1 : 3;
            SourceRectangle = new Rectangle(currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
            if (starting)
            {
                pushEffortTime = 0f;
                pushGruntTimer = 0f;
                pushFartTimer = 0.35f + (float)rng.NextDouble() * 0.4f;
                pushScrapeTimer = 0f;
            }
            pushGruntTimer -= dt;
            if (pushGruntTimer <= 0f)
            {
                pushGruntTimer = 1.25f + (float)rng.NextDouble() * 0.6f;
                GameSounds.PushGrunt?.Play(heavy ? 0.85f : 0.65f,
                    (float)(rng.NextDouble() * 0.2 - 0.1) - (heavy ? 0.12f : 0f), 0f);
            }
            // Petits pets d'effort : le poids se voit ET s'entend
            pushFartTimer -= dt;
            if (pushFartTimer <= 0f)
            {
                pushFartTimer = 0.55f + (float)rng.NextDouble() * 0.55f;
                GameSounds.PushFart?.Play(0.55f,
                    (float)(rng.NextDouble() * 0.3 - 0.05), 0f);
                Vector2 butt = Position + new Vector2(frameWidth * Scale * 0.5f,
                    frameHeight * Scale * 0.72f);
                for (int i = 0; i < 3; i++)
                    ActiveClouds.Add(new StinkyCloud(cloudTexture,
                        butt - dir * (8 + i * 6),
                        -dir * (36 + i * 16) + new Vector2(
                            (float)(rng.NextDouble() - 0.5) * 26, -14f),
                        0.5f, 0, false, 0.20f, 0.75f) { Style = CloudStyle.PetTrail });
            }
            // Frottement au sol, seulement si l'objet bouge vraiment
            if (moving)
            {
                pushScrapeTimer -= dt;
                if (pushScrapeTimer <= 0f)
                {
                    pushScrapeTimer = 0.30f;
                    var scrape = heavy ? GameSounds.PushScrapeMetal
                                       : GameSounds.PushScrapeWood;
                    scrape?.Play(heavy ? 0.62f : 0.55f,
                        (float)(rng.NextDouble() * 0.16 - 0.08), 0f);
                }
            }
        }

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

        private Vector2 BodyCenter => Position +
            new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.55f);
        private Vector2 MouthPos => Position +
            new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.36f);
        private Vector2 FeetPos => Position +
            new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.88f);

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

        /// <summary>Resynchronise souris/clavier (retour de pause) :
        /// un clic droit ou un coup de molette fait dans le menu ne
        /// doit pas partir tout seul à la reprise.</summary>
        public void SyncInputState()
        {
            prevMouse = Mouse.GetState();
            prevKeys = Keyboard.GetState();
            mouseInit = true;
        }

        /// <summary>Se tourne vers un point (cinématique d'histoire :
        /// regarder CleanMan/PNJ qui parle). Direction dominante,
        /// frame idle, aucun déplacement.</summary>
        public void FaceTowardsPoint(Vector2 point)
        {
            Vector2 d = point - (Position + new Vector2(30, 36));
            if (d.LengthSquared() < 1f) return;
            currentDirection = Math.Abs(d.X) > Math.Abs(d.Y)
                ? (d.X < 0 ? 2 : 3)
                : (d.Y < 0 ? 1 : 0);
            currentFrame = 0;
            SourceRectangle = new Rectangle(
                currentFrame * frameWidth,
                currentDirection * frameHeight, frameWidth, frameHeight);
        }

        // ================= Outil actif : sélection =================

        /// <summary>Outils possédés, dans l'ordre du cycle molette/Tab.
        /// La canette n'apparaît que s'il en reste et que le rot est
        /// débloqué (sans rot, le boost ne sert à rien).</summary>
        public List<ActiveTool> OwnedTools()
        {
            var owned = new List<ActiveTool>();
            if (HasDash) owned.Add(ActiveTool.Pet);
            if (HasGrapple) owned.Add(ActiveTool.Grappin);
            if (HasCharge) owned.Add(ActiveTool.Charge);
            if (HasBombes) owned.Add(ActiveTool.Bombes);
            if (HasAura) owned.Add(ActiveTool.Aura);
            if (HasBadBreath && Sodas > 0) owned.Add(ActiveTool.Coca);
            return owned;
        }

        private static int ToolBit(ActiveTool tool) => 1 << (int)tool;

        /// <summary>Garde l'outil équipé valide : nouvel outil débloqué
        /// = équipé automatiquement (sauf la canette, loot fréquent) ;
        /// outil devenu indisponible (dernière canette bue) = repli sur
        /// le premier possédé. Au chargement, ActiveTool vaut None et
        /// le premier outil possédé s'équipe tout seul.</summary>
        private void EnsureActiveTool()
        {
            var owned = OwnedTools();
            int mask = 0;
            foreach (var tool in owned) mask |= ToolBit(tool);

            if (!ownedMaskInit)
            {
                prevOwnedMask = mask;
                ownedMaskInit = true;
            }
            else
            {
                int newBits = mask & ~prevOwnedMask & ~ToolBit(ActiveTool.Coca);
                if (newBits != 0)
                {
                    // Le plus récent dans l'ordre du cycle gagne
                    foreach (var tool in owned)
                        if ((newBits & ToolBit(tool)) != 0)
                            Equipment.ActiveTool = tool;
                    ToolSwitchPulse = 1f;
                    GameSounds.EquipClick?.Play(0.9f, 0.15f, 0f);
                }
                prevOwnedMask = mask;
            }

            if (!owned.Contains(Equipment.ActiveTool))
            {
                Equipment.ActiveTool = owned.Count > 0 ? owned[0] : ActiveTool.None;
                if (Equipment.ActiveTool != ActiveTool.None) ToolSwitchPulse = 1f;
            }
        }

        /// <summary>Cycle l'outil actif (molette, Tab, clic molette).</summary>
        public void CycleActiveTool(int direction)
        {
            var owned = OwnedTools();
            if (owned.Count < 2) return;
            int index = owned.IndexOf(Equipment.ActiveTool);
            if (index < 0) index = 0;
            index = (index + direction % owned.Count + owned.Count) % owned.Count;
            Equipment.ActiveTool = owned[index];
            ToolSwitchPulse = 1f;
            GameSounds.EquipClick?.Play(0.8f, 0f, 0f);
        }

        /// <summary>Recharge de l'outil équipé, 0 → 1, pour la jauge HUD.</summary>
        public float ActiveToolCooldownRatio => Equipment.ActiveTool switch
        {
            ActiveTool.Pet => DashCooldownRatio,
            ActiveTool.Charge => chargeTimer > 0f
                ? MathHelper.Clamp(chargeTimer / ChargeDuration, 0f, 1f)
                : ChargeCooldown > 0f
                ? MathHelper.Clamp(1f - ChargeCooldown / ChargeCooldownMax, 0f, 1f) : 1f,
            ActiveTool.Aura => AuraCooldownRatio,
            _ => 1f,
        };

        /// <summary>L'outil équipé peut-il partir maintenant ? (HUD :
        /// icône pleine ou grisée.)</summary>
        public bool ActiveToolReady => Equipment.ActiveTool switch
        {
            ActiveTool.Pet => DashCooldown <= 0f && dashTimer <= 0f,
            ActiveTool.Charge => ChargeCooldown <= 0f && chargeTimer <= 0f,
            ActiveTool.Aura => AuraCooldown <= 0f && AuraTimer <= 0f,
            ActiveTool.Bombes => BombCount > 0,
            ActiveTool.Coca => Sodas > 0 && !SodaBoosted,
            ActiveTool.Grappin => !IsGrappling,
            _ => false,
        };

        // ================= Outil actif : utilisation =================

        private void StartUseAnim(ActiveTool tool, float duration)
        {
            useAnimTool = tool;
            useAnimDuration = duration;
            useAnimTimer = duration;
        }

        /// <summary>Refus clair : secousse de tête, clic sourd, flash
        /// rouge sur la case HUD. Jamais un clic droit « dans le vide »
        /// sans explication visuelle.</summary>
        private void RefuseUse()
        {
            ToolRefusePulse = 1f;
            GameSounds.MenuClick?.Play(0.55f, -0.6f, 0f);
        }

        /// <summary>CLIC DROIT (ou X) : utilise l'outil équipé, quel
        /// qu'il soit. C'est le seul point d'entrée des compétences.</summary>
        private void UseActiveTool(Vector2 movement, Vector2 aimDir, bool mouseAim)
        {
            if (IsGrappling) { RefuseUse(); return; }
            // Clic droit : direction de la souris. X (secours clavier) :
            // déplacement en cours, sinon direction du personnage.
            Vector2 dir = mouseAim ? aimDir
                : movement != Vector2.Zero ? movement : facing;
            // Pet et Charge : JAMAIS la souris, toujours la direction
            // de déplacement (dernière si immobile).
            Vector2 moveDir = movement != Vector2.Zero ? movement : lastMoveDir;
            switch (Equipment.ActiveTool)
            {
                case ActiveTool.Pet: TryDash(moveDir); break;
                case ActiveTool.Grappin: TryGrapple(dir); break;
                case ActiveTool.Charge: TryCharge(moveDir); break;
                // Pas de direction propre, mais il se tourne vers la souris
                case ActiveTool.Bombes: if (mouseAim) FaceTowards(dir); TryBomb(); break;
                case ActiveTool.Aura: if (mouseAim) FaceTowards(dir); TryAura(); break;
                case ActiveTool.Coca: if (mouseAim) FaceTowards(dir); TrySoda(); break;
            }
        }

        /// <summary>Direction vers la souris en coordonnées virtuelles
        /// 780x480 : position écran divisée par l'échelle d'affichage
        /// (Game1.ScaleMatrix, la même que le rendu). Faux si la souris
        /// est sur StinkyMan (zone morte 28 px) : on garde alors la
        /// direction du personnage.</summary>
        private bool TryAimDirection(MouseState mstate, out Vector2 aimDir)
        {
            aimDir = facing;
            float scaleX = Game1.ScaleMatrix.M11;
            float scaleY = Game1.ScaleMatrix.M22;
            if (scaleX <= 0f || scaleY <= 0f) return false;
            var mouseVirtual = new Vector2(mstate.X / scaleX, mstate.Y / scaleY);
            Vector2 toMouse = mouseVirtual - BodyCenter;
            if (toMouse.LengthSquared() < 28f * 28f) return false;
            aimDir = Vector2.Normalize(toMouse);
            return true;
        }

        /// <summary>Tourne StinkyMan vers une direction continue :
        /// facing exact (lu par Room pour cibler le grappin), sprite
        /// sur l'axe dominant.</summary>
        private void FaceTowards(Vector2 dir)
        {
            facing = dir;
            currentDirection = Math.Abs(dir.X) > Math.Abs(dir.Y)
                ? (dir.X < 0 ? 2 : 3) : (dir.Y < 0 ? 1 : 0);
        }

        private void TryDash(Vector2 dir)
        {
            if (!HasDash || DashCooldown > 0f || dashTimer > 0f) { RefuseUse(); return; }
            dashDir = dir;
            facing = dir;
            dashTimer = DashDuration;
            DashCooldown = Equipment.BootsActive ? 0.55f : DashCooldownMax;
            invincibilityTimer = Math.Max(invincibilityTimer, DashDuration + 0.05f);
            StartUseAnim(ActiveTool.Pet, DashDuration);
            GameSounds.DashFart?.Play(0.95f, (float)(rng.NextDouble() * 0.24 - 0.12), 0f);
            // Explosion de pet au départ : gros anneau derrière lui,
            // puis la traînée d'anneaux pendant le dash (Update).
            Vector2 butt = Position + new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.72f);
            for (int i = 0; i < 7; i++)
                ActiveClouds.Add(new StinkyCloud(cloudTexture, butt - dashDir * (10 + i * 7),
                    -dashDir * (90 + i * 26) + new Vector2((float)(rng.NextDouble() - 0.5) * 60,
                    (float)(rng.NextDouble() - 0.5) * 60), 0.55f, 0, false, 0.30f, 1.15f) { Style = CloudStyle.PetTrail });
        }

        private void TryCharge(Vector2 dir)
        {
            // Bottes Roquefort : activation 10 s, AUCUNE propulsion.
            // On se déplace librement, plus vite, et le contact casse
            // les murs fissurés / pousse les blocs lourds (Room).
            if (!HasCharge || ChargeCooldown > 0f || chargeTimer > 0f) { RefuseUse(); return; }
            chargeDir = dir;
            chargeTimer = ChargeDuration;
            bootsStepTimer = 0f;
            StartUseAnim(ActiveTool.Charge, 0.45f);
            GameSounds.ChargeRoar?.Play();
            // Poussière de départ aux pieds : il gratte le sol avant de foncer
            for (int i = 0; i < 6; i++)
                ActiveClouds.Add(new StinkyCloud(cloudTexture,
                    FeetPos - chargeDir * 10f + new Vector2((float)(rng.NextDouble() - 0.5) * 26,
                        (float)(rng.NextDouble() - 0.5) * 8),
                    -chargeDir * (50 + i * 18) + new Vector2(0, -30f),
                    0.45f, 0, false, 0.16f, 0.7f) { Style = CloudStyle.ChargeChunks });
        }

        private void TryAura()
        {
            if (!HasAura || AuraCooldown > 0f || AuraTimer > 0f) { RefuseUse(); return; }
            AuraTimer = AuraDuration;
            AuraCooldown = AuraCooldownMax;
            StartUseAnim(ActiveTool.Aura, 0.45f);
            burpSound?.Play(0.8f, -0.5f, 0f);
            // Onde de spores qui s'étend + nuage d'odeur de benne
            ActiveClouds.Add(new StinkyCloud(cloudTexture, BodyCenter,
                Vector2.Zero, 0.7f, 0, false, 0.35f, 2.4f) { Style = CloudStyle.AuraRing });
            ActiveClouds.Add(new StinkyCloud(cloudTexture, BodyCenter,
                Vector2.Zero, 0.95f, 0, false, 0.15f, 2.0f) { Style = CloudStyle.AuraRing });
            for (int i = 0; i < 10; i++)
                ActiveClouds.Add(new StinkyCloud(cloudTexture,
                    BodyCenter + new Vector2((float)(rng.NextDouble() - 0.5) * 70,
                                       (float)(rng.NextDouble() - 0.5) * 50),
                    new Vector2(0, -18f), 1.1f, 0, false, 0.4f, 0.7f));
        }

        private void TrySoda()
        {
            // Déjà boosté : on ne gaspille pas une canette pour rien
            if (!HasBadBreath || Sodas <= 0 || SodaBoosted) { RefuseUse(); return; }
            Sodas--;
            SodaBoostTimer = 20f;
            StartUseAnim(ActiveTool.Coca, 0.55f);
            GameSounds.SodaFizz?.Play();
            // Il boit : gerbe de bulles qui montent de la bouche
            for (int i = 0; i < 14; i++)
                ActiveClouds.Add(new StinkyCloud(cloudTexture,
                    MouthPos + new Vector2((float)(rng.NextDouble() - 0.5) * 22,
                        (float)(rng.NextDouble() - 0.5) * 10),
                    new Vector2((float)(rng.NextDouble() - 0.5) * 40,
                        -40f - (float)rng.NextDouble() * 70f),
                    0.8f, 0, false, 0.10f + (float)rng.NextDouble() * 0.08f, 0.25f)
                    { Style = CloudStyle.SodaFizz });
        }

        private void TryGrapple(Vector2 dir)
        {
            if (!HasGrapple) { RefuseUse(); return; }
            // Room cible poteau/ennemi via player.Facing : le mettre
            // sur la visée AVANT la requête, le grappin part vers la souris.
            FaceTowards(dir);
            // L'effet (poteau/ennemi) est exécuté par Room ce frame-ci ;
            // ici le geste : il lance la liane dans la direction visée.
            Equipment.RequestGrapple();
            StartUseAnim(ActiveTool.Grappin, 0.30f);
            GameSounds.ParfumSpray?.Play(0.5f, 0.45f, 0f);
            Vector2 hand = BodyCenter + facing * 16f;
            for (int i = 0; i < 7; i++)
                ActiveClouds.Add(new StinkyCloud(cloudTexture,
                    hand + facing * (i * 14f),
                    facing * (420f + i * 55f),
                    0.32f, 0, false, 0.30f, -0.25f) { Style = CloudStyle.GrappleVine });
        }

        private void TryBomb()
        {
            if (!HasBombes || BombCount <= 0) { RefuseUse(); return; }
            // La pose (stock, mèche, explosion) est exécutée par Room ce
            // frame-ci ; ici le geste : il s'accroupit et dépose la bombe.
            Equipment.RequestBomb();
            StartUseAnim(ActiveTool.Bombes, 0.35f);
            GameSounds.KeyPickup?.Play(0.6f, -0.45f, 0f);
            for (int i = 0; i < 8; i++)
                ActiveClouds.Add(new StinkyCloud(cloudTexture,
                    FeetPos + new Vector2((float)(rng.NextDouble() - 0.5) * 34,
                        (float)(rng.NextDouble() - 0.5) * 10),
                    new Vector2((float)(rng.NextDouble() - 0.5) * 50, -22f),
                    0.6f, 0, false, 0.20f, 0.85f) { Style = CloudStyle.BombPuff });
        }

        // ================= Update =================

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (invincibilityTimer > 0f) invincibilityTimer -= dt;
            if (DashCooldown > 0f) DashCooldown -= dt;
            if (ChargeCooldown > 0f) ChargeCooldown -= dt;
            if (AuraTimer > 0f) AuraTimer -= dt;
            if (AuraCooldown > 0f) AuraCooldown -= dt;
            if (SodaBoostTimer > 0f) SodaBoostTimer -= dt;
            if (pushEffortTimer > 0f) pushEffortTimer -= dt;
            if (ToolSwitchPulse > 0f) ToolSwitchPulse = Math.Max(0f, ToolSwitchPulse - dt * 2.6f);
            if (ToolRefusePulse > 0f) ToolRefusePulse = Math.Max(0f, ToolRefusePulse - dt * 3.2f);
            if (useAnimTimer > 0f) useAnimTimer -= dt;
            Equipment.TickRequests(dt);
            for (int i = ghosts.Count - 1; i >= 0; i--)
            {
                var g = ghosts[i];
                g.life -= dt;
                if (g.life <= 0f) ghosts.RemoveAt(i); else ghosts[i] = g;
            }

            if (knockbackVelocity != Vector2.Zero)
            {
                Position += knockbackVelocity * dt;
                knockbackVelocity *= 0.85f;
                if (knockbackVelocity.Length() < 10f) knockbackVelocity = Vector2.Zero;
            }

            KeyboardState kstate = Keyboard.GetState();
            MouseState mstate = Mouse.GetState();
            if (!mouseInit) { prevMouse = mstate; mouseInit = true; }

            EnsureActiveTool();

            // Changer d'outil actif : molette (deux sens), Tab, clic molette
            int wheelDelta = mstate.ScrollWheelValue - prevMouse.ScrollWheelValue;
            if (wheelDelta != 0) CycleActiveTool(wheelDelta > 0 ? -1 : 1);
            else if ((kstate.IsKeyDown(Keys.Tab) && prevKeys.IsKeyUp(Keys.Tab)) ||
                     (mstate.MiddleButton == ButtonState.Pressed &&
                      prevMouse.MiddleButton == ButtonState.Released))
                CycleActiveTool(1);

            Vector2 movement = Vector2.Zero;

            // ZQSD (AZERTY) et WASD (QWERTY) : les deux haut/gauche
            if (kstate.IsKeyDown(Keys.Up) || kstate.IsKeyDown(Keys.W) || kstate.IsKeyDown(Keys.Z)) { movement.Y -= 1; currentDirection = 1; }
            if (kstate.IsKeyDown(Keys.Down) || kstate.IsKeyDown(Keys.S)) { movement.Y += 1; currentDirection = 0; }
            if (kstate.IsKeyDown(Keys.Left) || kstate.IsKeyDown(Keys.A) || kstate.IsKeyDown(Keys.Q)) { movement.X -= 1; currentDirection = 2; }
            if (kstate.IsKeyDown(Keys.Right) || kstate.IsKeyDown(Keys.D)) { movement.X += 1; currentDirection = 3; }

            if (movement != Vector2.Zero)
            {
                movement.Normalize();
                facing = movement;
                lastMoveDir = movement;
            }

            // Visée souris (coordonnées virtuelles), calculée une fois
            // pour l'outil actif et le rot.
            bool aimValid = TryAimDirection(mstate, out Vector2 aimDir);

            // CLIC DROIT : utilise l'outil équipé, vers la souris.
            // X = secours clavier unique, direction du personnage.
            bool rightClickPressed = mstate.RightButton == ButtonState.Pressed &&
                prevMouse.RightButton == ButtonState.Released;
            bool useKeyPressed = kstate.IsKeyDown(Keys.X) && prevKeys.IsKeyUp(Keys.X);
            if (rightClickPressed || useKeyPressed)
                UseActiveTool(movement, aimDir, rightClickPressed && aimValid);

            // Aura active : anneaux de spores réguliers autour du corps
            if (IsAuraActive)
            {
                auraRingTimer -= dt;
                if (auraRingTimer <= 0f)
                {
                    auraRingTimer = 0.45f;
                    ActiveClouds.Add(new StinkyCloud(cloudTexture, BodyCenter,
                        Vector2.Zero, 0.75f, 0, false, 0.30f, 2.1f) { Style = CloudStyle.AuraRing });
                }
            }
            // Boost coca actif : petites bulles qui s'échappent de la bouche
            if (SodaBoosted)
            {
                sodaBubbleTimer -= dt;
                if (sodaBubbleTimer <= 0f)
                {
                    sodaBubbleTimer = 0.30f;
                    ActiveClouds.Add(new StinkyCloud(cloudTexture,
                        MouthPos + new Vector2((float)(rng.NextDouble() - 0.5) * 14, 0),
                        new Vector2(0, -46f), 0.7f, 0, false, 0.09f, 0.22f)
                        { Style = CloudStyle.SodaFizz });
                }
            }
            // Vol au grappin : traînée de liane derrière lui
            if (IsGrappling)
            {
                grappleTrailTimer -= dt;
                if (grappleTrailTimer <= 0f)
                {
                    grappleTrailTimer = 0.035f;
                    ActiveClouds.Add(new StinkyCloud(cloudTexture, BodyCenter,
                        -facing * 60f, 0.35f, 0, false, 0.26f, -0.2f)
                        { Style = CloudStyle.GrappleVine });
                }
            }

            if (chargeTimer > 0f)
            {
                // Bottes actives : compte à rebours, direction = déplacement
                // en cours (dernière si immobile), miettes aux pieds et pas
                // lourds seulement quand il marche. Aucun mouvement forcé.
                chargeTimer -= dt;
                if (movement != Vector2.Zero) chargeDir = movement;
                if (chargeTimer <= 0f) ChargeCooldown = ChargeCooldownMax;
                if (movement != Vector2.Zero)
                {
                    bootsStepTimer -= dt;
                    if (bootsStepTimer <= 0f)
                    {
                        bootsStepTimer = 0.22f;
                        GameSounds.Footstep?.Play(0.9f, -0.55f, 0f);
                        for (int i = 0; i < 3; i++)
                            ActiveClouds.Add(new StinkyCloud(cloudTexture, FeetPos - movement * 10f,
                                -movement * 45f + new Vector2((float)(rng.NextDouble() - 0.5) * 70, -35f),
                                0.45f, 0, false, 0.18f, 0.7f) { Style = CloudStyle.ChargeChunks });
                    }
                }
            }
            if (dashTimer > 0f)
            {
                dashTimer -= dt;
                Position += dashDir * DashSpeed * dt;
                currentDirection = Math.Abs(dashDir.X) > Math.Abs(dashDir.Y)
                    ? (dashDir.X < 0 ? 2 : 3) : (dashDir.Y < 0 ? 1 : 0);
                // Traînée d'anneaux de pet pendant tout le dash
                Vector2 butt = Position + new Vector2(frameWidth * Scale * 0.5f, frameHeight * Scale * 0.72f);
                ActiveClouds.Add(new StinkyCloud(cloudTexture, butt - dashDir * 12f,
                    -dashDir * 70f, 0.5f, 0, false, 0.26f, 1.0f) { Style = CloudStyle.PetTrail });
                SpawnGhost(new Color(215, 240, 140), dt);
            }
            else if (movement != Vector2.Zero)
            {
                Position += movement * MoveSpeed * dt;

                animationTimer += gameTime.ElapsedGameTime.TotalMilliseconds;
                if (animationTimer >= 150)
                {
                    currentFrame = (currentFrame + 1) % 4;
                    animationTimer = 0;

                    if ((currentFrame == 1 || currentFrame == 3) && !IsPushing)
                        GameSounds.Footstep?.Play(0.45f, 0f, 0f);
                }

                // Aura de puanteur douce autour du corps quand il marche
                passiveTrailTimer += dt;
                if (passiveTrailTimer >= 0.28f)
                {
                    ActiveClouds.Add(new StinkyCloud(cloudTexture, BodyCenter, new Vector2(0, -12f), 0.9f, 0, false, 0.35f, 0.45f));
                    passiveTrailTimer = 0f;
                }
            }
            else
            {
                currentFrame = 0;
            }

            // Poses d'utilisation : bras levé (grappin), accroupi (bombe),
            // tête en arrière (coca) — frame de pas figée le temps du geste
            if (useAnimTimer > 0f &&
                (useAnimTool == ActiveTool.Grappin ||
                 useAnimTool == ActiveTool.Bombes ||
                 useAnimTool == ActiveTool.Coca))
                currentFrame = 1;

            SourceRectangle = new Rectangle(currentFrame * frameWidth, currentDirection * frameHeight, frameWidth, frameHeight);

            // Rot (attaque de base) : CLIC GAUCHE maintenu, Espace/J en
            // secours. Progressive tant qu'on maintient, 2 s max.
            bool mouseAttack = mstate.LeftButton == ButtonState.Pressed;
            bool attackPressed = mouseAttack || kstate.IsKeyDown(Keys.Space) || kstate.IsKeyDown(Keys.J);
            // Clic gauche : jet vers la souris, sprite tourné vers elle
            // (même en reculant au clavier). Espace/J : direction perso.
            bool burpMouseAim = mouseAttack && aimValid;
            if (isBurping && burpMouseAim) FaceTowards(aimDir);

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
                if (burpMouseAim) FaceTowards(aimDir);
                burpDir = burpMouseAim ? aimDir : FacingVector();
                // Bouffée de départ à la bouche : le rot « part » visiblement
                Vector2 dir = burpDir;
                for (int i = 0; i < 4; i++)
                    ActiveClouds.Add(new StinkyCloud(cloudTexture,
                        MouthPos + dir * (12 + i * 8),
                        dir * (120 + i * 45), 0.5f, 0, false, 0.18f, 1.2f)
                        { Style = SodaBoosted ? CloudStyle.SodaBubbles : CloudStyle.Rot });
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
                    burpDir = burpMouseAim ? aimDir : FacingVector();
                    Vector2 dir = burpDir;

                    // Légère dispersion latérale qui s'élargit progressivement avec la durée
                    Vector2 perp = new Vector2(-dir.Y, dir.X);
                    float spread = ((float)rng.NextDouble() * 2f - 1f) * (25f + progress * 65f);
                    float rangeMul = (SodaBoosted ? 1.65f : 1f) * (Equipment.AmuletActive ? 1.28f : 1f);
                    Vector2 velocity = dir * (170f + progress * 90f) * rangeMul + perp * spread;

                    Vector2 mouthPos = MouthPos + dir * 12f;
                    float boost = SodaBoosted ? 1.7f : 1f;
                    float startScale = (0.16f + progress * 0.18f) * boost;
                    float growth = (1.1f + progress * 0.9f) * boost;
                    int damage = (int)((8 + progress * 10) * (SodaBoosted ? 2f : 1f) * PelleDamageMultiplier);

                    ActiveClouds.Add(new StinkyCloud(cloudTexture, mouthPos, velocity,
                        SodaBoosted ? 1.05f : Equipment.AmuletActive ? 0.82f : 0.65f,
                        damage, true, startScale, growth)
                        { Style = SodaBoosted ? CloudStyle.SodaBubbles : CloudStyle.Rot });
                    burpSpawnTimer = 0f;
                }

                // Coupe le jet une fois les 2 secondes écoulées (il faut relâcher pour roter à nouveau)
                if (burpHoldTime >= (SodaBoosted ? MaxBurpDuration * 1.8f : MaxBurpDuration))
                {
                    isBurping = false;
                }
            }

            SourceRectangle = new Rectangle(currentFrame * frameWidth, currentDirection * frameHeight, frameWidth, frameHeight);

            for (int i = ActiveClouds.Count - 1; i >= 0; i--)
            {
                ActiveClouds[i].Update(gameTime);
                if (!ActiveClouds[i].IsActive) ActiveClouds.RemoveAt(i);
            }

            prevKeys = kstate;
            prevMouse = mstate;
        }

        private Vector2 FacingVector() => currentDirection switch
        {
            0 => new Vector2(0, 1),
            1 => new Vector2(0, -1),
            2 => new Vector2(-1, 0),
            _ => new Vector2(1, 0)
        };

        private void SpawnGhost(Color tint, float dt)
        {
            ghostTimer -= dt;
            if (ghostTimer > 0f) return;
            ghostTimer = 0.03f;
            ghosts.Add((Position,
                new Rectangle(currentFrame * frameWidth, currentDirection * frameHeight, frameWidth, frameHeight),
                tint, 0.25f));
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
            {
                // Images rémanentes sous le joueur (pet = jaune-vert,
                // charge = orange) : la vitesse se voit.
                foreach (var g in ghosts)
                    spriteBatch.Draw(Texture, g.pos, g.src,
                        g.tint * (g.life / 0.25f * 0.45f), 0f, Vector2.Zero,
                        Scale, SpriteEffects.None, 0f);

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
                    if (SodaBoosted && !isBurping)
                        tint = Color.Lerp(tint, new Color(255, 205, 190), 0.30f);
                    if (ToolRefusePulse > 0f)
                        tint = Color.Lerp(tint, new Color(255, 120, 110), ToolRefusePulse * 0.55f);

                    // --- Animation d'utilisation : squash & stretch ancré
                    // aux pieds, chaque outil a sa déformation propre. ---
                    float sx = 1f, sy = 1f;
                    Vector2 offset = Vector2.Zero;
                    float env = useAnimTimer > 0f
                        ? (float)Math.Sin((1f - useAnimTimer / useAnimDuration) * Math.PI)
                        : 0f;
                    switch (useAnimTimer > 0f ? useAnimTool : ActiveTool.None)
                    {
                        case ActiveTool.Grappin: // il se penche et lance la liane
                            offset += facing * 7f * env;
                            sy = 1f - 0.07f * env; sx = 1f + 0.05f * env;
                            break;
                        case ActiveTool.Bombes: // accroupi, il dépose la bombe
                            sy = 1f - 0.24f * env; sx = 1f + 0.20f * env;
                            break;
                        case ActiveTool.Coca: // tête en arrière, il boit
                            offset += -facing * 4f * env + new Vector2(0, -3f * env);
                            sy = 1f + 0.10f * env; sx = 1f - 0.06f * env;
                            tint = Color.Lerp(tint, new Color(255, 170, 150), 0.45f * env);
                            break;
                        case ActiveTool.Aura: // il gonfle, les spores partent
                            float pulse = 1f + 0.07f * env *
                                (float)Math.Sin(useAnimTimer * 40f);
                            sx = pulse; sy = 2f - pulse;
                            break;
                    }
                    // Pet : étiré dans le sens du dash. Charge : étiré +
                    // tremblement sismique. Grappin en vol : penché en avant.
                    if (dashTimer > 0f)
                    {
                        if (Math.Abs(dashDir.X) > Math.Abs(dashDir.Y)) { sx = 1.20f; sy = 0.86f; }
                        else { sx = 0.86f; sy = 1.20f; }
                    }
                    else if (chargeTimer > 0f)
                    {
                        // Bottes : léger rebond lourd, teinte roquefort aux pieds
                        sy = 1f - 0.04f * (float)Math.Abs(Math.Sin(chargeTimer * 9f));
                        sx = 2f - sy;
                        tint = Color.Lerp(tint, new Color(255, 205, 140), 0.25f);
                    }
                    else if (IsGrappling)
                    {
                        offset += facing * 5f;
                        if (Math.Abs(facing.X) > Math.Abs(facing.Y)) { sx = 1.12f; sy = 0.92f; }
                        else { sx = 0.92f; sy = 1.12f; }
                    }
                    // Rot : recul du corps + joues qui gonflent en pulsant
                    if (isBurping)
                    {
                        offset += -burpDir * 3f;
                        float cheek = (float)Math.Sin(burpHoldTime * 26f) * 0.045f;
                        sx *= 1f + cheek; sy *= 1f - cheek;
                    }
                    // Poussée lourde : arc-bouté contre l'objet, penché
                    // dans le sens de la poussée, tremblement d'effort,
                    // écrasé par le poids (ancré aux pieds, pas de flottement).
                    if (IsPushing)
                    {
                        float strain = pushEffortHeavy ? 1.25f : 1f;
                        offset += pushEffortDir * 6f * strain;
                        Vector2 perp = new Vector2(-pushEffortDir.Y, pushEffortDir.X);
                        offset += perp * (float)Math.Sin(pushEffortTime * 52f) * 1.3f * strain;
                        offset.Y += (float)Math.Abs(Math.Sin(pushEffortTime * 6.4f)) * -1.6f;
                        if (Math.Abs(pushEffortDir.X) > Math.Abs(pushEffortDir.Y))
                        { sx *= 1.10f; sy *= 0.93f; }
                        else { sx *= 1.06f; sy *= 0.90f; }
                        tint = Color.Lerp(tint, new Color(255, 190, 160), 0.28f);
                    }
                    // Refus : secousse « non » de la tête
                    if (ToolRefusePulse > 0f)
                        offset.X += (float)Math.Sin(ToolRefusePulse * 22f) * 3.5f * ToolRefusePulse;

                    // Ancrage aux pieds : le squash écrase vers le sol,
                    // jamais de flottement (règle Michael).
                    var feet = new Vector2(
                        Position.X + frameWidth * Scale * 0.5f,
                        Position.Y + frameHeight * Scale) + offset;
                    spriteBatch.Draw(Texture, feet, SourceRectangle, tint, 0f,
                        new Vector2(frameWidth * 0.5f, frameHeight),
                        new Vector2(Scale * sx, Scale * sy),
                        SpriteEffects.None, 0f);
                }
            }
            foreach (var cloud in ActiveClouds) cloud.Draw(spriteBatch);
        }

    }
}
