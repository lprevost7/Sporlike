# Sporlike · Ce que tu vis devient ce que tu es

## Version 3.2 · Le premier hiver, la relève

Chaque génération laisse à la suivante un corps, des proches et un territoire. La lignée ne choisit pas ses pouvoirs dans une boutique : elle les tire de ce qu’elle mange, des lieux où elle vit et de ses partenaires. Un corps ne change jamais de son vivant : tout passe par l’œuf. La mort est définitive. La simulation 1.7 reste dans le menu sous « Version 1.7 (laboratoire) ».

### Lancer

- Windows : ouvrir Jouer.cmd.
- macOS : ouvrir Jouer.command. Il cherche Godot .NET 4.7.2 dans Applications et demande le SDK .NET 8.
- Depuis Godot .NET : importer project.godot puis F5.

### Le fil d’une partie

1. **La goutte et [le lagon](Monde-lagon.png)** servent de prologue. Tu manges, tu grandis, tu te divises, tu ponds, et c’est ta descendance qui pose des pattes et sort de l’eau.
2. **[Le rivage](Monde-rivage.png)** est le cœur du jeu. Tu y es seul, faible et affamé, sur une île différente à chaque lignée.
3. **[Le camp](Monde-camp.png)** : feu, établi, nid, coffre, abri. Un compagnon, un œuf, un premier descendant. Puis l’hiver : partir avec les troupeaux ou rester près du feu avec des réserves.
4. **La tribu** ne vient pas toute seule. Il faut un cortex développé, de vraies mains, une meute de quatre, des vivres au coffre, un camp complet et un totem tribal.
5. **[La cité](Monde-cite.png)** puis **[les étoiles](Monde-etoiles.png)** ferment la partie.

### L’évolution

- Vingt expériences sont mesurées en continu : chaleur, froid, toxines, obscurité, eau, traque, minéraux, viande, plantes, champignons, combat, blessures, course, escalade, artisanat, liens, faim, creusement, cristaux, nuit.
- Quand une expérience a assez marqué la créature, une mutation mûrit et le jeu le signale. Elle attend la prochaine ponte.
- Au nid, l’œuf ouvre le [laboratoire](Monde-labo.png). On y choisit les mutations de l’enfant, on y vise une mutation future et on y redessine son corps. La créature jouée ne reçoit rien.
- [L’arbre](Monde-arbre.png) montre les branches, les conditions, ce qui est acquis, prêt, hors d’atteinte ou fermé pour toujours, et ce que chaque choix ouvre ou ferme.
- L’arbre compte 50 mutations et 6 défauts sur huit branches, dont certaines restent cachées jusqu’à ce qu’on les approche. Chaque mutation a un avantage et un coût. Certaines en ferment d’autres. Quatorze paires forment une synergie.
- Une mutation s’améliore quand on s’en sert, jusqu’au niveau trois.
- Le cœur d’un titan fait mûrir des gènes qu’on ne voit pas autrement. Eux aussi attendent l’œuf.

### Le corps

La page Corps du laboratoire montre toutes les pièces. Celles qui manquent sont grisées, avec la manière de les obtenir. Le corps dessiné est celui de l’enfant. Sans bras, on ne porte que deux objets et on ne tresse qu’un nid. Une pince ouvre l’établi et les outils simples. Une main ouvre le four et les armures. Une main habile ouvre l’acier et la lampe.

### Récolter, manger, fabriquer

