using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.Entities;

namespace StinkyMan.UI
{
    /// <summary>Boutique du marchand : acheter avec des capsules. Flèches + Entrée, Échap pour partir.</summary>
    public class ShopScreen
    {
        public bool IsOpen { get; private set; } = false;
        private bool forgeMode = false;
        private int selected = 0;
        private KeyboardState prevKeys;
        private MouseState prevMouse;
        private string message = "";
        private float messageTimer = 0f;

        private (string name, int price, Texture2D icon)[] Items => forgeMode ? new[]
        {
            // Forge de pelle de Bruno (jalon 6) : rouillée -> chantier -> dorée
            (GameText.CurrentLanguage == Language.French ? "PELLE DE CHANTIER (rot x1,5)" : "WORK SHOVEL (burp x1.5)", 60, Assets.Prop("pelle")),
            (GameText.CurrentLanguage == Language.French ? "PELLE DOREE DE COMPOST (rot x2)" : "GOLDEN COMPOST SHOVEL (burp x2)", 120, Assets.Prop("pelle")),
            (GameText.CurrentLanguage == Language.French ? "BOMBES CAMEMBERT x3" : "CAMEMBERT BOMBS x3", 10, Assets.Prop("bombe-camembert")),
        } : new[]
        {
            (GameText.SodaItem, 5, Assets.Canette),
            (GameText.CurrentLanguage == Language.French ? "FROMAGE SOIN" : "HEALING CHEESE", 8, Assets.Prop("fromage")),
            (GameText.KeyItem, 15, Assets.KeyIcon),
        };

        public void Open() => OpenMode(false);
        public void OpenForge() => OpenMode(true);
        private void OpenMode(bool forge)
        {
            forgeMode = forge;
            IsOpen = true;
            selected = 0;
            message = "";
            prevKeys = Keyboard.GetState();
            prevMouse = Mouse.GetState();
        }

        public void Update(GameTime gameTime, Player player, Matrix scaleMatrix)
        {
            if (!IsOpen) return;
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (messageTimer > 0f) messageTimer -= dt;

            KeyboardState keys = Keyboard.GetState();
            MouseState mouse = Mouse.GetState();
            KeyboardState prevK = prevKeys;
            MouseState prevM = prevMouse;
            prevKeys = keys;
            prevMouse = mouse;

            bool Down(Keys k) => keys.IsKeyDown(k) && prevK.IsKeyUp(k);
            bool clicked = mouse.LeftButton == ButtonState.Pressed && prevM.LeftButton == ButtonState.Released;

            if (Down(Keys.Escape) || Down(Keys.E)) { IsOpen = false; return; }
            if (Down(Keys.Down) || Down(Keys.S)) selected = (selected + 1) % 3;
            if (Down(Keys.Up) || Down(Keys.W) || Down(Keys.Z)) selected = (selected + 2) % 3;

            Vector2 vm = Vector2.Transform(new Vector2(mouse.X, mouse.Y), Matrix.Invert(scaleMatrix));
            for (int i = 0; i < 3; i++)
            {
                if (ItemRect(i).Contains(vm))
                {
                    selected = i;
                    if (clicked) Buy(player);
                }
            }
            if (Down(Keys.Enter) || Down(Keys.Space)) Buy(player);
        }

