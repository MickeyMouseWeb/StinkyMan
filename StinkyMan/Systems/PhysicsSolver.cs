using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StinkyMan.Entities;

namespace StinkyMan.Systems
{
    /// <summary>
    /// Solveur de collisions Zelda-like : déplacement axe par axe avec
    /// glissement d'angle (corner sliding). Si le joueur effleure un coin
    /// de mur ou de caisse à 10 px près, il contourne l'angle au lieu de
    /// rester accroché.
    ///
    /// Colliders « mous » (hitbox des PNJ, F9 2026-12-15 : Pierre
    /// téléporté sur le joueur à l'entrée de village_1_0, joueur
    /// immobilisé) : ils bloquent seulement si le déplacement AGGRAVE
    /// le chevauchement par rapport au début de l'axe. Entrer dans un
    /// PNJ reste impossible (chevauchement 0 -> positif), mais si un
    /// chevauchement existe déjà (téléportation, spawn, poussée), tout
    /// pas qui le réduit ou le maintient passe : le joueur peut
    /// toujours se dégager, jamais de deadlock. Le décor (colliders
    /// durs) garde son comportement strict, inchangé.
    /// </summary>
    public static class PhysicsSolver
    {
        public const int CornerTolerancePx = 10;

        public static bool IsBlocked(Rectangle hitbox, List<Rectangle> colliders)
        {
            foreach (var c in colliders)
                if (c.Intersects(hitbox)) return true;
            return false;
        }

        private static int OverlapArea(Rectangle a, Rectangle b)
        {
            int w = System.Math.Min(a.Right, b.Right) - System.Math.Max(a.Left, b.Left);
            int h = System.Math.Min(a.Bottom, b.Bottom) - System.Math.Max(a.Top, b.Top);
            return w > 0 && h > 0 ? w * h : 0;
        }

        /// <summary>Le candidat est-il interdit ? Collider dur touché,
        /// ou collider mou dont le chevauchement empire par rapport à
        /// la hitbox de référence (début de l'axe en cours).</summary>
        private static bool BlockedForMove(Rectangle candidate, Rectangle reference,
                                           List<Rectangle> colliders,
                                           List<Rectangle> softColliders)
        {
            if (IsBlocked(candidate, colliders)) return true;
            if (softColliders != null)
                foreach (var c in softColliders)
                    if (candidate.Intersects(c)
                        && OverlapArea(candidate, c) > OverlapArea(reference, c))
                        return true;
            return false;
        }

        public static void Move(GameObject entity, Vector2 oldPos,
                                List<Rectangle> colliders,
                                List<Rectangle> softColliders = null)
        {
            Vector2 wanted = entity.Position;

            // Axe X (référence mou : position de départ)
            entity.Position = oldPos;
            Rectangle referenceX = entity.Hitbox;
            entity.Position = new Vector2(wanted.X, oldPos.Y);
            if (BlockedForMove(entity.Hitbox, referenceX, colliders, softColliders))
            {
                if (!TryCornerSlide(entity, referenceX, colliders, softColliders, horizontal: true))
                    entity.Position = oldPos;
            }

            // Axe Y (référence mou : position après l'axe X accepté)
            float afterX = entity.Position.X;
            entity.Position = new Vector2(afterX, oldPos.Y);
            Rectangle referenceY = entity.Hitbox;
            entity.Position = new Vector2(afterX, wanted.Y);
            if (BlockedForMove(entity.Hitbox, referenceY, colliders, softColliders))
            {
                if (!TryCornerSlide(entity, referenceY, colliders, softColliders, horizontal: false))
                    entity.Position = new Vector2(afterX, oldPos.Y);
            }
        }

        private static bool TryCornerSlide(GameObject entity, Rectangle reference,
                                           List<Rectangle> colliders,
                                           List<Rectangle> softColliders,
                                           bool horizontal)
        {
            Rectangle hb = entity.Hitbox;
            // Coins des colliders durs ET mous : on contourne aussi un
            // PNJ effleuré au lieu de rester accroché dessus.
            foreach (var c in AllIntersecting(hb, colliders, softColliders))
            {
                if (horizontal)
                {
                    int topOverlap = hb.Bottom - c.Top;
                    int bottomOverlap = c.Bottom - hb.Top;
                    if (topOverlap <= CornerTolerancePx && TryShift(entity, reference, colliders, softColliders, 0, -topOverlap)) return true;
                    if (bottomOverlap <= CornerTolerancePx && TryShift(entity, reference, colliders, softColliders, 0, bottomOverlap)) return true;
                }
                else
                {
                    int leftOverlap = hb.Right - c.Left;
                    int rightOverlap = c.Right - hb.Left;
                    if (leftOverlap <= CornerTolerancePx && TryShift(entity, reference, colliders, softColliders, -leftOverlap, 0)) return true;
                    if (rightOverlap <= CornerTolerancePx && TryShift(entity, reference, colliders, softColliders, rightOverlap, 0)) return true;
                }
            }
            return false;
        }

        private static IEnumerable<Rectangle> AllIntersecting(
            Rectangle hb, List<Rectangle> colliders, List<Rectangle> softColliders)
        {
            foreach (var c in colliders)
                if (c.Intersects(hb)) yield return c;
            if (softColliders != null)
                foreach (var c in softColliders)
                    if (c.Intersects(hb)) yield return c;
        }

        private static bool TryShift(GameObject entity, Rectangle reference,
                                     List<Rectangle> colliders,
                                     List<Rectangle> softColliders,
                                     int dx, int dy)
        {
            Vector2 saved = entity.Position;
            entity.Position += new Vector2(dx, dy);
            if (!BlockedForMove(entity.Hitbox, reference, colliders, softColliders)) return true;
            entity.Position = saved;
            return false;
        }
    }
}
