using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace StinkyMan.World
{
    /// <summary>Voyage rapide par plaques d'égout (jalon 5).
    /// Plaques : ruelle, place du village, hall des égouts, trésor.
    /// Découverte en s'approchant ; réseau débloqué seulement après le
    /// boss, en touchant la plaque du trésor. État sauvegardé.</summary>
    public static class FastTravel
    {
        public static bool Unlocked { get; set; } = false;
        public static HashSet<string> Discovered { get; } = new HashSet<string>();

        /// <summary>plaqueId -> (salle, arrivée, libellé menu)</summary>
        public static readonly Dictionary<string, (string room, Vector2 spawn, string label)> Plaques =
            new Dictionary<string, (string, Vector2, string)>
        {
            ["plaque:ruelle"] = ("ruelle_0_0", new Vector2(358, 300), "Ruelle de StinkyMan"),
            ["plaque:village"] = ("village_0_0", new Vector2(358, 300), "Place du village"),
            ["plaque:hall"] = ("egouts_hall", new Vector2(358, 300), "Hall des égouts"),
            ["plaque:tresor"] = ("egouts_tresor", new Vector2(358, 260), "Trésor des égouts"),
            ["plaque:nord"] = ("nord_1_0", new Vector2(358, 300), "Hameau Féraille"),
            ["plaque:decharge"] = ("decharge_tresor", new Vector2(250, 300), "Trésor de la décharge"),
            ["plaque:marais"] = ("marais_1_0", new Vector2(358, 300), "Cabane du savant"),
            ["plaque:station"] = ("station_tresor", new Vector2(358, 300), "Trésor de la station"),
            ["plaque:ville"] = ("ville_0_0", new Vector2(358, 300), "Centre-ville stérisé"),
            ["plaque:entrepot"] = ("entrepot_tresor", new Vector2(250, 300), "Trésor de l'entrepôt"),
            ["plaque:tour"] = ("tour_0_0", new Vector2(358, 300), "Parvis de la Tour"),
            ["plaque:tour-sommet"] = ("tour4_tresor", new Vector2(170, 300), "Sommet de la Tour"),
        };

        /// <summary>Où se trouve physiquement chaque plaque (salle de la plaque).</summary>
        public static string PlaqueRoom(string plaqueId) =>
            Plaques.TryGetValue(plaqueId, out var p) ? p.room : null;

        public static void Reset()
        {
            Unlocked = false;
            Discovered.Clear();
        }
    }
}
