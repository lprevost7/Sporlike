# Sporlike · La survie des lignées

Proposition de développement à partir de la 3.0. Les numéros indiquent un ordre de travail. Aucun changement de gameplay n’est encore livré dans ce plan.

**Promesse de jeu** — Chaque génération laisse à la suivante un corps, des proches et un territoire transformé par ses choix. Une espèce peut rester animale pendant toute la partie. La civilisation demeure accessible sur décision du joueur.

## Premier prototype jouable · Le premier hiver

Sur l’île actuelle, une famille vit au bord de la forêt. Les troupeaux s’éloignent et le froid arrive. Suivre les proies oblige à quitter le feu. Rester au nid protège les œufs mais épuise les réserves. Un petit résiste bien au froid, l’autre consomme moins de nourriture. Lequel accompagner, protéger, puis incarner au printemps ?

**Objectif du prototype** — Faire vivre deux générations et amener un descendant à l’âge adulte sans fabriquer de totem. Réutiliser la météo, la faim, les nids, la meute, le croisement et les mutations existantes. Aucun nouveau biome ou écran nécessaire.

### 3.1 · Donner une suite à la vie animale

- [ ] Dans `World/Game.cs`, remplacer le guidage systématique vers la tribu après la première naissance par trois objectifs successifs. Élever un petit, traverser l’hiver avec lui, puis lui transmettre la lignée. Si le petit meurt, revenir à la recherche d’un descendant viable.
- [ ] Dans `World/Camp.cs`, retirer la proposition forcée des doigts et du cortex aux jours 3 et 4 en vie animale. Conserver cette aide si le joueur choisit de préparer la tribu. Garder les conditions actuelles de fondation.
- [ ] Dans `World/Life.cs` et `World/Wild.cs`, utiliser le départ des troupeaux vers leurs quartiers d’hiver comme signal du froid. Vérifier que les proies sont réellement disponibles sur la route de migration.
- [ ] Dans `World/Probe.cs`, préparer une partie de test en fin d’automne avec un nid, deux jeunes aux traits différents et peu de provisions. Utiliser une graine fixe. Garder le rythme normal des saisons dans la campagne.

**Validation** — Sur la même île, réussir une fois en migrant et une fois en restant près du feu avec des réserves. Vérifier qu’une troisième partie peut toujours rejoindre la tribu.

### 3.2 · Faire de la succession un choix

- [ ] Dans `World/Camp.cs`, permettre de désigner un héritier vivant par son identifiant génétique. Autoriser une transmission volontaire au nid quand il devient adulte. L’ancien personnage rejoint la meute avec son âge et ses traits.
- [ ] En cas de mort, privilégier l’héritier désigné s’il vit encore. Sinon, conserver la succession actuelle et le secours par un œuf. En coopération, empêcher les deux joueurs de prendre le même descendant.
- [ ] Dans `World/Vitals.cs`, corriger le vieillissement. La guérison de base au calme peut actuellement compenser les dégâts de vieillesse. Faire baisser progressivement la santé maximale après la durée de vie prévue et avertir assez tôt pour préparer la relève.
- [ ] Dans `World/Traits.cs`, distinguer la maîtrise acquise par l’individu des caractères transmis par croisement. Garder les choix réguliers de progression. Tester d’abord sur la fourrure une règle où le vécu favorise une variation chez le petit, sans la garantir. Prévoir le feu et l’abri comme solutions immédiates.
- [ ] Dans `World/Save.cs`, enregistrer l’héritier, l’objectif de lignée et le choix de préparer la tribu. Charger une sauvegarde 3.0 sans héritier désigné. Tester sur une copie.

**Validation** — Tester la relève volontaire, la mort imprévue, la perte de l’héritier, le dernier œuf, l’extinction et la coopération. Après rechargement, vérifier les identifiants, les gènes, le contenu des sacs et l’absence de doublons.

### Décision avant la 3.3

Faire jouer le scénario sans expliquer la stratégie. Relever le premier choix de refuge, le descendant protégé, les causes de décès et le temps avant la relève. Demander au joueur quel choix il changerait à la génération suivante. Si la réponse est toujours « stocker davantage », retravailler le coût des déplacements et l’accès aux proies avant d’ajouter des systèmes.

## Après le prototype

| Version | Travail à réaliser | Critère de réussite |
|---|---|---|
| 3.3 · Faune évolutive | Dans `World/Life.cs`, `World/Wild.cs` et `World/Save.cs`, commencer par une espèce de proie avec deux variantes héréditaires. Suivre naissances et morts par variante, y compris hors champ. Faire payer la vitesse par une faim accrue. | Sur plusieurs graines identiques, comparer forte prédation et pénurie alimentaire. Les deux milieux favorisent des variantes différentes en moyenne. Vérifier que le chargement conserve les effectifs. |
| 3.4 · Corps et blessures | Relier la masse et la dépense énergétique aux pièces dans `World/Design.cs` et `World/Vitals.cs`. Commencer par une patte blessée qui limite la fuite et une aile blessée qui bloque le vol. Prévoir repos et soins. | Une blessure change l’itinéraire du joueur. Un animal blessé peut encore atteindre un refuge. Les effets disparaissent après guérison. |
| 3.5 · Territoires durables | Relier le pâturage à la repousse locale. Remplacer le retour aléatoire des populations disparues par une migration depuis une zone encore peuplée. Faire persister une sécheresse dans les réserves végétales. | Après une chasse excessive, le territoire reste appauvri après rechargement. Une recolonisation exige une population source. |
| 3.6 · Apprentissage | Donner aux compagnons la mémoire d’une source de nourriture et d’un danger. Permettre aux jeunes de suivre un adulte et d’apprendre un trajet. | Deux groupes génétiquement proches empruntent des routes différentes selon les adultes qui les ont élevés. |
| 4.0 · Lignées parallèles | Séparer une population entre deux régions de l’île. Simuler à faible coût la branche éloignée. Permettre les retrouvailles et les croisements avant d’envisager de nouveaux continents. | Après plusieurs générations, retrouver une branche apparentée dont les caractères ont divergé. Vérifier sa filiation et le coût de simulation hors champ. |

## Règles de travail

- Conserver la cité, l’espace, la coopération et le laboratoire 1.7. Reporter leur extension pendant le prototype.
- Pour chaque adaptation, définir une situation où elle aide, une situation où elle coûte et une solution accessible à une créature qui ne la possède pas.
- Comparer les stratégies sur les mêmes graines. Distinguer les morts dues au climat, à la faim et à la prédation. Une partie isolée ne suffit pas pour conclure à un effet de sélection.
- Tester chaque version avec une nouvelle partie et une copie de sauvegarde existante. Vérifier la survie en solo et à deux.
- Reporter les organes internes détaillés, les parasites, les nouvelles jauges nutritionnelles et les modes catastrophe jusqu’à validation de la boucle familiale.
