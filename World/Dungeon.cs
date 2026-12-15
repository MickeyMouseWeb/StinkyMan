using System.Collections.Generic;

namespace StinkyMan.World
{
    /// <summary>État du donjon fromagerie : carte, boussole, gants, grande clé,
    /// salles visitées. La carte du plan fait foi : 36 salles, grille 7x7.</summary>
    public static class Dungeon
    {
        public static bool HasMap { get; set; } = false;
        public static bool HasCompass { get; set; } = false;
        public static bool HasGloves { get; set; } = false;
        public static bool HasBigKey { get; set; } = false;
        public static HashSet<string> Visited { get; } = new HashSet<string>();
        public static string CurrentRoom { get; set; } = "";

        /// <summary>Position de chaque salle du donjon sur la grille de la carte.</summary>
        public static readonly Dictionary<string, (int x, int y)> MapCells =
            new Dictionary<string, (int, int)>
        {
            ["fromagerie_-1_-1"] = (0, 0), ["fromagerie_0_-1"] = (1, 0),
            ["fromagerie_boss"] = (4, 0), ["fromagerie_tresor"] = (5, 0),
            ["fromagerie_-1_0"] = (0, 1), ["fromagerie_0_0"] = (1, 1),
            ["fromagerie_1_0"] = (2, 1), ["fromagerie_2_0"] = (3, 1),
            ["fromagerie_antichambre"] = (4, 1), ["fromagerie_cleboss"] = (5, 1),
            ["fromagerie_atelier"] = (0, 2), ["fromagerie_0_1"] = (1, 2),
            ["fromagerie_cuves"] = (3, 2), ["fromagerie_gaz"] = (4, 2),
            ["fromagerie_chauffe"] = (5, 2),
            ["fromagerie_toiles"] = (3, 3), ["fromagerie_boussole"] = (5, 3),
            ["fromagerie_garde"] = (1, 4), ["fromagerie_carte"] = (2, 4),
            ["fromagerie_mouches"] = (3, 4), ["fromagerie_valves"] = (4, 4),
            ["fromagerie_secret"] = (5, 4),
            ["fromagerie_egouts"] = (4, 5),
        };

        /// <summary>Égout-nord : sous-sol hors grille, encadré séparé sur la carte.</summary>
        public const string BasementRoom = "fromagerie_egoutnord";

        public static bool IsDungeonRoom(string id) =>
            id != null && id.StartsWith("fromagerie_");

        public static void Reset()
        {
            HasMap = HasCompass = HasGloves = HasBigKey = false;
            Visited.Clear();
        }
    }
}
