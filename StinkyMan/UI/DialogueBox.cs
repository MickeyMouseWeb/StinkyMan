using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;

namespace StinkyMan.UI
{
    /// <summary>
    /// Boîte de dialogue réutilisable : panneau en bas de l'écran, nom du
    /// personnage, texte qui s'écrit lettre par lettre.
    /// Entrée / Espace / clic : complète la ligne, puis passe à la suivante.
    /// </summary>
    public class DialogueBox
    {
        private const float CharsPerSecond = 45f;
        private const int PanelMargin = 16;
        private const int PanelHeight = 92;

        private readonly Queue<(string speaker, string text)> lines = new Queue<(string, string)>();
        private string currentSpeaker = "";
        private string currentText = "";
        private string wrappedText = ""; // pré-découpé : aucun saut de mot
        private float charTimer = 0f;
        private int visibleChars = 0;
        private float blinkTimer = 0f;
        private KeyboardState prevKeys;
        private MouseState prevMouse;

        public bool IsActive => currentText.Length > 0 || lines.Count > 0;

        /// <summary>Lignes encore a afficher, ligne courante incluse.</summary>
        public int LinesRemaining => lines.Count + (currentText.Length > 0 ? 1 : 0);

        public void Enqueue(string speaker, string text)
        {
            bool starting = currentText.Length == 0 && lines.Count == 0;
            lines.Enqueue((speaker, text));
            if (currentText.Length == 0) NextLine();
            if (starting)
            {
                // Touche/clic encore maintenu à l'ouverture : ne pas
                // sauter la première ligne
                prevKeys = Keyboard.GetState();
                prevMouse = Mouse.GetState();
            }
        }

        private void NextLine()
        {
            if (lines.Count == 0)
            {
                currentSpeaker = "";
                currentText = "";
                wrappedText = "";
                return;
            }

            (currentSpeaker, currentText) = lines.Dequeue();
            // Découpage calculé une fois sur le texte complet : pendant
            // la frappe, chaque mot reste sur sa ligne finale
            wrappedText = WrapText(currentText,
                Game1.VirtualWidth - PanelMargin * 2 - 28);
            visibleChars = 0;
            charTimer = 0f;
        }

        public void Update(GameTime gameTime)
        {
            if (!IsActive) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            blinkTimer += dt;

            if (visibleChars < currentText.Length)
            {
                charTimer += dt;
                visibleChars = System.Math.Min(
                    currentText.Length,
                    visibleChars + (int)(charTimer * CharsPerSecond));
                if (visibleChars >= currentText.Length) charTimer = 0f;
                else charTimer -= (int)(charTimer * CharsPerSecond) / CharsPerSecond;
            }

            KeyboardState keys = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();

            bool advance =
                (keys.IsKeyDown(Keys.Enter) && prevKeys.IsKeyUp(Keys.Enter)) ||
                (keys.IsKeyDown(Keys.Space) && prevKeys.IsKeyUp(Keys.Space)) ||
                (mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released);

            prevKeys = keys;
            prevMouse = mouse;

            if (!advance) return;

            if (visibleChars < currentText.Length)
                visibleChars = currentText.Length;   // premier appui : affiche tout
            else
                NextLine();                           // deuxième appui : ligne suivante
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (!IsActive) return;

            int panelX = PanelMargin;
            int panelY = Game1.VirtualHeight - PanelHeight - PanelMargin;
            int panelW = Game1.VirtualWidth - PanelMargin * 2;

            // Cadre doré + fond sombre, même langage visuel que les menus
            spriteBatch.Draw(Assets.Pixel, new Rectangle(panelX - 2, panelY - 2, panelW + 4, PanelHeight + 4), Color.Gold);
            spriteBatch.Draw(Assets.Pixel, new Rectangle(panelX, panelY, panelW, PanelHeight), new Color(20, 28, 20, 235));

            // Nom du personnage
            spriteBatch.DrawString(
                Assets.GameFont,
                currentSpeaker,
                new Vector2(panelX + 14, panelY + 8),
                new Color(130, 245, 70));

            // Texte visible : préfixe du texte pré-découpé
            string wrapped = wrappedText.Substring(0,
                System.Math.Min(visibleChars, wrappedText.Length));
            spriteBatch.DrawString(
                Assets.GameFont,
                wrapped,
                new Vector2(panelX + 14, panelY + 34),
                Color.White);

            // Flèche "continuer" clignotante quand la ligne est complète
            if (visibleChars >= currentText.Length && ((int)(blinkTimer * 2.5f) % 2) == 0)
            {
                spriteBatch.DrawString(
                    Assets.GameFont,
                    "v",
                    new Vector2(panelX + panelW - 30, panelY + PanelHeight - 28),
                    Color.Gold);
            }
        }

        private string WrapText(string text, float maxWidth)
        {
            string[] words = text.Split(' ');
            string line = "";
            string result = "";

            foreach (string word in words)
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (Assets.GameFont.MeasureString(candidate).X > maxWidth && line.Length > 0)
                {
                    result += line + "\n";
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            return result + line;
        }
    }
}
