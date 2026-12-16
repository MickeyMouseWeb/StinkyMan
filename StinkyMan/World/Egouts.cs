using System.Collections.Generic;

namespace StinkyMan.World
{
    /// <summary>État du donjon 2 (les égouts, jalon 5) : carte, boussole,
    /// grande clé, salles visitées. 14 salles en grille : chaque porte
    /// ordinaire mène à la case voisine ; seul saut = l'échelle visible
    /// du secret coeur (case 0,0, conduit depuis la salle de la carte).</summary>
    public static class Egouts
    {
        public static bool HasMap { get; set; } = false;
        public static bool HasCompass { get; set; } = false;
        public static bool HasBigKey { get; set; } = false;
        public static HashSet<string> Visited { get; } = new HashSet<string>();

        public static readonly Dictionary<string, (int x, int y)> MapCells =
            new Dictionary<string, (int, int)>
        {
            ["egouts_secret_coeur"] = (0, 0),
            ["egouts_grandecle"] = (2, 0), ["egouts_antichambre"] = (3, 0),
            ["egouts_boss"] = (4, 0),
            ["egouts_carte"] = (1, 1), ["egouts_valves"] = (2, 1),
            ["egouts_fosse"] = (3, 1), ["egouts_tresor"] = (4, 1),
            ["egouts_galerie"] = (1, 2), ["egouts_hall"] = (2, 2),
            ["egouts_plantes"] = (3, 2), ["egouts_dash"] = (4, 2),
            ["egouts_entree"] = (2, 3), ["egouts_secret_croute"] = (3, 3),
        };

        public static bool IsEgoutsRoom(string id) =>
            id != null && id.StartsWith("egouts_");

        public static void Reset()
        {
            HasMap = HasCompass = HasBigKey = false;
            Visited.Clear();
        }
    }
}
