# Sporlike — feuille de route

## Prochaine étape · Partie test, puis 3.3

Avant d’ajouter des systèmes, faire jouer le premier hiver à quelqu’un sans lui expliquer la stratégie. Les questions à relever sont dans le [plan de survie](PLAN_SURVIE.md). La 3.3 (faune évolutive) dépend de la réponse.

## Passe 3.2 · Le premier hiver, la relève · réalisée

Demande de départ : suivre le plan de survie, avec une interface plus lisible, un laboratoire et un sac plus maniables, un arbre d’évolution visuel, des mutations qui passent par la descendance, des modèles plus organiques et un code nettoyé.

- Principe retenu : un corps ne change jamais de son vivant. L’œuf porte tous les choix, donc la reproduction devient indispensable.
- Retour de Mathieu en cours de route : les habitants ne servaient à rien. Ils ont maintenant des métiers, abattent les ressources de l’île et l’explorent.

## Passe 3.0 · Évolution et survie · livrée

Demande de départ : le jeu ressemblait trop à Spore. Il lui faut une identité propre, entre évolution, survie, fabrication et partie sans filet, avec une meute puis une tribu qui se méritent.

- Principe retenu : ce que la créature vit devient ce qu’elle est. Les mutations viennent du vécu et des parents, plus d’une dépense d’ADN. L’ADN ne paie que la forme du corps.
- La goutte et le lagon deviennent un prologue. La cité et l’espace restent la fin de partie.
- Suites possibles : d’autres îles à rejoindre, l’élevage de lignées parallèles, des bâtiments de tribu propres à chaque milieu, l’échange de créatures entre joueurs.

## Passe 2.0 · Monde continu · livrée

Demande de départ : des phases claires à des échelles différentes, un joueur actif du début à la fin, un éditeur, le retour possible dans l’eau et le jeu à deux en local.

- Trois orientations ci-dessous ne valent plus que pour le laboratoire 1.7. Le joueur choisit désormais ses pièces dans l’éditeur (point 2), le jeu commence directement en 3D (point 1) et la coopération locale existe (point 8).
- Suites possibles : d’autres îles à rejoindre à la nage ou en bateau, l’atterrissage sur les planètes éveillées, un éditeur de bâtiments, un échange de créatures entre joueurs.

## Orientations retenues

1. Rendu hybride. Commencer en 2D au stade cellulaire, passer à la 3D pour les créatures et proposer des vues stratégiques aux grandes échelles.
2. Sélection naturelle. À la reproduction, des variations héréditaires apparaissent au hasard. Le milieu et les comportements influencent la survie et le nombre de descendants. Aucun choix de mutation dans la boucle cible.
3. Mort individuelle. Proposer un descendant ou un autre membre vivant de la même espèce. La disparition du dernier individu marque l’extinction.
4. Biologie semi-réaliste. Introduire progressivement énergie, nutriments, masse, oxygène et température. Rendre leurs effets mesurables.
5. Transitions progressives. Conserver le contrôle individuel lors du passage à la gestion collective.
6. Industrie à plusieurs échelles. Construire localement les chaînes physiques et automatiser leur gestion globale.
7. Science-fiction documentaire. Montrer les observations, les filiations et les variations des populations. Privilégier des annotations discrètes et une ambiance contemplative.
8. Solo en premier. Garder la coopération envisageable sans implémenter de réseau à ce stade.

## Passe de détail 0.3 · Écosystèmes · livrée dans la version 1.1

Le numéro 0.3 désigne le chantier du plan initial. La numérotation des versions livrées continue après la campagne 1.0.

- Une marée de 90 secondes module la température, la dérive et la repousse locale du plancton. Les trois réserves de nutriments se reconstituent par apport extérieur et décomposition.
- Les brouteurs et les chasseurs se renouvellent sans réapparition automatique ni quota fixe. Leur énergie, la durée de vie et le milieu limitent la reproduction. La lignée conserve sa limite de 12 individus.
- La coupe du bassin (E) montre les habitats et les fréquences des six traits. H permet de comparer ces fréquences aux effectifs. Un porteur compte une fois, quel que soit le niveau du trait.
- Les scénarios vérifient la mise en réserve, la reproduction en hypoxie, la survie des populations et le compromis énergétique des nageoires. Les fréquences observées mélangent sélection, migrations et hasard. Une simple hausse ne démontre pas à elle seule une adaptation.

### Passe de détail 0.4 · Anatomie · livrée dans la version 1.2

1. Relier la masse, la surface respiratoire et la propulsion à la morphologie héritée. Donner au joueur un budget énergétique par organe dans le journal.
2. Comparer plusieurs lignées dans des milieux différents sur plusieurs générations avec les mêmes graines. Mesurer les descendants survivants, la vitesse et les réserves.
3. Représenter les adaptations en 2D et en 3D, avec une silhouette et une zone de contact cohérentes. Conserver le principe des mutations à la naissance et la compatibilité des sauvegardes.

