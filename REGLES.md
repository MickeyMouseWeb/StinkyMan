# RÈGLES STINKYMAN — à relire avant tout travail sur le jeu
# Demandées par Michael. En cas de doute, ces règles gagnent sur la vitesse.

## 1. L'ensemble d'abord
- Tout le jeu est un ensemble logique, pas des salles isolées : circulation
  globale, connexions motivées (clé, pouvoir, raccourci, secret), chemin
  du joueur pensé avant construction. Vaut pour le donjon ET le reste
  (village, route, ruelle).
- Chaque porte ordinaire mène à la case voisine dans sa direction.
  Les seuls sauts assumés sont des escaliers/conduits VISIBLES, jamais
  des portes qui téléportent. Égout-nord = sous-sol encadré sur la carte.
- Réfléchis avant de faire quoi que ce soit. Analyse l'ensemble, pas
  tuile par tuile. Prends ton temps, qualité impeccable.

## 2. Architecture par salle
- Chaque salle = architecture : murs intérieurs, couloirs, motifs
  symétriques, portes alignées flush dans les murs, sol continu sans
  trou, objets groupés avec rotations, chemins dégagés, rien pêle-mêle,
  rien dans les passages. Exemple de référence : Donjon Serpent (Zelda).
- Avant de construire/modifier une salle : remplir
  `tests/checklist-salle.md` (but, rôle de chaque objet, communications,
  énigme). Savoir expliquer chaque partie et pourquoi chaque objet est là.
- Un seul système cohérent partout : sol détaillé en fond + chaque
  élément de décor est un objet sprite orienté objet, propriétés et
  collision propres, tri Y. Jamais d'image de décor toute faite avec
  colliders aveugles, jamais l'IA générative qui dessine murs/ouvertures,
  jamais le retour de l'effet grille/tuiles.
- Sol distinct par salle/zone, jamais de copie teintée. Un chemin qui se
  poursuit d'un écran à l'autre a la même texture que l'écran suivant et
  est peint dans le sol, jamais une bande étirée collée par-dessus.

## 3. Objets et image
- Objets ancrés au sol, aucun flottement. Proportions naturelles vs
  joueur ~60x72. Aucun chevauchement, rien à travers les murs.
- Ouvertures = passages flush avec le mur, sol qui continue, jamais de
  trou noir, jamais de rectangle flottant. Grilles/portes/toiles fittent
  EXACTEMENT leur ouverture (N/S x330-450, E/W y190-340).
- Ordre de dessin : sol → éléments de sol (plaques) → objets triés Y.
  Une caisse couvre la plaque, jamais l'inverse.
- Vérifié par `tests/test_pixels.py` (flottement, murs, fit des grilles,
  chevauchements, trous noirs, proportions, bords, contraste).
- Toute image nouvelle ou modifiée passe `tests/test_assets.py` AVANT
  d'entrer dans le jeu (magenta, ancrage, sujet coupé, proportions vs
  usage, feuilles 4x4). La porte de livraison l'enchaîne en premier.
- Continuité entre pièces vérifiée par `tests/test_zones.py` : graphe
  du monde (aucune orpheline, sens uniques assumés listés), porte =
  case voisine, sol au passage sans trou noir ni mur peint, sol
  distinct par zone (hash, copie teintée interdite), carte du monde
  en mosaïque `tests/rendus/carte-monde.png` à regarder avant de
  continuer le plan complet du jeu.

## 4. Progression et histoire
- Au départ StinkyMan n'a AUCUNE attaque : aucun combat obligatoire
  avant le fromage. Entrée, hall, caisses, labo sans ennemis.
- Pas d'attaque ne veut pas dire pas d'énigme : le fromage spécial se
  mérite (énigme des caisses/plaques ouvre la grille du labo).
- Fromage mangé → animation CleanMan (déclenchée au retour dans le
  hall, aspirateurs entrent loin du joueur, jamais sur lui), premier
  rot, il fuit. Ensuite seulement les combats du donjon.
- Rat Alpha insensible au rot : 3 caisses, pour garder l'énigme.
- Quête suit l'histoire et ce que StinkyMan sait : « Trouver à manger »
  d'abord, rien révélé d'avance (pas de village, pas de CleanMan avant
  de le rencontrer). Étapes monotones, jamais de recul.
- Ennemis : chacun sa propre IA élaborée, caractéristiques distinctes,
  loot garanti. Imagination x1000, efficacité x20 000.

## 5. Ambiance
- Malpropreté célébrée, humour noir explicite, PNJ insultants.
- Décors sales/glauques, jamais joyeux/enfantins. Le jeu doit être beau
  et propre visuellement même si l'histoire est puante.
- Musique lente/sale/glauque par zone, jamais joyeuse/agressante.
  Sons de menu doux, jamais agressifs.

## 6. Méthode de travail
- Plan d'ensemble d'abord, EN IMAGES (Michael est très visuel : carte,
  parcours, fiches de salles), montré et approuvé avant le code.
- Simulation de chaque salle montrée et validée avant compilation.
- Une chose / une pièce à la fois, dans l'ordre du parcours : un
  changement, compiler, Michael teste, suivant. Ne jamais changer tout
  le reste dans le même build.
- Vérifier soi-même avant de dire F5 : simulation locale du dessin
  (mêmes images/coordonnées), tests, compilation sur son PC.
  Capture SSH impossible, ne pas prétendre avoir vu le jeu tourner.
- Retrieve les JSON F2 exe-side de Michael avant toute sync.
- Sync les deux copies du projet, compiler `dotnet build`, 0 erreur.
  Si le jeu tourne et verrouille l'exe, le dire, ne pas forcer.

## 7. Porte de livraison — OBLIGATOIRE
- Aucune livraison à Michael sans porte verte :
  `python3 ~/workspace/stinkyman/tests/porte_livraison.py --compile`
- La porte enchaîne test_assets.py + test_dungeon.py +
  test_pixels.py + test_zones.py + compilation.
  Si quoi que ce soit échoue : code retour 1, on corrige, on ne livre pas.
- Les tests prouvent logique/géométrie/pixels, pas le ressenti.
  Le playtest de Michael reste le verdict.
