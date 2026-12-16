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
        public static string SkillsTab => CurrentLanguage == Language.French ? "COMPETENCES" : "SKILLS";
        public static string MapTab => CurrentLanguage == Language.French ? "CARTE" : "MAP";
        public static string Unlocked => CurrentLanguage == Language.French ? "DEBLOQUE" : "UNLOCKED";
        public static string Locked => CurrentLanguage == Language.French ? "VERROUILLE" : "LOCKED";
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
            ? "Canette equipee, clic droit : rot booste 20 secondes. Effets secondaires : tout le monde meurt."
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
                    ? "Le fromage semble être de l'autre côté de cette grille. Et cette pièce des interrupteurs... j'ai l'impression qu'il y a quelque chose dedans. Des machins au sol, des trucs qui traînent. Ça sent le piège de propre."
                    : "The cheese seems to be on the other side of that gate. And this switch room... I feel like there's something in it. Things on the floor, stuff lying around. It smells like a clean person's trap.";
                case "fromagerie_2_0": return fr
                    ? "Une arène d'aspirateurs. CleanMan et ses jouets... je vais les faire tousser."
                    : "A vacuum arena. CleanMan and his toys... I'll make them cough.";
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
                    ? "Un rat blindé en boîtes de conserve. De face, ça sonne creux quand je rote dessus. Il se croit invincible, le con."
                    : "A rat armored in tin cans. From the front, it sounds hollow when I burp on it. It thinks it's invincible, the idiot.";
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
                    ? "Le Baron Von Eau-de-Cologne. Il sent tellement bon que mes yeux pleurent. Je vais lui offrir un parfum maison."
                    : "Baron Von Eau-de-Cologne. He smells so good my eyes water. I'll offer him a homemade perfume.";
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


        /// <summary>
        /// Pensée de StinkyMan quand l'étape de quête change : rude, crue,
        /// humour noir, et elle dit quoi faire à la place du suivi HUD
        /// retiré à la demande de Michael (2026-12-15). Jamais d'histoire
        /// révélée d'avance : chaque pensée ne sait que ce que l'étape sait.
        /// </summary>
        public static string StageThought(int stage)
        {
            bool fr = CurrentLanguage == Language.French;
            switch (stage)
            {
                case 0: return fr ? "J'ai faim à bouffer mes propres croûtes de pieds. Et cette odeur de fromage... elle vient de quelque part, mon nez le sait."
                    : "I'm hungry enough to eat my own foot crusts. And that cheese smell... it's coming from somewhere, my nose knows it.";
                case 10: return fr ? "Le fromage semble être de l'autre côté de cette grille, le salaud. Et cette pièce, j'ai l'impression qu'il y a quelque chose dedans. Ça sent le machin de propre."
                    : "The cheese seems to be on the other side of that gate, the bastard. And this room, I feel like there's something in it. It smells like a clean person's contraption.";
                case 11: return fr ? "Ça pue le fromage de génie malade par ici. Mon estomac hurle, mon cerveau dit merde. On écoute l'estomac."
                    : "It reeks of mad-genius cheese around here. My stomach screams, my brain says shit. We listen to the stomach.";
                case 12: return fr ? "Des grilles fermées, des machins grippés partout. Mes mains toutes nues vont pas suffire dans ce trou, je le sens."
                    : "Locked gates, stuck contraptions everywhere. My bare hands won't cut it in this hole, I can feel it.";
                case 13: return fr ? "L'usine continue derrière tout ça. Ça sent le gaz, le fromage brûlé et les emmerdes. Mon genre de parfum."
                    : "The factory goes on behind all this. It smells of gas, burnt cheese and trouble. My kind of perfume.";
                case 14: return fr ? "Ça sent l'eau croupie en dessous. Le genre d'endroit où même les rats portent des bottes. J'adore."
                    : "It smells of stagnant water below. The kind of place where even rats wear boots. I love it.";
                case 15: return fr ? "Un gros moteur ronronne quelque part dans ce trou. Il va goûter à mon haleine, et il va détester chaque seconde de sa vie de ferraille."
                    : "A big engine is purring somewhere in this hole. It'll taste my breath, and hate every second of its scrap life.";
                case 16: return fr ? "De l'air de dehors quelque part. Cette saloperie d'air frais... mais faut bien bouffer ailleurs."
                    : "Outside air somewhere. That filthy fresh air... but a man has to eat somewhere.";
                case 1: return fr ? "Odeur de gens propres vers le levant. Si j'en croise, je leur tousse dessus. Par principe."
                    : "Smell of clean people toward the sunrise. If I meet any, I cough on them. On principle.";
                case 2: return fr ? "Un village plein de propres. Y'en a un qui a l'air aussi avare qu'il pue peu. Ça sent le marchand, ça."
                    : "A village full of clean people. One of them looks as stingy as he smells little. That smells like a merchant.";
                case 3: return fr ? "Travailler pour un propre. Je déteste ma vie. Au moins la décharge sent bon, elle."
                    : "Working for a clean person. I hate my life. At least the dump smells good.";
                case 4: return fr ? "Bon, c'est fait, son sale boulot. Qu'il paie, le radin, sinon je rote dans sa boutique."
                    : "There, his dirty work is done. He'd better pay, the cheap bastard, or I burp in his shop.";
                case 5: return fr ? "Ça déborde quelque part au village. Une odeur de fosse bien mûre, ça se rate pas. Enfin une invitation à mon niveau."
                    : "Something's overflowing somewhere in the village. A ripe septic smell, can't miss it. Finally an invitation at my level.";
                case 20: return fr ? "Des conduits partout, des rats partout. Je sens déjà les ennuis me lécher les bottes."
                    : "Conduits everywhere, rats everywhere. I can already feel trouble licking my boots.";
                case 21: return fr ? "Ça ronronne, ça cliquette, y'a de la mécanique dans ces murs. Et des trucs verrouillés, évidemment. Les propres adorent les serrures."
                    : "Purring, clicking, there's machinery in these walls. And locked things, obviously. Clean people love locks.";
                case 22: return fr ? "La végétation a l'air affamée par ici. Et ce bruit de ferraille au loin... Si je me fais bouffer, que ce soit par quelque chose qui pue."
                    : "The vegetation looks hungry around here. And that scrap-metal noise in the distance... If I get eaten, let it be by something that stinks.";
                case 23: return fr ? "Mon ventre veut décoller, bordel. Ce fromage m'a laissé des gaz de compétition. Ça sent la javel pas loin, beurk."
                    : "My gut wants to take off, damn it. That cheese left me competition-grade gas. Smells like bleach nearby, yuck.";
                case 24: return fr ? "Ça crépite, ça sent l'électricité et l'eau croupie. L'électricité et moi, on ne s'aime pas."
                    : "Crackling, smells of electricity and stagnant water. Electricity and I don't get along.";
                case 25: return fr ? "Une puanteur royale flotte dans ces conduits. Sa Majesté va abdiquer dans un nuage de rot."
                    : "A royal stench floats in these conduits. His Majesty will abdicate in a cloud of burp.";
                case 26: return fr ? "Roi crevé. Ça sent la sortie et le trésor, ce trou glorieux."
                    : "King dead. This glorious hole smells of exit and treasure.";
                case 27: return fr ? "De la fumée de forge au village. Un forgeron qui me cherche, ça sent le travail sale."
                    : "Forge smoke in the village. A smith looking for me smells like dirty work.";
                case 28: return fr ? "Une odeur de décharge énorme vers le nord. Enfin un paysage à la hauteur de mon odeur."
                    : "A huge dump smell to the north. Finally a landscape worthy of my smell.";
                case 29: return fr ? "Ça bourdonne d'aimants et de ferraille par ici. Des trucs lourds, des trucs verrouillés. Le sport des pauvres."
                    : "Buzzing with magnets and scrap around here. Heavy things, locked things. Poor man's sport.";
                case 30: return fr ? "Des poteaux, un fossé, et mon bras qui démange bizarrement. Je suis un singe qui pue."
                    : "Posts, a ditch, and my arm itching strangely. I'm a monkey that stinks.";
                case 31: return fr ? "Un bruit d'écrasement au loin. Une machine contre un rot vivant. Qu'elle vienne, la ferraille."
                    : "A crushing noise in the distance. A machine against a living burp. Bring it on, scrap heap.";
                case 32: return fr ? "Une station d'épuration dans les marais. Épurer quoi, au juste ? Moi ? Jamais de la vie."
                    : "A purification station in the swamps. Purify what, exactly? Me? Never in this life.";
                case 33: return fr ? "Ça fermente dans mon ventre, et les murs d'ici ont l'air fatigués de vivre. Ça promet des dégâts magnifiques."
                    : "Something's fermenting in my gut, and the walls here look tired of living. This promises magnificent damage.";
                case 34: return fr ? "Odeur d'acide et de murs fissurés. Si j'explose, enterrez-moi en morceaux, ça ira plus vite."
                    : "Smell of acid and cracked walls. If I blow up, bury me in pieces, it'll be faster.";
                case 35: return fr ? "Du savon vivant quelque part par là. Mon pire cauchemar, en plus gros et en plus propre."
                    : "Living soap somewhere around there. My worst nightmare, bigger and cleaner.";
                case 36: return fr ? "Hydre crevée. Et un papier propre qui traîne... les papiers propres cachent toujours des saloperies."
                    : "Hydra dead. And some clean paper lying around... clean papers always hide filthy things.";
                case 37: return fr ? "Des caméras qui reniflent l'odeur... je suis foutu, ou génial. Probablement les deux."
                    : "Cameras that sniff smells... I'm screwed, or a genius. Probably both.";
                case 38: return fr ? "Ça sent le parfum partout, je vais vomir proprement. Des portes verrouillées, des gardes qui reniflent. Charmant."
                    : "It smells of perfume everywhere, I'll puke cleanly. Locked doors, sniffing guards. Charming.";
                case 39: return fr ? "Je me sens... presque invisible. Des cuves qui bouillonnent, un fossé qui sent bon. Beurk, mais intéressant."
                    : "I feel... almost invisible. Bubbling vats, a ditch that smells good. Yuck, but interesting.";
                case 40: return fr ? "Le parfum devient plus fort par là. Elle sent bon, moi je sens vrai. On va voir qui survit à qui."
                    : "The perfume gets stronger that way. She smells good, I smell true. Let's see who survives whom.";
                case 41: return fr ? "La Tour se dresse là, quatre étages de propre. Ça va puer, je le promets."
                    : "The Tower looms there, four floors of clean. It will stink, I promise.";
                case 42: return fr ? "Des gardes, un ascenseur qui ronronne, des serrures partout. Ils vont renifler leur erreur."
                    : "Guards, a purring lift, locks everywhere. They'll sniff their mistake.";
                case 43: return fr ? "Plus je monte, plus c'est propre, plus c'est pire. L'odeur monte avec moi, qu'ils se le tiennent pour dit."
                    : "The higher I go, the cleaner it gets, the worse it is. The smell rises with me, let them be warned.";
                case 44: return fr ? "Une odeur d'eau de Cologne descend d'en haut. Votre Altesse va sentir le peuple."
                    : "A smell of cologne drifts down from above. Your Highness is about to smell the people.";
                case 45: return fr ? "Baron vaincu. Cette statue a l'air de cacher quelque chose, ou de me juger. La fin sent la victoire et le fromage rance."
                    : "Baron beaten. That statue looks like it's hiding something, or judging me. The ending smells of victory and rancid cheese.";
                default: return fr ? "PurifyCorp est morte, noyée dans sa propre propreté. Retour libre : croûtes, secrets, et emmerder les propres pour toujours."
                    : "PurifyCorp is dead, drowned in its own cleanliness. Free roam: crusts, secrets, and pissing off clean people forever.";
            }
        }

        /// <summary>
        /// Pensée en entrant dans une salle clé (une fois, sauf l'atelier
        /// tant que le Rat Alpha vit : Michael s'y est cassé les dents).
        /// Null = pas de pensée contextuelle, le commentaire de zone parle.
        /// </summary>
        public static string ContextThought(string roomId)
        {
            bool fr = CurrentLanguage == Language.French;
            switch (roomId)
            {
                case "fromagerie_-1_0": return fr
                    ? "Le fromage semble être de l'autre côté de cette grille, le salaud. Et cette pièce, j'ai l'impression qu'il y a quelque chose dedans. Ça sent le machin de propre."
                    : "The cheese seems to be on the other side of that gate, the bastard. And this room, I feel like there's something in it. Smells like a clean contraption.";
                case "fromagerie_0_-1": return fr
                    ? "Le stockage. Des caisses, de la moisissure, et peut-être quelque chose d'utile entre deux merdes. Je fouille du nez."
                    : "Storage. Crates, mold, and maybe something useful between two piles of crap. I sniff around.";
                case "fromagerie_atelier": return fr
                    ? "Ce rat pue plus fort que moi, bordel. Mon rot lui fait rien, et il charge comme un con. La salle est pleine de trucs lourds, par contre..."
                    : "That rat stinks worse than me, damn it. My burp does nothing to it, and it charges like an idiot. The room is full of heavy stuff, though...";
                case "fromagerie_1_0": return fr
                    ? "Le labo. Ça sent le fromage interdit et les expériences foireuses. Mon estomac dit oui, mon cerveau dit merde."
                    : "The lab. It smells of forbidden cheese and botched experiments. My stomach says yes, my brain says shit.";
                case "cour_usine": return fr
                    ? "La cour de l'usine. Ça sent le fromage par les murs, bordel, et un chemin de terre file vers l'est. La ruelle est juste derrière, à l'ouest."
                    : "The factory yard. It smells of cheese through the walls, damn it, and a dirt path runs east. The alley is right back west.";
                case "fromagerie_cuves": return fr
                    ? "Des cuves, et un machin grippé dans la crasse. Mes mains glissent là-dessus comme sur du savon. Saloperie."
                    : "Vats, and some contraption stuck in filth. My hands slide on it like on soap. Filthy thing.";
                case "fromagerie_valves": return fr
                    ? "Une grosse roue rouillée, et de l'eau croupie qui attend derrière. Mon genre de plomberie, sale et honnête."
                    : "A big rusty wheel, and stagnant water waiting behind it. My kind of plumbing, dirty and honest.";
                case "fromagerie_carte": return fr
                    ? "Un bloc de métal qui pèse une tonne, et le sol a l'air bizarre là-bas. Quelqu'un a pensé à un truc tordu ici."
                    : "A metal block that weighs a ton, and the floor looks weird over there. Someone thought up something twisted here.";
                case "egouts_plantes": return fr
                    ? "Des plantes qui veulent me bouffer. Elles ont l'air sensibles aux odeurs, ces salopes. Ça tombe bien, je suis une odeur."
                    : "Plants that want to eat me. They look sensitive to smells, the bitches. Good thing I'm a smell.";
                case "egouts_dash": return fr
                    ? "Un rat blindé en boîtes de conserve. De face, mon rot rebondit sur sa ferraille, le salaud. Il doit bien avoir un côté mou, ce con."
                    : "A rat armored in tin cans. From the front my burp bounces off its scrap, the bastard. It must have a soft side somewhere, the idiot.";
                case "decharge_blocs": return fr
                    ? "Des blocs qui pèsent une tonne, et du vert qui brille au sol. Quelqu'un a pensé à un truc tordu ici aussi."
                    : "Blocks that weigh a ton, and green glowing on the floor. Someone thought up something twisted here too.";
                case "decharge_grappin": return fr
                    ? "Un aspirateur blindé. De face il rit, le salaud. Il se croit invincible, comme l'autre con en boîtes de conserve."
                    : "An armored vacuum. From the front it laughs, the bastard. It thinks it's invincible, like that other tin-can idiot.";
                case "station_charge": return fr
                    ? "Ça fermente là-dedans, les murs ont l'air fatigués de vivre, et mes pieds me démangent. Ça promet des dégâts magnifiques."
                    : "Something's fermenting in here, the walls look tired of living, and my feet itch. This promises magnificent damage.";
                case "entrepot_aura": return fr
                    ? "Un gardien qui renifle tout. Je suis un phare de puanteur dans ce parfum. Faut que je devienne une rumeur."
                    : "A guardian sniffing everything. I'm a stink lighthouse in this perfume. I need to become a rumor.";
                case "tour4_boss": return fr
                    ? "Le Baron Von Eau-de-Cologne. Il sent tellement bon que mes yeux pleurent. Je vais lui offrir un parfum maison."
                    : "Baron Von Eau-de-Cologne. He smells so good my eyes water. I'll offer him a homemade perfume.";
                case "fromagerie_boss": return fr
                    ? "L'Aspirateur Géant en personne. Il aspire tout ce qui traîne, ce con, même l'air a peur de lui. Et ce moteur qui fume quand il force trop... Les meules de cette salle ont l'air de tenir bon, elles."
                    : "The Giant Vacuum in person. It sucks up everything lying around, the idiot, even the air is scared of it. And that engine smoking when it pushes too hard... The cheese wheels in this room look sturdy, at least.";
                case "egouts_boss": return fr
                    ? "Le Roi Rat-Gouttière en personne. Il est gros comme trois rats collés, et il charge comme un con quand il s'énerve. Votre Majesté pue."
                    : "The Gutter Rat King himself. He is as big as three rats glued together, and he charges like an idiot when he gets mad. Your Majesty stinks.";
                case "decharge_boss": return fr
                    ? "Un écraseur qui attire la ferraille... et moi avec, on dirait. Sa plaque frontale sonne creux, par contre. Tout ce métal pour cacher un moteur qui tousse."
                    : "A crusher that pulls scrap metal... and me with it, apparently. Its front plate sounds hollow, though. All that metal hiding a coughing engine.";
                case "station_boss": return fr
                    ? "Du savon vivant qui crache et qui glisse partout. Elle se cogne dans tout, la conne. Le savon, ça finit toujours par se dissoudre, non ?"
                    : "Living soap that spits and slides everywhere. It bumps into everything, the idiot. Soap always ends up dissolving, right?";
                case "entrepot_boss": return fr
                    ? "Elle danse, elle vaporise, elle se recoiffe entre deux saloperies. Vaniteuse jusqu'au bout des ongles, et son parfum me brûle les yeux."
                    : "She dances, she sprays, she fixes her hair between two nasty tricks. Vain to her fingertips, and her perfume burns my eyes.";
                default: return null;
            }
        }

        /// <summary>Pensées d'interaction : levier/vanne grippés, bloc
        /// lourd sans gants, fromage mangé, Rat Alpha sonné.</summary>
        public static string InteractionThought(string key)
        {
            bool fr = CurrentLanguage == Language.French;
            switch (key)
            {
                case "levier-grippe": return fr
                    ? "Grippé dans la crasse, le salaud. Mes mains glissent comme sur du savon. Il me manque quelque chose aux mains, c'est sûr."
                    : "Stuck in filth, the bastard. My hands slide like on soap. I'm missing something on my hands, that's for sure.";
                case "vanne-grippee": return fr
                    ? "Soudée par la crasse, cette salope. À mains nues, je vais y laisser la peau."
                    : "Welded shut by filth, the bitch. Bare-handed, I'll leave my skin on it.";
                case "bloc-lourd": return fr
                    ? "Bordel, ce bloc bouge pas d'un poil à mains nues. Je pousse dans le vide comme un con."
                    : "Damn, this block won't budge bare-handed. I'm pushing air like an idiot.";
                case "fromage-mange": return fr
                    ? "Putain, ce fromage me remonte dans la gorge... C'est quoi ce bruit de moteur ? Ça vient du hall, on dirait. Je sens que je vais roter sur quelqu'un."
                    : "Damn, that cheese is coming back up my throat... What's that engine noise? Sounds like it's coming from the hall. I feel a burp coming for someone.";
                case "alpha-sonne": return fr
                    ? "HA ! Dans les dents, sale rat ! Ça te calme, hein ? Encore un peu et tu finis en tapis de cave."
                    : "HA! Right in the teeth, filthy rat! That calms you down, huh? A bit more and you're a cellar rug.";
                case "alpha-vaincu": return fr
                    ? "Crevé, le roi des rats de cave. Et il laisse des gants. Enfin, je vais pouvoir toucher à tout ce qui est grippé."
                    : "Dead, the cellar rat king. And he leaves gloves. Finally, I can touch everything that's stuck.";
                case "grille-verrouillee": return fr
                    ? "Verrouillée, la salope. Les clés, ça se trouve dans les coffres et les endroits qui puent. Mon domaine."
                    : "Locked, the bitch. Keys hide in chests and places that stink. My domain.";
                default: return null;
            }
        }

        public static void ToggleLanguage()
        {
            CurrentLanguage = CurrentLanguage == Language.French ? Language.English : Language.French;
        }
    }
}
