using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;
using StinkyMan.Entities;

namespace StinkyMan.UI
{
    public class Hud
    {
        private Texture2D pixel;
        private Texture2D keyIcon;
        private SpriteFont font;
        private bool wasBadBreathUnlocked = false;
        private readonly Queue<(string text, Color color)> bannerQueue = new Queue<(string, Color)>();
        private (string text, Color color) currentBanner;
        private string currentBannerWrapped = null;
        private float bannerTimer = 0f;
        private string commentText = null;
        private float commentTimer = 0f;
        // Pensées de StinkyMan : file d'attente, jamais deux bulles à la fois
        private readonly Queue<string> thoughtQueue = new Queue<string>();
        public bool BubbleBusy => commentTimer > 0 || thoughtQueue.Count > 0;

        public Hud(GraphicsDevice graphicsDevice, SpriteFont gameFont)
        {
            font = gameFont;
            pixel = Assets.Pixel;
            keyIcon = Assets.Prop("icone-cle");
        }

        public void Update(GameTime gameTime, Player player)
        {
            float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (player.HasBadBreath && !wasBadBreathUnlocked)
            {
                wasBadBreathUnlocked = true;
                EnqueueBanner(GameText.BadBreathUnlocked, Color.Gold);
            }

            if (bannerTimer > 0) bannerTimer -= deltaTime;
            else if (bannerQueue.Count > 0)
            {
                currentBanner = bannerQueue.Dequeue();
                currentBannerWrapped = TextHelper.Wrap(font, currentBanner.text, 420);
                bannerTimer = 4f;
            }
            if (commentTimer > 0) commentTimer -= deltaTime;
            else if (thoughtQueue.Count > 0)
            {
                commentText = TextHelper.Wrap(font, thoughtQueue.Dequeue(), 300);
                commentTimer = 6.5f;
            }
        }

        /// <summary>Bulle de pensée de StinkyMan au-dessus de sa tête
        /// (commentaires d'ambiance, courte).</summary>
        public void ShowComment(string text)
        {
            if (BubbleBusy) return; // une pensée utile passe avant l'ambiance
            commentText = TextHelper.Wrap(font, text, 300);
            commentTimer = 4.5f;
        }

        /// <summary>Pensée qui dit quoi faire (remplace le suivi de quête
        /// HUD retiré) : en file si une bulle est déjà affichée, lue
        /// plus longtemps parce qu'elle porte la direction.</summary>
        public void ShowThought(string text)
        {
            if (text == null) return;
            if (commentTimer > 0) { thoughtQueue.Enqueue(text); return; }
            commentText = TextHelper.Wrap(font, text, 300);
            commentTimer = 6.5f;
        }

        /// <summary>Affiche une bannière d'objectif pendant quelques secondes.</summary>
        public void ShowObjective(string text) => EnqueueBanner(text, Color.White);

        /// <summary>File d'attente unique : jamais deux bannières superposées.</summary>
        public void EnqueueBanner(string text, Color color)
        {
            if (bannerTimer > 0 && currentBanner.text == text) return;
            foreach (var b in bannerQueue) if (b.text == text) return;
            bannerQueue.Enqueue((text, color));
        }

