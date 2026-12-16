using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    /// <summary>
    /// Classe de base pour tous les éléments du jeu (Joueur, Ennemis, Nuages de gaz, Objets).
    /// </summary>
    public class GameObject
    {
        // Position actuelle de l'objet en pixels (X, Y) à l'écran
        public Vector2 Position { get; set; }

        // L'image ou la sprite sheet associée à cet objet
        public Texture2D Texture { get; set; }

        // Zone à découper dans la sprite sheet (null = affiche l'image complète)
        public Rectangle? SourceRectangle { get; set; } = null;

        // Facteur d'agrandissement ou de réduction (1.0f = taille originale, 0.25f = 4x plus petit)
        public float Scale { get; set; } = 1.0f;

        // Indique si l'objet est actif (s'il passe à false, il n'est plus dessiné et peut être supprimé)
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Zone de collision calculée automatiquement selon la position, la découpe et l'échelle.
        /// </summary>
        public virtual Rectangle Hitbox
        {
            get
            {
                if (Texture == null) return Rectangle.Empty;

                // Utilise la largeur/hauteur d'une frame si SourceRectangle existe, sinon toute l'image
                int width = (int)((SourceRectangle?.Width ?? Texture.Width) * Scale);
                int height = (int)((SourceRectangle?.Height ?? Texture.Height) * Scale);

                return new Rectangle((int)Position.X, (int)Position.Y, width, height);
            }
        }

        /// <summary>
        /// Constructeur de base appelé par toutes les classes enfants.
        /// </summary>
        public GameObject(Texture2D texture, Vector2 startPosition)
        {
            Texture = texture;
            Position = startPosition;
        }

        /// <summary>
        /// Logique mise à jour 60 fois par seconde (à surcharger dans les classes enfants).
        /// </summary>
        public virtual void Update(GameTime gameTime) { }

        /// <summary>
        /// Dessine l'objet à l'écran uniquement s'il est actif et possède une texture.
        /// </summary>
        public virtual void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
            {
                spriteBatch.Draw(
                    Texture,
                    Position,
                    SourceRectangle,
                    Color.White,
                    0f,
                    Vector2.Zero,
                    Scale,
                    SpriteEffects.None,
                    0f
                );
            }
        }
    }
}
