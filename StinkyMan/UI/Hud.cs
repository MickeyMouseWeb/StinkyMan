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
        private string questRaw = null;      // cache du suivi de quête
        private string questWrapped = null;  // (pas de Wrap par frame)
        private float commentTimer = 0f;

        public Hud(GraphicsDevice graphicsDevice, SpriteFont gameFont)
        {
            font = gameFont;
            pixel = Assets.Pixel;
            keyIcon = Assets.KeyIcon;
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
            // Suivi de quête : wrap recalculé seulement quand l'objectif change
            if (questRaw != Quests.MainObjective)
            {
                questRaw = Quests.MainObjective;
                questWrapped = TextHelper.Wrap(font, questRaw, 430);
            }
        }

        /// <summary>Bulle de commentaire de StinkyMan au-dessus de sa tête.</summary>
        public void ShowComment(string text)
        {
            commentText = TextHelper.Wrap(font, text, 250);
            commentTimer = 4.5f;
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
            // les cœurs : l'ancien affichage supposait 100)
            string stinkText = GameText.StinkLabel + " " + (int)player.StinkMeter +
                "/" + (int)player.MaxStink;
            Vector2 labelSize = font.MeasureString(stinkText);
            spriteBatch.DrawString(font, stinkText, new Vector2(barX + (maxBarWidth - labelSize.X) / 2f, barY + (barHeight - labelSize.Y) / 2f), Color.Black);

            // Icône de clé dorée + compteur
            int keyStartX = 195;
            spriteBatch.Draw(keyIcon, new Rectangle(keyStartX, 9, 24, 24), Color.White);
            for (int i = 0; i < player.KeyCount; i++)
            {
                spriteBatch.Draw(pixel, new Rectangle(keyStartX + 30 + (i * 14), 15, 10, 12), Color.Gold);
            }

            

            // Capsules et canettes
            spriteBatch.Draw(Assets.Capsule, new Rectangle(270, 8, 26, 26), Color.White);
            spriteBatch.DrawString(font, "x" + player.Capsules, new Vector2(300, 12), Color.Gold);
            spriteBatch.Draw(Assets.Canette, new Rectangle(352, 6, 22, 28), Color.White);
            spriteBatch.DrawString(font, "x" + player.Sodas, new Vector2(378, 12), Color.White);

            // Croûtes de fromage x/12 (complétion, jalon 8)
            if (player.Croutes > 0)
            {
                spriteBatch.Draw(Assets.Prop("fromage"), new Rectangle(424, 8, 26, 26), Color.White);
                spriteBatch.DrawString(font, player.Croutes + "/" + Completion.CroutesTotal,
                    new Vector2(454, 12), new Color(255, 200, 90));
            }

            // Boost soda actif : barre rouge sous la puanteur
            if (player.SodaBoosted)
            {
                spriteBatch.Draw(pixel, new Rectangle(barX - 2, barY + 22, maxBarWidth + 4, 10), Color.Black);
                spriteBatch.Draw(pixel, new Rectangle(barX, barY + 24, (int)(maxBarWidth * player.SodaBoostTimer / 20f), 6), Color.Red);
            }

            // Bulle de commentaire
            if (commentTimer > 0 && commentText != null)
            {
                Vector2 cs = font.MeasureString(commentText);
                float bx = MathHelper.Clamp(player.Position.X + 32 - cs.X / 2f, 8, Game1.VirtualWidth - cs.X - 24);
                float by = MathHelper.Clamp(player.Position.Y - 30 - cs.Y, 40, Game1.VirtualHeight - cs.Y - 16);
                spriteBatch.Draw(pixel, new Rectangle((int)bx - 8, (int)by - 6, (int)cs.X + 16, (int)cs.Y + 12), Color.Black * 0.85f);
                spriteBatch.DrawString(font, commentText, new Vector2(bx, by), new Color(200, 255, 170));
            }

            // Suivi de quête principale, sous les cases pouvoir : borné en
            // largeur (wrap) pour ne jamais déborder ni couvrir le HUD
            string quest = questWrapped ?? Quests.MainObjective;
            Vector2 qs = font.MeasureString(quest);
            spriteBatch.Draw(pixel, new Rectangle(Game1.VirtualWidth - (int)qs.X - 24, 48,
                (int)qs.X + 16, (int)qs.Y + 8), Color.Black * 0.65f);
            spriteBatch.DrawString(font, quest, new Vector2(Game1.VirtualWidth - qs.X - 16, 52), Color.Gold);

            // Case pouvoir en haut à droite
            int powerBoxX = Game1.VirtualWidth - 48;
            int powerBoxY = 8;
            spriteBatch.Draw(pixel, new Rectangle(powerBoxX - 2, powerBoxY - 2, 34, 34), Color.Black);
            spriteBatch.Draw(pixel, new Rectangle(powerBoxX, powerBoxY, 30, 30), new Color(30, 30, 30));

            if (player.HasBadBreath)
            {
                spriteBatch.Draw(pixel, new Rectangle(powerBoxX + 6, powerBoxY + 8, 18, 14), new Color(110, 225, 55));
                spriteBatch.Draw(pixel, new Rectangle(powerBoxX + 10, powerBoxY + 5, 10, 20), new Color(150, 250, 90));
            }

            // Case Pet Propulsif (dash Maj) à gauche du rot, recharge 0,8 s
            if (player.HasDash)
            {
                int dashX = powerBoxX - 40;
                spriteBatch.Draw(pixel, new Rectangle(dashX - 2, powerBoxY - 2, 34, 34), Color.Black);
                spriteBatch.Draw(pixel, new Rectangle(dashX, powerBoxY, 30, 30), new Color(30, 30, 30));
                bool ready = player.DashCooldownRatio >= 1f;
                Color pet = ready ? new Color(240, 200, 80) : new Color(110, 96, 60);
                // Nuage de pet + chevrons de vitesse
                spriteBatch.Draw(pixel, new Rectangle(dashX + 4, powerBoxY + 12, 12, 9), pet);
                spriteBatch.Draw(pixel, new Rectangle(dashX + 17, powerBoxY + 8, 9, 5), pet);
                spriteBatch.Draw(pixel, new Rectangle(dashX + 17, powerBoxY + 17, 9, 5), pet);
                // Jauge de recharge sous la case
                spriteBatch.Draw(pixel, new Rectangle(dashX, powerBoxY + 32, 30, 4), Color.Black);
                spriteBatch.Draw(pixel, new Rectangle(dashX, powerBoxY + 32,
                    (int)(30 * player.DashCooldownRatio), 4), pet);
            }

            // Cases jalon 6 : grappin (L), charge (F), bombes (B + stock)
            int j6x = powerBoxX - 80;
            void PowerBox(string label, Color col)
            {
                spriteBatch.Draw(pixel, new Rectangle(j6x - 2, powerBoxY - 2, 34, 34), Color.Black);
                spriteBatch.Draw(pixel, new Rectangle(j6x, powerBoxY, 30, 30), new Color(30, 30, 30));
                Vector2 ls = font.MeasureString(label);
                spriteBatch.DrawString(font, label,
                    new Vector2(j6x + 15 - ls.X / 2f, powerBoxY + 6), col);
                j6x -= 40;
            }
            if (player.HasGrapple) PowerBox("L", new Color(120, 220, 90));
            if (player.HasCharge) PowerBox("F", new Color(240, 190, 90));
            if (player.HasBombes) PowerBox("B" + player.BombCount, new Color(250, 230, 150));
            if (player.HasAura)
                PowerBox("G", player.IsAuraActive ? new Color(170, 255, 140)
                    : player.AuraCooldownRatio >= 1f ? new Color(120, 220, 90)
                    : new Color(80, 110, 70));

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
