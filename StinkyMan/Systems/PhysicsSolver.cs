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

        public static void Move(GameObject entity, Vector2 oldPos, List<Rectangle> colliders)
        {
            Vector2 wanted = entity.Position;

            // Axe X
            entity.Position = new Vector2(wanted.X, oldPos.Y);
            if (IsBlocked(entity.Hitbox, colliders))
            {
                if (!TryCornerSlide(entity, colliders, horizontal: true))
                    entity.Position = oldPos;
            }

            // Axe Y
            float afterX = entity.Position.X;
            entity.Position = new Vector2(afterX, wanted.Y);
            if (IsBlocked(entity.Hitbox, colliders))
            {
                if (!TryCornerSlide(entity, colliders, horizontal: false))
                    entity.Position = new Vector2(afterX, oldPos.Y);
            }
        }

        private static bool TryCornerSlide(GameObject entity, List<Rectangle> colliders, bool horizontal)
        {
            Rectangle hb = entity.Hitbox;
            foreach (var c in colliders)
            {
                if (!c.Intersects(hb)) continue;
                if (horizontal)
                {
                    int topOverlap = hb.Bottom - c.Top;
                    int bottomOverlap = c.Bottom - hb.Top;
                    if (topOverlap <= CornerTolerancePx && TryShift(entity, colliders, 0, -topOverlap)) return true;
                    if (bottomOverlap <= CornerTolerancePx && TryShift(entity, colliders, 0, bottomOverlap)) return true;
                }
                else
                {
                    int leftOverlap = hb.Right - c.Left;
                    int rightOverlap = c.Right - hb.Left;
                    if (leftOverlap <= CornerTolerancePx && TryShift(entity, colliders, -leftOverlap, 0)) return true;
                    if (rightOverlap <= CornerTolerancePx && TryShift(entity, colliders, rightOverlap, 0)) return true;
                }
            }
            return false;
        }

        private static bool TryShift(GameObject entity, List<Rectangle> colliders, int dx, int dy)
        {
            Vector2 saved = entity.Position;
            entity.Position += new Vector2(dx, dy);
            if (!IsBlocked(entity.Hitbox, colliders)) return true;
            entity.Position = saved;
            return false;
        }
    }
}
