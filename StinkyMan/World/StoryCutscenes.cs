using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StinkyMan.Core;
using StinkyMan.Entities;
using StinkyMan.UI;

namespace StinkyMan.World
{
    /// <summary>
    /// Catalogue des cinématiques d'histoire (voir StoryCutscene pour
    /// le moteur et les garanties). Ordre = priorité quand plusieurs
    /// déclencheurs sont vrais la même frame (ex. CleanMan qui attend
    /// au village avant la première rencontre d'un PNJ de la place).
    ///
    /// Écriture : PNJ insultants, ton rude et cru, humour noir.
    /// Pensées d'après-scène = indices indirects seulement, jamais la
    /// solution, jamais de touche ni de nombre (règle Michael).
    /// Rien n'est nommé avant d'être rencontré : chaque déclencheur
    /// est géographique (salle/proximité) ou postérieur à l'événement.
    /// </summary>
    public static class StoryCutscenes
    {
        private static List<StoryCutsceneDef> cached;
        private static Language cachedLanguage;

        public static List<StoryCutsceneDef> Catalog()
        {
            if (cached != null && cachedLanguage == GameText.CurrentLanguage)
                return cached;
            cachedLanguage = GameText.CurrentLanguage;
            cached = Build();
            return cached;
        }

        private static bool Fr => GameText.CurrentLanguage == Language.French;
        private static string L(string fr, string en) => Fr ? fr : en;
        private static string S => GameText.StinkyManName;
        private static string C => GameText.CleanManName;
        private static (string, string) D(string speaker, string fr, string en) =>
            (speaker, L(fr, en));

        private static bool Near(Room room, Player player, string npcId)
        {
            var npc = room.Npcs.Find(n => n.Id == npcId);
            return npc != null &&
                Vector2.Distance(player.Position, npc.Position) < 115f;
        }

        /// <summary>Avant-boss : dans l'arène, boss vivant et présent.
        /// Le combat ne commence qu'après la scène (ennemis gelés).</summary>
        private static bool BossBefore(Room room, string roomId, string defeatedId) =>
            room.Id == roomId &&
            !WorldState.DefeatedEnemies.Contains(defeatedId) &&
            room.Enemies.Exists(e => e.IsActive && e.WorldId == defeatedId);

        /// <summary>Après-boss : dès la chute du boss, dans l'arène.
        /// Les invocations restantes sont gelées pendant la scène et
        /// reprennent après : la scène ne rend jamais le combat pire,
        /// elle donne juste le temps de respirer (et de skipper).</summary>
        private static bool BossAfter(Room room, string roomId, string defeatedId) =>
            room.Id == roomId &&
            WorldState.DefeatedEnemies.Contains(defeatedId);

        /// <summary>Pouvoir obtenu : juste après la fanfare d'item
        /// (Game1 fige le jeu pendant la fanfare, la scène enchaîne).
        /// Jamais dans une arène de boss.</summary>
        private static bool PowerReady(Room room, bool owned) =>
            owned && !room.Id.Contains("_boss");

