using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.UI;

namespace StinkyMan.World
{
    /// <summary>Qui joue la scène en face de StinkyMan.</summary>
    public enum StoryActor { None, CleanMan, Npc }

    /// <summary>Son joué quand le dialogue commence.</summary>
    public enum StorySound { None, Burp, Fart, Roar, Spray }

    /// <summary>
    /// Une cinématique d'histoire : déclencheur (condition relue chaque
    /// frame), acteur éventuel, dialogues rudes/crus, pensée finale en
    /// indice indirect (jamais la solution, jamais de touche ni de
    /// nombre). Aucune cinématique ne change la quête, ne pose de
    /// grille, ne déplace le joueur : histoire seulement, zéro soft-lock.
    /// </summary>
    public sealed class StoryCutsceneDef
    {
        public string Id;
        public string Title;
        public StoryActor Actor = StoryActor.None;
        public string NpcId;
        public StorySound Sound = StorySound.None;
        /// <summary>Index (0-based) de la ligne au rot de StinkyMan, -1 = aucun.</summary>
        public int BurpAtLine = -1;
        public List<(string speaker, string text)> Lines;
        public string Thought;
        public Func<Room, Player, bool> CanStart;
    }

    /// <summary>
    /// Moteur générique des petites cinématiques d'histoire demandées
    /// par Michael (2026-12-15) : arrivée au village, rencontres PNJ,
    /// CleanMan récurrent entre les donjons, avant/après chaque boss
    /// majeur, pouvoirs obtenus. Réutilise DialogueBox comme
    /// l'embuscade CleanMan du hall (AmbushCutscene, inchangée).
    ///
    /// Garanties anti-soft-lock :
    /// - [Tab] passe toute la scène (pression fraîche, après 0,35 s de
    ///   grâce pour ne pas sauter sur un Tab de changement d'outil) ;
    ///   Entrée/Espace/clic avancent le dialogue ligne par ligne.
    /// - Watchdog : entrée/sortie d'acteur bornées en temps, durée
    ///   totale bornée (MaxDuration), Finish() est toujours atteignable.
    /// - Pendant la scène, Room.Update retourne tôt : joueur, ennemis
    ///   et PNJ gelés, aucune sortie, aucun dégât possible.
    /// - Une fois par événement : flag WorldState.SeenCutscenes posé à
    ///   la fin (ou au skip) + autosave immédiate. Quitter/pause en
    ///   pleine scène = flag non posé, la scène rejoue au retour.
    /// - Aucun combat forcé : CleanMan entre, parle, repart. Rien
    ///   n'est révélé avant la rencontre (déclencheurs géographiques
    ///   ou d'étape déjà atteinte).
    /// </summary>
    public class StoryCutscene
    {
        public bool IsPlaying { get; private set; } = false;

        private const float SkipGrace = 0.35f;
        private const float EnterTimeout = 2.4f;
        private const float ExitTimeout = 2.4f;
        private const float MaxDuration = 50f;
        private const float CleanManWalkSpeed = 175f;

        private StoryCutsceneDef def;
        private int phase = 0; // 0 entrée, 1 dialogue, 2 sortie acteur
        private float phaseTimer = 0f;
        private float totalTimer = 0f;
        private DialogueBox dialogue;
        private int totalLines = 0;
        private int prevLinesRemaining = 0;
        private KeyboardState prevKeys;
        private string thoughtToShow;

        private CleanMan cleanManActor;
        private bool cleanFromWest;
        private Vector2 cleanTarget;
        private Npc npcActor;

        /// <summary>Pensée d'après-scène à afficher en bulle (une fois).</summary>
        public string ConsumeThought()
        {
            string t = thoughtToShow;
            thoughtToShow = null;
            return t;
        }

        /// <summary>Cherche la première scène non vue dont le
        /// déclencheur est vrai dans cette salle. Appelé chaque frame
        /// par Room quand aucun autre UI/dialogue n'est actif.</summary>
        public bool TryStart(Room room, Player player)
        {
            if (IsPlaying) return false;
            foreach (var candidate in StoryCutscenes.Catalog())
            {
                if (WorldState.SeenCutscenes.Contains(candidate.Id)) continue;
                if (!candidate.CanStart(room, player)) continue;
                Start(candidate, room, player);
                return true;
            }
            return false;
        }