- Chaque ressource est un objet reconnaissable. Il se ramasse, se stocke, se transforme ou se mange. Un aliment que le corps refuse intoxique, mais le rapproche aussi de la mutation qui le digérera.
- [Le carnet](Monde-carnet.png) (**Tab**) réunit le sac, les 42 recettes, l’arbre d’évolution, la meute, la carte et l’encyclopédie. Une recette se découvre quand on a tenu tous ses ingrédients.
- [Le sac](Monde-sac.png) se manie à la souris : prendre, poser, couper une pile en deux, répartir en glissant, jeter hors du cadre. Maj+clic envoie l’objet dans le coffre ou la barre, 1 à 9 l’échangent, la molette change d’objet en main.
- La jauge du haut à gauche montre la température ressentie et la plage que ton corps supporte. Elle dit d’où vient le froid ou la chaleur et ce qui va t’arriver.
- Les outils et vêtements ont quatre qualités et s’usent. Les vêtements, le sac et l’arme se voient sur la créature.
- Griffes, mâchoire broyeuse ou souffle de feu remplacent la pioche, le four ou le briquet.

### Reproduction et mort

- Offre à manger à une espèce, puis chante avec elle. Un compagnon qui te fait confiance peut pondre avec toi au nid. Une espèce trop éloignée demande un croisement intermédiaire.
- Chaque gène existe en deux copies. Un gène récessif ne s’exprime que s’il vient des deux parents. Le petit mélange aussi les corps des parents. Deux parents trop proches font apparaître des défauts.
- On désigne un héritier dans le carnet. Quand il est adulte, on lui passe la main au nid et l’ancien rejoint la meute avec son âge et ses traits. La vieillesse fait baisser la santé maximale, et le jeu prévient à temps.
- À la mort, l’héritier désigné prend la suite, sinon un autre descendant ou un œuf. Le sac reste sur place. Sans descendant ni œuf, la lignée s’éteint et la sauvegarde est effacée. Seule l’encyclopédie reste. Elle ouvre peu à peu cinq autres origines.

### La meute

**R** ouvre neuf ordres : suivre, attendre, se regrouper, récolter, chercher à manger, explorer, défendre, fuir, rentrer au camp. Un ordre se donne aussi à un seul membre depuis le carnet. Chaque compagnon a son rôle, sa faim, sa loyauté et ses gènes. Mal nourri, il s’en va.

### Les habitants

- Chaque habitant a un nom et un métier : cueilleur, bûcheron, mineur, bâtisseur, éclaireur, gardien, conteur, forgeron. Les habitants libres vont où le besoin est le plus grand. On répartit les bras à la page [Tribu](Monde-tribu.png) du carnet, ou en parlant à quelqu’un (**F**).
- Ils abattent de vrais arbres, cassent de vrais rochers et filons, vident de vrais buissons et rapportent leur charge. Scierie, carrière et forge servent de dépôts plus proches.
- L’éclaireur part au loin, dévoile la carte et marque filons, grottes, cristaux, titans et peuples voisins. Il rentre avec du savoir. Dès six habitants, un volontaire part de temps en temps.
- Les gardiens patrouillent. À l’alerte, ils se regroupent avec les habitants libres. Ceux que tu siffles (**R**) se battent avec toi et récoltent ce que tu récoltes.

### Le monde

- Douze milieux : lagon, océan, rivage, forêt, jungle, marais, désert, volcan, neiges, terres cristallines, et sous l’île les [grottes](Monde-grotte.png) et les profondeurs, qui se creusent.
- Un jour dure sept minutes. Les quatre saisons changent la température et la repousse. Pluie, orage, blizzard, canicule, tempête de sable et brume toxique passent d’eux-mêmes.
- Lune rouge, sécheresse, éruption, pluie d’étoiles, migration, bande de chasseurs, épidémie et créature rare arrivent au hasard.
- Les espèces chassent, dorment, défendent leur nid, migrent et se raréfient quand on en tue trop, même hors de vue.
- Sept titans dorment dans l’île. Leurs coups sont annoncés au sol avant de tomber.

### Deux joueurs

« Deux joueurs, écran partagé » au menu, ou **F2** en cours de partie. Chacun a son corps, ses gènes et son sac. Si l’un meurt sans descendant, l’autre peut le ramener en faisant naître un petit.