Le modèle relie les sept traits à la dépense et à la morphologie. B permet d’inspecter chaque spécimen. La simulation reste sur un plan horizontal, même dans la vue 3D. Les essais appariés comparent dix graines à deux concentrations d’oxygène imposées, sans prédation. Ils vérifient un compromis dans ce modèle, sans prédire les fréquences en bassin libre.

### Passe de détail 0.5 · Intelligence et comportements sociaux · version 1.3

- Perception locale, mémoire du dernier repas et d’une alerte, évitement des lieux risqués et fuite précoce après blessure. Le comportement repose sur des règles et des souvenirs temporaires.
- Coordination des attaques, protection des jeunes, confiance, partage de nourriture et transmission de témoignages. La carte I expose les intentions et les liens de la lignée.
- Tests de déplacement avec et sans souvenir, de chasse, de protection, de transfert individuel et de restauration des liens. Un brouteur est déplacé à 530 pixels de son dernier repas, dont la position est maintenue fixe. Le résultat de ce test contrôlé ne permet pas de prédire le gain en bassin libre.

### Passe de détail 0.6 · Vie tribale · version 1.4

1. Relier les postes du village à des membres identifiés, avec compétences et besoins individuels. Préserver leurs liens sociaux.
2. Faire circuler les ressources entre récolte, réserve et atelier, avec des distances et des temps de transport mesurables.
3. Vérifier la réaffectation des tâches lors d’une pénurie, d’une mort ou d’un changement de corps. Préserver les villages des versions précédentes.

La carte du village représente les distances entre cinq sites fixes. Les stocks sont centralisés au grenier. Les missions suivent les individus, leurs besoins, leurs compétences et la confiance acquise dans le bassin. Le tutorat et la transmission familiale prolongent les liens de la passe 0.5. Le plan du village reste distinct de la carte de nage.

### Passe de détail 0.7 · Industrie · version 1.5

1. Permettre l’implantation de machines et d’entrepôts sur plusieurs emplacements, avec des trajets modifiables.
2. Relier les livraisons du village à l’atelier et aux files d’attente locales. Afficher les consommations électriques et les goulots de production.
3. Vérifier les bilans de ressources pendant les pannes, les détours et le remplacement progressif du travail manuel.

La grille de 9 × 6 cases accepte plusieurs lignes. Les machines partagent le grenier avec les habitants. Les lots circulent individuellement dans l’atelier. Les tests couvrent les stocks, les délestages, les détours et la migration des anciens trajets. Les liaisons physiques entre ateliers distants restent à développer.

### Passe de détail 0.8 · Civilisations · version 1.6

1. Donner aux voisins du delta leur propre population, des réserves et des besoins observables.
2. Négocier des contrats dont les livraisons dépendent de la production des deux cités.
3. Tester les conséquences d’une rupture d’approvisionnement sur les réserves et la confiance.

Basalte et Roseaux ont des populations et des stocks agrégés. Chaque cité arbitre entre production et rationnement. Le conseil permet de choisir des accords à prix fixes, de protéger un seuil de vivres et de répondre aux demandes d’aide. Les échanges se règlent directement à échéance. Les négociations de prix et le transport physique entre villes restent à développer.

### Passe de détail 0.9 · Espace · version 1.7

1. Donner aux colonies des besoins et une production locale propres au monde exploré.
2. Permettre le choix des cargaisons et des seuils de départ sur chaque route.
3. Vérifier les bilans pendant le transit, les coupures de courant et la terraformation.

Les serres de Nérée et les fonderies d’Iona alimentent le stock commun par deux routes réglables. La terraformation progresse localement. Les outils accélèrent la production et s’usent. Chaque liaison conserve ses cargaisons lors des pannes et des sauvegardes. Le réseau reste centré sur le monde d’origine, sans route directe entre colonies.

### Prochaine passe 1.0 · Galactique

1. Donner aux membres de la Fédération des objectifs liés aux besoins de leurs mondes.
2. Construire l’anneau solaire par étapes alimentées par les chaînes de production existantes.
3. Automatiser les priorités de ravitaillement et vérifier la reprise après une rupture de production.

## Campagne 1.0 · périmètre jouable

Le [guide de jeu](README.md) décrit les commandes, la sauvegarde et les tests. Les sections historiques ci-dessous conservent les intentions de conception.

