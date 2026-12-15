using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;

namespace StinkyMan.Entities
{
    /// <summary>
    /// Personnage non-joueur du village. Il a une routine : il se promène
    /// entre des points de sa zone, s'arrête, repart. Personne ne reste
    /// planté au même endroit pour toujours.
    /// Feuille pnj.png : 2x2 (0 marchand, 1 vieille dame, 2 fermier, 3 forgeron).
    /// </summary>
    public class Npc
    {
        public string Id { get; }
        public string Name { get; }
        public string CurrentRoom { get; private set; }
        public Vector2 Position { get; private set; }
        private int direction = 0; // 0 bas, 1 haut, 2 gauche, 3 droite
        private int frame = 0;
        private readonly List<(string room, Vector2 pos)> waypoints;
        private readonly float speed;
        private int targetIndex = 0;
        private float pauseTimer = 0f;
        private bool directionLocked = false;
        private float bobTimer = 0f;
        private readonly Random rng = new Random();

        public Rectangle Hitbox => new Rectangle((int)Position.X + 12, (int)Position.Y + 48, 36, 24);
        public float BaseY => Position.Y + 72;

        public Npc(string id, string name, string room, Vector2 position,
                   float speed = 38f, params (string, Vector2)[] waypoints)
        {
            Id = id;
            Name = name;
            CurrentRoom = room;
            Position = position;
            this.speed = speed;
            this.waypoints = new List<(string, Vector2)>(waypoints);
            if (this.waypoints.Count == 0) this.waypoints.Add((room, position));
            pauseTimer = 1f + (float)rng.NextDouble() * 3f;
        }

        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                return;
            }

            var (targetRoom, target) = waypoints[targetIndex];
            if (targetRoom != CurrentRoom)
            {
                // Il entre dans la zone suivante par le bord, comme le joueur
                CurrentRoom = targetRoom;
                Position = target;
                targetIndex = (targetIndex + 1) % waypoints.Count;
                return;
            }
            Vector2 delta = target - Position;
            float dist = delta.Length();
            if (dist < 4f)
            {
                targetIndex = (targetIndex + 1) % waypoints.Count;
                pauseTimer = 2f + (float)rng.NextDouble() * 4f;
                directionLocked = false;
                return;
            }

            Vector2 step = delta / dist * speed * dt;
            Position += step;
            // Direction = axe dominant du déplacement, avec marge pour
            // ne pas tourner sur lui-même en diagonale
            if (Math.Abs(delta.X) > Math.Abs(delta.Y) * 1.4f)
                direction = delta.X < 0 ? 2 : 3;
            else if (Math.Abs(delta.Y) > Math.Abs(delta.X) * 1.4f)
                direction = delta.Y < 0 ? 1 : 0;
            bobTimer += dt;
            if (bobTimer >= 0.16f)
            {
                bobTimer = 0f;
                frame = (frame + 1) % 4;
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            Texture2D sheet = Assets.PnjSheet(Id);
            int fw = sheet.Width / 4, fh = sheet.Height / 4;
            int drawFrame = pauseTimer > 0f ? 0 : frame;
            var src = new Rectangle(drawFrame * fw, direction * fh, fw, fh);
            spriteBatch.Draw(Assets.Shadow, new Rectangle((int)Position.X + 8, (int)Position.Y + 64, 48, 13), Color.Black * 0.4f);
            spriteBatch.Draw(sheet,
                new Rectangle((int)Position.X, (int)Position.Y, 60, 72),
                src, Color.White);
        }
    }

    /// <summary>
    /// Les villageois vivent dans tout le village, pas dans une pièce :
    /// ils continuent leur promenade d'une zone à l'autre, même quand
    /// le joueur n'est pas là pour les voir. Comme Stardew Valley.
    /// </summary>
    public static class Villagers
    {
        public static List<Npc> All { get; private set; } = Create();

        public static void Reset() => All = Create();

        private static List<Npc> Create() => new List<Npc>
        {
            new Npc("margot", "MARGOT", "village_0_0", new Vector2(255, 230), 24f,
                ("village_0_0", new Vector2(180, 320)),
                ("village_0_0", new Vector2(360, 385)),
                ("village_0_1", new Vector2(360, 84)),
                ("village_0_1", new Vector2(180, 300)),
                ("village_0_1", new Vector2(360, 84)),
                ("village_0_0", new Vector2(360, 385)),
                ("village_0_0", new Vector2(255, 230))),
            new Npc("fermier", "PIERRE", "village_0_0", new Vector2(478, 292), 42f,
                ("village_0_0", new Vector2(690, 240)),
                ("village_1_0", new Vector2(52, 240)),
                ("village_1_0", new Vector2(690, 240)),
                ("village_2_0", new Vector2(52, 240)),
                ("village_2_0", new Vector2(420, 255)),
                ("village_2_0", new Vector2(52, 240)),
                ("village_1_0", new Vector2(690, 240)),
                ("village_1_0", new Vector2(52, 240)),
                ("village_0_0", new Vector2(690, 240)),
                ("village_0_0", new Vector2(478, 292))),
            new Npc("marchand", "GASPARD", "village_1_0", new Vector2(545, 215), 30f,
                ("village_1_0", new Vector2(470, 240)),
                ("village_1_0", new Vector2(360, 385)),
                ("village_1_1", new Vector2(360, 84)),
                ("village_1_1", new Vector2(520, 300)),
                ("village_1_1", new Vector2(360, 84)),
                ("village_1_0", new Vector2(360, 385)),
                ("village_1_0", new Vector2(545, 215))),
            new Npc("forgeron", "BRUNO", "village_2_0", new Vector2(620, 225), 34f,
                ("village_2_0", new Vector2(300, 240)),
                ("village_2_0", new Vector2(52, 240)),
                ("village_1_0", new Vector2(690, 240)),
                ("village_1_0", new Vector2(400, 255)),
                ("village_1_0", new Vector2(690, 240)),
                ("village_2_0", new Vector2(52, 240)),
                ("village_2_0", new Vector2(620, 225))),
            new Npc("gedeon", "GEDEON", "nord_1_0", new Vector2(300, 250), 26f,
                ("nord_1_0", new Vector2(220, 320)),
                ("nord_1_0", new Vector2(470, 320)),
                ("nord_1_0", new Vector2(470, 250)),
                ("nord_1_0", new Vector2(300, 250))),
            new Npc("concierge", "CONCIERGE PROPRE", "ville_2_0", new Vector2(300, 320), 26f,
                ("ville_2_0", new Vector2(220, 340)),
                ("ville_2_0", new Vector2(500, 340)),
                ("ville_2_0", new Vector2(500, 250)),
                ("ville_2_0", new Vector2(300, 320))),
            new Npc("vendeuse", "VENDEUSE PARFUM", "ville_2_1", new Vector2(330, 250), 24f,
                ("ville_2_1", new Vector2(240, 320)),
                ("ville_2_1", new Vector2(460, 320)),
                ("ville_2_1", new Vector2(460, 250)),
                ("ville_2_1", new Vector2(330, 250))),
            new Npc("savant", "PROFESSEUR CRASSE", "marais_1_0", new Vector2(330, 250), 24f,
                ("marais_1_0", new Vector2(240, 320)),
                ("marais_1_0", new Vector2(460, 320)),
                ("marais_1_0", new Vector2(460, 250)),
                ("marais_1_0", new Vector2(330, 250))),
        };

        public static List<Npc> InRoom(string roomId) =>
            All.FindAll(n => n.CurrentRoom == roomId);

        public static void Update(GameTime gameTime)
        {
            foreach (var npc in All) npc.Update(gameTime);
        }
    }
}
