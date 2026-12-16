using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace StinkyMan.Core
{
    /// <summary>
    /// Tous les sons sont des fichiers audio dans Content (WAV générés
    /// hors-ligne, chantier C). Aucune synthèse à l'exécution : si un asset
    /// manque, le son est simplement absent (null) au lieu d'être fabriqué
    /// en C#. Chaque action, chaque famille d'ennemi et chaque boss a son
    /// propre fichier.
    /// </summary>
    public static class GameSounds
    {
        public static SoundEffect KeyPickup { get; private set; }
        public static SoundEffect GateOpen { get; private set; }
        public static SoundEffect DoorOpen { get; private set; }
        public static SoundEffect PowerUnlock { get; private set; }
        public static SoundEffect PlayerHurt { get; private set; }
        public static SoundEffect Footstep { get; private set; }
        public static SoundEffect MenuClick { get; private set; }

        public static SoundEffect EnemyHit { get; private set; }
        public static SoundEffect EnemyDie { get; private set; }
        public static SoundEffect ParfumSpray { get; private set; }
        public static SoundEffect ParfumGirlEw { get; private set; }
        public static SoundEffect VacuumMove { get; private set; }
        public static SoundEffect VacuumSuck { get; private set; }
        /// <summary>Aspiration puissante de l'Aspirateur Géant (boss).</summary>
        public static SoundEffect BossVacuumSuck { get; private set; }
        /// <summary>Moteur qui surchauffe / s'étouffe (fenêtre du boss).</summary>
        public static SoundEffect BossOverheat { get; private set; }
        public static SoundEffect CleanManShoot { get; private set; }
        public static SoundEffect CleanManHurt { get; private set; }
        public static SoundEffect DashFart { get; private set; }
        public static SoundEffect ChargeRoar { get; private set; }
        public static SoundEffect SodaFizz { get; private set; }
        public static SoundEffect EquipClick { get; private set; }
        // Poussée lourde (Michael 2026-12-15) : frottement bois vs métal,
        // grognement d'effort, petit pet d'effort.
        public static SoundEffect PushScrapeWood { get; private set; }
        public static SoundEffect PushScrapeMetal { get; private set; }
        public static SoundEffect PushGrunt { get; private set; }
        public static SoundEffect PushFart { get; private set; }
        // Plaques de pression : mécanisme enfoncé / relâché / grille liée.
        public static SoundEffect PlatePress { get; private set; }
        public static SoundEffect PlateRelease { get; private set; }
        public static SoundEffect PlateGateOpen { get; private set; }

        // Sons distincts par famille d'ennemi et par boss :
        // hit<Nom>.wav / die<Nom>.wav dans Content.
        private static readonly Dictionary<string, SoundEffect> hitByFamily =
            new Dictionary<string, SoundEffect>();
        private static readonly Dictionary<string, SoundEffect> dieByFamily =
            new Dictionary<string, SoundEffect>();

        // Nom de classe C# de l'ennemi -> famille sonore.
        private static readonly Dictionary<string, string> familyOf =
            new Dictionary<string, string>
            {
                { "Rat", "Rat" }, { "RatBlinde", "Rat" },
                { "Mouche", "Mouche" }, { "MoucheGeante", "Mouche" }, { "Essaim", "Mouche" },
                { "ChauveSouris", "ChauveSouris" },
                { "AraigneeCrasse", "Araignee" },
                { "FromageVivant", "Fromage" },
                { "PlanteCarnivore", "Plante" },
                { "BlobMousse", "Blob" },
                { "VacuumBot", "Vacuum" }, { "VacuumMK2", "Vacuum" },
                { "ParfumGirl", "Parfum" },
                { "Ferrailleur", "Ferrailleur" },
                { "GardeElite", "Garde" },
                { "DroneCamera", "Drone" },
                { "TourelleAerosol", "Tourelle" },
                // Boss : voix propres, plus graves et plus longues.
                { "BossVacuum", "BossVacuum" },
                { "RoiRatGouttiere", "RoiRat" },
                { "HydreMousse", "Hydre" },
                { "BlobGeant", "BlobGeant" },
                { "CompactorX", "Compactor" },
                { "ParfumGirlBoss", "ParfumBoss" },
                { "BaronVonEauDeCologne", "Baron" },
            };

        public static void Load(ContentManager content)
        {
            KeyPickup = LoadOrNull(content, "keyPickup");
            GateOpen = LoadOrNull(content, "gateOpen");
            DoorOpen = LoadOrNull(content, "doorOpen");
            PowerUnlock = LoadOrNull(content, "powerUnlock");
            PlayerHurt = LoadOrNull(content, "playerHurt");
            Footstep = LoadOrNull(content, "footstep");
            MenuClick = LoadOrNull(content, "menuClick");

            EnemyHit = LoadOrNull(content, "enemyHit");
            EnemyDie = LoadOrNull(content, "enemyDie");
            ParfumSpray = LoadOrNull(content, "parfumSpray");
            ParfumGirlEw = LoadOrNull(content, "parfumGirlEw");
            VacuumMove = LoadOrNull(content, "vacuumMove");
            VacuumSuck = LoadOrNull(content, "vacuumSuck");
            BossVacuumSuck = LoadOrNull(content, "bossVacuumSuck");
            BossOverheat = LoadOrNull(content, "bossOverheat");
            CleanManShoot = LoadOrNull(content, "cleanManShoot");
            CleanManHurt = LoadOrNull(content, "cleanManHurt");
            DashFart = LoadOrNull(content, "dashFart");
            ChargeRoar = LoadOrNull(content, "chargeRoar");
            SodaFizz = LoadOrNull(content, "sodaFizz");
            EquipClick = LoadOrNull(content, "equipClick");
            PushScrapeWood = LoadOrNull(content, "pushScrapeWood");
            PushScrapeMetal = LoadOrNull(content, "pushScrapeMetal");
            PushGrunt = LoadOrNull(content, "pushGrunt");
            PushFart = LoadOrNull(content, "pushFart");
            PlatePress = LoadOrNull(content, "platePress");
            PlateRelease = LoadOrNull(content, "plateRelease");
            PlateGateOpen = LoadOrNull(content, "plateGateOpen");

            foreach (string family in new HashSet<string>(familyOf.Values))
            {
                hitByFamily[family] = LoadOrNull(content, "hit" + family);
                dieByFamily[family] = LoadOrNull(content, "die" + family);
            }

            // La musique par zone est aussi en fichiers (music-<theme>.wav) ;
            // MusicPlayer n'a pas accès au ContentManager autrement.
            MusicPlayer.Load(content);
        }

        /// <summary>Son de coup propre à l'ennemi (repli : EnemyHit générique).</summary>
        public static SoundEffect HitFor(string enemyTypeName)
        {
            if (enemyTypeName != null
                && familyOf.TryGetValue(enemyTypeName, out string family)
                && hitByFamily.TryGetValue(family, out SoundEffect s) && s != null)
                return s;
            return EnemyHit;
        }

        /// <summary>Son de mort propre à l'ennemi (repli : EnemyDie générique).</summary>
        public static SoundEffect DieFor(string enemyTypeName)
        {
            if (enemyTypeName != null
                && familyOf.TryGetValue(enemyTypeName, out string family)
                && dieByFamily.TryGetValue(family, out SoundEffect s) && s != null)
                return s;
            return EnemyDie;
        }

        public static void PlayEnemyHit(string enemyTypeName) => HitFor(enemyTypeName)?.Play();
        public static void PlayEnemyDie(string enemyTypeName) => DieFor(enemyTypeName)?.Play();

        private static SoundEffect LoadOrNull(ContentManager content, string assetName)
        {
            try { return content.Load<SoundEffect>(assetName); }
            catch { return null; }
        }
    }
}
