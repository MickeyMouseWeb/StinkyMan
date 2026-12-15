using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.World;

namespace StinkyMan.UI
{
    /// <summary>
    /// Menu pause façon Zelda : plein écran, onglets Inventaire / Système.
    /// Inventaire : grille d'objets avec curseur et description.
    /// Système : reprendre, sauvegarder, langue, écran titre.
    /// Échap ferme, Q/E ou gauche/droite changent d'onglet.
    /// </summary>
    public class PauseMenu
    {
        public enum Action { None, Resume, Save, TitleScreen, QuitGame }

        private int tab = 0; // 0 inventaire, 1 système
        private int cursorX = 0, cursorY = 0;
        private int systemSelected = 0;
        private float savedFlash = 0f;
        private KeyboardState prevKeys;
        private MouseState prevMouse;
        private bool escapeReleased = false;

        // Jalon 8 : 8x4 = 32 cases. L'ancien 5x3 = 15 débordait dès le
        // donjon 3 (jusqu'à 29 objets en fin de jeu, invisibles).
        private const int Cols = 8, Rows = 4;
        private const int Slot = 54, Gap = 8;
        private static int GridX => (Game1.VirtualWidth - (Cols * Slot + (Cols - 1) * Gap)) / 2;
        private const int GridY = 116;

        public void Reset()
        {
            tab = 0;
            cursorX = 0; cursorY = 0;
            systemSelected = 0;
            savedFlash = 0f;
            prevKeys = Keyboard.GetState();
            prevMouse = Mouse.GetState();
            escapeReleased = !prevKeys.IsKeyDown(Keys.Escape);
        }

        public void NotifySaved() => savedFlash = 1.6f;

        public Action Update(GameTime gameTime, Matrix scaleMatrix)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (savedFlash > 0f) savedFlash -= dt;

            KeyboardState keys = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            KeyboardState prevK = prevKeys;
            MouseState prevM = prevMouse;
            // Etat mis a jour tot : un clic ou une touche ne se redeclenche jamais
            prevKeys = keys;
            prevMouse = mouse;

            bool Down(Keys k) => keys.IsKeyDown(k) && prevK.IsKeyUp(k);
            bool clicked = mouse.LeftButton == ButtonState.Pressed && prevM.LeftButton == ButtonState.Released;

            if (!escapeReleased && keys.IsKeyUp(Keys.Escape)) escapeReleased = true;

            if (escapeReleased && Down(Keys.Escape)) return Action.Resume;

            if (Down(Keys.Q) || Down(Keys.Tab))
            {
                tab = (tab + 3) % 4;
                GameSounds.MenuClick?.Play();
                return Action.None;
            }

            Vector2 vm = Vector2.Transform(new Vector2(mouse.X, mouse.Y), Matrix.Invert(scaleMatrix));

            // Clic direct sur les onglets
            if (clicked)
            {
                for (int i = 0; i < 4; i++)
                    if (new Rectangle(80 + i * 160, 56, 150, 40).Contains(vm)) { tab = i; return Action.None; }
            }
            if (Down(Keys.E)) { tab = (tab + 1) % 4; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); return Action.None; }

            if (tab == 1 || tab == 2) return Action.None; // journal et carte : lecture seule

            if (tab == 0)
            {
                int ox = cursorX, oy = cursorY;
                if (Down(Keys.Left) || Down(Keys.A)) cursorX = (cursorX + Cols - 1) % Cols;
                if (Down(Keys.Right) || Down(Keys.D)) cursorX = (cursorX + 1) % Cols;
                if (Down(Keys.Up) || Down(Keys.W)) cursorY = (cursorY + Rows - 1) % Rows;
                if (Down(Keys.Down) || Down(Keys.S)) cursorY = (cursorY + 1) % Rows;
                if (cursorX != ox || cursorY != oy)
                    GameSounds.MenuClick?.Play(0.35f, 0.15f, 0f); // doux, discret

                for (int y = 0; y < Rows; y++)
                    for (int x = 0; x < Cols; x++)
                        if (SlotRect(x, y).Contains(vm)) { cursorX = x; cursorY = y; }
                return Action.None;
            }

