using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StinkyMan.Entities;
using StinkyMan.Systems;

namespace StinkyMan.World
{
    public static class RoomHelper
    {
        public static bool IsBlocked(Rectangle hitbox, List<Rectangle> colliders)
        {
            foreach (var c in colliders)
                if (c.Intersects(hitbox)) return true;
            return false;
        }

        /// <summary>
        /// Résout les collisions axe par axe (X puis Y) : permet de glisser
        /// le long des murs et des objets au lieu de rester collé.
        /// </summary>
        public static void ResolveMovement(GameObject entity, Vector2 oldPos, List<Rectangle> colliders)
            => PhysicsSolver.Move(entity, oldPos, colliders);

        /// <summary>Variante joueur : décor dur + hitbox PNJ « molles »
        /// (bloquent seulement si le chevauchement empire, voir
        /// PhysicsSolver) — un PNJ ne peut jamais coincer le joueur.</summary>
        public static void ResolveMovement(GameObject entity, Vector2 oldPos,
                                           List<Rectangle> colliders,
                                           List<Rectangle> softColliders)
            => PhysicsSolver.Move(entity, oldPos, colliders, softColliders);

        public static void UpdateEnemies(GameTime gameTime, List<Enemy> enemies, Player player, List<Rectangle> colliders, System.Action<Enemy> onDeath = null)
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                Vector2 oldE = enemies[i].Position;
                // Aura Camouflage : stase fermentée, ennemis et projectiles
                // ralentis à 45% tant que l'aura tient (jalon 7)
                GameTime gt = player.IsAuraActive
                    ? new GameTime(gameTime.TotalGameTime,
                        System.TimeSpan.FromSeconds(gameTime.ElapsedGameTime.TotalSeconds * 0.45))
                    : gameTime;
                enemies[i].Update(gt, player);
                ResolveMovement(enemies[i], oldE, colliders);

                // Si l'ennemi est né ou poussé dans un obstacle, on le ressort
                if (IsBlocked(enemies[i].Hitbox, colliders))
                {
                    foreach (var offset in new[] { new Vector2(0,-8), new Vector2(0,8), new Vector2(-8,0), new Vector2(8,0),
                                                   new Vector2(0,-20), new Vector2(0,20), new Vector2(-20,0), new Vector2(20,0) })
                    {
                        Vector2 saved = enemies[i].Position;
                        enemies[i].Position += offset;
                        if (!IsBlocked(enemies[i].Hitbox, colliders)) break;
                        enemies[i].Position = saved;
                    }
                }

                if (!enemies[i].IsActive)
                {
                    onDeath?.Invoke(enemies[i]);
                    if (enemies[i].WorldId != null) WorldState.DefeatedEnemies.Add(enemies[i].WorldId);
                    enemies.RemoveAt(i);
                    continue;
                }

                // Contact : dégâts propres à l'espèce (boss 14-18), mais
                // jamais pendant la fenêtre de vulnérabilité du boss
                // (surchauffe/sonné/fatigué : SuppressContactDamage)
                if (!enemies[i].IsSleeping && !enemies[i].IsStunnedByGrapple &&
                    !enemies[i].SuppressContactDamage &&
                    !(enemies[i] is RatMeute meute && meute.Fleeing) &&
                    enemies[i].Hitbox.Intersects(player.Hitbox))
                {
                    Vector2 push = enemies[i].Hitbox.Center.ToVector2() - player.Hitbox.Center.ToVector2();
                    if (push == Vector2.Zero) push = new Vector2(1, 0);
                    push.Normalize();
                    enemies[i].Position += push * 6f;
                    player.TakeDamage(enemies[i].ContactDamageAmount,
                        enemies[i].Hitbox.Center.ToVector2());
                }
            }
        }
    }
}
