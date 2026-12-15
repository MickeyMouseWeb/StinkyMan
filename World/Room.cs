using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.UI;

namespace StinkyMan.World
{
    /// <summary>
    /// Une pièce du jeu : fond pré-rendu (sol continu, murs avec coins),
    /// props en sprites triés par profondeur, collisions rectangles
    /// alignées sur les murs et la base des objets. Aucune grille.
    /// </summary>
    public class Room
    {
        public string Id { get; }
        public List<Prop> Props { get; } = new List<Prop>();
        public List<WorldItem> Items { get; } = new List<WorldItem>();
        public List<Enemy> Enemies { get; } = new List<Enemy>();
        public List<Npc> Npcs => Villagers.InRoom(Id);
        public List<Obstacle> Obstacles { get; } = new List<Obstacle>();
        /// <summary>Miettes de fromage au sol : la piste à suivre.</summary>
        public List<Vector2> Crumbs { get; } = new List<Vector2>();
        private readonly DialogueBox npcDialogue = new DialogueBox();
        private readonly ShopScreen shop = new ShopScreen();
        private Npc talkingTo = null;
        private KeyboardState prevKeys;
        public List<Exit> Exits { get; } = new List<Exit>();
        public HashSet<char> Openings { get; } = new HashSet<char>();
        public bool DoorNorth { get; set; } = false;
        public bool DoorSouth { get; set; } = false;

        public string NextRoomToLoad { get; private set; }
        private float exitGrace = 0.6f; // anti-boucle après transition
        public Vector2 NextPlayerSpawn { get; private set; }

        // Cadre de murs (coords virtuelles, voir les fonds pré-rendus)
        public const int NorthWallBottom = 66;
        public const int SideWallWidth = 33;
        public const int SouthWallTop = 447;
        private const int GapTop = 190, GapBottom = 340;      // ouvertures E/O
        private const int GapLeft = 330, GapRight = 450;      // ouvertures N/S
        private const int DoorLeft = 372, DoorRight = 468;    // porte

        private AmbushCutscene cutscene = new AmbushCutscene();
        private bool cutsceneChecked = false;
        private IntroCutscene intro = new IntroCutscene();
        private bool introChecked = false;

        // Voyage rapide (jalon 5) : menu de plaques, jeu figé comme la boutique
        private bool travelMenuOpen = false;
        private int travelSelected = 0;
        private readonly List<string> travelOptions = new List<string>();
        // Fossés du donjon 2 : franchis au dash seulement
        private Vector2 lastSafePos;
        private bool lastSafeInit = false;
        private float hazardAnim = 0f;
        // Jalon 6 : grappin, bombes, blocs (reset anti-soft-lock), charge
        private Vector2 grappleFrom, grappleTo;
        private float grappleTimer = 0f, grappleDuration = 0.3f;
        private readonly List<(Vector2 pos, float fuse)> bombs =
            new List<(Vector2, float)>();
        private readonly Dictionary<Prop, Vector2> pushableSpawns =
            new Dictionary<Prop, Vector2>();
        private readonly HashSet<Enemy> chargeHit = new HashSet<Enemy>();
        private readonly HashSet<Prop> chargePushed = new HashSet<Prop>();
        // Jalon 7 : caméras d'odeur (angle, alerte, brouillage), fin du jeu
        private float cameraTime = 0f;
        private float alarmCooldown = 0f;
        private readonly Dictionary<string, (float angle, float alert, float disabled)> cameras =
            new Dictionary<string, (float, float, float)>();
        private bool endingOpen = false;
        private float endingTimer = 0f;

        public string ObjectiveToShow { get; private set; }
        /// <summary>Jalon 8 : fanfare d'obtention d'item majeur (pose
        /// héroïque, jeu figé par Game1, autosave). Null = rien.</summary>
        public string FanfareTitle { get; private set; }
        public Texture2D FanfareTexture { get; private set; }
        public void ClearFanfare() { FanfareTitle = null; FanfareTexture = null; }
        private void SetFanfare(string title, Texture2D texture)
        { FanfareTitle = title; FanfareTexture = texture; }
        private float objectiveCooldown = 0f;
        private static readonly List<Exit> NoExits = new List<Exit>();
        private readonly List<Rectangle> colliderCache = new List<Rectangle>();
        public void ClearObjective() => ObjectiveToShow = null;

        public Room(string id)
        {
            Id = id;
            Rooms.Build(this);
            ZoneLoader.TryLoad(this); // JSON externe prioritaire sur Rooms.cs
            // Plaques de voyage rapide et escalier de la fosse : posés en code
            // après le JSON (un retrieve F2 ne peut pas les effacer)
            if (Id == "ruelle_0_0")
                Props.Add(new Prop("plaque-voyage", 348, 356, 84)
                    { Solid = false, Kind = "plaque-voyage", WorldId = "plaque:ruelle" });
            if (Id == "village_0_0")
                Props.Add(new Prop("plaque-voyage", 168, 330, 84)
                    { Solid = false, Kind = "plaque-voyage", WorldId = "plaque:village" });
            if (Id == "village_0_1" && Quests.MainStage >= 5)
                Props.Add(new Prop("echelle", 168, 196, 84)
                    { Solid = false, Kind = "ladder", WorldId = "egouts:echelle-fosse" });
            foreach (var prop in Props)
                if (prop.Pushable) pushableSpawns[prop] = prop.Position;
            // Les ennemis déjà vaincus ne reviennent pas, sauf les mouches
            // de la quête du marchand : elles réapparaissent tant que la
            // quête n'est pas terminée, sinon soft-lock si tuées avant.
            Enemies.RemoveAll(e => e.WorldId != null && WorldState.DefeatedEnemies.Contains(e.WorldId)
                && !(e is Mouche && Quests.MainStage < 5));
        }

        public void StopLoopingAudio()
        {
            foreach (var enemy in Enemies)
                if (enemy is VacuumBot vacuumBot) vacuumBot.StopMotor();
        }

        /// <summary>Tous les rectangles solides de la pièce, murs inclus.</summary>
        public List<Rectangle> Colliders()
        {
            var list = colliderCache;
            list.Clear();

            // Mur nord (avec ouverture et/ou porte)
            if (Openings.Contains('N'))
            {
                list.Add(new Rectangle(0, 0, GapLeft, NorthWallBottom));
                list.Add(new Rectangle(GapRight, 0, Game1.VirtualWidth - GapRight, NorthWallBottom));
            }
            else if (DoorNorth)
            {
                list.Add(new Rectangle(0, 0, DoorLeft, NorthWallBottom));
                list.Add(new Rectangle(DoorRight, 0, Game1.VirtualWidth - DoorRight, NorthWallBottom));
            }
            else list.Add(new Rectangle(0, 0, Game1.VirtualWidth, NorthWallBottom));

            // Mur sud
            if (Openings.Contains('S'))
            {
                list.Add(new Rectangle(0, SouthWallTop, GapLeft, Game1.VirtualHeight - SouthWallTop));
                list.Add(new Rectangle(GapRight, SouthWallTop, Game1.VirtualWidth - GapRight, Game1.VirtualHeight - SouthWallTop));
            }
            else if (DoorSouth)
            {
                list.Add(new Rectangle(0, SouthWallTop, DoorLeft, Game1.VirtualHeight - SouthWallTop));
                list.Add(new Rectangle(DoorRight, SouthWallTop, Game1.VirtualWidth - DoorRight, Game1.VirtualHeight - SouthWallTop));
            }
            else list.Add(new Rectangle(0, SouthWallTop, Game1.VirtualWidth, Game1.VirtualHeight - SouthWallTop));

            // Murs latéraux
            if (Openings.Contains('W'))
            {
                list.Add(new Rectangle(0, 0, SideWallWidth, GapTop));
                list.Add(new Rectangle(0, GapBottom, SideWallWidth, Game1.VirtualHeight - GapBottom));
            }
            else list.Add(new Rectangle(0, 0, SideWallWidth, Game1.VirtualHeight));

            if (Openings.Contains('E'))
            {
                list.Add(new Rectangle(Game1.VirtualWidth - SideWallWidth, 0, SideWallWidth, GapTop));
                list.Add(new Rectangle(Game1.VirtualWidth - SideWallWidth, GapBottom, SideWallWidth, Game1.VirtualHeight - GapBottom));
            }
            else list.Add(new Rectangle(Game1.VirtualWidth - SideWallWidth, 0, SideWallWidth, Game1.VirtualHeight));

            foreach (var prop in Props)
                if (prop.Solid) list.Add(prop.Collider);

            foreach (var obstacle in Obstacles)
                if (obstacle.Solid) list.Add(obstacle.Bounds);
            foreach (var npc in Npcs) list.Add(npc.Hitbox);

            return list;
        }

        public void Update(GameTime gameTime, Player player)
        {
            if (!introChecked)
            {
                intro.StartIfNeeded(this, player);
                introChecked = true;
            }

            if (intro.IsPlaying)
            {
                intro.Update(gameTime, player);
                if (intro.JustFinished)
                    ObjectiveToShow = GameText.ObjectiveFollowCrumbs;
                return;
            }

            // Vérifié chaque frame : l'animation part au retour dans le
            // hall après le fromage, jamais dans le labo.
            if (!cutscene.IsPlaying && !player.CheeseAmbushCleared)
                cutscene.StartIfNeeded(this, player);

            if (cutscene.IsPlaying)
            {
                cutscene.Update(gameTime, this, player);
                if (cutscene.FightJustStarted)
                    ObjectiveToShow = GameText.ObjectiveSurviveBots;
                if (cutscene.IsPlaying && Enemies.Count == 0)
                    return;
            }

            // Fin du jeu (jalon 7) : épilogue + crédits, puis retour libre
            if (endingOpen)
            {
                endingTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
                KeyboardState ek = Keyboard.GetState();
                if (endingTimer > 1f &&
                    ((ek.IsKeyDown(Keys.Enter) && prevKeys.IsKeyUp(Keys.Enter)) ||
                     (ek.IsKeyDown(Keys.E) && prevKeys.IsKeyUp(Keys.E))))
                {
                    endingOpen = false;
                    GameSounds.DoorOpen?.Play();
                    NextRoomToLoad = "ville_0_0";
                    NextPlayerSpawn = new Vector2(358, 300);
                }
                prevKeys = ek;
                return;
            }

            // Menu de voyage rapide : le jeu se fige
            if (travelMenuOpen)
            {
                KeyboardState tk = Keyboard.GetState();
                bool TDown(Keys k) => tk.IsKeyDown(k) && prevKeys.IsKeyUp(k);
                if (TDown(Keys.Escape)) travelMenuOpen = false;
                else if (TDown(Keys.Up) || TDown(Keys.W))
                    travelSelected = (travelSelected + travelOptions.Count - 1) % travelOptions.Count;
                else if (TDown(Keys.Down) || TDown(Keys.S))
                    travelSelected = (travelSelected + 1) % travelOptions.Count;
                else if ((TDown(Keys.Enter) || TDown(Keys.E)) && travelOptions.Count > 0)
                {
                    var dest = FastTravel.Plaques[travelOptions[travelSelected]];
                    GameSounds.DoorOpen?.Play();
                    NextRoomToLoad = dest.room;
                    NextPlayerSpawn = dest.spawn;
                    travelMenuOpen = false;
                }
                prevKeys = tk;
                return;
            }

            // Dialogue / boutique PNJ : le jeu se fige
            if (shop.IsOpen)
            {
                shop.Update(gameTime, player, Game1.ScaleMatrix);
                prevKeys = Keyboard.GetState();
                return;
            }
            if (npcDialogue.IsActive)
            {
                npcDialogue.Update(gameTime);
                if (!npcDialogue.IsActive && talkingTo != null)
                {
                    if (talkingTo.Id == "marchand") shop.Open();
                    else if (talkingTo.Id == "forgeron" && Quests.MainStage >= 28) shop.OpenForge();
                    talkingTo = null;
                }
                prevKeys = Keyboard.GetState();
                return;
            }

            if (objectiveCooldown > 0f)
                objectiveCooldown -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector2 oldPos = player.Position;
            player.Update(gameTime);
            // Déplacement VOULU, avant résolution : pousser droit devant
            // donnait un delta nul après revert, les caisses ne bougeaient pas.
            Vector2 intended = player.Position - oldPos;

            // Caisses poussables du donjon
            foreach (var prop in Props)
            {
                if (!prop.Pushable) continue;
                if (prop.Kind == "heavy" && !Dungeon.HasGloves) continue;
                Rectangle c = prop.Collider;
                c.Inflate(6, 6);
                if (!c.Intersects(player.Hitbox)) continue;
                // Axe dominant seulement : poussée nette, pas de diagonale
                Vector2 pushDelta = Math.Abs(intended.X) > Math.Abs(intended.Y)
                    ? new Vector2(intended.X, 0) : new Vector2(0, intended.Y);
                if (pushDelta == Vector2.Zero) continue;
                Vector2 next = prop.Position + pushDelta;
                Rectangle nextCol = prop.BlocksFully
                    ? new Rectangle((int)next.X, (int)next.Y, prop.Width, prop.Height)
                    : new Rectangle((int)next.X + (int)(prop.Width * 0.10f),
                        (int)next.Y + prop.Height - (int)(prop.Height * 0.30f),
                        prop.Width - (int)(prop.Width * 0.10f) * 2,
                        (int)(prop.Height * 0.30f));
                // Bornes directionnelles : toujours la place de se mettre
                // derrière la caisse pour la repousser dans l'autre sens
                bool blocked =
                    (pushDelta.X < 0 && next.X < 56) ||
                    (pushDelta.X > 0 && next.X > Game1.VirtualWidth - 56 - prop.Width) ||
                    (pushDelta.Y < 0 && next.Y < 76) ||
                    (pushDelta.Y > 0 && next.Y > Game1.VirtualHeight - 64 - prop.Height);
                foreach (var other in Props)
                    if (other != prop && other.Solid &&
                        nextCol.Intersects(other.Collider)) blocked = true;
                if (!blocked) prop.Position = next;
            }
            var colliders = Colliders();
            RoomHelper.ResolveMovement(player, oldPos, colliders);
            hazardAnim += (float)gameTime.ElapsedGameTime.TotalSeconds;
            UpdateHazards(player);
            UpdateJalon6(gameTime, player);
            UpdateJalon7(gameTime, player);

            // Énigme : deux caisses sur les deux interrupteurs ouvrent le secret
            if (Id == "fromagerie_-1_0" && !WorldState.OpenedGates.Contains("hall:labo"))
            {
                var switches = new[] { new Rectangle(170, 350, 70, 40), new Rectangle(540, 350, 70, 40) };
                int covered = 0;
                foreach (var sw in switches)
                    foreach (var prop in Props)
                        if (prop.Pushable && sw.Intersects(prop.Collider)) { covered++; break; }
                if (covered == 2)
                {
                    WorldState.OpenedGates.Add("hall:labo");
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = "Les plaques ouvrent la grille du labo, à l'est du hall !";
                    Quests.MainStage = Math.Max(Quests.MainStage, 11);
                }
            }
            // Fromage vivant : se divise en deux minis à sa mort
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                if (Enemies[i] is FromageVivant fv && !fv.IsActive && !fv.IsMini && !fv.SplitDone)
                {
                    fv.SplitDone = true;
                    for (int k = 0; k < 2; k++)
                    {
                        var mini = new FromageVivant(Assets.FromageVivant,
                            fv.Position + new Vector2(k == 0 ? -34 : 34, 10), Assets.GraphicsDevice)
                        { IsMini = true, Health = 25, Scale = 0.17f };
                        Enemies.Add(mini);
                    }
                }
            }
            // Boss : invocation de mouches à mi-vie
            foreach (var e in Enemies)
            {
                if (e is BossVacuum boss && boss.Health < 210 && !boss.SummonedFlies)
                {
                    boss.SummonedFlies = true;
                    Enemies.Add(new MoucheToxique(Assets.Mouche, new Vector2(200, 140), Assets.GraphicsDevice));
                    Enemies.Add(new ChauveSouris(Assets.ChauveSouris, new Vector2(560, 140), Assets.GraphicsDevice));
                    ObjectiveToShow = "L'aspirateur géant appelle des renforts !";
                    break;
                }
            }


