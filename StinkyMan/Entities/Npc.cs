using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;
using StinkyMan.World;

namespace StinkyMan.Entities
{
    /// <summary>
    /// Personnage non-joueur humain. Routine logique entre points
    /// d'intérêt (maison, étal, forge, fontaine, marché...) reliés par
    /// des segments droits horizontaux/verticaux dans les couloirs
    /// libres du décor — jamais de diagonale à travers les maisons,
    /// jamais de cercle. Pauses naturelles aux points d'intérêt, avec
    /// le regard tourné vers ce qu'il regarde (étal, fosse, rue).
    ///
    /// Feuilles pnj-&lt;id&gt;.png : 4x4, rangées 0 bas, 1 haut,
    /// 2 gauche, 3 droite (même convention que Player), colonnes
    /// idle / pas / idle / pas. Chaque PNJ a sa feuille propre
    /// (tools/fix_pnj_sheets.py a réparé les frames qui faisaient face
    /// à la mauvaise direction dans leur rangée — c'était ça, le
    /// « ils tournent en rond » de Michael).
    ///
    /// Déplacement : collision axe par axe contre murs/props/obstacles
    /// de la salle courante (mêmes colliders que le joueur), glissement
    /// le long du décor, direction d'animation = vélocité RÉELLE
    /// dominante avec hystérésis anti-flip-flop, cadence des pas liée
    /// à la distance parcourue (les pieds ne patinent pas).
    /// </summary>
    public class Npc
    {
        // Directions d'animation : 0 bas, 1 haut, 2 gauche, 3 droite
        public const int Down = 0, Up = 1, Left = 2, Right = 3;

        /// <summary>Point de routine : salle, position, pause à l'arrivée
        /// (secondes, 0 = simple coin de trajet), direction du regard
        /// pendant la pause (-1 = garder la direction de marche).</summary>
        public readonly struct Waypoint
        {
            public readonly string Room;
            public readonly Vector2 Pos;
            public readonly float Pause;
            public readonly int Face;
            public Waypoint(string room, float x, float y, float pause = 0f, int face = -1)
            {
                Room = room; Pos = new Vector2(x, y); Pause = pause; Face = face;
            }
        }

        public string Id { get; }
        public string Name { get; }
        public string CurrentRoom { get; private set; }
        public Vector2 Position { get; private set; }
        private int direction = Down;
        private int frame = 0;
        private readonly List<Waypoint> waypoints;
        private readonly float speed;
        private int targetIndex = 0;
        private float pauseTimer = 0f;
        private float stepAccum = 0f;       // distance depuis la dernière frame de pas
        private float directionHold = 0f;   // hystérésis : temps mini avant de changer d'axe
        private float stuckTimer = 0f;      // bloqué par le décor -> abandonner ce point
        private bool waitingForPlayer = false;
        private bool cutsceneMoving = false; // approche cinématique : pas animés malgré la pause de routine
        private readonly Random rng = new Random();

        public Rectangle Hitbox => new Rectangle((int)Position.X + 12, (int)Position.Y + 48, 36, 24);
        public float BaseY => Position.Y + 72;
        private Vector2 Center => Position + new Vector2(30, 60);

        public Npc(string id, string name, string room, Vector2 position,
                   float speed, params Waypoint[] waypoints)
        {
            Id = id;
            Name = name;
            CurrentRoom = room;
            Position = position;
            this.speed = speed;
            this.waypoints = new List<Waypoint>(waypoints);
            if (this.waypoints.Count == 0)
                this.waypoints.Add(new Waypoint(room, position.X, position.Y, 3f, Down));
            // Départ décalé : tout le village ne se met pas en marche d'un bloc
            pauseTimer = 0.5f + (float)rng.NextDouble() * 2.5f;
        }

