using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Core
{
    /// <summary>
    /// Fabrique de textures procédurales : tout ce qui est dessiné par code
    /// plutôt que chargé depuis Content vit ici, à un seul endroit.
    /// </summary>
    public static class TextureFactory
    {
        /// <summary>
        /// Cercle doux à bords fondus, utilisé pour les nuages de puanteur
        /// et les projectiles ennemis (teinté au moment du Draw).
        /// </summary>
        public static Texture2D CreateSoftCircle(GraphicsDevice gd, int radius)
        {
            int d = radius * 2;
            Texture2D tex = new Texture2D(gd, d, d);
            Color[] data = new Color[d * d];

            for (int y = 0; y < d; y++)
            {
                for (int x = 0; x < d; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(radius, radius));
                    float falloff = MathHelper.Clamp(1f - dist / radius, 0f, 1f);
                    data[y * d + x] = Color.White * (falloff * falloff);
                }
            }

            tex.SetData(data);
            return tex;
        }

        /// <summary>Petite clé dorée 16x16 dessinée en pixel art dans le code.</summary>
        public static Texture2D CreateKeyTexture(GraphicsDevice gd)
        {
            string[] pattern =
            {
                "XXXXXXXXXXXXXXXX",
                "XXXXXOOOOOOXXXXX",
                "XXXXOYYYYYYOXXXX",
                "XXXOYYXXXXYYOXXX",
                "XXXOYXXXXXXYOXXX",
                "XXXOYYXXXXYYOXXX",
                "XXXXOYYYYYYOXXXX",
                "XXXXXOOYYOOXXXXX",
                "XXXXXXXOYOXXXXXX",
                "XXXXXXXOYOXXXXXX",
                "XXXXXXXOYYYOXXXX",
                "XXXXXXXOYOXXXXXX",
                "XXXXXXXOYYYOXXXX",
                "XXXXXXXOYOXXXXXX",
                "XXXXXXXXOXXXXXXX",
                "XXXXXXXXXXXXXXXX"
            };

            Texture2D tex = new Texture2D(gd, 16, 16);
            Color[] data = new Color[256];

            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    char c = pattern[y][x];
                    data[y * 16 + x] = c == 'O' ? new Color(90, 55, 10)
                                      : c == 'Y' ? new Color(255, 215, 40)
                                      : Color.Transparent;
                }
            }

            tex.SetData(data);
            return tex;
        }

    }
}
