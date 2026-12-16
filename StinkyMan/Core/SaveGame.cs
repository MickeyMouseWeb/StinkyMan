using System;
using System.IO;
using Microsoft.Xna.Framework;
using StinkyMan.Entities;
using StinkyMan.UI;
using StinkyMan.World;

namespace StinkyMan.Core
{
    /// <summary>
    /// Sauvegarde de partie dans %LocalAppData%\StinkyMan\save.txt.
    /// Format simple clé=valeur, une ligne par donnée.
    /// </summary>
    public static class SaveGame
    {
        private static string SavePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StinkyMan", "save.txt");

        private static string BackupPath => SavePath + ".bak";
        private static string TempPath => SavePath + ".tmp";

        public static bool Exists => File.Exists(SavePath) || File.Exists(BackupPath);

        public static void Save(string roomId, Player player)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
            var lines = new[]
            {
                "room=" + roomId,
                "x=" + player.Position.X.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "y=" + player.Position.Y.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "stink=" + player.StinkMeter.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "keys=" + player.KeyCount,
                "capsules=" + player.Capsules,
                "sodas=" + player.Sodas,
                "mainStage=" + Quests.MainStage,
                "fliesKilled=" + Quests.FliesKilled,
                "oldLadyStage=" + Quests.OldLadyStage,
                "questVersion=2",
                "badBreath=" + player.HasBadBreath,
                "ambushCleared=" + player.CheeseAmbushCleared,
                "introPlayed=" + WorldState.IntroPlayed,
                "language=" + GameText.CurrentLanguage,
                "collected=" + string.Join(";", WorldState.CollectedObjects),
                "openedGates=" + string.Join(";", WorldState.OpenedGates),
                "defeated=" + string.Join(";", WorldState.DefeatedEnemies),
                "maxStink=" + player.MaxStink.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "dungeonMap=" + Dungeon.HasMap,
                "dungeonCompass=" + Dungeon.HasCompass,
                "dungeonGloves=" + Dungeon.HasGloves,
                "dungeonBigKey=" + Dungeon.HasBigKey,
                "dungeonVisited=" + string.Join(";", Dungeon.Visited),
                "hasDash=" + player.HasDash,
                "croutes=" + player.Croutes,
                "egoutsMap=" + Egouts.HasMap,
                "egoutsCompass=" + Egouts.HasCompass,
                "egoutsBigKey=" + Egouts.HasBigKey,
                "egoutsVisited=" + string.Join(";", Egouts.Visited),
                "fastTravelUnlocked=" + FastTravel.Unlocked,
                "fastTravelDiscovered=" + string.Join(";", FastTravel.Discovered),
                "hasGrapple=" + player.HasGrapple,
                "hasCharge=" + player.HasCharge,
                "hasBombes=" + player.HasBombes,
                "bombCount=" + player.BombCount,
                "pelleLevel=" + player.PelleLevel,
                "dechargeMap=" + Decharge.HasMap,
                "dechargeCompass=" + Decharge.HasCompass,
                "dechargeBigKey=" + Decharge.HasBigKey,
                "dechargeVisited=" + string.Join(";", Decharge.Visited),
                "stationMap=" + Station.HasMap,
                "stationCompass=" + Station.HasCompass,
                "stationBigKey=" + Station.HasBigKey,
                "stationVisited=" + string.Join(";", Station.Visited),
                "hasAura=" + player.HasAura,
                "entrepotMap=" + Entrepot.HasMap,
                "entrepotCompass=" + Entrepot.HasCompass,
                "entrepotBigKey=" + Entrepot.HasBigKey,
                "entrepotVisited=" + string.Join(";", Entrepot.Visited),
                "tourMap=" + Tour.HasMap,
                "tourCompass=" + Tour.HasCompass,
                "tourBigKey=" + Tour.HasBigKey,
                "tourVisited=" + string.Join(";", Tour.Visited),
                "hasBoots=" + Equipment.HasBoots,
                "hasAmulet=" + Equipment.HasAmulet,
                "glovesEquipped=" + Equipment.GlovesEquipped,
                "pelleEquipped=" + Equipment.PelleEquipped,
                "bootsEquipped=" + Equipment.BootsEquipped,
                "amuletEquipped=" + Equipment.AmuletEquipped,
                // Cinématiques d'histoire vues (une fois par événement).
                // Champ toujours écrit, même vide : son absence signale
                // une ancienne sauvegarde (déduction au chargement).
                "cutscenes=" + string.Join(";", WorldState.SeenCutscenes),
            };
            // Écriture atomique (jalon 8) : fichier temporaire puis
            // remplacement, l'ancienne sauvegarde devient le .bak.
            // Un crash pendant l'écriture ne peut plus corrompre la partie.
            try
            {
                File.WriteAllLines(TempPath, lines);
                if (File.Exists(SavePath))
                    File.Replace(TempPath, SavePath, BackupPath);
                else
                    File.Move(TempPath, SavePath);
            }
            catch
            {
                try { File.WriteAllLines(SavePath, lines); } catch { }
            }
        }