| Action | Joueur 1 | Joueur 2 | Manette |
|---|---|---|---|
| Se déplacer | ZQSD (et flèches en solo) | Flèches | Stick |
| Caméra | Souris | Automatique | Stick droit |
| Mordre, frapper, récolter | Clic (ou G à deux) | Entrée | X ou RT |
| Sauter, monter | Espace | L | A |
| Plonger, marcher sans bruit, creuser | C | K | LT ou L3 |
| Ruée, sprint | Maj | J | B |
| Agir, chanter, nourrir | F | I | Y |
| Utiliser l’objet choisi | A | Y | Croix droite |
| Objet suivant | T, ou 1 à 9 | P | Croix haut |
| Pouvoir (avec Plonger : changer) | V | M | RB |
| Carnet | Tab | Retour arrière | R3 |
| Ordres à la meute | R | O | LB |
| Laboratoire | E | U | Select |
| Poser, bâtir | B | H | Croix bas |
| Vue plus loin, plus près | Molette | N / , | Croix gauche |

Les touches affichées dans le jeu suivent la disposition du clavier.

### Sauvegarde

Le jeu enregistre chaque minute, à chaque passage, avec F5 et en quittant, dans user://lignee3.json. L’encyclopédie est à part, dans user://encyclopedie.json. Une partie 3.0 se charge telle quelle, sans héritier désigné. Une partie 2.0 (monde.json) n’est pas reprise : les règles sont trop différentes. Son fichier reste intact.

### Limites connues

- Une seule île par lignée. On ne se pose que sur le monde d’origine.
- Le multijoueur est local.
- L’équilibrage a été réglé avec un pilote automatique et des mesures, pas encore avec des joueurs.

### Vérifier la 3.2

| Commande | Ce qu’elle fait |
|---|---|
| `godot --headless --fixed-fps 60 -- --probe=partie --seed=20` | Joue une partie entière avec les entrées d’un joueur |
| `godot --headless --fixed-fps 60 -- --probe=essais` | Essaie chaque système : pouvoirs, mutations, recettes, objets, ordres, creusement, titans, événements, saisons |
| `godot --headless --fixed-fps 60 -- --probe=cite` | De la cité à la fin de l’odyssée |
| `… --probe=lignee` | Mutations portées par l’œuf, héritier, relève, vieillesse, extinction, sac, sauvegardes |
| `… --probe=hiver --long` | Premier hiver, en restant puis en partant, sur trois îles |
| `… --probe=metiers` | Chaque métier, l’éclaireur, l’escorte, la sauvegarde |
| `… --probe=mesure` | Temps de calcul par image dans cinq situations |
| `godot --headless --fixed-fps 60 -- --probe=duo` | Partie à deux, mort et retour d’un joueur |
| `godot -- --probe=vues --out=/chemin` | Captures de chaque lieu et de chaque écran |

### Code

Tout est dans le dossier World, rangé par domaine.

| Dossier | Contenu |
|---|---|
| Jeu | Game.cs (boucle et actions), Save.cs, Pad.cs (commandes), Codex.cs (encyclopédie), Sound.cs, Song.cs |
| Vie | Hero.cs et Vitals.cs (un joueur), Lineage.cs (œufs, héritier, relève), Traits.cs (arbre et génétique), Life.cs (temps, saisons, populations, troupeaux), Wild.cs (animaux, meute, titans), Camp.cs (récolte, fabrication), Items.cs, Sac.cs (règles du sac) |
| Corps | Design.cs (plan du corps), Flesh.cs (chair d’un seul tenant), Sculptor.cs, Draft.cs, Figure.cs (animation) |
| Monde | Terrain.cs, Biomes.cs, Town.cs (foyer et bâtiments), Habitants.cs (métiers), Space.cs |
| Interface | Hud.cs, Etat.cs (jauges, température), Panels.cs (carnet), Inventaire.cs, Laboratoire.cs et Editor.cs, Arbre.cs |
| Essais | Probe.cs, Lignee.cs, Village.cs, Mesure.cs |

Aucun modèle, texture ou son importé : tout est produit par le code, sauf la police Fredoka (licence OFL).

---