        /// <summary>Se tourne vers un point (joueur en dialogue, point
        /// d'intérêt). Direction dominante, sans hystérésis : c'est un
        /// regard volontaire, pas de la marche.</summary>
        public void FaceTowards(Vector2 point)
        {
            Vector2 d = point - Center;
            if (d.LengthSquared() < 1f) return;
            direction = Math.Abs(d.X) > Math.Abs(d.Y)
                ? (d.X < 0 ? Left : Right)
                : (d.Y < 0 ? Up : Down);
            frame = 0;
        }

        /// <summary>Cinématique d'histoire : s'approche du joueur et
        /// se place face à lui, collision décor axe par axe comme la
        /// routine. Retourne vrai quand il est en place (ou assez
        /// près). La routine reprend ensuite vers son point courant :
        /// glissement + filet anti-blocage existants, aucun soft-lock.</summary>
        public bool CutsceneApproach(Vector2 playerPos, Rectangle playerHitbox,
                                     float dt, List<Rectangle> colliders)
        {
            // Jamais sur le joueur, même en cinématique : si un
            // chevauchement existe déjà, on s'en dégage d'abord.
            if (SeparateFromPlayer(playerHitbox, colliders, dt))
                return false;
            Vector2 delta = playerPos - Position;
            float dist = delta.Length();
            if (dist <= 74f) { frame = 0; cutsceneMoving = false; return true; }
            Vector2 velocity = delta / dist * Math.Min(speed * 1.5f, 72f);
            Vector2 before = Position;
            Vector2 tryX = Position + new Vector2(velocity.X * dt, 0f);
            if (!BlockedAt(tryX, colliders)) Position = tryX;
            Vector2 tryY = Position + new Vector2(0f, velocity.Y * dt);
            if (!BlockedAt(tryY, colliders)) Position = tryY;
            // Garde-fou : l'approche ne traverse ni n'écrase le joueur
            if (WorsensPlayerOverlap(Position, playerHitbox, before))
                Position = before;
            Vector2 moved = Position - before;
            UpdateDirection(moved, dt);
            stepAccum += moved.Length();
            if (stepAccum >= 15f) { stepAccum = 0f; frame = (frame + 1) % 4; }
            cutsceneMoving = moved.LengthSquared() >= 0.0001f;
            if (!cutsceneMoving) frame = 0;
            return false;
        }

        private static Rectangle HitboxAt(Vector2 pos) =>
            new Rectangle((int)pos.X + 12, (int)pos.Y + 48, 36, 24);

        private static int OverlapArea(Rectangle a, Rectangle b)
        {
            int w = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
            int h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
            return w > 0 && h > 0 ? w * h : 0;
        }

        /// <summary>Le déplacement vers next est-il libre ? Un collider
        /// déjà chevauché (spawn/édition F2) ne bloque que si le
        /// chevauchement empire : le PNJ peut toujours s'en extraire.</summary>
        private bool BlockedAt(Vector2 next, List<Rectangle> colliders)
        {
            Rectangle cur = Hitbox, nxt = HitboxAt(next);
            foreach (var c in colliders)
                if (nxt.Intersects(c) && OverlapArea(nxt, c) > OverlapArea(cur, c))
                    return true;
            return false;
        }

        /// <summary>La position next aggrave-t-elle le chevauchement
        /// avec le joueur par rapport à from ? Règle unique anti-
        /// traversée/anti-écrasement, routine comme cinématique.</summary>
        private static bool WorsensPlayerOverlap(Vector2 next,
            Rectangle playerHitbox, Vector2 from) =>
            OverlapArea(HitboxAt(next), playerHitbox)
                > OverlapArea(HitboxAt(from), playerHitbox);

