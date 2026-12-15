using System.Collections.Generic;

namespace StinkyMan.World
{
    /// <summary>État du donjon 3 (Grande Décharge / Casse Auto, jalon 6) :
    /// carte, boussole, grande clé, salles visitées. 13 salles en grille :
    /// chaque porte ordinaire mène à la case voisine ; seuls sauts = les
    /// portes visibles (casse à l'entrée, sortie arrière vers les marais).</summary>
    public static class Decharge
    {
        public static bool HasMap { get; set; } = false;
        public static bool HasCompass { get; set; } = false;
        public static bool HasBigKey { get; set; } = false;
        public static HashSet<string> Visited { get; } = new HashSet<string>();

        public static readonly Dictionary<string, (int x, int y)> MapCells =
            new Dictionary<string, (int, int)>
        {
            ["decharge_secret_croute"] = (0, 0), ["decharge_carte"] = (1, 0),
            ["decharge_grandecle"] = (2, 0), ["decharge_antichambre"] = (3, 0),
            ["decharge_boss"] = (4, 0),
            ["decharge_aimants"] = (0, 1), ["decharge_hall"] = (1, 1),
            ["decharge_blocs"] = (2, 1), ["decharge_grappin"] = (3, 1),
            ["decharge_tresor"] = (4, 1),
            ["decharge_entree"] = (1, 2), ["decharge_fosse"] = (2, 2),
            ["decharge_secret_coeur"] = (3, 2),
        };

        public static bool IsDechargeRoom(string id) =>
            id != null && id.StartsWith("decharge_");

        public static void Reset()
        {
            HasMap = HasCompass = HasBigKey = false;
            Visited.Clear();
        }
    }

    /// <summary>État du donjon 4 (Station d'Épuration, jalon 6) : même
    /// grille 5x3, porte visible à l'entrée depuis les marais.</summary>
    public static class Station
    {
        public static bool HasMap { get; set; } = false;
        public static bool HasCompass { get; set; } = false;
        public static bool HasBigKey { get; set; } = false;
        public static HashSet<string> Visited { get; } = new HashSet<string>();

        public static readonly Dictionary<string, (int x, int y)> MapCells =
            new Dictionary<string, (int, int)>
        {
            ["station_secret_coeur"] = (0, 0), ["station_carte"] = (1, 0),
            ["station_grandecle"] = (2, 0), ["station_antichambre"] = (3, 0),
            ["station_boss"] = (4, 0),
            ["station_acide"] = (0, 1), ["station_hall"] = (1, 1),
            ["station_charge"] = (2, 1), ["station_bombes"] = (3, 1),
            ["station_tresor"] = (4, 1),
            ["station_entree"] = (1, 2), ["station_vannes"] = (2, 2),
            ["station_secret_croute"] = (3, 2),
        };

        public static bool IsStationRoom(string id) =>
            id != null && id.StartsWith("station_");

        public static void Reset()
        {
            HasMap = HasCompass = HasBigKey = false;
            Visited.Clear();
        }
    }
}
