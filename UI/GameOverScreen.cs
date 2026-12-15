using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace StinkyMan.UI
{
    public class GameOverScreen
    {
        private Texture2D pixel;
        private SpriteFont font;
        private float blinkTimer = 0f;

        private readonly string[] gameOverArt =
        {
            "1111001100100010111100011100100010111101110",
            "1000010010110110100000100010100010100001001",
            "1011011110101010111000100010100010111001110",
            "1001010010100010100000100010010100100001010",
            "1111010010100010111100011100001000111101001"
        };

        public GameOverScreen(GraphicsDevice gd, SpriteFont gameFont)
        {
            font = gameFont;
            pixel = new Texture2D(gd, 1, 1);
            pixel.SetData(new[] { Color.White });
        }

        public bool Update(GameTime gameTime)
        {
            blinkTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;
            KeyboardState ks = Keyboard.GetState();
            return ks.IsKeyDown(Keys.Enter) || ks.IsKeyDown(Keys.R);
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(pixel, new Rectangle(0, 0, Game1.VirtualWidth, Game1.VirtualHeight), Color.Black * 0.80f);
            spriteBatch.Draw(pixel, new Rectangle(130, 125, 520, 225), new Color(180, 30, 45));
            spriteBatch.Draw(pixel, new Rectangle(134, 129, 512, 217), new Color(20, 15, 20));

            int blockSize = 10;
            int startX = 175;
            int startY = 165;

            for (int row = 0; row < gameOverArt.Length; row++)
            {
                for (int col = 0; col < gameOverArt[row].Length; col++)
                {
                    if (gameOverArt[row][col] == '1')
                    {
                        spriteBatch.Draw(pixel, new Rectangle(startX + col * blockSize, startY + row * blockSize, blockSize - 1, blockSize - 1), new Color(235, 50, 60));
                    }
                }
            }

            if (((int)(blinkTimer * 3) % 2) == 0)
            {
                spriteBatch.Draw(pixel, new Rectangle(180, 272, 420, 34), Color.Gold);
                spriteBatch.Draw(pixel, new Rectangle(183, 275, 414, 28), new Color(40, 35, 15));

                string msg = GameText.PressEnterToRestart;
                Vector2 textSize = font.MeasureString(msg);
                Vector2 textPos = new Vector2(390 - textSize.X / 2f, 289 - textSize.Y / 2f);
                spriteBatch.DrawString(font, msg, textPos, Color.Gold);
            }
        }
    }
}