        private void Start(StoryCutsceneDef candidate, Room room, Player player)
        {
            def = candidate;
            IsPlaying = true;
            phase = 0;
            phaseTimer = 0f;
            totalTimer = 0f;
            thoughtToShow = null;
            prevKeys = Keyboard.GetState(); // un Tab déjà maintenu ne skippe pas

            dialogue = new DialogueBox();
            foreach (var (speaker, text) in def.Lines)
                dialogue.Enqueue(speaker, text);
            totalLines = def.Lines.Count;
            prevLinesRemaining = dialogue.LinesRemaining;

            cleanManActor = null;
            npcActor = null;
            if (def.Actor == StoryActor.CleanMan)
            {
                // Il entre du côté opposé au joueur, loin de lui, à sa
                // hauteur : jamais sur le joueur (règle de l'embuscade).
                cleanFromWest = player.Position.X >= Game1.VirtualWidth / 2f;
                float y = MathHelper.Clamp(player.Position.Y, 150f, 320f);
                float targetX = cleanFromWest
                    ? Math.Max(140f, player.Position.X - 230f)
                    : Math.Min(575f, player.Position.X + 230f);
                cleanTarget = new Vector2(targetX, y);
                cleanManActor = new CleanMan(Assets.CleanMan,
                    new Vector2(cleanFromWest ? -60f : Game1.VirtualWidth + 10f, y),
                    Assets.GraphicsDevice);
                player.FaceTowardsPoint(cleanTarget);
            }
            else if (def.Actor == StoryActor.Npc)
            {
                npcActor = room.Npcs.Find(n => n.Id == def.NpcId);
                if (npcActor != null)
                {
                    npcActor.FaceTowards(player.Position + new Vector2(30, 36));
                    player.FaceTowardsPoint(npcActor.Position + new Vector2(30, 36));
                }
            }
        }

        public void Update(GameTime gameTime, Room room, Player player)
        {
            if (!IsPlaying) return;
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            totalTimer += dt;
            phaseTimer += dt;

            KeyboardState keys = Keyboard.GetState();
            bool skipPressed = keys.IsKeyDown(Keys.Tab) && prevKeys.IsKeyUp(Keys.Tab);
            prevKeys = keys;
            if ((skipPressed && totalTimer > SkipGrace) || totalTimer > MaxDuration)
            {
                Finish(room, player);
                return;
            }

            if (phase == 0)
            {
                bool arrived;
                if (cleanManActor != null)
                {
                    Vector2 delta = cleanTarget - cleanManActor.Position;
                    if (delta.Length() < 6f)
                    {
                        cleanManActor.Position = cleanTarget;
                        arrived = true;
                    }
                    else
                    {
                        delta.Normalize();
                        cleanManActor.Position += delta * CleanManWalkSpeed * dt;
                        cleanManActor.AnimateWalk(gameTime, cleanFromWest ? 3 : 2);
                        arrived = false;
                    }
                }
                else if (npcActor != null)
                {
                    // Le PNJ s'approche et se place face au joueur
                    // (collision décor respectée, voir Npc.CutsceneApproach).
                    arrived = npcActor.CutsceneApproach(
                        player.Position, player.Hitbox, dt,
                        room.Colliders(includeNpcs: false));
                    if (phaseTimer > 0.9f) arrived = true;
                    if (arrived)
                        npcActor.FaceTowards(player.Position + new Vector2(30, 36));
                }
                else
                {
                    // Monologue / boss / pouvoir : le bandeau cinéma
                    // glisse, StinkyMan regarde la salle, on parle.
                    arrived = phaseTimer > 0.55f;
                }

                if (arrived || phaseTimer > EnterTimeout)
                {
                    phase = 1;
                    phaseTimer = 0f;
                    PlayStartSound();
                }
                return;
            }

            if (phase == 1)
            {
                if (npcActor != null)
                    npcActor.FaceTowards(player.Position + new Vector2(30, 36));
                dialogue.Update(gameTime);

                int remaining = dialogue.LinesRemaining;
                if (remaining != prevLinesRemaining)
                {
                    // Ligne du rot : son + CleanMan recule d'horreur.
                    if (def.BurpAtLine >= 0 && remaining == totalLines - def.BurpAtLine)
                    {
                        Assets.BurpSound?.Play();
                        if (cleanManActor != null)
                            cleanManActor.Position += new Vector2(cleanFromWest ? -26f : 26f, 0);
                    }
                    prevLinesRemaining = remaining;
                }

                if (!dialogue.IsActive)
                {
                    if (cleanManActor != null)
                    {
                        phase = 2;
                        phaseTimer = 0f;
                    }
                    else Finish(room, player);
                }
                return;
            }

            // Phase 2 : CleanMan repart d'où il est venu, sans combat.
            cleanManActor.Position += new Vector2(
                (cleanFromWest ? -1f : 1f) * (CleanManWalkSpeed + 25f) * dt, 0);
            cleanManActor.AnimateWalk(gameTime, cleanFromWest ? 2 : 3);
            if (cleanManActor.Position.X < -70f ||
                cleanManActor.Position.X > Game1.VirtualWidth + 20f ||
                phaseTimer > ExitTimeout)
                Finish(room, player);
        }

