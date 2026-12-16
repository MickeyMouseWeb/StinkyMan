using StinkyMan.UI;

namespace StinkyMan.Core
{
    /// <summary>
    /// Quêtes principale et secondaire, journal et suivi HUD.
    /// MainStage : 0 atteindre le village, 1 parler au marchand,
    /// 2 tuer des mouches, 3 retourner voir le marchand, 4 terminé.
    /// </summary>
    public static class Quests
    {
        public static int MainStage { get; set; } = 0;
        public static int FliesKilled { get; set; } = 0;
        public const int FliesGoal = 6;
        // Vieille dame : 0 pas rencontrée, 1 veut 5 capsules, 2 terminé
        public static int OldLadyStage { get; set; } = 0;

        public static void Reset()
        {
            MainStage = 0;
            FliesKilled = 0;
            OldLadyStage = 0;
        }

        public static string MainTitle => GameText.CurrentLanguage == Language.French
            ? "QUETE PRINCIPALE"
            : "MAIN QUEST";

        public static string MainObjective
        {
            get
            {
                bool fr = GameText.CurrentLanguage == Language.French;
                switch (MainStage)
                {
                    case 0: return fr ? "Trouver à manger (explore la fromagerie)" : "Find food (explore the cheese factory)";
                    case 10: return fr ? "Pousse les 2 caisses sur les plaques (ouest du hall)" : "Push the 2 crates onto the plates (west of the hall)";
                    case 11: return fr ? "Le labo est ouvert à l'est du hall : trouve à manger !" : "The lab is open east of the hall: find food!";
                    case 12: return fr ? "Clé au stockage (nord du hall), gants à l'atelier (sud des caisses)" : "Key in storage (north of hall), gloves in workshop (south of crates)";
                    case 13: return fr ? "Grille à clé du labo, cuves, gaz, braseros de la chauffe" : "Lab key gate, vats, gas, boiler braziers";
                    case 14: return fr ? "Descends aux égouts, remonte vers l'antichambre" : "Go down to the sewers, climb back to the antechamber";
                    case 15: return fr ? "Grande clé en main : affronte l'Aspirateur Géant !" : "Big key in hand: face the Giant Vacuum!";
                    case 16: return fr ? "Sors par la cour de l'usine, puis la route vers l'est" : "Leave through the factory yard, then take the road east";
                    case 1: return fr ? "Explorer vers l'est" : "Explore to the east";
                    case 2: return fr ? "Parle au marchand (rue principale)" : "Talk to the merchant (main street)";
                    case 3: return fr ? $"Tue des mouches de décharge : {FliesKilled}/{FliesGoal}"
                                      : $"Kill dump flies: {FliesKilled}/{FliesGoal}";
                    case 4: return fr ? "Retourne voir le marchand" : "Go back to the merchant";
                    case 5: return fr ? "La fosse septique déborde ! Descends par l'escalier (sud du village)" : "The septic tank is overflowing! Go down the stairs (south village)";
                    case 20: return fr ? "Égouts : explore l'ouest (galerie des rats, salle de la carte)" : "Sewers: explore west (rat gallery, map room)";
                    case 21: return fr ? "Tourne la turbine au rot, puis la grille à clé à l'est du hall" : "Spin the turbine with a burp, then the key gate east of the hall";
                    case 22: return fr ? "Endors les plantes au rot et affronte le gardien à l'est" : "Put the plants to sleep and face the guardian to the east";
                    case 23: return fr ? "Pet Propulsif (clic droit) : franchis le fossé de javel au nord des plantes" : "Propulsive Fart (right click): cross the bleach ditch north of the plants";
                    case 24: return fr ? "Coupe le courant (valve aux gants), puis grande clé au nord" : "Stop the current (glove valve), then the big key to the north";
                    case 25: return fr ? "Grande clé en main : le Roi Rat-Gouttière t'attend à l'est" : "Big key in hand: the Gutter Rat King awaits to the east";
                    case 26: return fr ? "Le roi est vaincu ! Prends le trésor et la plaque de voyage" : "The king is beaten! Take the treasure and the travel plaque";
                    case 27: return fr ? "Retourne au village : Bruno le forgeron doit te parler (est du village)" : "Back to the village: Bruno the smith must talk to you (east village)";
                    case 28: return fr ? "Route du nord : traverse le Hameau Féraille jusqu'à la Grande Décharge" : "North road: cross Scrap Hamlet to the Great Dump";
                    case 29: return fr ? "Décharge : petite clé aux aimants (ouest), carte au nord du hall, bloc sur plaque à l'est" : "Dump: small key at the magnets (west), map north of hall, block on plate east";
                    case 30: return fr ? "Grappin-Liane (clic droit) : poteaux par-dessus le fossé, grande clé puis antichambre" : "Mold Grapple (clic droit): posts over the ditch, big key then antechamber";
                    case 31: return fr ? "Grande clé en main : l'Écraseur Compactor-X t'attend à l'est !" : "Big key in hand: the Compactor-X awaits to the east!";
                    case 32: return fr ? "L'étiquette parle d'une station d'épuration dans les marais, à l'est de la décharge" : "The label mentions a purification station in the swamps, east of the dump";
                    case 33: return fr ? "Bottes Roquefort (clic droit, 10 s) : marche dans le mur fissuré à l'est, puis les Bombes Camembert" : "Roquefort Boots (right click, 10 s): walk through the cracked wall east, then the Camembert Bombs";
                    case 34: return fr ? "Bombes (clic droit) : grande clé derrière l'acide et les murs fissurés, puis antichambre" : "Bombs (clic droit): big key behind acid and cracked walls, then antechamber";
                    case 35: return fr ? "Grande clé en main : l'Hydre de Mousse Détergente t'attend à l'est !" : "Big key in hand: the Detergent Foam Hydra awaits to the east!";
                    case 36: return fr ? "L'Hydre est vaincue ! Trésor au sud : quelque chose de papier y traîne..." : "The Hydra is beaten! Treasure south: some paper lies there...";
                    case 37: return fr ? "Le bon parle d'un entrepôt au centre-ville : sortie arrière à l'est du trésor. Caméras d'odeur !" : "The note mentions a downtown warehouse: back exit east of the treasure. Smell cameras!";
                    case 38: return fr ? "Entrepôt : petite clé aux cuves (ouest), carte au nord du hall, gardien à l'est" : "Warehouse: small key at the vats (west), map north of hall, guardian east";
                    case 39: return fr ? "Aura (clic droit) : sabote les 3 cuves à l'est, grande clé par-dessus le fossé de parfum" : "Aura (clic droit): sabotage the 3 vats east, big key over the perfume ditch";
                    case 40: return fr ? "Grande clé en main : ParfumGirl t'attend à l'est de l'antichambre !" : "Big key in hand: ParfumGirl awaits east of the antechamber!";
                    case 41: return fr ? "Badge en poche : retourne à la porte de l'entrepôt, la grille de la Tour est à l'est" : "Badge in pocket: back to the warehouse door, the Tower gate is east";
                    case 42: return fr ? "Tour étage 1 : petite clé en sécurité (ouest), carte au nord, ascenseur gardé à l'est" : "Tower floor 1: small key in security (west), map north, guarded lift east";
                    case 43: return fr ? "Étages 2-3 : labo et galerie, puis sabote le générateur pour l'archive et la grande clé" : "Floors 2-3: lab and gallery, then sabotage the generator for the archive and big key";
                    case 44: return fr ? "Grande clé de la Tour : ascenseur étage 3, puis le Baron Von Eau-de-Cologne au sommet !" : "Tower big key: floor 3 lift, then Baron Von Eau-de-Cologne at the top!";
                    case 45: return fr ? "Le Baron est vaincu ! Trésor au sud : la fin t'attend [E] sur la statue" : "The Baron is beaten! Treasure south: the ending awaits [E] on the statue";
                    default: return fr ? "PurifyCorp est en faillite odorante. Retour libre : croûtes, secrets, 100% !" : "PurifyCorp is smell-bankrupt. Free roam: crusts, secrets, 100%!";
                }
            }
        }

        public static string SideTitle => GameText.CurrentLanguage == Language.French
            ? "QUETE SECONDAIRE : LA VIEILLE MARGOT"
            : "SIDE QUEST: OLD MARGOT";

        public static string SideObjective
        {
            get
            {
                bool fr = GameText.CurrentLanguage == Language.French;
                switch (OldLadyStage)
                {
                    case 0: return fr ? "Aucune pour l'instant" : "None yet";
                    case 1: return fr ? "Rapporte 5 capsules à Margot" : "Bring Margot 5 bottle caps";
                    default: return fr ? "Margot te doit une faveur (elle a 90 ans)" : "Margot owes you one (she is 90)";
                }
            }
        }
    }
}