        private void Buy(Player player)
        {
            var item = Items[selected];
            bool fr = GameText.CurrentLanguage == Language.French;
            if (player.Capsules < item.price)
            {
                message = fr ? "Pas assez de capsules, mon petit puant." : "Not enough caps, my stinky friend.";
                messageTimer = 2.5f;
                return;
            }
            if (forgeMode)
            {
                string refus = null;
                if (selected == 0 && player.PelleLevel >= 2) refus = fr ? "Ta pelle est déjà reforgée, tas de fumier." : "Your shovel is already reforged.";
                else if (selected == 0 && player.PelleLevel < 1) refus = fr ? "Il te faut d'abord la pelle rouillée. Parle-moi après les égouts." : "You need the rusty shovel first.";
                else if (selected == 1 && player.PelleLevel < 2) refus = fr ? "D'abord la pelle de chantier, petit puant." : "Work shovel first.";
                else if (selected == 1 && player.PelleLevel >= 3) refus = fr ? "Elle est déjà dorée. Elle pue l'or." : "Already golden. It stinks of gold.";
                else if (selected == 2 && !player.HasBombes) refus = fr ? "Des bombes ? Trouve d'abord les Bombes Camembert." : "Find the Camembert Bombs first.";
                else if (selected == 2 && player.BombCount >= 9) refus = fr ? "Ton sac à bombes est déjà plein, tas de fumier !" : "Your bomb bag is already full!";
                if (refus != null) { message = refus; messageTimer = 2.5f; return; }
            }
            if (!forgeMode && selected == 1 && player.StinkMeter >= player.MaxStink)
            {
                message = fr ? "Tu pues déjà au maximum, mon petit puant !" : "Your stink is already full!";
                messageTimer = 2.5f;
                return;
            }
            player.Capsules -= item.price;
            if (forgeMode && selected == 0) player.PelleLevel = 2;
            else if (forgeMode && selected == 1) player.PelleLevel = 3;
            else if (forgeMode && selected == 2)
                player.BombCount = System.Math.Min(9, player.BombCount + 3);
            else if (selected == 0) player.Sodas++;
            else if (selected == 1)
                // Soin boutique : suit la jauge max comme le fromage au sol
                player.StinkMeter = MathHelper.Min(player.MaxStink,
                    player.StinkMeter + System.Math.Max(50f, player.MaxStink * 0.35f));
            else player.KeyCount++;
            GameSounds.KeyPickup?.Play();
            message = fr ? "Plaisir de faire affaire avec toi. Loin de mon nez." : "Pleasure doing business. Far from my nose.";
            messageTimer = 2.5f;
        }

        private Rectangle ItemRect(int i) => new Rectangle(190, 170 + i * 64, 400, 52);

        public void Draw(SpriteBatch spriteBatch, Player player)
        {
            if (!IsOpen) return;
            bool fr = GameText.CurrentLanguage == Language.French;

            spriteBatch.Draw(Assets.Pixel, new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight), Color.Black * 0.72f);
            spriteBatch.Draw(Assets.Pixel, new Rectangle(150, 70, 480, 340), Color.Gold);
            spriteBatch.Draw(Assets.Pixel, new Rectangle(154, 74, 472, 332), new Color(26, 32, 24));

            string title = forgeMode ? (fr ? "FORGE DE BRUNO" : "BRUNO'S FORGE") : (fr ? "BOUTIQUE DE GASPARD" : "GASPARD'S SHOP");
            Vector2 t = Assets.GameFont.MeasureString(title);
            spriteBatch.DrawString(Assets.GameFont, title, new Vector2(390 - t.X / 2f, 92), Color.Gold);

            spriteBatch.Draw(Assets.Capsule, new Rectangle(330, 122, 26, 26), Color.White);
            spriteBatch.DrawString(Assets.GameFont, "x" + player.Capsules, new Vector2(362, 126), Color.Gold);

            var items = Items;
            for (int i = 0; i < items.Length; i++)
            {
                Rectangle r = ItemRect(i);
                bool sel = i == selected;
                spriteBatch.Draw(Assets.Pixel, r, sel ? Color.Gold : new Color(58, 72, 58));
                spriteBatch.Draw(Assets.Pixel, new Rectangle(r.X + 3, r.Y + 3, r.Width - 6, r.Height - 6),
                    sel ? new Color(45, 55, 30) : new Color(28, 36, 28));
                spriteBatch.Draw(items[i].icon, new Rectangle(r.X + 12, r.Y + 8, 36, 36), Color.White);
                spriteBatch.DrawString(Assets.GameFont, items[i].name, new Vector2(r.X + 62, r.Y + 16),
                    sel ? Color.Gold : Color.White);
                spriteBatch.Draw(Assets.Capsule, new Rectangle(r.Right - 86, r.Y + 13, 26, 26), Color.White);
                spriteBatch.DrawString(Assets.GameFont, items[i].price.ToString(), new Vector2(r.Right - 54, r.Y + 16), Color.Gold);
            }

            string footer = messageTimer > 0f ? message
                : (fr ? "ENTREE : acheter    ECHAP : partir" : "ENTER: buy    ESC: leave");
            Vector2 f = Assets.GameFont.MeasureString(footer);
            spriteBatch.DrawString(Assets.GameFont, footer, new Vector2(390 - f.X / 2f, 378), Color.White * 0.85f);
        }
    }
}