# Version 1.7 · laboratoire

## Lancer la campagne

Sous Windows, ouvrir Jouer.cmd à la racine. Il compile le projet puis lance Godot .NET 4.7.2. Le lanceur cherche le moteur dans Documents/Godot puis dans le PATH. Il faut le SDK .NET et le runtime .NET 8. Depuis Godot .NET, importer project.godot et lancer avec F5.

Dans le jeu, Entrée démarre une nouvelle lignée, F9 charge la dernière sauvegarde et C ouvre le bassin classique. La sauvegarde est manuelle. F5 remplace la partie dans user://origines-v8.json. F9 abandonne les changements non enregistrés. En l’absence de fichier v8, le jeu cherche successivement les fichiers v7, v6, v5, v4, v3, v2 et v1. Les villages plus anciens conservent leurs projets, leurs stocks et leurs priorités. Pour les sauvegardes antérieures à la v5, les habitants sont identifiés à partir de la lignée vivante et commencent sans expérience professionnelle. Les anciens fichiers restent intacts. Le record classique reste séparé.

## Version 1.7 · Espace

Après le lancement de la sonde, ouvre les **Routes orbitales** avec **O**. Clique sur une planète ou appuie sur **Tab** pour changer de cible. **O** ou Échap revient à Orbites, où tu peux établir la colonie sélectionnée. Les réglages se préparent dès la prospection. Les départs exigent une colonie et la technologie Cargos.

### Deux économies locales

- [Nérée](Neree.png) cultive un vivre tous les deux cycles. Après huit étapes de terraformation, elle produit deux vivres par cycle, en consomme un et peut exporter le surplus en conservant douze vivres.
- [Iona](Iona.png) dépend du ravitaillement jusqu’à sa douzième étape. Ses fonderies produisent un métal tous les trois cycles de travail, deux avec un outil. Après stabilisation, sa récolte couvre sa consommation.
- Chaque colonie consomme un vivre par cycle de travail. Sans ration, l’extraction et la terraformation s’arrêtent. Un outil dure six cycles de travail, ajoute un cristal par cycle et double la progression de la terraformation. La technologie Terraformation lance ce processus sur chaque colonie. Les colonies déjà autonomes des anciennes sauvegardes le restent.

### Régler une ligne

Chaque route dispose d’un créneau tous les six cycles. Le départ coûte trois énergies et exige une route libre, le réseau et le fret actifs. Les marchandises quittent leur stock au départ et arrivent ensemble après le délai affiché. Couper le réseau ou suspendre une route laisse les vols en cours arriver. Tous les arrivages du cycle sont crédités avant les nouveaux départs.

- **Cibles**. Le cargo complète les stocks de la colonie dans la limite de douze vivres et quatre outils. À zéro, l’envoi correspondant s’arrête. L’autonomie coupe automatiquement les envois de vivres.
- **Réserve au sol**. Cette route laisse au moins le nombre choisi de vivres au grenier. Les autres routes et le commerce du delta ont leurs propres seuils.
- **Départ minimum**. Le seuil compte le total des deux sens. En cas de pénurie, reviens à 1 pour laisser partir les petites cargaisons.
- **Retour**. Chaque trajet ramène au plus seize unités. Choisis les cristaux seuls, la spécialité locale seule ou un mélange. Le mode mixte réserve huit places à chaque produit et remplit les places libres avec l’autre.
- **Premier essai**. Garde les cristaux pour financer la terraformation. Quand la production d’outils le permet, règle la cible à 1 et choisis Mixte sur chaque route. Observe les vivres de Nérée et le métal d’Iona rejoindre le grenier.

## Version 1.6 · Civilisations

Ouvre le [Conseil du delta](Conseil.png) avec **L** depuis le bassin ou l’Atlas. Les cités évoluent dès la fondation de ton village. Les saisons, les outils et le rationnement influencent la production. Une abondance de vivres permet à la population de croître. Quatre cycles consécutifs de famine font perdre un habitant.

