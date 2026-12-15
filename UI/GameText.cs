namespace StinkyMan.UI
{
    public enum Language { French, English }

    public static class GameText
    {
        public static Language CurrentLanguage { get; set; } = Language.French;

        public static string StinkLabel => CurrentLanguage == Language.French ? "PUANTEUR" : "STINK";
        public static string BadBreathUnlocked => CurrentLanguage == Language.French ? "HALEINE POURRIE DEBLOQUEE !" : "BAD BREATH UNLOCKED!";
        public static string PressEnterToRestart => CurrentLanguage == Language.French ? "APPUYER SUR ENTREE POUR RECOMMENCER" : "PRESS ENTER TO RESTART";

        public static string Play => CurrentLanguage == Language.French ? "JOUER" : "PLAY";
        public static string NewGame => CurrentLanguage == Language.French ? "NOUVELLE PARTIE" : "NEW GAME";
        public static string Continue => CurrentLanguage == Language.French ? "CONTINUER" : "CONTINUE";
        public static string Options => "OPTIONS";
        public static string Back => CurrentLanguage == Language.French ? "RETOUR" : "BACK";
        public static string Fullscreen => CurrentLanguage == Language.French ? "PLEIN ECRAN" : "FULLSCREEN";
        public static string On => CurrentLanguage == Language.French ? "OUI" : "ON";
        public static string Off => CurrentLanguage == Language.French ? "NON" : "OFF";
        public static string Subtitle => CurrentLanguage == Language.French
            ? "UN PRO DE LA CRASSE CONTRE LA PROPRETE"
            : "A FILTH PRO AGAINST CLEANLINESS";
        public static string ControlsHint => CurrentLanguage == Language.French
            ? "FLECHES / WASD : BOUGER    ESPACE : ROT    ECHAP : MENU"
            : "ARROWS / WASD: MOVE    SPACE: BURP    ESC: MENU";
        public static string QuestJournal => CurrentLanguage == Language.French ? "QUETES" : "QUESTS";
        public static string Inventory => CurrentLanguage == Language.French ? "INVENTAIRE" : "INVENTORY";
        public static string SystemTab => CurrentLanguage == Language.French ? "SYSTEME" : "SYSTEM";
        public static string Save => CurrentLanguage == Language.French ? "SAUVEGARDER" : "SAVE GAME";
        public static string Saved => CurrentLanguage == Language.French ? "PARTIE SAUVEGARDEE !" : "GAME SAVED!";
        public static string KeyItem => CurrentLanguage == Language.French ? "CLE" : "KEY";
        public static string KeyDesc => CurrentLanguage == Language.French
            ? "Ouvre une grille verrouillee de la fromagerie."
            : "Opens a locked gate in the cheese factory.";
        public static string BadBreathItem => CurrentLanguage == Language.French ? "HALEINE POURRIE" : "BAD BREATH";
        public static string BadBreathDesc => CurrentLanguage == Language.French
            ? "Le pouvoir du fromage modifie. Maintiens ESPACE pour roter en vert."
            : "The modified cheese power. Hold SPACE to burp green.";
        public static string EmptySlot => CurrentLanguage == Language.French ? "Emplacement vide." : "Empty slot.";
        public static string StinkLevel => CurrentLanguage == Language.French ? "PUANTEUR" : "STINK";
        public static string Resume => CurrentLanguage == Language.French ? "REPRENDRE" : "RESUME";
        public static string LanguageOption => CurrentLanguage == Language.French ? "LANGUE : FRANCAIS" : "LANGUAGE : ENGLISH";
        public static string TitleScreen => CurrentLanguage == Language.French ? "ECRAN TITRE" : "TITLE SCREEN";
        public static string Quit => CurrentLanguage == Language.French ? "QUITTER" : "QUIT";
        public static string PausedTitle => CurrentLanguage == Language.French ? "PAUSE" : "PAUSED";

        public static string StinkyManName => "STINKYMAN";
        public static string CleanManName => "CLEANMAN";

        public static string ObjectiveFollowCrumbs => CurrentLanguage == Language.French
            ? "OBJECTIF : SUIS LES MIETTES DE FROMAGE"
            : "OBJECTIVE: FOLLOW THE CHEESE CRUMBS";

        public static string[] IntroLines => CurrentLanguage == Language.French
            ? new[]
            {
                "Mmmh... quelle heure il est ? J'ai dormi comme une poubelle.",
                "J'ai une faim de loup. Ça fait trois jours que je mange des restes de restes.",
                "Attends... cette odeur... C'est... DU FROMAGE ?!",
                "Des miettes ! Quelqu'un a laissé une piste. Mon nez ne ment jamais : on suit les miettes !",
            }
            : new[]
            {
                "Mmmh... what time is it? I slept like a dumpster.",
                "I'm starving. Three days eating leftovers of leftovers.",
                "Wait... that smell... Is that... CHEESE?!",
                "Crumbs! Someone left a trail. My nose never lies: follow the crumbs!",
            };

        public static string ObjectiveSurviveBots => CurrentLanguage == Language.French
            ? "OBJECTIF : SURVIS AUX ASPIRATEURS !"
            : "OBJECTIVE: SURVIVE THE VACUUM BOTS!";

        /// <summary>Confrontation avec CleanMan apres le fromage modifie.</summary>
        public static (string speaker, string text)[] AmbushLines => CurrentLanguage == Language.French
            ? new[]
            {
                (CleanManName, "STOP. Personne ne bouge. Qu'est-ce que c'est que cette ODEUR ?!"),
                (StinkyManName, "C'est moi. J'ai mangé le fromage sous la cloche."),
                (CleanManName, "TU AS MANGÉ MON FROMAGE EXPÉRIMENTAL ?! Il était sous cloche pour une raison !"),
                (StinkyManName, "Il était délicieux. Il goûtait le... *BURP* ...le pouvoir."),
                (CleanManName, "Oh mon Dieu. Il rote en vert. IL ROTE EN VERT."),
                (CleanManName, "Aspirateurs ! Nettoyez-moi cette... cette chose ! Moi, je ne touche pas à ça. Je viens de faire laver ma cape."),
                (StinkyManName, "Ta cape va survivre. Eux, pas sûr."),
            }
            : new[]
            {
                (CleanManName, "STOP. Nobody move. What is that SMELL?!"),
                (StinkyManName, "That's me. I ate the cheese under the dome."),
                (CleanManName, "YOU ATE MY EXPERIMENTAL CHEESE?! It was under a dome for a reason!"),
                (StinkyManName, "It was delicious. It tasted like... *BURP* ...power."),
                (CleanManName, "Oh my God. He burps green. HE BURPS GREEN."),
                (CleanManName, "Vacuum bots! Clean up this... this thing! I am not touching that. I just had my cape washed."),
                (StinkyManName, "Your cape will survive. Them, not so sure."),
            };

        public static string ObjectiveVillage => CurrentLanguage == Language.French
            ? "OBJECTIF : ATTEINS LE VILLAGE A L'EST"
            : "OBJECTIVE: REACH THE VILLAGE TO THE EAST";
        public static string SodaItem => CurrentLanguage == Language.French ? "CANETTE DE SODA" : "SODA CAN";
        public static string SodaDesc => CurrentLanguage == Language.French
            ? "Touche C : rot booste 20 secondes. Effets secondaires : tout le monde meurt."
            : "Press C: boosted burp for 20 seconds. Side effects: everyone dies.";
        public static string CapsuleItem => "CAPSULES";
        public static string CapsuleDesc => CurrentLanguage == Language.French
            ? "La monnaie du coin. Les marchands les adorent, les dentistes aussi."
            : "Local currency. Merchants love them, dentists too.";

        /// <summary>Commentaire de StinkyMan en entrant dans une zone (une fois).</summary>
        public static string ZoneComment(string roomId)
        {
            bool fr = CurrentLanguage == Language.French;
            switch (roomId)
            {
                case "route_0_0": return fr
                    ? "De l'air frais. Beurk. Ça sent le propre, je vais vomir."
                    : "Fresh air. Yuck. It smells clean, I think I'm gonna puke.";
                case "route_1_0": return fr
                    ? "Une décharge ! Enfin un endroit qui sent comme chez moi. En mieux."
                    : "A dump! Finally a place that smells like home. Only better.";
                case "village_0_0": return fr
                    ? "Un village. Des gens propres, des maisons propres... je vais tout ruiner."
                    : "A village. Clean people, clean houses... I'm going to ruin everything.";
                case "fromagerie_-1_0": return fr
                    ? "Une cave. Des caisses, des interrupteurs... quelqu'un cache un trésor."
                    : "A cellar. Crates, switches... someone is hiding treasure.";
                case "fromagerie_2_0": return fr
                    ? "OH NON. CleanMan a laissé son aspirateur géant en mode turbo !"
                    : "OH NO. CleanMan left his giant vacuum on turbo mode!";
                case "fromagerie_0_0": return fr
                    ? "Ça sent le fromage et les secrets de laboratoire. Mon genre d'endroit."
                    : "Smells like cheese and lab secrets. My kind of place.";
                case "egouts_entree": return fr
                    ? "Les égouts ! Ça sent le fromage fermenté et la liberté."
                    : "The sewers! Smells like fermented cheese and freedom.";
                case "egouts_hall": return fr
                    ? "Un carrefour de conduits. Ouest, est, nord... je sens des ennuis partout."
                    : "A conduit crossroads. West, east, north... trouble everywhere.";
                case "egouts_dash": return fr
                    ? "Ce rat porte une armure en boîtes de conserve. Classe."
                    : "That rat wears tin-can armor. Classy.";
                case "ville_0_0": return fr
                    ? "Le centre-ville. Ça sent le détergent et la surveillance. Beurk."
                    : "Downtown. It smells of detergent and surveillance. Yuck.";
                case "entrepot_entree": return fr
                    ? "L'entrepôt Purify. Des cuves de parfum partout. Je vais tout saboter."
                    : "The Purify warehouse. Perfume vats everywhere. Time to sabotage.";
                case "tour_0_0": return fr
                    ? "La Tour PurifyCorp. Quatre étages de propre. Ça va puer, je le promets."
                    : "The PurifyCorp Tower. Four floors of clean. It will stink, I promise.";
                case "tour4_boss": return fr
                    ? "Le Baron Von Eau-de-Cologne en personne. Votre Altesse sent trop bon."
                    : "Baron Von Eau-de-Cologne himself. Your Highness smells too good.";
                case "egouts_boss": return fr
                    ? "Le Roi Rat-Gouttière en personne. Votre Majesté pue."
                    : "The Gutter Rat King himself. Your Majesty stinks.";
                default: return null;
            }
        }

        /// <summary>Répliques aléatoires pendant l'aventure.</summary>
        public static string[] IdleComments => CurrentLanguage == Language.French
            ? new[]
            {
                "Je me suis lavé en 2019. Pire année de ma vie.",
                "Mon odeur a son propre code postal.",
                "Les mouches me suivent. Enfin des fans.",
                "Si je meurs, enterrez-moi dans une poubelle. Avec les honneurs.",
                "J'ai faim. Un fromage, un rat, n'importe quoi.",
                "Un jour, les gens propres comprendront. Ou ils s'évanouiront. Les deux me vont.",
                "Je suis pas sale, je suis mariné.",
            }
            : new[]
            {
                "I showered in 2019. Worst year of my life.",
                "My smell has its own zip code.",
                "Flies follow me. Finally, fans.",
                "If I die, bury me in a dumpster. With honors.",
                "I'm hungry. Cheese, a rat, anything.",
                "One day clean people will understand. Or faint. Both work for me.",
                "I'm not dirty, I'm marinated.",
            };

        /// <summary>Répliques réservées à après le fromage modifié.</summary>
        public static string[] BurpComments => CurrentLanguage == Language.French
            ? new[]
            {
                "Ce fromage m'a changé. Avant, je rotais normalement.",
                "Mon rot a une portée. Les oiseaux tombent. C'est beau.",
                "CleanMan va regretter de m'avoir laissé son fromage.",
                "CleanMan rêve de moi la nuit. En cauchemar, mais quand même.",
            }
            : new[]
            {
                "That cheese changed me. I used to burp normally.",
                "My burp has range. Birds fall. It's beautiful.",
                "CleanMan will regret leaving me his cheese.",
                "CleanMan dreams about me. Nightmares, but still.",
            };

        public static void ToggleLanguage()
        {
            CurrentLanguage = CurrentLanguage == Language.French ? Language.English : Language.French;
        }
    }
}
