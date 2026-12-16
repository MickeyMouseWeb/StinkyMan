using System.Collections.Generic;

namespace StinkyMan.World
{
    public static class WorldState
    {
        // Stocke l'identifiant unique ("nomCarte:ligne,colonne") de tout ce qui a déjà été fait
        public static HashSet<string> CollectedObjects { get; } = new HashSet<string>();
        public static HashSet<string> OpenedGates { get; } = new HashSet<string>();
        public static HashSet<string> DefeatedEnemies { get; } = new HashSet<string>();

        // La cinématique d'ouverture ne joue qu'une fois par partie
        public static bool IntroPlayed { get; set; } = false;

        // Cinématiques d'histoire déjà vues (StoryCutscenes) : une fois
        // par événement, sauvegardées dans le champ "cutscenes=".
        public static HashSet<string> SeenCutscenes { get; } = new HashSet<string>();

        // Génère automatiquement un identifiant unique basé sur la salle et la case (row, col)
        public static string MakeId(string mapName, int row, int col)
        {
            return $"{mapName}:{row},{col}";
        }

        // Réinitialise tout le monde lors d'une nouvelle partie ou d'un Game Over
        public static void Reset()
        {
            CollectedObjects.Clear();
            OpenedGates.Clear();
            DefeatedEnemies.Clear();
            SeenCutscenes.Clear();
            IntroPlayed = false;
        }
    }
}