Construis la Maison des récits, puis signe le **Pacte des deltas** dans Rivage. Basalte démarre avec un contrat de métal. Sur une ancienne sauvegarde, elle reprend la confiance, la réserve de métal et l’accord du delta. Roseaux reste libre de tout engagement.

| Cité | Ta livraison | Au choix |
|---|---|---|
| Basalte | 6 vivres | 3 métaux ou 4 savoirs |
| Roseaux | 1 outil | 10 vivres ou 6 savoirs |

Chaque accord arrive à échéance tous les quatre cycles. Les deux calendriers sont décalés de deux cycles. Tu peux modifier le prochain échange ou sélectionner **Sans accord** pour y mettre fin sans pénalité. Le plancher de 6, 18 ou 36 vivres protège les réserves lors des envois au delta, y compris les dons. Il ne concerne ni les chantiers ni les cargos.

- Les deux stocks sont vérifiés avant le transfert. Une livraison réussie apporte 4 points de confiance. Si le voisin protège son stock, aucun bien ne change de mains et la confiance reste stable.
- Si ta cité manque de ressources, atteint son plancher alimentaire ou coupe les échanges dans l’Atlas, chaque échéance manquée coûte 2 points auprès du partenaire concerné.
- Une demande d’aide permet de donner 6 vivres à Basalte ou 1 outil à Roseaux pour gagner 2 points. Les dons sont indépendants des contrats.
- La Fédération requiert 32 de confiance auprès d’au moins une cité, en plus des deux colonies et des prérequis techniques. Appuie sur **L** pour revenir à l’Atlas.

## Version 1.5 · Industrie

Débloque **Convoyeur** dans l’onglet Industrie et appuie sur **J**. La presse de démarrage de Mécanisation cède la place à la ligne du [premier atelier](Industrie.png). Les anciennes parties conservent leurs trajets et leurs lots sur les trois premières rangées.

- **P** suspend le temps pour construire. Sélectionne une pièce, règle sa direction avec **R**, puis clique sur une case libre. Un clic droit fait pivoter la pièce sur place. Survole une case pour lire son état. **J** revient à l’Atlas, **K** au village et **V** au bassin.
- Les tapis sont gratuits. La première entrée de minerai, la première fonderie, la première presse et la première sortie sont fournies. Le prix des autres pièces est indiqué en métal. **Retirer** rend le coût récupérable et les lots présents. Clique deux fois sur **Plan initial** pour récupérer les pièces supplémentaires et rétablir la ligne de départ.
- Les porteurs déposent leurs livraisons au grenier. Les entrées y prennent quatre minerais ou deux métaux tous les deux cycles si elles sont libres. Un lot avance au maximum d’une case par cycle. La fonderie transforme quatre minerais en deux métaux pour une énergie. La presse transforme deux métaux en un outil pour deux énergies. Une sortie livre le lot au grenier.
- Pour fabriquer du métal et des outils en parallèle, insère un aiguilleur après la fonderie. Dirige une branche vers la presse et l’autre vers une sortie. L’aiguilleur alterne entre la voie directe et la voie à droite, avec repli sur la voie disponible. Un entrepôt garde cinq lots et libère le plus ancien en premier.
- **Entrées** coupe les prélèvements au grenier. Désactiver **Presses** laisse passer le métal. **Réseau** suspend l’atelier et les nouveaux départs de fret. Les lots restent à leur place. Le graphique compte les lots livrés sur les trente derniers cycles.
- L’atelier peut mobiliser 8 ou 12 énergies par cycle selon le site, puis 32 avec l’anneau solaire. Chaque turbine ajoute 3 à la production et à cette limite. La réserve accumulée sert aussi au fret et aux robots. La robotique donne accès aux foreuses qui extraient quatre minerais pour trois énergies tous les trois cycles. **Robots** commande séparément la récolte automatique de trois vivres et trois minerais pour deux énergies par cycle.

## Version 1.4 · vie tribale

