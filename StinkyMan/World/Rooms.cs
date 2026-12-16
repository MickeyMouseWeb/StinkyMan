using Microsoft.Xna.Framework;
using StinkyMan.Core;
using StinkyMan.Entities;

namespace StinkyMan.World
{
    /// <summary>
    /// Définition des 8 pièces du début de jeu : props posés logiquement,
    /// ennemis, objets, sorties. Les fonds (sol, murs avec coins, décals,
    /// miettes) sont pré-rendus dans Content/fond-*.png.
    /// Coordonnées virtuelles 780x480. Cadre de murs : face nord jusqu'à
    /// y=66, côtés x&lt;33 et x&gt;747, mur sud dès y=447.
    /// </summary>
    public static class Rooms
    {
        // Pose un prop par sa base (le point qui touche le sol)
        private static Prop P(string sprite, float x, float baseY, int width)
        {
            var tex = Assets.Prop(sprite);
            int height = (int)(width * (float)tex.Height / tex.Width);
            return new Prop(sprite, x, baseY - height, width);
        }

        private static Exit E(string target, float spawnX, float spawnY) =>
            new Exit(new Rectangle(758, 190, 22, 150), target, new Vector2(spawnX, spawnY));
        private static Exit W(string target, float spawnX, float spawnY) =>
            new Exit(new Rectangle(0, 190, 22, 150), target, new Vector2(spawnX, spawnY));
        private static Exit N(string target, float spawnX, float spawnY) =>
            new Exit(new Rectangle(340, 0, 100, 26), target, new Vector2(spawnX, spawnY));
        private static Exit S(string target, float spawnX, float spawnY) =>
            new Exit(new Rectangle(340, 454, 100, 26), target, new Vector2(spawnX, spawnY));

        public static void Build(Room room)
        {
            switch (room.Id)
            {
                case "ruelle_-1_0": // Le coin de StinkyMan : réveil dans le dumpster
                    room.Openings.Add('E');
                    // Tailles naturelles (joueur ~60x72) et aucun chevauchement :
                    // cône 30x38, pneu 48x36, boîtes loin du mur est et du passage
                    room.Props.Add(P("dumpster-ouvert", 48, 179, 128));
                    room.Props.Add(P("sacs", 196, 161, 92));
                    room.Props.Add(P("baril", 532, 157, 38));
                    room.Props.Add(P("caisses", 584, 156, 64));
                    room.Props.Add(P("boites", 660, 153, 62));
                    room.Props.Add(P("poubelles", 48, 414, 80));
                    room.Props.Add(P("dechets", 300, 435, 92));
                    room.Props.Add(P("cone", 520, 416, 30));
                    room.Props.Add(P("pneu", 640, 420, 48));
                    room.Crumbs.AddRange(new[] { new Vector2(300, 255), new Vector2(420, 248),
                        new Vector2(540, 255), new Vector2(660, 250) });
                    room.Exits.Add(E("ruelle_0_0", 52, 232));
                    break;

                case "ruelle_0_0":
                    room.Openings.Add('W'); room.Openings.Add('E');
                    room.Props.Add(P("dumpster-ferme", 56, 168, 120));
                    room.Props.Add(P("caisses", 300, 156, 64));
                    room.Props.Add(P("sacs", 392, 158, 80));
                    room.Props.Add(P("poubelles", 648, 162, 72));
                    room.Props.Add(P("baril", 160, 336, 38));
                    room.Props.Add(P("boites", 560, 346, 62));
                    room.Props.Add(P("palette", 340, 424, 64));
                    room.Props.Add(P("dechets", 652, 428, 58));
                    room.Crumbs.AddRange(new[] { new Vector2(120, 255), new Vector2(280, 248),
                        new Vector2(450, 255), new Vector2(620, 250) });
                    room.Exits.Add(W("ruelle_-1_0", 676, 232));
                    room.Exits.Add(E("ruelle_1_0", 52, 232));
                    break;

                case "ruelle_1_0": // ParfumGirl garde le passage
                    room.Openings.Add('W'); room.Openings.Add('S');
                    room.Props.Add(P("poubelles", 124, 162, 72));
                    room.Props.Add(P("caisses", 228, 158, 64));
                    room.Props.Add(P("boites", 640, 158, 62));
                    room.Props.Add(P("baril", 552, 308, 38));
                    room.Props.Add(P("dechets", 580, 424, 58));
                    room.Props.Add(P("pneu", 168, 422, 48));
                    room.Enemies.Add(new ParfumGirl(Assets.ParfumGirl, new Vector2(400, 205), Assets.GraphicsDevice)
                        { WorldId = "ruelle_1_0:parfum" });
                    room.Crumbs.AddRange(new[] { new Vector2(120, 255), new Vector2(280, 260),
                        new Vector2(390, 300), new Vector2(390, 390) });
                    room.Exits.Add(W("ruelle_0_0", 676, 232));
                    room.Exits.Add(S("ruelle_1_1", 358, 84));
                    break;

                case "ruelle_1_1": // L'aspirateur rôde
                    room.Openings.Add('N'); room.Openings.Add('W'); room.Openings.Add('E');
                    room.Props.Add(P("boites", 90, 158, 88));
                    room.Props.Add(P("poubelles", 640, 156, 80));
                    room.Props.Add(P("baril", 180, 300, 52));
                    room.Props.Add(P("caisses", 600, 310, 84));
                    room.Props.Add(P("cone", 132, 416, 30));
                    room.Props.Add(P("pneu", 638, 422, 48));
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(430, 290), Assets.GraphicsDevice)
                        { WorldId = "ruelle_1_1:vacuum" });
                    room.Crumbs.AddRange(new[] { new Vector2(390, 140), new Vector2(390, 240),
                        new Vector2(280, 255), new Vector2(140, 250) });
                    room.Exits.Add(N("ruelle_1_0", 358, 372));
                    room.Exits.Add(W("ruelle_0_1", 676, 232));
                    room.Exits.Add(E("cour_usine", 52, 232));
                    break;

                case "ruelle_0_1": // La porte de la vieille usine
                    room.Openings.Add('E');
                    room.DoorNorth = true;
                    // La porte de la fromagerie, dans le mur du haut
                    var porteUsine = P("porte", 365, 92, 110);
                    porteUsine.Solid = false;
                    room.Props.Add(porteUsine);
                    room.Props.Add(P("poubelles", 90, 156, 80));
                    room.Props.Add(P("sacs", 540, 154, 92));
                    room.Props.Add(P("caisses", 640, 158, 84));
                    room.Props.Add(P("baril", 140, 340, 52));
                    room.Props.Add(P("dechets", 318, 428, 58));
                    room.Props.Add(P("pneu", 638, 422, 48));
                    room.Crumbs.AddRange(new[] { new Vector2(640, 255), new Vector2(520, 248),
                        new Vector2(430, 200), new Vector2(420, 120) });
                    room.Exits.Add(E("ruelle_1_1", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(380, 20, 80, 60),
                        "fromagerie_0_1", new Vector2(358, 300)));
                    break;

                // ================= DONJON FROMAGERIE =================
                // Un tout logique : entrée sud -> boucle ouest (clé, gants)
                // -> labo est (rot) -> cuves/gaz/chauffe -> toiles/mouches/
                // carte/valves -> égouts -> antichambre -> boss -> trésor.
                // Architecture de chaque salle : JSON (simulations validées).
                case "fromagerie_0_1": // Entrée : découverte
                    room.Openings.Add('N'); room.DoorSouth = true;
                    // Aucun ennemi : pas d'attaque avant le fromage (plan v3)
                    if (Quests.MainStage == 0) Quests.MainStage = 10;
                    room.Exits.Add(N("fromagerie_0_0", 358, 340));
                    room.Exits.Add(new Exit(new Rectangle(380, 420, 80, 50),
                        "ruelle_0_1", new Vector2(358, 110)));
                    break;

                case "fromagerie_0_0": // Hall : carrefour, grille labo E (clé)
                    room.Openings.Add('N'); room.Openings.Add('E'); room.Openings.Add('W');
                    room.DoorSouth = true;
                    // Aucun ennemi avant le fromage ; ouest = énigme caisses
                    room.Exits.Add(W("fromagerie_-1_0", 676, 232));
                    room.Exits.Add(N("fromagerie_0_-1", 358, 372));
                    room.Exits.Add(E("fromagerie_1_0", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(380, 420, 80, 50),
                        "fromagerie_0_1", new Vector2(358, 84)));
                    break;