            // Blob de mousse : se divise en deux minis à sa mort
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                if (Enemies[i] is BlobMousse blob && !blob.IsActive && !blob.IsMini && !blob.SplitDone)
                {
                    blob.SplitDone = true;
                    for (int k = 0; k < 2; k++)
                        Enemies.Add(new BlobMousse(Assets.BlobMousse,
                            blob.Position + new Vector2(k == 0 ? -36 : 36, 12), Assets.GraphicsDevice)
                        { IsMini = true, Health = 22, Scale = 0.19f });
                }
            }
            // Roi Rat-Gouttière phase 1 : invoque sa meute
            foreach (var e in Enemies)
            {
                if (e is RoiRatGouttiere roi && roi.IsActive &&
                    roi.WantsSummon((float)gameTime.ElapsedGameTime.TotalSeconds))
                {
                    var chef = new RatMeute(Assets.Rat, new Vector2(150, 140), Assets.GraphicsDevice)
                        { Slot = 0 };
                    Enemies.Add(chef);
                    Enemies.Add(new RatMeute(Assets.Rat, new Vector2(600, 140), Assets.GraphicsDevice)
                        { Slot = 2, Leader = chef });
                    Enemies.Add(new RatMeute(Assets.Rat, new Vector2(390, 360), Assets.GraphicsDevice)
                        { Slot = 4, Leader = chef });
                    ObjectiveToShow = "Le Roi Rat-Gouttière appelle sa meute !";
                    break;
                }
            }
            // Gardien du dash vaincu : grille de combat ouverte, pet au sol
            if (Id == "egouts_dash" && WorldState.DefeatedEnemies.Contains("egouts_dash:gardien") &&
                Props.Exists(g => g.Kind == "combatgate"))
            {
                WorldState.OpenedGates.Add("egouts:dash-combat");
                Props.RemoveAll(g => g.Kind == "combatgate");
                if (!WorldState.CollectedObjects.Contains("egouts_dash:pet"))
                    Items.Add(new WorldItem(ItemType.DashPower, Assets.Prop("fromage"), null,
                        new Vector2(372, 230), "egouts_dash:pet"));
                ObjectiveToShow = "Le gardien blindé est vaincu ! Quelque chose fermente au sol...";
            }
            // Boss égouts vaincu : grilles du trésor et de retour ouvertes
            if (Id == "egouts_boss" && WorldState.DefeatedEnemies.Contains("egouts:roi") &&
                Props.Exists(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate"))
            {
                WorldState.OpenedGates.Add("egouts:grille-tresor");
                WorldState.OpenedGates.Add("egouts:boss-combat");
                Props.RemoveAll(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate");
                ObjectiveToShow = "Le Roi Rat-Gouttière est vaincu ! Le trésor est au sud !";
                Quests.MainStage = Math.Max(Quests.MainStage, 26);
            }
            // Turbine des égouts : le rot la fait tourner, grilles ouvertes
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var p = Props[i];
                if (p.Kind != "turbine") continue;
                Rectangle zone = p.Collider; zone.Inflate(22, 22);
                foreach (var cloud in player.ActiveClouds)
                    if (cloud.IsActive && cloud.IsOffensive && cloud.Hitbox.Intersects(zone) &&
                        !WorldState.OpenedGates.Contains("egouts:turbine"))
                    {
                        WorldState.OpenedGates.Add("egouts:turbine");
                        Props.RemoveAll(g => g.Kind == "turbinegate");
                        GameSounds.GateOpen?.Play();
                        ObjectiveToShow = "La turbine tourne au rot ! Les grilles des valves s'ouvrent !";
                        Quests.MainStage = Math.Max(Quests.MainStage, 22);
                    }
            }
            // Dalle de vitesse : dasher dans la grille du secret croûte
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var p = Props[i];
                if (p.Kind != "speedgate") continue;
                Rectangle reach = p.Collider; reach.Inflate(14, 14);
                if (!reach.Intersects(player.Hitbox)) continue;
                if (player.IsDashing)
                {
                    WorldState.OpenedGates.Add(p.WorldId);
                    Props.RemoveAt(i);
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = "La dalle de vitesse cède au Pet Propulsif !";
                }
                else if (objectiveCooldown <= 0f)
                {
                    ObjectiveToShow = "Une dalle de vitesse. Il faut foncer dessus au Pet Propulsif (Maj).";
                    objectiveCooldown = 4f;
                }
            }
            // Porte du Roi Rat-Gouttière : grande clé des égouts
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var p = Props[i];
                if (p.Kind != "egoutsbigkeydoor") continue;
                Rectangle reach = p.Collider; reach.Inflate(18, 18);
                if (!reach.Intersects(player.Hitbox)) continue;
                if (Egouts.HasBigKey)
                {
                    WorldState.OpenedGates.Add(p.WorldId);
                    Props.RemoveAt(i);
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = "La grande clé tourne... le Roi Rat-Gouttière t'attend !";
                }
                else if (objectiveCooldown <= 0f)
                {
                    ObjectiveToShow = "La porte du roi. Il faut la grande clé des égouts.";
                    objectiveCooldown = 4f;
                }
            }

