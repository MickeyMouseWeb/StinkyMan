using System.Collections.Generic;
using StinkyMan.Core;
using StinkyMan.Entities;

namespace StinkyMan.UI
{
    /// <summary>Dialogues des PNJ, avec l'avancement des quêtes et beaucoup de mauvaise foi.</summary>
    public static class NpcDialogues
    {
        public static List<(string, string)> For(Npc npc, Player player)
        {
            bool fr = GameText.CurrentLanguage == Language.French;
            var lines = new List<(string, string)>();
            string S = GameText.StinkyManName;

            switch (npc.Id)
            {
                case "marchand":
                    if (Quests.MainStage <= 2)
                    {
                        Quests.MainStage = 3;
                        lines.Add((npc.Name, fr ? "ARGH. Mais c'est quoi cette horreur ?! Laisse-moi mourir dans une fosse septique, ça sentira meilleur !"
                                                 : "ARGH. What is that horror?! Let me die in a septic tank, it will smell better!"));
                        lines.Add((S, fr ? "Bonjour à toi aussi. Je cherche du travail. Ou à manger. Ou un bain, mais faut pas exagérer."
                                          : "Hello to you too. Looking for work. Or food. Or a bath, but let's not exaggerate."));
                        lines.Add((npc.Name, fr ? "Écoute, déchet ambulant : la décharge à l'ouest grouille de mouches grosses comme des poulets. Tue-m'en 6, je te paie 20 capsules. Et reste loin de ma boutique."
                                                 : "Listen, walking garbage: the dump west swarms with chicken-sized flies. Kill 6, I pay 20 caps. And stay away from my shop."));
                        lines.Add((S, fr ? "Des mouches. Mes fans. Ça va me briser le coeur. D'accord."
                                          : "Flies. My fans. This will break my heart. Deal."));
                    }
                    else if (Quests.MainStage == 3)
                    {
                        lines.Add((npc.Name, fr ? $"Alors, ces mouches ? {Quests.FliesKilled} sur {Quests.FliesGoal}. Elles ont mangé mon neveu, tu sais."
                                                 : $"So, those flies? {Quests.FliesKilled} of {Quests.FliesGoal}. They ate my nephew, you know."));
                        lines.Add((S, fr ? "Ton neveu devait sentir bon. Erreur fatale."
                                          : "Your nephew must have smelled nice. Fatal mistake."));
                    }
                    else if (Quests.MainStage == 4
                        || (Quests.MainStage == 3
                            && Quests.FliesKilled >= Quests.FliesGoal))
                    {
                        Quests.MainStage = 5;
                        player.Capsules += 20;
                        lines.Add((npc.Name, fr ? "Incroyable ! Tu les as eues ! Voici tes 20 capsules. Et... un conseil : un certain CleanMan pose des questions sur toi."
                                                 : "Incredible! You got them! Here are your 20 caps. And... a warning: a certain CleanMan is asking about you."));
                        lines.Add((npc.Name, fr ? "Et pendant que tu y étais, la fosse septique du village a débordé ! Ça pue jusqu'ici. Enfin... plus que d'habitude. Va voir au sud, déchet héroïque."
                                                 : "And while you were at it, the village septic tank overflowed! It stinks all the way here. Well... more than usual. Check the south, heroic garbage."));
                        lines.Add((S, fr ? "Qu'il vienne. J'ai mangé son fromage, je peux manger son ego."
                                          : "Let him come. I ate his cheese, I can eat his ego."));
                    }
                    else if (Quests.MainStage >= 5 && Quests.MainStage < 20)
                    {
                        lines.Add((npc.Name, fr ? "La fosse déborde au sud du village, et un escalier est apparu dans la crasse. C'est ton genre de paradis, non ? Descends et règle ça."
                                                 : "The tank is overflowing south of the village, and stairs appeared in the filth. Your kind of paradise, right? Go down and fix it."));
                        lines.Add((S, fr ? "Un escalier dans une fosse septique. Enfin un architecte qui me comprend."
                                          : "Stairs in a septic tank. Finally an architect who gets me."));
                    }
                    else
                    {
                        lines.Add((npc.Name, fr ? "Te revoilà, catastrophe ambulante. Achète quelque chose et dégage, tu fais fuir les mouches. Et les clients. Surtout les clients."
                                                 : "You again, walking catastrophe. Buy something and get lost, you scare the flies. And the customers. Mostly the customers."));
                    }
                    break;

                case "margot":
                    if (Quests.OldLadyStage == 0)
                    {
                        Quests.OldLadyStage = 1;
                        lines.Add((npc.Name, fr ? "Pouah ! Tu sens le cimetière un jour de pluie. Mon défunt mari sentait pareil. C'est pour ça qu'il est défunt."
                                                 : "Ugh! You smell like a cemetery on a rainy day. My late husband smelled the same. That's why he's late."));
                        lines.Add((S, fr ? "Merci ? Il est mort de quoi, votre mari ?"
                                          : "Thanks? What did your husband die of?"));
                        lines.Add((npc.Name, fr ? "De moi. Écoute, rapporte-moi 5 capsules et je te donne mes canettes de soda. À mon âge, roter c'est un sport extrême."
                                                 : "Of me. Listen, bring me 5 caps and I'll give you my soda cans. At my age, burping is an extreme sport."));
                    }
                    else if (Quests.OldLadyStage == 1 && player.Capsules >= 5)
                    {
                        Quests.OldLadyStage = 2;
                        player.Capsules -= 5;
                        player.Sodas += 3;
                        lines.Add((npc.Name, fr ? "Voilà 3 canettes, mon petit cadavre ambulant. Bois-les loin de moi, je tiens à mes sourcils."
                                                 : "Here are 3 cans, my little walking corpse. Drink them far from me, I like my eyebrows."));
                    }
                    else if (Quests.OldLadyStage == 1)
                    {
                        lines.Add((npc.Name, fr ? "5 capsules, mon chou. Les rats de la route en ont plein les poches. Enfin, ils n'ont pas de poches. Tu vois l'idée."
                                                 : "5 caps, sweetie. The road rats are loaded. Well, they have no pockets. You get the idea."));
                    }
                    else
                    {
                        lines.Add((npc.Name, fr ? "Tu sens toujours aussi bon. Enfin, façon de parler."
                                                 : "You still smell lovely. Figure of speech."));
                    }
                    break;

                case "fermier":
                    if (Quests.MainStage >= 5 && Quests.MainStage < 27)
                    {
                        lines.Add((npc.Name, fr ? "La fosse septique déborde et mes cochons nagent dedans ! Descends par l'escalier au sud, tas de fumier, et trouve ce qui bouche !"
                                                 : "The septic tank is overflowing and my pigs are swimming in it! Go down the stairs to the south, dung heap, and find the clog!"));
                        lines.Add((S, fr ? "Vos cochons ont enfin une piscine. Je vais voir ce qui coince en bas."
                                          : "Your pigs finally have a pool. I'll see what's stuck down there."));
                        break;
                    }
                    lines.Add((npc.Name, fr ? "Hé ! C'est toi, l'horreur qui pue ? Mes cochons se sont enfuis en te sentant. MES COCHONS."
                                             : "Hey! You're the stinking horror? My pigs ran away when they smelled you. MY PIGS."));
                    lines.Add((S, fr ? "Enfin la célébrité. Je signerai des autographes sur vos murs. À l'odeur."
                                      : "Fame at last. I'll sign autographs on your walls. By smell."));
                    break;

                case "concierge":
                    if (Quests.MainStage >= 46)
                    {
                        lines.Add((npc.Name, fr ? "PurifyCorp a fermé ! Mes caméras sentent le fromage et je... je m'y habitue, horreur."
                                                 : "PurifyCorp shut down! My cameras smell of cheese and I... I'm getting used to it, horror."));
                    }
                    else if (player.HasAura)
                    {
                        lines.Add((npc.Name, fr ? "Tu sens la benne à ordures concentrée. Les caméras ne voient plus rien, et moi je vois double. Dégage, parfum ambulant."
                                                 : "You smell like concentrated dumpster. The cameras see nothing, and I see double. Begone, walking perfume."));
                        lines.Add((S, fr ? "C'est mon Aura Camouflage. Le luxe, version poubelle."
                                          : "That's my Camouflage Aura. Luxury, dumpster edition."));
                    }
                    else
                    {
                        lines.Add((npc.Name, fr ? "HALTE ! Caméras à détection d'odeur partout, tas de fumier. Reste près des bennes, elles te cachent. Et rote sur les caméras pour les brouiller."
                                                 : "STOP! Smell-detection cameras everywhere, dung heap. Stay near dumpsters, they hide you. And burp on cameras to jam them."));
                        lines.Add((S, fr ? "Une concierge qui aide un déchet. Le centre-ville a changé."
                                          : "A concierge helping garbage. Downtown has changed."));
                        lines.Add((npc.Name, fr ? "Je déteste PurifyCorp plus que ton odeur. De peu. L'entrepôt est à l'est, et ParfumGirl y garde quelque chose qui pue... enfin, qui sent bon."
                                                 : "I hate PurifyCorp more than your smell. Barely. The warehouse is east, and ParfumGirl guards something there."));
                    }
                    break;

                case "vendeuse":
                    if (Quests.MainStage >= 46)
                    {
                        lines.Add((npc.Name, fr ? "Je vends maintenant du parfum au fromage affiné. C'est toi qui as lancé la mode, mon petit puant célèbre."
                                                 : "I now sell aged-cheese perfume. You started the trend, my famous little stinker."));
                    }
                    else
                    {
                        lines.Add((npc.Name, fr ? "Parfum n°5, détergent n°9, javel premium... Toi, il te faudrait la gamme industrielle, catastrophe olfactive."
                                                 : "Perfume No.5, detergent No.9, premium bleach... You would need the industrial range, olfactory disaster."));
                        lines.Add((S, fr ? "Je suis déjà un parfum. Édition limitée, non testée sur les humains."
                                          : "I am already a perfume. Limited edition, not tested on humans."));
                        lines.Add((npc.Name, fr ? "La Tour PurifyCorp, à l'est de l'entrepôt, ne s'ouvre qu'avec le badge de ParfumGirl. Bonne chance, tu vas en avoir besoin. Et un masque."
                                                 : "The PurifyCorp Tower, east of the warehouse, only opens with ParfumGirl's badge. Good luck, and a mask."));
                    }
                    break;

                case "gedeon":
                    lines.Add((npc.Name, fr ? "Gédéon, chiffonnier. Tu sens comme mon meilleur tas. La Grande Décharge est à l'est, mais leurs aspirateurs MK-II ont des coques blindées, mon petit puant."
                                             : "Gedeon, ragpicker. You smell like my best pile. The Great Dump is east, but their MK-II vacuums have armored shells."));
                    lines.Add((S, fr ? "Blindées contre mon rot ? On verra qui rouille en premier."
                                      : "Armored against my burp? We'll see who rusts first."));
                    lines.Add((npc.Name, fr ? "Cherche les poteaux pourris et les blocs métal. Et si tu trouves une liane de moisissure... accroche-toi."
                                             : "Look for rotten posts and metal blocks. And if you find a mold vine... hold on."));
                    break;

                case "savant":
                    if (Quests.MainStage >= 46)
                    {
                        lines.Add((npc.Name, fr ? "Le Baron est tombé ! L'équilibre odorant naturel est restauré. Mes instruments chantent, tas de fumier légendaire."
                                                 : "The Baron has fallen! The natural odor balance is restored. My instruments sing, legendary dung heap."));
                        lines.Add((S, fr ? "Je vais me reposer dans ma benne. Elle m'a manqué."
                                          : "I'll rest in my dumpster. I missed it."));
                    }
                    else if (Quests.MainStage >= 37 && Quests.MainStage < 42)
                    {
                        lines.Add((npc.Name, fr ? "Un bon de livraison PurifyCorp ! Leur entrepôt du centre-ville fabrique le parfum qui a muté le Brie. Sabote leurs cuves, mon petit puant."
                                                 : "A PurifyCorp delivery note! Their downtown warehouse makes the perfume that mutated the Brie. Sabotage their vats."));
                    }
                    else if (Quests.MainStage >= 32 && Quests.MainStage < 36)
                    {
                        lines.Add((npc.Name, fr ? "Cette étiquette ! Le Brie Gamma vient de la station d'épuration engloutie, à l'est. Leur mousse détergente y fermente encore, tas de fumier génial."
                                                 : "That label! The Gamma Brie comes from the sunken purification station, east. Their detergent foam still ferments there."));
                        lines.Add((S, fr ? "Donc mon rot a une adresse. Je vais lui rendre visite."
                                          : "So my burp has an address. I'll pay it a visit."));
                        lines.Add((npc.Name, fr ? "Méfie-toi de l'acide : les vannes baissent le niveau. Et des bottes sismiques briseraient les murs fissurés..."
                                                 : "Beware the acid: valves lower the level. And seismic boots would break cracked walls..."));
                    }
                    else
                    {
                        lines.Add((npc.Name, fr ? "Je suis le Professeur Crasse. Je mesure la puanteur. La tienne dépasse mes instruments, félicitations."
                                                 : "I am Professor Grime. I measure stink. Yours breaks my instruments, congratulations."));
                    }
                    break;

                case "forgeron":
                    if (Quests.MainStage == 27)
                    {
                        Quests.MainStage = 28;
                        if (player.PelleLevel < 1) player.PelleLevel = 1;
                        World.WorldState.OpenedGates.Add("village:barricade-nord");
                        lines.Add((npc.Name, fr ? "Le roi rat est mort ? PurifyCorp déploie des aspirateurs MK-II blindés sur la route du nord. Ton rot rebondira dessus, tas de fumier."
                                                 : "The rat king is dead? PurifyCorp deploys armored MK-II vacuums on the north road. Your burp will bounce off, dung heap."));
                        lines.Add((npc.Name, fr ? "Tiens : une pelle rouillée. Je peux la reforger ici contre des capsules. Et je dégage la barricade à l'est : direction le Hameau Féraille et la Grande Décharge."
                                                 : "Here: a rusty shovel. I can reforge it here for caps. And I'll clear the east barricade: Scrap Hamlet and the Great Dump await."));
                        lines.Add((S, fr ? "Une pelle, une route, des aspirateurs blindés. Enfin un programme qui me ressemble."
                                          : "A shovel, a road, armored vacuums. Finally a program that looks like me."));
                        break;
                    }
                    if (Quests.MainStage >= 28)
                    {
                        lines.Add((npc.Name, fr ? "La forge est chaude, mon petit puant. Pelle de chantier, pelle dorée de compost, bombes : choisis, et dégage ton odeur de mon enclume."
                                                 : "The forge is hot. Work shovel, golden compost shovel, bombs: choose, and get your smell off my anvil."));
                        break;
                    }
                    lines.Add((npc.Name, fr ? "Je forge des épées, des armures... et depuis que t'es arrivé, des pinces à nez. Devine pourquoi, tas de fumier."
                                             : "I forge swords, armor... and since you arrived, nose plugs. Guess why, dung heap."));
                    lines.Add((S, fr ? "Le progrès. Je suis un moteur économique."
                                      : "Progress. I'm an economic engine."));
                    break;
            }
            return lines;
        }
    }
}