Après avoir exploré deux habitats et obtenu deux membres vivants, ouvre **V → Rivage → Fonder le village**. Le [village](Village.png) s’ouvre aussi avec **K**. La carte représente les trajets locaux à une autre échelle que le bassin. **K** revient à l’Atlas et **V** reprend la nage.

- Clique sur un habitant ou utilise Tab. Choisis sa prochaine mission entre Auto, Culture, Extraction, Artisanat, Recherche et Repos. Une mission entamée va jusqu’au retour. L’artisanat demande une forge et au moins deux minerais. La recherche demande la maison des récits.
- Dans l’Atlas, + et − règlent chaque priorité automatique de 0 à 6. Les choix tiennent compte des stocks, des compétences et des collègues déjà partis. À zéro, le métier est écarté de l’affectation automatique ordinaire.
- Un carré signale un lot en transit. La vitesse de nage et la distance déterminent le temps de parcours. La forge reçoit le minerai à l’aller et fournit un métal pour deux minerais. Les produits ne deviennent disponibles qu’à la livraison au grenier.
- Les tâches et le portage consomment de l’énergie. À partir de 75 % de fatigue, en dessous de 35 de santé ou de 15 d’énergie, un habitant ne repart pas immédiatement. Repos suspend les nouvelles missions.
- Sous 10 vivres, la culture devient prioritaire pour au moins la moitié des habitants disponibles, même avec une affectation personnelle à un autre métier. Les missions déjà engagées se terminent. Les priorités habituelles reprennent à 25 vivres.
- Chaque travail achevé donne un point de pratique, deux si un proche plus compétent exerce le même métier en mission et que la confiance atteint 25. Quatre points donnent un niveau, jusqu’à cinq. Au niveau trois, le travail sur place passe de deux cycles à un. Les descendants reçoivent un tiers des points de leur parent.
- **Incarner ce membre** rend le contrôle direct. Son lot reste sur le trajet pour un autre porteur, comme en cas de mort. Le cercle rouge marque un lot à récupérer. La meute en sortie suspend les tournées du groupe. Appuie sur **M** pour le disperser ou sur **K** pour déléguer de nouveau.

## Comportements et meute

Appuie sur **I** pendant la nage pour suspendre le temps et ouvrir la [carte des comportements](Comportements.png). Clique sur un point ou utilise les flèches pour examiner un individu. Le cercle blanc marque la sélection, le cercle vert ton personnage. Les traits verts relient les proches et le trait blanc montre la direction visée au dernier pas. Les croix signalent un repas ou un danger connu. B affiche l’anatomie du même individu. I reprend la partie depuis la carte.

La carte montre le bassin entier au joueur. Les organismes autonomes perçoivent leurs ressources jusqu’à 310 pixels, 675 pour les chasseurs, avec 45 pixels de portée supplémentaire par niveau d’antennes. Sans cible visible, ils peuvent retourner vers le dernier repas connu pendant 28 secondes. Une visite infructueuse leur fait abandonner ce site. Une alerte influence les trajets pendant 12 secondes. Après une morsure, le seuil de fuite augmente pendant 15 secondes.

### Donner un ordre

- **M** rassemble ou disperse le groupe. **T** passe à l’ordre suivant. Les boutons de la carte permettent de choisir directement.
- **Suivre** maintient les alliés rassasiés près de ton personnage. Un individu qui a moins de 27 unités d’énergie cherche de la nourriture en priorité.
- **Chasser** désigne une proie proche, cerclée d’or en 2D. Les adultes tentent de la contourner sur deux flancs. Les jeunes restent derrière le meneur. Une attaque groupée sur la cible bénéficie d’un bonus de 50 % avec un autre allié vivant à moins de 100 pixels de la proie.
- **Protéger** envoie les adultes près des jeunes de moins de 18 secondes. Un adulte en état de défendre un jeune à moins de 72 pixels encaisse la moitié des dégâts à sa place. L’individu contrôlé garde sa liberté de mouvement.
- **Disperser** rend à chacun le choix de son trajet. Les proches continuent d’échanger des informations à courte distance. Les ordres de déplacement sont suspendus pendant la gestion dans l’Atlas.

