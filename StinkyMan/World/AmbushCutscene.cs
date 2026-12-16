using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.UI;

namespace StinkyMan.World
{
    /// <summary>
    /// Au retour dans le HALL après le fromage modifié : CleanMan entre
    /// par l'ouest avec ses 3 aspirateurs, loin du joueur qui arrive de
    /// l'est (labo), confronte StinkyMan (dialogue), recule d'horreur
    /// quand il rote en vert, ordonne l'attaque et s'enfuit. Les sorties
    /// se scellent pour le combat et se rouvrent quand les robots sont
    /// vaincus. Jamais dans le labo : les aspirateurs apparaissaient sur
    /// le joueur.
    /// </summary>
    public class AmbushCutscene
    {
        public bool IsPlaying { get; private set; } = false;
        private int step = 0;
        private float timer = 0f;

        private CleanMan cleanManActor;
        private List<VacuumBot> ambushBots = new List<VacuumBot>();
        private List<Queue<Vector2>> botPaths = new List<Queue<Vector2>>();
        private List<float> botStartDelays = new List<float>();
        private List<Prop> tempGates = new List<Prop>();
        private readonly DialogueBox dialogue = new DialogueBox();
        private int prevLinesRemaining = 0;
        private float recoilTimer = 0f;

        /// <summary>Vrai le temps d'une frame quand le combat commence.</summary>
        public bool FightJustStarted { get; private set; } = false;

        public void StartIfNeeded(Room room, Player player)
        {
            if (room.Id != "fromagerie_0_0" || !player.HasBadBreath || player.CheeseAmbushCleared)
                return;

            IsPlaying = true;
            step = 0;
            timer = 0f;

            // Les 3 robots entrent en file par l'ouverture ouest, loin du joueur (arrivée est)
            ambushBots.Clear();
            botPaths.Clear();
            botStartDelays.Clear();

            // Cibles ouest/centre du hall : à plus de 300 px de l'arrivée
            // est du joueur, hors colliders (table centrale x320-460)
            Vector2[] triangleTargets =
            {
                new Vector2(250, 235),  // pointe du triangle
                new Vector2(180, 160),  // haut
                new Vector2(180, 310),  // bas
            };

            for (int i = 0; i < 3; i++)
            {
                ambushBots.Add(new VacuumBot(Assets.VacuumBot, new Vector2(-40, 235), Assets.GraphicsDevice));
                botStartDelays.Add(i * 0.45f);

                var path = new Queue<Vector2>();
                path.Enqueue(new Vector2(90, 235));
                path.Enqueue(triangleTargets[i]);
                botPaths.Add(path);
            }

            // CleanMan les suit, l'air dégoûté
            cleanManActor = new CleanMan(Assets.CleanMan, new Vector2(-50, 210), Assets.GraphicsDevice);

            foreach (var (speaker, text) in GameText.AmbushLines)
                dialogue.Enqueue(speaker, text);
            prevLinesRemaining = dialogue.LinesRemaining;
        }

