using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.World
{
    /// <summary>
    /// Un objet du décor : sprite détouré posé au sol, trié par profondeur
    /// avec le joueur et les ennemis. L'ancrage au sol vient de trois couches :
    /// halo d'occlusion, ombre à la forme de la base, ligne de contact sombre.
    /// La collision est un rectangle aligné sur la base réelle de l'objet.
    /// </summary>
    public class Prop
    {
        public Texture2D Texture { get; set; }
        public string SpriteName { get; }
        public Vector2 Position { get; set; }   // coin haut-gauche, coords virtuelles
        public int Width { get; }
        public int Height => (int)(Width * (float)Texture.Height / Texture.Width);
        public bool Solid { get; set; } = true;
        public bool IsLockedGate { get; set; } = false;
        public bool Pushable { get; set; } = false;
        public float Rotation { get; set; } = 0f; // degrés
        public string Kind { get; set; } // web, brazier, lever, valve, chest-*, *gate, heavy
        public bool Lit { get; set; } = false;

        /// <summary>Grilles et portes : la collision couvre toute la hauteur,
        /// pas seulement la base comme un meuble.</summary>
        public bool BlocksFully { get; set; } = false;

        /// <summary>Collision seule, sans dessin (décor déjà dans le fond).</summary>
        public bool Invisible { get; set; } = false;
        public string WorldId { get; set; }

        public float BaseY => Position.Y + Height;

        public Rectangle Collider
        {
            get
            {
                if (BlocksFully)
                    return new Rectangle((int)Position.X, (int)Position.Y, Width, Height);

                int insetX = (int)(Width * 0.10f);
                int baseH = (int)(Height * 0.30f);
                return new Rectangle(
                    (int)Position.X + insetX,
                    (int)Position.Y + Height - baseH,
                    Width - insetX * 2,
                    baseH);
            }
        }

        public Prop(string spriteName, float x, float y, int width)
        {
            SpriteName = spriteName;
            Texture = Assets.Prop(spriteName);
            Position = new Vector2(x, y);
            Width = width;
        }

        /// <summary>Décors plats au sol : pas d'ombre portée 3D, ils sont
        /// déjà dans le plan du sol (plaques, dalle, débris, toile).</summary>
        public bool CastShadow => Kind != "plate"
            && SpriteName != "plaque-voyage" && SpriteName != "plaque-switch"
            && SpriteName != "dalle-vitesse" && SpriteName != "dechets"
            && SpriteName != "toile";

        public void Draw(SpriteBatch spriteBatch)
        {
            if (Invisible) return;
            int w = Width, h = Height;
            float cx = Position.X + w / 2f;
            float baseY = BaseY;

            if (CastShadow)
            {
                // 1) Halo d'occlusion : le sol s'assombrit autour de la base
                DrawEllipse(spriteBatch, cx, baseY - h * 0.04f, w * 0.62f, h * 0.16f, Color.Black * 0.34f);
                // 2) Ombre à la forme de la base
                DrawEllipse(spriteBatch, cx, baseY - h * 0.02f, w * 0.50f, h * 0.11f, Color.Black * 0.55f);
                // 3) Ligne de contact sombre exactement sous la base
                DrawEllipse(spriteBatch, cx, baseY, w * 0.44f, h * 0.06f, Color.Black * 0.82f);
            }

            if (Rotation == 0f)
                spriteBatch.Draw(Texture, new Rectangle((int)Position.X, (int)Position.Y, w, h), Color.White);
            else
                spriteBatch.Draw(Texture, new Vector2(cx, Position.Y + h / 2f), null, Color.White,
                    MathHelper.ToRadians(Rotation), new Vector2(Texture.Width / 2f, Texture.Height / 2f),
                    new Vector2(w / (float)Texture.Width, h / (float)Texture.Height),
                    SpriteEffects.None, 0f);
            if (Lit) // flamme du brasero allumé au rot
            {
                float fx = cx, fy = Position.Y + h * 0.22f;
                spriteBatch.Draw(Assets.Shadow, new Rectangle((int)fx - 22, (int)fy - 34, 44, 52), new Color(255, 120, 30) * 0.85f);
                spriteBatch.Draw(Assets.Shadow, new Rectangle((int)fx - 12, (int)fy - 22, 24, 34), new Color(255, 205, 80) * 0.95f);
            }
        }

        private void DrawEllipse(SpriteBatch spriteBatch, float cx, float cy, float radiusX, float radiusY, Color color)
        {
            var dest = new Rectangle(
                (int)(cx - radiusX), (int)(cy - radiusY),
                (int)(radiusX * 2), (int)(radiusY * 2));
            spriteBatch.Draw(Assets.Shadow, dest, color);
        }
    }
}
