# FILE DE TRAVAIL AUTONOME — StinkyMan
# Michael a souvent autre chose à faire. Ce fichier dit ce que Muse
# peut avancer seul, et ce qui exige son accord. Règles : REGLES.md.
# Porte de livraison obligatoire avant de lui montrer quoi que ce soit :
#   python3 ~/workspace/stinkyman/tests/porte_livraison.py --compile

## Peut avancer SANS Michael
- Corrections de bogues (logique, géométrie, pixels, transitions)
- Tests : nouveaux contrôles, injection de fautes, harnais
- Simulations et rendus de vérification
- Plans en images à lui montrer ensuite (sans les appliquer)
- Nettoyage de code sans changement de comportement
- Documentation, rapports, sauvegarde zip de point de retour
- Préparer une release (sans l'envoyer à personne)

## Exige l'accord de Michael AVANT
- Nouveau contenu (salle, ennemi, item, zone, PNJ, quête)
- Tout changement de design ou d'ordre de progression
- Équilibrage qui change la difficulté ressentie
- Suppression de quoi que ce soit (fichiers, contenu, sauvegarde)
- Envoyer/partager le jeu ou un fichier à quelqu'un
- Changer musique/ambiance au-delà d'un correctif

## En cas de doute
Préparer le plan en images, le mettre en file ci-dessous, attendre.
Ne jamais livrer sans porte verte. Ne pas relancer Michael pendant
qu'il teste ou quand il a dit pas ce soir.

## État actuel (2026-12-15)
- Donjon plan v3 appliqué et compilé 0 erreur : énigme caisses avant
  fromage, aucun ennemi avant rot, CleanMan au retour dans le hall,
  grilles fittées, recalage grille + sous-sol égout-nord.
- Jalon 5 implémenté en autonomie (autorisation explicite de Michael
  2026-12-15, sauvegarde retour your_files/StinkyMan-sauvegarde-complete-2026-12-15.tgz) :
  donjon 2 égouts 14 salles en grille (entrée fosse village_0_1 après
  quête mouches, hall/plaque, galerie rats clé, carte/turbine, valves/
  courant/boussole, plantes, dash Pet Propulsif Maj/K i-frames 0,8 s,
  fossé de javel, grande clé, antichambre, boss Roi Rat-Gouttière
  3 phases, trésor cœur + voyage rapide débloqué, raccourci, secrets
  cœur échelle + croûte dalle vitesse). Voyage rapide 4 plaques
  (ruelle, place, hall, trésor), menu [E]. Carte donjon 2 pause,
  quête étapes 5/20-27, sauvegarde complète, musique égouts.
  Générateur reproductible : tools/build_jalon5.py ; checklists
  tests/checklists-jalon5/ ; simulations your_files/sim-jalon5-*.png.
- Tests : 756/756 donjon (dont jalon 5), pixels/zones/assets 0 échec
  sur 52 zones, porte de livraison --compile VERTE (sync deux copies,
  dotnet build 0 erreur sur le PC). JSON F2 exe-side récupérés avant
  sync : identiques aux locaux, aucun écrasement.
- En attente : playtest de Michael (ressenti dash/boss/IA non prouvé
  par les tests). Retour possible via la sauvegarde ci-dessus.

## Prochaines étapes connues
1. Retours de playtest de Michael (début donjon, CleanMan au hall,
   grilles) — corriger salle par salle. [attend Michael]
2. Différencier les thèmes musicaux par zone avec de vrais
   instruments — il a dit pas urgent, ne pas relancer. [accord requis]
3. Jalons manuscrit restants : jalon 6 livré en tranche 34 zones
   (voir bas de fichier) ; expansion volumes manuscrit, centre-ville/
   tour finale (jalon 7), polish (jalon 8). [plan images d'abord]
4. Cinématiques d'obtention d'item (pose héroïque) — proposées,
   pas approuvées. [accord requis]
5. Désactiver F1/F2 dans la release testeur si Michael le demande.
   [accord requis]

- Testeur d'assets ajouté le 2026-12-15 : `tests/test_assets.py`, intégré
  à la porte (assets + donjon + pixels + compile). 108 assets, 0 échec,
  7 avertissements assumés (palette claire fromage/meules/icônes, pieds
  chauve-souris/vacuumbot). Corrigés au passage : magenta canette.png,
  plaque-switch 1600px réduite à 512.

- Testeur de zones/continuité ajouté le 2026-12-15 : `tests/test_zones.py`,
  intégré à la porte (assets + donjon + pixels + zones + compile).
  38 salles toutes accessibles, 46 paires de voisines, sols distincts,
  carte du monde `tests/rendus/carte-monde.png`. Preuve par injection
  (sortie inexistante, ouverture décalée, sol copié teinté : attrapés).
  Sert de cadre pour continuer le plan complet du jeu en autonomie.

## Jalon 6 (2026-12-15, autonomie autorisée, sauvegarde retour intacte)
- Plan images d'abord : your_files/plan-jalon6-1-carte.png,
  plan-jalon6-2-parcours.png, plan-jalon6-3-fiches.png (regardés).
- Tranche livrée (manuscrit complet = 60 zones, trop gros pour une
  passe sûre ; arc complet livré en 34 zones cohérentes) :
  route du nord + Hameau Féraille (4, Gédéon, plaque), donjon 3
  Grande Décharge (13, grille 5x3), marais extérieurs (4, savant fou,
  plaque), donjon 4 Station d'Épuration (13, grille 5x3).
  Reste en file : expansion vers les volumes manuscrit (14+16 par
  région), grues/tapis animés, courants de gaz, cinématiques d'item.
- Systèmes : Grappin-Liane [L] (poteaux, arrache boucliers MK-II),
  Charge Roquefort [F] (murs fissurés, blocs métal, renverse),
  Bombes Camembert [B] (stock 9, mèche 1,6 s, x2 Hydre), blocs métal
  poussables + plaques + leviers reset anti-soft-lock, murs fissurés
  fittés aux ouvertures + segments intérieurs backtracking, niveaux
  d'acide par vannes aux gants, forge de pelle Bruno (rouillée offerte
  étape 27, chantier 60, dorée 120, rot x1,5/x2, bombes x3).
- Choix tranchés : touches L/F/B (K reste dash), barricade nord
  ouverte par Bruno à l'étape 27 (rien révélé avant), étiquette au
  trésor décharge révèle les marais (étape 32), plaques voyage nord/
  décharge/marais/station (8 au total), Gédéon/savant réutilisent des
  feuilles PNJ existantes, donjons 13 salles au lieu de 16.
- Ennemis IA : VacuumMK2 blindé de face, Ferrailleur lance-débris,
  BlobGeant sauteur ; boss Compactor-X et Hydre de Mousse, 3 phases.
- Quête étapes 27-36 monotones, sauvegarde complète, cartes pause
  donjons 3/4, HUD L/F/B, musique décharge/marais sale.
- Générateur reproductible tools/build_jalon6.py, checklists
  tests/checklists-jalon6/ (34), simulations your_files/sim-jalon6-*.png.
- JSON F2 exe-side récupérés avant sync : 52 fichiers, seul
  village_2_0 diffère (notre barricade/four), aucun écrasement F2.
- Porte de livraison --compile VERTE le 2026-12-15 : assets 171
  (0 échec), donjon 1231/1231, pixels 0 échec, zones 0 échec
  (86 zones, carte-monde régénérée), sync deux copies, dotnet build
  0 erreur sur le PC. En attente : playtest Michael (ressenti
  grappin/charge/bombes/boss non prouvé par les tests).

## Jalon 7 livré le 2026-12-15 (autonomie autorisée, sauvegarde retour intacte)
- Plan en images d'abord : your_files/plan-jalon7-1-carte.png,
  plan-jalon7-2-parcours.png, plan-jalon7-3-fiches.png (regardés).
- Tranche condensée mais arc complet, 39 nouvelles zones (125 au
  total) : centre-ville stérisé (6, concierge + vendeuse PNJ),
  donjon 5 Entrepôt Purify (13, grille 5x3), parvis + donjon 6
  Tour PurifyCorp (19 salles, 4 étages, escaliers visibles gardés).
  Reste en file : expansion vers les volumes manuscrit (ville 12,
  entrepôt 16, tour 22), grues/tapis animés, courants de gaz,
  cinématiques d'item, polish jalon 8.
- Systèmes : caméras à détection d'odeur (cône balayant, alerte
  0,8 s, appel de gardes non punitif, rot = brouillage 6 s, benne
  = invisible), Aura Camouflage de Poubelle [G] (4 s, recharge
  8 s, caméras aveugles, ennemis/projectiles ralentis x0,45),
  sabotage des 3 cuves de parfum (rot/charge/bombe), générateur
  de la Tour (bombe/charge, éteint les caméras), badge de
  ParfumGirl = clé de la Tour, fin du jeu (statue du sommet [E],
  épilogue + crédits, retour libre centre-ville, rejouable).
