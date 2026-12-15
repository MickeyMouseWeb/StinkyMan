using System.Text;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.UI
{
    public static class TextHelper
    {
        /// <summary>Retour à la ligne automatique sur une largeur max en pixels.</summary>
        public static string Wrap(SpriteFont font, string text, float maxWidth)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var result = new StringBuilder();
            float lineWidth = 0;
            foreach (string word in text.Split(' '))
            {
                float w = font.MeasureString(word + " ").X;
                if (lineWidth + w > maxWidth && lineWidth > 0)
                {
                    result.Append('\n');
                    lineWidth = 0;
                }
                result.Append(word).Append(' ');
                lineWidth += w;
            }
            return result.ToString().TrimEnd();
        }
    }
}