        public void Draw(SpriteBatch spriteBatch, Player player)
        {
            int barX = 16;
            int barY = 12;
            int maxBarWidth = 160;
            int barHeight = 18;

            spriteBatch.Draw(pixel, new Rectangle(barX - 2, barY - 2, maxBarWidth + 4, barHeight + 4), Color.Black);
            spriteBatch.Draw(pixel, new Rectangle(barX, barY, maxBarWidth, barHeight), new Color(40, 40, 40));

            float ratio = MathHelper.Clamp(player.StinkMeter / player.MaxStink, 0f, 1f);
            int currentWidth = (int)(maxBarWidth * ratio);
            Color stinkColor = ratio > 0.3f ? new Color(110, 225, 55) : Color.OrangeRed;
            spriteBatch.Draw(pixel, new Rectangle(barX, barY, currentWidth, barHeight), stinkColor);

            // Texte localisé centré + valeur réelle (le max grandit avec
            // les coeurs : l'ancien affichage supposait 100)
            string stinkText = GameText.StinkLabel + " " + (int)player.StinkMeter +
                "/" + (int)player.MaxStink;
            Vector2 labelSize = font.MeasureString(stinkText);
            float labelScale = System.Math.Min(1f, (maxBarWidth - 8) / labelSize.X);
            spriteBatch.DrawString(font, stinkText,
                new Vector2(barX + (maxBarWidth - labelSize.X * labelScale) / 2f,
                    barY + (barHeight - labelSize.Y * labelScale) / 2f),
                Color.Black, 0f, Vector2.Zero, labelScale, SpriteEffects.None, 0f);

            // Icône de clé dorée + compteur texte (les carrés par clé
            // empiétaient sur les capsules dès 4 clés)
            int keyStartX = 195;
            spriteBatch.Draw(keyIcon, new Rectangle(keyStartX, 9, 24, 24), Color.White);
            spriteBatch.DrawString(font, "x" + player.KeyCount,
                new Vector2(keyStartX + 27, 12), Color.Gold);

            // Capsules et canettes : positions dynamiques selon la
            // largeur des compteurs (x1000+ ne chevauche plus rien)
            spriteBatch.Draw(Assets.Capsule, new Rectangle(270, 8, 26, 26), Color.White);
            string capsulesText = "x" + player.Capsules;
            spriteBatch.DrawString(font, capsulesText, new Vector2(300, 12), Color.Gold);
            int canetteX = System.Math.Max(352,
                300 + (int)font.MeasureString(capsulesText).X + 8);
            spriteBatch.Draw(Assets.Canette, new Rectangle(canetteX, 6, 22, 28), Color.White);
            string sodasText = "x" + player.Sodas;
            spriteBatch.DrawString(font, sodasText,
                new Vector2(canetteX + 26, 12), Color.White);

            // Croûtes de fromage x/12 (complétion, jalon 8)
            if (player.Croutes > 0)
            {
                int crouteX = System.Math.Max(424, canetteX + 26
                    + (int)font.MeasureString(sodasText).X + 10);
                spriteBatch.Draw(Assets.Prop("icone-croute"),
                    new Rectangle(crouteX, 8, 26, 26), Color.White);
                spriteBatch.DrawString(font, player.Croutes + "/" + Completion.CroutesTotal,
                    new Vector2(crouteX + 30, 12), new Color(255, 200, 90));
            }

            // Boost soda actif : barre rouge sous la puanteur
            if (player.SodaBoosted)
            {
                spriteBatch.Draw(pixel, new Rectangle(barX - 2, barY + 22, maxBarWidth + 4, 10), Color.Black);
                spriteBatch.Draw(pixel, new Rectangle(barX, barY + 24, (int)(maxBarWidth * player.SodaBoostTimer / 20f), 6), Color.Red);
            }

            // Bulle de pensée : nuage pâle au-dessus de StinkyMan, petits
            // ronds qui descendent vers sa tête. C'est elle qui dit quoi
            // faire depuis le retrait du suivi de quête en haut à droite.
            if (commentTimer > 0 && commentText != null)
            {
                Vector2 cs = font.MeasureString(commentText);
                float bx = MathHelper.Clamp(player.Position.X + 32 - cs.X / 2f, 8, Game1.VirtualWidth - cs.X - 24);
                float by = MathHelper.Clamp(player.Position.Y - 44 - cs.Y, 40, Game1.VirtualHeight - cs.Y - 30);
                var cloud = new Rectangle((int)bx - 10, (int)by - 8, (int)cs.X + 20, (int)cs.Y + 16);
                spriteBatch.Draw(pixel, cloud, new Color(30, 45, 25));
                spriteBatch.Draw(pixel, new Rectangle(cloud.X + 2, cloud.Y + 2,
                    cloud.Width - 4, cloud.Height - 4), new Color(238, 246, 214) * 0.96f);
                // Ronds de pensée vers la tête du joueur
                float hx = MathHelper.Clamp(player.Position.X + 32, cloud.X + 16, cloud.Right - 16);
                spriteBatch.Draw(pixel, new Rectangle((int)hx - 6, cloud.Bottom + 3, 12, 9),
                    new Color(238, 246, 214) * 0.96f);
                spriteBatch.Draw(pixel, new Rectangle((int)hx - 3, cloud.Bottom + 15, 7, 6),
                    new Color(238, 246, 214) * 0.96f);
                spriteBatch.DrawString(font, commentText, new Vector2(bx, by), new Color(28, 42, 22));
            }

            // ---- Outil actif CLIC DROIT (chantier B) ----
            // Grande case en haut à droite : l'outil équipé, son nom,
            // sa recharge et son stock. À sa gauche, la mini-rangée des
            // outils possédés (molette/Tab pour cycler, l'actif est
            // encadré d'or) puis la case du rot (clic gauche).
            Texture2D ToolIcon(ActiveTool tool) => tool switch
            {
                ActiveTool.Pet => Assets.Prop("icone-pet"),
                ActiveTool.Grappin => Assets.Prop("icone-grappin"),
                ActiveTool.Charge => Assets.Prop("icone-bottes"),
                ActiveTool.Bombes => Assets.Prop("bombe-camembert"),
                ActiveTool.Aura => Assets.Prop("aura"),
                ActiveTool.Coca => Assets.Canette,
                _ => null,
            };

            var ownedTools = player.OwnedTools();
            int slotSize = 48;
            int slotX = Game1.VirtualWidth - slotSize - 10;
            int slotY = 8;
            // Bord droit de la mini-rangée / case rot (sans outil, la
            // case rot reste collée au bord droit comme avant)
            int rowRight = ownedTools.Count > 0 ? slotX - 10 : Game1.VirtualWidth - 16;

            if (ownedTools.Count > 0)
            {
                ActiveTool active = Equipment.ActiveTool;
                bool ready = player.ActiveToolReady;
                // Pulse au changement d'outil, flash rouge au refus
                int grow = (int)(player.ToolSwitchPulse * 7f);
                var slot = new Rectangle(slotX - grow / 2, slotY - grow / 2,
                    slotSize + grow, slotSize + grow);
                Color border = ready ? Color.Gold : new Color(110, 110, 110);
                if (player.ToolRefusePulse > 0f)
                    border = Color.Lerp(border, Color.Red, player.ToolRefusePulse);
                spriteBatch.Draw(pixel, new Rectangle(slot.X - 3, slot.Y - 3,
                    slot.Width + 6, slot.Height + 6), Color.Black);
                spriteBatch.Draw(pixel, slot, border);
                spriteBatch.Draw(pixel, new Rectangle(slot.X + 3, slot.Y + 3,
                    slot.Width - 6, slot.Height - 6), new Color(26, 34, 24));
                Texture2D icon = ToolIcon(active);
                if (icon != null)
                {
                    Color iconTint = ready ? Color.White : Color.White * 0.45f;
                    if (active == ActiveTool.Aura && player.IsAuraActive)
                        iconTint = new Color(170, 255, 140);
                    if (active == ActiveTool.Coca && player.SodaBoosted)
                        iconTint = new Color(255, 190, 170);
                    if (active == ActiveTool.Charge && player.IsCharging)
                        iconTint = new Color(255, 205, 120);
                    spriteBatch.Draw(icon, new Rectangle(slot.X + 6, slot.Y + 6,
                        slot.Width - 12, slot.Height - 12), iconTint);
                }
                // Recharge : voile sombre qui descend + jauge sous la case
                float cdRatio = player.ActiveToolCooldownRatio;
                if (cdRatio < 1f)
                {
                    int veilH = (int)((slot.Height - 6) * (1f - cdRatio));
                    spriteBatch.Draw(pixel, new Rectangle(slot.X + 3, slot.Y + 3,
                        slot.Width - 6, veilH), Color.Black * 0.55f);
                    spriteBatch.Draw(pixel, new Rectangle(slotX, slotY + slotSize + 4,
                        slotSize, 5), Color.Black);
                    spriteBatch.Draw(pixel, new Rectangle(slotX, slotY + slotSize + 4,
                        (int)(slotSize * cdRatio), 5), Color.Gold);
                }
                // Stock (bombes / canettes) en badge coin haut-droit
                int stock = active == ActiveTool.Bombes ? player.BombCount
                    : active == ActiveTool.Coca ? player.Sodas : -1;
                if (stock >= 0)
                {
                    string stockText = "x" + stock;
                    Vector2 ss = font.MeasureString(stockText);
                    var badge = new Rectangle(slot.Right - (int)ss.X - 8, slot.Y - 6,
                        (int)ss.X + 8, (int)ss.Y + 2);
                    spriteBatch.Draw(pixel, badge, Color.Black);
                    spriteBatch.DrawString(font, stockText,
                        new Vector2(badge.X + 4, badge.Y + 1),
                        stock > 0 ? Color.Gold : Color.Red);
                }
                // Nom de l'outil + rappel du bouton, sous la case
                string toolName = Equipment.ToolLabel(active);
                Vector2 ns = font.MeasureString(toolName);
                float nameScale = System.Math.Min(0.85f, 118f / ns.X);
                spriteBatch.DrawString(font, toolName,
                    new Vector2(slotX + slotSize - ns.X * nameScale,
                        slotY + slotSize + 11),
                    ready ? Color.White : Color.White * 0.55f,
                    0f, Vector2.Zero, nameScale, SpriteEffects.None, 0f);
                string hint = active == ActiveTool.Charge && player.IsCharging
                    ? "BOTTES " + System.Math.Ceiling(player.BootsTimer) + "s"
                    : "CLIC DROIT";
                Vector2 hs = font.MeasureString(hint);
                spriteBatch.DrawString(font, hint,
                    new Vector2(slotX + slotSize - hs.X * 0.55f,
                        slotY + slotSize + 11 + ns.Y * nameScale),
                    new Color(170, 220, 150) * 0.85f,
                    0f, Vector2.Zero, 0.55f, SpriteEffects.None, 0f);

                // Mini-rangée des outils possédés, dans l'ordre du cycle
                if (ownedTools.Count >= 2)
                {
                    int mini = 24, gap = 4;
                    int totalW = ownedTools.Count * mini + (ownedTools.Count - 1) * gap;
                    int mx = rowRight - totalW;
                    int my = slotY + (slotSize - mini) / 2;
                    foreach (var tool in ownedTools)
                    {
                        bool isActive = tool == active;
                        spriteBatch.Draw(pixel, new Rectangle(mx - 2, my - 2,
                            mini + 4, mini + 4),
                            isActive ? Color.Gold : Color.Black);
                        spriteBatch.Draw(pixel, new Rectangle(mx, my, mini, mini),
                            new Color(30, 30, 30));
                        Texture2D miniIcon = ToolIcon(tool);
                        if (miniIcon != null)
                            spriteBatch.Draw(miniIcon,
                                new Rectangle(mx + 2, my + 2, mini - 4, mini - 4),
                                isActive ? Color.White : Color.White * 0.45f);
                        mx += mini + gap;
                    }
                    rowRight -= totalW + 10;
                }
            }

            // Case rot (clic gauche maintenu), à gauche de l'outil actif
            if (player.HasBadBreath)
            {
                int rotX = rowRight - 30;
                spriteBatch.Draw(pixel, new Rectangle(rotX - 2, slotY + 7, 34, 34), Color.Black);
                spriteBatch.Draw(pixel, new Rectangle(rotX, slotY + 9, 30, 30), new Color(30, 30, 30));
                spriteBatch.Draw(Assets.Prop("icone-haleine"),
                    new Rectangle(rotX + 2, slotY + 11, 26, 26),
                    player.SodaBoosted ? new Color(190, 255, 220) : Color.White);
            }

            // Bannière unique en bas centre, file FIFO
            if (bannerTimer > 0 && currentBanner.text != null)
            {
                string wrapped = currentBannerWrapped ?? currentBanner.text;
                Vector2 size = font.MeasureString(wrapped);
                int bw = (int)size.X + 36, bh = (int)size.Y + 18;
                int bx = (Game1.VirtualWidth - bw) / 2, by = Game1.VirtualHeight - bh - 18;
                spriteBatch.Draw(pixel, new Rectangle(bx, by, bw, bh), Color.Gold);
                spriteBatch.Draw(pixel, new Rectangle(bx + 3, by + 3, bw - 6, bh - 6), new Color(20, 35, 20));
                spriteBatch.DrawString(font, wrapped,
                    new Vector2(bx + (bw - size.X) / 2f, by + (bh - size.Y) / 2f), currentBanner.color);
            }
        }

    }
}
