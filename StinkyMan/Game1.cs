using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.UI;
using StinkyMan.World;
using StinkyMan.Tools;

namespace StinkyMan
{
    public enum GameState { Title, Playing, Paused }

    public class Game1 : Game
    {
        // Résolution virtuelle du jeu : tout est dessiné dans cet espace,
        // puis mis à l'échelle de l'écran par GetScaleMatrix().
        public const int VirtualWidth = 780;
        public const int VirtualHeight = 480;

        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        private GameState state = GameState.Title;
        private TitleScreen titleScreen = new TitleScreen();
        private PauseMenu pauseMenu = new PauseMenu();

        private Player player;
        private Room currentRoom;
        private Hud hud;
        private GameOverScreen gameOverScreen;
        private KeyboardState prevKeys;
#if DEBUG
        private bool debugOverlay = false;
#endif
        private readonly ZoneEditor zoneEditor = new ZoneEditor();
        private float idleCommentTimer = 25f;
        // Jalon 8 : fanfare d'item (jeu figé) + succès déjà annoncés
        private string fanfareTitle = null;
        private Microsoft.Xna.Framework.Graphics.Texture2D fanfareTexture = null;
        private float fanfareTimer = 0f;
        private readonly System.Collections.Generic.HashSet<string> announcedAchievements =
            new System.Collections.Generic.HashSet<string>();
        private readonly System.Random commentRng = new System.Random();
        // Pensées de StinkyMan : étape suivie, pensée en attente (délai
        // pour laisser passer dialogue/fanfare/bannière d'abord)
        private int lastStage = -1;
        private string pendingThought = null;
        private float pendingThoughtTimer = 0f;

        public static readonly string StartRoomId = "ruelle_-1_0";
        private static readonly Vector2 StartPlayerPosition = new Vector2(92, 168);

        public Game1()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            _graphics.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
            _graphics.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height - 1;
            _graphics.IsFullScreen = false;
            Window.IsBorderless = true;
        }

        protected override void Initialize()
        {
            Window.Position = Point.Zero;
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            Assets.Load(Content, GraphicsDevice);
            gameOverScreen = new GameOverScreen(GraphicsDevice, Assets.GameFont);
        }

        private void StartNewGame()
        {
            currentRoom?.DisposeLoopingAudio();
            WorldState.Reset();
            Quests.Reset(); Dungeon.Reset(); Egouts.Reset(); FastTravel.Reset(); Decharge.Reset(); Station.Reset(); Entrepot.Reset(); Tour.Reset(); Equipment.Reset();
            Villagers.Reset();
            currentRoom = new Room(StartRoomId);
            Dungeon.CurrentRoom = StartRoomId;
            player = new Player(Assets.StinkyMan, StartPlayerPosition, GraphicsDevice, Assets.BurpSound);
            hud = new Hud(GraphicsDevice, Assets.GameFont);
            announcedAchievements.Clear();
            lastStage = Quests.MainStage; // l'intro parle déjà, pas de pensée en double
            pendingThought = null;
            state = GameState.Playing;
        }

        private void ContinueGame()
        {
            player = new Player(Assets.StinkyMan, StartPlayerPosition, GraphicsDevice, Assets.BurpSound);
            hud = new Hud(GraphicsDevice, Assets.GameFont);
            var loaded = SaveGame.Load(player);
            if (loaded == null) { StartNewGame(); return; }
            currentRoom?.DisposeLoopingAudio();
            Villagers.Reset();
            player.Position = loaded.Value.position;
            currentRoom = new Room(loaded.Value.roomId);
            EnsureSafeSpawn();
            Dungeon.CurrentRoom = currentRoom.Id;
            if (Dungeon.IsDungeonRoom(currentRoom.Id)) Dungeon.Visited.Add(currentRoom.Id);
            if (Egouts.IsEgoutsRoom(currentRoom.Id)) Egouts.Visited.Add(currentRoom.Id);
            if (Decharge.IsDechargeRoom(currentRoom.Id)) Decharge.Visited.Add(currentRoom.Id);
            if (Station.IsStationRoom(currentRoom.Id)) Station.Visited.Add(currentRoom.Id);
            if (Entrepot.IsEntrepotRoom(currentRoom.Id)) Entrepot.Visited.Add(currentRoom.Id);
            if (Tour.IsTourRoom(currentRoom.Id)) Tour.Visited.Add(currentRoom.Id);
            announcedAchievements.Clear();
            foreach (var ach in Completion.Achievements(player))
                if (ach.unlocked) announcedAchievements.Add(ach.id);
            // Reprise : StinkyMan se rappelle quoi faire, en pensée
            lastStage = Quests.MainStage;
            pendingThought = GameText.StageThought(Quests.MainStage);
            pendingThoughtTimer = 1.5f;
            state = GameState.Playing;
        }