        private static List<StoryCutsceneDef> Build() => new List<StoryCutsceneDef>
        {
            // ============ ARRIVÉE AU VILLAGE (première fois) ============
            new StoryCutsceneDef
            {
                Id = "village-arrivee",
                Title = L("UN VILLAGE. DES GENS. ÇA SENT LE VIVANT.",
                          "A VILLAGE. PEOPLE. IT SMELLS ALIVE."),
                CanStart = (room, player) => room.Id == "village_0_0" &&
                    player.HasBadBreath && Quests.MainStage >= 1 && Quests.MainStage <= 2,
                Lines = new List<(string, string)>
                {
                    D(S, "Des maisons. Des gens qui marchent sans courir. Personne n'a encore vomi. C'est presque décevant.",
                         "Houses. People walking without running. Nobody has puked yet. Almost disappointing."),
                    D(S, "Ça sent le pain, la fosse septique et les secrets de famille. Mon genre de parfum, bordel.",
                         "Smells like bread, septic tank and family secrets. My kind of perfume, damn it."),
                    D(S, "J'ai toujours faim, et ici quelqu'un vend forcément de la merde comestible. Ou du travail. Les deux me vont, je suis pas fier.",
                         "Still hungry, and somebody here must sell edible crap. Or work. Both fine, I have no pride."),
                },
                Thought = L("Les gens d'ici ont l'air de me sentir arriver avant de me voir. Ça va être une belle journée de merde.",
                            "People here seem to smell me coming before seeing me. Gonna be a beautiful shitty day."),
            },

            // ============ CLEANMAN RÉCURRENT (entre les donjons) ============
            // Après les égouts : il attendait au village.
            new StoryCutsceneDef
            {
                Id = "cleanman-apres-egouts",
                Title = L("CLEANMAN N'A PAS DIGÉRÉ", "CLEANMAN HAS NOT DIGESTED IT"),
                Actor = StoryActor.CleanMan, BurpAtLine = 2,
                CanStart = (room, player) => room.Id == "village_0_0" &&
                    WorldState.DefeatedEnemies.Contains("egouts:roi"),
                Lines = new List<(string, string)>
                {
                    D(C, "TOI. Le roi rat des égouts est mort, ma fosse déborde de rats en deuil, et je sais exactement quelle ordure a fait ça.",
                         "YOU. The sewer rat king is dead, my tank overflows with grieving rats, and I know exactly which garbage did it."),
                    D(S, "Tu m'as suivi jusqu'ici pour me féliciter ? T'aurais pu envoyer une carte. Elle aurait senti meilleur que ta cape.",
                         "You followed me here to congratulate me? A card would have done. It would smell better than your cape."),
                    D(C, "Mes aspirateurs du village n'étaient que des prototypes, espèce de catastrophe ambulante. La suite va te... *BURP* ...OH MON DIEU, PAS ENCORE.",
                         "My village vacuums were only prototypes, you walking catastrophe. What comes next will... *BURP* ...OH MY GOD, NOT AGAIN."),
                    D(S, "Pardon. C'est l'émotion. Ou le fromage. Avec moi, c'est pareil.",
                         "Sorry. It's the emotion. Or the cheese. With me, same thing."),
                    D(C, "Je reviendrai avec des modèles que ton haleine ne fera pas fondre. Profite de ta crasse, déchet. Elle a une date de péremption.",
                         "I will return with models your breath cannot melt. Enjoy your filth, garbage. It has an expiry date."),
                },
                Thought = L("Il a l'air de préparer plus gros, le con en cape. Quelque part, un forgeron doit bien rigoler de tout ça.",
                            "Cape idiot looks like he is preparing something bigger. Somewhere, a smith must be laughing at all this."),
            },
            // Après la décharge : aux marais, il panique pour la station.
            new StoryCutsceneDef
            {
                Id = "cleanman-apres-decharge",
                Title = L("CLEANMAN, VERSION MARAIS", "CLEANMAN, SWAMP EDITION"),
                Actor = StoryActor.CleanMan, BurpAtLine = 3,
                CanStart = (room, player) => room.Id == "marais_0_0" &&
                    WorldState.DefeatedEnemies.Contains("decharge:compactor"),
                Lines = new List<(string, string)>
                {
                    D(C, "Le Compactor-X. Écrasé. Par un tas de fumier qui rote. Mon rapport va être un poème de honte.",
                         "The Compactor-X. Crushed. By a dung heap that burps. My report will be a poem of shame."),
                    D(S, "T'as mis des bottes pour venir me voir dans un marais ? C'est touchant. Elles sont déjà pleines de merde, au fait.",
                         "You wore boots to visit me in a swamp? Touching. They are already full of crap, by the way."),
                    D(C, "Tu as trouvé l'étiquette, n'est-ce pas ? Ne va pas à la station. Ce qui fermente là-bas n'est pas pour les... choses comme toi.",
                         "You found the label, didn't you? Do not go to the station. What ferments there is not for... things like you."),
                    D(S, "Merci du conseil. *BURP* Oups. Le marais aussi rote, on dirait. On est cousins.",
                         "Thanks for the advice. *BURP* Oops. The swamp burps too, apparently. We are cousins."),
                    D(C, "Je vais me laver. Pendant trois jours. Et quand je reviendrai, tu regretteras d'avoir un nez. Enfin, un truc qui y ressemble.",
                         "I am going to wash. For three days. And when I return, you will regret having a nose. Or whatever that is."),
                },
                Thought = L("Il a peur de ce qui fermente plus loin, le propre sur lui. Ça me donne encore plus envie d'y goûter, bordel.",
                            "Mr. Clean is scared of what ferments further on. Makes me want to taste it even more, damn it."),
            },
            // Après la station : au centre-ville, il protège son territoire.
            new StoryCutsceneDef
            {
                Id = "cleanman-apres-station",
                Title = L("CLEANMAN EN VILLE", "CLEANMAN DOWNTOWN"),
                Actor = StoryActor.CleanMan, BurpAtLine = 2,
                CanStart = (room, player) => room.Id == "ville_0_0" &&
                    WorldState.DefeatedEnemies.Contains("station:hydre"),
                Lines = new List<(string, string)>
                {
                    D(C, "L'Hydre de Mousse. Dissoute. Tu sais combien coûte une hydre de mousse, ordure ?!",
                         "The Foam Hydra. Dissolved. Do you know what a foam hydra costs, garbage?!"),
                    D(S, "Non, mais elle goûtait le détergent et les regrets. Je te ferai un prix d'ami pour la prochaine.",
                         "No, but it tasted like detergent and regrets. I will give you a friend price on the next one."),
                    D(C, "Ici, c'est MA ville. Caméras d'odeur, concierge, parfum partout. Tu ne passeras pas inaperçu, tas de... *BURP* ...JE VAIS VOMIR SUR TES CHAUSSURES.",
                         "This is MY city. Smell cameras, a concierge, perfume everywhere. You will not go unnoticed, you heap of... *BURP* ...I WILL PUKE ON YOUR SHOES."),
                    D(S, "J'ai pas de chaussures. C'est ça, le luxe : rien à salir.",
                         "I have no shoes. That is luxury: nothing to dirty."),
                    D(C, "L'entrepôt est gardé par quelqu'un qui sent BON, elle. Tu vas détester. Enfin, j'espère. Sinon je démissionne.",
                         "The warehouse is guarded by someone who smells GOOD. You will hate it. I hope. Otherwise I quit."),
                },
                Thought = L("Des caméras qui reniflent, une ville qui se parfume... je vais devoir puer plus discrètement, quelle honte.",
                            "Cameras that sniff, a city wearing perfume... I will have to stink more discreetly, what a shame."),
            },
            // Après l'entrepôt : place stérilisée, il fuit vers la Tour.
            new StoryCutsceneDef
            {
                Id = "cleanman-apres-entrepot",
                Title = L("CLEANMAN PERD LES PÉDALES", "CLEANMAN LOSES IT"),
                Actor = StoryActor.CleanMan, BurpAtLine = 3,
                CanStart = (room, player) => room.Id == "ville_2_0" &&
                    WorldState.DefeatedEnemies.Contains("entrepot:parfumgirl"),
                Lines = new List<(string, string)>
                {
                    D(C, "ParfumGirl. Vaincue. Son escadron sent le fromage affiné maintenant. TU AS RUINÉ UNE MARQUE, DÉCHET.",
                         "ParfumGirl. Beaten. Her squadron smells like aged cheese now. YOU RUINED A BRAND, GARBAGE."),
                    D(S, "Elle m'a offert son badge en partant. Enfin, je l'ai pris. C'est presque un cadeau.",
                         "She gave me her badge on the way out. Well, I took it. Almost a gift."),
                    D(C, "Ne monte pas à la Tour. Le patron déteste les odeurs, les rats, et surtout les... toi. Il te fera stériliser l'âme.",
                         "Do not climb the Tower. The boss hates smells, rats, and above all... you. He will sterilize your soul."),
                    D(S, "Mon âme sent déjà la benne un jour de canicule. *BURP* Tiens, un avant-goût pour ton patron.",
                         "My soul already smells like a dumpster in a heatwave. *BURP* Here, a preview for your boss."),
                    D(C, "Je ne te connais pas. Je ne t'ai jamais vu. Si on demande, je suis en vacances. Loin. Dans un bain de javel.",
                         "I do not know you. I never saw you. If anyone asks, I am on vacation. Far away. In a bleach bath."),
                },
                Thought = L("Le patron de la Tour a l'air d'être un vrai con de propre. Ça me démange de lui serrer la main. Avec les pieds.",
                            "The Tower boss sounds like a real clean freak bastard. I itch to shake his hand. With my feet."),
            },
            // Avant la Tour : sur le parvis, dernière menace.
            new StoryCutsceneDef
            {
                Id = "cleanman-avant-tour",
                Title = L("DERNIER AVERTISSEMENT", "FINAL WARNING"),
                Actor = StoryActor.CleanMan, BurpAtLine = 2,
                CanStart = (room, player) => room.Id == "tour_0_0" &&
                    Quests.MainStage >= 41,
                Lines = new List<(string, string)>
                {
                    D(C, "Stop. Dernière chance, ordure légendaire. Le Baron Von Eau-de-Cologne t'attend là-haut, et il ne rote jamais. JAMAIS.",
                         "Stop. Last chance, legendary garbage. Baron Von Eau-de-Cologne waits up there, and he never burps. NEVER."),
                    D(S, "Un mec qui rote jamais ? Il doit être plein de gaz jusqu'aux oreilles. Ça va péter tout seul, ton baron.",
                         "A guy who never burps? He must be full of gas to his ears. Your baron will pop on his own."),
                    D(C, "Il a des drones, des gardes, et un parfum qui tue les mouches à dix mètres. Tes mouches, déchet. *BURP* ...JE HAIS CE SON.",
                         "He has drones, guards, and a perfume that kills flies at ten meters. YOUR flies, garbage. *BURP* ...I HATE THAT SOUND."),
                    D(S, "Mes mouches meurent en héros, alors. Et moi je monte. Prépare un bain, CleanMan. Pour toi, après.",
                         "Then my flies die as heroes. And I climb. Prepare a bath, CleanMan. For you, after."),
                    D(C, "Je vais regarder de loin. Très loin. Avec un masque. Deux masques. Bonne chance, catastrophe. Je ne l'ai pas dit.",
                         "I will watch from afar. Very far. With a mask. Two masks. Good luck, catastrophe. I did not say that."),
                },
                Thought = L("Il a presque l'air de m'aimer, le con. Ça sent la fin de quelque chose, là-haut. Ou le début d'une grosse merde.",
                            "He almost sounds fond of me, the bastard. Smells like the end of something up there. Or the start of big trouble."),
            },

            // ============ RENCONTRES PNJ (première fois, proximité) ============
            // La scène joue l'approche et les insultes ; le dialogue de
            // quête suit avec [E] (NpcDialogues, inchangé).
            new StoryCutsceneDef
            {
                Id = "rencontre-gaspard",
                Title = L("GASPARD, MARCHAND MALGRÉ LUI", "GASPARD, RELUCTANT MERCHANT"),
                Actor = StoryActor.Npc, NpcId = "marchand",
                CanStart = (room, player) => player.HasBadBreath &&
                    Quests.MainStage <= 4 && Near(room, player, "marchand"),
                Lines = new List<(string, string)>
                {
                    D("GASPARD", "STOP. Reste là. Non, plus loin. Encore. Voilà. Maintenant je peux respirer sans mourir.",
                                 "STOP. Stay there. No, further. More. There. Now I can breathe without dying."),
                    D(S, "Bonjour. Bel étal. Ça sent la capsule, le vieux fromage et l'arnaque honnête.",
                         "Hello. Nice stall. Smells like caps, old cheese and honest scams."),
                    D("GASPARD", "C'est toi, le truc qui a fait fuir les aspirateurs de l'usine ? On parle de toi jusqu'au marché, déchet ambulant.",
                                 "You are the thing that scared off the factory vacuums? They talk about you at the market, walking garbage."),
                    D(S, "La célébrité a une odeur. La mienne. Parle-moi travail, Gaspard, j'ai l'estomac qui signe des pétitions.",
                         "Fame has a smell. Mine. Talk work to me, Gaspard, my stomach is signing petitions."),
                },
                Thought = L("Il a l'air d'avoir un problème de bestioles, ce marchand. Et moi j'ai un problème de faim. Ça peut s'arranger.",
                            "This merchant looks like he has a critter problem. And I have a hunger problem. That can work out."),
            },
            new StoryCutsceneDef
            {
                Id = "rencontre-margot",
                Title = L("MARGOT, 90 ANS DE MAUVAISE FOI", "MARGOT, 90 YEARS OF BAD FAITH"),
                Actor = StoryActor.Npc, NpcId = "margot",
                CanStart = (room, player) => player.HasBadBreath &&
                    Quests.OldLadyStage == 0 && Near(room, player, "margot"),
                Lines = new List<(string, string)>
                {
                    D("MARGOT", "Approche, mon petit cadavre. À mon âge, j'ai tout senti : la guerre, les maris, les fosses. Toi, tu es un événement.",
                                "Come closer, my little corpse. At my age I have smelled everything: war, husbands, septic tanks. You are an event."),
                    D(S, "Madame. Vous sentez la soupe, la canne et les secrets. J'aime bien.",
                         "Madam. You smell like soup, cane and secrets. I like it."),
                    D("MARGOT", "Flatteur. Mon défunt mari disait pareil avant de... enfin. Il est défunt, c'est tout ce que tu dois savoir.",
                                "Flatterer. My late husband said the same before he... well. He is late, that is all you need to know."),
                    D(S, "Je vais éviter de poser des questions. C'est comme ça qu'on survit aux vieilles dames, paraît-il.",
                         "I will avoid questions. That is how you survive old ladies, apparently."),
                },
                Thought = L("Elle a l'air de collectionner les trucs qui pétillent, la vieille. Et les maris défunts. Prudence, bordel.",
                            "The old lady looks like she collects fizzy things. And late husbands. Careful, damn it."),
            },
            new StoryCutsceneDef
            {
                Id = "rencontre-pierre",
                Title = L("PIERRE ET SES COCHONS", "PIERRE AND HIS PIGS"),
                Actor = StoryActor.Npc, NpcId = "fermier",
                CanStart = (room, player) => player.HasBadBreath &&
                    Near(room, player, "fermier"),
                Lines = new List<(string, string)>
                {
                    D("PIERRE", "Hé ! Toi ! Mes cochons ont senti un truc bizarre et ils regardent vers le village depuis ce matin !",
                                "Hey! You! My pigs smelled something weird and have been staring at the village all morning!"),
                    D(S, "Ils ont bon goût. Ou ils ont peur. Avec moi, la frontière est mince.",
                         "They have good taste. Or they are scared. With me, the line is thin."),
                    D("PIERRE", "Un cochon qui a peur, ça ne mange plus. Un cochon qui t'admire non plus. Dans les deux cas, je perds de l'argent, tas de fumier.",
                                "A scared pig stops eating. A pig that admires you too. Either way I lose money, dung heap."),
                    D(S, "Dis-leur que je suis un cochon honoraire. Ça va les calmer. Ou les rendre jaloux.",
                         "Tell them I am an honorary pig. That will calm them. Or make them jealous."),
                },
                Thought = L("Ses cochons et moi, on se comprend. Il doit y avoir une histoire de fosse là-dessous, ça sent trop fort pour être normal. Enfin, pour eux.",
                            "His pigs and I understand each other. There must be a septic story under this, it smells too strong to be normal. For them, I mean."),
            },
            // Bruno, avant la pelle : première rencontre à la forge.
            new StoryCutsceneDef
            {
                Id = "rencontre-bruno",
                Title = L("BRUNO, FORGERON ET PINCE-NEZ", "BRUNO, SMITH AND NOSE PLUGS"),
                Actor = StoryActor.Npc, NpcId = "forgeron",
                CanStart = (room, player) => player.HasBadBreath &&
                    Quests.MainStage < 27 && Near(room, player, "forgeron"),
                Lines = new List<(string, string)>
                {
                    D("BRUNO", "Entre pas dans la forge, tas de fumier. La dernière fois qu'un truc a senti comme toi, c'était un cheval mort. En été.",
                               "Do not enter the forge, dung heap. Last time something smelled like you, it was a dead horse. In summer."),
                    D(S, "Je prends ça pour un compliment de forgeron. Ça sent le fer chaud et les bras qui cassent des trucs, ici.",
                         "I take that as a smith compliment. Smells like hot iron and arms that break things in here."),
                    D("BRUNO", "Je forge des épées, des armures, et depuis ce matin, des pinces à nez en série. Devine pourquoi.",
                               "I forge swords, armor, and since this morning, nose plugs in bulk. Guess why."),
                    D(S, "Le progrès, Bruno. Je suis un moteur économique qui pue.",
                         "Progress, Bruno. I am a stinking economic engine."),
                },
                Thought = L("Un forgeron, ça sert toujours quand le monde commence à blinder ses aspirateurs. Je garde l'odeur de sa forge en tête.",
                            "A smith is always useful when the world starts armoring its vacuums. I keep his forge smell in mind."),
            },
            // Bruno à l'étape 27 : il a quelque chose pour StinkyMan
            // (la pelle et la barricade restent dans le dialogue [E]).
            new StoryCutsceneDef
            {
                Id = "bruno-pelle",
                Title = L("BRUNO A UN TRUC POUR TOI", "BRUNO HAS SOMETHING FOR YOU"),
                Actor = StoryActor.Npc, NpcId = "forgeron",
                CanStart = (room, player) => Quests.MainStage == 27 &&
                    Near(room, player, "forgeron"),
                Lines = new List<(string, string)>
                {
                    D("BRUNO", "Te voilà, héros des égouts. Le roi rat est mort et tout le village sent... pareil, en fait. Mais toi, t'as changé.",
                               "There you are, sewer hero. The rat king is dead and the whole village smells... the same, actually. But you changed."),
                    D(S, "Je sens plus fort ? C'est le régime fosse septique. Ça muscle l'odeur.",
                         "Do I smell stronger? Septic tank diet. Builds odor muscle."),
                    D("BRUNO", "PurifyCorp déploie des aspirateurs blindés sur la route du nord, tas de fumier. Ton rot va rebondir dessus comme sur une enclume.",
                               "PurifyCorp deploys armored vacuums on the north road, dung heap. Your burp will bounce off like on an anvil."),
                    D(S, "Alors il me faut un truc qui cogne. T'as l'air d'avoir exactement ça sous le tablier, Bruno.",
                         "Then I need something that hits. You look like you have exactly that under your apron, Bruno."),
                    D("BRUNO", "Approche et parle-moi pour de vrai. Et respire par la bouche, je tiens à mes sourcils.",
                               "Come here and talk to me properly. And breathe through your mouth, I like my eyebrows."),
                },
                Thought = L("Des aspirateurs blindés, bordel. Il va falloir cogner plus fort que roter, pour une fois.",
                            "Armored vacuums, damn it. I will have to hit harder than I burp, for once."),
            },
            new StoryCutsceneDef
            {
                Id = "rencontre-gedeon",
                Title = L("GÉDÉON, CHIFFONNIER PHILOSOPHE", "GEDEON, PHILOSOPHER RAGPICKER"),
                Actor = StoryActor.Npc, NpcId = "gedeon",
                CanStart = (room, player) => Quests.MainStage >= 27 &&
                    Near(room, player, "gedeon"),
                Lines = new List<(string, string)>
                {
                    D("GEDEON", "Assieds-toi sur mon tas, petit puant. Ici, on juge les gens à leur odeur, et toi, tu es de la noblesse.",
                                "Sit on my pile, little stinker. Here we judge people by smell, and you are nobility."),
                    D(S, "Enfin un endroit civilisé. Ça sent la ferraille, les vieilles chaussettes et la liberté.",
                         "Finally a civilized place. Smells like scrap, old socks and freedom."),
                    D("GEDEON", "La Grande Décharge est à l'est, mais leurs aspirateurs blindés gardent tout. Même les mouches ont peur, et les mouches n'ont peur de rien.",
                                "The Great Dump is east, but their armored vacuums guard everything. Even the flies are scared, and flies fear nothing."),
                    D(S, "Les mouches ont peur ? Alors c'est sérieux. Ou elles font semblant pour me faire plaisir.",
                         "Flies are scared? Then it is serious. Or they pretend to please me."),
                },
                Thought = L("Un chiffonnier qui connaît les tas et les poteaux pourris... il doit savoir des trucs que les propres ignorent.",
                            "A ragpicker who knows piles and rotten posts... he must know things clean people ignore."),
            },
            new StoryCutsceneDef
            {
                Id = "rencontre-crasse",
                Title = L("PROFESSEUR CRASSE MESURE", "PROFESSOR GRIME MEASURES"),
                Actor = StoryActor.Npc, NpcId = "savant",
                CanStart = (room, player) => player.HasBadBreath &&
                    Near(room, player, "savant"),
                Lines = new List<(string, string)>
                {
                    D("PROFESSEUR CRASSE", "Ne bouge pas. Ne respire pas. Enfin si, respire, c'est pour la science. Mes instruments viennent de pleurer de joie.",
                                           "Do not move. Do not breathe. Actually breathe, it is for science. My instruments just cried with joy."),
                    D(S, "Professeur. Vous sentez la moisissure, les livres mouillés et les expériences qui ont mal tourné. On est cousins ?",
                         "Professor. You smell like mold, wet books and experiments gone wrong. Are we cousins?"),
                    D("PROFESSEUR CRASSE", "Je mesure la puanteur depuis quarante ans, tas de fumier magnifique. La tienne dépasse mes échelles. C'est de l'art, pas de l'odeur.",
                                           "I have measured stink for forty years, magnificent dung heap. Yours breaks my scales. That is art, not smell."),
                    D(S, "Enfin quelqu'un qui comprend. Les autres vomissent, vous, vous prenez des notes.",
                         "Finally someone who understands. Others puke, you take notes."),
                },
                Thought = L("Un savant de la crasse, bordel. Si quelqu'un sait d'où vient mon fromage maudit, c'est ce vieux fou qui sent le marais.",
                            "A grime scientist, damn it. If anyone knows where my cursed cheese came from, it is this swamp-smelling old madman."),
            },
            new StoryCutsceneDef
            {
                Id = "rencontre-concierge",
                Title = L("LA CONCIERGE PROPRE", "THE CLEAN CONCIERGE"),
                Actor = StoryActor.Npc, NpcId = "concierge",
                CanStart = (room, player) => player.HasBadBreath &&
                    Near(room, player, "concierge"),
                Lines = new List<(string, string)>
                {
                    D("CONCIERGE PROPRE", "HALTE. Tu es l'odeur que mes caméras cherchent depuis ce matin, tas de fumier. Elles ont failli démissionner.",
                                          "STOP. You are the smell my cameras have hunted all morning, dung heap. They almost quit."),
                    D(S, "Madame la concierge. Vous sentez le détergent, les clés qui tintent et la haine des patrons. J'aime bien le dernier truc.",
                         "Madam concierge. You smell like detergent, jingling keys and hatred of bosses. I like that last one."),
                    D("CONCIERGE PROPRE", "PurifyCorp me paie pour renifler la place, et je déteste PurifyCorp plus que ton odeur. De peu. Très peu.",
                                          "PurifyCorp pays me to sniff this square, and I hate PurifyCorp more than your smell. Barely. Very barely."),
                    D(S, "Une alliée qui pue le propre. Le centre-ville est plein de surprises dégueulasses.",
                         "An ally who smells clean. Downtown is full of disgusting surprises."),
                },
                Thought = L("Elle connaît les caméras et les bennes de cette ville comme sa poche. Une concierge, ça voit tout et ça dit rien. Sauf à moi, apparemment.",
                            "She knows this city's cameras and dumpsters like her pocket. A concierge sees everything and says nothing. Except to me, apparently."),
            },
            new StoryCutsceneDef
            {
                Id = "rencontre-vendeuse",
                Title = L("PARFUM N°5, DÉCHET N°1", "PERFUME No.5, GARBAGE No.1"),
                Actor = StoryActor.Npc, NpcId = "vendeuse",
                CanStart = (room, player) => player.HasBadBreath &&
                    Near(room, player, "vendeuse"),
                Lines = new List<(string, string)>
                {
                    D("VENDEUSE PARFUM", "Oh. Mon. Dieu. C'est un parfum ? Un crime ? Un fromage qui a appris à marcher ?",
                                         "Oh. My. God. Is that a perfume? A crime? A cheese that learned to walk?"),
                    D(S, "Les trois. Édition limitée, non testée sur les humains. Enfin, testée, ils ont vomi.",
                         "All three. Limited edition, not tested on humans. Well, tested, they puked."),
                    D("VENDEUSE PARFUM", "Je vends du parfum n°5, du détergent n°9, de la javel premium... Toi, il te faudrait la gamme industrielle, catastrophe olfactive.",
                                         "I sell perfume No.5, detergent No.9, premium bleach... You would need the industrial range, olfactory disaster."),
                    D(S, "Garde ta javel. Si je sens bon, qui va faire fuir les aspirateurs ? C'est un service public, mon odeur.",
                         "Keep your bleach. If I smell good, who scares the vacuums? My smell is a public service."),
                },
                Thought = L("Elle connaît tous les parfums de la ville, la vendeuse. Et sûrement qui les fabrique, et où. Ça sent l'information.",
                            "The saleswoman knows every perfume in town. And surely who makes them, and where. Smells like information."),
            },

            // ============ BOSS MAJEURS : AVANT / APRÈS ============
            new StoryCutsceneDef
            {
                Id = "boss-aspirateur-avant",
                Title = L("L'ASPIRATEUR GÉANT", "THE GIANT VACUUM"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossBefore(room, "fromagerie_boss", "boss:aspirateur"),
                Lines = new List<(string, string)>
                {
                    D(S, "Bordel. Il est plus gros que ma benne, plus propre que CleanMan, et il me regarde comme un mouton de poussière.",
                         "Damn. Bigger than my dumpster, cleaner than CleanMan, and it looks at me like a dust bunny."),
                    D("ASPIRATEUR GEANT", "VRRRR. DÉCHET DÉTECTÉ. ASPIRATION IMMINENTE. VRRRR.",
                                           "VRRRR. GARBAGE DETECTED. SUCTION IMMINENT. VRRRR."),
                    D(S, "Il a l'air de forcer quand il aspire, le gros con. Tout ce qui force finit par s'essouffler. Même moi. Surtout moi.",
                         "It looks like it strains when it sucks, the big bastard. Anything that strains runs out of breath. Even me. Especially me."),
                },
                Thought = L("Rester loin de sa gueule et regarder comment il respire... enfin, comment il aspire. Ça va être sale. J'adore.",
                            "Stay away from its mouth and watch how it breathes... well, how it sucks. This will be dirty. I love it."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-aspirateur-apres",
                Title = L("ASPIRATEUR GÉANT : ÉTEINT", "GIANT VACUUM: OFF"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossAfter(room, "fromagerie_boss", "boss:aspirateur"),
                Lines = new List<(string, string)>
                {
                    D(S, "Il aspire plus rien, le monstre. Il sent le fromage brûlé et la honte de CleanMan. C'est beau.",
                         "It sucks nothing anymore, the monster. Smells like burnt cheese and CleanMan's shame. Beautiful."),
                    D(S, "J'ai faim, j'ai soif, et quelque part ici ça sent la récompense et l'air du dehors. Mon nez ne ment jamais. Enfin, il exagère.",
                         "Hungry, thirsty, and somewhere here smells like reward and outside air. My nose never lies. Well, it exaggerates."),
                },
                Thought = L("La fromagerie m'a nourri, armé et presque aspiré. Il est temps de voir ce que le monde sent dehors.",
                            "The cheese factory fed me, armed me and almost vacuumed me. Time to see what the world smells like outside."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-roi-rat-avant",
                Title = L("LE ROI RAT-GOUTTIÈRE", "THE GUTTER RAT KING"),
                CanStart = (room, player) => BossBefore(room, "egouts_boss", "egouts:roi"),
                Lines = new List<(string, string)>
                {
                    D("ROI RAT-GOUTTIERE", "Qui ose puer dans MON égout ?! Je suis le roi de la gouttière, le sultan de la vase !",
                                           "Who dares stink in MY sewer?! I am the gutter king, sultan of sludge!"),
                    D(S, "Majesté. Belle bedaine. Elle sent le vieux tuyau et les décisions regrettables.",
                         "Your Majesty. Nice belly. Smells like old pipe and regrettable decisions."),
                    D("ROI RAT-GOUTTIERE", "Ma meute va te dévorer, déchet ! Et après, on se lavera dans la fosse, comme des rois !",
                                           "My pack will devour you, garbage! And after, we shall bathe in the tank, like kings!"),
                    D(S, "Il appelle sa famille quand ça va mal, le roi. Les familles, ça se disperse quand le chef tousse. On va voir.",
                         "The king calls his family when things go bad. Families scatter when the chief coughs. We shall see."),
                },
                Thought = L("Un roi, une meute, un égout qui déborde... ça sent la bagarre de famille. Je suis presque chez moi, bordel.",
                            "A king, a pack, an overflowing sewer... smells like a family fight. I almost feel at home, damn it."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-roi-rat-apres",
                Title = L("LE ROI EST MORT, VIVE LA CRASSE", "THE KING IS DEAD, LONG LIVE FILTH"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossAfter(room, "egouts_boss", "egouts:roi"),
                Lines = new List<(string, string)>
                {
                    D(S, "Le roi rat est mort. Sa bedaine sent toujours le tuyau, mais en plus triste.",
                         "The rat king is dead. His belly still smells like pipe, but sadder."),
                    D(S, "La fosse va arrêter de déborder, les cochons de Pierre vont nager ailleurs, et moi je sens la victoire. Littéralement. Ça pique les yeux.",
                         "The tank will stop overflowing, Pierre's pigs will swim elsewhere, and I smell like victory. Literally. It stings the eyes."),
                },
                Thought = L("Quelque chose de papier traîne dans son trésor, on dirait. Les rois gardent toujours des secrets qui puent.",
                            "Something papery lies in his treasure, it seems. Kings always keep secrets that stink."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-compactor-avant",
                Title = L("L'ÉCRASEUR COMPACTOR-X", "THE COMPACTOR-X CRUSHER"),
                CanStart = (room, player) => BossBefore(room, "decharge_boss", "decharge:compactor"),
                Lines = new List<(string, string)>
                {
                    D("COMPACTOR-X", "CLANG. DÉCHET NON COMPACTÉ DÉTECTÉ. CORRECTION EN COURS. CLANG.",
                                     "CLANG. UNCOMPACTED GARBAGE DETECTED. CORRECTION IN PROGRESS. CLANG."),
                    D(S, "Il veut me mettre en cube, le salaud. J'ai déjà la forme d'un tas, ça suffit comme géométrie.",
                         "It wants to cube me, the bastard. I already have the shape of a heap, that is enough geometry."),
                    D(S, "Il a l'air lourd, lent, et plein de pièces qui grincent. Les trucs lourds, ça finit toujours par se coincer quelque part.",
                         "It looks heavy, slow, full of grinding parts. Heavy things always jam somewhere eventually."),
                },
                Thought = L("Ne pas rester sous la presse, regarder ce qui grince... mon nez dit que la ferraille a des points faibles qui sentent l'huile chaude.",
                            "Do not stay under the press, watch what grinds... my nose says scrap metal has weak points that smell like hot oil."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-compactor-apres",
                Title = L("COMPACTOR-X : COMPACTÉ", "COMPACTOR-X: COMPACTED"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossAfter(room, "decharge_boss", "decharge:compactor"),
                Lines = new List<(string, string)>
                {
                    D(S, "Écrasé par un déchet. L'ironie sent le métal chaud et le fromage. CleanMan va faire une crise.",
                         "Crushed by garbage. Irony smells like hot metal and cheese. CleanMan will have a fit."),
                    D(S, "Il y a une étiquette qui traîne dans ses débris, on dirait. Les machines gardent les secrets de leurs maîtres, ces connes.",
                         "There is a label in its debris, it seems. Machines keep their masters' secrets, the idiots."),
                },
                Thought = L("Cette étiquette sent le marais et le laboratoire. Mon fromage maudit a une adresse, et elle pue de plus en plus fort.",
                            "That label smells like swamp and laboratory. My cursed cheese has an address, and it stinks stronger and stronger."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-hydre-avant",
                Title = L("L'HYDRE DE MOUSSE DÉTERGENTE", "THE DETERGENT FOAM HYDRA"),
                Sound = StorySound.Spray,
                CanStart = (room, player) => BossBefore(room, "station_boss", "station:hydre"),
                Lines = new List<(string, string)>
                {
                    D(S, "Bordel de mousse. Elle a plusieurs têtes, elle sent le détergent, et elle me regarde comme une tache.",
                         "Foam hell. It has several heads, smells like detergent, and looks at me like a stain."),
                    D("HYDRE DE MOUSSE", "SSSS. TACHE DÉTECTÉE. LAVAGE À FROID. ESSORAGE FINAL. SSSS.",
                                          "SSSS. STAIN DETECTED. COLD WASH. FINAL SPIN. SSSS."),
                    D(S, "La mousse, ça se dissout quand on la secoue assez fort. Ou quand on la fait exploser. J'ai des idées dégueulasses.",
                         "Foam dissolves when shaken hard enough. Or blown up. I have disgusting ideas."),
                },
                Thought = L("Elle crache sa mousse comme CleanMan crache ses menaces. Quelque part, ses têtes doivent bien fatiguer.",
                            "It spits foam like CleanMan spits threats. Somewhere, its heads must get tired."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-hydre-apres",
                Title = L("L'HYDRE EST DISSOUTE", "THE HYDRA IS DISSOLVED"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossAfter(room, "station_boss", "station:hydre"),
                Lines = new List<(string, string)>
                {
                    D(S, "Dissoute. Il reste de la mousse triste et une odeur de lessive vaincue. C'est presque poétique, bordel.",
                         "Dissolved. Leftover sad foam and the smell of defeated laundry. Almost poetic, damn it."),
                    D(S, "Un papier traîne dans le trésor, on dirait. Encore un secret de propre qui va me mener quelque part de sale.",
                         "A paper lies in the treasure, it seems. Another clean secret leading me somewhere dirty."),
                },
                Thought = L("La station sent moins le détergent et plus le fromage, maintenant. Le centre-ville va adorer mon arrivée. Ou vomir. Les deux.",
                            "The station smells less like detergent and more like cheese now. Downtown will love my arrival. Or puke. Both."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-parfumgirl-avant",
                Title = L("PARFUMGIRL ET SON ESCADRON", "PARFUMGIRL AND HER SQUADRON"),
                Sound = StorySound.Spray,
                CanStart = (room, player) => BossBefore(room, "entrepot_boss", "entrepot:parfumgirl"),
                Lines = new List<(string, string)>
                {
                    D("PARFUMGIRL", "Pouah ! C'est TOI, l'odeur qui fait pleurer mes caméras ?! Tu sens le cimetière un jour de canicule !",
                                    "Ugh! YOU are the smell making my cameras cry?! You smell like a cemetery in a heatwave!"),
                    D(S, "Merci. Toi tu sens le parfum cher et les décisions de CleanMan. C'est pas un compliment.",
                         "Thanks. You smell like expensive perfume and CleanMan's decisions. Not a compliment."),
                    D("PARFUMGIRL", "Escadron Aérosol, en formation ! On va te parfumer jusqu'à ce que tu sentes la rose, ordure !",
                                    "Aerosol Squadron, formation! We will perfume you until you smell like roses, garbage!"),
                    D(S, "Elle appelle ses copines quand ça va mal, elle aussi. Les aérosols, ça se vide. Et moi, je me remplis. De fromage.",
                         "She calls her friends when things go bad too. Aerosols empty out. I fill up. With cheese."),
                },
                Thought = L("Son parfum me pique le nez, mais elle a l'air de détester mon odeur encore plus que moi la sienne. Ça peut servir, bordel.",
                            "Her perfume stings my nose, but she seems to hate my smell even more than I hate hers. That could help, damn it."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-parfumgirl-apres",
                Title = L("PARFUMGIRL SENT LE FROMAGE", "PARFUMGIRL SMELLS LIKE CHEESE"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossAfter(room, "entrepot_boss", "entrepot:parfumgirl"),
                Lines = new List<(string, string)>
                {
                    D(S, "Elle sent le fromage affiné maintenant. C'est presque une promotion, pour un parfum.",
                         "She smells like aged cheese now. Almost a promotion, for a perfume."),
                    D(S, "Son badge traîne dans le trésor, on dirait. La Tour va devoir renifler ça. J'ai hâte de voir la tête du portier.",
                         "Her badge lies in the treasure, it seems. The Tower will have to sniff that. Cannot wait to see the doorman's face."),
                },
                Thought = L("L'entrepôt sent la victoire et le parfum ruiné. Plus haut, ça sent le patron. Et les ennuis. Mes deux parfums préférés.",
                            "The warehouse smells like victory and ruined perfume. Higher up smells like the boss. And trouble. My two favorite scents."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-baron-avant",
                Title = L("LE BARON VON EAU-DE-COLOGNE", "BARON VON EAU-DE-COLOGNE"),
                Sound = StorySound.Spray,
                CanStart = (room, player) => BossBefore(room, "tour4_boss", "tour:baron"),
                Lines = new List<(string, string)>
                {
                    D("BARON VON EAU-DE-COLOGNE", "Alors c'est toi. Le déchet qui a ruiné ma fromagerie, mes égouts, ma décharge, ma station et mon entrepôt.",
                                                  "So it is you. The garbage that ruined my cheese factory, my sewers, my dump, my station and my warehouse."),
                    D(S, "Baron. Tu sens le parfum de riche et la peur de transpirer. CleanMan m'a parlé de toi. Il tremblait. C'était beau.",
                         "Baron. You smell like rich perfume and fear of sweating. CleanMan told me about you. He trembled. It was beautiful."),
                    D("BARON VON EAU-DE-COLOGNE", "Je vais te stériliser, te parfumer, et t'exposer dans mon hall comme un trophée propre !",
                                                  "I will sterilize you, perfume you, and display you in my hall as a clean trophy!"),
                    D(S, "Un trophée qui rote. *BURP* Tiens, le premier essai gratuit. Tes drones ont l'air de détester ça, au fait.",
                         "A trophy that burps. *BURP* Here, first free sample. Your drones seem to hate that, by the way."),
                },
                Thought = L("Le patron de tout ce propre, bordel. Il a l'air de tout contrôler sauf son nez. C'est là que je vis, moi : dans le nez des cons.",
                            "The boss of all this clean, damn it. He controls everything except his nose. That is where I live: in bastards' noses."),
            },
            new StoryCutsceneDef
            {
                Id = "boss-baron-apres",
                Title = L("LE BARON EST TOMBÉ", "THE BARON HAS FALLEN"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => BossAfter(room, "tour4_boss", "tour:baron"),
                Lines = new List<(string, string)>
                {
                    D(S, "Le Baron est tombé. Sa tour sent le fromage, la mousse et la liberté. PurifyCorp peut fermer boutique.",
                         "The Baron has fallen. His tower smells like cheese, foam and freedom. PurifyCorp can close shop."),
                    D(S, "Quelque part au sud, ça sent le trésor et la fin de l'histoire. Ou le début d'une sieste dans ma benne. Les deux me vont.",
                         "Somewhere south smells like treasure and the end of the story. Or the start of a nap in my dumpster. Both fine."),
                },
                Thought = L("J'ai commencé affamé dans une benne, je finis en légende qui pue. Pas mal pour un déchet, bordel.",
                            "I started hungry in a dumpster, I finish as a stinking legend. Not bad for garbage, damn it."),
            },

            // ============ POUVOIRS OBTENUS (après la fanfare) ============
            new StoryCutsceneDef
            {
                Id = "pouvoir-pet",
                Title = L("PET PROPULSIF", "PROPULSIVE FART"),
                Sound = StorySound.Fart,
                CanStart = (room, player) => PowerReady(room, player.HasDash),
                Lines = new List<(string, string)>
                {
                    D(S, "Oh. OH. Ça fermente dans mon ventre comme une bière oubliée au soleil. Je sens que je vais décoller par l'arrière.",
                         "Oh. OH. It ferments in my belly like beer forgotten in the sun. I feel like taking off backwards."),
                    D(S, "Le gardien rat gardait ça ? Un pet de guerre ? C'est le plus beau cadeau qu'on m'ait fait. Je vais pleurer. Par les fesses.",
                         "The rat guardian kept this? A war fart? Most beautiful gift ever. I will cry. Through my butt."),
                },
                Thought = L("Les fossés ont l'air moins larges, tout à coup. Et mes ennemis ont l'air plus proches. Enfin, je peux les approcher en pétant, bordel.",
                            "Ditches look narrower all of a sudden. And enemies look closer. Well, I can approach them farting, damn it."),
            },
            new StoryCutsceneDef
            {
                Id = "pouvoir-grappin",
                Title = L("GRAPPIN-LIANE DE MOISISSURE", "MOLD VINE GRAPPLE"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => PowerReady(room, player.HasGrapple),
                Lines = new List<(string, string)>
                {
                    D(S, "Une liane de moisissure qui s'accroche à tout. Elle sent le sous-bois, la cave et les mauvaises décisions. On est faits l'un pour l'autre.",
                         "A mold vine that hooks onto everything. Smells like undergrowth, cellar and bad decisions. We were made for each other."),
                    D(S, "Gédéon avait raison de sourire comme un con. Les poteaux pourris vont devenir mes meilleurs amis. Et les boucliers des autres, des souvenirs.",
                         "Gedeon was right to grin like an idiot. Rotten posts will become my best friends. And other people's shields, memories."),
                },
                Thought = L("Tout ce qui dépasse a l'air accrochable, maintenant. Poteaux, ferraille, ego des aspirateurs blindés...",
                            "Everything sticking out looks hookable now. Posts, scrap, armored vacuums' egos..."),
            },
            new StoryCutsceneDef
            {
                Id = "pouvoir-bottes",
                Title = L("BOTTES ROQUEFORT SISMIQUES", "SEISMIC ROQUEFORT BOOTS"),
                Sound = StorySound.Roar,
                CanStart = (room, player) => PowerReady(room, player.HasCharge),
                Lines = new List<(string, string)>
                {
                    D(S, "Des bottes au roquefort qui font trembler le sol. Mes pieds sentent le fromage noble et la destruction immobilière.",
                         "Roquefort boots that shake the ground. My feet smell like noble cheese and property destruction."),
                    D(S, "Je marche, ça craque. Je cours, les murs fissurés ont peur. C'est ça, être un déchet avec des chaussures de guerre.",
                         "I walk, it cracks. I run, cracked walls get scared. That is being garbage with war shoes."),
                },
                Thought = L("Les murs fissurés ont l'air nerveux, tout à coup. Et les gros blocs, moins lourds. Enfin, toujours lourds, mais nerveux aussi.",
                            "Cracked walls look nervous all of a sudden. And big blocks, less heavy. Well, still heavy, but nervous too."),
            },
            new StoryCutsceneDef
            {
                Id = "pouvoir-bombes",
                Title = L("BOMBES CAMEMBERT", "CAMEMBERT BOMBS"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => PowerReady(room, player.HasBombes),
                Lines = new List<(string, string)>
                {
                    D(S, "Des bombes au camembert. Ça sent le fromage affiné et l'explosion imminente. C'est de l'art, bordel. De l'art qui pète.",
                         "Camembert bombs. Smells like aged cheese and imminent explosion. That is art, damn it. Art that blows up."),
                    D(S, "CleanMan va faire une crise cardiaque en sentant ça. Je vais en poser une juste pour le plaisir de l'entendre crier de loin.",
                         "CleanMan will have a heart attack smelling this. I will plant one just to hear him scream from afar."),
                },
                Thought = L("Tout ce qui est fissuré a l'air de vouloir exploser, maintenant. Murs, machines, ego des boss en mousse...",
                            "Everything cracked looks like it wants to explode now. Walls, machines, foam bosses' egos..."),
            },
            new StoryCutsceneDef
            {
                Id = "pouvoir-aura",
                Title = L("AURA CAMOUFLAGE DE POUBELLE", "DUMPSTER CAMOUFLAGE AURA"),
                Sound = StorySound.Burp,
                CanStart = (room, player) => PowerReady(room, player.HasAura),
                Lines = new List<(string, string)>
                {
                    D(S, "Je pue tellement fort que les caméras ne voient plus rien. C'est officiel : mon odeur est un brouillard de guerre.",
                         "I stink so hard cameras see nothing. Official: my smell is a war fog."),
                    D(S, "La concierge va adorer. CleanMan va pleurer. Et moi, je deviens invisible en sentant plus fort. C'est la plus belle phrase de ma vie.",
                         "The concierge will love it. CleanMan will cry. And I become invisible by smelling stronger. Most beautiful sentence of my life."),
                },
                Thought = L("Puer plus fort pour disparaître... les caméras d'odeur vont avoir une très mauvaise journée, bordel.",
                            "Stink harder to disappear... smell cameras will have a very bad day, damn it."),
            },
        };

        /// <summary>
        /// Compatibilité anciennes sauvegardes (sans champ "cutscenes=") :
        /// on déduit les scènes déjà vécues de la progression, pour ne
        /// pas rejouer le passé en pleine partie. Les rencontres PNJ
        /// sans preuve de quête ne sont PAS déduites : elles joueront à
        /// la première proximité, comme prévu. Appelé par SaveGame
        /// seulement quand le champ est absent du fichier.
        /// </summary>
        public static void InferSeenFromProgress(Player player, string roomId)
        {
            var seen = WorldState.SeenCutscenes;
            int stage = Quests.MainStage;
            bool defeated(string id) => WorldState.DefeatedEnemies.Contains(id);

            // Village déjà atteint (étapes post-fromagerie)
            if (stage >= 2 && stage <= 5 || stage >= 20) seen.Add("village-arrivee");
            // Rencontres prouvées par la quête
            if (stage >= 3 && stage <= 5 || stage >= 20) seen.Add("rencontre-gaspard");
            if (Quests.OldLadyStage >= 1) seen.Add("rencontre-margot");
            if (stage >= 28) { seen.Add("rencontre-bruno"); seen.Add("bruno-pelle"); }
            // CleanMan récurrent : fenêtre déjà dépassée
            if (stage >= 28) seen.Add("cleanman-apres-egouts");
            if (stage >= 34) seen.Add("cleanman-apres-decharge");
            if (stage >= 39) seen.Add("cleanman-apres-station");
            if (stage >= 43) seen.Add("cleanman-apres-entrepot");
            if (stage >= 44) seen.Add("cleanman-avant-tour");
            // Boss : avant déduit si vaincu ; après déduit si vaincu et
            // le joueur n'est plus dans l'arène (il a tourné la page)
            foreach (var (avant, apres, bossRoom, defeatedId) in new[]
            {
                ("boss-aspirateur-avant", "boss-aspirateur-apres", "fromagerie_boss", "boss:aspirateur"),
                ("boss-roi-rat-avant", "boss-roi-rat-apres", "egouts_boss", "egouts:roi"),
                ("boss-compactor-avant", "boss-compactor-apres", "decharge_boss", "decharge:compactor"),
                ("boss-hydre-avant", "boss-hydre-apres", "station_boss", "station:hydre"),
                ("boss-parfumgirl-avant", "boss-parfumgirl-apres", "entrepot_boss", "entrepot:parfumgirl"),
                ("boss-baron-avant", "boss-baron-apres", "tour4_boss", "tour:baron"),
            })
            {
                if (!defeated(defeatedId)) continue;
                seen.Add(avant);
                if (roomId != bossRoom) seen.Add(apres);
            }
            // Pouvoirs déjà possédés
            if (player.HasDash) seen.Add("pouvoir-pet");
            if (player.HasGrapple) seen.Add("pouvoir-grappin");
            if (player.HasCharge) seen.Add("pouvoir-bottes");
            if (player.HasBombes) seen.Add("pouvoir-bombes");
            if (player.HasAura) seen.Add("pouvoir-aura");
        }
    }
}