| Étape | Dans cette campagne | Limites et suites |
| --- | --- | --- |
| 0.3 | Trois habitats, courants, herbier, relevés de population | Un bassin fixe et plafonds de population |
| 0.4 | Six traits héritables, coût d’entretien et représentation 3D | Mouvement sur un plan. Étendre la morphologie et la profondeur |
| 0.5 | Meute, succession, chasse groupée et transfert individuel | Développer l’apprentissage, la parenté et les comportements sociaux |
| 0.6 | Village, métiers, récoltes saisonnières, artisanat et récits | Six postes agrégés. Relier chaque emploi à un individu |
| 0.7 | Technologies, réseau, atelier orientable et robotique | Une grille avec postes fixes. Permettre l’implantation libre de plusieurs usines |
| 0.8 | Cité, pacte du delta, confiance, commerce et culture | Un partenaire. Ajouter des sociétés indépendantes et des choix de politique |
| 0.9 | Deux mondes, stocks locaux, terraformation et livraisons différées | Une carte orbitale et deux routes prédéfinies |
| 1.0 | Fédération, anneau et poursuite en jeu libre | Fin galactique condensée. Les empires multiples, les autres systèmes stellaires et la coopération restent à développer |

## 0.1 — Stabiliser le bassin existant

Le prototype reste la référence pour les commandes. Les cartes et le gardien sont provisoires. Les tests de simulation couvrent la progression actuelle. La validation visuelle et le ressenti de la nage restent à vérifier.
- Vérifier manuellement le départ, les deux modes de ruée, la pause, le choix au clavier et à la souris, la mort, le gardien et le redémarrage. Utiliser un profil de test pour préserver la mémoire existante.
- Tester en C# les valeurs initiales, la copie du génome lors de Evolve et les seuils de spécialisation. Empêcher la modification externe du tableau Traits.
- Extraire progressivement l’état du bassin et une méthode de simulation à pas fixe. Bassin traduit les entrées en commandes et affiche les résultats. Les effets visuels consomment les événements de la simulation et disposent de leur propre hasard.
- Critère de sortie — à graine et commandes identiques par pas, le même scénario produit le même état avec ou sans particules, à plusieurs fréquences d’affichage. La pause arrête la simulation.

## 0.2 — Une lignée dans un bassin

Proposition pour une session de 10 à 15 minutes. Garder la nage, la ruée, la morsure et le dessin procédural. Distinguer les blessures des réserves d’énergie. Nager et entretenir ses organes coûte de l’énergie. La nourriture permet de survivre, puis de se reproduire. Le joueur observe les variations apparues à la naissance. Une même variation doit pouvoir améliorer la survie dans un milieu et la réduire dans un autre.

- Deux niches dans la même scène — filtrer le plancton en zone abritée ou poursuivre des proies en eau ouverte. Exemple de compromis à tester — les nageoires facilitent la poursuite et rendent les longues traversées plus coûteuses.
- Les brouteurs consomment le plancton et se divisent si leurs réserves le permettent. Les chasseurs ciblent aussi les brouteurs. La nourriture repousse localement. Les populations ne dépendent plus du rang du joueur.
- Conserver le gardien comme danger local facultatif si le mode campagne est choisi. Avant de retirer le plafond de rang, revoir la croissance du rayon et la réduction des dégâts qui atteint 100 % à dix carapaces.
- Sauvegarde versionnée séparée de lignee.cfg — monde, horloge, état du hasard de simulation, organismes, ressources et filiation. Vérifier la reprise en comparant la suite de deux simulations dont une rechargée.
- Critères de sortie — atteindre trois générations par chacune des deux stratégies sur des graines de référence, observer des naissances et de la prédation sans intervention, vérifier les conséquences d’une pénurie. Mesurer les extinctions sur plusieurs graines avant équilibrage.

## 2. Étendre par expériences jouables

Chaque étape conserve un lieu et une population de la précédente. Les conditions proposées sont des voies possibles, à diversifier après validation.

| Étape | Nouvelle décision | Vérification en jeu |
| --- | --- | --- |
| Aquatique | Exploiter les organes hérités pour coloniser un autre biome | Une variante autonome se propage dans un milieu favorable et régresse ailleurs |
| Créature | Explorer seul ou coordonner une meute | Passer à un autre individu sans perdre les liens sociaux ni la descendance |
| Tribale | Répartir les métiers entre culture, récolte et fabrication | Une mauvaise récolte modifie les stocks, les tâches et la survie du village |
| Civilisation | Produire localement ou négocier un approvisionnement | Une chaîne minerai → métal → outils fonctionne avec travailleurs puis machines et convoyeurs. Une panne bloque la production. Deux voies de recherche exigent matériaux, énergie et savoir |
| Spatiale | Installer une colonie, transformer son milieu ou importer ses ressources | Une rupture de fret affecte les stocks locaux et déclenche une réaffectation des robots et cargos |
| Galactique | Déléguer des routes et financer une mégastructure | Le suivi d’un système distant respecte les flux de ressources quand on revient au contrôle local |

## Limites d’architecture

Introduire les recettes avec le premier atelier et la simulation simplifiée des régions lointaines à l’ouverture du deuxième territoire. Comparer ses bilans de population et de ressources à une simulation détaillée. Mesurer le coût des interactions entre animaux avant de remplacer la boucle par paires. Éviter de construire maintenant un moteur universel pour les sept phases.


