using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.World;

namespace StinkyMan.UI
{
    /// <summary>
    /// Menu pause façon Zelda : plein écran, 5 onglets.
    /// Inventaire : consommables + équipement (Entrée : équiper).
    /// Compétences : les 6 pouvoirs, débloqués ou verrouillés.
    /// Quêtes, Carte (objets du donjon concerné), Système.
    /// Échap ferme ; PageUp/PageDown, Tab, E et, sur les onglets en
    /// lecture seule, les flèches gauche/droite changent d'onglet.
    /// </summary>
    public class PauseMenu
    {
        public enum Action { None, Resume, Save, TitleScreen, QuitGame }

        private const int TabCount = 5;
        private int tab = 0; // 0 inventaire, 1 compétences, 2 quêtes, 3 carte, 4 système
        private int cursorX = 0, cursorY = 0;
        private int skillCursor = 0;
        private int mapView = 0; // onglet Carte : 0 monde, 1 donjon (dans un donjon seulement)
        private int systemSelected = 0;
        private float savedFlash = 0f;
        private KeyboardState prevKeys;
        private MouseState prevMouse;
        private bool escapeReleased = false;

        // Inventaire allégé (demande Michael) : consommables + les
        // 4 pièces d'équipement seulement, soit 7 objets au maximum.
        // Pouvoirs -> onglet Compétences ; cartes/boussoles/clés de
        // donjon -> onglet Carte. 6x2 grandes cases suffisent.
        private const int Cols = 6, Rows = 2;
        private const int Slot = 56, Gap = 8;
        private static int GridX => (Game1.VirtualWidth - (Cols * Slot + (Cols - 1) * Gap)) / 2;
        private const int GridY = 200;

        public void Reset()
        {
            tab = 0;
            cursorX = 0; cursorY = 0;
            skillCursor = 0;
            mapView = InDungeonRoom(Dungeon.CurrentRoom) ? 1 : 0;
            systemSelected = 0;
            savedFlash = 0f;
            prevKeys = Keyboard.GetState();
            prevMouse = Mouse.GetState();
            escapeReleased = !prevKeys.IsKeyDown(Keys.Escape);
        }

        public void NotifySaved() => savedFlash = 1.6f;

        public Action Update(GameTime gameTime, Matrix scaleMatrix, Player player = null)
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

            // Onglets : PageDown/Tab/E = suivant, PageUp = précédent.
            // Q reste libre pour le curseur gauche en AZERTY (ZQSD).
            if (Down(Keys.PageUp))
            {
                tab = (tab + TabCount - 1) % TabCount;
                GameSounds.MenuClick?.Play();
                return Action.None;
            }
            if (Down(Keys.PageDown) || Down(Keys.Tab) || Down(Keys.E))
            {
                tab = (tab + 1) % TabCount;
                GameSounds.MenuClick?.Play(0.6f, 0f, 0f);
                return Action.None;
            }

            Vector2 vm = Vector2.Transform(new Vector2(mouse.X, mouse.Y), Matrix.Invert(scaleMatrix));

            // Clic direct sur les onglets
            if (clicked)
            {
                for (int i = 0; i < TabCount; i++)
                    if (TabRect(i).Contains(vm)) { tab = i; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); return Action.None; }
            }