### Mémoire et liens

Un nouveau-né reçoit les souvenirs récents de son parent. Les membres de la lignée en groupe ou liés par au moins 25 points de confiance communiquent jusqu’à 180 pixels. Le témoignage conserve son âge et sa provenance. La proximité et l’entraide renforcent la confiance. Un allié autonome disposant d’au moins 65 unités peut donner 12 unités à un voisin sous 25. En cas de mort, un descendant direct reste prioritaire, puis la confiance départage les candidats. Tab change le corps contrôlé pendant la nage, sans changer ses souvenirs.

## Examiner un organisme

Pendant la nage, **B** suspend la simulation et ouvre la [fiche anatomique](Anatomie.png). Utiliser les flèches ou Tab pour examiner d’autres individus sans en prendre le contrôle. B reprend la nage. La même fiche fonctionne depuis la vue 3D.

- La masse, la poussée et la surface respiratoire sont des indices relatifs à la forme initiale de chaque espèce. Les dimensions du corps déterminent sa zone de contact elliptique. La queue et les appendices restent hors du corps principal. La prise de nourriture garde une zone circulaire élargie par les antennes.
- Les sept traits mutent à la naissance. Les branchies roses augmentent la surface respiratoire et abaissent le seuil d’oxygène nécessaire à la division. Leur entretien reste coûteux en eau riche. Une carapace lourde ralentit la nage et l’accélération.
- Le coût de chaque organe est donné avant la réduction de 22 % dans l’herbier pour la lignée. Le total inclut la réduction et les dépenses de nage, de respiration et de milieu. Les actions ponctuelles comme la ruée restent séparées.
- E permet de suivre aussi les porteurs de branchies. Dans les anciennes parties, chaque organisme et chaque relevé commence avec zéro branchie. Les règles du bassin classique restent inchangées.

## Observer les écosystèmes

Pendant la nage, **E** fige le bassin et ouvre une coupe des trois habitats. Sélectionner Lignée, Brouteurs ou Chasseurs par clic, Tab ou les flèches. E reprend la partie. Les courbes de chaque trait montrent la proportion de porteurs dans le groupe vivant toutes les trois secondes sur trois minutes. Le point vert indique la proportion actuelle. Les anciennes sauvegardes restent lisibles et les nouvelles séries commencent à la reprise.

- La marée dure 90 secondes. La production de plancton est favorisée alternativement dans l’herbier et dans le courant. Chaque pousse consomme une unité de nutriments. Les débris des repas et des morts se décomposent et renouvellent une partie du stock.
- La respiration et la décomposition consomment de l’oxygène. Le plancton et le brassage en rétablissent. Un individu initial à l’arrêt dépense davantage sous 65 % et ne se divise plus sous 38 %. La masse et les branchies modifient ces seuils. Nager augmente la demande en oxygène.
- Les nageoires réduisent la dérive et la dépense dans le courant, mais leur entretien continue en eau calme. La carapace isole du froid. Les températures et les taux sont des paramètres de jeu.
- La lignée échappe aux chasseurs dans tout l’herbier. Les brouteurs trouvent refuge dans les herbes denses à son extrémité gauche. Les chasseurs ont besoin d’au moins cinq brouteurs par chasseur pour se reproduire. Les espèces sauvages peuvent disparaître.

## Première partie

