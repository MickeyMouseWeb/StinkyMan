using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;

namespace StinkyMan.UI
{
    /// <summary>
    /// Écran titre animé : la ruelle en fond avec un lent travelling,
    /// des particules de puanteur qui montent, StinkyMan qui marche sur
    /// place, titre qui ondule. Menu : Continuer (si sauvegarde),
    /// Nouvelle partie, Options (langue, plein écran), Quitter.
    /// </summary>
    public class TitleScreen
    {
        public enum Action { None, NewGame, Continue, Quit, ToggleFullscreen }

        private float time = 0f;
        private bool waitForMouseRelease = false;
        private int selected = 0;
        private bool inOptions = false;
        private KeyboardState prevKeys;
        private MouseState prevMouse;
        private readonly Random rng = new Random();
        private readonly List<(Vector2 pos, float speed, float size)> particles =
            new List<(Vector2, float, float)>();

        public bool IsFullscreen { get; set; } = false;

        private string[] Items => inOptions
            ? new[]
            {
                GameText.LanguageOption,
                GameText.Fullscreen + " : " + (IsFullscreen ? GameText.On : GameText.Off),
                GameText.Back,
            }
            : SaveGame.Exists
                ? new[] { GameText.Continue, GameText.NewGame, GameText.Options, GameText.Quit }
                : new[] { GameText.NewGame, GameText.Options, GameText.Quit };

        public void Reset()
        {
            selected = 0;
            inOptions = false;
            prevKeys = Keyboard.GetState();
            prevMouse = Mouse.GetState();
        }

        public Action Update(GameTime gameTime, Matrix scaleMatrix)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            time += dt;
            if (waitForMouseRelease && Mouse.GetState().LeftButton == ButtonState.Released)
                waitForMouseRelease = false;

            // Particules de puanteur
            if (rng.NextDouble() < dt * 14)
                particles.Add((new Vector2(rng.Next(0, Game1.VirtualWidth), Game1.VirtualHeight + 10),
                    18f + (float)rng.NextDouble() * 30f, 2f + (float)rng.NextDouble() * 5f));
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var p = particles[i];
                p.pos.Y -= p.speed * dt;
                p.pos.X += (float)Math.Sin(time * 2f + i) * 12f * dt;
                if (p.pos.Y < -12) particles.RemoveAt(i);
                else particles[i] = p;
            }

            KeyboardState keys = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            KeyboardState prevK = prevKeys;
            string[] items = Items;

            bool Down(Keys k) => keys.IsKeyDown(k) && prevK.IsKeyUp(k);
            if (Down(Keys.Down) || Down(Keys.S)) { selected = (selected + 1) % items.Length; GameSounds.MenuClick?.Play(); }
            if (Down(Keys.Up) || Down(Keys.W) || Down(Keys.Z)) { selected = (selected + items.Length - 1) % items.Length; GameSounds.MenuClick?.Play(); }

            Vector2 virtualMouse = Vector2.Transform(new Vector2(mouse.X, mouse.Y), Matrix.Invert(scaleMatrix));
            bool clicked = !waitForMouseRelease && mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released;

            // Mettre a jour l'etat AVANT tout retour, sinon le meme clic
            // se redeclenche a chaque frame et traverse les ecrans.
            prevKeys = keys;
            prevMouse = mouse;

            for (int i = 0; i < items.Length; i++)
            {
                if (ItemRect(i, items.Length).Contains(virtualMouse))
                {
                    selected = i;
                    if (clicked) return Activate();
                }
            }