        public void Update(GameTime gameTime, Room room, Player player)
        {
            FightJustStarted = false;
            if (!IsPlaying) return;
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            timer += dt;

            if (step == 0)
            {
                bool allArrived = true;

                for (int i = 0; i < ambushBots.Count; i++)
                {
                    if (timer < botStartDelays[i]) { allArrived = false; continue; }

                    if (botPaths[i].Count > 0)
                    {
                        allArrived = false;
                        Vector2 target = botPaths[i].Peek();
                        Vector2 dir = target - ambushBots[i].Position;
                        if (dir.Length() < 4f)
                        {
                            ambushBots[i].Position = target;
                            botPaths[i].Dequeue();
                        }
                        else
                        {
                            dir.Normalize();
                            ambushBots[i].Position += dir * 155f * dt;
                        }
                    }
                }

                if (timer >= 1.4f && cleanManActor.Position.X < 95f)
                {
                    cleanManActor.Position += new Vector2(85f * dt, 0);
                    cleanManActor.AnimateWalk(gameTime, 3);
                }

                if (allArrived) { step = 1; timer = 0f; }
            }
            else if (step == 1)
            {
                // Confrontation : CleanMan découvre qui a mangé son fromage
                dialogue.Update(gameTime);

                int remaining = dialogue.LinesRemaining;
                if (remaining != prevLinesRemaining)
                {
                    // Ligne du rot (4e sur 7) : son de rot, CleanMan recule
                    if (remaining == 4)
                    {
                        Assets.BurpSound?.Play();
                        recoilTimer = 0.45f;
                    }
                    prevLinesRemaining = remaining;
                }

                if (recoilTimer > 0f)
                {
                    recoilTimer -= dt;
                    cleanManActor.Position -= new Vector2(55f * dt, 0);
                    cleanManActor.AnimateWalk(gameTime, 2); // recule vers la gauche
                }

                if (!dialogue.IsActive)
                {
                    step = 2;
                    timer = 0f;
                }
            }
            else if (step == 2)
            {
                // Il repart, dégoûté, en laissant ses aspirateurs.
                // Les grilles ne tombent qu'une fois qu'il est sorti :
                // il ne traverse jamais une grille fermée.
                cleanManActor.Position -= new Vector2(95f * dt, 0);
                cleanManActor.AnimateWalk(gameTime, 2);
                if (cleanManActor.Position.X <= -50f)
                {
                    cleanManActor = null;
                    CloseExits(room);
                    FightJustStarted = true;
                    foreach (var bot in ambushBots) room.Enemies.Add(bot);
                    ambushBots.Clear();
                    step = 3;
                }
            }
            else if (step == 3)
            {
                if (room.Enemies.Count == 0)
                {
                    foreach (var g in tempGates) room.Props.Remove(g);
                    tempGates.Clear();
                    // Grille nord du hall retirée tout de suite, pas
                    // seulement au rechargement de la salle
                    room.Props.RemoveAll(p => p.Kind == "cleanmangate");
                    player.CheeseAmbushCleared = true;
                    // En fuyant, CleanMan laisse ouvertes les grilles du
                    // stockage, du coeur et de l'atelier (plan v3).
                    WorldState.OpenedGates.Add("cleanman:hall-nord");
                    WorldState.OpenedGates.Add("cleanman:caisses-nord");
                    WorldState.OpenedGates.Add("cleanman:caisses-sud");
                    Quests.MainStage = Math.Max(Quests.MainStage, 12);
                    IsPlaying = false;
                }
            }
        }

        private void CloseExits(Room room)
        {
            // Sorties scellées, grilles fittées exactement sur les ouvertures :
            // ouest x0-40, est x740-780 (y190-340), sud x330-450 (y388-480).
            // Le nord est déjà fermé par la grille cleanman:hall-nord.
            foreach (var gate in new[]
            {
                new Prop("grille-est", 0, 190, 40) { BlocksFully = true },
                new Prop("grille-est", 740, 190, 40) { BlocksFully = true },
                new Prop("grille-fer-sud", 330, 388, 120) { BlocksFully = true },
            })
            {
                tempGates.Add(gate);
                room.Props.Add(gate);
            }
            GameSounds.GateOpen?.Play();
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            if (!IsPlaying) return;
            foreach (var bot in ambushBots) bot.Draw(spriteBatch);
            if (cleanManActor != null)
            {
                // Tremblement de dégoût pendant le dialogue
                if (step == 1 && dialogue.LinesRemaining <= 3)
                {
                    float shake = (float)System.Math.Sin(timer * 40f) * 1.5f;
                    Vector2 saved = cleanManActor.Position;
                    cleanManActor.Position += new Vector2(shake, 0);
                    cleanManActor.Draw(spriteBatch);
                    cleanManActor.Position = saved;
                }
                else
                {
                    cleanManActor.Draw(spriteBatch);
                }
            }
            if (step == 1) dialogue.Draw(spriteBatch);
        }
    }
}
