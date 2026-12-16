# StinkyMan

Jeu d'aventure 2D vue du dessus, style Zelda, à l'humour noir, développé avec MonoGame.

StinkyMan, « pro de la crasse », se réveille dans sa poubelle, le ventre vide. En suivant des miettes de fromage jusqu'à la vieille fromagerie, il mange un fromage modifié qui lui donne le pouvoir du rot — et attire l'attention de CleanMan et de ses aspirateurs.

## Compiler et lancer

Prérequis : SDK .NET 9 (ou plus récent).

```sh
dotnet build StinkyMan.slnx
dotnet run --project StinkyMan/StinkyMan.csproj
```

## Contrôles

- Flèches / WASD : se déplacer
- E : interagir / parler
- Espace : rot
- C : canette (boost de rot)
- Maj : Pet Propulsif (dash, une fois débloqué)
- L : Grappin-Liane (une fois débloqué)
- F : Charge Roquefort (une fois débloquée)
- B : Bombes Camembert (une fois débloquées)
- G : Aura Camouflage (une fois débloquée)
- Échap : pause (inventaire, quêtes, carte)

## Technique

- MonoGame 3.8.6.1 DesktopGL, .NET 9
- Résolution virtuelle 780×480
- Zones définies en JSON (`StinkyMan/Content/Data/Zones/`), chaque élément de décor est un objet sprite avec ses propriétés et sa propre collision