        /// <summary>Séparation anti-coincement (F9 2026-12-15, Pierre
        /// téléporté sur le joueur à village_1_0) : si la hitbox
        /// chevauche déjà celle du joueur, le PNJ s'écarte de lui
        /// (axe par axe, décor respecté, jamais d'aggravation), même
        /// en pleine pause de routine. Retourne vrai si un
        /// chevauchement existait à l'entrée — l'appelant saute la
        /// routine cette frame. Si le décor bloque la sortie, le
        /// joueur garde sa propre échappatoire (colliders PNJ mous
        /// côté PhysicsSolver) : aucun deadlock des deux côtés.</summary>
        private bool SeparateFromPlayer(Rectangle playerHitbox,
                                        List<Rectangle> colliders, float dt)
        {
            if (!Hitbox.Intersects(playerHitbox)) return false;
            Vector2 away = Hitbox.Center.ToVector2()
                           - playerHitbox.Center.ToVector2();
            if (away.LengthSquared() < 0.01f) away = new Vector2(1f, 0f);
            away.Normalize();
            Vector2 before = Position;
            float step = 95f * dt;
            Vector2 tryX = Position + new Vector2(away.X * step, 0f);
            if (!BlockedAt(tryX, colliders)
                && !WorsensPlayerOverlap(tryX, playerHitbox, Position))
                Position = tryX;
            Vector2 tryY = Position + new Vector2(0f, away.Y * step);
            if (!BlockedAt(tryY, colliders)
                && !WorsensPlayerOverlap(tryY, playerHitbox, Position))
                Position = tryY;
            Vector2 moved = Position - before;
            cutsceneMoving = moved.LengthSquared() >= 0.0001f;
            if (cutsceneMoving)
            {
                UpdateDirection(moved, dt);
                stepAccum += moved.Length();
                if (stepAccum >= 15f) { stepAccum = 0f; frame = (frame + 1) % 4; }
            }
            return true;
        }

        /// <summary>Décalage latéral d'évitement : perpendiculaire à
        /// la marche, côté opposé à l'obstacle mobile, plafonné à
        /// 26 px/s, nul si l'autre n'est pas devant. Le contournement
        /// reste doux et la direction d'animation ne zigzague plus ;
        /// si le décor empêche de se décaler, le garde-fou joueur /
        /// filet anti-blocage prennent le relais sans soft-lock.</summary>
        private Vector2 LateralAvoid(Vector2 walkDir, Vector2 perp,
                                     Vector2 otherCenter, float radius)
        {
            Vector2 toOther = otherCenter - Center;
            float d = toOther.Length();
            if (d < 0.1f || d >= radius) return Vector2.Zero;
            if (Vector2.Dot(walkDir, toOther) <= 0f) return Vector2.Zero;
            float side = Vector2.Dot(perp, toOther) > 0f ? -1f : 1f;
            float strength = Math.Min(26f, (radius - d) * 0.8f);
            return perp * side * strength;
        }

        /// <summary>Direction d'animation depuis la vélocité réelle.
        /// Hystérésis : changer d'axe exige un axe nettement dominant
        /// (x1,4) et un délai mini ; un demi-tour sur le même axe est
        /// immédiat. Fini le flip-flop en diagonale ou en glissement.</summary>
        private void UpdateDirection(Vector2 velocity, float dt)
        {
            directionHold -= dt;
            if (velocity.LengthSquared() < 0.01f) return;
            float ax = Math.Abs(velocity.X), ay = Math.Abs(velocity.Y);
            int desired = ax > ay
                ? (velocity.X < 0 ? Left : Right)
                : (velocity.Y < 0 ? Up : Down);
            if (desired == direction) return;
            bool sameAxis = (desired <= Up) == (direction <= Up);
            float dominant = Math.Max(ax, ay), other = Math.Min(ax, ay);
            if (sameAxis || (dominant > other * 1.4f && directionHold <= 0f))
            {
                direction = desired;
                directionHold = 0.12f;
            }
        }

        public void Update(GameTime gameTime, List<Rectangle> colliders,
                           List<Npc> others, string playerRoom, Rectangle playerHitbox)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            waitingForPlayer = false;