- Choix tranchés : touche G pour l'Aura, bon de livraison au trésor
  de la station comme révélateur du centre-ville (rien révélé
  avant, étape 37), alerte caméra non punitive, donjons condensés
  13 + 19 au lieu de 16 + 22, ville 6 au lieu de 12, plaques
  voyage ville/entrepôt/tour/sommet (12 au total, menu adaptatif),
  concierge/vendeuse réutilisent des feuilles PNJ existantes.
- Ennemis IA : DroneCamera orbite/piqué, GardeElite bouclier
  frontal + rafale, TourelleAerosol éventail/recharge ; boss
  ParfumGirl & Escadron Aérosol et Baron Von Eau-de-Cologne,
  3 phases chacun, invocations, barres de vie avec phase.
- Quête étapes 36-46 monotones, sauvegarde complète, cartes pause
  entrepôt + Tour par étage, HUD G, musique ville/usine/tour sale.
- Générateur reproductible tools/build_jalon7.py, checklists
  tests/checklists-jalon7/ (39), simulations your_files/sim-jalon7-*.png
  + planche (cônes rouges = annotation sim, rendu jeu translucide).
- JSON F2 exe-side récupérés avant sync : 86 fichiers, seul
  station_tresor diffère (notre grille ville), aucun écrasement F2.