            // Quêtes : lecture seule, les flèches changent d'onglet
            if (tab == 2)
            {
                if (Down(Keys.Left) || Down(Keys.A) || Down(Keys.Q))
                { tab = (tab + TabCount - 1) % TabCount; GameSounds.MenuClick?.Play(); }
                else if (Down(Keys.Right) || Down(Keys.D))
                { tab = (tab + 1) % TabCount; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); }
                return Action.None;
            }

            // Carte : monde par defaut ; la carte de donjon ne
            // s'active que DANS un donjon (Haut/Bas ou clic selecteur).
            // Hors donjon, seul le monde s'affiche.
            if (tab == 3)
            {
                bool inDungeon = InDungeonRoom(Dungeon.CurrentRoom);
                if (!inDungeon) mapView = 0;
                if (clicked && MondeRect().Contains(vm))
                { mapView = 0; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); }
                else if (clicked && inDungeon && DonjonRect().Contains(vm))
                { mapView = 1; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); }
                else if (inDungeon && (Down(Keys.Up) || Down(Keys.W) || Down(Keys.Z)
                    || Down(Keys.Down) || Down(Keys.S)))
                { mapView = 1 - mapView; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); }
                else if (Down(Keys.Left) || Down(Keys.A) || Down(Keys.Q))
                { tab = (tab + TabCount - 1) % TabCount; GameSounds.MenuClick?.Play(); }
                else if (Down(Keys.Right) || Down(Keys.D))
                { tab = (tab + 1) % TabCount; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); }
                return Action.None;
            }

            // Compétences : curseur sur la grille 3x2 des pouvoirs
            if (tab == 1)
            {
                int before = skillCursor;
                if (Down(Keys.Left) || Down(Keys.A) || Down(Keys.Q))
                    skillCursor = (skillCursor + 5) % 6;
                if (Down(Keys.Right) || Down(Keys.D))
                    skillCursor = (skillCursor + 1) % 6;
                if (Down(Keys.Up) || Down(Keys.W) || Down(Keys.Z))
                    skillCursor = (skillCursor + 3) % 6;
                if (Down(Keys.Down) || Down(Keys.S))
                    skillCursor = (skillCursor + 3) % 6;
                for (int i = 0; i < 6; i++)
                    if (SkillRect(i).Contains(vm)) skillCursor = i;
                if (skillCursor != before)
                    GameSounds.MenuClick?.Play(0.35f, 0.15f, 0f); // doux, discret
                return Action.None;
            }

            if (tab == 0)
            {
                int ox = cursorX, oy = cursorY;
                if (Down(Keys.Left) || Down(Keys.A) || Down(Keys.Q)) cursorX = (cursorX + Cols - 1) % Cols;
                if (Down(Keys.Right) || Down(Keys.D)) cursorX = (cursorX + 1) % Cols;
                if (Down(Keys.Up) || Down(Keys.W) || Down(Keys.Z)) cursorY = (cursorY + Rows - 1) % Rows;
                if (Down(Keys.Down) || Down(Keys.S)) cursorY = (cursorY + 1) % Rows;
                if (cursorX != ox || cursorY != oy)
                    GameSounds.MenuClick?.Play(0.35f, 0.15f, 0f); // doux, discret

                for (int y = 0; y < Rows; y++)
                    for (int x = 0; x < Cols; x++)
                        if (SlotRect(x, y).Contains(vm)) { cursorX = x; cursorY = y; }
                // Entrée : équiper / retirer la pièce d'équipement visée
                if (player != null && (Down(Keys.Enter) || Down(Keys.Space) || clicked))
                {
                    var items = Items(player);
                    int sel = cursorY * Cols + cursorX;
                    if (sel < items.Length && items[sel].equip.Length > 0)
                    {
                        switch (items[sel].equip)
                        {
                            case "gants": Equipment.GlovesEquipped = !Equipment.GlovesEquipped; break;
                            case "pelle": Equipment.PelleEquipped = !Equipment.PelleEquipped; break;
                            case "bottes": Equipment.BootsEquipped = !Equipment.BootsEquipped; break;
                            case "amulette": Equipment.AmuletEquipped = !Equipment.AmuletEquipped; break;
                        }
                        GameSounds.EquipClick?.Play();
                    }
                }
                return Action.None;
            }

            if (Down(Keys.Left) || Down(Keys.A) || Down(Keys.Q))
            { tab = (tab + TabCount - 1) % TabCount; GameSounds.MenuClick?.Play(); return Action.None; }
            if (Down(Keys.Right) || Down(Keys.D))
            { tab = (tab + 1) % TabCount; GameSounds.MenuClick?.Play(0.6f, 0f, 0f); return Action.None; }
            if (Down(Keys.Down) || Down(Keys.S)) systemSelected = (systemSelected + 1) % 5;
            if (Down(Keys.Up) || Down(Keys.W) || Down(Keys.Z)) systemSelected = (systemSelected + 4) % 5;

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

        private Rectangle TabRect(int i) => new Rectangle(74 + i * 128, 56, 120, 40);

        // Carte d'un pouvoir : grille 3x2, x 100..682, y 150..346
        private Rectangle SkillRect(int i) =>
            new Rectangle(100 + (i % 3) * 198, 150 + (i / 3) * 104, 186, 92);

        private Rectangle SlotRect(int x, int y) =>
            new Rectangle(GridX + x * (Slot + Gap), GridY + y * (Slot + Gap), Slot, Slot);

        private Rectangle SystemRect(int i) =>
            new Rectangle(240, 150 + i * 52, 300, 42);

        // Inventaire principal : consommables + équipement seulement.
        // Les pouvoirs vivent dans l'onglet Compétences, les cartes,
        // boussoles et clés de donjon dans l'onglet Carte.
        private (string name, string desc, Texture2D icon, int count, string equip, Color tint)[] Items(Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            var list = new System.Collections.Generic.List<(string, string, Texture2D, int, string, Color)>();
            if (player.Sodas > 0)
                list.Add((GameText.SodaItem, GameText.SodaDesc, Assets.Canette, player.Sodas, "", Color.White));
            if (player.Croutes > 0)
                list.Add((fr ? "CROÛTES DE FROMAGE" : "CHEESE CRUSTS",
                    fr ? "4 croûtes = +1 coeur. Tu en as " + player.Croutes + "/" + Completion.CroutesTotal + "."
                       : "4 crusts = +1 heart. You have " + player.Croutes + "/" + Completion.CroutesTotal + ".",
                    Assets.Prop("icone-croute"), player.Croutes, "", Color.White));
            if (player.Capsules > 0)
                list.Add((GameText.CapsuleItem, GameText.CapsuleDesc, Assets.Capsule, player.Capsules, "", Color.White));
            if (Dungeon.HasGloves)
                list.Add((fr ? "GANTS CRASSEUX" : "FILTHY GLOVES",
                    fr ? "[Équipement mains] Poussent les blocs lourds, tirent les leviers grippés. Entrée : équiper/retirer."
                       : "[Hands] Push heavy blocks, pull stuck levers. Enter: equip/remove.",
                    Assets.Prop("icone-gants"), 1, "gants", Color.White));
            if (player.PelleLevel > 0)
                list.Add((player.PelleLevel >= 3 ? (fr ? "PELLE DORÉE DE COMPOST" : "GOLDEN COMPOST SHOVEL")
                        : player.PelleLevel == 2 ? (fr ? "PELLE DE CHANTIER" : "WORK SHOVEL")
                        : (fr ? "PELLE ROUILLÉE" : "RUSTY SHOVEL"),
                    (fr ? "[Équipement arme] Forge de Bruno. Rot dégâts x" : "[Weapon] Bruno's forge. Burp damage x")
                        + (player.PelleLevel >= 3 ? "2" : player.PelleLevel == 2 ? "1,5" : "1") + ".",
                    Assets.Prop("pelle"), 1, "pelle", Color.White));
            if (Equipment.HasBoots)
                list.Add((fr ? "BOTTES DE VASE" : "SLUDGE BOOTS",
                    fr ? "[Équipement pieds] +14 % de vitesse, Pet Propulsif recharge plus vite. Entrée : équiper/retirer."
                       : "[Feet] +14% speed, Propulsive Fart recharges faster. Enter: equip/remove.",
                    Assets.Prop("icone-bottes"), 1, "bottes", Color.White));
            if (Equipment.HasAmulet)
                list.Add((fr ? "AMULETTE DE MOISISSURE" : "MOLD AMULET",
                    fr ? "[Équipement cou] Le rot porte plus loin. Entrée : équiper/retirer."
                       : "[Neck] The burp reaches farther. Enter: equip/remove.",
                    Assets.Prop("icone-amulette"), 1, "amulette", Color.White));
            return list.ToArray();
        }

        // Les 6 pouvoirs, toujours affichés : débloqué en couleur,
        // verrouillé en gris. Aucun lieu d'obtention n'est révélé.
        private (string name, string desc, string key, Texture2D icon, bool unlocked)[] Skills(Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            return new[]
            {
                (GameText.BadBreathItem, GameText.BadBreathDesc,
                    fr ? "ESPACE" : "SPACE", Assets.Prop("icone-haleine"), player.HasBadBreath),
                (fr ? "PET PROPULSIF" : "PROPULSIVE FART",
                    fr ? "Dash invulnérable, recharge 0,8 s. Franchit fossés et balayages. Déplacement seulement : ne casse rien."
                       : "Invulnerable dash, 0.8 s recharge. Crosses ditches and sweeps. Movement only: breaks nothing.",
                    fr ? "MAJ / K" : "SHIFT / K", Assets.Prop("icone-pet"), player.HasDash),
                (fr ? "GRAPPIN-LIANE" : "MOLD GRAPPLE",
                    fr ? "Poteaux pourris par-dessus fossés et acide, arrache les boucliers MK-II."
                       : "Rotten posts over ditches and acid, tears off MK-II shields.",
                    "L", Assets.Prop("icone-grappin"), player.HasGrapple),
                (fr ? "BOTTES ROQUEFORT" : "ROQUEFORT BOOTS",
                    fr ? "Bottes sismiques, 10 secondes : tu te déplaces plus vite, les murs fissurés et blocs métal cèdent au contact. Ça ne propulse pas, c'est le pet qui propulse."
                       : "Seismic boots, 10 seconds: move faster, cracked walls and metal blocks give way on contact. No propulsion, that is the fart's job.",
                    "CLIC DROIT", Assets.Prop("icone-bottes"), player.HasCharge),
                (fr ? "BOMBES CAMEMBERT" : "CAMEMBERT BOMBS",
                    (fr ? "Pose une bombe (mèche 1,6 s). Brise les murs fissurés. Stock : "
                        : "Drop a bomb (1.6 s fuse). Breaks cracked walls. Stock: ")
                        + player.BombCount + "/9.",
                    "B", Assets.Prop("bombe-camembert"), player.HasBombes),
                (fr ? "AURA DE POUBELLE" : "DUMPSTER AURA",
                    fr ? "4 s : caméras aveugles, ennemis et projectiles ralentis. Recharge 8 s."
                       : "4 s: cameras blind, enemies and projectiles slowed. 8 s recharge.",
                    "G", Assets.Prop("aura"), player.HasAura),
            };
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
            string[] tabs = { GameText.Inventory, GameText.SkillsTab, GameText.QuestJournal,
                GameText.MapTab, GameText.SystemTab };
            for (int i = 0; i < TabCount; i++)
            {
                Rectangle r = TabRect(i);
                bool active = tab == i;
                spriteBatch.Draw(Assets.Pixel, r, active ? Color.Gold : new Color(50, 62, 50));
                spriteBatch.Draw(Assets.Pixel, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    active ? new Color(45, 55, 30) : new Color(28, 36, 28));
                Vector2 t = Assets.GameFont.MeasureString(tabs[i]);
                float sc = t.X > 110f ? 110f / t.X : 1f; // jamais de débordement d'onglet
                spriteBatch.DrawString(Assets.GameFont, tabs[i],
                    new Vector2(r.Center.X - t.X * sc / 2f, r.Center.Y - t.Y * sc / 2f),
                    active ? Color.Gold : Color.White * 0.7f,
                    0f, Vector2.Zero, sc, SpriteEffects.None, 0f);
            }

            // Puanteur en haut à droite du cadre
            string stink = GameText.StinkLevel + " : " + (int)player.StinkMeter +
                " / " + (int)player.MaxStink;
            Vector2 st = Assets.GameFont.MeasureString(stink) * 0.85f;
            spriteBatch.DrawString(Assets.GameFont, stink,
                new Vector2(700 - st.X, 448), new Color(130, 245, 70),
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);

            if (tab == 0) DrawInventory(spriteBatch, player);
            else if (tab == 1) DrawSkills(spriteBatch, player);
            else if (tab == 2) DrawJournal(spriteBatch, player);
            else if (tab == 3) DrawMapTab(spriteBatch, player);
            else DrawSystem(spriteBatch);

            if (savedFlash > 0f)
            {
                Vector2 t = Assets.GameFont.MeasureString(GameText.Saved);
                spriteBatch.DrawString(Assets.GameFont, GameText.Saved,
                    new Vector2(390 - t.X / 2f, 446), Color.Gold); // sous le cadre
            }
        }

        private void DrawInventory(SpriteBatch spriteBatch, Player player)
        {
            var items = Items(player);

            // Rangée d'équipement : 4 emplacements, pièce portée en doré,
            // retirée en gris, vide si pas encore trouvée. Entrée sur
            // l'objet dans la grille pour équiper/retirer.
            string equipTitle = "ÉQUIPEMENT (Entrée : équiper/retirer)";
            Vector2 et = Assets.GameFont.MeasureString(equipTitle);
            spriteBatch.DrawString(Assets.GameFont, equipTitle,
                new Vector2(390 - et.X / 2f, 104), Color.Gold);
            var equipSlots = new (string label, Texture2D icon, bool owned, bool equipped)[]
            {
                ("MAINS", Assets.Prop("icone-gants"), Dungeon.HasGloves, Equipment.GlovesEquipped),
                ("ARME", Assets.Prop("pelle"), player.PelleLevel > 0, Equipment.PelleEquipped),
                ("PIEDS", Assets.Prop("icone-bottes"), Equipment.HasBoots, Equipment.BootsEquipped),
                ("COU", Assets.Prop("icone-amulette"), Equipment.HasAmulet, Equipment.AmuletEquipped),
            };
            for (int i = 0; i < equipSlots.Length; i++)
            {
                var slot = equipSlots[i];
                var r = new Rectangle(198 + i * 98, 126, 90, 58);
                Color frame = slot.owned && slot.equipped ? Color.Gold : new Color(70, 82, 70);
                spriteBatch.Draw(Assets.Pixel, r, frame);
                spriteBatch.Draw(Assets.Pixel, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    new Color(26, 36, 26));
                if (slot.owned)
                    spriteBatch.Draw(slot.icon, new Rectangle(r.X + 29, r.Y + 3, 32, 32),
                        slot.equipped ? Color.White : Color.White * 0.35f);
                string label = slot.label + (slot.owned ? slot.equipped ? " porté" : " retiré" : " vide");
                Vector2 ls = Assets.GameFont.MeasureString(label);
                spriteBatch.DrawString(Assets.GameFont, label,
                    new Vector2(r.Center.X - ls.X * 0.85f / 2f, r.Bottom - 19),
                    slot.owned && slot.equipped ? Color.Gold : Color.White * 0.55f,
                    0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
            }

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
                            new Rectangle(r.X + 7, r.Y + 7, Slot - 14, Slot - 14), item.tint);
                        bool isEquipped = item.equip == "gants" ? Equipment.GlovesEquipped
                            : item.equip == "pelle" ? Equipment.PelleEquipped
                            : item.equip == "bottes" ? Equipment.BootsEquipped
                            : item.equip == "amulette" ? Equipment.AmuletEquipped : false;
                        if (isEquipped)
                            spriteBatch.DrawString(Assets.GameFont, "E",
                                new Vector2(r.X + 4, r.Y + 2), Color.Gold);
                        if (item.count > 1)
                        {
                            string cnt = "x" + item.count;
                            Vector2 cs = Assets.GameFont.MeasureString(cnt) * 0.85f;
                            spriteBatch.Draw(Assets.Pixel,
                                new Rectangle(r.Right - (int)cs.X - 6, r.Bottom - 19, (int)cs.X + 4, 17),
                                new Color(20, 28, 20) * 0.85f);
                            spriteBatch.DrawString(Assets.GameFont, cnt,
                                new Vector2(r.Right - cs.X - 4, r.Bottom - 19), Color.Gold,
                                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
                        }
                    }
                }
            }

            // Description de la case sous le curseur
            int sel = cursorY * Cols + cursorX;
            string name = sel < items.Length ? items[sel].name : "";
            string desc = sel < items.Length ? items[sel].desc : GameText.EmptySlot;
            Rectangle box = new Rectangle(99, GridY + Rows * (Slot + Gap) + 4, 582, 64);
            spriteBatch.Draw(Assets.Pixel, box, new Color(58, 72, 58));
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(box.X + 3, box.Y + 3, box.Width - 6, box.Height - 6),
                new Color(24, 32, 24));
            if (name.Length > 0)
                spriteBatch.DrawString(Assets.GameFont, name,
                    new Vector2(box.X + 12, box.Y + 5), Color.Gold,
                    0f, Vector2.Zero, 0.9f, SpriteEffects.None, 0f);
            spriteBatch.DrawString(Assets.GameFont,
                TextHelper.Wrap(Assets.GameFont, desc, (int)((box.Width - 24) / 0.85f)),
                new Vector2(box.X + 12, box.Y + 26), Color.White,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);

            string hint = GameText.CurrentLanguage == Language.French
                ? "Pouvoirs : onglet COMPETENCES - Cartes et clés de donjon : onglet CARTE"
                : "Powers: SKILLS tab - Dungeon maps and keys: MAP tab";
            Vector2 hs = Assets.GameFont.MeasureString(hint) * 0.85f;
            spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(390 - hs.X / 2f, box.Bottom + 8), Color.White * 0.65f,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
        }

        private void DrawSkills(SpriteBatch spriteBatch, Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            var skills = Skills(player);
            string title = fr ? "POUVOIRS DE STINKYMAN" : "STINKYMAN'S POWERS";
            Vector2 tt = Assets.GameFont.MeasureString(title);
            spriteBatch.DrawString(Assets.GameFont, title,
                new Vector2(390 - tt.X / 2f, 106), Color.Gold);
            string hint = fr ? "Flèches : choisir un pouvoir - PageUp/PageDown : onglet"
                             : "Arrows: pick a power - PageUp/PageDown: tab";
            Vector2 ht = Assets.GameFont.MeasureString(hint) * 0.85f;
            spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(390 - ht.X / 2f, 128), Color.White * 0.65f,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);

            for (int i = 0; i < skills.Length; i++)
            {
                var sk = skills[i];
                Rectangle r = SkillRect(i);
                bool cursor = i == skillCursor;
                spriteBatch.Draw(Assets.Pixel, r,
                    cursor ? Color.Gold : sk.unlocked ? new Color(88, 110, 70) : new Color(52, 58, 52));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    sk.unlocked ? new Color(30, 42, 28) : new Color(24, 28, 24));
                spriteBatch.Draw(sk.icon, new Rectangle(r.X + 10, r.Y + 10, 46, 46),
                    sk.unlocked ? Color.White : Color.White * 0.22f);
                spriteBatch.DrawString(Assets.GameFont,
                    TextHelper.Wrap(Assets.GameFont, sk.name, 138f),
                    new Vector2(r.X + 64, r.Y + 10),
                    sk.unlocked ? Color.White : Color.White * 0.45f,
                    0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
                string status = sk.unlocked
                    ? GameText.Unlocked + " - " + sk.key
                    : GameText.Locked;
                spriteBatch.DrawString(Assets.GameFont, status,
                    new Vector2(r.X + 10, r.Bottom - 24),
                    sk.unlocked ? new Color(140, 245, 90) : Color.White * 0.45f,
                    0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
            }

            // Description du pouvoir sous le curseur
            var sel = skills[skillCursor];
            Rectangle box = new Rectangle(99, 358, 582, 74);
            spriteBatch.Draw(Assets.Pixel, box, new Color(58, 72, 58));
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(box.X + 3, box.Y + 3, box.Width - 6, box.Height - 6),
                new Color(24, 32, 24));
            spriteBatch.DrawString(Assets.GameFont,
                sel.name + "  (" + (sel.unlocked ? GameText.Unlocked + " - " + sel.key : GameText.Locked) + ")",
                new Vector2(box.X + 12, box.Y + 6), Color.Gold,
                0f, Vector2.Zero, 0.9f, SpriteEffects.None, 0f);
            spriteBatch.DrawString(Assets.GameFont,
                TextHelper.Wrap(Assets.GameFont, sel.desc, (int)((box.Width - 24) / 0.85f)),
                new Vector2(box.X + 12, box.Y + 30), Color.White,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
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
                "   Coeurs " + Completion.CoeursCollected + "/" + Completion.CoeursTotal +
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

        // Bandeau bas de l'onglet Carte : les objets du donjon affiché
        // (carte, boussole, grande clé, petites clés), teintés aux
        // couleurs du donjon. Gris = pas encore trouvé.
        // Note : le compteur de petites clés est global dans le code
        // (player.KeyCount) ; il s'affiche sur la carte du donjon
        // concerné, là où les clés servent.
        private void DrawDungeonItems(SpriteBatch spriteBatch, Player player,
            bool hasMap, bool hasCompass, bool hasBigKey, Color tint)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            var strip = new Rectangle(90, 402, 600, 34);
            spriteBatch.Draw(Assets.Pixel, strip, new Color(58, 72, 58));
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(strip.X + 3, strip.Y + 3, strip.Width - 6, strip.Height - 6),
                new Color(24, 32, 24));
            var cells = new (string label, Texture2D icon, bool owned, int width)[]
            {
                (fr ? "Carte" : "Map", Assets.Prop("icone-carte"), hasMap, 130),
                (fr ? "Boussole" : "Compass", Assets.Prop("icone-boussole"), hasCompass, 150),
                (fr ? "Grande clé" : "Big key", Assets.Prop("icone-grande-cle"), hasBigKey, 160),
                ((fr ? "Petites clés x" : "Small keys x") + player.KeyCount,
                    Assets.Prop("icone-cle"), player.KeyCount > 0, 160),
            };
            int x = strip.X;
            foreach (var c in cells)
            {
                spriteBatch.Draw(c.icon, new Rectangle(x + 10, strip.Y + 4, 26, 26),
                    c.owned ? tint : Color.White * 0.22f);
                string label = (c.owned ? "[x] " : "[ ] ") + c.label;
                spriteBatch.DrawString(Assets.GameFont, label,
                    new Vector2(x + 40, strip.Y + 9),
                    c.owned ? Color.White : Color.White * 0.45f,
                    0f, Vector2.Zero, 0.8f, SpriteEffects.None, 0f);
                x += c.width;
            }
        }

        // ================= CARTE : MONDE + DONJONS =================
        // Hors donjon : carte du monde continue seulement.
        // Dans un donjon : sa carte (portes reelles, coffres, boss,
        // position), bascule vers le monde par le selecteur.
        // Zones visitees du monde : pas de suivi exterieur dans la
        // sauvegarde, donc deduit de la progression (rang de quete),
        // des salles de donjon visitees, des plaques decouvertes et
        // de la salle actuelle. Zone non visitee = brouillard "???"
        // (rien n'est revele d'avance, regle de Michael).

        private Rectangle MondeRect() => new Rectangle(78, 102, 112, 28);
        private Rectangle DonjonRect() => new Rectangle(590, 102, 112, 28);

        private static bool InDungeonRoom(string id) =>
            Dungeon.IsDungeonRoom(id) || Egouts.IsEgoutsRoom(id) ||
            Decharge.IsDechargeRoom(id) || Station.IsStationRoom(id) ||
            Entrepot.IsEntrepotRoom(id) || Tour.IsTourRoom(id);

        private static string RegionOf(string room)
        {
            if (room == null) return "";
            if (room.StartsWith("ruelle_")) return "ruelle";
            if (room.StartsWith("fromagerie_") || room == "cour_usine") return "fromagerie";
            if (room.StartsWith("route_")) return "route";
            if (room.StartsWith("village_")) return "village";
            if (room.StartsWith("egouts_")) return "egouts";
            if (room.StartsWith("nord_")) return "nord";
            if (room.StartsWith("decharge_")) return "decharge";
            if (room.StartsWith("marais_")) return "marais";
            if (room.StartsWith("station_")) return "station";
            if (room.StartsWith("ville_")) return "ville";
            if (room.StartsWith("entrepot_")) return "entrepot";
            if (room.StartsWith("tour")) return "tour"; // parvis + etages
            return "";
        }

        // MainStage n'est pas monotone (0,10-16,1-5,20-45) : rang reel
        private static int QuestRank()
        {
            int s = Quests.MainStage;
            if (s == 0) return 0;
            if (s >= 10 && s <= 16) return s - 9;      // fromagerie
            if (s >= 1 && s <= 5) return s + 7;        // route/village/fosse
            if (s >= 20 && s <= 45) return s - 7;      // egouts -> tour
            return 39;                                  // fin / retour libre
        }

        private static bool RegionVisited(string region)
        {
            if (RegionOf(Dungeon.CurrentRoom) == region) return true;
            foreach (var kv in FastTravel.Plaques)
                if (FastTravel.Discovered.Contains(kv.Key) && RegionOf(kv.Value.room) == region)
                    return true;
            int rank = QuestRank();
            switch (region)
            {
                case "ruelle": return true;
                case "fromagerie": return Dungeon.Visited.Count > 0 || rank >= 1;
                case "route": return rank >= 8;
                case "village": return rank >= 9;
                case "egouts": return Egouts.Visited.Count > 0 || rank >= 13;
                case "nord": return rank >= 21;
                case "decharge": return Decharge.Visited.Count > 0;
                case "marais": return rank >= 25;
                case "station": return Station.Visited.Count > 0;
                case "ville": return rank >= 30;
                case "entrepot": return Entrepot.Visited.Count > 0;
                case "tour": return Tour.Visited.Count > 0 || rank >= 35;
                default: return false;
            }
        }

        private void DrawCentered(SpriteBatch sb, string text, float cx, float y,
            Color color, float scale = 1f)
        {
            Vector2 t = Assets.GameFont.MeasureString(text) * scale;
            sb.DrawString(Assets.GameFont, text, new Vector2(cx - t.X / 2f, y),
                color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        private void DrawLine(SpriteBatch sb, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 1f) return;
            sb.Draw(Assets.Pixel, a, null, color,
                (float)System.Math.Atan2(d.Y, d.X), new Vector2(0f, 0.5f),
                new Vector2(len, width), SpriteEffects.None, 0f);
        }

        private void DrawDiamond(SpriteBatch sb, float cx, float cy, float size, Color color)
        {
            sb.Draw(Assets.Pixel, new Vector2(cx, cy), null, color,
                (float)(System.Math.PI / 4.0), new Vector2(0.5f, 0.5f),
                new Vector2(size, size), SpriteEffects.None, 0f);
        }

        // Marqueur joueur : losange or pulsant, coeur vert puant
        private void DrawPlayerMarker(SpriteBatch sb, float cx, float cy)
        {
            float pulse = 13f + 2.5f * (float)System.Math.Sin(
                System.Environment.TickCount / 180.0);
            DrawDiamond(sb, cx, cy, pulse, Color.Gold);
            DrawDiamond(sb, cx, cy, pulse * 0.55f, new Color(110, 225, 55));
        }

        private void DrawBlob(SpriteBatch sb, float cx, float cy, float rx, float ry, Color color)
        {
            for (float y = -ry; y <= ry; y += 4f)
            {
                float w = rx * (float)System.Math.Sqrt(
                    System.Math.Max(0.0, 1.0 - (y * y) / (ry * ry)));
                sb.Draw(Assets.Pixel,
                    new Rectangle((int)(cx - w), (int)(cy + y), (int)(w * 2f), 4), color);
            }
        }

        private void DrawMapTab(SpriteBatch spriteBatch, Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            bool inDungeon = InDungeonRoom(Dungeon.CurrentRoom);
            if (!inDungeon) mapView = 0;

            // Selecteur MONDE / DONJON (donjon grise hors donjon)
            var buttons = new (Rectangle r, string label, bool active, bool enabled)[]
            {
                (MondeRect(), fr ? "MONDE" : "WORLD", mapView == 0, true),
                (DonjonRect(), fr ? "DONJON" : "DUNGEON", mapView == 1, inDungeon),
            };
            foreach (var b in buttons)
            {
                spriteBatch.Draw(Assets.Pixel, b.r,
                    b.active ? Color.Gold : b.enabled ? new Color(88, 110, 70) : new Color(48, 54, 48));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(b.r.X + 3, b.r.Y + 3, b.r.Width - 6, b.r.Height - 6),
                    b.active ? new Color(45, 55, 30) : new Color(26, 34, 26));
                DrawCentered(spriteBatch, b.label, b.r.Center.X, b.r.Y + 6,
                    b.active ? Color.Gold
                    : b.enabled ? Color.White : Color.White * 0.35f, 0.9f);
            }

            if (mapView == 1 && inDungeon) DrawDungeonMap(spriteBatch, player);
            else DrawWorldMap(spriteBatch, player);
        }

        private void DrawWorldMap(SpriteBatch spriteBatch, Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            string current = RegionOf(Dungeon.CurrentRoom);

            // Geographie reelle : echine ouest->est (ruelle, route,
            // village, nord, marais, ville), donjons branches au nord
            // de leur zone, egouts en sous-sol sous le village, tour
            // a l'extremite est. Positions = connexions du jeu.
            var regions = new (string id, string name, float cx, float cy,
                float rx, float ry, Color color, string icon, float labelY)[]
            {
                ("ruelle", fr ? "RUELLE" : "ALLEY", 132, 318, 42, 30,
                    new Color(96, 84, 70), "dumpster-ferme", 352),
                ("fromagerie", fr ? "FROMAGERIE" : "CHEESE FACTORY", 132, 208, 50, 40,
                    new Color(150, 124, 52), "fromage", 252),
                ("route", "ROUTE", 228, 318, 42, 28,
                    new Color(104, 96, 62), "arbre-mort", 350),
                ("village", "VILLAGE", 324, 312, 46, 34,
                    new Color(84, 116, 58), "maison", 258),
                ("egouts", fr ? "ÉGOUTS" : "SEWERS", 324, 378, 54, 15,
                    new Color(38, 92, 88), "plaque-voyage", 370),
                ("nord", fr ? "NORD / HAMEAU" : "NORTH / HAMLET", 420, 318, 42, 30,
                    new Color(110, 92, 66), "tas-dechets", 352),
                ("decharge", fr ? "DÉCHARGE" : "DUMP", 445, 208, 42, 40,
                    new Color(138, 92, 48), "aimant", 252),
                ("marais", fr ? "MARAIS" : "SWAMP", 520, 318, 40, 30,
                    new Color(62, 104, 62), "buisson-mort", 352),
                ("station", "STATION", 525, 208, 42, 40,
                    new Color(52, 122, 104), "cuve", 252),
                ("ville", fr ? "VILLE" : "CITY", 600, 318, 40, 30,
                    new Color(96, 104, 122), "lampadaire", 352),
                ("entrepot", fr ? "ENTREPÔT" : "WAREHOUSE", 605, 208, 42, 40,
                    new Color(138, 92, 110), "caisses", 252),
                ("tour", "TOUR", 665, 242, 24, 76,
                    new Color(104, 88, 140), "statue-aspi", 326),
            };
            var byId = new System.Collections.Generic.Dictionary<string, int>();
            for (int i = 0; i < regions.Length; i++) byId[regions[i].id] = i;

            string title = fr ? "CARTE DU MONDE" : "WORLD MAP";
            if (byId.TryGetValue(current, out int ci))
                title += " - " + regions[ci].name;
            DrawCentered(spriteBatch, title, 390, 106, Color.Gold);

            // Panneau + masse terrestre continue + decor
            var panel = new Rectangle(90, 136, 600, 262);
            spriteBatch.Draw(Assets.Pixel, panel, new Color(58, 72, 58));
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(panel.X + 3, panel.Y + 3, panel.Width - 6, panel.Height - 6),
                new Color(20, 30, 26));
            DrawBlob(spriteBatch, 390, 268, 296, 126, new Color(34, 48, 34));
            DrawBlob(spriteBatch, 390, 262, 288, 120, new Color(40, 56, 38));
            // Mare acide au sud, collines au nord (decor deterministe)
            DrawBlob(spriteBatch, 210, 384, 90, 12, new Color(28, 70, 60));
            DrawBlob(spriteBatch, 560, 386, 110, 11, new Color(28, 70, 60));
            for (int i = 0; i < 26; i++)
            {
                int hx = 108 + (i * 173) % 560, hy = 146 + (i * 97) % 240;
                spriteBatch.Draw(Assets.Pixel, new Rectangle(hx, hy, 5, 3),
                    new Color(52, 72, 48));
            }
            DrawCentered(spriteBatch, "N", 108, 142, Color.White * 0.8f, 0.9f);
            DrawLine(spriteBatch, new Vector2(108, 166), new Vector2(108, 156), 2f,
                Color.White * 0.8f);

            // Routes reelles entre zones (seulement vers du visite :
            // le brouillard ne revele ni nom ni chemin)
            var roads = new (string a, string b)[]
            {
                ("ruelle", "fromagerie"), ("ruelle", "route"), ("fromagerie", "route"), ("route", "village"),
                ("village", "egouts"), ("village", "nord"), ("nord", "decharge"),
                ("decharge", "marais"), ("marais", "station"), ("station", "ville"),
                ("ville", "entrepot"), ("ville", "tour"),
            };
            foreach (var road in roads)
            {
                if (!RegionVisited(road.a) || !RegionVisited(road.b)) continue;
                var ra = regions[byId[road.a]];
                var rb = regions[byId[road.b]];
                DrawLine(spriteBatch, new Vector2(ra.cx, ra.cy),
                    new Vector2(rb.cx, rb.cy), 7f, new Color(74, 62, 44));
                DrawLine(spriteBatch, new Vector2(ra.cx, ra.cy),
                    new Vector2(rb.cx, rb.cy), 3f, new Color(122, 104, 72));
            }

            foreach (var r in regions)
            {
                bool visited = RegionVisited(r.id);
                bool isCurrent = r.id == current;
                Color fill = visited ? r.color : new Color(30, 38, 32);
                DrawBlob(spriteBatch, r.cx, r.cy + 3, r.rx, r.ry, new Color(16, 22, 16));
                DrawBlob(spriteBatch, r.cx, r.cy, r.rx, r.ry,
                    isCurrent ? Color.Gold : new Color(18, 26, 18));
                DrawBlob(spriteBatch, r.cx, r.cy, r.rx - 3, r.ry - 3, fill);
                DrawBlob(spriteBatch, r.cx - r.rx * 0.25f, r.cy - r.ry * 0.3f,
                    r.rx * 0.55f, r.ry * 0.45f,
                    visited ? fill * 1.18f : fill * 1.1f);
                if (r.id == "egouts")
                {
                    // Sous-sol : bordure pointillee, comme la carte donjon
                    for (int x = (int)(r.cx - r.rx); x < r.cx + r.rx; x += 12)
                    {
                        spriteBatch.Draw(Assets.Pixel, new Rectangle(x, (int)(r.cy - r.ry) - 2, 7, 3), Color.White * 0.55f);
                        spriteBatch.Draw(Assets.Pixel, new Rectangle(x, (int)(r.cy + r.ry) - 1, 7, 3), Color.White * 0.55f);
                    }
                }
                int iconSize = r.id == "egouts" ? 18 : 34;
                spriteBatch.Draw(Assets.Prop(r.icon),
                    new Rectangle((int)r.cx - iconSize / 2 - (r.id == "egouts" ? 38 : 0),
                        (int)r.cy - iconSize / 2 - (r.id == "egouts" ? 0 : 6),
                        iconSize, iconSize),
                    visited ? Color.White : Color.White * 0.18f);
                string label = visited ? r.name : "???";
                float ls = label.Length > 12 ? 0.68f : 0.8f;
                DrawCentered(spriteBatch, label, r.cx + (r.id == "egouts" ? 8 : 0),
                    r.id == "egouts" ? r.cy - 8 : r.labelY,
                    visited ? (isCurrent ? Color.Gold : Color.White)
                            : Color.White * 0.4f, ls);
                if (r.id == "egouts" && visited)
                    DrawCentered(spriteBatch, fr ? "(sous le village)" : "(under village)",
                        r.cx + 108, r.cy - 7, Color.White * 0.6f, 0.7f);

                // Plaques de voyage decouvertes de la zone
                int plaqueIndex = 0;
                foreach (var kv in FastTravel.Plaques)
                {
                    if (!FastTravel.Discovered.Contains(kv.Key)) continue;
                    if (RegionOf(kv.Value.room) != r.id) continue;
                    float px = r.cx + r.rx - 12 - plaqueIndex * 15;
                    float py = r.id == "egouts" ? r.cy + r.ry - 8 : r.cy - r.ry + 11;
                    DrawDiamond(spriteBatch, px, py, 11f, new Color(60, 48, 16));
                    DrawDiamond(spriteBatch, px, py, 8f,
                        FastTravel.Unlocked ? Color.Gold : Color.Gold * 0.45f);
                    plaqueIndex++;
                }
                if (isCurrent)
                    DrawPlayerMarker(spriteBatch,
                        r.cx - r.rx + 13, r.cy - r.ry + 12);
            }

            // Legende + etat du voyage rapide
            var strip = new Rectangle(90, 404, 600, 32);
            spriteBatch.Draw(Assets.Pixel, strip, new Color(58, 72, 58));
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(strip.X + 3, strip.Y + 3, strip.Width - 6, strip.Height - 6),
                new Color(24, 32, 24));
            DrawPlayerMarker(spriteBatch, 112, 420);
            spriteBatch.DrawString(Assets.GameFont, fr ? "Vous" : "You",
                new Vector2(124, 412), Color.White,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
            DrawDiamond(spriteBatch, 196, 420, 9f, Color.Gold);
            string plaqueText = (fr ? "Plaques " : "Plaques ")
                + FastTravel.Discovered.Count + "/" + Completion.PlaquesTotal
                + (FastTravel.Unlocked
                    ? (fr ? " (voyage actif)" : " (travel on)")
                    : (fr ? " (reseau endormi)" : " (network asleep)"));
            spriteBatch.DrawString(Assets.GameFont, plaqueText,
                new Vector2(208, 412), Color.White,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
            string hint = InDungeonRoom(Dungeon.CurrentRoom)
                ? (fr ? "Haut/Bas : carte du donjon" : "Up/Down: dungeon map")
                : (fr ? "Donjon : carte sur place" : "Dungeon: map on site");
            Vector2 hs = Assets.GameFont.MeasureString(hint) * 0.85f;
            spriteBatch.DrawString(Assets.GameFont, hint,
                new Vector2(678 - hs.X, 412), Color.White * 0.7f,
                0f, Vector2.Zero, 0.85f, SpriteEffects.None, 0f);
        }

        // Portes REELLES entre salles (releve des sorties de Rooms.cs).
        // Adjacentes sur la grille = porte dessinee sur le mur commun ;
        // non adjacentes = raccourci/conduit, ligne pointillee si les
        // deux salles sont visitees.
        private static readonly (string a, string b)[] DoorPairs =
        {
            ("fromagerie_-1_-1", "fromagerie_-1_0"), ("fromagerie_-1_0", "fromagerie_0_0"),
            ("fromagerie_-1_0", "fromagerie_atelier"), ("fromagerie_0_-1", "fromagerie_0_0"),
            ("fromagerie_0_0", "fromagerie_0_1"), ("fromagerie_0_0", "fromagerie_1_0"),
            ("fromagerie_0_0", "fromagerie_atelier"), ("fromagerie_0_1", "fromagerie_garde"),
            ("fromagerie_1_0", "fromagerie_2_0"), ("fromagerie_2_0", "fromagerie_cuves"),
            ("fromagerie_antichambre", "fromagerie_boss"), ("fromagerie_antichambre", "fromagerie_cleboss"),
            ("fromagerie_antichambre", "fromagerie_gaz"), ("fromagerie_boss", "fromagerie_tresor"),
            ("fromagerie_boussole", "fromagerie_chauffe"), ("fromagerie_carte", "fromagerie_garde"),
            ("fromagerie_carte", "fromagerie_mouches"), ("fromagerie_chauffe", "fromagerie_gaz"),
            ("fromagerie_cuves", "fromagerie_gaz"), ("fromagerie_cuves", "fromagerie_toiles"),
            ("fromagerie_egouts", "fromagerie_valves"), ("fromagerie_mouches", "fromagerie_toiles"),
            ("fromagerie_mouches", "fromagerie_valves"), ("fromagerie_secret", "fromagerie_valves"),
            ("egouts_antichambre", "egouts_boss"), ("egouts_antichambre", "egouts_grandecle"),
            ("egouts_boss", "egouts_tresor"), ("egouts_carte", "egouts_galerie"),
            ("egouts_carte", "egouts_valves"), ("egouts_dash", "egouts_plantes"),
            ("egouts_dash", "egouts_tresor"), ("egouts_entree", "egouts_hall"),
            ("egouts_fosse", "egouts_plantes"), ("egouts_fosse", "egouts_valves"),
            ("egouts_galerie", "egouts_hall"), ("egouts_grandecle", "egouts_valves"),
            ("egouts_hall", "egouts_plantes"), ("egouts_hall", "egouts_valves"),
            ("egouts_plantes", "egouts_secret_croute"),
            ("decharge_aimants", "decharge_hall"), ("decharge_aimants", "decharge_secret_croute"),
            ("decharge_antichambre", "decharge_boss"), ("decharge_antichambre", "decharge_grandecle"),
            ("decharge_antichambre", "decharge_grappin"), ("decharge_blocs", "decharge_fosse"),
            ("decharge_blocs", "decharge_grappin"), ("decharge_blocs", "decharge_hall"),
            ("decharge_boss", "decharge_tresor"), ("decharge_carte", "decharge_grandecle"),
            ("decharge_carte", "decharge_hall"), ("decharge_entree", "decharge_hall"),
            ("decharge_grappin", "decharge_secret_coeur"), ("decharge_grappin", "decharge_tresor"),
            ("station_acide", "station_hall"), ("station_acide", "station_secret_coeur"),
            ("station_antichambre", "station_bombes"), ("station_antichambre", "station_boss"),
            ("station_antichambre", "station_grandecle"), ("station_bombes", "station_charge"),
            ("station_bombes", "station_secret_croute"), ("station_bombes", "station_tresor"),
            ("station_boss", "station_tresor"), ("station_carte", "station_grandecle"),
            ("station_carte", "station_hall"), ("station_charge", "station_hall"),
            ("station_charge", "station_vannes"), ("station_entree", "station_hall"),
            ("entrepot_antichambre", "entrepot_boss"), ("entrepot_antichambre", "entrepot_grandecle"),
            ("entrepot_antichambre", "entrepot_sabotage"), ("entrepot_aura", "entrepot_hall"),
            ("entrepot_aura", "entrepot_sabotage"), ("entrepot_aura", "entrepot_vannes"),
            ("entrepot_boss", "entrepot_tresor"), ("entrepot_carte", "entrepot_grandecle"),
            ("entrepot_carte", "entrepot_hall"), ("entrepot_cuves", "entrepot_hall"),
            ("entrepot_cuves", "entrepot_secret_croute"), ("entrepot_entree", "entrepot_hall"),
            ("entrepot_sabotage", "entrepot_secret_coeur"), ("entrepot_sabotage", "entrepot_tresor"),
            ("tour1_ascenseur", "tour1_hall"), ("tour1_carte", "tour1_hall"),
            ("tour1_entree", "tour1_hall"), ("tour1_hall", "tour1_securite"),
            ("tour2_ascenseur", "tour2_hall"), ("tour2_entree", "tour2_hall"),
            ("tour2_galerie", "tour2_hall"), ("tour2_hall", "tour2_labo"),
            ("tour3_archive", "tour3_hall"), ("tour3_ascenseur", "tour3_hall"),
            ("tour3_cuves", "tour3_hall"), ("tour3_entree", "tour3_hall"),
            ("tour4_antichambre", "tour4_boss"), ("tour4_antichambre", "tour4_entree"),
            ("tour4_boss", "tour4_tresor"),
        };

        private static bool IsChestRoom(string id) =>
            id.EndsWith("_carte") || id.EndsWith("_boussole") ||
            id.EndsWith("_grandecle") || id.EndsWith("_tresor") ||
            id.EndsWith("_secret") || id.Contains("_secret_") ||
            id.EndsWith("_cleboss") || id == "egouts_galerie";

        private static string PrettyRoom(string id)
        {
            string s = id;
            foreach (string p in new[] { "fromagerie_", "egouts_", "decharge_",
                "station_", "entrepot_", "tour1_", "tour2_", "tour3_", "tour4_" })
                if (s.StartsWith(p)) { s = s.Substring(p.Length); break; }
            switch (id)
            {
                case "fromagerie_0_1": return "entree";
                case "fromagerie_0_0": return "hall";
                case "fromagerie_0_-1": return "stockage";
                case "fromagerie_-1_0": return "caisses";
                case "fromagerie_-1_-1": return "coeur secret";
                case "fromagerie_1_0": return "labo";
                case "fromagerie_2_0": return "arene";
            }
            return s.Replace('_', ' ');
        }

        // Une salle de carte donjon : ombre, mur, sol teinte, details,
        // coffre / boss / secret / plaque / entree / joueur.
        private void DrawMapCell(SpriteBatch sb, Rectangle r, string roomId,
            bool visited, bool hasMap, bool hasCompass, string bossRoom,
            string entranceRoom, Color tint)
        {
            if (!visited && !hasMap) return;
            bool current = roomId == Dungeon.CurrentRoom;
            bool secret = roomId.Contains("secret");
            sb.Draw(Assets.Pixel, new Rectangle(r.X + 3, r.Y + 4, r.Width, r.Height),
                new Color(10, 14, 10));
            sb.Draw(Assets.Pixel, r, current ? Color.Gold
                : visited ? (secret ? new Color(150, 110, 200) : tint)
                : new Color(64, 76, 64));
            var inner = new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6);
            sb.Draw(Assets.Pixel, inner, current ? new Color(92, 72, 22)
                : visited ? new Color(30, 44, 32) : new Color(24, 32, 26));
            if (visited)
            {
                // Sol : dalles + crasse deterministes (hash de la salle)
                int h = 0;
                foreach (char c in roomId) h = h * 31 + c;
                for (int i = 0; i < 4; i++)
                {
                    int dx = inner.X + 4 + System.Math.Abs(h >> (i * 5)) % System.Math.Max(1, inner.Width - 10);
                    int dy = inner.Y + 4 + System.Math.Abs(h >> (i * 3 + 2)) % System.Math.Max(1, inner.Height - 10);
                    sb.Draw(Assets.Pixel, new Rectangle(dx, dy, 5, 3),
                        tint * 0.45f);
                }
                sb.Draw(Assets.Pixel,
                    new Rectangle(inner.X, inner.Center.Y, inner.Width, 1),
                    Color.Black * 0.25f);
            }
            // Icone centrale : boss (boussole ou visite) > coffre > secret
            if (roomId == bossRoom && (hasCompass || visited))
            {
                DrawBlob(sb, r.Center.X, r.Center.Y, 13, 13, new Color(120, 24, 24));
                DrawBlob(sb, r.Center.X, r.Center.Y, 11, 11, new Color(180, 36, 36));
                DrawCentered(sb, "B", r.Center.X, r.Center.Y - 11, Color.White, 0.95f);
            }
            else if (IsChestRoom(roomId) && (visited || hasCompass))
            {
                int s = System.Math.Min(24, r.Height - 12);
                sb.Draw(Assets.Prop("coffre"),
                    new Rectangle(r.Center.X - s / 2, r.Center.Y - s / 2, s, s),
                    visited ? Color.White : Color.White * 0.55f);
                if (secret)
                    DrawCentered(sb, "?", r.Right - 9, r.Y + 2, new Color(210, 170, 255), 0.85f);
            }
            else if (secret && visited)
                DrawCentered(sb, "?", r.Center.X, r.Center.Y - 11, new Color(210, 170, 255));
            if (roomId.Contains("ascenseur") && visited)
                DrawCentered(sb, "^", r.Center.X, r.Center.Y - 8, Color.Gold);
            if (roomId == entranceRoom && visited)
                sb.Draw(Assets.Prop("porte"),
                    new Rectangle(r.X + 3, r.Bottom - 17, 14, 14), Color.White * 0.9f);
            // Plaque de voyage decouverte dans cette salle
            foreach (var kv in FastTravel.Plaques)
                if (kv.Value.room == roomId && FastTravel.Discovered.Contains(kv.Key))
                {
                    DrawDiamond(sb, r.Right - 10, r.Y + 10, 11f, new Color(60, 48, 16));
                    DrawDiamond(sb, r.Right - 10, r.Y + 10, 8f,
                        FastTravel.Unlocked ? Color.Gold : Color.Gold * 0.45f);
                }
            if (current) DrawPlayerMarker(sb, r.X + 11, r.Y + 11);
        }

        // Porte sur le mur commun de deux cases adjacentes
        private void DrawDoorSegment(SpriteBatch sb, Rectangle a, Rectangle b)
        {
            bool horizontal = a.Center.Y == b.Center.Y;
            int cx = (a.Center.X + b.Center.X) / 2;
            int cy = (a.Center.Y + b.Center.Y) / 2;
            var door = horizontal
                ? new Rectangle(cx - 4, cy - 11, 8, 22)
                : new Rectangle(cx - 11, cy - 4, 22, 8);
            sb.Draw(Assets.Pixel, new Rectangle(door.X - 1, door.Y - 1,
                door.Width + 2, door.Height + 2), new Color(40, 30, 16));
            sb.Draw(Assets.Pixel, door, new Color(196, 160, 92));
            sb.Draw(Assets.Pixel, horizontal
                ? new Rectangle(cx - 1, cy - 11, 2, 22)
                : new Rectangle(cx - 11, cy - 1, 22, 2), new Color(110, 82, 44));
        }

        private void DrawDottedLink(SpriteBatch sb, Vector2 a, Vector2 b, Color color)
        {
            float len = Vector2.Distance(a, b);
            int steps = System.Math.Max(2, (int)(len / 12f));
            for (int i = 1; i < steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                sb.Draw(Assets.Pixel, new Rectangle((int)p.X - 2, (int)p.Y - 2, 4, 4), color);
            }
        }

        // Rendu grille commun aux donjons (cases paysage 780x480 reduites)
        private void DrawDungeonGrid(SpriteBatch spriteBatch, Player player,
            string title,
            System.Collections.Generic.Dictionary<string, (int x, int y)> cells,
            System.Collections.Generic.HashSet<string> visited,
            bool hasMap, bool hasCompass, bool hasBigKey,
            string bossRoom, string entranceRoom, Color tint)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            DrawCentered(spriteBatch, title, 390, 106, Color.Gold);
            DrawCentered(spriteBatch,
                (fr ? "Salle actuelle : " : "Current room: ")
                + PrettyRoom(Dungeon.CurrentRoom)
                + (fr ? "   -   visitees " : "   -   visited ")
                + visited.Count + "/" + cells.Count,
                390, 128, Color.White * 0.75f, 0.8f);
            if (!hasMap && visited.Count == 0)
            {
                DrawCentered(spriteBatch,
                    fr ? "Tu n'as pas encore la carte de ce donjon..."
                       : "You don't have this dungeon's map yet...",
                    390, 250, Color.White * 0.7f);
                DrawDungeonItems(spriteBatch, player, hasMap, hasCompass, hasBigKey, tint);
                return;
            }
            int minX = 99, maxX = -99, minY = 99, maxY = -99;
            foreach (var kv in cells)
            {
                minX = System.Math.Min(minX, kv.Value.x); maxX = System.Math.Max(maxX, kv.Value.x);
                minY = System.Math.Min(minY, kv.Value.y); maxY = System.Math.Max(maxY, kv.Value.y);
            }
            int cols = maxX - minX + 1, rows = maxY - minY + 1;
            int gap = 6;
            float cellH = System.Math.Min((214f - (rows - 1) * gap) / rows,
                (540f - (cols - 1) * gap) / (cols * 1.35f));
            cellH = System.Math.Min(cellH, 66f);
            float cellW = cellH * 1.35f;
            int gridW = (int)(cols * cellW + (cols - 1) * gap);
            int gridH = (int)(rows * cellH + (rows - 1) * gap);
            int ox = 390 - gridW / 2, oy = 156 + (214 - gridH) / 2;
            Rectangle CellRect(string id)
            {
                var c = cells[id];
                return new Rectangle(
                    ox + (int)((c.x - minX) * (cellW + gap)),
                    oy + (int)((c.y - minY) * (cellH + gap)),
                    (int)cellW, (int)cellH);
            }
            // Fond de la grille
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(ox - 9, oy - 9, gridW + 18, gridH + 18), tint * 0.35f);
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(ox - 6, oy - 6, gridW + 12, gridH + 12),
                new Color(18, 26, 20));
            foreach (var kv in cells)
                DrawMapCell(spriteBatch, CellRect(kv.Key), kv.Key,
                    visited.Contains(kv.Key), hasMap, hasCompass,
                    bossRoom, entranceRoom, tint);
            // Portes reelles + raccourcis pointilles
            foreach (var pair in DoorPairs)
            {
                if (!cells.ContainsKey(pair.a) || !cells.ContainsKey(pair.b)) continue;
                bool knownA = visited.Contains(pair.a) || hasMap;
                bool knownB = visited.Contains(pair.b) || hasMap;
                if (!knownA || !knownB) continue;
                var ca = cells[pair.a];
                var cb = cells[pair.b];
                int manhattan = System.Math.Abs(ca.x - cb.x) + System.Math.Abs(ca.y - cb.y);
                if (manhattan == 1)
                    DrawDoorSegment(spriteBatch, CellRect(pair.a), CellRect(pair.b));
                else if (visited.Contains(pair.a) && visited.Contains(pair.b))
                    DrawDottedLink(spriteBatch,
                        new Vector2(CellRect(pair.a).Center.X, CellRect(pair.a).Center.Y),
                        new Vector2(CellRect(pair.b).Center.X, CellRect(pair.b).Center.Y),
                        Color.Gold * 0.55f);
            }
            DrawCentered(spriteBatch, fr
                ? "Or : vous - B : boss - coffre - porte entre salles - losange : plaque de voyage"
                : "Gold: you - B: boss - chest - door between rooms - diamond: travel plaque",
                390, 376, Color.White * 0.7f, 0.78f);
            DrawDungeonItems(spriteBatch, player, hasMap, hasCompass, hasBigKey, tint);
        }

        private void DrawDungeonMap(SpriteBatch spriteBatch, Player player)
        {
            // Seulement appele DANS un donjon : sa carte, jamais celle
            // d'un autre donjon ni un souvenir de progression.
            string room = Dungeon.CurrentRoom;
            if (Tour.IsTourRoom(room)) { DrawTourMap(spriteBatch, player); return; }
            if (Entrepot.IsEntrepotRoom(room))
            { DrawDungeonGrid(spriteBatch, player, "ENTREPOT PURIFY", Entrepot.MapCells,
                Entrepot.Visited, Entrepot.HasMap, Entrepot.HasCompass, Entrepot.HasBigKey,
                "entrepot_boss", "entrepot_entree", new Color(245, 170, 210)); return; }
            if (Station.IsStationRoom(room))
            { DrawDungeonGrid(spriteBatch, player, "STATION D'EPURATION", Station.MapCells,
                Station.Visited, Station.HasMap, Station.HasCompass, Station.HasBigKey,
                "station_boss", "station_entree", new Color(90, 220, 170)); return; }
            if (Decharge.IsDechargeRoom(room))
            { DrawDungeonGrid(spriteBatch, player, "GRANDE DECHARGE", Decharge.MapCells,
                Decharge.Visited, Decharge.HasMap, Decharge.HasCompass, Decharge.HasBigKey,
                "decharge_boss", "decharge_entree", new Color(240, 180, 90)); return; }
            if (Egouts.IsEgoutsRoom(room))
            { DrawDungeonGrid(spriteBatch, player, "LES EGOUTS", Egouts.MapCells,
                Egouts.Visited, Egouts.HasMap, Egouts.HasCompass, Egouts.HasBigKey,
                "egouts_boss", "egouts_entree", new Color(140, 255, 150)); return; }
            // Fromagerie + sous-sol egout-nord encadre a part (plan v3)
            DrawDungeonGrid(spriteBatch, player, "VIEILLE FROMAGERIE", Dungeon.MapCells,
                Dungeon.Visited, Dungeon.HasMap, Dungeon.HasCompass, Dungeon.HasBigKey,
                "fromagerie_boss", "fromagerie_0_1", new Color(255, 215, 120));
            bool basementVisited = Dungeon.Visited.Contains(Dungeon.BasementRoom);
            if (basementVisited || Dungeon.HasMap)
            {
                bool fr = GameText.CurrentLanguage == Language.French;
                var br = new Rectangle(574, 306, 132, 52);
                bool bCurrent = room == Dungeon.BasementRoom;
                spriteBatch.Draw(Assets.Pixel, br,
                    bCurrent ? Color.Gold : new Color(88, 110, 70));
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(br.X + 3, br.Y + 3, br.Width - 6, br.Height - 6),
                    bCurrent ? new Color(92, 72, 22) : new Color(26, 36, 28));
                for (int x = br.X; x < br.Right - 6; x += 12)
                    spriteBatch.Draw(Assets.Pixel, new Rectangle(x, br.Y - 4, 7, 3),
                        Color.White * 0.55f);
                DrawCentered(spriteBatch, fr ? "SOUS-SOL" : "BASEMENT",
                    br.Center.X, br.Y + 7, bCurrent ? Color.Gold : Color.White * 0.85f, 0.9f);
                DrawCentered(spriteBatch, "egout-nord", br.Center.X, br.Y + 28,
                    Color.White * 0.6f, 0.75f);
                if (bCurrent) DrawPlayerMarker(spriteBatch, br.X + 12, br.Y + 12);
            }
        }

        /// <summary>Tour PurifyCorp : 4 etages en colonnes ascendantes,
        /// fleches d'ascenseur entre etages, boss a la boussole.</summary>
        private void DrawTourMap(SpriteBatch spriteBatch, Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            DrawCentered(spriteBatch, "TOUR PURIFYCORP", 390, 106, Color.Gold);
            DrawCentered(spriteBatch,
                (fr ? "Salle actuelle : " : "Current room: ")
                + PrettyRoom(Dungeon.CurrentRoom)
                + (fr ? "   -   visitees " : "   -   visited ")
                + Tour.Visited.Count + "/" + Tour.MapCells.Count,
                390, 128, Color.White * 0.75f, 0.8f);
            if (!Tour.HasMap && Tour.Visited.Count == 0)
            {
                DrawCentered(spriteBatch,
                    fr ? "Tu n'as pas encore la carte de la Tour..."
                       : "You don't have the Tower map yet...",
                    390, 250, Color.White * 0.7f);
                DrawDungeonItems(spriteBatch, player, Tour.HasMap, Tour.HasCompass,
                    Tour.HasBigKey, new Color(190, 160, 255));
                return;
            }
            var tint = new Color(190, 160, 255);
            Rectangle TourCell(string id)
            {
                var c = Tour.MapCells[id];
                int floor = c.y / 3, localY = c.y % 3;
                int panelX = 102 + floor * 148;
                return new Rectangle(panelX + 8 + c.x * 42, 186 + localY * 58, 38, 52);
            }
            for (int floor = 0; floor < 4; floor++)
            {
                int panelX = 102 + floor * 148;
                var panel = new Rectangle(panelX, 148, 138, 222);
                spriteBatch.Draw(Assets.Pixel, panel, tint * 0.35f);
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(panel.X + 3, panel.Y + 3, panel.Width - 6, panel.Height - 6),
                    new Color(20, 24, 32));
                DrawCentered(spriteBatch, (fr ? "ETAGE " : "FLOOR ") + (floor + 1),
                    panel.Center.X, panel.Y + 8, Color.White * 0.85f, 0.9f);
                if (floor < 3)
                    DrawCentered(spriteBatch, ">", panel.Right + 5, 248, Color.Gold);
            }
            foreach (var kv in Tour.MapCells)
                DrawMapCell(spriteBatch, TourCell(kv.Key), kv.Key,
                    Tour.Visited.Contains(kv.Key), Tour.HasMap, Tour.HasCompass,
                    "tour4_boss", "tour1_entree", tint);
            foreach (var pair in DoorPairs)
            {
                if (!Tour.MapCells.ContainsKey(pair.a) || !Tour.MapCells.ContainsKey(pair.b)) continue;
                bool knownA = Tour.Visited.Contains(pair.a) || Tour.HasMap;
                bool knownB = Tour.Visited.Contains(pair.b) || Tour.HasMap;
                if (!knownA || !knownB) continue;
                var ca = Tour.MapCells[pair.a];
                var cb = Tour.MapCells[pair.b];
                if (ca.y / 3 != cb.y / 3) continue; // ascenseur = fleche entre panneaux
                if (System.Math.Abs(ca.x - cb.x) + System.Math.Abs(ca.y - cb.y) == 1)
                    DrawDoorSegment(spriteBatch, TourCell(pair.a), TourCell(pair.b));
            }
            DrawCentered(spriteBatch, fr
                ? "Ascenseurs (^) entre etages - Or : vous - B : boss - coffre - plaque de voyage"
                : "Lifts (^) between floors - Gold: you - B: boss - chest - travel plaque",
                390, 376, Color.White * 0.7f, 0.78f);
            DrawDungeonItems(spriteBatch, player, Tour.HasMap, Tour.HasCompass,
                Tour.HasBigKey, tint);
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
