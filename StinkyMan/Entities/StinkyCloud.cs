using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Entities
{
    /// <summary>Styles de particules de StinkyMan : chaque compétence a
    /// SA signature visuelle, impossible à confondre (demande Michael
    /// 2026-12-15, animations d'utilisation distinctes).
    /// Rot = volutes vertes tourbillonnantes ; SodaBubbles = bulles
    /// pétillantes turquoise ; PetTrail = anneaux de pet jaune-vert
    /// derrière ; ChargeChunks = éclats orange anguleux au sol ;
    /// AuraRing = anneau de spores qui s'étend ; GrappleVine = liane
    /// verte filante ; BombPuff = bouffée jaune fromage ; SodaFizz =
    /// bulles qui montent quand il boit sa canette.</summary>
    public enum CloudStyle
    {
        Rot, SodaBubbles, PetTrail, ChargeChunks,
        AuraRing, GrappleVine, BombPuff, SodaFizz
    }

    public class StinkyCloud : GameObject
    {
        public CloudStyle Style { get; set; } = CloudStyle.Rot;
        private float bubblePhase = 0f;
        private float rotation = 0f;
        private float spinSpeed = 0f;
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
            // Rotation propre à chaque particule (volutes du rot, éclats
            // de charge) : déterministe-ish via la position de départ,
            // pas besoin d'un Random partagé.
            spinSpeed = ((int)(startPosition.X * 7 + startPosition.Y * 13) % 5 - 2) * 1.6f;
            rotation = (startPosition.X + startPosition.Y) * 0.05f;
        }


        /// <summary>Sprite dessiné centré sur Position (origin au centre) :
        /// la hitbox doit l'être aussi, pas décalée bas-droite.</summary>
        public override Rectangle Hitbox
        {
            get
            {
                if (Texture == null) return Rectangle.Empty;
                int w = (int)(Texture.Width * Scale);
                int h = (int)(Texture.Height * Scale);
                return new Rectangle((int)(Position.X - w / 2f),
                    (int)(Position.Y - h / 2f), w, h);
            }
        }

        public override void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            LifeTime -= dt;
            if (LifeTime <= 0f) { IsActive = false; return; }
            bubblePhase += dt * 14f;
            rotation += spinSpeed * dt;

            // Le nuage avance, ralentit progressivement dans l'air et gonfle en se dispersant
            Position += Velocity * dt;
            switch (Style)
            {
                // Bulles de soda : elles filent plus loin, presque sans frein,
                // et montent en pétillant (demande Michael : coca = bulles + portée)
                case CloudStyle.SodaBubbles:
                    Velocity *= 0.995f;
                    Position += new Vector2((float)System.Math.Sin(bubblePhase) * 26f * dt, -34f * dt);
                    break;
                // Rot : volutes qui tourbillonnent perpendiculairement au jet
                case CloudStyle.Rot when IsOffensive:
                    Velocity *= 0.96f;
                    if (Velocity.LengthSquared() > 1f)
                    {
                        Vector2 perp = new Vector2(-Velocity.Y, Velocity.X);
                        perp.Normalize();
                        Position += perp * (float)System.Math.Sin(bubblePhase * 0.9f) * 30f * dt;
                    }
                    break;
                // Pet : l'anneau reste presque sur place et se dissipe,
                // c'est StinkyMan qui file devant
                case CloudStyle.PetTrail:
                    Velocity *= 0.88f;
                    break;
                // Charge : les éclats retombent vite au sol (gravité)
                case CloudStyle.ChargeChunks:
                    Velocity *= 0.94f;
                    Velocity += new Vector2(0, 320f * dt);
                    rotation += 9f * dt;
                    break;
                // Aura : l'anneau s'étend autour du corps, ne voyage pas
                case CloudStyle.AuraRing:
                    Velocity *= 0.80f;
                    break;
                // Grappin : la liane file droit, presque sans frein
                case CloudStyle.GrappleVine:
                    Velocity *= 0.995f;
                    break;
                // Bombe posée : bouffée fromage qui monte doucement
                case CloudStyle.BombPuff:
                    Velocity *= 0.92f;
                    Position += new Vector2(0, -16f * dt);
                    break;
                // Canette bue : bulles qui montent en zigzag
                case CloudStyle.SodaFizz:
                    Velocity *= 0.96f;
                    Position += new Vector2((float)System.Math.Sin(bubblePhase * 1.7f) * 34f * dt, -52f * dt);
                    break;
                default:
                    Velocity *= 0.96f;
                    break;
            }
            Scale += growthRate * dt;
        }

        private void DrawPuff(SpriteBatch spriteBatch, Vector2 pos, Color color, float scale, float rot = 0f)
        {
            spriteBatch.Draw(Texture, pos, null, color, rot,
                new Vector2(Texture.Width / 2f, Texture.Height / 2f),
                scale, SpriteEffects.None, 0f);
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (!IsActive || Texture == null) return;

            float lifeRatio = MathHelper.Clamp(LifeTime / MaxLifeTime, 0f, 1f);
            // Apparition douce puis disparition progressive en fondu
            float fade = lifeRatio > 0.8f ? (1f - lifeRatio) * 5f : lifeRatio;
            float maxAlpha = IsOffensive ? 0.65f : 0.28f;

            switch (Style)
            {
                case CloudStyle.PetTrail:
                {
                    // Anneau de pet : couronne de bouffées jaune-vert,
                    // centre plus clair — on voit le « rond » du pet
                    // derrière lui pendant le dash.
                    float r = Texture.Width * Scale * 0.42f;
                    Color ring = Color.Lerp(new Color(190, 210, 60),
                        new Color(240, 235, 120), lifeRatio);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = rotation + i * MathHelper.TwoPi / 6f;
                        var p = Position + new Vector2(
                            (float)System.Math.Cos(a) * r,
                            (float)System.Math.Sin(a) * r * 0.8f);
                        DrawPuff(spriteBatch, p, ring * (fade * 0.55f), Scale * 0.55f);
                    }
                    DrawPuff(spriteBatch, Position,
                        new Color(225, 240, 140) * (fade * 0.35f), Scale * 0.7f);
                    return;
                }
                case CloudStyle.ChargeChunks:
                {
                    // Éclats de roquefort : formes anguleuses orange qui
                    // tournent et retombent — rien à voir avec un nuage.
                    Color chunk = Color.Lerp(new Color(205, 120, 35),
                        new Color(250, 200, 85), lifeRatio);
                    spriteBatch.Draw(Texture, Position, null,
                        chunk * (fade * 0.9f), rotation,
                        new Vector2(Texture.Width / 2f, Texture.Height / 2f),
                        new Vector2(Scale * 0.9f, Scale * 0.38f),
                        SpriteEffects.None, 0f);
                    DrawPuff(spriteBatch, Position,
                        new Color(255, 225, 150) * (fade * 0.8f), Scale * 0.30f);
                    return;
                }
                case CloudStyle.AuraRing:
                {
                    // Anneau de spores : cercle de points verts qui
                    // s'étend et s'estompe autour de StinkyMan.
                    float r = Texture.Width * Scale * 0.5f;
                    Color spore = Color.Lerp(new Color(90, 200, 90),
                        new Color(190, 255, 150), lifeRatio);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = rotation * 0.4f + i * MathHelper.TwoPi / 10f;
                        var p = Position + new Vector2(
                            (float)System.Math.Cos(a) * r,
                            (float)System.Math.Sin(a) * r * 0.72f);
                        DrawPuff(spriteBatch, p, spore * (fade * 0.75f), Scale * 0.22f);
                    }
                    return;
                }
                case CloudStyle.GrappleVine:
                {
                    // Liane filante : traînée verte étirée dans le sens
                    // du lancer, avec feuilles.
                    float ang = Velocity.LengthSquared() > 1f
                        ? (float)System.Math.Atan2(Velocity.Y, Velocity.X) : 0f;
                    spriteBatch.Draw(Texture, Position, null,
                        new Color(80, 190, 70) * (fade * 0.85f), ang,
                        new Vector2(Texture.Width / 2f, Texture.Height / 2f),
                        new Vector2(Scale * 1.5f, Scale * 0.32f),
                        SpriteEffects.None, 0f);
                    DrawPuff(spriteBatch, Position,
                        new Color(170, 240, 120) * (fade * 0.9f), Scale * 0.35f);
                    return;
                }
                case CloudStyle.BombPuff:
                {
                    // Bouffée camembert : jaune pâle, croûte orange au bord.
                    DrawPuff(spriteBatch, Position,
                        new Color(245, 205, 110) * (fade * 0.55f), Scale);
                    DrawPuff(spriteBatch, Position - new Vector2(0, Texture.Height * Scale * 0.12f),
                        new Color(255, 240, 190) * (fade * 0.6f), Scale * 0.65f);
                    return;
                }
                case CloudStyle.SodaFizz:
                {
                    // Bulles de coca qui montent : anneaux clairs rosés.
                    DrawPuff(spriteBatch, Position,
                        new Color(255, 215, 200) * (fade * 0.75f), Scale);
                    DrawPuff(spriteBatch, Position - new Vector2(Scale * 6f, Scale * 6f),
                        Color.White * (fade * 0.9f), Scale * 0.4f);
                    return;
                }
            }

            Color cloudColor = Style == CloudStyle.SodaBubbles
                ? Color.Lerp(new Color(70, 220, 190), new Color(190, 255, 120), lifeRatio)
                : IsOffensive
                ? Color.Lerp(new Color(85, 190, 45), new Color(155, 245, 75), lifeRatio)
                : new Color(140, 200, 80);

            // Le rot tourbillonne : la volute tourne sur elle-même,
            // avec un coeur plus clair qui donne le relief.
            DrawPuff(spriteBatch, Position,
                cloudColor * (fade * maxAlpha), Scale,
                Style == CloudStyle.Rot ? rotation : 0f);
            if (Style == CloudStyle.Rot && IsOffensive)
                DrawPuff(spriteBatch, Position,
                    new Color(210, 255, 160) * (fade * 0.35f), Scale * 0.45f, -rotation);

            // Bulles visibles dans le rot au soda : anneaux clairs qui
            // pétillent autour du nuage, impossibles à confondre.
            if (Style == CloudStyle.SodaBubbles)
            {
                float r = Texture.Width * Scale * 0.5f;
                for (int i = 0; i < 5; i++)
                {
                    float a = bubblePhase * 0.7f + i * 1.256f;
                    var bp = Position + new Vector2(
                        (float)System.Math.Cos(a) * r * 0.75f,
                        (float)System.Math.Sin(a) * r * 0.6f);
                    int bs = System.Math.Max(3, (int)(r * 0.34f));
                    DrawPuff(spriteBatch, bp,
                        new Color(225, 255, 240) * (fade * 0.85f),
                        bs / (float)Texture.Width);
                    DrawPuff(spriteBatch, bp - new Vector2(bs * 0.18f, bs * 0.18f),
                        Color.White * (fade * 0.9f),
                        bs * 0.35f / Texture.Width);
                }
            }
        }
    }
}