- Porte de livraison --compile VERTE le 2026-12-15 : assets 216
  (0 échec), donjon 1742/1742, pixels 0 échec, zones 0 échec
  (125 zones, carte-monde régénérée avec centre-ville), sync deux
  copies, dotnet build 0 erreur sur le PC. En attente : playtest
  Michael (ressenti caméras/Aura/boss/fin non prouvé par les tests).

## Jalon 8 livré le 2026-12-15 (autonomie autorisée, sauvegarde retour intacte)
- Plan en images d'abord : your_files/plan-jalon8-1-hud.png,
  plan-jalon8-2-fanfare.png, plan-jalon8-3-journal.png (regardés) ;
  simulations sim-jalon8-nord_2_0/marais_2_0/ville_3_0.png.
  Rapport complet : your_files/rapport-jalon8-polish-equilibrage.md.
- Audit : inventaire pause 15 cases pour 29 objets (débordement réel),
  sauvegarde non atomique/Parse strict/sans bornes, musique régénérée +
  fuite à chaque biome, 9 croûtes pour palier de 4, HUD « /100 » faux,
  F1/F2 partout, aucun compteur 100 %.
- Livré : complétion 64 points (17 succès histoire + 12 croûtes + 12
  plaques + 13 cœurs + 10 secrets), 20 succès journal + bannières,
  3 croûtes ajoutées (nord_2_0, marais_2_0, ville_3_0), fanfare item
  majeur pose héroïque 1,8 s + autosave, sauvegarde atomique .bak +
  TryParse + bornes + salle validée, musique en cache + thèmes nord/
  station/boss (12 thèmes), HUD croûtes x/12 + puanteur réelle + quête
  bornée en cache, inventaire 8x4=32, F1/F2 #if DEBUG seulement.
- Équilibrage prudent documenté : courbe boss 420->920 PV cohérente,
  inchangée ; seuls les soins suivent le max (sol 25 %, boutique 35 %)
  au lieu de devenir dérisoires à jauge 425. Reste à trancher après
  playtest : dégâts tardifs, prix forge, durée boss pelle dorée.
- Tests : test_jalon8.py 68/68 intégré à la porte ; donjon 1745/1745,
  assets/pixels/zones 0 échec (125 zones), porte --compile VERTE,
  sync deux copies, dotnet build Debug + Release 0 erreur sur le PC
  (timeout sync porte porté à 240 s : 66 Mo via proxy).
- JSON F2 exe-side récupérés avant sync : 125 Debug identiques aux
  sources, aucun écrasement. Release testeur propre préparée (zip,
  F1/F2 absents, non envoyée). Nouvelle sauvegarde complète vérifiée.