            // ---- Systèmes du donjon ----
            // Toiles de crasse et murs fragiles : le rot les brûle
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var p = Props[i];
                if (p.Kind != "web" && p.Kind != "brazier") continue;
                Rectangle zone = p.Collider; zone.Inflate(14, 14);
                bool touched = false;
                foreach (var cloud in player.ActiveClouds)
                    if (cloud.IsActive && cloud.IsOffensive && cloud.Hitbox.Intersects(zone)) touched = true;
                if (!touched) continue;
                if (p.Kind == "web")
                {
                    if (p.WorldId != null) WorldState.OpenedGates.Add(p.WorldId);
                    Props.RemoveAt(i);
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = "La toile de crasse brûle dans un rot glorieux !";
                }
                else if (!p.Lit)
                {
                    p.Lit = true;
                    if (p.WorldId != null) WorldState.OpenedGates.Add(p.WorldId);
                    GameSounds.PowerUnlock?.Play();
                    ObjectiveToShow = "Brasero allumé au rot !";
                    // Les deux braseros de la chauffe ouvrent la grille sud
                    if (WorldState.OpenedGates.Contains("chauffe:brasero-o") &&
                        WorldState.OpenedGates.Contains("chauffe:brasero-e") &&
                        Props.Exists(g => g.Kind == "braziergate"))
                    {
                        WorldState.OpenedGates.Add("chauffe:grille-sud");
                        Props.RemoveAll(g => g.Kind == "braziergate");
                        ObjectiveToShow = "Les deux braseros ouvrent la grille du sud !";
                        Quests.MainStage = Math.Max(Quests.MainStage, 14);
                    }
                }
            }
            // Caisse poussée sur le Rat Alpha : sa seule faiblesse avant le rot
            foreach (var e in Enemies)
            {
                if (e is RatAlpha alpha && alpha.IsActive && alpha.CrateHitCooldown <= 0)
                {
                    foreach (var p in Props)
                    {
                        if (p.Pushable && p.Collider.Intersects(alpha.Hitbox))
                        {
                            alpha.Health -= 40; alpha.StunTimer = 1.6f; alpha.CrateHitCooldown = 2f;
                            p.Position = alpha.Health > 80 ? new Vector2(90, 240)
                                : alpha.Health > 40 ? new Vector2(626, 240)
                                : new Vector2(358, 360);
                            GameSounds.EnemyHit?.Play();
                            ObjectiveToShow = alpha.Health > 0
                                ? "Le Rat Alpha est sonné ! Encore une caisse !"
                                : "Le Rat Alpha est vaincu !";
                            if (alpha.Health <= 0)
                            {
                                alpha.IsActive = false;
                                GameSounds.EnemyDie?.Play();
                                WorldState.DefeatedEnemies.Add("atelier:alpha");
                                // loot via RoomHelper.UpdateEnemies (pas de double)
                                if (!WorldState.CollectedObjects.Contains("atelier:gants"))
                                    Items.Add(new WorldItem(ItemType.Gloves, Assets.Prop("fromage"), null,
                                        new Vector2(372, 230), "atelier:gants"));
                                WorldState.OpenedGates.Add("atelier:raccourci");
                                Props.RemoveAll(g => g.Kind == "combatgate");
                            }
                            break;
                        }
                    }
                }
            }
            // Bloc lourd sur plaque (salle carte) : ouvre la grille ouest
            if (Id == "fromagerie_carte" && Props.Exists(g => g.Kind == "plategate"))
            {
                var plate = new Rectangle(500, 350, 80, 44);
                foreach (var p in Props)
                    if (p.Kind == "heavy" && plate.Intersects(p.Collider))
                    {
                        WorldState.OpenedGates.Add("carte:grille-ouest");
                        Props.RemoveAll(g => g.Kind == "plategate");
                        GameSounds.GateOpen?.Play();
                        ObjectiveToShow = "Le bloc lourd ouvre la grille de l'ouest !";
                    }
            }
            // Porte du boss : grande clé
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var p = Props[i];
                if (p.Kind != "bigkeydoor") continue;
                Rectangle reach = p.Collider; reach.Inflate(18, 18);
                if (reach.Intersects(player.Hitbox))
                {
                    if (Dungeon.HasBigKey)
                    {
                        WorldState.OpenedGates.Add(p.WorldId);
                        Props.RemoveAt(i);
                        GameSounds.GateOpen?.Play();
                        ObjectiveToShow = "La grande clé tourne... l'Aspirateur Géant t'attend !";
                    }
                    else if (objectiveCooldown <= 0f)
                    {
                        ObjectiveToShow = "Une serrure immense. Il faut la grande clé.";
                        objectiveCooldown = 4f;
                    }
                }
            }
            // Grille du trésor : s'ouvre quand le boss est vaincu
            if (Id == "fromagerie_boss" && WorldState.DefeatedEnemies.Contains("boss:aspirateur") &&
                Props.Exists(g => g.Kind == "bossgate"))
            {
                WorldState.OpenedGates.Add("boss:grille-est");
                Props.RemoveAll(g => g.Kind == "bossgate");
                ObjectiveToShow = "La grille du trésor s'ouvre !";
                Quests.MainStage = Math.Max(Quests.MainStage, 16);
            }
            // Interaction E : leviers, vannes, coffres
            {
                KeyboardState keysE = Keyboard.GetState();
                if (keysE.IsKeyDown(Keys.E) && prevKeys.IsKeyUp(Keys.E))
                {
                    foreach (var p in Props)
                    {
                        if (p.Kind != "lever" && p.Kind != "valve" && p.Kind != "plaque-voyage" &&
                            p.Kind != "resetblocs" &&
                            !(p.Kind != null && p.Kind.StartsWith("chest"))) continue;
                        Rectangle reach = p.Collider; reach.Inflate(34, 34);
                        if (!reach.Intersects(player.Hitbox)) continue;
                        if (p.Kind == "plaque-voyage")
                        {
                            if (!FastTravel.Unlocked)
                                ObjectiveToShow = "Une plaque d'égout dorée, scellée. Le réseau dort encore...";
                            else
                            {
                                travelOptions.Clear();
                                foreach (var kv in FastTravel.Plaques)
                                    if (FastTravel.Discovered.Contains(kv.Key) && kv.Value.room != Id)
                                        travelOptions.Add(kv.Key);
                                if (travelOptions.Count == 0)
                                    ObjectiveToShow = "Aucune autre plaque découverte pour l'instant.";
                                else { travelSelected = 0; travelMenuOpen = true; }
                            }
                        }
                        else if (p.Kind == "resetblocs")
                        {
                            foreach (var kv in pushableSpawns) kv.Key.Position = kv.Value;
                            GameSounds.GateOpen?.Play();
                            ObjectiveToShow = "Les blocs métal reviennent à leur place. Pas de soft-lock chez les ferrailleurs.";
                        }
                        else if (p.Kind == "lever")
                        {
                            if (p.WorldId == "decharge:raccourci-levier" ||
                                p.WorldId == "station:raccourci-levier" ||
                                p.WorldId == "entrepot:raccourci-levier")
                            {
                                string gate = p.WorldId.StartsWith("decharge")
                                    ? "decharge:raccourci"
                                    : p.WorldId.StartsWith("entrepot")
                                    ? "entrepot:raccourci" : "station:raccourci";
                                if (!WorldState.OpenedGates.Contains(gate))
                                {
                                    WorldState.OpenedGates.Add(gate);
                                    Props.RemoveAll(g => g.WorldId == gate);
                                    GameSounds.GateOpen?.Play();
                                    ObjectiveToShow = "Le raccourci s'ouvre !";
                                }
                            }
                            else if (p.WorldId == "egouts:raccourci-levier")
                            {
                                if (!WorldState.OpenedGates.Contains("egouts:raccourci"))
                                {
                                    WorldState.OpenedGates.Add("egouts:raccourci");
                                    Props.RemoveAll(g => g.Kind == "shortcutgate");
                                    GameSounds.GateOpen?.Play();
                                    ObjectiveToShow = "Le raccourci vers la salle du dash s'ouvre !";
                                }
                            }
                            else if (!Dungeon.HasGloves)
                                ObjectiveToShow = "Le levier est grippé dans la crasse. Il faut des gants.";
                            else if (p.WorldId != null && !WorldState.OpenedGates.Contains(p.WorldId))
                            {
                                WorldState.OpenedGates.Add(p.WorldId);
                                string gateId = p.WorldId == "cuves:levier" ? "cuves:grille-est" : "garde:grille-nord";
                                WorldState.OpenedGates.Add(gateId);
                                Props.RemoveAll(g => g.WorldId == gateId);
                                GameSounds.GateOpen?.Play();
                                ObjectiveToShow = "Le levier grince... une grille s'ouvre !";
                                if (p.WorldId == "cuves:levier") Quests.MainStage = Math.Max(Quests.MainStage, 13);
                            }
                        }
                        else if (p.Kind == "valve")
                        {
                            if (p.WorldId == "station:acide-bas" || p.WorldId == "station:vannes-bas" ||
                                p.WorldId == "entrepot:parfum-bas")
                            {
                                if (!Dungeon.HasGloves)
                                    ObjectiveToShow = "La vanne est grippée. Il faut des gants.";
                                else if (!WorldState.OpenedGates.Contains(p.WorldId))
                                {
                                    WorldState.OpenedGates.Add(p.WorldId);
                                    GameSounds.GateOpen?.Play();
                                    ObjectiveToShow = p.WorldId == "entrepot:parfum-bas"
                                        ? "La vanne baisse le bassin de parfum ! Le coffre est praticable."
                                        : "La vanne baisse le niveau d'acide ! Le bassin est praticable.";
                                }
                            }
                            else if (p.WorldId == "egouts:valve-courant")
                            {
                                if (!Dungeon.HasGloves)
                                    ObjectiveToShow = "La valve est grippée dans la crasse. Il faut des gants.";
                                else if (!WorldState.OpenedGates.Contains(p.WorldId))
                                {
                                    WorldState.OpenedGates.Add(p.WorldId);
                                    GameSounds.GateOpen?.Play();
                                    ObjectiveToShow = "La valve coupe le courant ! La grande clé est au nord.";
                                    Quests.MainStage = Math.Max(Quests.MainStage, 24);
                                }
                            }
                            else if (p.WorldId != null && !WorldState.OpenedGates.Contains(p.WorldId))
                            {
                                WorldState.OpenedGates.Add(p.WorldId);
                                WorldState.OpenedGates.Add("valves:grille-sud");
                                Props.RemoveAll(g => g.WorldId == "valves:grille-sud");
                                GameSounds.GateOpen?.Play();
                                ObjectiveToShow = "La vanne lâche l'eau croupie : la grille des égouts s'ouvre !";
                            }
                        }
                        else if (p.Kind.StartsWith("chest"))
                        {
                            if ((Id == "fromagerie_cleboss" || Id == "egouts_galerie" ||
                                 Id == "egouts_grandecle" || Id == "decharge_aimants" ||
                                 Id == "station_acide" || Id == "station_bombes" ||
                                 Id == "entrepot_cuves" || Id == "tour1_securite" ||
                                 Id == "tour3_archive") &&
                                Enemies.Exists(e => e.IsActive))
                            {
                                ObjectiveToShow = "Le coffre est gardé ! Nettoie la salle d'abord.";
                                break;
                            }
                            if (p.WorldId != null) WorldState.CollectedObjects.Add(p.WorldId);
                            GameSounds.PowerUnlock?.Play();
                            if (p.Kind == "chest-map")
                            { Dungeon.HasMap = true; ObjectiveToShow = "CARTE DU DONJON ! Pause, onglet CARTE."; }
                            else if (p.Kind == "chest-compass")
                            { Dungeon.HasCompass = true; ObjectiveToShow = "BOUSSOLE ! Le boss est marqué sur la carte."; }
                            else if (p.Kind == "chest-bigkey")
                            { Dungeon.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 15); ObjectiveToShow = "GRANDE CLÉ ! Direction la porte du boss, au nord de l'antichambre."; }
                            else if (p.Kind == "chest-egouts-key")
                            { player.KeyCount++; Quests.MainStage = Math.Max(Quests.MainStage, 21); ObjectiveToShow = "PETITE CLÉ DES ÉGOUTS ! La grille à l'est du hall t'attend."; }
                            else if (p.Kind == "chest-egouts-map")
                            { Egouts.HasMap = true; ObjectiveToShow = "CARTE DES ÉGOUTS ! Pause, onglet CARTE."; }
                            else if (p.Kind == "chest-egouts-compass")
                            { Egouts.HasCompass = true; ObjectiveToShow = "BOUSSOLE DES ÉGOUTS ! Le roi est marqué sur la carte."; }
                            else if (p.Kind == "chest-egouts-bigkey")
                            { Egouts.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 25); ObjectiveToShow = "GRANDE CLÉ DES ÉGOUTS ! Le Roi Rat-Gouttière est à l'est."; }
                            else if (p.Kind == "chest-decharge-key")
                            { player.KeyCount++; Quests.MainStage = Math.Max(Quests.MainStage, 29); ObjectiveToShow = "PETITE CLÉ DE LA DÉCHARGE ! La grille au nord du hall t'attend."; }
                            else if (p.Kind == "chest-decharge-map")
                            { Decharge.HasMap = true; ObjectiveToShow = "CARTE DE LA DÉCHARGE ! Pause, onglet CARTE."; }
                            else if (p.Kind == "chest-decharge-compass")
                            { Decharge.HasCompass = true; ObjectiveToShow = "BOUSSOLE DE LA DÉCHARGE ! Le Compactor-X est marqué."; }
                            else if (p.Kind == "chest-decharge-bigkey")
                            { Decharge.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 31); ObjectiveToShow = "GRANDE CLÉ DE LA DÉCHARGE ! Le Compactor-X est à l'est de l'antichambre."; }
                            else if (p.Kind == "chest-station-key")
                            { player.KeyCount++; ObjectiveToShow = "PETITE CLÉ DE LA STATION ! La grille au nord du hall t'attend."; }
                            else if (p.Kind == "chest-station-map")
                            { Station.HasMap = true; ObjectiveToShow = "CARTE DE LA STATION ! Pause, onglet CARTE."; }
                            else if (p.Kind == "chest-station-compass")
                            { Station.HasCompass = true; ObjectiveToShow = "BOUSSOLE DE LA STATION ! L'Hydre est marquée."; }
                            else if (p.Kind == "chest-station-bigkey")
                            { Station.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 35); ObjectiveToShow = "GRANDE CLÉ DE LA STATION ! L'Hydre de Mousse est à l'est."; }
                            else if (p.Kind == "chest-bombes")
                            {
                                player.HasBombes = true;
                                player.BombCount = Math.Min(9, player.BombCount + 10);
                                Quests.MainStage = Math.Max(Quests.MainStage, 34);
                                ObjectiveToShow = "BOMBES CAMEMBERT ! B : pose une bombe. Murs fissurés et Hydre, gare à vous.";
                            }
                            else if (p.Kind == "chest-entrepot-key")
                            { player.KeyCount++; ObjectiveToShow = "PETITE CLÉ DE L'ENTREPÔT ! La grille au nord du hall t'attend."; }
                            else if (p.Kind == "chest-entrepot-map")
                            { Entrepot.HasMap = true; ObjectiveToShow = "CARTE DE L'ENTREPÔT ! Pause, onglet CARTE."; }
                            else if (p.Kind == "chest-entrepot-compass")
                            { Entrepot.HasCompass = true; ObjectiveToShow = "BOUSSOLE DE L'ENTREPÔT ! ParfumGirl est marquée."; }
                            else if (p.Kind == "chest-entrepot-bigkey")
                            { Entrepot.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 40); ObjectiveToShow = "GRANDE CLÉ DE L'ENTREPÔT ! ParfumGirl est à l'est de l'antichambre."; }
                            else if (p.Kind == "chest-tour-key")
                            { player.KeyCount++; ObjectiveToShow = "PETITE CLÉ DE LA TOUR ! La grille au nord du hall t'attend."; }
                            else if (p.Kind == "chest-tour-map")
                            { Tour.HasMap = true; ObjectiveToShow = "CARTE DE LA TOUR ! Les 4 étages, pause onglet CARTE."; }
                            else if (p.Kind == "chest-tour-compass")
                            { Tour.HasCompass = true; ObjectiveToShow = "BOUSSOLE DE LA TOUR ! Le Baron est marqué au sommet."; }
                            else if (p.Kind == "chest-tour-bigkey")
                            { Tour.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 44); ObjectiveToShow = "GRANDE CLÉ DE LA TOUR ! Ascenseur étage 3, direction le sommet !"; }
                            else if (p.Kind == "chest-capsules")
                            { player.Capsules += 40; ObjectiveToShow = "40 capsules de l'entrepôt Purify !"; }
                            else { player.Capsules += 30; ObjectiveToShow = "30 capsules de la vieille fromagerie !"; }
                            if (p.Kind.Contains("map") || p.Kind.Contains("compass") ||
                                p.Kind.Contains("bigkey"))
                                SetFanfare(ObjectiveToShow, Assets.KeyIcon);
                            else if (p.Kind == "chest-bombes")
                                SetFanfare(ObjectiveToShow, Assets.Prop("bombe-camembert"));
                            Props.Remove(p);
                        }
                        break;
                    }
                }
            }

            // Plaques de voyage rapide : découverte à l'approche,
            // réseau débloqué par la plaque du trésor (après le boss)
            foreach (var p in Props)
            {
                if (p.Kind != "plaque-voyage" || p.WorldId == null) continue;
                Rectangle near = p.Collider; near.Inflate(46, 46);
                if (!near.Intersects(player.Hitbox)) continue;
                if (FastTravel.Discovered.Add(p.WorldId))
                    ObjectiveToShow = "Plaque de voyage découverte : " +
                        FastTravel.Plaques[p.WorldId].label + ".";
                if (p.WorldId == "plaque:tresor" && !FastTravel.Unlocked)
                {
                    FastTravel.Unlocked = true;
                    Quests.MainStage = Math.Max(Quests.MainStage, 27);
                    ObjectiveToShow = "VOYAGE RAPIDE DÉBLOQUÉ ! [E] sur une plaque dorée pour voyager.";
                }
            }

            // Sorties (inactives pendant l'embuscade et juste après une transition)
            if (exitGrace > 0f) exitGrace -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            foreach (var exit in cutscene.IsPlaying || exitGrace > 0f ? NoExits : Exits)
            {
                // Escaliers de la Tour : gardiens d'abord (jalon 7)
                bool stairGuarded =
                    (Id == "tour1_ascenseur" && exit.TargetRoom == "tour2_entree" &&
                     !WorldState.DefeatedEnemies.Contains("tour1_ascenseur:gardien")) ||
                    (Id == "tour2_ascenseur" && exit.TargetRoom == "tour3_entree" &&
                     !WorldState.DefeatedEnemies.Contains("tour2_ascenseur:gardien"));
                if (stairGuarded)
                {
                    if (exit.Trigger.Intersects(player.Hitbox) && objectiveCooldown <= 0f)
                    {
                        ObjectiveToShow = "L'escalier est gardé ! Nettoie l'ascenseur d'abord.";
                        objectiveCooldown = 4f;
                    }
                    continue;
                }
                if (exit.Trigger.Intersects(player.Hitbox))
                {
                    GameSounds.DoorOpen?.Play();
                    NextRoomToLoad = exit.TargetRoom;
                    // PreserveAxis : on garde l'axe perpendiculaire du joueur,
                    // borné autour du point d'arrivée pour ne pas naître dans un mur
                    Vector2 spawn = exit.Spawn;
                    if (exit.Trigger.Left <= 0 || exit.Trigger.Right >= Game1.VirtualWidth)
                        spawn.Y = MathHelper.Clamp(player.Position.Y, spawn.Y - 42, spawn.Y + 42);
                    else if (exit.Trigger.Top <= 0 || exit.Trigger.Bottom >= Game1.VirtualHeight)
                        spawn.X = MathHelper.Clamp(player.Position.X, spawn.X - 42, spawn.X + 42);
                    NextPlayerSpawn = spawn;
                    return;
                }
            }

            // Objets au sol
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                Rectangle reach = Items[i].Hitbox;
                reach.Inflate(30, 34);
                if (reach.Intersects(player.Hitbox))
                {
                    if (Items[i].Type == ItemType.LegendaryCheese)
                    {
                        var table = Props.Find(p => p.WorldId == "fromagerie_1_0:table");
                        if (table != null) table.Texture = Assets.Prop("table-labo-vide");
                        ObjectiveToShow = "Quel fromage ! ... Un bruit de moteur approche. Retourne au hall.";
                    }
                    if (Items[i].Type == ItemType.GrapplePower)
                        ObjectiveToShow = "GRAPPIN-LIANE DE MOISISSURE ! L : accroche les poteaux pourris, arrache les boucliers MK-II.";
                    else if (Items[i].Type == ItemType.ChargePower)
                        ObjectiveToShow = "CHARGE ROQUEFORT SISMIQUE ! F : brise murs fissurés, pousse blocs métal, renverse les ennemis.";
                    else if (Items[i].Type == ItemType.BonLivraison)
                        ObjectiveToShow = "BON DE LIVRAISON PURIFYCORP : « Entrepôt logistique, centre-ville ». La sortie arrière à l'est est ouverte !";
                    else if (Items[i].Type == ItemType.AuraPower)
                        ObjectiveToShow = "AURA CAMOUFLAGE DE POUBELLE ! G : caméras aveugles, ennemis ralentis, 4 s.";
                    else if (Items[i].Type == ItemType.BadgeTour)
                        ObjectiveToShow = "BADGE DE LA TOUR ! Retourne à la porte de l'entrepôt : la grille de la Tour, à l'est, s'ouvre.";
                    else if (Items[i].Type == ItemType.Etiquette)
                        ObjectiveToShow = "ÉTIQUETTE DU BRIE GAMMA : « Station d'épuration, marais chimiques ». La sortie arrière du trésor y mène !";
                    else if (Items[i].Type == ItemType.DashPower)
                        ObjectiveToShow = "PET PROPULSIF ! Maj (ou K) : dash invulnérable, recharge 0,8 s. Franchis les fossés !";
                    else if (Items[i].Type == ItemType.Croute)
                        ObjectiveToShow = "CROÛTE DE FROMAGE (" + (player.Croutes + 1) + "/" +
                            Completion.CroutesTotal + ") ! 4 croûtes = +1 cœur.";
                    else if (Items[i].Type == ItemType.Gloves)
                        ObjectiveToShow = "GANTS CRASSEUX ! Blocs lourds et leviers grippés, à toi.";
                    else if (Items[i].Type == ItemType.StinkHeart)
                        ObjectiveToShow = "CŒUR DE PUANTEUR ! Puanteur maximale +20, jauge pleine.";
                    else if (Items[i].Type == ItemType.HeartFragment)
                        ObjectiveToShow = "FRAGMENT DE CŒUR ! Puanteur maximale +5.";
                    // Fanfare héroïque pour les items majeurs (pas le fromage
                    // légendaire : l'embuscade CleanMan suit immédiatement)
                    if (Items[i].Type == ItemType.Gloves || Items[i].Type == ItemType.DashPower ||
                        Items[i].Type == ItemType.GrapplePower || Items[i].Type == ItemType.ChargePower ||
                        Items[i].Type == ItemType.AuraPower || Items[i].Type == ItemType.BadgeTour ||
                        Items[i].Type == ItemType.Etiquette || Items[i].Type == ItemType.BonLivraison ||
                        Items[i].Type == ItemType.StinkHeart || Items[i].Type == ItemType.HeartFragment)
                        SetFanfare(ObjectiveToShow,
                            Items[i].Texture ?? Assets.Prop("fromage"));
                    Items[i].OnPickup(player);
                    Items.RemoveAt(i);
                }
            }

            // Grille déjà ouverte dans la sauvegarde : elle ne doit pas rester
            Props.RemoveAll(p => p.IsLockedGate && p.WorldId != null &&
                                 WorldState.OpenedGates.Contains(p.WorldId));
            // Jalon 6 : barricade, murs fissurés, grilles plaques/raccourci/combat
            Props.RemoveAll(p => p.WorldId != null &&
                WorldState.OpenedGates.Contains(p.WorldId) &&
                (p.Kind == "northgate" || p.Kind == "cracked" ||
                 p.Kind == "plategate-j6" || p.Kind == "shortcutgate" ||
                 p.Kind == "combatgate" || p.Kind == "bossgate" ||
                 p.Kind == "bosscombatgate" || p.Kind == "citygate" ||
                 p.Kind == "tourgrille" || p.Kind == "sabotagegate" ||
                 p.Kind == "generateurgate" || p.Kind == "entrepotbigkeydoor" ||
                 p.Kind == "tourbigkeydoor"));

            // Grille verrouillée : la clé l'ouvre au contact
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                Rectangle gateReach = Props[i].Collider;
                gateReach.Inflate(16, 16);
                if (Props[i].IsLockedGate && player.KeyCount == 0 &&
                    gateReach.Intersects(player.Hitbox) && objectiveCooldown <= 0f)
                {
                    ObjectiveToShow = "Grille verrouillée. Il faut une clé.";
                    objectiveCooldown = 4f;
                }
                if (Props[i].IsLockedGate && player.KeyCount > 0 &&
                    gateReach.Intersects(player.Hitbox))
                {
                    string gateId = Props[i].WorldId;
                    player.KeyCount--;
                    GameSounds.GateOpen?.Play();
                    WorldState.OpenedGates.Add(gateId);
                    Props.RemoveAll(p => p.WorldId == gateId);
                    break;
                }
            }

            RoomHelper.UpdateEnemies(gameTime, Enemies, player, colliders, SpawnLoot);

            // PNJ : animation + interaction touche E
            KeyboardState keysNow = Keyboard.GetState();
            if (keysNow.IsKeyDown(Keys.E) && prevKeys.IsKeyUp(Keys.E))
            {
                foreach (var npc in Npcs)
                {
                    if (Vector2.Distance(player.Position, npc.Position) < 78f)
                    {
                        talkingTo = npc;
                        foreach (var (speaker, text) in NpcDialogues.For(npc, player))
                            npcDialogue.Enqueue(speaker, text);
                        break;
                    }
                }
            }
            prevKeys = keysNow;
        }
        private readonly Random lootRng = new Random();

        /// <summary>Butin des créatures : capsules, canettes, fromage soin.</summary>
        private void SpawnLoot(Enemy enemy)
        {
            if (enemy is Mouche && Quests.MainStage <= 3)
            {
                Quests.FliesKilled++;
                if (Quests.FliesKilled >= Quests.FliesGoal) Quests.MainStage = 4;
            }
            double roll = lootRng.NextDouble();
            Vector2 pos = enemy.Hitbox.Center.ToVector2() - new Vector2(18, 18);
            if (roll < 0.50)
                Items.Add(new WorldItem(ItemType.Capsule, Assets.Capsule, null, pos, null));
            else if (roll < 0.75)
                Items.Add(new WorldItem(ItemType.Soda, Assets.Canette, null, pos, null));
            else
                Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null, pos, null));
        }


        /// <summary>Fossés du donjon 2 : javel (fosse) et courant (valves).
        /// À pied on est rejeté au dernier sol sûr avec dégâts ; au dash
        /// (i-frames) on franchit. Le courant s'arrête à la valve.</summary>

        /// <summary>Systèmes jalon 6 : grappin (L), charge (F, effets),
        /// bombes (B), plaques/blocs, murs fissurés, gardiens et boss des
        /// donjons 3 et 4, invocations.</summary>
        private void UpdateJalon6(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            KeyboardState keys = Keyboard.GetState();
            bool Pressed(Keys k) => keys.IsKeyDown(k) && prevKeys.IsKeyUp(k);
            Vector2 center = player.Hitbox.Center.ToVector2();

            // ---- Grappin-Liane (L) : poteau d'abord, ennemi sinon ----
            if (player.IsGrappling)
            {
                grappleTimer += dt;
                float t = MathHelper.Clamp(grappleTimer / grappleDuration, 0f, 1f);
                player.Position = Vector2.Lerp(grappleFrom, grappleTo, t);
                if (t >= 1f) player.IsGrappling = false;
            }
            else if (Pressed(Keys.L) && player.HasGrapple)
            {
                Prop bestPost = null; float bestDist = 370f;
                foreach (var prop in Props)
                {
                    if (prop.Kind != "poteau") continue;
                    Vector2 pc = prop.Collider.Center.ToVector2();
                    Vector2 to = pc - center;
                    float dist = to.Length();
                    if (dist < 30f || dist > bestDist) continue;
                    if (Vector2.Dot(player.Facing, to / dist) < 0.30f) continue;
                    bestPost = prop; bestDist = dist;
                }
                if (bestPost != null)
                {
                    Vector2 pc = bestPost.Collider.Center.ToVector2();
                    Vector2 dir = pc - center; dir.Normalize();
                    Vector2 landing = pc + dir * 92f;
                    landing.X = MathHelper.Clamp(landing.X, 70, Game1.VirtualWidth - 70);
                    landing.Y = MathHelper.Clamp(landing.Y, 96, Game1.VirtualHeight - 70);
                    grappleFrom = player.Position;
                    grappleTo = landing - new Vector2(32, 54);
                    grappleDuration = Math.Max(0.18f, bestDist / 640f);
                    grappleTimer = 0f;
                    player.IsGrappling = true;
                    GameSounds.GateOpen?.Play(0.7f, 0.4f, 0f);
                }
                else
                {
                    Enemy bestEnemy = null; float bestEDist = 320f;
                    foreach (var e in Enemies)
                    {
                        if (!e.IsActive) continue;
                        Vector2 to = e.Hitbox.Center.ToVector2() - center;
                        float dist = to.Length();
                        if (dist < 24f || dist > bestEDist) continue;
                        if (Vector2.Dot(player.Facing, to / dist) < 0.35f) continue;
                        bestEnemy = e; bestEDist = dist;
                    }
                    if (bestEnemy != null)
                    {
                        bool shield = (bestEnemy is VacuumMK2 mk && !mk.ShieldDown) ||
                                      (bestEnemy is CompactorX cx && !cx.ShieldDown) ||
                                      (bestEnemy is GardeElite ge && !ge.ShieldDown) ||
                                      (bestEnemy is BaronVonEauDeCologne ba && !ba.ShieldDown);
                        bestEnemy.GrappleStun();
                        Vector2 pull = center - bestEnemy.Position;
                        if (pull.Length() > 0) pull.Normalize();
                        bestEnemy.Position += pull * 64f;
                        GameSounds.EnemyHit?.Play(0.8f, 0.3f, 0f);
                        ObjectiveToShow = shield
                            ? "Le grappin arrache le bouclier ! Rot de face, maintenant !"
                            : "Grappin ! Ennemi étourdi, à toi de roter.";
                    }
                    else if (objectiveCooldown <= 0f)
                    {
                        ObjectiveToShow = "Grappin (L) : vise un poteau pourri ou un ennemi.";
                        objectiveCooldown = 4f;
                    }
                }
            }

            // ---- Charge Roquefort (F) : effets pendant la ruée ----
            if (!player.IsCharging) { chargeHit.Clear(); chargePushed.Clear(); }
            else
            {
                Rectangle reach = player.Hitbox; reach.Inflate(16, 16);
                for (int i = Props.Count - 1; i >= 0; i--)
                {
                    var prop = Props[i];
                    if (prop.Kind == "cracked" && reach.Intersects(prop.Collider))
                        BreakCracked(prop, "La Charge Roquefort brise le mur fissuré !");
                    else if (prop.Pushable && !chargePushed.Contains(prop) &&
                             reach.Intersects(prop.Collider))
                    {
                        chargePushed.Add(prop);
                        Vector2 next = prop.Position + player.ChargeDir * 58f;
                        Rectangle nextCol = new Rectangle((int)next.X, (int)next.Y,
                            prop.Width, prop.Height);
                        bool blocked = next.X < 48 || next.Y < 70 ||
                            next.X > Game1.VirtualWidth - 48 - prop.Width ||
                            next.Y > Game1.VirtualHeight - 56 - prop.Height;
                        foreach (var other in Props)
                            if (other != prop && other.Solid && other.Kind != "plate" &&
                                nextCol.Intersects(other.Collider)) blocked = true;
                        if (!blocked)
                        {
                            prop.Position = next;
                            GameSounds.EnemyHit?.Play(0.7f, -0.4f, 0f);
                        }
                    }
                }
                foreach (var e in Enemies)
                {
                    if (!e.IsActive || chargeHit.Contains(e) ||
                        !reach.Intersects(e.Hitbox)) continue;
                    chargeHit.Add(e);
                    if (e is GardeElite gel && !gel.ShieldDown) gel.GrappleStun();
                    if (e is BaronVonEauDeCologne bar && !bar.ShieldDown) bar.GrappleStun();
                    e.Health -= 40;
                    e.StunTimer = Math.Max(e.StunTimer, 1.6f);
                    GameSounds.EnemyHit?.Play(0.9f, -0.3f, 0f);
                    if (e.Health <= 0) { e.IsActive = false; GameSounds.EnemyDie?.Play(); }
                }
            }

            // ---- Bombes Camembert (B) ----
            if (Pressed(Keys.B) && player.HasBombes)
            {
                if (player.BombCount > 0)
                {
                    player.BombCount--;
                    bombs.Add((center, 1.6f));
                    GameSounds.KeyPickup?.Play(0.7f, -0.3f, 0f);
                }
                else if (objectiveCooldown <= 0f)
                {
                    ObjectiveToShow = "Plus de bombes ! Forge de Bruno ou coffres pour recharger.";
                    objectiveCooldown = 4f;
                }
            }
            for (int i = bombs.Count - 1; i >= 0; i--)
            {
                var bomb = bombs[i];
                bomb.fuse -= dt;
                if (bomb.fuse > 0f) { bombs[i] = bomb; continue; }
                bombs.RemoveAt(i);
                GameSounds.GateOpen?.Play(1f, -0.7f, 0f);
                foreach (var e in Enemies)
                {
                    if (!e.IsActive) continue;
                    if (Vector2.Distance(e.Hitbox.Center.ToVector2(), bomb.pos) > 124f) continue;
                    e.Health -= e is HydreMousse ? 140 : 70; // bombes x2 sur l'Hydre
                    e.StunTimer = Math.Max(e.StunTimer, 1.4f);
                    if (e.Health <= 0) { e.IsActive = false; GameSounds.EnemyDie?.Play(); }
                }
                for (int j = Props.Count - 1; j >= 0; j--)
                    if (Props[j].Kind == "cracked" &&
                        Vector2.Distance(Props[j].Collider.Center.ToVector2(), bomb.pos) <= 150f)
                        BreakCracked(Props[j], "La Bombe Camembert souffle le mur fissuré !");
                for (int j = Props.Count - 1; j >= 0; j--)
                    if ((Props[j].Kind == "cuve-sabotage" || Props[j].Kind == "generateur") &&
                        Vector2.Distance(Props[j].Collider.Center.ToVector2(), bomb.pos) <= 160f)
                        SabotageProp(Props[j]);
                if (Vector2.Distance(center, bomb.pos) <= 72f)
                    player.TakeDamage(10, bomb.pos);
                ObjectiveToShow = "BOUM. Ça sent le camembert de guerre.";
            }

            // ---- Plaques + blocs métal : grilles de l'énigme ----
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var gate = Props[i];
                if (gate.Kind != "plategate-j6") continue;
                int plates = 0, covered = 0;
                foreach (var plate in Props)
                {
                    if (plate.Kind != "plate") continue;
                    plates++;
                    Rectangle zone = plate.Collider; zone.Inflate(10, 10);
                    foreach (var bloc in Props)
                        if (bloc.Pushable && zone.Intersects(bloc.Collider))
                        { covered++; break; }
                }
                if (plates > 0 && covered >= plates)
                {
                    WorldState.OpenedGates.Add(gate.WorldId);
                    Props.RemoveAt(i);
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = "Les plaques sous les blocs ouvrent la grille !";
                }
            }

            // ---- Indices : mur fissuré / barricade sans le pouvoir ----
            if (objectiveCooldown <= 0f)
            {
                Rectangle touch = player.Hitbox; touch.Inflate(14, 14);
                foreach (var prop in Props)
                {
                    if (!touch.Intersects(prop.Collider)) continue;
                    if (prop.Kind == "cracked" && !player.HasCharge && !player.HasBombes)
                    {
                        ObjectiveToShow = "Un mur fissuré. Une charge sismique ou une bombe le briserait...";
                        objectiveCooldown = 4f;
                    }
                    else if (prop.Kind == "northgate")
                    {
                        ObjectiveToShow = "Barricade de la route du nord. Bruno, à la forge, doit te parler d'abord.";
                        objectiveCooldown = 4f;
                    }
                    break;
                }
            }

            // ---- Gardiens vaincus : pouvoirs au sol ----
            if (Id == "decharge_grappin" &&
                WorldState.DefeatedEnemies.Contains("decharge_grappin:gardien") &&
                Props.Exists(g => g.Kind == "combatgate"))
            {
                WorldState.OpenedGates.Add("decharge:grappin-combat");
                Props.RemoveAll(g => g.Kind == "combatgate");
                if (!WorldState.CollectedObjects.Contains("decharge_grappin:grappin"))
                    Items.Add(new WorldItem(ItemType.GrapplePower, Assets.Prop("poteau-grappin"), null,
                        new Vector2(372, 230), "decharge_grappin:grappin"));
                ObjectiveToShow = "Le gardien MK-II est vaincu ! Une liane de moisissure pend au sol...";
                Quests.MainStage = Math.Max(Quests.MainStage, 30);
            }
            if (Id == "station_charge" &&
                WorldState.DefeatedEnemies.Contains("station_charge:gardien") &&
                Props.Exists(g => g.Kind == "combatgate"))
            {
                WorldState.OpenedGates.Add("station:charge-combat");
                Props.RemoveAll(g => g.Kind == "combatgate");
                if (!WorldState.CollectedObjects.Contains("station_charge:charge"))
                    Items.Add(new WorldItem(ItemType.ChargePower, Assets.Prop("fromage"), null,
                        new Vector2(372, 230), "station_charge:charge"));
                ObjectiveToShow = "Le blob géant est vaincu ! Quelque chose de sismique fermente...";
            }

            // ---- Boss vaincus : grilles du trésor ----
            if (Id == "decharge_boss" &&
                WorldState.DefeatedEnemies.Contains("decharge:compactor") &&
                Props.Exists(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate"))
            {
                WorldState.OpenedGates.Add("decharge:grille-tresor");
                WorldState.OpenedGates.Add("decharge:boss-combat");
                Props.RemoveAll(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate");
                ObjectiveToShow = "Le Compactor-X est écrasé ! Le trésor est au sud !";
            }
            if (Id == "station_boss" &&
                WorldState.DefeatedEnemies.Contains("station:hydre") &&
                Props.Exists(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate"))
            {
                WorldState.OpenedGates.Add("station:grille-tresor");
                WorldState.OpenedGates.Add("station:boss-combat");
                Props.RemoveAll(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate");
                ObjectiveToShow = "L'Hydre de Mousse est dissoute ! Le trésor est au sud !";
                Quests.MainStage = Math.Max(Quests.MainStage, 36);
            }

            // ---- Invocations des boss ----
            foreach (var e in Enemies)
            {
                if (e is CompactorX cx && e.IsActive && cx.ConsumeSummon())
                {
                    Enemies.Add(new Ferrailleur(Assets.Rat, new Vector2(150, 140), Assets.GraphicsDevice));
                    Enemies.Add(new Ferrailleur(Assets.Rat, new Vector2(600, 140), Assets.GraphicsDevice));
                    ObjectiveToShow = "Le Compactor-X appelle ses ferrailleurs !";
                    break;
                }
                if (e is HydreMousse hy && e.IsActive && hy.ConsumeSummon())
                {
                    Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(150, 140), Assets.GraphicsDevice));
                    Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(600, 140), Assets.GraphicsDevice));
                    ObjectiveToShow = "L'Hydre crache des blobs de mousse !";
                    break;
                }
            }

            // ---- Portes de boss à grande clé (donjons 3 et 4) ----
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var prop = Props[i];
                bool dechargeDoor = prop.Kind == "dechargebigkeydoor";
                bool stationDoor = prop.Kind == "stationbigkeydoor";
                if (!dechargeDoor && !stationDoor) continue;
                Rectangle reach = prop.Collider; reach.Inflate(18, 18);
                if (!reach.Intersects(player.Hitbox)) continue;
                if (dechargeDoor && Decharge.HasBigKey || stationDoor && Station.HasBigKey)
                {
                    WorldState.OpenedGates.Add(prop.WorldId);
                    Props.RemoveAt(i);
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = dechargeDoor
                        ? "La grande clé tourne... le Compactor-X t'attend !"
                        : "La grande clé tourne... l'Hydre de Mousse t'attend !";
                }
                else if (objectiveCooldown <= 0f)
                {
                    ObjectiveToShow = "Une serrure immense. Il faut la grande clé de ce donjon.";
                    objectiveCooldown = 4f;
                }
            }
        }

        /// <summary>Sabotage (jalon 7) : cuve de parfum ou générateur,
        /// par rot, charge ou bombe. 3 cuves = grille antichambre ;
        /// générateur = archive ouverte + caméras de la Tour éteintes.</summary>
        private void SabotageProp(Prop prop)
        {
            if (prop.WorldId != null && WorldState.OpenedGates.Contains(prop.WorldId))
                return;
            if (prop.WorldId != null) WorldState.OpenedGates.Add(prop.WorldId);
            Props.Remove(prop);
            GameSounds.GateOpen?.Play(1f, -0.6f, 0f);
            if (prop.Kind == "generateur")
            {
                WorldState.OpenedGates.Add("tour:generateur-sabote");
                WorldState.OpenedGates.Add("tour3:archive-grille");
                Props.RemoveAll(g => g.Kind == "generateurgate");
                ObjectiveToShow = "GÉNÉRATEUR SABOTÉ ! Caméras de la Tour éteintes, archive ouverte au nord du hall !";
            }
            else
            {
                int n = 0;
                foreach (string id in new[] { "entrepot:cuve-1", "entrepot:cuve-2", "entrepot:cuve-3" })
                    if (WorldState.OpenedGates.Contains(id)) n++;
                if (n >= 3)
                {
                    WorldState.OpenedGates.Add("entrepot:sabotage-grille");
                    Props.RemoveAll(g => g.Kind == "sabotagegate");
                    ObjectiveToShow = "3 cuves sabotées ! La grille de l'antichambre s'ouvre au nord !";
                }
                else ObjectiveToShow = $"Cuve sabotée ({n}/3) ! Ça sent le parfum de guerre.";
            }
        }

        /// <summary>Systèmes jalon 7 : caméras d'odeur/infiltration,
        /// sabotage, gardiens et boss des donjons 5 et 6, portes à grande
        /// clé, grilles badge/bon, fin du jeu.</summary>
        private void UpdateJalon7(GameTime gameTime, Player player)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            cameraTime += dt;
            if (alarmCooldown > 0f) alarmCooldown -= dt;
            KeyboardState keys = Keyboard.GetState();
            bool Pressed(Keys k) => keys.IsKeyDown(k) && prevKeys.IsKeyUp(k);
            Vector2 center = player.Hitbox.Center.ToVector2();

            // ---- Caméras à détection d'odeur ----
            bool nearBenne = false;
            foreach (var p in Props)
                if (p.Kind == "benne" &&
                    Vector2.Distance(p.Collider.Center.ToVector2(), center) < 118f)
                    nearBenne = true;
            bool tourPowerCut = Tour.IsTourRoom(Id) &&
                WorldState.OpenedGates.Contains("tour:generateur-sabote");
            foreach (var prop in Props)
            {
                if (prop.Kind != "camera" || prop.WorldId == null) continue;
                if (!cameras.TryGetValue(prop.WorldId, out var cam))
                    cam = (MathHelper.PiOver2, 0f, 0f);
                float phase = (prop.WorldId.GetHashCode() & 0xFF) / 255f * MathHelper.TwoPi;
                cam.angle = MathHelper.PiOver2 +
                    (float)Math.Sin(cameraTime * 0.7f + phase) * 0.85f;
                if (cam.disabled > 0f) cam.disabled -= dt;
                // Rot sur la caméra : brouillée 6 secondes
                Rectangle zone = prop.Collider; zone.Inflate(30, 46);
                foreach (var cloud in player.ActiveClouds)
                    if (cloud.IsActive && cloud.IsOffensive && cloud.Hitbox.Intersects(zone) &&
                        cam.disabled <= 0f && !tourPowerCut)
                    {
                        cam.disabled = 6f;
                        cam.alert = 0f;
                        ObjectiveToShow = "Caméra brouillée au rot ! 6 secondes de liberté.";
                    }
                Vector2 eye = new Vector2(prop.Collider.Center.X, prop.Position.Y + 34);
                Vector2 toPlayer = center - eye;
                float dist = toPlayer.Length();
                float diff = dist > 0
                    ? Math.Abs(MathHelper.WrapAngle(
                        (float)Math.Atan2(toPlayer.Y, toPlayer.X) - cam.angle))
                    : 9f;
                bool seen = cam.disabled <= 0f && !tourPowerCut && !player.IsAuraActive &&
                            !nearBenne && dist < 275f && diff < 0.40f;
                cam.alert = seen ? cam.alert + dt / 0.8f
                                 : Math.Max(0f, cam.alert - dt * 0.7f);
                if (cam.alert >= 1f)
                {
                    cam.alert = 0f;
                    if (alarmCooldown <= 0f)
                    {
                        alarmCooldown = 12f;
                        Enemies.Add(new GardeElite(Assets.CleanMan,
                            new Vector2(150, 140), Assets.GraphicsDevice));
                        Enemies.Add(new GardeElite(Assets.CleanMan,
                            new Vector2(600, 140), Assets.GraphicsDevice));
                        GameSounds.CleanManShoot?.Play(1f, 0.6f, 0f);
                        ObjectiveToShow = "ALARME ODEUR ! Les gardes d'élite arrivent ! Bennes ou Aura (G) !";
                    }
                }
                cameras[prop.WorldId] = cam;
            }

            // ---- Sabotage au rot / à la charge (bombe : UpdateJalon6) ----
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var prop = Props[i];
                if (prop.Kind != "cuve-sabotage" && prop.Kind != "generateur") continue;
                Rectangle zone = prop.Collider; zone.Inflate(18, 18);
                bool hit = player.IsCharging && zone.Intersects(player.Hitbox);
                if (!hit && prop.Kind == "cuve-sabotage")
                    foreach (var cloud in player.ActiveClouds)
                        if (cloud.IsActive && cloud.IsOffensive &&
                            cloud.Hitbox.Intersects(zone)) hit = true;
                if (hit) SabotageProp(prop);
                else if (prop.Kind == "generateur" && objectiveCooldown <= 0f &&
                         zone.Intersects(player.Hitbox))
                {
                    ObjectiveToShow = "Le générateur de la Tour. Une Bombe Camembert (B) ou une Charge (F) le saboterait.";
                    objectiveCooldown = 4f;
                }
            }

            // ---- Gardien de l'Aura vaincu : pouvoir au sol ----
            if (Id == "entrepot_aura" &&
                WorldState.DefeatedEnemies.Contains("entrepot_aura:gardien") &&
                Props.Exists(g => g.Kind == "combatgate"))
            {
                WorldState.OpenedGates.Add("entrepot:aura-combat");
                Props.RemoveAll(g => g.Kind == "combatgate");
                if (!WorldState.CollectedObjects.Contains("entrepot_aura:aura"))
                    Items.Add(new WorldItem(ItemType.AuraPower, Assets.Prop("aura"), null,
                        new Vector2(372, 230), "entrepot_aura:aura"));
                ObjectiveToShow = "Le gardien d'élite est vaincu ! Une odeur de benne concentrée flotte au sol...";
            }
            // ---- Gardiens d'ascenseur de la Tour vaincus ----
            foreach (var (roomId, gardien, gate) in new[]
            {
                ("tour1_ascenseur", "tour1_ascenseur:gardien", "tour1:ascenseur-combat"),
                ("tour2_ascenseur", "tour2_ascenseur:gardien", "tour2:ascenseur-combat"),
            })
            {
                if (Id == roomId && WorldState.DefeatedEnemies.Contains(gardien) &&
                    Props.Exists(g => g.Kind == "combatgate"))
                {
                    WorldState.OpenedGates.Add(gate);
                    Props.RemoveAll(g => g.Kind == "combatgate");
                    ObjectiveToShow = "Ascenseur nettoyé ! L'escalier vers l'étage suivant est libre.";
                }
            }
            // ---- Boss vaincus : grilles du trésor ----
            if (Id == "entrepot_boss" &&
                WorldState.DefeatedEnemies.Contains("entrepot:parfumgirl") &&
                Props.Exists(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate"))
            {
                WorldState.OpenedGates.Add("entrepot:grille-tresor");
                WorldState.OpenedGates.Add("entrepot:boss-combat");
                Props.RemoveAll(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate");
                ObjectiveToShow = "ParfumGirl est vaincue ! Le trésor et son badge sont au sud !";
            }
            if (Id == "tour4_boss" &&
                WorldState.DefeatedEnemies.Contains("tour:baron") &&
                Props.Exists(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate"))
            {
                WorldState.OpenedGates.Add("tour4:grille-tresor");
                WorldState.OpenedGates.Add("tour4:boss-combat");
                Props.RemoveAll(g => g.Kind == "bossgate" || g.Kind == "bosscombatgate");
                ObjectiveToShow = "LE BARON VON EAU-DE-COLOGNE EST VAINCU ! Le trésor du sommet est au sud !";
                Quests.MainStage = Math.Max(Quests.MainStage, 45);
            }
            // ---- Invocations des boss jalon 7 ----
            foreach (var e in Enemies)
            {
                if (e is ParfumGirlBoss pg && e.IsActive && pg.ConsumeSummon())
                {
                    Enemies.Add(new ParfumGirl(Assets.ParfumGirl, new Vector2(150, 140), Assets.GraphicsDevice));
                    Enemies.Add(new ParfumGirl(Assets.ParfumGirl, new Vector2(600, 140), Assets.GraphicsDevice));
                    ObjectiveToShow = "ParfumGirl appelle son Escadron Aérosol !";
                    break;
                }
                if (e is BaronVonEauDeCologne ba && e.IsActive && ba.ConsumeSummon())
                {
                    Enemies.Add(new DroneCamera(Assets.Mouche, new Vector2(150, 140), Assets.GraphicsDevice));
                    Enemies.Add(new DroneCamera(Assets.Mouche, new Vector2(600, 140), Assets.GraphicsDevice));
                    ObjectiveToShow = "Le Baron déploie ses drones caméras !";
                    break;
                }
            }
            // ---- Portes de boss à grande clé (donjons 5 et 6) ----
            for (int i = Props.Count - 1; i >= 0; i--)
            {
                var prop = Props[i];
                bool entrepotDoor = prop.Kind == "entrepotbigkeydoor";
                bool tourDoor = prop.Kind == "tourbigkeydoor";
                if (!entrepotDoor && !tourDoor) continue;
                Rectangle reach = prop.Collider; reach.Inflate(18, 18);
                if (!reach.Intersects(player.Hitbox)) continue;
                if (entrepotDoor && Entrepot.HasBigKey || tourDoor && Tour.HasBigKey)
                {
                    WorldState.OpenedGates.Add(prop.WorldId);
                    Props.RemoveAt(i);
                    GameSounds.GateOpen?.Play();
                    ObjectiveToShow = entrepotDoor
                        ? "La grande clé tourne... ParfumGirl t'attend !"
                        : "La grande clé de la Tour tourne... direction le sommet !";
                }
                else if (objectiveCooldown <= 0f)
                {
                    ObjectiveToShow = "Une serrure immense. Il faut la grande clé de ce donjon.";
                    objectiveCooldown = 4f;
                }
            }
            // ---- Indices : grilles bon / badge / sabotage / générateur ----
            if (objectiveCooldown <= 0f)
            {
                Rectangle touch = player.Hitbox; touch.Inflate(14, 14);
                foreach (var prop in Props)
                {
                    if (!touch.Intersects(prop.Collider)) continue;
                    if (prop.Kind == "citygate")
                    {
                        ObjectiveToShow = "Sortie arrière verrouillée. Un papier au sol du trésor, peut-être...";
                        objectiveCooldown = 4f;
                    }
                    else if (prop.Kind == "tourgrille")
                    {
                        ObjectiveToShow = "Grille de la Tour PurifyCorp. Il faut le badge de ParfumGirl (entrepôt).";
                        objectiveCooldown = 4f;
                    }
                    else if (prop.Kind == "sabotagegate")
                    {
                        ObjectiveToShow = "Grille scellée par les cuves. Sabote les 3 cuves de parfum de cette salle !";
                        objectiveCooldown = 4f;
                    }
                    else if (prop.Kind == "generateurgate")
                    {
                        ObjectiveToShow = "Archive scellée par le générateur. Sabote-le à l'ouest (bombe ou charge).";
                        objectiveCooldown = 4f;
                    }
                    break;
                }
            }
            // ---- Fin du jeu : statue du sommet [E] ----
            if (Pressed(Keys.E))
            {
                foreach (var prop in Props)
                {
                    if (prop.Kind != "fin") continue;
                    Rectangle reach = prop.Collider; reach.Inflate(36, 36);
                    if (!reach.Intersects(player.Hitbox)) continue;
                    endingOpen = true;
                    endingTimer = 0f;
                    WorldState.CollectedObjects.Add("fin:credits-vus");
                    Quests.MainStage = Math.Max(Quests.MainStage, 46);
                    GameSounds.PowerUnlock?.Play();
                    break;
                }
            }
        }

        /// <summary>Cônes des caméras d'odeur dessinés au sol : jaunes,
        /// rouges quand l'alerte monte, éteints si brouillées/Aura.</summary>
        private void DrawCameras(SpriteBatch sb)
        {
            foreach (var prop in Props)
            {
                if (prop.Kind != "camera" || prop.WorldId == null) continue;
                if (!cameras.TryGetValue(prop.WorldId, out var cam)) continue;
                bool off = cam.disabled > 0f ||
                    (Tour.IsTourRoom(Id) &&
                     WorldState.OpenedGates.Contains("tour:generateur-sabote"));
                Vector2 eye = new Vector2(prop.Collider.Center.X, prop.Position.Y + 34);
                if (!off)
                {
                    Color cone = Color.Lerp(new Color(245, 210, 90),
                        new Color(245, 70, 50), cam.alert);
                    for (int i = 1; i <= 11; i++)
                    {
                        float dist = i * 24f;
                        Vector2 p = eye + new Vector2(
                            (float)Math.Cos(cam.angle), (float)Math.Sin(cam.angle)) * dist;
                        int w = 14 + i * 11;
                        sb.Draw(Assets.Pixel,
                            new Rectangle((int)p.X - w / 2, (int)p.Y - 7, w, 14),
                            cone * (0.20f - i * 0.011f));
                    }
                    if (cam.alert > 0.05f)
                    {
                        sb.Draw(Assets.Pixel, new Rectangle((int)eye.X - 26, (int)eye.Y - 34, 52, 7),
                            Color.Black * 0.8f);
                        sb.Draw(Assets.Pixel,
                            new Rectangle((int)eye.X - 24, (int)eye.Y - 32,
                                (int)(48 * MathHelper.Clamp(cam.alert, 0f, 1f)), 3),
                            Color.Red);
                    }
                }
                sb.Draw(Assets.Pixel, new Rectangle((int)eye.X - 4, (int)eye.Y - 4, 8, 8),
                    off ? new Color(90, 90, 90) : Color.Red);
            }
        }

        /// <summary>Épilogue + crédits (jalon 7), retour libre ensuite.</summary>
        private void DrawEnding(SpriteBatch sb)
        {
            if (!endingOpen) return;
            sb.Draw(Assets.Pixel, new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight),
                Color.Black * 0.92f);
            string[] lines =
            {
                "FIN",
                "",
                "Le Baron Von Eau-de-Cologne a fui dans une benne,",
                "poursuivi par sa propre odeur de défaite.",
                "PurifyCorp est en faillite odorante : les caméras",
                "sentent le fromage, la Tour sert de fromagerie,",
                "et le village a retrouvé son équilibre naturel.",
                "",
                "StinkyMan, pro de la crasse, peut enfin dormir",
                "dans sa benne. Le ventre plein. Le rot libre.",
                "",
                "— CRÉDITS —",
                "StinkyMan : lui-même, en plus puant",
                "CleanMan, ParfumGirl, le Baron : les propres",
                "Gédéon, Bruno, Margot, Gaspard, Pierre,",
                "le Professeur Crasse, la concierge, la vendeuse",
                "Conception, code, musique sale : Muse & Michael",
                "",
                "[Entrée] Retour libre au centre-ville (100% : croûtes et secrets)",
            };
            float y = 34f;
            foreach (string line in lines)
            {
                Vector2 size = Assets.GameFont.MeasureString(line);
                Color col = line == "FIN" ? Color.Gold
                    : line.StartsWith("—") || line.StartsWith("[") ? Color.Gold
                    : Color.White;
                sb.DrawString(Assets.GameFont, line,
                    new Vector2(390 - size.X / 2f, y), col);
                y += line == "FIN" ? 34f : 21f;
            }
        }

        private void BreakCracked(Prop prop, string message)
        {
            if (prop.WorldId != null) WorldState.OpenedGates.Add(prop.WorldId);
            Props.RemoveAll(g => g.Kind == "cracked" && g.WorldId == prop.WorldId);
            GameSounds.GateOpen?.Play(1f, -0.5f, 0f);
            ObjectiveToShow = message;
        }

        private Rectangle? HazardRect()
        {
            if (Id == "egouts_fosse") return new Rectangle(300, 66, 90, 381);
            if (Id == "egouts_valves" &&
                !WorldState.OpenedGates.Contains("egouts:valve-courant"))
                return new Rectangle(33, 150, 714, 75);
            // Jalon 6 : fossés (grappin) et bassins d'acide (valves)
            if (Id == "decharge_grandecle") return new Rectangle(300, 66, 180, 381);
            if (Id == "decharge_fosse" || Id == "marais_1_1")
                return new Rectangle(33, 225, 714, 150);
            if (Id == "station_grandecle") return new Rectangle(300, 66, 120, 381);
            if (Id == "station_acide" &&
                !WorldState.OpenedGates.Contains("station:acide-bas"))
                return new Rectangle(33, 320, 714, 127);
            if (Id == "station_vannes" &&
                !WorldState.OpenedGates.Contains("station:vannes-bas"))
                return new Rectangle(33, 320, 714, 127);
            if (Id == "entrepot_grandecle") return new Rectangle(300, 66, 120, 381);
            if (Id == "entrepot_vannes" &&
                !WorldState.OpenedGates.Contains("entrepot:parfum-bas"))
                return new Rectangle(33, 320, 714, 127);
            if (Id == "tour2_galerie") return new Rectangle(33, 225, 714, 150);
            if (Id == "station_boss")
            {
                foreach (var e in Enemies)
                    if (e is HydreMousse hy && hy.IsActive && hy.AcidRising)
                        return new Rectangle(33, 360, 714, 87);
            }
            return null;
        }

        private void UpdateHazards(Player player)
        {
            var hazard = HazardRect();
            if (hazard == null) { lastSafePos = player.Position; lastSafeInit = true; return; }
            if (!lastSafeInit) { lastSafePos = player.Position; lastSafeInit = true; }
            if (!hazard.Value.Intersects(player.Hitbox))
            {
                lastSafePos = player.Position;
                return;
            }
            if (player.IsDashing || player.IsGrappling || player.IsCharging)
                return; // i-frames : dash, grappin ou charge franchissent
            player.TakeDamage(12, hazard.Value.Center.ToVector2());
            player.Position = lastSafePos;
            if (objectiveCooldown <= 0f)
            {
                ObjectiveToShow = Id == "egouts_fosse"
                    ? "De la javel ! Franchis-la au Pet Propulsif (Maj)."
                    : Id.StartsWith("station_") || Id.StartsWith("marais_")
                    ? "De l'acide ! Grappin (L) sur un poteau, dash (Maj), ou baisse le niveau à la vanne."
                    : Id.StartsWith("decharge_")
                    ? "Un fossé de ferraille ! Grappin (L) sur un poteau pourri."
                    : Id.StartsWith("entrepot_")
                    ? "Du parfum concentré ! Grappin (L), dash (Maj), ou baisse le niveau à la vanne."
                    : Id.StartsWith("tour")
                    ? "Du désinfectant ! Grappin (L) sur un poteau pourri."
                    : "Le courant t'emporte ! Dash par-dessus (Maj), puis la valve aux gants.";
                objectiveCooldown = 4f;
            }
        }

        private void DrawHazard(SpriteBatch sb)
        {
            var hazard = HazardRect();
            if (hazard == null) return;
            var r = hazard.Value;
            bool javel = Id == "egouts_fosse";
            bool acide = Id.StartsWith("station_") || Id.StartsWith("marais_");
            bool fosse = Id.StartsWith("decharge_") || Id.StartsWith("entrepot_") ||
                         Id.StartsWith("tour");
            sb.Draw(Assets.Pixel, r, javel ? new Color(120, 150, 40) * 0.55f
                : acide ? new Color(50, 170, 80) * 0.55f
                : fosse ? new Color(24, 20, 16) * 0.72f
                : new Color(40, 110, 130) * 0.55f);
            // Écume animée qui défile dans le sens du courant
            for (int i = 0; i < 26; i++)
            {
                float t = (hazardAnim * 90f + i * 53f) % (javel ? r.Height : r.Width);
                int x = javel ? r.X + 8 + (i * 37) % (r.Width - 24) : r.X + (int)t;
                int y = javel ? r.Y + (int)t : r.Y + 8 + (i * 29) % (r.Height - 20);
                sb.Draw(Assets.Pixel, new Rectangle(x, y, 16, 5),
                    (javel ? new Color(210, 240, 120) : new Color(170, 230, 240)) * 0.8f);
            }
        }

        private void DrawTravelMenu(SpriteBatch sb)
        {
            if (!travelMenuOpen) return;
            sb.Draw(Assets.Pixel, new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight),
                Color.Black * 0.72f);
            int rowH = Math.Min(40, 320 / Math.Max(1, travelOptions.Count));
            int bw = 420, bh = 92 + travelOptions.Count * rowH;
            int bx = (Game1.VirtualWidth - bw) / 2, by = (Game1.VirtualHeight - bh) / 2;
            sb.Draw(Assets.Pixel, new Rectangle(bx, by, bw, bh), Color.Gold);
            sb.Draw(Assets.Pixel, new Rectangle(bx + 3, by + 3, bw - 6, bh - 6),
                new Color(24, 32, 24));
            string title = "VOYAGE RAPIDE — PLAQUES D'ÉGOUT";
            Vector2 ts = Assets.GameFont.MeasureString(title);
            sb.DrawString(Assets.GameFont, title,
                new Vector2(390 - ts.X / 2f, by + 14), Color.Gold);
            for (int i = 0; i < travelOptions.Count; i++)
            {
                string label = FastTravel.Plaques[travelOptions[i]].label;
                bool sel = i == travelSelected;
                if (sel)
                    sb.Draw(Assets.Pixel, new Rectangle(bx + 24, by + 52 + i * rowH, bw - 48, rowH - 6),
                        new Color(58, 72, 58));
                sb.DrawString(Assets.GameFont, (sel ? "> " : "  ") + label,
                    new Vector2(bx + 40, by + 54 + i * rowH), sel ? Color.Gold : Color.White);
            }
            string hint = "Haut/Bas : choisir   Entrée : voyager   Échap : rester";
            Vector2 hs = Assets.GameFont.MeasureString(hint);
            sb.DrawString(Assets.GameFont, hint,
                new Vector2(390 - hs.X / 2f, by + bh - 30), Color.White * 0.75f);
        }

        // Cadre de murs peint, découpé exactement aux ouvertures de la pièce.
        // Même système partout : sol détaillé + objets + ce cadre.
        private void DrawWallSegment(SpriteBatch sb, Rectangle dest)
        {
            var src = new Rectangle(dest.X * 2, dest.Y * 2, dest.Width * 2, dest.Height * 2);
            sb.Draw(Assets.CadreMurs, dest, src, Color.White);
        }

        // Allée entre pièces : on prolonge le sol de la pièce dans
        // l'ouverture, assombri progressivement, jambages en brique peinte.
        private void DrawPassage(SpriteBatch sb, char side, int depth = 70)
        {
            int W = Game1.VirtualWidth, H = Game1.VirtualHeight;
            Texture2D floor = Assets.Background(Id);
            Rectangle dest;
            switch (side)
            {
                case 'E': dest = new Rectangle(W - 70, GapTop, 70, GapBottom - GapTop); break;
                case 'W': dest = new Rectangle(0, GapTop, 70, GapBottom - GapTop); break;
                case 'N': dest = new Rectangle(GapLeft, 0, GapRight - GapLeft, 70); break;
                default:  dest = new Rectangle(GapLeft, H - depth, GapRight - GapLeft, depth); break;
            }
            // Échantillon du sol juste avant l'ouverture, étiré dans l'allée
            Rectangle src;
            switch (side)
            {
                case 'E': src = new Rectangle((W - 130) * 2, GapTop * 2, 120, (GapBottom - GapTop) * 2); break;
                case 'W': src = new Rectangle(120, GapTop * 2, 120, (GapBottom - GapTop) * 2); break;
                case 'N': src = new Rectangle(GapLeft * 2, 160, (GapRight - GapLeft) * 2, 120); break;
                default:  src = new Rectangle(GapLeft * 2, 440, (GapRight - GapLeft) * 2, 120); break;
            }
            // Répété en tuiles sans étirement, même sol que l'écran suivant
            if (side == 'S' && depth > 70)
            {
                for (int y = dest.Top; y < dest.Bottom; y += 60)
                {
                    int h = Math.Min(60, dest.Bottom - y);
                    sb.Draw(floor, new Rectangle(dest.Left, y, dest.Width, h),
                        new Rectangle(src.Left, src.Top, src.Width, h * 2), Color.White);
                }
            }
            else sb.Draw(floor, dest, src, Color.White);
            // Assombrissement vers la sortie
            for (int i = 0; i < 6; i++)
            {
                float a = 0.12f + i * 0.11f;
                if (side == 'E' || side == 'W')
                {
                    int w = dest.Width / 6 + 1;
                    int x = side == 'E' ? dest.Left + i * w : dest.Right - (i + 1) * w;
                    sb.Draw(Assets.Pixel, new Rectangle(x, dest.Top, w, dest.Height), Color.Black * a);
                }
                else
                {
                    int h = dest.Height / 6 + 1;
                    int y = side == 'S' ? dest.Top + i * h : dest.Bottom - (i + 1) * h;
                    sb.Draw(Assets.Pixel, new Rectangle(dest.Left, y, dest.Width, h), Color.Black * a);
                }
            }
            // Jambages : tranches du cadre de murs peint
            if (side == 'E' || side == 'W')
            {
                DrawWallSegment(sb, new Rectangle(dest.Left, dest.Top - 10, dest.Width, 10));
                DrawWallSegment(sb, new Rectangle(dest.Left, dest.Bottom, dest.Width, 10));
            }
            else
            {
                DrawWallSegment(sb, new Rectangle(dest.Left - 10, dest.Top, 10, dest.Height));
                DrawWallSegment(sb, new Rectangle(dest.Right, dest.Top, 10, dest.Height));
            }
        }

        private void DrawWallFrame(SpriteBatch sb)
        {
            int W = Game1.VirtualWidth, H = Game1.VirtualHeight;
            if (Openings.Contains('N') || DoorNorth)
            {
                int gl = DoorNorth ? 365 : GapLeft, gr = DoorNorth ? 475 : GapRight;
                DrawWallSegment(sb, new Rectangle(0, 0, gl, NorthWallBottom));
                DrawWallSegment(sb, new Rectangle(gr, 0, W - gr, NorthWallBottom));
                if (!DoorNorth) DrawPassage(sb, 'N');
            }
            else DrawWallSegment(sb, new Rectangle(0, 0, W, NorthWallBottom));

            if (Openings.Contains('S') || DoorSouth)
            {
                int gl = DoorSouth ? 365 : GapLeft, gr = DoorSouth ? 475 : GapRight;
                DrawWallSegment(sb, new Rectangle(0, SouthWallTop, gl, H - SouthWallTop));
                DrawWallSegment(sb, new Rectangle(gr, SouthWallTop, W - gr, H - SouthWallTop));
                if (!DoorSouth) DrawPassage(sb, 'S');
            }
            else DrawWallSegment(sb, new Rectangle(0, SouthWallTop, W, H - SouthWallTop));

            if (Openings.Contains('W'))
            {
                DrawWallSegment(sb, new Rectangle(0, NorthWallBottom, SideWallWidth, GapTop - NorthWallBottom));
                DrawWallSegment(sb, new Rectangle(0, GapBottom, SideWallWidth, SouthWallTop - GapBottom));
                DrawPassage(sb, 'W');
            }
            else DrawWallSegment(sb, new Rectangle(0, NorthWallBottom, SideWallWidth, SouthWallTop - NorthWallBottom));

            if (Openings.Contains('E'))
            {
                DrawWallSegment(sb, new Rectangle(W - SideWallWidth, NorthWallBottom, SideWallWidth, GapTop - NorthWallBottom));
                DrawWallSegment(sb, new Rectangle(W - SideWallWidth, GapBottom, SideWallWidth, SouthWallTop - GapBottom));
                DrawPassage(sb, 'E');
            }
            else DrawWallSegment(sb, new Rectangle(W - SideWallWidth, NorthWallBottom, SideWallWidth, SouthWallTop - NorthWallBottom));

            sb.Draw(Assets.Pixel, new Rectangle(0, NorthWallBottom, W, 6), Color.Black * 0.35f);
        }

        private void DrawStairsMarker(SpriteBatch sb)
        {
            // (salle, côté) des escaliers/conduits du plan v3
            char side = '\0';
            if (Id == "fromagerie_1_0" || Id == "fromagerie_garde") side = 'N';
            else if (Id == "fromagerie_egouts" || Id == "fromagerie_atelier" ||
                     Id == "fromagerie_0_-1" || Id == "fromagerie_egoutnord") side = 'E';
            else if (Id == "fromagerie_antichambre") side = 'W';
            else if (Id == "fromagerie_egoutnord") side = 'S';
            if (side == '\0') return;
            // Marches : bandes de plus en plus sombres vers la sortie
            for (int i = 0; i < 5; i++)
            {
                var c = new Color(70, 62, 50) * (1f - i * 0.16f);
                Rectangle r;
                if (side == 'N') r = new Rectangle(GapLeft + 8, 62 - i * 13, GapRight - GapLeft - 16, 10);
                else if (side == 'E') r = new Rectangle(Game1.VirtualWidth - 66 + i * 13, GapTop + 12, 10, GapBottom - GapTop - 24);
                else r = new Rectangle(56 - i * 13, GapTop + 12, 10, GapBottom - GapTop - 24);
                sb.Draw(Assets.Pixel, r, c);
            }
        }

        private static readonly Point[] CrumbOffsets =
            { new Point(-12, -4), new Point(5, 3), new Point(14, -6), new Point(-4, 6),
              new Point(9, -2), new Point(-15, 2), new Point(1, -7) };
        // kind : 0 prop, 1 item, 2 ennemi, 3 pnj, 4 joueur (aucune closure par frame)
        private readonly List<(float depth, int kind, int index)> drawables =
            new List<(float, int, int)>();

        public void Draw(SpriteBatch spriteBatch, Player player)
        {
            // Fond pré-rendu : sol continu, murs avec coins, décals, miettes
            spriteBatch.Draw(Assets.Background(Id),
                new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight), Color.White);

            // Ruelle et fromagerie : le cadre de murs est dessiné par le code,
            // ouvertures exactement alignées sur les sorties. Aucun tunnel
            // dessiné par l'IA, aucun trou noir décalé.
            if (Id.StartsWith("ruelle") || Id.StartsWith("fromagerie") ||
                Id.StartsWith("egouts_") || Id.StartsWith("nord_") ||
                Id.StartsWith("decharge_") || Id.StartsWith("marais_") ||
                Id.StartsWith("station_") || Id.StartsWith("ville_") ||
                Id.StartsWith("entrepot_") || Id.StartsWith("tour"))
                DrawWallFrame(spriteBatch);
            DrawCameras(spriteBatch);
            DrawHazard(spriteBatch);


            // Escalier / conduit assumé (plan v3) : marches dessinées dans
            // l'ouverture pour montrer qu'on change d'étage ou de conduit,
            // jamais une porte ordinaire qui téléporte.
            DrawStairsMarker(spriteBatch);

            // Miettes de fromage : petits points jaunes en piste
            foreach (var crumb in Crumbs)
            {
                for (int i = 0; i < 7; i++)
                {
                    int cx = (int)crumb.X + CrumbOffsets[i].X;
                    int cy = (int)crumb.Y + CrumbOffsets[i].Y;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(cx, cy, 4, 3),
                        new Color(240, 200, 60));
                }
            }

            // Tout ce qui a une hauteur est trié par sa base :
            // le joueur passe devant ou derrière les objets selon sa position.
            // Plaques d'interrupteur au sol, sous les caisses, jamais flottantes
            if (Id == "fromagerie_-1_0" || Id == "fromagerie_carte")
            {
                var plates = Id == "fromagerie_carte"
                    ? new[] { new Rectangle(500, 350, 80, 44) }
                    : new[] { new Rectangle(170, 350, 70, 40), new Rectangle(540, 350, 70, 40) };
                foreach (var sw in plates)
                {
                    bool on = Props.Exists(p => p.Pushable && sw.Intersects(p.Collider));
                    int press = on ? 3 : 0;
                    spriteBatch.Draw(Assets.Prop("plaque-switch"),
                        new Rectangle(sw.X - 5, sw.Y - 18 + press, 80, 62),
                        on ? new Color(170, 255, 150) : Color.White);
                }
            }
            foreach (var prop in Props)
                if (prop.Kind == "plate")
                {
                    bool on = Props.Exists(bloc => bloc.Pushable &&
                        bloc.Collider.Intersects(prop.Collider));
                    spriteBatch.Draw(prop.Texture,
                        new Rectangle((int)prop.Position.X, (int)prop.Position.Y,
                            prop.Width, prop.Height),
                        on ? new Color(170, 255, 150) : Color.White);
                }
            drawables.Clear();
            for (int i = 0; i < Props.Count; i++)
                if (Props[i].Kind != "plate")
                    drawables.Add((Props[i].BaseY, 0, i));
            for (int i = 0; i < Items.Count; i++)
                if (Items[i].Type != ItemType.LegendaryCheese)
                    drawables.Add((Items[i].Hitbox.Bottom, 1, i));
            for (int i = 0; i < Enemies.Count; i++)
                drawables.Add((Enemies[i].Hitbox.Bottom, 2, i));
            var npcs = Npcs;
            for (int i = 0; i < npcs.Count; i++)
                drawables.Add((npcs[i].BaseY, 3, i));
            drawables.Add((player.Hitbox.Bottom, 4, 0));
            drawables.Sort((a, b) => a.depth.CompareTo(b.depth));
            foreach (var d in drawables)
            {
                switch (d.kind)
                {
                    case 0: Props[d.index].Draw(spriteBatch); break;
                    case 1: Items[d.index].Draw(spriteBatch); break;
                    case 2:
                        DrawContactShadow(spriteBatch, Enemies[d.index].Hitbox.Center.X,
                            Enemies[d.index].Hitbox.Bottom, 20);
                        Enemies[d.index].Draw(spriteBatch);
                        break;
                    case 3: npcs[d.index].Draw(spriteBatch); break;
                    default:
                        if (player.IsActive)
                            DrawContactShadow(spriteBatch, player.Hitbox.Center.X,
                                player.Hitbox.Bottom, 17);
                        player.Draw(spriteBatch);
                        break;
                }
            }

            foreach (var e in Enemies)
            {
                if (e is RoiRatGouttiere roi && roi.IsActive)
                {
                    int bw = 420;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(180, 42, bw, 20), Color.Black);
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(182, 44,
                        (int)((bw - 4) * MathHelper.Clamp(roi.Health / (float)RoiRatGouttiere.MaxHealth, 0f, 1f)), 16),
                        roi.Phase == 3 ? Color.OrangeRed : Color.Red);
                    string label = "ROI RAT-GOUTTIERE — phase " + roi.Phase + "/3";
                    Vector2 ls = Assets.GameFont.MeasureString(label);
                    spriteBatch.DrawString(Assets.GameFont, label,
                        new Vector2(390 - ls.X / 2f, 66), Color.Red);
                }
                if (e is BossVacuum boss && boss.IsActive)
                {
                    int bw = 420;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(180, 42, bw, 20), Color.Black);
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(182, 44,
                        (int)((bw - 4) * MathHelper.Clamp(boss.Health / 420f, 0f, 1f)), 16), Color.Red);
                    string label = "ASPIRATEUR GEANT";
                    Vector2 ls = Assets.GameFont.MeasureString(label);
                    spriteBatch.DrawString(Assets.GameFont, label,
                        new Vector2(390 - ls.X / 2f, 66), Color.Red);
                }
            }
            foreach (var bomb in bombs)
            {
                int size = bomb.fuse < 0.4f && (int)(bomb.fuse * 18) % 2 == 0 ? 44 : 36;
                spriteBatch.Draw(Assets.Prop("bombe-camembert"),
                    new Rectangle((int)bomb.pos.X - size / 2, (int)bomb.pos.Y - size / 2, size, size),
                    Color.White);
            }
            foreach (var e in Enemies)
            {
                if (e is CompactorX cx && cx.IsActive)
                {
                    int bw = 420;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(180, 42, bw, 20), Color.Black);
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(182, 44,
                        (int)((bw - 4) * MathHelper.Clamp(cx.Health / (float)CompactorX.MaxHealth, 0f, 1f)), 16),
                        cx.Phase == 3 ? Color.OrangeRed : Color.Red);
                    string label = "ECRASEUR COMPACTOR-X — phase " + cx.Phase + "/3";
                    Vector2 ls = Assets.GameFont.MeasureString(label);
                    spriteBatch.DrawString(Assets.GameFont, label,
                        new Vector2(390 - ls.X / 2f, 66), Color.Red);
                }
                if (e is HydreMousse hy && hy.IsActive)
                {
                    int bw = 420;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(180, 42, bw, 20), Color.Black);
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(182, 44,
                        (int)((bw - 4) * MathHelper.Clamp(hy.Health / (float)HydreMousse.MaxHealth, 0f, 1f)), 16),
                        hy.Phase == 3 ? Color.OrangeRed : Color.LightGreen);
                    string label = "HYDRE DE MOUSSE DETERGENTE — phase " + hy.Phase + "/3";
                    Vector2 ls = Assets.GameFont.MeasureString(label);
                    spriteBatch.DrawString(Assets.GameFont, label,
                        new Vector2(390 - ls.X / 2f, 66), Color.LightGreen);
                }
            }
            foreach (var e in Enemies)
            {
                if (e is ParfumGirlBoss pg && pg.IsActive)
                {
                    int bw = 420;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(180, 42, bw, 20), Color.Black);
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(182, 44,
                        (int)((bw - 4) * MathHelper.Clamp(pg.Health / (float)ParfumGirlBoss.MaxHealth, 0f, 1f)), 16),
                        pg.Phase == 3 ? Color.Magenta : Color.HotPink);
                    string label = "PARFUMGIRL & ESCADRON AEROSOL — phase " + pg.Phase + "/3";
                    Vector2 ls = Assets.GameFont.MeasureString(label);
                    spriteBatch.DrawString(Assets.GameFont, label,
                        new Vector2(390 - ls.X / 2f, 66), Color.HotPink);
                }
                if (e is BaronVonEauDeCologne ba && ba.IsActive)
                {
                    int bw = 460;
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(160, 42, bw, 20), Color.Black);
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(162, 44,
                        (int)((bw - 4) * MathHelper.Clamp(ba.Health / (float)BaronVonEauDeCologne.MaxHealth, 0f, 1f)), 16),
                        ba.Phase == 3 ? Color.OrangeRed : Color.Gold);
                    string label = "BARON VON EAU-DE-COLOGNE — phase " + ba.Phase + "/3";
                    Vector2 ls = Assets.GameFont.MeasureString(label);
                    spriteBatch.DrawString(Assets.GameFont, label,
                        new Vector2(390 - ls.X / 2f, 66), Color.Gold);
                }
            }
            cutscene.Draw(spriteBatch);
            intro.Draw(spriteBatch, player);
            // Indicateur de dialogue au-dessus du PNJ proche
            if (!npcDialogue.IsActive && !shop.IsOpen)
            {
                foreach (var npc in Npcs)
                {
                    if (Vector2.Distance(player.Position, npc.Position) < 78f)
                    {
                        string label = "[E] " + npc.Name;
                        Vector2 size = Assets.GameFont.MeasureString(label);
                        float lx = npc.Position.X + 30 - size.X / 2f;
                        float ly = npc.Position.Y - 26;
                        spriteBatch.Draw(Assets.Pixel, new Rectangle((int)lx - 6, (int)ly - 3, (int)size.X + 12, (int)size.Y + 6), Color.Black * 0.75f);
                        spriteBatch.DrawString(Assets.GameFont, label, new Vector2(lx, ly), Color.Gold);
                    }
                }
            }
            npcDialogue.Draw(spriteBatch);
            shop.Draw(spriteBatch, player);
            DrawTravelMenu(spriteBatch);
            DrawEnding(spriteBatch);
        }

        private void DrawContactShadow(SpriteBatch spriteBatch, float cx, float baseY, int radiusX)
        {
            spriteBatch.Draw(Assets.Shadow,
                new Rectangle((int)(cx - radiusX * 1.25f), (int)(baseY - radiusX * 0.42f),
                    (int)(radiusX * 2.5f), (int)(radiusX * 0.84f)),
                Color.Black * 0.34f);
            spriteBatch.Draw(Assets.Shadow,
                new Rectangle((int)(cx - radiusX), (int)(baseY - radiusX * 0.30f),
                    radiusX * 2, (int)(radiusX * 0.60f)),
                Color.Black * 0.62f);
            spriteBatch.Draw(Assets.Shadow,
                new Rectangle((int)(cx - radiusX * 0.8f), (int)(baseY - radiusX * 0.18f),
                    (int)(radiusX * 1.6f), (int)(radiusX * 0.36f)),
                Color.Black * 0.85f);
        }
    }
}