            if (Down(Keys.Enter) || Down(Keys.Space)) return Activate();
            if (keys.IsKeyDown(Keys.Escape) && inOptions) { inOptions = false; selected = 0; }
            return Action.None;
        }

        private Action Activate()
        {
            GameSounds.MenuClick?.Play();
            if (inOptions)
            {
                if (selected == 0) GameText.ToggleLanguage();
                else if (selected == 1) return Action.ToggleFullscreen;
                else { inOptions = false; selected = 0; waitForMouseRelease = true; }
                return Action.None;
            }

            string[] items = Items;
            string choice = items[selected];
            if (choice == GameText.Continue) return Action.Continue;
            if (choice == GameText.NewGame) return Action.NewGame;
            if (choice == GameText.Options) { inOptions = true; selected = 0; waitForMouseRelease = true; return Action.None; }
            return Action.Quit;
        }

        private Rectangle ItemRect(int i, int count)
        {
            int startY = 300 - (count - 3) * 26;
            return new Rectangle(240, startY + i * 52, 300, 42);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            // Fond : la ruelle, lent travelling horizontal, assombrie
            Texture2D bg = Assets.Background("ruelle_0_0");
            float pan = (float)Math.Sin(time * 0.11f) * 26f;
            spriteBatch.Draw(bg, new Rectangle((int)(-40 + pan), -24, Game1.VirtualWidth + 80, Game1.VirtualHeight + 48),
                new Color(105, 115, 105));
            spriteBatch.Draw(Assets.Pixel, new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight),
                Color.Black * 0.38f);

            // Particules vertes
            foreach (var p in particles)
                spriteBatch.Draw(Assets.Shadow, new Rectangle((int)p.pos.X, (int)p.pos.Y, (int)p.size * 3, (int)p.size * 3),
                    new Color(120, 230, 60) * 0.35f);

            // Titre qui ondule, ombre portée
            string title = "STINKYMAN";
            float scale = 3.2f;
            Vector2 size = Assets.GameFont.MeasureString(title) * scale;
            float bob = (float)Math.Sin(time * 1.6f) * 5f;
            Vector2 pos = new Vector2(390 - size.X / 2f, 62 + bob);
            spriteBatch.DrawString(Assets.GameFont, title, pos + new Vector2(4, 5),
                Color.Black * 0.75f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            spriteBatch.DrawString(Assets.GameFont, title, pos,
                new Color(140, 250, 70), 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

            // Sous-titre
            Vector2 subSize = Assets.GameFont.MeasureString(GameText.Subtitle);
            spriteBatch.DrawString(Assets.GameFont, GameText.Subtitle,
                new Vector2(390 - subSize.X / 2f, 62 + size.Y + 14 + bob), Color.Gold);

            // StinkyMan marche sur place sous le titre
            Texture2D sheet = Assets.StinkyMan;
            int fw = sheet.Width / 4, fh = sheet.Height / 4;
            int frame = (int)(time * 6) % 4;
            var src = new Rectangle(frame * fw, 0, fw, fh); // rangée face caméra
            float charScale = 0.34f;
            Vector2 charPos = new Vector2(390 - fw * charScale / 2f, 196 + (float)Math.Abs(Math.Sin(time * 6f)) * -3f);
            spriteBatch.Draw(sheet, charPos, src, Color.White, 0f, Vector2.Zero, charScale, SpriteEffects.None, 0f);

            // Menu
            string[] items = Items;
            for (int i = 0; i < items.Length; i++)
            {
                bool sel = i == selected;
                Rectangle btn = ItemRect(i, items.Length);
                spriteBatch.Draw(Assets.Pixel, btn, sel ? Color.Gold : new Color(20, 28, 20) * 0.85f);
                spriteBatch.Draw(Assets.Pixel,
                    new Rectangle(btn.X + 3, btn.Y + 3, btn.Width - 6, btn.Height - 6),
                    sel ? new Color(45, 55, 30) : new Color(24, 32, 24) * 0.9f);
                Vector2 txt = Assets.GameFont.MeasureString(items[i]);
                spriteBatch.DrawString(Assets.GameFont, items[i],
                    new Vector2(390 - txt.X / 2f, btn.Y + 21 - txt.Y / 2f),
                    sel ? Color.Gold : Color.White);
                if (sel)
                {
                    // Curseur fromage qui rebondit
                    Texture2D cheese = Assets.Prop("fromage");
                    float bounce = (float)Math.Abs(Math.Sin(time * 5f)) * 6f;
                    spriteBatch.Draw(cheese,
                        new Rectangle(btn.X - 44, btn.Y + 6 - (int)bounce, 34, 30), Color.White);
                }
            }

            // Pied de page
            Vector2 hint = Assets.GameFont.MeasureString(GameText.ControlsHint);
            spriteBatch.DrawString(Assets.GameFont, GameText.ControlsHint,
                new Vector2(390 - hint.X / 2f, Game1.VirtualHeight - 30), Color.White * 0.75f);
            spriteBatch.DrawString(Assets.GameFont, "v0.1",
                new Vector2(Game1.VirtualWidth - 44, Game1.VirtualHeight - 30), Color.White * 0.5f);
        }
    }
}
