using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.UI;

namespace StinkyMan.World
{
    /// <summary>
    /// Ouverture du jeu : StinkyMan se réveille dans son dumpster, il a faim,
    /// il sent le fromage et découvre la piste de miettes.
    /// Ne joue qu'une fois par partie (WorldState.IntroPlayed).
    /// </summary>
    public class IntroCutscene
    {
        public bool IsPlaying { get; private set; } = false;
        public bool JustFinished { get; private set; } = false;

        private const float SleepDuration = 1.1f;
        private float timer = 0f;
        private int step = 0;
        private readonly DialogueBox dialogue = new DialogueBox();

        public void StartIfNeeded(Room room, Player player)
        {
            if (room.Id != Game1.StartRoomId || WorldState.IntroPlayed)
                return;

            IsPlaying = true;
            JustFinished = false;
            step = 0;
            timer = 0f;

            // Il dort dans le dumpster, visible, Zzz au-dessus de la tête.
            // Le déplacement est gelé par Room tant que l'intro joue.

            foreach (string line in GameText.IntroLines)
                dialogue.Enqueue(GameText.StinkyManName, line);
        }

        public void Update(GameTime gameTime, Player player)
        {
            if (!IsPlaying) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;

            if (step == 0)
            {
                // Réveil : il sort du dumpster avec un petit rot matinal
                if (timer >= SleepDuration)
                {
                    step = 1;
                    Assets.BurpSound?.Play(0.6f, 0f, 0f);
                }
                return;
            }

            dialogue.Update(gameTime);

            if (!dialogue.IsActive)
            {
                IsPlaying = false;
                JustFinished = true;
                WorldState.IntroPlayed = true;
            }
        }

        public void Draw(SpriteBatch spriteBatch, Player player)
        {
            if (!IsPlaying) return;

            if (step == 0)
            {
                // Zzz flottants au-dessus du dumpster
                float bob = (float)System.Math.Sin(timer * 3f) * 3f;
                spriteBatch.DrawString(
                    Assets.GameFont,
                    "Z z z",
                    player.Position + new Vector2(18, -34 + bob),
                    new Color(180, 220, 255));
                return;
            }

            dialogue.Draw(spriteBatch);
        }
    }
}