                case "fromagerie_0_-1": // Stockage : clé au fond, retour S hall
                    // Pas de sortie E : le labo est en diagonale (1,0), pas
                    // la case voisine (1,-1) qui n'existe pas (bug F9 Michael).
                    room.Openings.Add('S');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(300, 250), Assets.GraphicsDevice)
                        { WorldId = "stockage:rat1" });
                    room.Enemies.Add(new RatFromage(Assets.RatFromage, new Vector2(520, 300), Assets.GraphicsDevice)
                        { WorldId = "stockage:ratfromage" });
                    room.Enemies.Add(new ChauveSouris(Assets.ChauveSouris, new Vector2(380, 140), Assets.GraphicsDevice)
                        { WorldId = "stockage:chauve" });
                    if (!WorldState.CollectedObjects.Contains("stockage:cle"))
                        room.Items.Add(new WorldItem(ItemType.Key, Assets.Prop("icone-cle"), null,
                            new Vector2(618, 108), "stockage:cle"));
                    room.Exits.Add(S("fromagerie_0_0", 358, 84));
                    break;

                case "fromagerie_-1_0": // Caisses : énigme plaques, secret N, atelier S
                    room.Openings.Add('E'); room.Openings.Add('N'); room.Openings.Add('S');
                    // Énigme des plaques avant le fromage, aucun ennemi
                    room.Exits.Add(E("fromagerie_0_0", 52, 232));
                    room.Exits.Add(N("fromagerie_-1_-1", 358, 372));
                    room.Exits.Add(S("fromagerie_atelier", 358, 72));
                    break;

                case "fromagerie_-1_-1": // Coeur secret
                    room.Openings.Add('S');
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(250, 160), Assets.GraphicsDevice)
                        { WorldId = "coeur:araignee" });
                    if (!WorldState.CollectedObjects.Contains("coeur:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 225), "coeur:coeur"));
                    room.Exits.Add(S("fromagerie_-1_0", 358, 84));
                    break;

                case "fromagerie_atelier": // Mini-boss Rat Alpha -> Gants Crasseux
                    room.Openings.Add('N'); room.Openings.Add('E');
                    if (!WorldState.DefeatedEnemies.Contains("atelier:alpha"))
                        room.Enemies.Add(new RatAlpha(Assets.RatAlpha, new Vector2(360, 210), Assets.GraphicsDevice)
                            { WorldId = "atelier:alpha" });
                    else if (!WorldState.CollectedObjects.Contains("atelier:gants"))
                        room.Items.Add(new WorldItem(ItemType.Gloves, Assets.Prop("icone-gants"), null,
                            new Vector2(372, 230), "atelier:gants"));
                    room.Exits.Add(N("fromagerie_-1_0", 358, 372));
                    room.Exits.Add(E("fromagerie_0_0", 52, 232)); // raccourci hall
                    break;

                case "fromagerie_1_0": // Labo : fromage modifié, toile N égout
                    room.Openings.Add('W'); room.Openings.Add('E'); room.Openings.Add('N');
                    bool eaten = WorldState.CollectedObjects.Contains("fromagerie_1_0:fromage");
                    var table = P(eaten ? "table-labo-vide" : "table-labo", 344, 300, 92);
                    table.WorldId = "fromagerie_1_0:table";
                    room.Props.Add(table);
                    if (!eaten)
                        room.Items.Add(new WorldItem(ItemType.LegendaryCheese, null, null,
                            new Vector2(362, 232), "fromagerie_1_0:fromage"));
                    // Aucun ennemi avant le fromage ; CleanMan arrive après
                    room.Exits.Add(W("fromagerie_0_0", 676, 232));
                    room.Exits.Add(E("fromagerie_2_0", 52, 232));
                    room.Exits.Add(N("fromagerie_egoutnord", 358, 372));
                    break;

                case "fromagerie_2_0": // Arène aspirateurs, S cuves
                    room.Openings.Add('W'); room.Openings.Add('S');
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(300, 220), Assets.GraphicsDevice)
                        { WorldId = "arene:vacuum1" });
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(480, 300), Assets.GraphicsDevice)
                        { WorldId = "arene:vacuum2" });
                    room.Exits.Add(W("fromagerie_1_0", 676, 232));
                    room.Exits.Add(S("fromagerie_cuves", 358, 84));
                    break;

                case "fromagerie_cuves": // Levier gants -> gaz E, toiles S
                    room.Openings.Add('N'); room.Openings.Add('E'); room.Openings.Add('S');
                    room.Enemies.Add(new MoucheToxique(Assets.Mouche, new Vector2(250, 180), Assets.GraphicsDevice)
                        { WorldId = "cuves:mouchetox" });
                    room.Enemies.Add(new RatFromage(Assets.RatFromage, new Vector2(470, 350), Assets.GraphicsDevice)
                        { WorldId = "cuves:ratfromage" });
                    room.Exits.Add(N("fromagerie_2_0", 358, 372));
                    room.Exits.Add(E("fromagerie_gaz", 52, 232));
                    room.Exits.Add(S("fromagerie_toiles", 358, 84));
                    break;

                case "fromagerie_gaz": // Toile N antichambre, E chauffe
                    room.Openings.Add('W'); room.Openings.Add('E'); room.Openings.Add('N');
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(250, 170), Assets.GraphicsDevice)
                        { WorldId = "gaz:araignee1" });
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(520, 170), Assets.GraphicsDevice)
                        { WorldId = "gaz:araignee2" });
                    room.Exits.Add(W("fromagerie_cuves", 676, 232));
                    room.Exits.Add(E("fromagerie_chauffe", 52, 232));
                    room.Exits.Add(N("fromagerie_antichambre", 358, 372));
                    break;

                case "fromagerie_chauffe": // Braseros -> boussole S
                    room.Openings.Add('W'); room.Openings.Add('S');
                    room.Enemies.Add(new FromageVivant(Assets.FromageVivant, new Vector2(220, 350), Assets.GraphicsDevice)
                        { WorldId = "chauffe:fromage1" });
                    room.Enemies.Add(new FromageVivant(Assets.FromageVivant, new Vector2(520, 350), Assets.GraphicsDevice)
                        { WorldId = "chauffe:fromage2" });
                    room.Exits.Add(W("fromagerie_gaz", 676, 232));
                    room.Exits.Add(S("fromagerie_boussole", 358, 60));
                    break;

                case "fromagerie_boussole": // Coffre boussole
                    room.Openings.Add('N');
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(250, 300), Assets.GraphicsDevice)
                        { WorldId = "boussole:araignee1" });
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(520, 300), Assets.GraphicsDevice)
                        { WorldId = "boussole:araignee2" });
                    room.Exits.Add(N("fromagerie_chauffe", 358, 372));
                    break;

                case "fromagerie_toiles": // Couloir en S de toiles
                    room.Openings.Add('N'); room.Openings.Add('S');
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(520, 150), Assets.GraphicsDevice)
                        { WorldId = "toiles:araignee1" });
                    room.Enemies.Add(new AraigneeCrasse(Assets.AraigneeCrasse, new Vector2(220, 380), Assets.GraphicsDevice)
                        { WorldId = "toiles:araignee2" });
                    room.Exits.Add(N("fromagerie_cuves", 358, 372));
                    room.Exits.Add(S("fromagerie_mouches", 358, 84));
                    break;

                case "fromagerie_mouches": // Essaim, carte O, valves E
                    room.Openings.Add('N'); room.Openings.Add('W'); room.Openings.Add('E');
                    room.Enemies.Add(new MoucheToxique(Assets.Mouche, new Vector2(250, 200), Assets.GraphicsDevice)
                        { WorldId = "mouches:tox1" });
                    room.Enemies.Add(new MoucheToxique(Assets.Mouche, new Vector2(520, 200), Assets.GraphicsDevice)
                        { WorldId = "mouches:tox2" });
                    room.Enemies.Add(new FromageVivant(Assets.FromageVivant, new Vector2(390, 360), Assets.GraphicsDevice)
                        { WorldId = "mouches:fromage" });
                    room.Exits.Add(N("fromagerie_toiles", 358, 372));
                    room.Exits.Add(W("fromagerie_carte", 676, 232));
                    room.Exits.Add(E("fromagerie_valves", 52, 232));
                    break;

                case "fromagerie_carte": // Coffre carte, bloc lourd -> garde O
                    room.Openings.Add('E'); room.Openings.Add('W');
                    room.Enemies.Add(new RatFromage(Assets.RatFromage, new Vector2(520, 330), Assets.GraphicsDevice)
                        { WorldId = "carte:ratfromage" });
                    room.Exits.Add(E("fromagerie_mouches", 52, 232));
                    room.Exits.Add(W("fromagerie_garde", 676, 232));
                    break;

                case "fromagerie_garde": // Aspirateurs en rang, raccourci N entrée
                    room.Openings.Add('E'); room.Openings.Add('N');
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(280, 300), Assets.GraphicsDevice)
                        { WorldId = "garde:vacuum1" });
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(480, 300), Assets.GraphicsDevice)
                        { WorldId = "garde:vacuum2" });
                    room.Exits.Add(E("fromagerie_carte", 52, 232));
                    room.Exits.Add(N("fromagerie_0_1", 358, 330));
                    break;

                case "fromagerie_valves": // Vanne -> égouts S, secret E
                    room.Openings.Add('W'); room.Openings.Add('E'); room.Openings.Add('S');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(260, 330), Assets.GraphicsDevice)
                        { WorldId = "valves:rat1" });
                    room.Enemies.Add(new MoucheToxique(Assets.Mouche, new Vector2(520, 170), Assets.GraphicsDevice)
                        { WorldId = "valves:mouchetox" });
                    room.Exits.Add(W("fromagerie_mouches", 676, 232));
                    room.Exits.Add(E("fromagerie_secret", 52, 232));
                    room.Exits.Add(S("fromagerie_egouts", 358, 84));
                    break;

                case "fromagerie_secret": // Fragment de coeur
                    room.Openings.Add('W');
                    if (!WorldState.CollectedObjects.Contains("secret:fragment"))
                        room.Items.Add(new WorldItem(ItemType.HeartFragment, Assets.Prop("icone-fragment-coeur"), null,
                            new Vector2(372, 225), "secret:fragment"));
                    room.Exits.Add(W("fromagerie_valves", 676, 232));
                    break;

                case "fromagerie_egouts": // Canal, remontée E
                    room.Openings.Add('N'); room.Openings.Add('E');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(280, 300), Assets.GraphicsDevice)
                        { WorldId = "egouts:rat1" });
                    room.Enemies.Add(new RatFromage(Assets.RatFromage, new Vector2(500, 320), Assets.GraphicsDevice)
                        { WorldId = "egouts:ratfromage" });
                    room.Enemies.Add(new ChauveSouris(Assets.ChauveSouris, new Vector2(420, 160), Assets.GraphicsDevice)
                        { WorldId = "egouts:chauve" });
                    room.Exits.Add(N("fromagerie_valves", 358, 372));
                    room.Exits.Add(E("fromagerie_egoutnord", 52, 232));
                    break;

                case "fromagerie_egoutnord": // Raccourci S labo, E antichambre
                    room.Openings.Add('W'); room.Openings.Add('S'); room.Openings.Add('E');
                    room.Enemies.Add(new ChauveSouris(Assets.ChauveSouris, new Vector2(300, 180), Assets.GraphicsDevice)
                        { WorldId = "egoutnord:chauve1" });
                    room.Enemies.Add(new ChauveSouris(Assets.ChauveSouris, new Vector2(500, 320), Assets.GraphicsDevice)
                        { WorldId = "egoutnord:chauve2" });
                    room.Exits.Add(W("fromagerie_egouts", 676, 232));
                    room.Exits.Add(S("fromagerie_1_0", 358, 84));
                    room.Exits.Add(E("fromagerie_antichambre", 52, 232));
                    break;

                case "fromagerie_antichambre": // Porte boss N, clé boss E, gaz S
                    room.Openings.Add('W'); room.Openings.Add('S'); room.Openings.Add('E'); room.Openings.Add('N');
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(390, 320), Assets.GraphicsDevice)
                        { WorldId = "antichambre:vacuum" });
                    room.Exits.Add(W("fromagerie_egoutnord", 676, 232));
                    room.Exits.Add(S("fromagerie_gaz", 358, 84));
                    room.Exits.Add(E("fromagerie_cleboss", 52, 232));
                    room.Exits.Add(N("fromagerie_boss", 358, 372));
                    break;

                case "fromagerie_cleboss": // Combat verrouillé -> grande clé
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumBot(Assets.VacuumBot, new Vector2(260, 300), Assets.GraphicsDevice)
                        { WorldId = "cleboss:vacuum1" });
                    room.Enemies.Add(new MoucheToxique(Assets.Mouche, new Vector2(520, 200), Assets.GraphicsDevice)
                        { WorldId = "cleboss:mouchetox" });
                    room.Enemies.Add(new RatFromage(Assets.RatFromage, new Vector2(520, 360), Assets.GraphicsDevice)
                        { WorldId = "cleboss:ratfromage" });
                    room.Exits.Add(W("fromagerie_antichambre", 676, 232));
                    break;

                case "fromagerie_boss": // Aspirateur Géant -> trésor E
                    room.Openings.Add('S'); room.Openings.Add('E');
                    if (!WorldState.DefeatedEnemies.Contains("boss:aspirateur"))
                        room.Enemies.Add(new BossVacuum(Assets.VacuumBot, new Vector2(320, 110), Assets.GraphicsDevice)
                            { WorldId = "boss:aspirateur" });
                    room.Exits.Add(S("fromagerie_antichambre", 358, 84));
                    room.Exits.Add(E("fromagerie_tresor", 52, 232));
                    break;

                case "fromagerie_tresor": // Coeur + porte sud vers la cour de l'usine
                    room.Openings.Add('W'); room.DoorSouth = true;
                    if (!WorldState.CollectedObjects.Contains("tresor:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 225), "tresor:coeur"));
                    room.Exits.Add(W("fromagerie_boss", 676, 232));
                    // Porte de la façade sud : on sort devant le bâtiment,
                    // dans sa cour, pas téléporté sur la route/ruelle.
                    room.Exits.Add(new Exit(new Rectangle(380, 420, 80, 50),
                        "cour_usine", new Vector2(358, 110)));
                    break;


                // ================= DONJON 2 : LES ÉGOUTS (jalon 5) =================
                // 14 salles en grille, chaque porte = case voisine.
                // Boucle ouest rats/carte/valves, est plantes/dash,
                // nord grande clé/boss/trésor/raccourci, 2 secrets.
                case "egouts_entree": // Descente de la fosse, aucun ennemi
                    room.Openings.Add('N');
                    if (Quests.MainStage >= 5 && Quests.MainStage < 20)
                        Quests.MainStage = 20;
                    room.Exits.Add(N("egouts_hall", 358, 340));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "village_0_1", new Vector2(185, 318)));
                    break;

                case "egouts_hall": // Carrefour + plaque voyage rapide
                    room.Openings.Add('S'); room.Openings.Add('W');
                    room.Openings.Add('E'); room.Openings.Add('N');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(220, 150), Assets.GraphicsDevice)
                        { WorldId = "egouts_hall:rat1" });
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(470, 300), Assets.GraphicsDevice)
                        { WorldId = "egouts_hall:rat2" });
                    room.Exits.Add(S("egouts_entree", 358, 84));
                    room.Exits.Add(W("egouts_galerie", 676, 232));
                    room.Exits.Add(E("egouts_plantes", 52, 232));
                    room.Exits.Add(N("egouts_valves", 358, 372));
                    break;

                case "egouts_galerie": // Meute coordonnée, coffre petite clé
                    room.Openings.Add('E'); room.Openings.Add('N');
                    var chef = new RatMeute(Assets.Rat, new Vector2(360, 190), Assets.GraphicsDevice)
                        { WorldId = "egouts_galerie:chef", Slot = 0 };
                    if (WorldState.DefeatedEnemies.Contains("egouts_galerie:chef"))
                        chef.IsActive = false; // la meute fuira sans son chef
                    room.Enemies.Add(chef);
                    var postes = new[] { new Vector2(220, 260), new Vector2(500, 260),
                                         new Vector2(270, 130), new Vector2(450, 130) };
                    for (int i = 0; i < postes.Length; i++)
                        room.Enemies.Add(new RatMeute(Assets.Rat, postes[i], Assets.GraphicsDevice)
                            { WorldId = "egouts_galerie:rat" + i, Slot = i + 1, Leader = chef });
                    room.Exits.Add(E("egouts_hall", 52, 232));
                    room.Exits.Add(N("egouts_carte", 358, 372));
                    break;

                case "egouts_carte": // Mouches géantes, carte, turbine, échelle secrète
                    room.Openings.Add('S'); room.Openings.Add('E');
                    room.Enemies.Add(new MoucheGeante(Assets.Mouche, new Vector2(220, 160), Assets.GraphicsDevice)
                        { WorldId = "egouts_carte:mouche1" });
                    room.Enemies.Add(new MoucheGeante(Assets.Mouche, new Vector2(460, 270), Assets.GraphicsDevice)
                        { WorldId = "egouts_carte:mouche2" });
                    room.Exits.Add(S("egouts_galerie", 250, 84));
                    room.Exits.Add(E("egouts_valves", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(60, 92, 84, 84),
                        "egouts_secret_coeur", new Vector2(560, 320)));
                    break;

                case "egouts_secret_coeur": // Coeur gardé par un rat blindé
                    room.Enemies.Add(new RatBlinde(Assets.RatBlinde, new Vector2(260, 220), Assets.GraphicsDevice)
                        { WorldId = "egouts_secret_coeur:blinde" });
                    if (!WorldState.CollectedObjects.Contains("egouts_secret_coeur:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 210), "egouts_secret_coeur:coeur"));
                    room.Exits.Add(new Exit(new Rectangle(628, 348, 84, 84),
                        "egouts_carte", new Vector2(170, 190)));
                    break;

                case "egouts_valves": // Courant, valve aux gants, boussole
                    room.Openings.Add('W'); room.Openings.Add('S');
                    room.Openings.Add('E'); room.Openings.Add('N');
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(240, 300), Assets.GraphicsDevice)
                        { WorldId = "egouts_valves:blob1" });
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(450, 300), Assets.GraphicsDevice)
                        { WorldId = "egouts_valves:blob2" });
                    room.Exits.Add(W("egouts_carte", 676, 232));
                    room.Exits.Add(S("egouts_hall", 358, 84));
                    room.Exits.Add(E("egouts_fosse", 52, 232));
                    room.Exits.Add(N("egouts_grandecle", 358, 372));
                    break;

                case "egouts_plantes": // Rot endort les plantes, dalle de vitesse S
                    room.Openings.Add('W'); room.Openings.Add('E');
                    room.Openings.Add('N'); room.Openings.Add('S');
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(260, 200), Assets.GraphicsDevice)
                        { WorldId = "egouts_plantes:plante1" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(410, 200), Assets.GraphicsDevice)
                        { WorldId = "egouts_plantes:plante2" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(335, 300), Assets.GraphicsDevice)
                        { WorldId = "egouts_plantes:plante3" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(520, 280), Assets.GraphicsDevice)
                        { WorldId = "egouts_plantes:plante4" });
                    room.Exits.Add(W("egouts_hall", 676, 232));
                    room.Exits.Add(E("egouts_dash", 52, 232));
                    room.Exits.Add(N("egouts_fosse", 480, 330));
                    room.Exits.Add(S("egouts_secret_croute", 358, 84));
                    break;

                case "egouts_secret_croute": // 1re croûte, test de dash
                    room.Openings.Add('N');
                    if (!WorldState.CollectedObjects.Contains("egouts_secret_croute:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(300, 220), "egouts_secret_croute:croute"));
                    if (!WorldState.CollectedObjects.Contains("egouts_secret_croute:bottes"))
                        room.Items.Add(new WorldItem(ItemType.Boots, Assets.Prop("icone-bottes"), null,
                            new Vector2(440, 220), "egouts_secret_croute:bottes"));
                    room.Exits.Add(N("egouts_plantes", 358, 372));
                    break;

                case "egouts_dash": // Gardien rat blindé -> Pet Propulsif
                    room.Openings.Add('W'); room.Openings.Add('N');
                    if (!WorldState.DefeatedEnemies.Contains("egouts_dash:gardien"))
                        room.Enemies.Add(new RatBlinde(Assets.RatBlinde, new Vector2(350, 200), Assets.GraphicsDevice)
                            { WorldId = "egouts_dash:gardien" });
                    else if (!WorldState.CollectedObjects.Contains("egouts_dash:pet"))
                        room.Items.Add(new WorldItem(ItemType.DashPower, Assets.Prop("icone-pet"), null,
                            new Vector2(372, 230), "egouts_dash:pet"));
                    room.Exits.Add(W("egouts_plantes", 676, 232));
                    room.Exits.Add(N("egouts_tresor", 358, 372));
                    break;

                case "egouts_fosse": // Fossé de javel franchi au dash
                    room.Openings.Add('S'); room.Openings.Add('W');
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(320, 150), Assets.GraphicsDevice)
                        { WorldId = "egouts_fosse:essaim1" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(410, 250), Assets.GraphicsDevice)
                        { WorldId = "egouts_fosse:essaim2" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(250, 290), Assets.GraphicsDevice)
                        { WorldId = "egouts_fosse:essaim3" });
                    room.Exits.Add(S("egouts_plantes", 358, 84));
                    room.Exits.Add(W("egouts_valves", 676, 232));
                    break;

                case "egouts_grandecle": // Essaim + blobs, coffre grande clé
                    room.Openings.Add('S'); room.Openings.Add('E');
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(240, 190), Assets.GraphicsDevice)
                        { WorldId = "egouts_grandecle:essaim1" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(480, 190), Assets.GraphicsDevice)
                        { WorldId = "egouts_grandecle:essaim2" });
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(270, 330), Assets.GraphicsDevice)
                        { WorldId = "egouts_grandecle:blob1" });
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(430, 330), Assets.GraphicsDevice)
                        { WorldId = "egouts_grandecle:blob2" });
                    room.Exits.Add(S("egouts_valves", 358, 84));
                    room.Exits.Add(E("egouts_antichambre", 52, 232));
                    break;

                case "egouts_antichambre": // Soin, porte du roi à l'est
                    room.Openings.Add('W'); room.Openings.Add('E');
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(300, 250), null));
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(440, 250), null));
                    room.Exits.Add(W("egouts_grandecle", 676, 232));
                    room.Exits.Add(E("egouts_boss", 52, 232));
                    break;

                case "egouts_boss": // Roi Rat-Gouttière, 3 phases
                    room.Openings.Add('W'); room.Openings.Add('S');
                    if (!WorldState.DefeatedEnemies.Contains("egouts:roi"))
                        room.Enemies.Add(new RoiRatGouttiere(Assets.RoiRat, new Vector2(430, 170), Assets.GraphicsDevice)
                            { WorldId = "egouts:roi" });
                    room.Exits.Add(W("egouts_antichambre", 676, 232));
                    room.Exits.Add(S("egouts_tresor", 358, 84));
                    break;

                case "egouts_tresor": // Coeur, plaque voyage, raccourci
                    room.Openings.Add('N'); room.Openings.Add('S');
                    if (!WorldState.CollectedObjects.Contains("egouts_tresor:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 170), "egouts_tresor:coeur"));
                    room.Exits.Add(N("egouts_boss", 358, 300));
                    room.Exits.Add(S("egouts_dash", 358, 84));
                    break;

                case "cour_usine": // Cour de l'usine : façade sud de la fromagerie
                    // Même bâtiment que l'entrée (ruelle_0_1, porte nord) :
                    // la façade sud continue d'ouest en est, porte du trésor
                    // au nord, chemin de terre peint ouest (ruelle) -> est
                    // (route/village). Grille extérieure sur la porte tant
                    // qu'elle n'a pas été ouverte de l'intérieur (pas de
                    // skip du donjon en visitant la cour avant le fromage).
                    room.Openings.Add('W'); room.Openings.Add('E');
                    room.DoorNorth = true;
                    var porteCour = P("porte", 365, 92, 110);
                    porteCour.Solid = false;
                    room.Props.Add(porteCour);
                    var grilleCour = P("grille-fer", 335, 100, 110);
                    grilleCour.Kind = "factoryexitgate";
                    grilleCour.WorldId = "cour:porte-tresor";
                    grilleCour.BlocksFully = true;
                    room.Props.Add(grilleCour);
                    room.Props.Add(P("cuve", 120, 168, 118));
                    room.Props.Add(P("sacs-usine", 252, 162, 92));
                    room.Props.Add(P("tuyaux", 538, 150, 140));
                    room.Props.Add(P("tonneaux", 652, 164, 88));
                    room.Props.Add(P("caisses", 84, 428, 72));
                    room.Props.Add(P("dechets", 248, 436, 72));
                    room.Props.Add(P("baril", 522, 432, 40));
                    room.Props.Add(P("buisson-mort", 630, 432, 92));
                    room.Crumbs.AddRange(new[] { new Vector2(120, 262), new Vector2(262, 255),
                        new Vector2(390, 190), new Vector2(520, 258), new Vector2(660, 262) });
                    room.Exits.Add(W("ruelle_1_1", 676, 232));
                    room.Exits.Add(E("route_0_0", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(380, 20, 80, 60),
                        "fromagerie_tresor", new Vector2(358, 360)));
                    break;

                case "route_0_0": // La route de campagne vers le village
                    room.Openings.Add('W'); room.Openings.Add('E'); room.Openings.Add('S');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(330, 200), Assets.GraphicsDevice)
                        { WorldId = "route_0_0:rat1" });
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(560, 300), Assets.GraphicsDevice)
                        { WorldId = "route_0_0:rat2" });
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(410, 140), Assets.GraphicsDevice)
                        { WorldId = "route_0_0:mouche1" });
                    // Objets sprites avec leur propre collision, comme partout
                    room.Props.Add(P("arbre-mort", 40, 160, 140));
                    room.Props.Add(P("arbre-mort", 600, 160, 140));
                    room.Props.Add(P("cloture", 185, 168, 150));
                    room.Props.Add(P("cloture", 445, 168, 150));
                    room.Props.Add(P("tas-dechets", 210, 185, 90));
                    room.Props.Add(P("tas-dechets", 480, 185, 90));
                    room.Props.Add(P("cloture", 40, 385, 150));
                    room.Props.Add(P("cloture", 590, 385, 150));
                    room.Props.Add(P("arbre-mort", 90, 430, 120));
                    room.Props.Add(P("buisson-mort", 620, 440, 90));
                    room.Props.Add(P("tas-dechets", 230, 445, 90));
                    room.Props.Add(P("baril", 520, 430, 38));
                    room.Exits.Add(W("cour_usine", 676, 232));
                    room.Exits.Add(E("route_1_0", 52, 232));
                    room.Exits.Add(S("route_0_1", 358, 84));
                    break;

                case "route_0_1": // Le marais, chemin du sud
                    room.Openings.Add('N'); room.Openings.Add('E');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(300, 260), Assets.GraphicsDevice)
                        { WorldId = "route_0_1:rat1" });
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(540, 200), Assets.GraphicsDevice)
                        { WorldId = "route_0_1:mouche1" });
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(420, 340), Assets.GraphicsDevice)
                        { WorldId = "route_0_1:mouche2" });
                    room.Obstacles.Add(new Obstacle("arbre mort", 0, 0, 85, 330));
                    room.Obstacles.Add(new Obstacle("arbre mort", 665, 0, 110, 155));
                    room.Obstacles.Add(new Obstacle("tronc", 45, 380, 120, 65));
                    room.Obstacles.Add(new Obstacle("tronc", 630, 345, 115, 90));
                    room.Exits.Add(N("route_0_0", 358, 372));
                    room.Exits.Add(E("route_1_1", 52, 232));
                    break;

                case "route_1_1": // Le cimetière
                    room.Openings.Add('W'); room.Openings.Add('N');
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(360, 300), Assets.GraphicsDevice)
                        { WorldId = "route_1_1:rat1" });
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(560, 180), Assets.GraphicsDevice)
                        { WorldId = "route_1_1:rat2" });
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(240, 200), Assets.GraphicsDevice)
                        { WorldId = "route_1_1:mouche1" });
                    room.Obstacles.Add(new Obstacle("pierre tombale", 160, 150, 55, 65));
                    room.Obstacles.Add(new Obstacle("pierre tombale", 282, 95, 50, 65));
                    room.Obstacles.Add(new Obstacle("croix", 88, 290, 62, 82));
                    room.Obstacles.Add(new Obstacle("pierre tombale", 545, 295, 55, 70));
                    room.Obstacles.Add(new Obstacle("arbre mort", 650, 55, 105, 160));
                    room.Exits.Add(W("route_0_1", 676, 232));
                    room.Exits.Add(N("route_1_0", 358, 372));
                    break;

                case "route_1_0": // La décharge, territoire des mouches
                    room.Openings.Add('W'); room.Openings.Add('E'); room.Openings.Add('S');
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(280, 170), Assets.GraphicsDevice)
                        { WorldId = "route_1_0:mouche1" });
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(520, 280), Assets.GraphicsDevice)
                        { WorldId = "route_1_0:mouche2" });
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(620, 200), Assets.GraphicsDevice)
                        { WorldId = "route_1_0:rat1" });
                    room.Enemies.Add(new Rat(Assets.Rat, new Vector2(370, 340), Assets.GraphicsDevice)
                        { WorldId = "route_1_0:rat2" });
                    room.Obstacles.Add(new Obstacle("voiture rouillée", 45, 45, 215, 145));
                    room.Obstacles.Add(new Obstacle("pneus", 258, 55, 72, 55));
                    room.Obstacles.Add(new Obstacle("tas de poubelles", 150, 330, 155, 82));
                    room.Obstacles.Add(new Obstacle("tas de poubelles", 590, 345, 140, 85));
                    room.Exits.Add(W("route_0_0", 676, 232));
                    room.Exits.Add(E("village_0_0", 52, 250));
                    room.Exits.Add(S("route_1_1", 358, 84));
                    break;

                case "village_0_0": // La grande place du village (sale)
                    room.Openings.Add('W'); room.Openings.Add('E'); room.Openings.Add('S');
                    room.Obstacles.Add(new Obstacle("maisons", 30, 35, 720, 115));
                    room.Obstacles.Add(new Obstacle("puits glauque", 465, 155, 85, 80));
                    room.Obstacles.Add(new Obstacle("étal", 590, 262, 135, 113));
                    room.Obstacles.Add(new Obstacle("étal", 478, 365, 165, 90));
                    room.Obstacles.Add(new Obstacle("ordures", 225, 412, 110, 52));
                    room.Obstacles.Add(new Obstacle("ordures", 35, 145, 90, 60));
                    room.Obstacles.Add(new Obstacle("ordures", 665, 140, 80, 42));
                    room.Exits.Add(new Exit(new Rectangle(0, 190, 22, 150), "route_1_0", new Vector2(676, 232)));
                    room.Exits.Add(new Exit(new Rectangle(758, 190, 22, 150), "village_1_0", new Vector2(52, 240)));
                    room.Exits.Add(S("village_0_1", 358, 84));
                    break;

                case "village_1_0": // La rue principale et la boutique
                    room.Openings.Add('W'); room.Openings.Add('S'); room.Openings.Add('E');
                    room.Obstacles.Add(new Obstacle("maisons", 30, 60, 720, 145));
                    room.Obstacles.Add(new Obstacle("caisses et sacs", 52, 362, 130, 98));
                    room.Obstacles.Add(new Obstacle("caisses et sacs", 598, 362, 130, 98));
                    room.Obstacles.Add(new Obstacle("charrette cassée", 30, 335, 115, 115));
                    room.Obstacles.Add(new Obstacle("conteneur", 495, 300, 85, 62));
                    room.Exits.Add(new Exit(new Rectangle(0, 190, 22, 150), "village_0_0", new Vector2(676, 205)));
                    room.Exits.Add(S("village_1_1", 358, 84));
                    room.Exits.Add(new Exit(new Rectangle(758, 190, 22, 150), "village_2_0", new Vector2(52, 240)));
                    break;

                case "village_2_0": // La forge de Bruno, bout de la rue (route du nord à l'est, jalon 6)
                    room.Openings.Add('W'); room.Openings.Add('E');
                    room.Obstacles.Add(new Obstacle("maisons et forge", 30, 60, 720, 145));
                    room.Obstacles.Add(new Obstacle("tas de charbon", 645, 150, 105, 62));
                    room.Obstacles.Add(new Obstacle("enclume", 700, 185, 45, 40));
                    // Ruines du bas : aucun trou entre les deux murs
                    room.Obstacles.Add(new Obstacle("ruines", 195, 330, 170, 150));
                    room.Obstacles.Add(new Obstacle("ruines", 365, 330, 170, 150));
                    room.Obstacles.Add(new Obstacle("charrette cassée", 30, 335, 160, 115));
                    room.Obstacles.Add(new Obstacle("tas de débris", 535, 320, 110, 80));
                    room.Obstacles.Add(new Obstacle("tas de charbon", 640, 330, 115, 85));
                    // Barricade de la route du nord : Bruno la dégage après les égouts (jalon 6)
                    room.Exits.Add(new Exit(new Rectangle(0, 190, 22, 150), "village_1_0", new Vector2(676, 240)));
                    room.Exits.Add(E("nord_0_0", 52, 232));
                    break;

                case "village_0_1": // La fosse septique, le paradis de StinkyMan
                    room.Openings.Add('N'); room.Openings.Add('E');
                    room.Obstacles.Add(new Obstacle("fosse septique", 265, 170, 250, 175));
                    room.Obstacles.Add(new Obstacle("cabane", 15, 25, 135, 140));
                    room.Obstacles.Add(new Obstacle("bécosse", 15, 250, 125, 175));
                    room.Obstacles.Add(new Obstacle("caisses", 655, 305, 95, 95));
                    room.Obstacles.Add(new Obstacle("ordures", 575, 65, 175, 65));
                    room.Obstacles.Add(new Obstacle("barils", 25, 175, 55, 55));
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(200, 300), Assets.GraphicsDevice)
                        { WorldId = "village_0_1:mouche1" });
                    room.Enemies.Add(new Mouche(Assets.Mouche, new Vector2(560, 300), Assets.GraphicsDevice)
                        { WorldId = "village_0_1:mouche2" });
                    room.Exits.Add(N("village_0_0", 358, 372));
                    room.Exits.Add(E("village_1_1", 52, 232));
                    // Jalon 5 : la fosse déborde après la quête des mouches
                    // du marchand -> escalier visible vers les égouts.
                    if (Quests.MainStage >= 5)
                        room.Exits.Add(new Exit(new Rectangle(175, 245, 70, 60),
                            "egouts_entree", new Vector2(358, 262)));
                    break;

                case "village_1_1": // Le marché aux ordures
                    room.Openings.Add('W'); room.Openings.Add('N');
                    room.Obstacles.Add(new Obstacle("maisons", 30, 50, 300, 105));
                    room.Obstacles.Add(new Obstacle("maisons", 450, 50, 300, 105));
                    room.Obstacles.Add(new Obstacle("étal", 45, 105, 170, 140));
                    room.Obstacles.Add(new Obstacle("caisses et sacs", 230, 145, 98, 110));
                    room.Obstacles.Add(new Obstacle("étal", 545, 250, 190, 140));
                    room.Obstacles.Add(new Obstacle("fontaine verte", 320, 290, 115, 105));
                    room.Obstacles.Add(new Obstacle("caisses", 665, 145, 80, 80));
                    room.Obstacles.Add(new Obstacle("sacs et baril", 165, 305, 95, 38));
                    room.Obstacles.Add(new Obstacle("debris", 40, 365, 90, 60));
                    room.Exits.Add(W("village_0_1", 676, 232));
                    room.Exits.Add(N("village_1_0", 358, 372));
                    break;

                case "nord_0_0": // Route du nord (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(470, 190), Assets.GraphicsDevice)
                        { WorldId = "nord_0_0:vacuummk2" });
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(280, 320), Assets.GraphicsDevice)
                        { WorldId = "nord_0_0:ferrailleur" });
                    room.Exits.Add(W("village_2_0", 676, 232));
                    room.Exits.Add(E("nord_1_0", 52, 232));
                    break;

                case "nord_1_0": // Hameau Féraille (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Exits.Add(W("nord_0_0", 676, 232));
                    room.Exits.Add(E("nord_2_0", 52, 232));
                    room.Exits.Add(S("nord_1_1", 358, 84));
                    break;

                case "nord_1_1": // Casse sud (jalon 6)
                    room.Openings.Add('N');
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(300, 250), Assets.GraphicsDevice)
                        { WorldId = "nord_1_1:ferrailleur" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(430, 330), Assets.GraphicsDevice)
                        { WorldId = "nord_1_1:essaim" });
                    if (!WorldState.CollectedObjects.Contains("nord_1_1:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(648, 262), "nord_1_1:croute"));
                    room.Exits.Add(N("nord_1_0", 358, 372));
                    break;

                case "nord_2_0": // Porte de la Grande Décharge (jalon 6)
                    // Jalon 8 : croûte 10/12, coin NE gardé (12 croûtes = 3 paliers de coeur complets)
                    if (!WorldState.CollectedObjects.Contains("nord_2_0:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(648, 240), "nord_2_0:croute"));
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(250, 300), Assets.GraphicsDevice)
                        { WorldId = "nord_2_0:vacuummk2" });
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(520, 320), Assets.GraphicsDevice)
                        { WorldId = "nord_2_0:ferrailleur" });
                    room.Exits.Add(W("nord_1_0", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "decharge_entree", new Vector2(358, 300)));
                    break;

                case "decharge_entree": // Entrée de la casse (jalon 6)
                    room.Openings.Add('N');
                    room.Exits.Add(N("decharge_hall", 358, 372));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "nord_2_0", new Vector2(358, 220)));
                    break;

                case "decharge_hall": // Hall des épaves (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(250, 200), Assets.GraphicsDevice)
                        { WorldId = "decharge_hall:ferrailleur" });
                    room.Enemies.Add(new RatMeute(Assets.Rat, new Vector2(520, 330), Assets.GraphicsDevice)
                        { WorldId = "decharge_hall:ratmeute" });
                    room.Exits.Add(S("decharge_entree", 358, 84));
                    room.Exits.Add(W("decharge_aimants", 676, 232));
                    room.Exits.Add(N("decharge_carte", 358, 372));
                    room.Exits.Add(E("decharge_blocs", 52, 232));
                    break;

                case "decharge_aimants": // Électro-aimants (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(300, 220), Assets.GraphicsDevice)
                        { WorldId = "decharge_aimants:ferrailleur" });
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(460, 220), Assets.GraphicsDevice)
                        { WorldId = "decharge_aimants:ferrailleur" });
                    room.Exits.Add(E("decharge_hall", 52, 232));
                    room.Exits.Add(N("decharge_secret_croute", 358, 372));
                    break;

                case "decharge_secret_croute": // Secret : croûte des aimants (jalon 6)
                    room.Openings.Add('S');
                    if (!WorldState.CollectedObjects.Contains("decharge_secret_croute:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(372, 220), "decharge_secret_croute:croute"));
                    room.Exits.Add(S("decharge_aimants", 358, 84));
                    break;

                case "decharge_carte": // Salle de la carte (casse) (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(480, 300), Assets.GraphicsDevice)
                        { WorldId = "decharge_carte:vacuummk2" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(260, 330), Assets.GraphicsDevice)
                        { WorldId = "decharge_carte:essaim" });
                    room.Exits.Add(S("decharge_hall", 358, 84));
                    room.Exits.Add(E("decharge_grandecle", 52, 232));
                    break;

                case "decharge_blocs": // Tapis roulants et bloc (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(420, 210), Assets.GraphicsDevice)
                        { WorldId = "decharge_blocs:ferrailleur" });
                    room.Enemies.Add(new MoucheGeante(Assets.Mouche, new Vector2(560, 330), Assets.GraphicsDevice)
                        { WorldId = "decharge_blocs:mouchegeante" });
                    room.Exits.Add(W("decharge_hall", 676, 232));
                    room.Exits.Add(E("decharge_grappin", 52, 232));
                    room.Exits.Add(S("decharge_fosse", 358, 84));
                    break;

                case "decharge_fosse": // Fosse de ferraille (jalon 6)
                    room.Openings.Add('N');
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(300, 150), Assets.GraphicsDevice)
                        { WorldId = "decharge_fosse:essaim" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(460, 150), Assets.GraphicsDevice)
                        { WorldId = "decharge_fosse:essaim" });
                    if (!WorldState.CollectedObjects.Contains("decharge_fosse:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(372, 392), "decharge_fosse:croute"));
                    room.Exits.Add(N("decharge_blocs", 358, 372));
                    break;

                case "decharge_grappin": // Gardien du Grappin (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(460, 210), Assets.GraphicsDevice)
                        { WorldId = "decharge_grappin:gardien" });
                    room.Enemies.Add(new Ferrailleur(Assets.Ferrailleur, new Vector2(300, 330), Assets.GraphicsDevice)
                        { WorldId = "decharge_grappin:ferrailleur" });
                    room.Exits.Add(W("decharge_blocs", 676, 232));
                    room.Exits.Add(N("decharge_antichambre", 358, 372));
                    room.Exits.Add(S("decharge_secret_coeur", 358, 84));
                    room.Exits.Add(E("decharge_tresor", 52, 232));
                    break;

                case "decharge_secret_coeur": // Secret : coeur de la casse (jalon 6)
                    room.Openings.Add('N');
                    room.Enemies.Add(new RatBlinde(Assets.RatBlinde, new Vector2(390, 300), Assets.GraphicsDevice)
                        { WorldId = "decharge_secret_coeur:ratblinde" });
                    if (!WorldState.CollectedObjects.Contains("decharge_secret_coeur:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 210), "decharge_secret_coeur:coeur"));
                    room.Exits.Add(N("decharge_grappin", 358, 372));
                    break;

                case "decharge_grandecle": // Grande clé par-dessus le fossé (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(390, 150), Assets.GraphicsDevice)
                        { WorldId = "decharge_grandecle:essaim" });
                    room.Exits.Add(W("decharge_carte", 676, 232));
                    room.Exits.Add(E("decharge_antichambre", 52, 232));
                    break;

                case "decharge_antichambre": // Antichambre du Compactor (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(372, 300), null));
                    room.Exits.Add(S("decharge_grappin", 358, 84));
                    room.Exits.Add(W("decharge_grandecle", 676, 232));
                    room.Exits.Add(E("decharge_boss", 52, 232));
                    break;

                case "decharge_boss": // Écraseur Compactor-X (jalon 6)
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new CompactorX(Assets.CompactorX, new Vector2(480, 210), Assets.GraphicsDevice)
                        { WorldId = "decharge:compactor" });
                    room.Exits.Add(W("decharge_antichambre", 676, 232));
                    room.Exits.Add(S("decharge_tresor", 358, 84));
                    break;

                case "decharge_tresor": // Trésor de la décharge (jalon 6)
                    room.Openings.Add('N');
                    room.Openings.Add('W');
                    if (!WorldState.CollectedObjects.Contains("decharge_tresor:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 170), "decharge_tresor:coeur"));
                    if (!WorldState.CollectedObjects.Contains("decharge_tresor:etiquette"))
                        room.Items.Add(new WorldItem(ItemType.Etiquette, Assets.Prop("etiquette"), null,
                            new Vector2(470, 300), "decharge_tresor:etiquette"));
                    room.Exits.Add(N("decharge_boss", 358, 300));
                    room.Exits.Add(W("decharge_grappin", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(640, 220, 70, 70),
                        "marais_0_0", new Vector2(120, 232)));
                    break;

                case "marais_0_0": // Berge des marais chimiques (jalon 6)
                    room.Openings.Add('E');
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(420, 320), Assets.GraphicsDevice)
                        { WorldId = "marais_0_0:blobmousse" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(560, 250), Assets.GraphicsDevice)
                        { WorldId = "marais_0_0:plantecarnivore" });
                    room.Exits.Add(E("marais_1_0", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(56, 220, 70, 70),
                        "decharge_tresor", new Vector2(560, 232)));
                    break;

                case "marais_1_0": // Cabane du savant fou (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Exits.Add(W("marais_0_0", 676, 232));
                    room.Exits.Add(E("marais_2_0", 52, 232));
                    room.Exits.Add(S("marais_1_1", 358, 84));
                    break;

                case "marais_1_1": // Marais profond (jalon 6)
                    room.Openings.Add('N');
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(260, 150), Assets.GraphicsDevice)
                        { WorldId = "marais_1_1:blobmousse" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(430, 150), Assets.GraphicsDevice)
                        { WorldId = "marais_1_1:essaim" });
                    if (!WorldState.CollectedObjects.Contains("marais_1_1:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(372, 392), "marais_1_1:croute"));
                    room.Exits.Add(N("marais_1_0", 358, 372));
                    break;

                case "marais_2_0": // Station d'épuration engloutie (jalon 6)
                    // Jalon 8 : croûte 11/12, coin NO gardé (12 croûtes = 3 paliers de coeur complets)
                    if (!WorldState.CollectedObjects.Contains("marais_2_0:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(96, 240), "marais_2_0:croute"));
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(250, 320), Assets.GraphicsDevice)
                        { WorldId = "marais_2_0:vacuummk2" });
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(520, 320), Assets.GraphicsDevice)
                        { WorldId = "marais_2_0:blobmousse" });
                    room.Exits.Add(W("marais_1_0", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "station_entree", new Vector2(358, 300)));
                    break;

                case "station_entree": // Entrée de la station (jalon 6)
                    room.Openings.Add('N');
                    room.Exits.Add(N("station_hall", 358, 372));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "marais_2_0", new Vector2(358, 220)));
                    break;

                case "station_hall": // Hall d'épuration (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(250, 200), Assets.GraphicsDevice)
                        { WorldId = "station_hall:blobmousse" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(520, 330), Assets.GraphicsDevice)
                        { WorldId = "station_hall:essaim" });
                    room.Exits.Add(S("station_entree", 358, 84));
                    room.Exits.Add(W("station_acide", 676, 232));
                    room.Exits.Add(N("station_carte", 358, 372));
                    room.Exits.Add(E("station_charge", 52, 232));
                    break;

                case "station_acide": // Bassin acide (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(420, 220), Assets.GraphicsDevice)
                        { WorldId = "station_acide:blobmousse" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(560, 220), Assets.GraphicsDevice)
                        { WorldId = "station_acide:plantecarnivore" });
                    room.Exits.Add(E("station_hall", 52, 232));
                    room.Exits.Add(N("station_secret_coeur", 358, 372));
                    break;

                case "station_secret_coeur": // Secret : coeur de la station (jalon 6)
                    room.Openings.Add('S');
                    room.Enemies.Add(new BlobGeant(Assets.BlobMousse, new Vector2(390, 300), Assets.GraphicsDevice)
                        { WorldId = "station_secret_coeur:blobgeant" });
                    if (!WorldState.CollectedObjects.Contains("station_secret_coeur:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(300, 190), "station_secret_coeur:coeur"));
                    if (!WorldState.CollectedObjects.Contains("station_secret_coeur:amulette"))
                        room.Items.Add(new WorldItem(ItemType.Amulet, Assets.Prop("icone-amulette"), null,
                            new Vector2(440, 190), "station_secret_coeur:amulette"));
                    room.Exits.Add(S("station_acide", 358, 84));
                    break;

                case "station_carte": // Salle de la carte (station) (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(260, 320), Assets.GraphicsDevice)
                        { WorldId = "station_carte:essaim" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(520, 320), Assets.GraphicsDevice)
                        { WorldId = "station_carte:essaim" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(390, 330), Assets.GraphicsDevice)
                        { WorldId = "station_carte:plantecarnivore" });
                    room.Exits.Add(S("station_hall", 358, 84));
                    room.Exits.Add(E("station_grandecle", 52, 232));
                    break;

                case "station_charge": // Gardien de la Charge (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new BlobGeant(Assets.BlobMousse, new Vector2(460, 240), Assets.GraphicsDevice)
                        { WorldId = "station_charge:gardien" });
                    room.Exits.Add(W("station_hall", 676, 232));
                    room.Exits.Add(E("station_bombes", 52, 232));
                    room.Exits.Add(S("station_vannes", 358, 84));
                    break;

                case "station_vannes": // Vannes et niveau d'acide (jalon 6)
                    room.Openings.Add('N');
                    room.Enemies.Add(new BlobMousse(Assets.BlobMousse, new Vector2(420, 220), Assets.GraphicsDevice)
                        { WorldId = "station_vannes:blobmousse" });
                    room.Enemies.Add(new PlanteCarnivore(Assets.PlanteCarnivore, new Vector2(560, 220), Assets.GraphicsDevice)
                        { WorldId = "station_vannes:plantecarnivore" });
                    room.Exits.Add(N("station_charge", 358, 372));
                    break;

                case "station_bombes": // Réserve de Bombes Camembert (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(480, 300), Assets.GraphicsDevice)
                        { WorldId = "station_bombes:vacuummk2" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(260, 330), Assets.GraphicsDevice)
                        { WorldId = "station_bombes:essaim" });
                    room.Exits.Add(W("station_charge", 676, 232));
                    room.Exits.Add(N("station_antichambre", 358, 372));
                    room.Exits.Add(S("station_secret_croute", 358, 84));
                    room.Exits.Add(E("station_tresor", 52, 232));
                    break;

                case "station_secret_croute": // Secret : croûte de la station (jalon 6)
                    room.Openings.Add('N');
                    if (!WorldState.CollectedObjects.Contains("station_secret_croute:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(372, 220), "station_secret_croute:croute"));
                    room.Exits.Add(N("station_bombes", 358, 372));
                    break;

                case "station_grandecle": // Grande clé de la station (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(360, 150), Assets.GraphicsDevice)
                        { WorldId = "station_grandecle:essaim" });
                    room.Exits.Add(W("station_carte", 676, 232));
                    room.Exits.Add(E("station_antichambre", 52, 232));
                    break;

                case "station_antichambre": // Antichambre de l'Hydre (jalon 6)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(372, 300), null));
                    room.Exits.Add(S("station_bombes", 358, 84));
                    room.Exits.Add(W("station_grandecle", 676, 232));
                    room.Exits.Add(E("station_boss", 52, 232));
                    break;

                case "station_boss": // Hydre de Mousse Détergente (jalon 6)
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new HydreMousse(Assets.BlobMousse, new Vector2(480, 210), Assets.GraphicsDevice)
                        { WorldId = "station:hydre" });
                    room.Exits.Add(W("station_antichambre", 676, 232));
                    room.Exits.Add(S("station_tresor", 358, 84));
                    break;

                case "station_tresor": // Trésor de la station (jalon 6, sortie ville jalon 7)
                    room.Openings.Add('N');
                    room.Openings.Add('W');
                    room.Openings.Add('E');
                    if (!WorldState.CollectedObjects.Contains("station_tresor:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 170), "station_tresor:coeur"));
                    if (!WorldState.CollectedObjects.Contains("station_tresor:bon"))
                        room.Items.Add(new WorldItem(ItemType.BonLivraison, Assets.Prop("etiquette"), null,
                            new Vector2(470, 300), "station_tresor:bon"));
                    room.Exits.Add(N("station_boss", 358, 300));
                    room.Exits.Add(W("station_bombes", 676, 232));
                    room.Exits.Add(E("ville_0_0", 52, 232));
                    break;

                case "ville_0_0": // Sortie arrière, centre-ville (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(480, 300), Assets.GraphicsDevice)
                        { WorldId = "ville_0_0:dronecamera0" });
                    room.Exits.Add(W("station_tresor", 676, 232));
                    room.Exits.Add(E("ville_1_0", 52, 232));
                    break;

                case "ville_1_0": // Avenue des caméras (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(300, 240), Assets.GraphicsDevice)
                        { WorldId = "ville_1_0:dronecamera0" });
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(520, 320), Assets.GraphicsDevice)
                        { WorldId = "ville_1_0:gardeelite1" });
                    room.Exits.Add(W("ville_0_0", 676, 232));
                    room.Exits.Add(E("ville_2_0", 52, 232));
                    room.Exits.Add(S("ville_1_1", 358, 84));
                    break;

                case "ville_1_1": // Ruelle propre (jalon 7)
                    room.Openings.Add('N');
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(430, 300), Assets.GraphicsDevice)
                        { WorldId = "ville_1_1:tourelleaerosol0" });
                    if (!WorldState.CollectedObjects.Contains("ville_1_1:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(648, 262), "ville_1_1:croute"));
                    room.Exits.Add(N("ville_1_0", 358, 372));
                    break;

                case "ville_2_0": // Place stérilisée (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new ParfumGirl(Assets.ParfumGirl, new Vector2(260, 330), Assets.GraphicsDevice)
                        { WorldId = "ville_2_0:parfumgirl0" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(520, 330), Assets.GraphicsDevice)
                        { WorldId = "ville_2_0:dronecamera1" });
                    room.Exits.Add(W("ville_1_0", 676, 232));
                    room.Exits.Add(E("ville_3_0", 52, 232));
                    room.Exits.Add(S("ville_2_1", 358, 84));
                    break;

                case "ville_2_1": // Marché parfumé (jalon 7)
                    room.Openings.Add('N');
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(390, 240), Assets.GraphicsDevice)
                        { WorldId = "ville_2_1:tourelleaerosol0" });
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(300, 340), Assets.GraphicsDevice)
                        { WorldId = "ville_2_1:gardeelite1" });
                    if (!WorldState.CollectedObjects.Contains("ville_2_1:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 392), "ville_2_1:coeur"));
                    room.Exits.Add(N("ville_2_0", 358, 372));
                    break;

                case "ville_3_0": // Porte de l'entrepôt Purify (jalon 7)
                    // Jalon 8 : croûte 12/12, coin NE gardé (12 croûtes = 3 paliers de coeur complets)
                    if (!WorldState.CollectedObjects.Contains("ville_3_0:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(648, 240), "ville_3_0:croute"));
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(250, 320), Assets.GraphicsDevice)
                        { WorldId = "ville_3_0:gardeelite0" });
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(520, 320), Assets.GraphicsDevice)
                        { WorldId = "ville_3_0:vacuummk21" });
                    room.Exits.Add(W("ville_2_0", 676, 232));
                    room.Exits.Add(E("tour_0_0", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "entrepot_entree", new Vector2(358, 300)));
                    break;

                case "entrepot_entree": // Entrée de l'entrepôt (jalon 7)
                    room.Openings.Add('N');
                    room.Exits.Add(N("entrepot_hall", 358, 372));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "ville_3_0", new Vector2(358, 220)));
                    break;

                case "entrepot_hall": // Hall logistique (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(300, 320), Assets.GraphicsDevice)
                        { WorldId = "entrepot_hall:gardeelite0" });
                    room.Exits.Add(S("entrepot_entree", 358, 84));
                    room.Exits.Add(W("entrepot_cuves", 676, 232));
                    room.Exits.Add(N("entrepot_carte", 358, 372));
                    room.Exits.Add(E("entrepot_aura", 52, 232));
                    break;

                case "entrepot_cuves": // Cuves de parfum (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(240, 150), Assets.GraphicsDevice)
                        { WorldId = "entrepot_cuves:dronecamera0" });
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(470, 180), Assets.GraphicsDevice)
                        { WorldId = "entrepot_cuves:gardeelite1" });
                    room.Exits.Add(E("entrepot_hall", 52, 232));
                    room.Exits.Add(N("entrepot_secret_croute", 358, 372));
                    break;

                case "entrepot_secret_croute": // Secret : croûte des cuves (jalon 7)
                    room.Openings.Add('S');
                    if (!WorldState.CollectedObjects.Contains("entrepot_secret_croute:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(372, 220), "entrepot_secret_croute:croute"));
                    room.Exits.Add(S("entrepot_cuves", 358, 84));
                    break;

                case "entrepot_carte": // Salle de la carte (entrepôt) (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(480, 320), Assets.GraphicsDevice)
                        { WorldId = "entrepot_carte:dronecamera0" });
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(260, 330), Assets.GraphicsDevice)
                        { WorldId = "entrepot_carte:tourelleaerosol1" });
                    room.Exits.Add(S("entrepot_hall", 358, 84));
                    room.Exits.Add(E("entrepot_grandecle", 52, 232));
                    break;

                case "entrepot_aura": // Gardien de l'Aura (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(460, 240), Assets.GraphicsDevice)
                        { WorldId = "entrepot_aura:gardien" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(300, 330), Assets.GraphicsDevice)
                        { WorldId = "entrepot_aura:dronecamera1" });
                    room.Exits.Add(W("entrepot_hall", 676, 232));
                    room.Exits.Add(E("entrepot_sabotage", 52, 232));
                    room.Exits.Add(S("entrepot_vannes", 358, 84));
                    break;

                case "entrepot_vannes": // Vannes de parfum (jalon 7)
                    room.Openings.Add('N');
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(420, 220), Assets.GraphicsDevice)
                        { WorldId = "entrepot_vannes:tourelleaerosol0" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(560, 220), Assets.GraphicsDevice)
                        { WorldId = "entrepot_vannes:dronecamera1" });
                    room.Exits.Add(N("entrepot_aura", 358, 372));
                    break;

                case "entrepot_sabotage": // Sabotage des cuves (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(300, 360), Assets.GraphicsDevice)
                        { WorldId = "entrepot_sabotage:gardeelite0" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(500, 300), Assets.GraphicsDevice)
                        { WorldId = "entrepot_sabotage:dronecamera1" });
                    room.Exits.Add(W("entrepot_aura", 676, 232));
                    room.Exits.Add(N("entrepot_antichambre", 358, 372));
                    room.Exits.Add(S("entrepot_secret_coeur", 358, 84));
                    room.Exits.Add(E("entrepot_tresor", 52, 232));
                    break;

                case "entrepot_secret_coeur": // Secret : coeur de l'entrepôt (jalon 7)
                    room.Openings.Add('N');
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(460, 300), Assets.GraphicsDevice)
                        { WorldId = "entrepot_secret_coeur:tourelleaerosol0" });
                    if (!WorldState.CollectedObjects.Contains("entrepot_secret_coeur:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 210), "entrepot_secret_coeur:coeur"));
                    room.Exits.Add(N("entrepot_sabotage", 358, 372));
                    break;

                case "entrepot_grandecle": // Grande clé par-dessus le parfum (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(360, 150), Assets.GraphicsDevice)
                        { WorldId = "entrepot_grandecle:dronecamera0" });
                    room.Exits.Add(W("entrepot_carte", 676, 232));
                    room.Exits.Add(E("entrepot_antichambre", 52, 232));
                    break;

                case "entrepot_antichambre": // Antichambre de ParfumGirl (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(372, 300), null));
                    room.Exits.Add(S("entrepot_sabotage", 358, 84));
                    room.Exits.Add(W("entrepot_grandecle", 676, 232));
                    room.Exits.Add(E("entrepot_boss", 52, 232));
                    break;

                case "entrepot_boss": // ParfumGirl & Escadron Aérosol (jalon 7)
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new ParfumGirlBoss(Assets.ParfumGirl, new Vector2(480, 210), Assets.GraphicsDevice)
                        { WorldId = "entrepot:parfumgirl" });
                    room.Exits.Add(W("entrepot_antichambre", 676, 232));
                    room.Exits.Add(S("entrepot_tresor", 358, 84));
                    break;

                case "entrepot_tresor": // Trésor de l'entrepôt (jalon 7)
                    room.Openings.Add('N');
                    room.Openings.Add('W');
                    if (!WorldState.CollectedObjects.Contains("entrepot_tresor:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 170), "entrepot_tresor:coeur"));
                    if (!WorldState.CollectedObjects.Contains("entrepot_tresor:badge"))
                        room.Items.Add(new WorldItem(ItemType.BadgeTour, Assets.Prop("badge"), null,
                            new Vector2(470, 300), "entrepot_tresor:badge"));
                    room.Exits.Add(N("entrepot_boss", 358, 300));
                    room.Exits.Add(W("entrepot_sabotage", 676, 232));
                    break;

                case "tour_0_0": // Parvis de la Tour PurifyCorp (jalon 7)
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(520, 320), Assets.GraphicsDevice)
                        { WorldId = "tour_0_0:gardeelite0" });
                    room.Exits.Add(W("ville_3_0", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "tour1_entree", new Vector2(358, 300)));
                    break;

                case "tour1_entree": // Tour, étage 1 : entrée (jalon 7)
                    room.Openings.Add('N');
                    room.Exits.Add(N("tour1_hall", 358, 372));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "tour_0_0", new Vector2(358, 220)));
                    break;

                case "tour1_hall": // Tour, étage 1 : hall (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(300, 320), Assets.GraphicsDevice)
                        { WorldId = "tour1_hall:gardeelite0" });
                    room.Exits.Add(S("tour1_entree", 358, 84));
                    room.Exits.Add(W("tour1_securite", 676, 232));
                    room.Exits.Add(N("tour1_carte", 358, 372));
                    room.Exits.Add(E("tour1_ascenseur", 52, 232));
                    break;

                case "tour1_securite": // Tour, étage 1 : sécurité (jalon 7)
                    room.Openings.Add('E');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(240, 150), Assets.GraphicsDevice)
                        { WorldId = "tour1_securite:dronecamera0" });
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(470, 340), Assets.GraphicsDevice)
                        { WorldId = "tour1_securite:gardeelite1" });
                    room.Exits.Add(E("tour1_hall", 52, 232));
                    break;

                case "tour1_carte": // Tour, étage 1 : carte (jalon 7)
                    room.Openings.Add('S');
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(480, 320), Assets.GraphicsDevice)
                        { WorldId = "tour1_carte:tourelleaerosol0" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(260, 330), Assets.GraphicsDevice)
                        { WorldId = "tour1_carte:dronecamera1" });
                    room.Exits.Add(S("tour1_hall", 358, 84));
                    break;

                case "tour1_ascenseur": // Tour, étage 1 : ascenseur (jalon 7)
                    room.Openings.Add('W');
                    room.Enemies.Add(new VacuumMK2(Assets.VacuumBotMk2, new Vector2(460, 240), Assets.GraphicsDevice)
                        { WorldId = "tour1_ascenseur:gardien" });
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(300, 340), Assets.GraphicsDevice)
                        { WorldId = "tour1_ascenseur:gardeelite1" });
                    room.Exits.Add(W("tour1_hall", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "tour2_entree", new Vector2(358, 300)));
                    break;

                case "tour2_entree": // Tour, étage 2 : entrée (jalon 7)
                    room.Openings.Add('N');
                    room.Exits.Add(N("tour2_hall", 358, 372));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "tour1_ascenseur", new Vector2(358, 220)));
                    break;

                case "tour2_hall": // Tour, étage 2 : hall (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(390, 320), Assets.GraphicsDevice)
                        { WorldId = "tour2_hall:dronecamera0" });
                    room.Exits.Add(S("tour2_entree", 358, 84));
                    room.Exits.Add(W("tour2_labo", 676, 232));
                    room.Exits.Add(N("tour2_galerie", 358, 372));
                    room.Exits.Add(E("tour2_ascenseur", 52, 232));
                    break;

                case "tour2_labo": // Tour, étage 2 : laboratoire (jalon 7)
                    room.Openings.Add('E');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(450, 180), Assets.GraphicsDevice)
                        { WorldId = "tour2_labo:dronecamera0" });
                    room.Exits.Add(E("tour2_hall", 52, 232));
                    break;

                case "tour2_galerie": // Tour, étage 2 : galerie (jalon 7)
                    room.Openings.Add('S');
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(300, 150), Assets.GraphicsDevice)
                        { WorldId = "tour2_galerie:dronecamera0" });
                    room.Enemies.Add(new Essaim(Assets.Mouche, new Vector2(460, 150), Assets.GraphicsDevice)
                        { WorldId = "tour2_galerie:essaim1" });
                    if (!WorldState.CollectedObjects.Contains("tour2_galerie:croute"))
                        room.Items.Add(new WorldItem(ItemType.Croute, Assets.Prop("icone-croute"), null,
                            new Vector2(372, 392), "tour2_galerie:croute"));
                    room.Exits.Add(S("tour2_hall", 358, 84));
                    break;

                case "tour2_ascenseur": // Tour, étage 2 : ascenseur (jalon 7)
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(460, 240), Assets.GraphicsDevice)
                        { WorldId = "tour2_ascenseur:gardien" });
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(300, 340), Assets.GraphicsDevice)
                        { WorldId = "tour2_ascenseur:tourelleaerosol1" });
                    room.Exits.Add(W("tour2_hall", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "tour3_entree", new Vector2(358, 300)));
                    break;

                case "tour3_entree": // Tour, étage 3 : entrée (jalon 7)
                    room.Openings.Add('N');
                    room.Exits.Add(N("tour3_hall", 358, 372));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "tour2_ascenseur", new Vector2(358, 220)));
                    break;

                case "tour3_hall": // Tour, étage 3 : hall (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('N');
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(300, 320), Assets.GraphicsDevice)
                        { WorldId = "tour3_hall:gardeelite0" });
                    room.Exits.Add(S("tour3_entree", 358, 84));
                    room.Exits.Add(W("tour3_cuves", 676, 232));
                    room.Exits.Add(N("tour3_archive", 358, 372));
                    room.Exits.Add(E("tour3_ascenseur", 52, 232));
                    break;

                case "tour3_cuves": // Tour, étage 3 : générateur (jalon 7)
                    room.Openings.Add('E');
                    room.Enemies.Add(new GardeElite(Assets.GardeElite, new Vector2(260, 360), Assets.GraphicsDevice)
                        { WorldId = "tour3_cuves:gardeelite0" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(520, 180), Assets.GraphicsDevice)
                        { WorldId = "tour3_cuves:dronecamera1" });
                    room.Exits.Add(E("tour3_hall", 52, 232));
                    break;

                case "tour3_archive": // Tour, étage 3 : archive (jalon 7)
                    room.Openings.Add('S');
                    room.Enemies.Add(new TourelleAerosol(Assets.TourelleAerosol, new Vector2(260, 340), Assets.GraphicsDevice)
                        { WorldId = "tour3_archive:tourelleaerosol0" });
                    room.Enemies.Add(new DroneCamera(Assets.DroneCamera, new Vector2(520, 340), Assets.GraphicsDevice)
                        { WorldId = "tour3_archive:dronecamera1" });
                    if (!WorldState.CollectedObjects.Contains("tour3_archive:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 300), "tour3_archive:coeur"));
                    room.Exits.Add(S("tour3_hall", 358, 84));
                    break;

                case "tour3_ascenseur": // Tour, étage 3 : ascenseur (jalon 7)
                    room.Openings.Add('W');
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(372, 340), null));
                    room.Exits.Add(W("tour3_hall", 676, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 96, 84, 84),
                        "tour4_entree", new Vector2(358, 300)));
                    break;

                case "tour4_entree": // Tour, étage 4 : entrée (jalon 7)
                    room.Openings.Add('E');
                    room.Exits.Add(E("tour4_antichambre", 52, 232));
                    room.Exits.Add(new Exit(new Rectangle(348, 360, 84, 72),
                        "tour3_ascenseur", new Vector2(358, 220)));
                    break;

                case "tour4_antichambre": // Tour, étage 4 : antichambre (jalon 7)
                    room.Openings.Add('E');
                    room.Openings.Add('W');
                    room.Items.Add(new WorldItem(ItemType.HealCheese, Assets.Prop("fromage"), null,
                        new Vector2(372, 300), null));
                    room.Exits.Add(W("tour4_entree", 676, 232));
                    room.Exits.Add(E("tour4_boss", 52, 232));
                    break;

                case "tour4_boss": // Baron Von Eau-de-Cologne (jalon 7)
                    room.Openings.Add('S');
                    room.Openings.Add('W');
                    room.Enemies.Add(new BaronVonEauDeCologne(Assets.BaronCologne, new Vector2(480, 210), Assets.GraphicsDevice)
                        { WorldId = "tour:baron" });
                    room.Exits.Add(W("tour4_antichambre", 676, 232));
                    room.Exits.Add(S("tour4_tresor", 358, 84));
                    break;

                case "tour4_tresor": // Trésor du sommet : FIN (jalon 7)
                    room.Openings.Add('N');
                    if (!WorldState.CollectedObjects.Contains("tour4_tresor:coeur"))
                        room.Items.Add(new WorldItem(ItemType.StinkHeart, Assets.Prop("icone-coeur"), null,
                            new Vector2(372, 170), "tour4_tresor:coeur"));
                    room.Exits.Add(N("tour4_boss", 358, 300));
                    break;
            }
        }
    }

    public class Exit
    {
        public Rectangle Trigger { get; }
        public string TargetRoom { get; }
        public Vector2 Spawn { get; }

        public Exit(Rectangle trigger, string targetRoom, Vector2 spawn)
        {
            Trigger = trigger;
            TargetRoom = targetRoom;
            Spawn = spawn;
        }
    }
}
