using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace StinkyMan.Core
{
    /// <summary>
    /// Tous les assets du jeu, chargés une fois.
    /// Les pièces sont des fonds pré-rendus (fond-*.png) et les objets des
    /// sprites détourés (prop-*.png) : plus aucun tileset en grille.
    /// </summary>
    public static class Assets
    {
        public static GraphicsDevice GraphicsDevice { get; private set; }
        public static Texture2D Pixel { get; private set; }
        public static Texture2D Shadow { get; private set; }
        public static Texture2D StinkyMan { get; private set; }
        public static Texture2D ParfumGirl { get; private set; }
        public static Texture2D VacuumBot { get; private set; }
        public static Texture2D VacuumBotMk2 { get; private set; }
        public static Texture2D TourelleAerosol { get; private set; }
        public static Texture2D CompactorX { get; private set; }
        public static Texture2D DroneCamera { get; private set; }
        public static Texture2D Ferrailleur { get; private set; }
        public static Texture2D GardeElite { get; private set; }
        public static Texture2D BaronCologne { get; private set; }
        public static Texture2D CleanMan { get; private set; }
        public static Texture2D KeyIcon { get; private set; }
        public static Texture2D Rat { get; private set; }
        public static Texture2D RatFromage { get; private set; }
        public static Texture2D RatBlinde { get; private set; }
        public static Texture2D RatAlpha { get; private set; }
        public static Texture2D RoiRat { get; private set; }
        public static Texture2D Mouche { get; private set; }
        public static Texture2D ChauveSouris { get; private set; }
        public static Texture2D AraigneeCrasse { get; private set; }
        public static Texture2D FromageVivant { get; private set; }
        public static Texture2D PlanteCarnivore { get; private set; }
        public static Texture2D BlobMousse { get; private set; }
        public static Texture2D Canette { get; private set; }
        public static Texture2D Capsule { get; private set; }
        public static Texture2D Pnj { get; private set; }
        public static Texture2D CadreMurs { get; private set; }
        private static readonly System.Collections.Generic.Dictionary<string, Texture2D> pnjSheets =
            new System.Collections.Generic.Dictionary<string, Texture2D>();
        public static Texture2D PnjSheet(string id) => pnjSheets[id];
        public static SoundEffect BurpSound { get; private set; }
        public static SpriteFont GameFont { get; private set; }

        private static readonly Dictionary<string, Texture2D> backgrounds = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Texture2D> props = new Dictionary<string, Texture2D>();

        public static Texture2D Background(string roomId) => backgrounds[roomId];
        public static Texture2D Prop(string name) => props[name];

        private static readonly string[] RoomIds =
        {
            "ruelle_-1_0", "ruelle_0_0", "ruelle_1_0", "ruelle_1_1", "ruelle_0_1",
            "fromagerie_0_0", "fromagerie_0_-1", "fromagerie_1_0", "fromagerie_-1_0", "fromagerie_-1_-1", "fromagerie_2_0", "fromagerie_0_1",
            "fromagerie_atelier", "fromagerie_cuves", "fromagerie_gaz", "fromagerie_chauffe", "fromagerie_boussole", "fromagerie_toiles", "fromagerie_mouches", "fromagerie_carte", "fromagerie_garde", "fromagerie_valves", "fromagerie_secret", "fromagerie_egouts", "fromagerie_egoutnord", "fromagerie_antichambre", "fromagerie_cleboss", "fromagerie_boss", "fromagerie_tresor",
            "cour_usine", "route_0_0", "route_1_0", "route_0_1", "route_1_1", "village_0_0", "village_1_0", "village_0_1", "village_1_1", "village_2_0",
            "egouts_entree", "egouts_hall", "egouts_galerie", "egouts_carte", "egouts_valves", "egouts_plantes", "egouts_dash", "egouts_fosse", "egouts_grandecle", "egouts_antichambre", "egouts_boss", "egouts_tresor", "egouts_secret_coeur", "egouts_secret_croute",
            "nord_0_0", "nord_1_0", "nord_1_1", "nord_2_0",
            "decharge_entree", "decharge_hall", "decharge_aimants", "decharge_secret_croute", "decharge_carte", "decharge_blocs", "decharge_fosse", "decharge_grappin", "decharge_secret_coeur", "decharge_grandecle", "decharge_antichambre", "decharge_boss", "decharge_tresor",
            "marais_0_0", "marais_1_0", "marais_1_1", "marais_2_0",
            "station_entree", "station_hall", "station_acide", "station_secret_coeur", "station_carte", "station_charge", "station_vannes", "station_bombes", "station_secret_croute", "station_grandecle", "station_antichambre", "station_boss", "station_tresor",
            "ville_0_0", "ville_1_0", "ville_1_1", "ville_2_0", "ville_2_1", "ville_3_0",
            "entrepot_entree", "entrepot_hall", "entrepot_cuves", "entrepot_secret_croute", "entrepot_carte", "entrepot_aura", "entrepot_vannes", "entrepot_sabotage", "entrepot_secret_coeur", "entrepot_grandecle", "entrepot_antichambre", "entrepot_boss", "entrepot_tresor",
            "tour_0_0",
            "tour1_entree", "tour1_hall", "tour1_securite", "tour1_carte", "tour1_ascenseur",
            "tour2_entree", "tour2_hall", "tour2_labo", "tour2_galerie", "tour2_ascenseur",
            "tour3_entree", "tour3_hall", "tour3_cuves", "tour3_archive", "tour3_ascenseur",
            "tour4_entree", "tour4_antichambre", "tour4_boss", "tour4_tresor",
        };

        private static readonly string[] PropNames =
        {
            "sacs", "dumpster-ouvert", "dumpster-ferme", "baril", "caisses", "boites",
            "cone", "pneu", "palette", "poubelles", "dechets", "fromage", "vadrouille",
            "arbre-mort", "cloture", "tas-dechets", "buisson-mort",
            "etal", "maison", "fontaine-verte", "caisses-sacs",
            "plaque-switch", "porte-bois", "etagere", "comptoir", "cuve", "table-labo", "table-labo-vide", "meules", "tonneaux",
            "caisses-paille", "grille-fer", "grille-est", "grille-fer-nord", "grille-fer-sud", "toile-nord", "toile-sud", "toile-est", "tuyaux", "sacs-usine",
            "fromages-suspendus", "porte", "grillage", "coffre", "levier", "brasero", "toile", "vanne", "pilier", "bloc-lourd", "porte-boss", "four", "statue-aspi",
            "plaque-voyage", "turbine", "echelle", "dalle-vitesse",
            "poteau-grappin", "bloc-metal", "mur-fissure-nord", "mur-fissure-sud", "mur-fissure-est",
            "bombe-camembert", "pelle", "aimant", "etiquette",
            "camera", "generateur", "badge", "aura", "lampadaire", "panneau",
            "icone-gants", "icone-pet", "icone-charge", "icone-grappin", "icone-carte",
            "icone-boussole", "icone-grande-cle", "icone-cle", "icone-coeur",
            "icone-fragment-coeur", "icone-croute", "icone-bottes", "icone-amulette", "icone-haleine",
        };

        public static void Load(ContentManager content, GraphicsDevice gd)
        {
            GraphicsDevice = gd;
            Pixel = new Texture2D(gd, 1, 1);
            Pixel.SetData(new[] { Color.White });

            GameSounds.Load(content);

            foreach (string id in RoomIds)
                backgrounds[id] = content.Load<Texture2D>("fond-" + id);

            foreach (string name in PropNames)
                props[name] = content.Load<Texture2D>("prop-" + name);

            Shadow = TextureFactory.CreateSoftCircle(gd, 64);
            StinkyMan = content.Load<Texture2D>("stinkyMan");
            ParfumGirl = content.Load<Texture2D>("parfumGirl");
            VacuumBot = content.Load<Texture2D>("vacuumbot");
            VacuumBotMk2 = content.Load<Texture2D>("vacuumbotMk2");
            TourelleAerosol = content.Load<Texture2D>("tourelleAerosol");
            CompactorX = content.Load<Texture2D>("compactorX");
            DroneCamera = content.Load<Texture2D>("droneCamera");
            Ferrailleur = content.Load<Texture2D>("ferrailleur");
            GardeElite = content.Load<Texture2D>("gardeElite");
            BaronCologne = content.Load<Texture2D>("baronCologne");
            CleanMan = content.Load<Texture2D>("cleanMan");
            KeyIcon = TextureFactory.CreateKeyTexture(gd);
            Rat = content.Load<Texture2D>("rat");
            RatFromage = content.Load<Texture2D>("ratFromage");
            RatBlinde = content.Load<Texture2D>("ratBlinde");
            RatAlpha = content.Load<Texture2D>("ratAlpha");
            RoiRat = content.Load<Texture2D>("roiRat");
            Mouche = content.Load<Texture2D>("mouche");
            ChauveSouris = content.Load<Texture2D>("chauveSouris");
            AraigneeCrasse = content.Load<Texture2D>("araigneeCrasse");
            FromageVivant = content.Load<Texture2D>("fromageVivant");
            PlanteCarnivore = content.Load<Texture2D>("planteCarnivore");
            BlobMousse = content.Load<Texture2D>("blobMousse");
            Canette = content.Load<Texture2D>("canette");
            Capsule = content.Load<Texture2D>("capsule");
            Pnj = content.Load<Texture2D>("pnj");
            CadreMurs = content.Load<Texture2D>("cadre-murs");
            // Une feuille 4x4 propre par PNJ humain (vendeuse/concierge/
            // gedeon/savant : variantes recolorées, tools/fix_pnj_sheets.py)
            foreach (string id in new[] { "marchand", "margot", "fermier", "forgeron",
                                          "gedeon", "savant", "concierge", "vendeuse" })
                pnjSheets[id] = content.Load<Texture2D>("pnj-" + id);
            BurpSound = content.Load<SoundEffect>("burp");
            GameFont = content.Load<SpriteFont>("GameFont");
        }
    }
}