            // Séparation AVANT tout, pause comprise : un PNJ en pause
            // sur le joueur (téléportation d'entrée, joueur qui marche
            // dedans) s'écarte au lieu de le coincer. La pause continue
            // de s'écouler, la routine reprend ensuite, rien d'abandonné.
            if (playerRoom == CurrentRoom
                && SeparateFromPlayer(playerHitbox, colliders, dt))
            {
                if (pauseTimer > 0f) pauseTimer -= dt;
                return;
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                frame = 0;
                cutsceneMoving = false;
                return;
            }

            Waypoint target = waypoints[targetIndex];
            if (target.Room != CurrentRoom)
            {
                // Passage d'une zone à l'autre : le point précédent est
                // au bord de l'ouverture, celui-ci juste en face dans la
                // zone voisine — il sort par la porte, comme le joueur.
                // JAMAIS sur le joueur ni sur un autre PNJ (F9
                // 2026-12-15 : Pierre apparu sur le joueur à
                // village_1_0, les deux coincés) : si le point d'entrée
                // est occupé, il attend poliment dans sa zone actuelle,
                // routine intacte, et entre dès que c'est libre.
                Rectangle entry = HitboxAt(target.Pos);
                bool occupied =
                    (playerRoom == target.Room && entry.Intersects(playerHitbox))
                    || others.Exists(o => o != this
                        && o.CurrentRoom == target.Room
                        && entry.Intersects(o.Hitbox));
                if (occupied)
                {
                    waitingForPlayer = true;
                    frame = 0;
                    return;
                }
                CurrentRoom = target.Room;
                Position = target.Pos;
                AdvanceTarget();
                return;
            }

            Vector2 delta = target.Pos - Position;
            float dist = delta.Length();
            if (dist < 3f)
            {
                ArriveAt(target, playerRoom, playerHitbox);
                return;
            }

            // Vitesse de marche humaine, ralentissement doux à l'approche
            // d'un point d'arrêt (pas de freinage sec aux coins de trajet)
            float speedNow = speed;
            if (target.Pause > 0f && dist < 36f)
                speedNow *= 0.55f + 0.45f * (dist / 36f);
            Vector2 velocity = delta / dist * speedNow;

            // Évitement LATÉRAL seulement (Michael 2026-12-15 : Pierre
            // zigzaguait) : l'ancienne répulsion radiale, presque aussi
            // forte que la marche, faisait osciller la vélocité et la
            // direction d'animation à chaque rencontre de face. Ici on
            // se décale perpendiculairement à sa propre marche, du côté
            // opposé à l'autre (à droite si pile en face : les deux se
            // croisent proprement), plafonné, et seulement si l'autre
            // est DEVANT — jamais poussé par quelqu'un dans le dos.
            Vector2 walkDir = velocity / speedNow;
            Vector2 perp = new Vector2(-walkDir.Y, walkDir.X);
            foreach (var other in others)
            {
                if (other == this || other.CurrentRoom != CurrentRoom) continue;
                velocity += LateralAvoid(walkDir, perp, other.Center, 46f);
            }
            if (playerRoom == CurrentRoom)
                velocity += LateralAvoid(walkDir, perp,
                    playerHitbox.Center.ToVector2(), 54f);

            // Collision axe par axe : glissement le long des murs/props
            Vector2 before = Position;
            Vector2 tryX = Position + new Vector2(velocity.X * dt, 0f);
            if (!BlockedAt(tryX, colliders)) Position = tryX;
            Vector2 tryY = Position + new Vector2(0f, velocity.Y * dt);
            if (!BlockedAt(tryY, colliders)) Position = tryY;

            // Le joueur dans les pattes : on attend poliment, on ne le
            // traverse pas et on n'abandonne pas sa routine pour ça
            if (playerRoom == CurrentRoom && Hitbox.Intersects(playerHitbox)
                && OverlapArea(Hitbox, playerHitbox)
                    > OverlapArea(HitboxAt(before), playerHitbox))
            {
                Position = before;
                waitingForPlayer = true;
                frame = 0;
                return;
            }