            if (Down(Keys.Down) || Down(Keys.S)) systemSelected = (systemSelected + 1) % 5;
            if (Down(Keys.Up) || Down(Keys.W)) systemSelected = (systemSelected + 4) % 5;

            for (int i = 0; i < 5; i++)
            {
                if (SystemRect(i).Contains(vm))
                {
                    systemSelected = i;
                    if (clicked) return ActivateSystem();
                }
            }
            if (Down(Keys.Enter) || Down(Keys.Space)) return ActivateSystem();
            return Action.None;
        }

        private Action ActivateSystem()
        {
            GameSounds.MenuClick?.Play();
            switch (systemSelected)
            {
                case 0: return Action.Resume;
                case 1: return Action.Save;
                case 2: GameText.ToggleLanguage(); return Action.None;
                case 3: return Action.TitleScreen;
                default: return Action.QuitGame;
            }
        }

        private Rectangle SlotRect(int x, int y) =>
            new Rectangle(GridX + x * (Slot + Gap), GridY + y * (Slot + Gap), Slot, Slot);

        private Rectangle SystemRect(int i) =>
            new Rectangle(240, 150 + i * 52, 300, 42);

        // Objets possédés, dans l'ordre des cases
        private (string name, string desc, Texture2D icon, int count)[] Items(Player player)
        {
            var list = new System.Collections.Generic.List<(string, string, Texture2D, int)>();
            if (player.KeyCount > 0)
                list.Add((GameText.KeyItem, GameText.KeyDesc, Assets.KeyIcon, player.KeyCount));
            if (player.HasBadBreath)
                list.Add((GameText.BadBreathItem, GameText.BadBreathDesc, Assets.Prop("fromage"), 1));
            if (player.Sodas > 0)
                list.Add((GameText.SodaItem, GameText.SodaDesc, Assets.Canette, player.Sodas));
            if (Dungeon.HasGloves)
                list.Add(("GANTS CRASSEUX", "Poussent les blocs lourds, tirent les leviers grippés.", Assets.Prop("fromage"), 1));
            if (Dungeon.HasMap)
                list.Add(("CARTE DU DONJON", "Onglet CARTE : toutes les salles révélées.", Assets.KeyIcon, 1));
            if (Dungeon.HasCompass)
                list.Add(("BOUSSOLE", "Marque le boss sur la carte.", Assets.KeyIcon, 1));
            if (Dungeon.HasBigKey)
                list.Add(("GRANDE CLÉ", "Ouvre la porte de l'Aspirateur Géant.", Assets.KeyIcon, 1));
            if (player.HasDash)
                list.Add(("PET PROPULSIF", "Maj (ou K) : dash invulnérable, recharge 0,8 s. Franchit fossés et balayages.", Assets.Prop("fromage"), 1));
            if (Egouts.HasMap)
                list.Add(("CARTE DES ÉGOUTS", "Onglet CARTE : les égouts révélés.", Assets.KeyIcon, 1));
            if (Egouts.HasCompass)
                list.Add(("BOUSSOLE DES ÉGOUTS", "Marque le Roi Rat-Gouttière sur la carte.", Assets.KeyIcon, 1));
            if (Egouts.HasBigKey)
                list.Add(("GRANDE CLÉ DES ÉGOUTS", "Ouvre la porte du Roi Rat-Gouttière.", Assets.KeyIcon, 1));
            if (player.PelleLevel > 0)
                list.Add((player.PelleLevel >= 3 ? "PELLE DOREE DE COMPOST" : player.PelleLevel == 2 ? "PELLE DE CHANTIER" : "PELLE ROUILLEE",
                    "Forge de Bruno. Rot dégâts x" + (player.PelleLevel >= 3 ? "2" : player.PelleLevel == 2 ? "1,5" : "1") + ".", Assets.Prop("pelle"), 1));
            if (player.HasGrapple)
                list.Add(("GRAPPIN-LIANE DE MOISISSURE", "L : poteaux pourris par-dessus fossés et acide, arrache les boucliers MK-II.", Assets.Prop("poteau-grappin"), 1));
            if (Decharge.HasMap)
                list.Add(("CARTE DE LA DECHARGE", "Onglet CARTE : la casse révélée.", Assets.KeyIcon, 1));
            if (Decharge.HasCompass)
                list.Add(("BOUSSOLE DE LA DECHARGE", "Marque le Compactor-X sur la carte.", Assets.KeyIcon, 1));
            if (Decharge.HasBigKey)
                list.Add(("GRANDE CLE DE LA DECHARGE", "Ouvre la porte du Compactor-X.", Assets.KeyIcon, 1));
            if (player.HasCharge)
                list.Add(("CHARGE ROQUEFORT SISMIQUE", "F : ruée qui brise murs fissurés, pousse blocs métal, renverse les ennemis.", Assets.Prop("fromage"), 1));
            if (player.HasBombes)
                list.Add(("BOMBES CAMEMBERT", "B : pose une bombe (mèche 1,6 s). Brise murs fissurés. Stock : " + player.BombCount + "/9.", Assets.Prop("bombe-camembert"), player.BombCount));
            if (Station.HasMap)
                list.Add(("CARTE DE LA STATION", "Onglet CARTE : la station révélée.", Assets.KeyIcon, 1));
            if (Station.HasCompass)
                list.Add(("BOUSSOLE DE LA STATION", "Marque l'Hydre sur la carte.", Assets.KeyIcon, 1));
            if (Station.HasBigKey)
                list.Add(("GRANDE CLE DE LA STATION", "Ouvre la porte de l'Hydre de Mousse.", Assets.KeyIcon, 1));
            if (player.HasAura)
                list.Add(("AURA CAMOUFLAGE DE POUBELLE", "G : 4 s, caméras aveugles, ennemis et projectiles ralentis. Recharge 8 s.", Assets.Prop("aura"), 1));
            if (Entrepot.HasMap)
                list.Add(("CARTE DE L'ENTREPOT", "Onglet CARTE : l'entrepôt révélé.", Assets.KeyIcon, 1));
            if (Entrepot.HasCompass)
                list.Add(("BOUSSOLE DE L'ENTREPOT", "Marque ParfumGirl sur la carte.", Assets.KeyIcon, 1));
            if (Entrepot.HasBigKey)
                list.Add(("GRANDE CLE DE L'ENTREPOT", "Ouvre la porte de ParfumGirl.", Assets.KeyIcon, 1));
            if (Tour.HasMap)
                list.Add(("CARTE DE LA TOUR", "Onglet CARTE : les 4 étages révélés.", Assets.KeyIcon, 1));
            if (Tour.HasCompass)
                list.Add(("BOUSSOLE DE LA TOUR", "Marque le Baron sur la carte.", Assets.KeyIcon, 1));
            if (Tour.HasBigKey)
                list.Add(("GRANDE CLE DE LA TOUR", "Ouvre l'ascenseur de l'étage 3 vers le sommet.", Assets.KeyIcon, 1));
            if (player.Croutes > 0)
                list.Add(("CROÛTES DE FROMAGE", "4 croûtes = +1 cœur. Tu en as " + player.Croutes + "/" + Completion.CroutesTotal + ".", Assets.Prop("fromage"), player.Croutes));
            if (player.Capsules > 0)
                list.Add((GameText.CapsuleItem, GameText.CapsuleDesc, Assets.Capsule, player.Capsules));
            return list.ToArray();
        }

        public void Draw(SpriteBatch spriteBatch, Player player)
        {
            // Fond plein écran, jeu assombri derrière
            spriteBatch.Draw(Assets.Pixel, new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight),
                new Color(12, 18, 12) * 0.94f);

            // Cadre
            spriteBatch.Draw(Assets.Pixel, new Rectangle(60, 36, 660, 408), Color.Gold);
            spriteBatch.Draw(Assets.Pixel, new Rectangle(64, 40, 652, 400), new Color(22, 30, 22));

            // Onglets
            string[] tabs = { GameText.Inventory, GameText.QuestJournal, "CARTE", GameText.SystemTab };
            for (int i = 0; i < 4; i++)
            {
                Rectangle r = new Rectangle(80 + i * 160, 56, 150, 40);
                bool active = tab == i;
                spriteBatch.Draw(Assets.Pixel, r, active ? Color.Gold : new Color(50, 62, 50));
                spriteBatch.Draw(Assets.Pixel, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    active ? new Color(45, 55, 30) : new Color(28, 36, 28));
                Vector2 t = Assets.GameFont.MeasureString(tabs[i]);
                spriteBatch.DrawString(Assets.GameFont, tabs[i],
                    new Vector2(r.Center.X - t.X / 2f, r.Center.Y - t.Y / 2f),
                    active ? Color.Gold : Color.White * 0.7f);
            }

            // Puanteur en haut à droite du cadre
            string stink = GameText.StinkLevel + " : " + (int)player.StinkMeter +
                " / " + (int)player.MaxStink;
            Vector2 st = Assets.GameFont.MeasureString(stink);
            spriteBatch.DrawString(Assets.GameFont, stink,
                new Vector2(700 - st.X, 66), new Color(130, 245, 70));

            if (tab == 0) DrawInventory(spriteBatch, player);
            else if (tab == 1) DrawJournal(spriteBatch, player);
            else if (tab == 2) DrawDungeonMap(spriteBatch);
            else DrawSystem(spriteBatch);

            if (savedFlash > 0f)
            {
                Vector2 t = Assets.GameFont.MeasureString(GameText.Saved);
                spriteBatch.DrawString(Assets.GameFont, GameText.Saved,
                    new Vector2(390 - t.X / 2f, 412), Color.Gold);
            }
        }

        private void DrawInventory(SpriteBatch spriteBatch, Player player)
        {
            var items = Items(player);

            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Cols; x++)
                {
                    Rectangle r = SlotRect(x, y);
                    int index = y * Cols + x;
                    bool cursor = x == cursorX && y == cursorY;

                    spriteBatch.Draw(Assets.Pixel, r, cursor ? Color.Gold : new Color(58, 72, 58));
                    spriteBatch.Draw(Assets.Pixel,
                        new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                        new Color(30, 40, 30));

                    if (index < items.Length)
                    {
                        var item = items[index];
                        spriteBatch.Draw(item.icon,
                            new Rectangle(r.X + 10, r.Y + 10, Slot - 20, Slot - 20), Color.White);
                        if (item.count > 1)
                            spriteBatch.DrawString(Assets.GameFont, "x" + item.count,
                                new Vector2(r.Right - 26, r.Bottom - 24), Color.Gold);
                    }
                }
            }

            // Description de la case sous le curseur
            int sel = cursorY * Cols + cursorX;
            string name = sel < items.Length ? items[sel].name : "";
            string desc = sel < items.Length ? items[sel].desc : GameText.EmptySlot;
            Rectangle box = new Rectangle(GridX, GridY + Rows * (Slot + Gap) + 6,
                Cols * Slot + (Cols - 1) * Gap, 64);
            spriteBatch.Draw(Assets.Pixel, box, new Color(58, 72, 58));
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(box.X + 3, box.Y + 3, box.Width - 6, box.Height - 6),
                new Color(24, 32, 24));
            if (name.Length > 0)
                spriteBatch.DrawString(Assets.GameFont, name,
                    new Vector2(box.X + 14, box.Y + 8), Color.Gold);
            spriteBatch.DrawString(Assets.GameFont, TextHelper.Wrap(Assets.GameFont, desc, 300),
                new Vector2(box.X + 14, box.Y + 34), Color.White);
        }

        private void DrawJournal(SpriteBatch spriteBatch, Player player)
        {
            // Mise en page compacte : quêtes + complétion + 20 succès
            // tiennent dans le cadre (104..436) sans débordement.
            int x = 110;
            spriteBatch.DrawString(Assets.GameFont, Quests.MainTitle, new Vector2(x, 106), Color.Gold);
            spriteBatch.DrawString(Assets.GameFont, TextHelper.Wrap(Assets.GameFont, "  " + Quests.MainObjective, 560), new Vector2(x, 126), Color.White);
            spriteBatch.DrawString(Assets.GameFont, Quests.SideTitle, new Vector2(x, 164), Color.Gold);
            spriteBatch.DrawString(Assets.GameFont, TextHelper.Wrap(Assets.GameFont, "  " + Quests.SideObjective, 560), new Vector2(x, 184), Color.White);

            int pct = Completion.Percent(player);
            spriteBatch.DrawString(Assets.GameFont, "COMPLÉTION : " + pct + " %",
                new Vector2(x, 212), Color.Gold);
            spriteBatch.Draw(Assets.Pixel, new Rectangle(x, 236, 560, 12), new Color(40, 40, 40));
            spriteBatch.Draw(Assets.Pixel, new Rectangle(x, 236, 560 * pct / 100, 12),
                new Color(110, 225, 55));
            string counters = "Croûtes " + player.Croutes + "/" + Completion.CroutesTotal +
                "   Plaques " + FastTravel.Discovered.Count + "/" + Completion.PlaquesTotal +
                "   Cœurs " + Completion.CoeursCollected + "/" + Completion.CoeursTotal +
                "   Secrets " + Completion.SecretsVisited + "/" + Completion.SecretsTotal;
            spriteBatch.DrawString(Assets.GameFont, counters, new Vector2(x, 254), Color.White);
            var ach = Completion.Achievements(player);
            for (int i = 0; i < ach.Count; i++)
            {
                int col = i % 2, row = i / 2;
                string line = (ach[i].unlocked ? "[x] " : "[ ] ") + ach[i].label;
                spriteBatch.DrawString(Assets.GameFont, line,
                    new Vector2(x + col * 300, 278 + row * 15),
                    ach[i].unlocked ? new Color(200, 255, 170) : Color.White * 0.45f,
                    0f, Vector2.Zero, 0.9f, SpriteEffects.None, 0f);
            }
        }

        private void DrawDungeonMap(SpriteBatch spriteBatch)
        {
            // Donjons 5 et 6 (jalon 7) : priorité à la salle actuelle
            if (Tour.IsTourRoom(Dungeon.CurrentRoom) ||
                (Tour.Visited.Count > 0 && Quests.MainStage >= 42 &&
                 !Entrepot.IsEntrepotRoom(Dungeon.CurrentRoom)))
            { DrawTourMap(spriteBatch); return; }
            if (Entrepot.IsEntrepotRoom(Dungeon.CurrentRoom) ||
                (Entrepot.Visited.Count > 0 && Quests.MainStage >= 38 &&
                 Quests.MainStage < 42))
            { DrawJalon6Map(spriteBatch, "ENTREPOT PURIFY", Entrepot.MapCells, Entrepot.Visited,
                Entrepot.HasMap, Entrepot.HasCompass, "entrepot_boss", new Color(245, 170, 210)); return; }
            // Donjon 2 si on est dans les égouts (ou qu'on les a visités
            // sans être dans la fromagerie)
            if (Station.IsStationRoom(Dungeon.CurrentRoom) ||
                (Station.Visited.Count > 0 && !Decharge.IsDechargeRoom(Dungeon.CurrentRoom) &&
                 !Egouts.IsEgoutsRoom(Dungeon.CurrentRoom) && !Dungeon.IsDungeonRoom(Dungeon.CurrentRoom) &&
                 Quests.MainStage >= 32))
            { DrawJalon6Map(spriteBatch, "STATION D'EPURATION", Station.MapCells, Station.Visited,
                Station.HasMap, Station.HasCompass, "station_boss", new Color(90, 220, 170)); return; }
            if (Decharge.IsDechargeRoom(Dungeon.CurrentRoom) ||
                (Decharge.Visited.Count > 0 && !Egouts.IsEgoutsRoom(Dungeon.CurrentRoom) &&
                 !Dungeon.IsDungeonRoom(Dungeon.CurrentRoom) && Quests.MainStage >= 28 &&
                 Quests.MainStage < 32))
            { DrawJalon6Map(spriteBatch, "GRANDE DECHARGE", Decharge.MapCells, Decharge.Visited,
                Decharge.HasMap, Decharge.HasCompass, "decharge_boss", new Color(240, 180, 90)); return; }
            bool egouts = Egouts.IsEgoutsRoom(Dungeon.CurrentRoom) ||
                (Egouts.Visited.Count > 0 && !Dungeon.IsDungeonRoom(Dungeon.CurrentRoom) &&
                 Quests.MainStage < 28);
            if (egouts) { DrawEgoutsMap(spriteBatch); return; }
            string title = "VIEILLE FROMAGERIE";
            Vector2 ts = Assets.GameFont.MeasureString(title);
            spriteBatch.DrawString(Assets.GameFont, title,
                new Vector2(390 - ts.X / 2f, 112), Color.Gold);
            if (!Dungeon.HasMap && Dungeon.Visited.Count == 0)
            {
                string msg = "Tu n'as pas encore la carte du donjon...";
                Vector2 ms = Assets.GameFont.MeasureString(msg);
                spriteBatch.DrawString(Assets.GameFont, msg,
                    new Vector2(390 - ms.X / 2f, 240), Color.White * 0.7f);
                return;
            }
            const int cell = 44, gap = 6;
            int ox = 390 - (6 * (cell + gap)) / 2, oy = 140;
            foreach (var kv in Dungeon.MapCells)
            {
                bool visited = Dungeon.Visited.Contains(kv.Key);
                if (!visited && !Dungeon.HasMap) continue;
                var r = new Rectangle(ox + kv.Value.x * (cell + gap),
                    oy + kv.Value.y * (cell + gap), cell, cell);
                bool current = kv.Key == Dungeon.CurrentRoom;
                spriteBatch.Draw(Assets.Pixel, r, current ? Color.Gold
                    : visited ? new Color(110, 225, 55) : new Color(58, 72, 58));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    current ? new Color(90, 70, 20)
                    : visited ? new Color(35, 60, 30) : new Color(28, 36, 28));
                if (Dungeon.HasCompass && kv.Key == "fromagerie_boss")
                    spriteBatch.DrawString(Assets.GameFont, "B",
                        new Vector2(r.Center.X - 7, r.Center.Y - 12), Color.Red);
            }
            // Sous-sol égout-nord : encadré séparé, hors grille (plan v3)
            bool basementVisited = Dungeon.Visited.Contains(Dungeon.BasementRoom);
            if (basementVisited || Dungeon.HasMap)
            {
                var br = new Rectangle(ox, oy + 6 * (cell + gap) + 4, cell * 2 + gap, 30);
                bool bCurrent = Dungeon.CurrentRoom == Dungeon.BasementRoom;
                spriteBatch.Draw(Assets.Pixel, br, bCurrent ? Color.Gold : new Color(58, 72, 58));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(br.X + 3, br.Y + 3, br.Width - 6, br.Height - 6),
                    bCurrent ? new Color(90, 70, 20) : new Color(28, 36, 28));
                spriteBatch.DrawString(Assets.GameFont, "SOUS-SOL",
                    new Vector2(br.X + 10, br.Y + 5),
                    bCurrent ? Color.Gold : Color.White * 0.8f);
            }
        }

        private void DrawEgoutsMap(SpriteBatch spriteBatch)
        {
            string title = "LES ÉGOUTS";
            Vector2 ts = Assets.GameFont.MeasureString(title);
            spriteBatch.DrawString(Assets.GameFont, title,
                new Vector2(390 - ts.X / 2f, 112), Color.Gold);
            if (!Egouts.HasMap && Egouts.Visited.Count == 0)
            {
                string msg = "Tu n'as pas encore la carte des égouts...";
                Vector2 ms = Assets.GameFont.MeasureString(msg);
                spriteBatch.DrawString(Assets.GameFont, msg,
                    new Vector2(390 - ms.X / 2f, 240), Color.White * 0.7f);
                return;
            }
            const int cell = 52, gap = 7;
            int ox = 390 - (5 * (cell + gap)) / 2, oy = 142;
            foreach (var kv in Egouts.MapCells)
            {
                bool visited = Egouts.Visited.Contains(kv.Key);
                if (!visited && !Egouts.HasMap) continue;
                var r = new Rectangle(ox + kv.Value.x * (cell + gap),
                    oy + kv.Value.y * (cell + gap), cell, cell);
                bool current = kv.Key == Dungeon.CurrentRoom;
                bool secret = kv.Key.Contains("secret");
                spriteBatch.Draw(Assets.Pixel, r, current ? Color.Gold
                    : visited ? new Color(80, 200, 190) : new Color(58, 72, 58));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    current ? new Color(90, 70, 20)
                    : visited ? new Color(24, 52, 50) : new Color(28, 36, 28));
                if (Egouts.HasCompass && kv.Key == "egouts_boss")
                    spriteBatch.DrawString(Assets.GameFont, "B",
                        new Vector2(r.Center.X - 7, r.Center.Y - 12), Color.Red);
                else if (secret && visited)
                    spriteBatch.DrawString(Assets.GameFont, "?",
                        new Vector2(r.Center.X - 5, r.Center.Y - 12), Color.Violet);
            }
            string hint = FastTravel.Unlocked
                ? "Voyage rapide : [E] sur une plaque dorée"
                : "Plaques dorées : le réseau dort encore";
            Vector2 hs = Assets.GameFont.MeasureString(hint);
            spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(390 - hs.X / 2f, oy + 4 * (cell + gap) + 8),
                Color.White * 0.75f);
        }

        private void DrawJalon6Map(SpriteBatch spriteBatch, string title,
            System.Collections.Generic.Dictionary<string, (int x, int y)> cells,
            System.Collections.Generic.HashSet<string> visited,
            bool hasMap, bool hasCompass, string bossRoom, Color visitedColor)
        {
            Vector2 ts = Assets.GameFont.MeasureString(title);
            spriteBatch.DrawString(Assets.GameFont, title,
                new Vector2(390 - ts.X / 2f, 112), Color.Gold);
            if (!hasMap && visited.Count == 0)
            {
                string msg = "Tu n'as pas encore la carte...";
                Vector2 ms = Assets.GameFont.MeasureString(msg);
                spriteBatch.DrawString(Assets.GameFont, msg,
                    new Vector2(390 - ms.X / 2f, 240), Color.White * 0.7f);
                return;
            }
            const int cell = 52, gap = 7;
            int ox = 390 - (5 * (cell + gap)) / 2, oy = 142;
            foreach (var kv in cells)
            {
                bool seen = visited.Contains(kv.Key);
                if (!seen && !hasMap) continue;
                var r = new Rectangle(ox + kv.Value.x * (cell + gap),
                    oy + kv.Value.y * (cell + gap), cell, cell);
                bool current = kv.Key == Dungeon.CurrentRoom;
                spriteBatch.Draw(Assets.Pixel, r, current ? Color.Gold
                    : seen ? visitedColor : new Color(58, 72, 58));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    current ? new Color(90, 70, 20)
                    : seen ? new Color(30, 44, 34) : new Color(28, 36, 28));
                if (hasCompass && kv.Key == bossRoom)
                    spriteBatch.DrawString(Assets.GameFont, "B",
                        new Vector2(r.Center.X - 7, r.Center.Y - 12), Color.Red);
                else if (kv.Key.Contains("secret") && seen)
                    spriteBatch.DrawString(Assets.GameFont, "?",
                        new Vector2(r.Center.X - 5, r.Center.Y - 12), Color.Violet);
            }
            string hint = "Voyage rapide : [E] sur une plaque dorée";
            Vector2 hs = Assets.GameFont.MeasureString(hint);
            spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(390 - hs.X / 2f, oy + 3 * (cell + gap) + 8),
                Color.White * 0.75f);
        }


        /// <summary>Carte de la Tour PurifyCorp (jalon 7) : 4 étages
        /// empilés, escaliers entre étages, boss marqué par la boussole.</summary>
        private void DrawTourMap(SpriteBatch spriteBatch)
        {
            string title = "TOUR PURIFYCORP — 4 ETAGES";
            Vector2 ts = Assets.GameFont.MeasureString(title);
            spriteBatch.DrawString(Assets.GameFont, title,
                new Vector2(390 - ts.X / 2f, 112), Color.Gold);
            if (!Tour.HasMap && Tour.Visited.Count == 0)
            {
                string msg = "Tu n'as pas encore la carte de la Tour...";
                Vector2 ms = Assets.GameFont.MeasureString(msg);
                spriteBatch.DrawString(Assets.GameFont, msg,
                    new Vector2(390 - ms.X / 2f, 240), Color.White * 0.7f);
                return;
            }
            const int cell = 34, gap = 5;
            for (int floor = 0; floor < 4; floor++)
            {
                int oy = 142 + floor * 72;
                spriteBatch.DrawString(Assets.GameFont, "ETAGE " + (floor + 1),
                    new Vector2(150, oy + 22), Color.White * 0.8f);
                foreach (var kv in Tour.MapCells)
                {
                    if (kv.Value.y / 3 != floor) continue;
                    bool seen = Tour.Visited.Contains(kv.Key);
                    if (!seen && !Tour.HasMap) continue;
                    int localY = kv.Value.y % 3;
                    var r = new Rectangle(270 + kv.Value.x * (cell + gap),
                        oy + localY * (cell / 2 + 2), cell, cell / 2);
                    bool current = kv.Key == Dungeon.CurrentRoom;
                    spriteBatch.Draw(Assets.Pixel, r, current ? Color.Gold
                        : seen ? new Color(245, 215, 140) : new Color(58, 72, 58));
                    spriteBatch.Draw(Assets.Pixel,
                        new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, r.Height - 4),
                        current ? new Color(90, 70, 20)
                        : seen ? new Color(52, 46, 30) : new Color(28, 36, 28));
                    if (Tour.HasCompass && kv.Key == "tour4_boss")
                        spriteBatch.DrawString(Assets.GameFont, "B",
                            new Vector2(r.Center.X - 7, r.Center.Y - 12), Color.Red);
                }
            }
            string hint = "Escaliers visibles entre étages — plaques dorées : voyage rapide";
            Vector2 hs = Assets.GameFont.MeasureString(hint);
            spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(390 - hs.X / 2f, 142 + 4 * 72 + 4), Color.White * 0.75f);
        }

        private void DrawSystem(SpriteBatch spriteBatch)
        {
            string[] labels =
            {
                GameText.Resume,
                GameText.Save,
                GameText.LanguageOption,
                GameText.TitleScreen,
                GameText.Quit,
            };
            for (int i = 0; i < labels.Length; i++)
            {
                bool sel = i == systemSelected;
                Rectangle btn = SystemRect(i);
                spriteBatch.Draw(Assets.Pixel, btn, sel ? Color.Gold : new Color(58, 72, 58));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(btn.X + 3, btn.Y + 3, btn.Width - 6, btn.Height - 6),
                    sel ? new Color(45, 55, 30) : new Color(28, 36, 28));
                Vector2 t = Assets.GameFont.MeasureString(labels[i]);
                spriteBatch.DrawString(Assets.GameFont, labels[i],
                    new Vector2(390 - t.X / 2f, btn.Center.Y - t.Y / 2f),
                    sel ? Color.Gold : Color.White);
            }
        }
    }
}