        private void ToggleFullscreen()
        {
            _graphics.IsFullScreen = !_graphics.IsFullScreen;
            Window.IsBorderless = !_graphics.IsFullScreen;
            _graphics.ApplyChanges();
            titleScreen.IsFullscreen = _graphics.IsFullScreen;
        }

        public static Matrix ScaleMatrix { get; private set; } = Matrix.Identity;

        private Matrix GetScaleMatrix()
        {
            ScaleMatrix = Matrix.CreateScale((float)GraphicsDevice.Viewport.Width / VirtualWidth, (float)GraphicsDevice.Viewport.Height / VirtualHeight, 1f);
            return ScaleMatrix;
        }

        protected override void Update(GameTime gameTime)
        {
            KeyboardState keys = Keyboard.GetState();
            MusicPlayer.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
#if DEBUG
            // F1/F2 : outils de développement, absents de la Release testeur
            if (keys.IsKeyDown(Keys.F1) && prevKeys.IsKeyUp(Keys.F1)) debugOverlay = !debugOverlay;
            if (keys.IsKeyDown(Keys.F2) && prevKeys.IsKeyUp(Keys.F2) && state == GameState.Playing) zoneEditor.Toggle();
            // F9 : capture de bug sans quitter la partie (image + note)
            if (keys.IsKeyDown(Keys.F9) && prevKeys.IsKeyUp(Keys.F9)) pendingBugCapture = true;
#endif

            if (state == GameState.Title)
            {
                MusicPlayer.Play("ruelle");
                switch (titleScreen.Update(gameTime, GetScaleMatrix()))
                {
                    case TitleScreen.Action.NewGame: StartNewGame(); break;
                    case TitleScreen.Action.Continue: ContinueGame(); break;
                    case TitleScreen.Action.ToggleFullscreen: ToggleFullscreen(); break;
                    case TitleScreen.Action.Quit: Exit(); break;
                }
            }
            else if (state == GameState.Paused)
            {
                switch (pauseMenu.Update(gameTime, GetScaleMatrix(), player))
                {
                    case PauseMenu.Action.Resume:
                        // Un clic droit/molette fait dans le menu ne doit
                        // pas utiliser/changer l'outil actif à la reprise
                        player.SyncInputState();
                        state = GameState.Playing;
                        break;
                    case PauseMenu.Action.Save:
                        SaveGame.Save(currentRoom.Id, player);
                        pauseMenu.NotifySaved();
                        break;
                    case PauseMenu.Action.QuitGame: Exit(); break;
                    case PauseMenu.Action.TitleScreen:
                        currentRoom?.StopLoopingAudio();
                        titleScreen.Reset();
                        state = GameState.Title;
                        break;
                }
            }
            else if (state == GameState.Playing)
            {
                if (keys.IsKeyDown(Keys.Escape) && prevKeys.IsKeyUp(Keys.Escape))
                {
                    currentRoom?.StopLoopingAudio();
                    pauseMenu.Reset();
                    state = GameState.Paused;
                    prevKeys = keys;
                    return;
                }

                if (player.StinkMeter <= 0)
                {
                    currentRoom?.StopLoopingAudio();
                    if (gameOverScreen.Update(gameTime)) StartNewGame();
                    prevKeys = keys;
                    return;
                }

#if DEBUG
                if (zoneEditor.IsActive)
                {
                    zoneEditor.Update(currentRoom, GetScaleMatrix());
                    prevKeys = keys;
                    base.Update(gameTime);
                    return;
                }
#endif
                // Fanfare d'item : jeu figé, pose héroïque, [E]/Entrée passe
                if (fanfareTimer > 0f)
                {
                    fanfareTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                    bool skip = (keys.IsKeyDown(Keys.E) && prevKeys.IsKeyUp(Keys.E)) ||
                                (keys.IsKeyDown(Keys.Enter) && prevKeys.IsKeyUp(Keys.Enter));
                    if (skip && fanfareTimer < 1.4f) fanfareTimer = 0f;
                    prevKeys = keys;
                    base.Update(gameTime);
                    return;
                }
                if (!currentRoom.IsUiOrCutsceneBusy)
                    Villagers.Update(gameTime, currentRoom.Id, player.Hitbox);
                currentRoom.Update(gameTime, player);
                hud.Update(gameTime, player);

                if (currentRoom.FanfareTitle != null)
                {
                    fanfareTitle = currentRoom.FanfareTitle;
                    fanfareTexture = currentRoom.FanfareTexture;
                    fanfareTimer = 1.8f;
                    currentRoom.StopLoopingAudio();
                    currentRoom.ClearFanfare();
                    SaveGame.Save(currentRoom.Id, player); // autosave item majeur
                }
                // Succès nouvellement débloqués : bannière dorée
                foreach (var ach in Completion.Achievements(player))
                    if (ach.unlocked && announcedAchievements.Add(ach.id))
                        hud.EnqueueBanner("SUCCÈS : " + ach.label + "  (" +
                            Completion.Percent(player) + " %)", Color.Gold);

                // Musique partout, un thème par biome
                string id = currentRoom.Id;
                MusicPlayer.Play(id.Contains("_boss") ? "boss"
                    : id.StartsWith("ruelle_") ? "ruelle"
                    : id.StartsWith("fromagerie_") || id == "cour_usine" ? "fromagerie"
                    : id.StartsWith("egouts_") ? "egouts"
                    : id.StartsWith("nord_") ? "nord"
                    : id.StartsWith("decharge_") ? "decharge"
                    : id.StartsWith("station_") ? "station"
                    : id.StartsWith("marais_") ? "marais"
                    : id.StartsWith("ville_") ? "ville"
                    : id.StartsWith("entrepot_") ? "usine"
                    : id.StartsWith("tour") ? "tour"
                    : id.StartsWith("village_") ? "village" : "route");

                // Répliques aléatoires de StinkyMan
                idleCommentTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                if (idleCommentTimer <= 0f && pendingThought == null && !hud.BubbleBusy)
                {
                    idleCommentTimer = 28f + (float)commentRng.NextDouble() * 25f;
                    var lines = new System.Collections.Generic.List<string>(GameText.IdleComments);
                    if (player.HasBadBreath) lines.AddRange(GameText.BurpComments);
                    hud.ShowComment(lines[commentRng.Next(lines.Count)]);
                }

                if (currentRoom.ObjectiveToShow != null)
                {
                    hud.ShowObjective(currentRoom.ObjectiveToShow);
                    currentRoom.ClearObjective();
                }
                if (currentRoom.ThoughtToShow != null)
                {
                    hud.ShowThought(currentRoom.ThoughtToShow);
                    currentRoom.ClearThought();
                }

                // Étape de quête changée : StinkyMan pense à voix haute
                // ce qu'il doit faire (remplace le suivi HUD retiré)
                if (Quests.MainStage != lastStage)
                {
                    if (lastStage >= 0)
                    {
                        pendingThought = GameText.StageThought(Quests.MainStage);
                        pendingThoughtTimer = 2.2f;
                    }
                    lastStage = Quests.MainStage;
                }
                if (pendingThought != null)
                {
                    pendingThoughtTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
                    if (pendingThoughtTimer <= 0f)
                    {
                        hud.ShowThought(pendingThought);
                        pendingThought = null;
                    }
                }

                if (currentRoom.NextRoomToLoad != null)
                {
                    currentRoom.DisposeLoopingAudio();
                    player.ExternalPull = Vector2.Zero;
                    player.Position = currentRoom.NextPlayerSpawn;
                    currentRoom = new Room(currentRoom.NextRoomToLoad);
                    EnsureSafeSpawn();
                    Dungeon.CurrentRoom = currentRoom.Id;
                    if (Dungeon.IsDungeonRoom(currentRoom.Id)) Dungeon.Visited.Add(currentRoom.Id);
                    if (Egouts.IsEgoutsRoom(currentRoom.Id)) Egouts.Visited.Add(currentRoom.Id);
            if (Decharge.IsDechargeRoom(currentRoom.Id)) Decharge.Visited.Add(currentRoom.Id);
            if (Station.IsStationRoom(currentRoom.Id)) Station.Visited.Add(currentRoom.Id);
            if (Entrepot.IsEntrepotRoom(currentRoom.Id)) Entrepot.Visited.Add(currentRoom.Id);
            if (Tour.IsTourRoom(currentRoom.Id)) Tour.Visited.Add(currentRoom.Id);

                    // Sortie du donjon : la quête principale reprend vers l'est
                    if (currentRoom.Id == "cour_usine" && Quests.MainStage == 16)
                        Quests.MainStage = 1;
                    // Commentaire de première visite + objectif village
                    if (currentRoom.Id.StartsWith("village_") && Quests.MainStage == 1)
                        Quests.MainStage = 2;
                    if (currentRoom.Id == "decharge_entree" && Quests.MainStage == 28)
                        Quests.MainStage = 29;
                    if (currentRoom.Id == "entrepot_entree" && Quests.MainStage == 37)
                        Quests.MainStage = 38;
                    if (currentRoom.Id == "tour1_entree" && Quests.MainStage == 41)
                        Quests.MainStage = 42;
                    if (currentRoom.Id == "tour2_entree" && Quests.MainStage == 42)
                        Quests.MainStage = 43;

                    // Pensée contextuelle de salle clé : une fois, sauf
                    // l'atelier tant que le Rat Alpha vit sans gants
                    string contextThought = GameText.ContextThought(currentRoom.Id);
                    bool atelierRepeat = currentRoom.Id == "fromagerie_atelier"
                        && !(Dungeon.HasGloves && Equipment.GlovesEquipped)
                        && !WorldState.DefeatedEnemies.Contains("atelier:alpha");
                    string thoughtId = "pensee:" + currentRoom.Id;
                    if (contextThought != null &&
                        (atelierRepeat || !WorldState.CollectedObjects.Contains(thoughtId)))
                    {
                        WorldState.CollectedObjects.Add(thoughtId);
                        hud.ShowThought(contextThought);
                    }
                    else
                    {
                        string commentId = "comment:" + currentRoom.Id;
                        string comment = GameText.ZoneComment(currentRoom.Id);
                        if (comment != null && !WorldState.CollectedObjects.Contains(commentId))
                        {
                            WorldState.CollectedObjects.Add(commentId);
                            hud.ShowComment(comment);
                            if (currentRoom.Id == "route_0_0")
                                hud.ShowObjective(GameText.ObjectiveVillage);
                        }
                    }
                }
            }

            prevKeys = keys;
            base.Update(gameTime);
        }