        /// <summary>Charge la sauvegarde. Jalon 8 : chaque champ est parsé
        /// en TryParse (une ligne corrompue n'invalide plus toute la partie),
        /// les valeurs sont bornées, et si le fichier principal est illisible
        /// on retombe sur le .bak. Retourne null seulement si rien n'est lisible.</summary>
        public static (string roomId, Vector2 position)? Load(Player player)
        {
            foreach (string path in new[] { SavePath, BackupPath })
            {
                if (!File.Exists(path)) continue;
                var loaded = TryLoad(path, player);
                if (loaded != null) return loaded;
            }
            return null;
        }

        private static (string roomId, Vector2 position)? TryLoad(string path, Player player)
        {
            try
            {
                string roomId = Game1.StartRoomId;
                float x = 92, y = 168;
                int questVersion = 1;
                bool sawCutscenesKey = false;
                WorldState.Reset();
                Quests.Reset();
                Dungeon.Reset();
                Egouts.Reset();
                FastTravel.Reset(); Decharge.Reset(); Station.Reset(); Entrepot.Reset(); Tour.Reset(); Equipment.Reset();
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                float F(string v, float dflt) =>
                    float.TryParse(v, System.Globalization.NumberStyles.Float, inv, out float f) ? f : dflt;
                int I(string v, int dflt) => int.TryParse(v, out int i) ? i : dflt;
                bool B(string v) => bool.TryParse(v, out bool b) && b;

                foreach (string line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    string key = line.Substring(0, eq);
                    string value = line.Substring(eq + 1);

                    switch (key)
                    {
                        case "room": roomId = value.Trim(); break;
                        case "x": x = F(value, x); break;
                        case "y": y = F(value, y); break;
                        case "stink": player.StinkMeter = F(value, 100f); break;
                        case "keys": player.KeyCount = I(value, 0); break;
                        case "capsules": player.Capsules = I(value, 0); break;
                        case "sodas": player.Sodas = I(value, 0); break;
                        case "mainStage": Quests.MainStage = I(value, 0); break;
                        case "fliesKilled": Quests.FliesKilled = I(value, 0); break;
                        case "oldLadyStage": Quests.OldLadyStage = I(value, 0); break;
                        case "questVersion": questVersion = I(value, 1); break;
                        case "badBreath": player.HasBadBreath = B(value); break;
                        case "ambushCleared": player.CheeseAmbushCleared = B(value); break;
                        case "introPlayed": WorldState.IntroPlayed = B(value); break;
                        case "language":
                            if (Enum.TryParse(value, out Language lang))
                                GameText.CurrentLanguage = lang;
                            break;
                        case "collected": AddAll(WorldState.CollectedObjects, value); break;
                        case "openedGates": AddAll(WorldState.OpenedGates, value); break;
                        case "defeated": AddAll(WorldState.DefeatedEnemies, value); break;
                        case "maxStink": player.MaxStink = F(value, 100f); break;
                        case "dungeonMap": Dungeon.HasMap = B(value); break;
                        case "dungeonCompass": Dungeon.HasCompass = B(value); break;
                        case "dungeonGloves": Dungeon.HasGloves = B(value); break;
                        case "dungeonBigKey": Dungeon.HasBigKey = B(value); break;
                        case "dungeonVisited": AddAll(Dungeon.Visited, value); break;
                        case "hasDash": player.HasDash = B(value); break;
                        case "croutes": player.Croutes = I(value, 0); break;
                        case "egoutsMap": Egouts.HasMap = B(value); break;
                        case "egoutsCompass": Egouts.HasCompass = B(value); break;
                        case "egoutsBigKey": Egouts.HasBigKey = B(value); break;
                        case "egoutsVisited": AddAll(Egouts.Visited, value); break;
                        case "fastTravelUnlocked": FastTravel.Unlocked = B(value); break;
                        case "fastTravelDiscovered": AddAll(FastTravel.Discovered, value); break;
                        case "hasGrapple": player.HasGrapple = B(value); break;
                        case "hasCharge": player.HasCharge = B(value); break;
                        case "hasBombes": player.HasBombes = B(value); break;
                        case "bombCount": player.BombCount = I(value, 0); break;
                        case "pelleLevel": player.PelleLevel = I(value, 0); break;
                        case "dechargeMap": Decharge.HasMap = B(value); break;
                        case "dechargeCompass": Decharge.HasCompass = B(value); break;
                        case "dechargeBigKey": Decharge.HasBigKey = B(value); break;
                        case "dechargeVisited": AddAll(Decharge.Visited, value); break;
                        case "stationMap": Station.HasMap = B(value); break;
                        case "stationCompass": Station.HasCompass = B(value); break;
                        case "stationBigKey": Station.HasBigKey = B(value); break;
                        case "stationVisited": AddAll(Station.Visited, value); break;
                        case "hasAura": player.HasAura = B(value); break;
                        case "entrepotMap": Entrepot.HasMap = B(value); break;
                        case "entrepotCompass": Entrepot.HasCompass = B(value); break;
                        case "entrepotBigKey": Entrepot.HasBigKey = B(value); break;
                        case "entrepotVisited": AddAll(Entrepot.Visited, value); break;
                        case "tourMap": Tour.HasMap = B(value); break;
                        case "tourCompass": Tour.HasCompass = B(value); break;
                        case "tourBigKey": Tour.HasBigKey = B(value); break;
                        case "tourVisited": AddAll(Tour.Visited, value); break;
                        case "hasBoots": Equipment.HasBoots = B(value); break;
                        case "hasAmulet": Equipment.HasAmulet = B(value); break;
                        case "glovesEquipped": Equipment.GlovesEquipped = B(value); break;
                        case "pelleEquipped": Equipment.PelleEquipped = B(value); break;
                        case "bootsEquipped": Equipment.BootsEquipped = B(value); break;
                        case "amuletEquipped": Equipment.AmuletEquipped = B(value); break;
                        case "cutscenes":
                            sawCutscenesKey = true;
                            AddAll(WorldState.SeenCutscenes, value);
                            break;
                    }
                }

                // Bornes saines : une sauvegarde trafiquée/corrompue ne doit
                // ni planter, ni donner un joueur mort ou hors de la salle.
                player.MaxStink = MathHelper.Clamp(player.MaxStink, 100f, 500f);
                player.StinkMeter = MathHelper.Clamp(player.StinkMeter, 1f, player.MaxStink);
                player.KeyCount = Math.Max(0, Math.Min(player.KeyCount, 99));
                player.Capsules = Math.Max(0, Math.Min(player.Capsules, 9999));
                player.Sodas = Math.Max(0, Math.Min(player.Sodas, 99));
                player.Croutes = Math.Max(0, Math.Min(player.Croutes, Completion.CroutesTotal));
                player.BombCount = Math.Max(0, Math.Min(player.BombCount, 9));
                player.PelleLevel = Math.Max(0, Math.Min(player.PelleLevel, 3));
                Quests.MainStage = Math.Max(0, Math.Min(Quests.MainStage, 46));
                Quests.FliesKilled = Math.Max(0, Math.Min(Quests.FliesKilled, Quests.FliesGoal));
                Quests.OldLadyStage = Math.Max(0, Math.Min(Quests.OldLadyStage, 2));
                x = MathHelper.Clamp(x, 40f, Game1.VirtualWidth - 100f);
                y = MathHelper.Clamp(y, 70f, Game1.VirtualHeight - 90f);
                if (!IsKnownRoom(roomId)) { roomId = Game1.StartRoomId; x = 92; y = 168; }

                // Ancienne sauvegarde : les étapes de quête ont changé, on recalcule
                if (questVersion < 2)
                {
                    Quests.MainStage = roomId.StartsWith("fromagerie_")
                        ? (player.HasBadBreath ? 12 : 10)
                        : !player.HasBadBreath ? 0
                        : roomId.StartsWith("village_") ? 2 : 1;
                    Quests.FliesKilled = 0;
                }

                // Ancienne sauvegarde sans champ cutscenes= : déduire
                // les scènes déjà vécues de la progression pour ne pas
                // rejouer le passé (compatibilité, aucun soft-lock).
                if (!sawCutscenesKey)
                    StoryCutscenes.InferSeenFromProgress(player, roomId);

                return (roomId, new Vector2(x, y));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Une salle inconnue donnerait une pièce vide sans sortie
        /// (soft-lock) : on valide contre les JSON de zones copiés à côté
        /// de l'exe quand ils sont présents.</summary>
        private static bool IsKnownRoom(string roomId)
        {
            if (string.IsNullOrEmpty(roomId) || roomId.Length > 40) return false;
            foreach (char c in roomId)
                if (!char.IsLower(c) && !char.IsDigit(c) && c != '_' && c != '-') return false;
            string zonesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "Content", "Data", "Zones");
            if (!Directory.Exists(zonesDir)) return true;
            return File.Exists(Path.Combine(zonesDir, roomId + ".json"));
        }

        private static void AddAll(System.Collections.Generic.HashSet<string> set, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            foreach (string item in value.Split(';'))
                if (item.Length > 0) set.Add(item);
        }
    }
}