        private void PlayStartSound()
        {
            switch (def.Sound)
            {
                case StorySound.Burp: Assets.BurpSound?.Play(0.7f, 0f, 0f); break;
                case StorySound.Fart: GameSounds.DashFart?.Play(); break;
                case StorySound.Roar: GameSounds.ChargeRoar?.Play(0.6f, 0f, 0f); break;
                case StorySound.Spray: GameSounds.ParfumSpray?.Play(0.6f, 0f, 0f); break;
            }
        }

        /// <summary>Fin normale, skip ou watchdog : même sortie propre.
        /// Flag une-fois + pensée indirecte + autosave. Aucun état de
        /// jeu n'est modifié d'autre (quête, grilles, position intacts).</summary>
        private void Finish(Room room, Player player)
        {
            WorldState.SeenCutscenes.Add(def.Id);
            thoughtToShow = def.Thought;
            IsPlaying = false;
            // Le Tab de skip ne doit pas changer d'outil à la reprise,
            // ni le clic de dialogue partir en rot tout seul.
            player.SyncInputState();
            cleanManActor = null;
            npcActor = null;
            def = null;
            try { SaveGame.Save(room.Id, player); } catch { /* jamais bloquant */ }
        }

        public void Draw(SpriteBatch spriteBatch, Player player)
        {
            if (!IsPlaying) return;

            // Bandeau cinéma haut (titre + skip), fin bandeau bas.
            int barH = (int)Math.Min(44f, totalTimer * 110f);
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(0, 0, Game1.VirtualWidth, barH), Color.Black * 0.88f);
            spriteBatch.Draw(Assets.Pixel,
                new Rectangle(0, Game1.VirtualHeight - 14, Game1.VirtualWidth, 14),
                Color.Black * 0.88f);
            if (barH >= 30)
            {
                spriteBatch.DrawString(Assets.GameFont, def.Title,
                    new Vector2(18, 10), Color.Gold);
                string hint = GameText.CurrentLanguage == Language.French
                    ? "[Tab] passer" : "[Tab] skip";
                Vector2 hs = Assets.GameFont.MeasureString(hint);
                spriteBatch.DrawString(Assets.GameFont, hint,
                    new Vector2(Game1.VirtualWidth - hs.X - 18, 10),
                    Color.White * 0.75f);
            }

            if (cleanManActor != null)
            {
                // Tremblement de dégoût pendant le dialogue, comme le hall.
                if (phase == 1)
                {
                    float shake = (float)Math.Sin(totalTimer * 40f) * 1.5f;
                    Vector2 saved = cleanManActor.Position;
                    cleanManActor.Position += new Vector2(shake, 0);
                    cleanManActor.Draw(spriteBatch);
                    cleanManActor.Position = saved;
                }
                else cleanManActor.Draw(spriteBatch);
            }

            if (phase >= 1) dialogue.Draw(spriteBatch);
        }
    }
}