            Vector2 moved = Position - before;
            UpdateDirection(moved, dt);

            // Cadence des pas = distance réelle (un pas tous les ~15 px)
            stepAccum += moved.Length();
            if (stepAccum >= 15f)
            {
                stepAccum = 0f;
                frame = (frame + 1) % 4;
            }
            if (moved.LengthSquared() < 0.0001f) frame = 0;

            // Filet de sécurité : bloqué par le décor (édition F2, prop
            // déplacé...) -> on abandonne ce point au lieu de grinder
            // contre un mur pour toujours. Les trajets livrés sont
            // vérifiés libres par tests/test_dungeon.py.
            if (moved.Length() < velocity.Length() * dt * 0.25f)
            {
                stuckTimer += dt;
                if (stuckTimer > 0.8f)
                {
                    stuckTimer = 0f;
                    pauseTimer = 0.6f;
                    AdvanceTarget();
                }
            }
            else stuckTimer = 0f;
        }

        private void AdvanceTarget() =>
            targetIndex = (targetIndex + 1) % waypoints.Count;

        private void ArriveAt(Waypoint target, string playerRoom,
                              Rectangle playerHitbox)
        {
            // Snap d'arrivée gardé : jamais un saut, même de 3 px, qui
            // aggrave un chevauchement avec le joueur. La pause/le
            // point suivant se font depuis la position réelle, et la
            // séparation en tête d'Update dégage le reste.
            if (!(playerRoom == CurrentRoom
                  && WorsensPlayerOverlap(target.Pos, playerHitbox, Position)))
                Position = target.Pos;
            AdvanceTarget();
            stuckTimer = 0f;
            frame = 0;
            if (target.Pause > 0f)
            {
                // Pause naturelle : durée de base + variation, regard
                // vers le point d'intérêt (étal, fosse, fontaine...)
                pauseTimer = target.Pause + (float)rng.NextDouble() * 1.6f;
                if (target.Face >= 0) direction = target.Face;
            }
        }

