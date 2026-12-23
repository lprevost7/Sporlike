# Sporlike · Du bassin aux étoiles

## Version 2.0 · Un monde continu

La version 2.0 ouvre sur un nouveau mode, joué d’un bout à l’autre dans un seul monde 3D. La simulation 1.7 reste disponible dans le menu sous « Version 1.7 (laboratoire) ». Elle n’a pas changé.

### Lancer

- Windows : ouvrir Jouer.cmd.
- macOS : ouvrir Jouer.command. Il cherche Godot .NET 4.7.2 dans Applications et demande le SDK .NET 8.
- Depuis Godot .NET : importer project.godot puis F5.

### Six échelles, une seule créature

| Phase | Échelle | Ce que fait le joueur | Passage |
|---|---|---|---|
| La goutte | 1 mm | Nage vue de dessus, mange, évite plus gros que soi. Les géants du fond sont les voisins de la phase suivante | Taille maximale |
| [Le lagon](Monde-lagon.png) | 20 cm | Nage en 3D, chasse, ramasse les fragments dorés | Grandir, poser des pattes, sortir à pied |
| [Le rivage](Monde-rivage.png) | 2 m | Explore l’île, chasse ou chante avec les espèces, forme une meute. Retour dans l’eau à tout moment | Prendre une braise et choisir où vivre |
| La tribu | 100 m | Récolte, bâtit, siffle les habitants, défend le foyer | Faire grandir le foyer deux fois |
| [La cité](Monde-cite.png) | 1 km | Rallie Basalte et Roseaux par le chant, les dons ou la force | Dessiner le vaisseau et décoller |
| [Les étoiles](Monde-etoiles.png) | 20 000 km | Vole d’un monde à l’autre, ensemence trois planètes, salue deux peuples | Traverser l’anneau d’or |

La caméra recule avec la taille du corps. Aucun passage ne coupe la partie et aucune phase ne se joue dans un menu.

### L’éditeur

**E** l’ouvre à tout moment, sauf en plein combat et braise en main. [L’éditeur](Monde-editeur.png) s’installe dans le décor.

- Tirer les points blancs plie et allonge la colonne. La molette règle l’épaisseur.
- Une pièce se glisse de la palette vers le corps, se déplace, se retourne (flèches) et change de taille (molette ou + et −). Lâchée hors du corps, elle est retirée et son ADN est rendu.
- Ctrl ou Cmd + Z annule, Maj en plus rétablit. Hasard propose un corps payable avec les pièces connues.
- Le même outil sert à dessiner le vaisseau.

### Ce qui change par rapport à Spore

- Toutes les pièces comptent et leur taille aussi. Dans Spore, seule la meilleure pièce de chaque type agit.
- La créature reste jouable et modifiable jusqu’à la fin. Ses statistiques gardent leur effet : le travail accélère la récolte, le charme aide les alliances, la force sert à la guerre.
- Les actions laissent un héritage (Force, Lien, Savoir) qui suit la lignée jusqu’aux étoiles.
- L’eau reste ouverte après la sortie sur terre.
- Le village se pose où on veut et change d’âge sur place.
- Les raids sont rares et annoncés. Les sentinelles d’une planète ne reviennent pas une fois vaincues.
- Plus on s’éloigne d’un monde, plus le vaisseau accélère. Les trajets restent courts.

### Deux joueurs

« Deux joueurs, écran partagé » au menu, ou **F2** en cours de partie. Chacun a sa créature, sa caméra et ses pièces. L’ADN, les découvertes et la croissance sont communs. Chacun son tour dans l’éditeur. Une première manette va au joueur 2, une seconde libère le clavier du joueur 1.

| Action | Joueur 1 | Joueur 2 | Manette |
|---|---|---|---|
| Se déplacer | ZQSD (et flèches en solo) | Flèches | Stick |
| Caméra | Souris | Automatique | Stick droit |
| Mordre, frapper, récolter | Clic (ou G à deux) | Entrée | X ou RT |
| Sauter, monter | Espace | L | A |
| Plonger | C | K | LT |
| Ruée, sprint | Maj | J | B |
| Agir, chanter | F | I | Y |
| Évoluer | E | U | Select |
| Bâtir | B | H | Croix bas |
| Siffler | R | O | LB |
| Priorité, plan suivant | T | P | RB |
| Vue plus loin, plus près | 2 / 1 ou molette | N / M | Croix gauche, haut |

La partie s’enregistre chaque minute, à chaque passage, avec F5 et en quittant, dans user://monde.json. Une nouvelle lignée garde l’ancienne partie dans monde.json.precedente.

### Limites connues

- Une seule île, deux peuples voisins et cinq planètes. On ne se pose que sur le monde d’origine.
- À deux, la sauvegarde replace les deux joueurs côte à côte.
- Le multijoueur est local. Rien n’est prévu pour le réseau.

### Vérifier la 2.0

- Partie complète pilotée par les entrées d’un joueur : `godot --headless --fixed-fps 60 -- --probe=partie`
- Captures de chaque échelle : `godot -- --probe=vues --out=/chemin`

### Code de la 2.0

Le dossier World contient tout le nouveau mode. Game.cs tient la boucle, les passages et les actions. Hero.cs gère un joueur, ses entrées et sa caméra. Fauna.cs gère les espèces et le chant. Town.cs gère les peuples et les bâtiments. Space.cs gère le vol et les planètes. Editor.cs, Design.cs et Sculptor.cs forment l’éditeur, le plan d’un corps et sa mise en volume. Terrain.cs construit l’île. Hud.cs dessine l’interface. Save.cs enregistre. Probe.cs joue la partie de test. Aucun modèle, texture ou son importé : tout est produit par le code, sauf la police Fredoka (licence OFL).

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