- En attente : playtest Michael (fanfare, thèmes, soins, ressenti 100 %).
  Manuscrit terminé en version condensée : 125 zones, 6 donjons, fin +
  retour libre. Reste en file si Michael veut : volumes manuscrit
  (zones/croûtes 24/bouteilles), 3 slots de sauvegarde, vrais
  instruments musique, Steam.

## Pensées de StinkyMan (2026-12-15, demande Michael)
- Suivi de quête HUD haut-droite retiré (système quête interne et
  journal pause intacts). Remplacé par pensées rudes/crues en bulle
  nuage au-dessus de StinkyMan : par étape (0,1-5,10-16,20-46, FR/EN),
  contextuelles salles clés (atelier Rat Alpha répétée tant que vivant
  sans gants), interactions (levier/vanne grippés, bloc lourd sans
  gants, fromage mangé, Alpha sonné/vaincu, grille verrouillée).
- Déclencheurs : changement d'étape (délai 2,2 s), reprise de partie,
  entrée salle clé une fois, interactions avec cooldown. File d'attente
  bulle, ambiance idle jamais par-dessus une pensée utile.
- Simulation your_files/sim-pensees-atelier.png. Tests donjon 1757/1757,
  jalon 8 68/68, porte --compile VERTE, compilé 0 erreur PC.
  En attente playtest Michael (ton des pensées, fréquence).

## Sprites/équipement/coca (2026-12-15 soir, demande Michael)
- vacuumbot.png était mixte ParfumGirl/aspirateur (mob qui changeait de
  forme) : reconstruite aspirateur seulement 4x4. Feuilles distinctes :
  MK2 blindé, tourelle aérosol, Compactor-X, drone caméra, ferrailleur,
  garde élite, Baron cologne. 14 icônes dédiées objets/pouvoirs.
- Pet Propulsif = déplacement (sillage vert, pet) ; Charge Roquefort =
  casse (miettes orange, grondement grave). Sons adoucis, soda pétillant.
- Coca : bulles visibles dans le rot, portée x1,65, durée allongée.
- Équipement 4 emplacements pause (mains/arme/pieds/cou), Entrée pour
  équiper/retirer, effets réels, sauvegarde compatible. Bottes de vase
  (secret croûte égouts, vitesse + recharge pet), amulette de moisissure
  (secret coeur station, portée du rot).
- Porte --compile VERTE, 1758 tests donjon, 237 assets 0 échec, compilé
  0 erreur PC. Planches your_files/sim-sprites-equipement.png et
  sim-inventaire-equipement.png. En attente playtest Michael.

## Rats redessinés (2026-12-15 22h44, F9 Michael)
- Cause : pixel art 256px/frame réduit à ~51px en jeu (PointClamp) =
  bouillie ; toutes variantes = même feuille teintée, couronne/armure
  en rectangles de code. F9 regardées : route_0_1, egouts_carte,
  egouts_plantes, egouts_dash, egouts_boss.
- 5 feuilles lisses anti-aliasées (tools/dessiner_rats.py) : rat,
  ratFromage (croûte au dos), ratBlinde (plaques conserve rivetées +
  casque), ratAlpha (sombre, crinière, cicatrice, oreille déchirée),
  roiRat (couronne capsules + cape). Silhouette claire, 4 dir x 4 frames.
- Branchées Assets/Rooms/Room/Content.mgcb/test_assets ; teintes
  délavantes et rectangles couronne/armure retirés ; Ferrailleur de
  Room.cs utilisait Assets.Rat par erreur, corrigé.
- Simulation your_files/sim-rats-avant-apres.png (taille jeu, fond égout).
- Porte --compile VERTE, compilé 0 erreur PC. Playtest Michael à venir.

## Son de pet de Michael (2026-12-15 23h32)
- Michael envoie freesound_community-wet-fart-6139.mp3 pour le Pet
  Propulsif. Source gardée dans tools/sources-audio/.
- Converti en Content/dashFart.wav : silences coupés (0,19-1,02 s),
  fondu entrée/sortie, mono 44,1 kHz 16 bits, 0,83 s, crête -1,9 dB
  (plus doux que l'ancien -1,2 dB, pas agressant). Même nom/asset,
  branché au dash (Player.cs DashFart.Play) et cinématique d'obtention.
- Porte --compile VERTE, synchronisé, compilé 0 erreur PC.