        public void Draw(SpriteBatch spriteBatch)
        {
            Texture2D sheet = Assets.PnjSheet(Id);
            int fw = sheet.Width / 4, fh = sheet.Height / 4;
            int drawFrame = (pauseTimer > 0f || waitingForPlayer) && !cutsceneMoving ? 0 : frame;
            var src = new Rectangle(drawFrame * fw, direction * fh, fw, fh);
            spriteBatch.Draw(Assets.Shadow, new Rectangle((int)Position.X + 8, (int)Position.Y + 64, 48, 13), Color.Black * 0.4f);
            spriteBatch.Draw(sheet,
                new Rectangle((int)Position.X, (int)Position.Y, 60, 72),
                src, Color.White);
        }
    }

    /// <summary>
    /// Les villageois vivent dans tout le village, pas dans une pièce :
    /// ils continuent leur routine d'une zone à l'autre, même quand le
    /// joueur n'est pas là. Gelés par Game1 pendant dialogue, boutique,
    /// cinématique, voyage ou fin (Room.IsUiOrCutsceneBusy).
    ///
    /// Trajets : segments droits dans les couloirs libres, vérifiés
    /// contre les vrais colliders (JSON des zones + murs) par la
    /// section PNJ de tests/test_dungeon.py — spawn, chaque point et
    /// chaque segment doivent être hors décor. Couloirs utilisés :
    /// rue du village : entrées y=188 aux ouvertures, transit
    /// village_1_0 par y=258 devant l'étal de Gaspard (pas à travers
    /// son sprite), place y=218 (sud de la fontaine), etc.
    /// </summary>
    public static class Villagers
    {
        public static List<Npc> All { get; private set; } = Create();
        private static readonly Dictionary<string, List<Rectangle>> colliderCache =
            new Dictionary<string, List<Rectangle>>();

        public static void Reset() => All = Create();

        private static Npc.Waypoint W(string room, float x, float y,
                                      float pause = 0f, int face = -1) =>
            new Npc.Waypoint(room, x, y, pause, face);

        private static List<Npc> Create() => new List<Npc>
        {
            // MARGOT : sa maison (place, ouest) -> promenade sur la
            // place -> bord de la fosse septique -> retour. Lente, canne.
            new Npc("margot", "MARGOT", "village_0_0", new Vector2(255, 230), 30f,
                W("village_0_0", 180, 230),
                W("village_0_0", 180, 300, 3f, Npc.Right),
                W("village_0_0", 360, 300),
                W("village_0_0", 360, 385),
                W("village_0_1", 360, 84),
                W("village_0_1", 360, 200, 4f, Npc.Down),   // regarde la fosse
                W("village_0_1", 180, 200),
                W("village_0_1", 180, 300, 3f, Npc.Right),
                W("village_0_1", 180, 200),
                W("village_0_1", 360, 200),
                W("village_0_1", 360, 84),
                W("village_0_0", 360, 385),
                W("village_0_0", 360, 300),
                W("village_0_0", 180, 300),
                W("village_0_0", 180, 230),
                W("village_0_0", 255, 230, 5f, Npc.Down)),  // devant sa maison
            // PIERRE le fermier : place -> rue -> livraison à la forge
            // de Bruno (est du village) -> retour. Marche franche.
            // village_1_0 : transit par le SUD de l'étal de Gaspard
            // (y=258, devant l'étal), plus par la lane y=188 qui le
            // faisait traverser le sprite de l'étal (x520-670, y175-300,
            // dessiné devant lui : il disparaissait dedans) et passer
            // dans Gaspard derrière son étal.
            new Npc("fermier", "PIERRE", "village_0_0", new Vector2(478, 292), 48f,
                W("village_0_0", 420, 292),
                W("village_0_0", 420, 218),
                W("village_0_0", 690, 218),
                W("village_1_0", 52, 188),
                W("village_1_0", 52, 258),
                W("village_1_0", 690, 258),
                W("village_1_0", 690, 188),
                W("village_2_0", 52, 188),
                W("village_2_0", 545, 188),
                W("village_2_0", 545, 240, 4f, Npc.Right),  // livraison à la forge
                W("village_2_0", 545, 188),
                W("village_2_0", 52, 188),
                W("village_1_0", 690, 188),
                W("village_1_0", 690, 258),
                W("village_1_0", 52, 258),
                W("village_1_0", 52, 188),
                W("village_0_0", 690, 218),
                W("village_0_0", 420, 218),
                W("village_0_0", 420, 292),
                W("village_0_0", 478, 292, 4f, Npc.Down)),  // près de l'étal de la place
            // GASPARD le marchand : derrière son étal (rue) -> marché
            // aux ordures (sud) -> retour à la boutique.
            new Npc("marchand", "GASPARD", "village_1_0", new Vector2(560, 188), 42f,
                W("village_1_0", 560, 188, 6f, Npc.Down),   // derrière l'étal, face rue
                W("village_1_0", 360, 188),
                W("village_1_0", 360, 385),
                W("village_1_1", 360, 84),
                W("village_1_1", 360, 200),
                W("village_1_1", 600, 200),
                W("village_1_1", 600, 280, 4f, Npc.Down),   // devant l'étal du marché
                W("village_1_1", 600, 200),
                W("village_1_1", 360, 200),
                W("village_1_1", 360, 84),
                W("village_1_0", 360, 385),
                W("village_1_0", 360, 188)),
            // BRUNO le forgeron : sa forge (est) -> rue jusqu'à l'étal
            // de Gaspard -> retour à la forge. Même lane sud y=258 que
            // Pierre dans village_1_0 (devant l'étal, pas dedans).
            new Npc("forgeron", "BRUNO", "village_2_0", new Vector2(648, 225), 44f,
                W("village_2_0", 648, 225, 6f, Npc.Left),   // à la forge
                W("village_2_0", 648, 188),
                W("village_2_0", 52, 188),
                W("village_1_0", 690, 188),
                W("village_1_0", 690, 258),
                W("village_1_0", 455, 258, 4f, Npc.Right),  // devant l'étal de Gaspard
                W("village_1_0", 690, 258),
                W("village_1_0", 690, 188),
                W("village_2_0", 52, 188),
                W("village_2_0", 648, 188)),
            // GEDEON le chiffonnier (hameau nord) : tour des étals.
            // lane y=242 : au nord des cônes (colliders y319), au sud des maisons
            new Npc("gedeon", "GEDEON", "nord_1_0", new Vector2(300, 242), 38f,
                W("nord_1_0", 200, 242),
                W("nord_1_0", 200, 335, 3.5f, Npc.Down),    // étal ouest
                W("nord_1_0", 520, 335, 3.5f, Npc.Down),    // étal est
                W("nord_1_0", 520, 242),
                W("nord_1_0", 300, 242, 3f, Npc.Down)),
            // CONCIERGE PROPRE (place stérilisée) : ronde autour de la
            // fontaine, regard sur la statue et la place.
            new Npc("concierge", "CONCIERGE PROPRE", "ville_2_0", new Vector2(300, 320), 40f,
                W("ville_2_0", 220, 320),
                W("ville_2_0", 220, 200, 3f, Npc.Right),
                W("ville_2_0", 520, 200, 3f, Npc.Down),     // nord de la fontaine
                W("ville_2_0", 520, 320, 3f, Npc.Left),
                W("ville_2_0", 300, 320, 3f, Npc.Up)),      // face fontaine
            // VENDEUSE PARFUM (marché parfumé) : entre les étals.
            new Npc("vendeuse", "VENDEUSE PARFUM", "ville_2_1", new Vector2(330, 250), 38f,
                W("ville_2_1", 240, 250),
                W("ville_2_1", 240, 335, 3.5f, Npc.Down),   // étal ouest
                W("ville_2_1", 500, 335, 3.5f, Npc.Right),  // vers l'étal est
                W("ville_2_1", 500, 250),
                W("ville_2_1", 330, 250, 3f, Npc.Down)),
            // PROFESSEUR CRASSE (marais) : devant sa cabane, entre les
            // tas de déchets.
            new Npc("savant", "PROFESSEUR CRASSE", "marais_1_0", new Vector2(330, 250), 36f,
                W("marais_1_0", 240, 250),
                W("marais_1_0", 240, 335, 3.5f, Npc.Down),
                W("marais_1_0", 500, 335, 3.5f, Npc.Down),
                W("marais_1_0", 500, 250),
                W("marais_1_0", 330, 250, 3f, Npc.Down)),
        };

        public static List<Npc> InRoom(string roomId) =>
            All.FindAll(n => n.CurrentRoom == roomId);

        /// <summary>Colliders statiques (murs/props/obstacles, sans les
        /// PNJ) d'une zone, construits une fois depuis la vraie salle :
        /// les PNJ des zones voisines respectent le même décor que le
        /// joueur, même hors écran.</summary>
        private static List<Rectangle> CollidersFor(string roomId)
        {
            if (!colliderCache.TryGetValue(roomId, out var list))
            {
                list = new Room(roomId).Colliders(includeNpcs: false);
                colliderCache[roomId] = list;
            }
            return list;
        }

        public static void Update(GameTime gameTime, string playerRoom,
                                  Rectangle playerHitbox)
        {
            foreach (var npc in All)
                npc.Update(gameTime, CollidersFor(npc.CurrentRoom), All,
                           playerRoom, playerHitbox);
        }
    }
}
