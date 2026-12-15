using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    public class StinkyCloud : GameObject
    {
        public Vector2 Velocity { get; set; }
        public float LifeTime { get; set; }
        public float MaxLifeTime { get; }
        public int Damage { get; set; }
        public bool IsOffensive { get; set; }
        private float growthRate;

        public StinkyCloud(Texture2D texture, Vector2 startPosition, Vector2 velocity, float lifeTime, int damage, bool isOffensive, float initialScale = 0.22f, float growthRate = 1.35f)
            : base(texture, startPosition)
        {
            Velocity = velocity;
            LifeTime = lifeTime;
            MaxLifeTime = lifeTime;
            Damage = damage;
            IsOffensive = isOffensive;
            Scale = initialScale;
            this.growthRate = growthRate;
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            LifeTime -= dt;
            if (LifeTime <= 0f) { IsActive = false; return; }

            // Le nuage avance, ralentit progressivement dans l'air et gonfle en se dispersant
            Position += Velocity * dt;
            Velocity *= 0.96f;
            Scale += growthRate * dt;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
            {
                float lifeRatio = MathHelper.Clamp(LifeTime / MaxLifeTime, 0f, 1f);
                // Apparition douce puis disparition progressive en fondu
                float fade = lifeRatio > 0.8f ? (1f - lifeRatio) * 5f : lifeRatio;
                float maxAlpha = IsOffensive ? 0.65f : 0.28f;

                Color cloudColor = IsOffensive
                    ? Color.Lerp(new Color(85, 190, 45), new Color(155, 245, 75), lifeRatio)
                    : new Color(140, 200, 80);

                spriteBatch.Draw(
                    Texture,
                    Position,
                    null,
                    cloudColor * (fade * maxAlpha),
                    0f,
                    new Vector2(Texture.Width / 2f, Texture.Height / 2f),
                    Scale,
                    SpriteEffects.None,
                    0f
                );
            }
        }
    }
}