1. Nage avec ZQSD, WASD ou les flèches. Absorbe le plancton vert, attaque les brouteurs dorés au contact et évite les chasseurs rouges. La ruée coûte 6 unités d’énergie et double la morsure. Utilise Espace ou clique dans la direction souhaitée.
2. Explore deux habitats. À gauche, l’herbier abrite la lignée. Le lagon occupe le centre. À droite, le courant dévie les trajectoires et augmente les besoins en énergie. Les nageoires réduisent cet effet. G bascule entre les rendus 2D et 3D du même bassin.
3. À 80 unités, appuie sur R. Une division coûte 45 unités. Le descendant reçoit 40 unités et a 65 % de chances de gagner ou perdre un niveau d’un trait. Tab change d’individu et M regroupe la meute. P ouvre le journal. H affiche les populations sur les trois dernières minutes et les copies des traits au dernier relevé.
4. Appuie sur V avec deux individus en vie. Dans Rivage, clique sur Fonder le village. Le site dépend de ta position à l’ouverture de l’Atlas. L’herbier favorise la culture, le lagon la recherche et le courant la production électrique. V permet de reprendre le contrôle individuel.
5. Les membres vivants de la lignée travaillent selon leurs missions. Commence en mode Auto et surveille les réserves du grenier. La consommation suit les besoins des individus. P suspend la simulation. Le bouton Temps alterne vitesse normale, triple et pause.
6. Construis forge et maison des récits, puis développe l’hydraulique et la mécanisation dans Industrie. Le pacte du delta ouvre le commerce. Appuie sur L pour choisir un contrat avec chacune des deux cités. Les échanges renforcent la confiance.
7. Débloque Convoyeur puis ouvre l’atelier avec **J**. Vérifie que le village livre assez de minerai et que les outils arrivent en sortie. Robotique permet ensuite de compléter le travail des habitants.
8. Dans Orbites, construis le chantier et envoie une sonde. Clique sur le nom d’un monde pour le cibler avant de le coloniser. Déploie les cargos puis la terraformation. Ouvre les routes avec O pour régler les stocks cibles et les produits de retour. Cible l’autre monde et fonde une deuxième colonie. Les marchandises en vol ne sont disponibles qu’à l’arrivée.
9. Dans Fédération, réunis les deux colonies et les peuples du delta puis construis l’anneau solaire. Tu peux continuer en mode libre ou reprendre la nage.

## Vérification

- dotnet build Sporlike.csproj
- dotnet run --project Tests -c Release -- --ecology --campaign --long
- Godot .NET avec les arguments --headless --fixed-fps 60 --script res://Tests/Smoke.gd --quit-after 40

Le premier test de campagne utilise la graine 51. L’option --campaign ajoute les graines 1 à 10. L’option --long prolonge chaque partie de quinze minutes simulées après l’anneau. Les tests de campagne automatisent des décisions dans le modèle C#. Le scénario Godot exerce les changements de vue et les entrées.

## Code

Outpost.cs gère la production planétaire et les vols. SpaceView.cs affiche les routes. Tests/SpaceTests.cs vérifie les stocks, les pannes et les migrations. Diplomacy.cs simule les cités et leurs contrats. CouncilView.cs affiche le conseil. Tests/DiplomacyTests.cs couvre les pénuries, la confiance et les migrations. Tribe.cs gère les habitants, la formation, le travail et les transports. VillageView.cs affiche les trajets et les affectations. Tests/TribeTests.cs vérifie les interruptions, la formation et la reprise des sauvegardes. Behavior.cs gère la mémoire et les ordres. BehaviorView.cs affiche les décisions et les liens. Tests/BehaviorTests.cs vérifie les interactions et compare les trajets à graines identiques. Ecology.cs gère les échanges locaux et la marée. Transect.cs présente les observations. Origins.cs contient le modèle biologique à 60 pas par seconde. Genome.cs conserve les traits en lecture seule. Campaign.cs gère les projets, les métiers, les stocks et les colonies. Workshop.cs gère les installations, les files et la circulation des lots. FactoryView.cs affiche l’atelier. Tests/IndustryTests.cs vérifie les bilans et la reprise après interruption. Observation.cs, Dive.cs et Atlas.cs rendent les trois vues. Bassin.cs distribue les entrées. BasinSimulation.cs garde le mode classique. WorldSeed dans l’inspecteur accepte une graine fixe, zéro lance une nouvelle graine.
