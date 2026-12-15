using System.Collections.Generic;

namespace StinkyMan.World
{
    /// <summary>État du donjon 5 (Entrepôt Logistique Purify, jalon 7) :
    /// carte, boussole, grande clé, salles visitées. 13 salles en grille :
    /// chaque porte ordinaire mène à la case voisine ; seul saut = la
    /// porte visible depuis ville_3_0.</summary>
    public static class Entrepot
    {
        public static bool HasMap { get; set; } = false;
        public static bool HasCompass { get; set; } = false;
        public static bool HasBigKey { get; set; } = false;
        public static HashSet<string> Visited { get; } = new HashSet<string>();

        public static readonly Dictionary<string, (int x, int y)> MapCells =
            new Dictionary<string, (int, int)>
        {
            ["entrepot_secret_croute"] = (0, 0), ["entrepot_carte"] = (1, 0),
            ["entrepot_grandecle"] = (2, 0), ["entrepot_antichambre"] = (3, 0),
            ["entrepot_boss"] = (4, 0),
            ["entrepot_cuves"] = (0, 1), ["entrepot_hall"] = (1, 1),
            ["entrepot_aura"] = (2, 1), ["entrepot_sabotage"] = (3, 1),
            ["entrepot_tresor"] = (4, 1),
            ["entrepot_entree"] = (1, 2), ["entrepot_vannes"] = (2, 2),
            ["entrepot_secret_coeur"] = (3, 2),
        };

        public static bool IsEntrepotRoom(string id) =>
            id != null && id.StartsWith("entrepot_");

        public static void Reset()
        {
            HasMap = HasCompass = HasBigKey = false;
            Visited.Clear();
        }
    }

    /// <summary>État du donjon 6 (Tour PurifyCorp, jalon 7) : 19 salles
    /// sur 4 étages. Cases décalées par étage (y = étage*3 + local) pour
    /// la carte pause ; les escaliers entre étages sont des sorties
    /// internes visibles, jamais des portes ordinaires qui téléportent.</summary>
    public static class Tour
    {
        public static bool HasMap { get; set; } = false;
        public static bool HasCompass { get; set; } = false;
        public static bool HasBigKey { get; set; } = false;
        public static HashSet<string> Visited { get; } = new HashSet<string>();

        public static readonly Dictionary<string, (int x, int y)> MapCells =
            new Dictionary<string, (int, int)>
        {
            // Étage 1
            ["tour1_carte"] = (1, 0),
            ["tour1_securite"] = (0, 1), ["tour1_hall"] = (1, 1),
            ["tour1_ascenseur"] = (2, 1),
            ["tour1_entree"] = (1, 2),
            // Étage 2
            ["tour2_galerie"] = (1, 3),
            ["tour2_labo"] = (0, 4), ["tour2_hall"] = (1, 4),
            ["tour2_ascenseur"] = (2, 4),
            ["tour2_entree"] = (1, 5),
            // Étage 3
            ["tour3_archive"] = (1, 6),
            ["tour3_cuves"] = (0, 7), ["tour3_hall"] = (1, 7),
            ["tour3_ascenseur"] = (2, 7),
            ["tour3_entree"] = (1, 8),
            // Étage 4
            ["tour4_entree"] = (0, 10), ["tour4_antichambre"] = (1, 10),
            ["tour4_boss"] = (2, 10),
            ["tour4_tresor"] = (2, 11),
        };

        public static bool IsTourRoom(string id) =>
            id != null && (id.StartsWith("tour1_") || id.StartsWith("tour2_") ||
                           id.StartsWith("tour3_") || id.StartsWith("tour4_"));

        public static void Reset()
        {
            HasMap = HasCompass = HasBigKey = false;
            Visited.Clear();
        }
    }
}
