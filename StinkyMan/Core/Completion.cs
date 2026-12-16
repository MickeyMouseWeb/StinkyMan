using System;
using System.Collections.Generic;
using StinkyMan.Entities;
using StinkyMan.World;

namespace StinkyMan.Core
{
    /// <summary>
    /// Jalon 8 : complétion 100 % et succès, entièrement dérivés de l'état
    /// existant (aucun champ de sauvegarde nouveau, compatible anciennes
    /// parties). Points : succès d'histoire/pouvoirs/boss (1 chacun) +
    /// chaque croûte, plaque découverte, coeur et salle secrète visitée.
    /// Totaux vérifiés par tests/test_jalon8.py contre les vraies données.
    /// </summary>
    public static class Completion
    {
        public const int CroutesTotal = 12;   // 4 croûtes = +1 coeur, 3 paliers
        public const int PlaquesTotal = 12;   // FastTravel.Plaques
        public const int CoeursTotal = 13;    // StinkHeart dans Rooms.cs
        public const int SecretsTotal = 10;   // salles secrètes ci-dessous

        private static readonly string[] SecretRooms =
        {
            "fromagerie_-1_-1", "fromagerie_secret",
            "egouts_secret_coeur", "egouts_secret_croute",
            "decharge_secret_coeur", "decharge_secret_croute",
            "station_secret_coeur", "station_secret_croute",
            "entrepot_secret_coeur", "entrepot_secret_croute",
        };

        private static readonly string[] CoeurIds =
        {
            "coeur:coeur", "tresor:coeur", "egouts_secret_coeur:coeur",
            "egouts_tresor:coeur", "decharge_secret_coeur:coeur",
            "decharge_tresor:coeur", "station_secret_coeur:coeur",
            "station_tresor:coeur", "ville_2_1:coeur",
            "entrepot_secret_coeur:coeur", "entrepot_tresor:coeur",
            "tour3_archive:coeur", "tour4_tresor:coeur",
        };

        public static int CoeursCollected
        {
            get
            {
                int n = 0;
                foreach (string id in CoeurIds)
                    if (WorldState.CollectedObjects.Contains(id)) n++;
                return n;
            }
        }

        public static int SecretsVisited
        {
            get
            {
                int n = 0;
                foreach (string id in SecretRooms)
                    if (Dungeon.Visited.Contains(id) || Egouts.Visited.Contains(id) ||
                        Decharge.Visited.Contains(id) || Station.Visited.Contains(id) ||
                        Entrepot.Visited.Contains(id) || Tour.Visited.Contains(id)) n++;
                return n;
            }
        }

        /// <summary>Succès d'histoire (comptés 1 point chacun dans le %).</summary>
        public static List<(string id, string label, bool unlocked)> Achievements(Player p)
        {
            bool Def(string id) => WorldState.DefeatedEnemies.Contains(id);
            return new List<(string, string, bool)>
            {
                ("premier-rot", "Premier rot", p.HasBadBreath),
                ("gants", "Gants crasseux", Dungeon.HasGloves),
                ("aspirateur", "Aspirateur géant débranché", Def("boss:aspirateur")),
                ("margot", "Faveur de Margot", Quests.OldLadyStage >= 2),
                ("pet", "Pet propulsif", p.HasDash),
                ("roi", "Roi Rat-Gouttière déposé", Def("egouts:roi")),
                ("voyage", "Voyage rapide", FastTravel.Unlocked),
                ("grappin", "Grappin-liane", p.HasGrapple),
                ("compactor", "Compactor-X écrasé", Def("decharge:compactor")),
                ("charge", "Bottes Roquefort", p.HasCharge),
                ("bombes", "Bombes Camembert", p.HasBombes),
                ("hydre", "Hydre de mousse dissoute", Def("station:hydre")),
                ("aura", "Aura de poubelle", p.HasAura),
                ("parfumgirl", "ParfumGirl aspergée", Def("entrepot:parfumgirl")),
                ("baron", "Baron Von Eau-de-Cologne", Def("tour:baron")),
                ("fin", "PurifyCorp en faillite odorante", Quests.MainStage >= 46),
                ("pelle-doree", "Pelle dorée de compost", p.PelleLevel >= 3),
                ("croutes12", "12 croûtes de fromage", p.Croutes >= CroutesTotal),
                ("plaques12", "12 plaques de voyage", FastTravel.Discovered.Count >= PlaquesTotal),
                ("coeurs13", "13 coeurs de puanteur", CoeursCollected >= CoeursTotal),
            };
        }

        // Points d'histoire : les 17 premiers succès (croûtes/plaques/coeurs
        // sont comptés à l'unité ci-dessous, pas en double).
        private const int StoryAchievements = 17;

        public static int Points(Player p)
        {
            var ach = Achievements(p);
            int n = 0;
            for (int i = 0; i < StoryAchievements; i++) if (ach[i].unlocked) n++;
            n += Math.Min(p.Croutes, CroutesTotal);
            n += Math.Min(FastTravel.Discovered.Count, PlaquesTotal);
            n += CoeursCollected;
            n += SecretsVisited;
            return n;
        }

        public static int PointsTotal =>
            StoryAchievements + CroutesTotal + PlaquesTotal + CoeursTotal + SecretsTotal;

        public static int Percent(Player p) =>
            PointsTotal == 0 ? 0 : (int)Math.Round(100.0 * Points(p) / PointsTotal);
    }
}
