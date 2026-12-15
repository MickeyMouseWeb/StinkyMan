using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    public class EnemyProjectile : GameObject
    {
        public Vector2 Velocity { get; set; }
        public float LifeTime { get; set; }
        public int StinkDamage { get; set; }
        public Color TintColor { get; set; }

        public EnemyProjectile(Texture2D texture, Vector2 startPosition, Vector2 velocity, float lifeTime, int damage, Color color)
            : base(texture, startPosition)
        {
            Velocity = velocity;
            LifeTime = lifeTime;
            StinkDamage = damage;
            TintColor = color;
            Scale = 0.35f;
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            LifeTime -= dt;
            if (LifeTime <= 0) { IsActive = false; return; }

            Position += Velocity * dt;
            Scale += 0.35f * dt;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
            {
                spriteBatch.Draw(Texture, Position, null, TintColor * 0.75f, 0f, new Vector2(Texture.Width / 2f, Texture.Height / 2f), Scale, SpriteEffects.None, 0f);
            }
        }
    }
}