        /// <summary>Pose héroïque : voile sombre, rayons dorés tournants,
        /// StinkyMan de face en grand, item au-dessus de la tête, titre.</summary>
        private void DrawFanfare()
        {
            float t = 1.8f - fanfareTimer;
            _spriteBatch.Draw(Assets.Pixel, new Rectangle(0, 0, VirtualWidth, VirtualHeight),
                Color.Black * 0.62f);
            var center = new Vector2(VirtualWidth / 2f, 248);
            for (int i = 0; i < 12; i++)
            {
                float angle = i * MathHelper.Pi / 6f + t * 0.35f;
                _spriteBatch.Draw(Assets.Pixel, center, null, Color.Gold * 0.16f,
                    angle, new Vector2(0, 0.5f), new Vector2(320, 26),
                    Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
            }
            // Ombre au sol + héros de face (première frame de la feuille)
            _spriteBatch.Draw(Assets.Pixel, new Rectangle((int)center.X - 70, 338, 140, 16),
                Color.Black * 0.5f);
            var sheet = Assets.StinkyMan;
            int fw = sheet.Width / 4, fh = sheet.Height / 4;
            float heroScale = 150f / fw;
            _spriteBatch.Draw(sheet,
                new Vector2(center.X - 75, 340 - fh * heroScale),
                new Rectangle(0, 0, fw, fh), Color.White, 0f, Vector2.Zero,
                heroScale, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
            if (fanfareTexture != null)
            {
                float bob = (float)System.Math.Sin(t * 5.0) * 5f;
                int iw = 76, ih = (int)(76f * fanfareTexture.Height / fanfareTexture.Width);
                _spriteBatch.Draw(fanfareTexture,
                    new Rectangle((int)center.X - iw / 2, (int)(118 + bob), iw, ih),
                    Color.White);
            }
            string wrapped = TextHelper.Wrap(Assets.GameFont, fanfareTitle ?? "", 520);
            Vector2 size = Assets.GameFont.MeasureString(wrapped);
            int bw = (int)size.X + 40, bh = (int)size.Y + 34;
            int bx = (VirtualWidth - bw) / 2, by = VirtualHeight - bh - 22;
            _spriteBatch.Draw(Assets.Pixel, new Rectangle(bx, by, bw, bh), Color.Gold);
            _spriteBatch.Draw(Assets.Pixel, new Rectangle(bx + 3, by + 3, bw - 6, bh - 6),
                new Color(20, 35, 20));
            _spriteBatch.DrawString(Assets.GameFont, wrapped,
                new Vector2(bx + (bw - size.X) / 2f, by + 8), Color.Gold);
            string hint = "[E]";
            Vector2 hs = Assets.GameFont.MeasureString(hint);
            _spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(bx + (bw - hs.X) / 2f, by + bh - 24), Color.White * 0.75f);
        }

#if DEBUG
        private void DrawDebugOverlay()
        {
            foreach (var c in currentRoom.Colliders())
                _spriteBatch.Draw(Assets.Pixel, c, Color.Lime * 0.25f);
            foreach (var e in currentRoom.Exits)
                _spriteBatch.Draw(Assets.Pixel, e.Trigger, Color.Cyan * 0.45f);
            _spriteBatch.Draw(Assets.Pixel, player.Hitbox, Color.Red * 0.6f);
            _spriteBatch.DrawString(Assets.GameFont,
                $"{currentRoom.Id}  ({(int)player.Position.X},{(int)player.Position.Y})",
                new Vector2(8, 452), Color.Yellow);
        }

        private bool pendingBugCapture;

        /// <summary>F9 : enregistre l'écran du jeu et le contexte dans Bugs/.</summary>
        private void SaveBugCapture()
        {
            try
            {
                string dir = System.IO.Path.Combine(AppContext.BaseDirectory, "Bugs");
                System.IO.Directory.CreateDirectory(dir);
                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                int w = GraphicsDevice.PresentationParameters.BackBufferWidth;
                int h = GraphicsDevice.PresentationParameters.BackBufferHeight;
                var data = new Color[w * h];
                GraphicsDevice.GetBackBufferData(data);
                using (var tex = new Texture2D(GraphicsDevice, w, h))
                {
                    tex.SetData(data);
                    using var fs = System.IO.File.Create(System.IO.Path.Combine(dir, $"bug-{stamp}.png"));
                    tex.SaveAsPng(fs, w, h);
                }
                string note = $"Salle : {currentRoom.Id}\nJoueur : {(int)player.Position.X},{(int)player.Position.Y}\n" +
                    $"Quête étape : {Quests.MainStage}\nPuanteur : {player.StinkMeter}/{player.MaxStink}\n" +
                    $"Heure : {DateTime.Now:yyyy-MM-dd HH:mm:ss}\n";
                System.IO.File.WriteAllText(System.IO.Path.Combine(dir, $"bug-{stamp}.txt"), note);
                hud.EnqueueBanner("Capture de bug enregistrée (F9)", Color.LimeGreen);
            }
            catch { hud.EnqueueBanner("Capture de bug impossible", Color.Red); }
        }
#endif

        /// <summary>Filet de sécurité : jamais naître dans un mur/obstacle.</summary>
        private void EnsureSafeSpawn()
        {
            var cols = currentRoom.Colliders();
            if (!RoomHelper.IsBlocked(player.Hitbox, cols)) return;
            Vector2 origin = player.Position;
            for (int r = 12; r <= 180; r += 12)
                for (int a = 0; a < 16; a++)
                {
                    double ang = a * System.Math.PI / 8;
                    player.Position = origin + new Vector2(
                        (float)(System.Math.Cos(ang) * r), (float)(System.Math.Sin(ang) * r));
                    if (!RoomHelper.IsBlocked(player.Hitbox, cols)) return;
                }
            player.Position = new Vector2(358, 232);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: GetScaleMatrix());

            if (state == GameState.Title)
            {
                titleScreen.Draw(_spriteBatch);
            }
            else
            {
                currentRoom.Draw(_spriteBatch, player);
                hud.Draw(_spriteBatch, player);
                if (player.StinkMeter <= 0) gameOverScreen.Draw(_spriteBatch);
                if (state == GameState.Paused) pauseMenu.Draw(_spriteBatch, player);
#if DEBUG
                if (debugOverlay) DrawDebugOverlay();
                if (zoneEditor.IsActive) zoneEditor.Draw(_spriteBatch, currentRoom);
#endif
                if (fanfareTimer > 0f) DrawFanfare();
            }

            _spriteBatch.End();
#if DEBUG
            if (pendingBugCapture) { pendingBugCapture = false; SaveBugCapture(); }
#endif
            base.Draw(gameTime);
        }
    }
}