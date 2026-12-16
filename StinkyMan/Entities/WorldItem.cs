using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StinkyMan.Core;
using StinkyMan.World;

namespace StinkyMan.Entities
{
    public enum ItemType { Key, LegendaryCheese, HealCheese, Capsule, Soda, StinkHeart, Gloves, DungeonMap, Compass, BigKey, HeartFragment, DashPower, Croute, GrapplePower, ChargePower, Etiquette, BonLivraison, AuraPower, BadgeTour, Boots, Amulet }

    public class WorldItem : GameObject
    {
        public ItemType Type { get; }
        public string WorldId { get; }

        // Donne à chaque objet une hitbox complète de 60x60 (la taille d'une case)
        public override Rectangle Hitbox => new Rectangle((int)Position.X, (int)Position.Y, 36, 36);

        public WorldItem(ItemType type, Texture2D texture, Rectangle? sourceRect, Vector2 pos, string worldId)
            : base(texture, pos)
        {
            Type = type;
            SourceRectangle = sourceRect;
            WorldId = worldId;
        }

        public void OnPickup(Player player)
        {
            switch (Type)
            {
                case ItemType.Key:
                    player.KeyCount++;
                    GameSounds.KeyPickup?.Play();
                    break;
                case ItemType.LegendaryCheese:
                    player.HasBadBreath = true;
                    Quests.MainStage = Math.Max(Quests.MainStage, 11); // fromage mangé : CleanMan arrive
                    GameSounds.PowerUnlock?.Play();
                    break;
                case ItemType.Capsule:
                    player.Capsules++;
                    GameSounds.KeyPickup?.Play(0.7f, 0.4f, 0f);
                    break;
                case ItemType.Soda:
                    player.Sodas++;
                    GameSounds.KeyPickup?.Play(0.8f, 0.2f, 0f);
                    break;
                case ItemType.StinkHeart:
                    player.MaxStink += 20;
                    player.StinkMeter = player.MaxStink;
                    GameSounds.PowerUnlock?.Play();
                    break;
                case ItemType.Gloves:
                    Dungeon.HasGloves = true; Equipment.GlovesEquipped = true; Quests.MainStage = Math.Max(Quests.MainStage, 13);
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.DungeonMap:
                    Dungeon.HasMap = true; GameSounds.PowerUnlock?.Play(); break;
                case ItemType.Compass:
                    Dungeon.HasCompass = true; GameSounds.PowerUnlock?.Play(); break;
                case ItemType.BigKey:
                    Dungeon.HasBigKey = true; Quests.MainStage = Math.Max(Quests.MainStage, 15);
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.HeartFragment:
                    player.MaxStink += 5; player.StinkMeter = player.MaxStink;
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.DashPower:
                    player.HasDash = true;
                    Quests.MainStage = Math.Max(Quests.MainStage, 23);
                    GameSounds.PowerUnlock?.Play();
                    GameSounds.DashFart?.Play();
                    break;
                case ItemType.GrapplePower:
                    player.HasGrapple = true;
                    Quests.MainStage = System.Math.Max(Quests.MainStage, 30);
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.ChargePower:
                    player.HasCharge = true;
                    Quests.MainStage = System.Math.Max(Quests.MainStage, 33);
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.Etiquette:
                    Quests.MainStage = System.Math.Max(Quests.MainStage, 32);
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.BonLivraison:
                    Quests.MainStage = System.Math.Max(Quests.MainStage, 37);
                    WorldState.OpenedGates.Add("ville:porte-station");
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.AuraPower:
                    player.HasAura = true;
                    Quests.MainStage = System.Math.Max(Quests.MainStage, 39);
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.BadgeTour:
                    Quests.MainStage = System.Math.Max(Quests.MainStage, 41);
                    WorldState.OpenedGates.Add("tour:grille-badge");
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.Croute:
                    player.Croutes++;
                    // 4 croûtes = +1 coeur (puanteur max +20), appliqué à chaque palier
                    if (player.Croutes % 4 == 0)
                    { player.MaxStink += 20; player.StinkMeter = player.MaxStink; }
                    GameSounds.PowerUnlock?.Play();
                    break;
                case ItemType.Boots:
                    Equipment.HasBoots = true; Equipment.BootsEquipped = true;
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.Amulet:
                    Equipment.HasAmulet = true; Equipment.AmuletEquipped = true;
                    GameSounds.PowerUnlock?.Play(); break;
                case ItemType.HealCheese:
                    // Équilibrage jalon 8 : le soin suit la jauge max (35 au
                    // début, 25 % ensuite) au lieu de devenir dérisoire
                    // quand les coeurs ont triplé le max.
                    float heal = Math.Max(35f, player.MaxStink * 0.25f);
                    player.StinkMeter = MathHelper.Min(player.MaxStink, player.StinkMeter + heal);
                    GameSounds.KeyPickup?.Play();
                    break;
            }
            if (WorldId != null) WorldState.CollectedObjects.Add(WorldId);
            IsActive = false;
        }

        public override void Draw(SpriteBatch spriteBatch)
        {
            if (IsActive && Texture != null)
                spriteBatch.Draw(Texture, Hitbox, SourceRectangle, Color.White);
        }
    }
}
