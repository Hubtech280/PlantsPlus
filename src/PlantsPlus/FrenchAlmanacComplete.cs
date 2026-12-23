using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PlantsPlus.Core
{
    internal static class FrenchAlmanacContent
    {
        private sealed record Copy(string Name, string Summary, string Details,
            string Lore, string Recipe = "", string Conversion = "", string Modifiers = "");

        private static readonly Dictionary<string, Copy> Entries = new()
        {
            ["Moon Bloom"] = new("Moon Bloom", "Invoque la lune du toit nocturne, puis disparaît.", "Une fois plantée, termine son invocation et rend tous leurs PV aux plantes encore en vie.|La lune reste sept minutes. Une nouvelle invocation renouvelle sa durée sans créer de seconde lune.|Une lune de sang déjà active n’est pas remplacée.", "Les voisins lui ont demandé de baisser la lumière de la lune. Elle a mal compris et l’a rapprochée."),
            ["Snowy-nut"] = new("Snowy-nut", "Une noix robuste qui se soigne et soigne les plantes voisines quand elle est mordue.", "Gagne une charge à chaque morsure réussie d’un zombie.|À cinq charges, se rend 600 PV et rend 600 PV à chaque plante vivante dans une zone de 3 × 3, puis remet ses charges à zéro.", "Snowy-nut pense qu’un peu de chaleur rend même les journées les plus glaciales plus supportables. Ses amis sont d’accord.", "Lotus des neiges + Noix"),
            ["Doom Sharpshooter"] = new("Doom Sharpshooter", "Lance des aiguilles perforantes qui irradient les zombies.", "Irradie les zombies sensibles à cet effet touchés par ses aiguilles.|Chaque impact a 15 % de chances de déclencher une explosion de Champi-destruction infligeant 1 800 dégâts autour du zombie touché, sans laisser de cratère.", "Il a participé à un tournoi de fléchettes et gagné dès son premier lancer. Les organisateurs se demandent encore quoi faire du mur derrière la cible.", "Champi-destruction + Épicéa Tireur d’Élite"),
            ["Boom-me-not"] = new("Boom-me-not", "Scie les zombies proches et renforce son bouclier grâce aux explosions de cerises.", "Sa scie inflige 8 dégâts toutes les 0,02 s, répartis entre les zombies à portée.|Le début d’une attaque et chaque rotation complète qui suit ont 25 % de chances de déclencher une explosion de Cerise Explosive sur le zombie touché le plus proche.|Une explosion de Cerise Explosive à une case maximum de part et d’autre lui donne 2 points de bouclier. Une explosion de Big Bang Cherry dans cette même zone lui donne 5 points et lui rend tous ses PV.", "Chaque fois qu’un feu d’artifice éclate à proximité, il est ravi. Non parce qu’il aime ça, mais parce qu’il peut enfin faire exploser l’insecte qui l’agaçait sans avoir à prévenir les voisins.", "Saw-me-not + Cerise Explosive"),
            ["Crucible-shroom"] = new("Crucible-shroom", "Tranche les zombies proches avec son épée.", "Lors de la fusion, son coup d’épée déclenche une explosion de Champi-destruction infligeant 1 800 dégâts autour d’un zombie à portée, ou sur sa propre case si aucun n’est à portée. Ne laisse pas de cratère.|Ses coups ordinaires irradient les zombies sensibles à cet effet.", "Il aiguise sa lame avant chaque service. Il le faisait dans la salle de repos, mais le bruit faisait fuir ses collègues. Maintenant, il le fait exprès : le meilleur fauteuil est enfin à lui.", "Champi-destruction + Sword-shroom"),
            ["Barricade-shroom"] = new("Barricade-shroom", "Repousse les zombies avec son bouclier.", "Lors de la fusion, son coup de bouclier déclenche une explosion de Champi-destruction infligeant 1 800 dégâts autour du zombie le plus proche à portée, ou sur sa propre case si aucun n’est à portée. Ne laisse pas de cratère.|Ses coups ordinaires irradient les zombies sensibles à cet effet.|Renvoie les projectiles ennemis en ne subissant que la moitié de leurs dégâts. Sa charge repousse les zombies à portée de 1,5 case, résiste à l’écrasement et réduit les dégâts subis de 95 % pendant 1,5 s.|Sa charge peut détruire les signaux rouges, rembourser 100 soleils et restaurer 90 % de la recharge de la carte d’origine.", "La ville l’a engagé pour dégager le parcours du défilé. Il a demandé quelle portion devait rester intacte après son passage. Personne n’avait pensé à le préciser dans le contrat.", "Shield-shroom + Champi-destruction"),
            ["Doomblock"] = new("Doomblock", "Sacrifie ses propres PV pour arrêter les zombies et irradie ceux qui survivent à ses attaques.", "Échange ses propres PV contre des dégâts de contact. Les zombies survivant au contact sont irradiés.|À sa mort, déclenche une explosion de Champi-destruction sur sa case, sans laisser de cratère.", "Doomblock ne manque jamais une séance de musculation des jambes. Selon lui, la pelouse a besoin de quelqu’un qui sait rester parfaitement immobile.", "Champi-destruction + Bam'bou"),
            ["Doom Lithops"] = new("Doom Lithops", "Invoque des Champis-destruction miniatures sous les zombies proches.", "Chaque contact déclenche une petite explosion qui inflige des dégâts aux zombies proches sur la même ligne.|Chaque contact a 15 % de chances de déclencher une véritable explosion de Champi-destruction infligeant 1 800 dégâts.", "Il collectionnait autrefois les cailloux. Les petits champignons violets se sont révélés bien plus intéressants.", "Lithops + Champi-destruction"),
            ["Bromine-shroom"] = new("Bromine-shroom", "Déclenche une explosion rouge de Champi-destruction.", "Les zombies qui survivent à l’explosion sont irradiés et maudits.", "Il soutient que le nuage rouge était intentionnel. Le magasin de peinture refuse toujours de reprendre les autres échantillons.", "Champi-destruction + Champi-destruction"),
            ["Maize-pult"] = new("Maize-pult", "Lance des paires de grains de maïs ou de morceaux de beurre, et parfois des épis explosifs.", "60 % de chances de lancer deux grains de maïs, 30 % de chances de lancer deux morceaux de beurre à la suite et 10 % de chances de lancer un épi.|Les épis infligent 100 dégâts aux zombies dans une zone de 3 × 3 autour de leur point d’impact.", "Il insiste sur le fait que deux grains constituent une portion raisonnable. Son budget beurre semble indiquer le contraire.", "Catapulte de maïs + Catapulte de maïs"),
            ["Delux Mortar"] = new("Delux Mortar", "Déclenche un barrage de pastèques dorées et de diamant sur une cible choisie.", "Lance un barrage de pastèques sur la cible choisie. Un projectile sur trois est une pastèque de diamant, qui applique le froid pendant 10 s.|Donne-lui un Haricot doré durant sa recharge pour le rendre immédiatement prêt à tirer.|Les pastèques qui touchent le sol produisent une pièce d’or.", "Il a un jour tenté de compter sa fortune, mais son comptable confondait sans cesse les munitions et les économies.", "Melon Mortar + Champi-glace doré", Modifiers: "Barrage doré : les impacts des pastèques affectent toute la pelouse. Donner un Grain de café pendant un barrage actif ajoute deux pastèques supplémentaires.|Ciblage diamant : deux pastèques sur trois deviennent des pastèques de diamant et le barrage cible le zombie ayant le plus de PV actuels, armure comprise."),
            ["Cherrytron-wood"] = new("Cherrytron-wood", "Améliore les projectiles compatibles qui le traversent.", "Les projectiles compatibles deviennent leurs variantes cerise. Un pois cerise devient un projectile cerise explosif.|Un projectile cerise explosif est consommé pour invoquer un mini-drone cerise.|Chaque traversée n’améliore le projectile que d’une seule étape.", "Il tient le stand de fruits le plus rapide de la pelouse. Les clients n’ont même pas besoin de s’arrêter.", "Jalawood + Aimant cerise"),
            ["Doombuster"] = new("Doombuster", "Détruit les tombes et déclenche une explosion de Champi-destruction.", "L’explosion ne se déclenche que lorsqu’il a fini de détruire une tombe.", "Doombuster appelle ça du travail de nuit au calme. Les voisins lui ont demandé de définir « au calme ».", "Champi-destruction + Dévoreur de tombes"),
            ["Aloe Winter"] = new("Aloe Winter", "Lance des cristaux de glace plus puissants lorsqu’il dispose de charges.", "Sans charge, lance un petit cristal qui ralentit et peut finir par geler les zombies.|Avec une charge, lance un gros cristal qui gèle à l’impact. Les zombies immunisés au gel sont ralentis à la place.", "Aloe Winter réserve ses gros cristaux aux grandes occasions. Sur cette pelouse, il y en a étonnamment souvent.", "Aloe Aqua + Champi-glace"),
            ["Plead-shroom"] = new("Plead-shroom", "Défend sa case tout en tirant des pois.", "Tire cinq pois pendant son attaque de fusion et un à chaque attaque normale.|Chaque élimination ajoute 5 % de ses PV de base et 15 % de la vitesse de base des pois, mais réduit ses dégâts de base de 5 % par élimination.", "Plead-shroom a demandé un instant pour plaider sa cause. Il a apporté son bouclier au cas où le jury s’impatienterait.", "Shield-shroom + Pisto-pois"),
            ["Spare-shroom"] = new("Spare-shroom", "Combine les coups d’épée et des salves de pois de plus en plus larges.", "Tire cinq pois pendant son attaque de fusion. Les attaques normales commencent à un pois.|Chaque élimination ajoute 10 % des dégâts de base et un pois par attaque normale, jusqu’à quatre, mais réduit la cadence de mêlée de 5 % de sa valeur de base.", "Spare-shroom garde un pois de secours dans chaque poche. Au début, c’était l’épée qui pesait le plus lourd.", "Sword-shroom + Pisto-pois"),
            ["Eradicator Drone"] = new("Eradicator Drone", "Survole la pelouse et accumule des points pour renforcer son souffle de Champi-destruction.", "Clique sur le drone pour changer de mode. Il plonge vers les zombies dans une zone de 3 × 5 et déclenche son explosion près de la cible.|Absorption : toutes les 5 s, inflige 300 dégâts sur 3 × 3 cases, applique Smolder et Doomed. Les zombies condamnés subissent 50 % de dégâts de plus du Champi-destruction et de ses fusions.|Gagne 1 point par élimination en Absorption, ou 2 si la cible était déjà sous Smolder avant le souffle.|Release : toutes les 30 s, inflige 1 800 dégâts de Champi-destruction et applique Smolder. Dépense ses points pour ajouter 100 dégâts par point.", "Eradicator Drone adore partager ses passions. Son art préféré, ce sont les explosions : aux plantes la théorie, aux zombies la démonstration.", "Bombe cerise + Fallout Blover"),
            ["Hex-Magnet"] = new("Hex-Magnet", "Attire et relance six objets métalliques, et accélère la recharge des aimants proches.", "Stocke un objet sur la tête, deux sur chaque bras et un dans le dos. Peut relancer les objets attirés.|Réduit le délai d’attraction des Triple Magnet et des Champis-aimants proches.", "Hex-Magnet a essayé de tenir un bureau des objets trouvés. Les clients ont arrêté de venir quand il a changé sa manière de leur rendre leurs affaires.", "Triple Magnet + Triple Magnet"),
            ["Tectonic-nut"] = new("Noix tectonique", "Attire et relance les projectiles alliés comme Gravi-nut.",
                "Stocke jusqu’à 40 projectiles. Résiste à l’écrasement et crève les pneus au contact.|Inflige 100 dégâts aux zombies qui la mordent, et 50 % de dégâts en plus aux cibles en armure et aux véhicules.", "Le Zomboni a envoyé à la Noix tectonique une facture pour quatre pneus. Elle en a renvoyé deux et a demandé une réclamation écrite pour les deux autres.", "Noix gravitationnelle + Noix piquante d’obsidienne"),
            ["Squash-me-not"] = new Copy("Squash-me-not", "Écrase les zombies, puis continue de les scier.", "Après l’impact, reste en place 2 secondes et inflige 20 dégâts toutes les 0,2 s dans une zone de 3 × 3.", "Squash-me-not a entendu l’arbitre siffler la fin du match. Sa scie, non.", "Courge + Saw-me-not"),
            ["Seablock"] = new("Bambou marin", "Bloque les zombies sur terre comme dans l’eau.",
                "Se plante dans l’eau sans Nénuphar.|Au contact, échange ses PV contre des dégâts, comme Bam’bou.",
                "Le maître-nageur a demandé à Bambou marin de libérer le couloir de nage. Bambou marin lui a demandé par quels zombies commencer.", "Champi-marin + Bam’bou"),
            ["Pumblock"] = new("Citrouille-bambou", "Protège la plante à l’intérieur et percute les zombies comme un Bambou.",
                "Résiste à l’écrasement. Au contact, échange ses PV contre des dégâts, comme un Bambou.", "La Citrouille-bambou croyait que garder un bébé, c’était s’asseoir dessus. Depuis, on lui demande de s’asseoir autour.", "Citrouille + Bambou"),
            ["Sunbuster"] = new("Croque-soleil", "Produit du soleil comme un Tournesol sur une case libre.",
                "Posé sur une tombe, il la dévore puis lâche un gros soleil de 50.", "Croque-soleil fait toujours du bénévolat au centre de réhabilitation pour zombies. Cette fois, on lui a demandé d’apporter des fleurs et de ne pas manger les pierres tombales.", "Tournesol + Dévoreur de tombes"),
            ["Sunny Lithops"] = new("Lithops solaire", "Fait surgir des piques sous les zombies et produit comme un Tournesol.",
                "Chaque attaque lâche un petit soleil de 15.", "On le prend pour un caillou jusqu’à ce qu’il produise du soleil.", "Tournesol + Lithops"),
            ["Harvester-shroom"] = new("Champi-récolteur", "Absorbe les soleils dans une zone de 5 × 5.",
                "Paie 1 000 pièces pour récupérer la réserve avec 25 % de bonus.|Chaque retrait peut lâcher une Pièce solaire d’argent (15 %) ou d’or (5 %). À la collecte, elle donne une pièce et un soleil de 15 ou de 50, respectivement.", "Le Champi-récolteur ne facture pas les dépôts. En revanche, il tient à ce que tu arrêtes de l’appeler « tirelire ».", "Champi-prêteur + Champi-aube"),
            ["Sunny Block"] = new("Bambou solaire", "Bloque les zombies et produit du soleil comme un Tournesol.",
                "Lâche 15 soleils chaque fois qu’il perd des PV et 50 à sa mort.", "Même sous pression, il voit le bon côté des choses.", "Bambou + Tournesol"),
            ["Pay-me-not"] = new("Pay-me-not", "Fait tomber une pièce d’argent tous les quatre coups.",
                "Chaque zombie éliminé a 15 % de chances de lâcher une pièce d’or et 0,5 % de lâcher un diamant.", "Le travail mérite toujours salaire.", "Souci + Saw-me-not"),
            ["Charm-pult"] = new("Chou-charme", "Ses choux ont 50 % de chances d’hypnotiser le zombie à l’impact.",
                "À la première morsure, hypnotise l’attaquant et redevient un Chou-pulteur.", "Ses choux savent se faire des amis.", "Champi-hypno + Chou-pulteur"),
            ["Sunset Orchid"] = new("Orchidée du couchant", "Produit du soleil comme un Tournesol.",
                "Toutes les 35 secondes, sa vague augmente de 25 % la production de soleil des fusions de Tournesol sur sa ligne pendant 10 secondes.", "Elle réserve sa lumière la plus chaude à la fin de la journée.", "Tournesol + Orchidée Boréale"),
            ["Entrance-nut"] = new("Noix-entrée", "Bloque les zombies et invoque un Zombie à boîte mystère hypnotisé toutes les 30 secondes.",
                "Chaque morsure a 4 % de chances d'hypnotiser l'attaquant.|Les spores du Champi-trippant rendent 100 PV. Réunir les sept couleurs rend tous ses PV et invoque un zombie Grande-noix hypnotisé au hasard, hors Purgatoire et Odyssée.",
                "Noix-entrée tient la porte. Sa liste d'invités change chaque fois que les lumières changent de couleur.", "Champi-hypno + Grande-noix"),
            ["Grave Casher"] = new("Croque-tombe", "Mange une tombe et rapporte 3 000 pièces une fois le repas terminé.",
                "", "Les autres plantes déposent des fleurs sur les tombes. Croque-tombe préfère laisser un reçu.", "Souci + Dévoreur de tombes"),
            ["Hypno Cannon"] = new("Canon-hypno", "Lance des épis explosifs qui rallient les zombies à votre camp.",
                "À l'impact, hypnotise 75 % des zombies dans une zone de 3 × 3 cases avant l'explosion. Les zombies convertis sont épargnés ; les ennemis restants subissent les dégâts.|Après une morsure, hypnotise l'attaquant et redevient un Canon-épi normal.",
                "Canon-hypno assure que ses invitations sont parfaitement ordinaires. Canon-épi aimerait savoir pourquoi les invités arrivent toujours du mauvais côté de la pelouse.", "Champi-hypno + Canon-épi"),
            ["Enhance-shroom"] = new("Champi-renfort", "Hypnotise le zombie qui le mord, le soigne et le protège.",
                "Robustesse : 300. Réduction de dégâts : 50 %.|La première morsure réussie hypnotise le zombie et restaure toute sa vie ainsi que ses armures encore présentes.|Il reçoit 50 % de réduction de dégâts tant qu'il reste hypnotisé. Ne se cumule pas ; les dégâts fixes ignorent cette protection. Les immunités natives à l'hypnose restent actives.|Après la morsure, devient un Champi-hypno normal.|Champi-hypno doré + Champi-renfort donne Champi-impératrice.",
                "Champi-renfort offre toujours une seconde chance aux visiteurs. Il offre aussi un bilan de santé complet. La plupart des visiteurs ignoraient que les deux étaient compris dans le déjeuner.", "Champi-hypno + Champi-hypno"),
            ["Chrono Fruit"] = new("Chrono-fruit", "Chrono-fruit tire des étoiles temporelles dans cinq directions et invoque un Fruit-ombre distinct sur la case visée.",
                "Dégâts : 40 par étoile, doublés contre le métal ; robustesse : 300.|Chaque autre Chrono-fruit du même réseau magnétique ajoute une étoile par direction, jusqu'à cinq au total, ou neuf avec une Citrouille étoilée.|Cliquer sur lui puis sur une case, même occupée, invoque un Fruit-ombre pendant dix secondes. Recharge de dix secondes après placement ; annuler ne consomme rien.|Fruit-ombre est une plante distincte avec sa propre carte, sa prévisualisation et son entrée. Il recopie les salves du porteur, applique le décalage temporel et n'ajoute pas de connexion magnétique.|L'ornement de tête regagne sa taille pendant la recharge ; les lames lumineuses indiquent une connexion avec un autre Chrono-fruit.",
                "Chrono-fruit affirme qu'il n'est jamais en retard. Si vous le voyez ailleurs, c'est son assistant. Si vous voyez deux assistants, cessez de demander l'heure.", "Étoile aimantée + Dispositif temporel, plante ou objet lâché par un zombie"),
            ["Shadow Fruit"] = new("Fruit-ombre", "Fruit-ombre recopie les salves temporelles de Chrono-fruit depuis sa propre position.",
                "Dégâts de base : 40 par étoile, doublés contre le métal ; robustesse : 300.|Plante distincte avec sa propre carte et sa prévisualisation. Dure dix secondes et peut apparaître sur une case occupée sans remplacer ses plantes.|Tire dans cinq directions avec le nombre d'étoiles et les dégâts du porteur. Applique le décalage temporel.|Ne crée pas de clone et n'augmente pas les connexions magnétiques. Sans porteur, tire une étoile par direction.",
                "Fruit-ombre apprécie d'avoir son nom, son portrait et sa place dans l'almanach. Il aimerait seulement que le rendez-vous dure plus de dix secondes.", "Créé par Chrono-fruit"),
            ["Turnabout-shroom"] = new("Champi-revirement", "Champi-revirement fait rebondir les ennemis comme les zombies hypnotisés et peut convertir ceux qu'il projette.",
                "Projette les zombies terrestres proches de sa ligne de 1,5 case vers la droite, même les alliés hypnotisés. Se repose ensuite 5 secondes.|Chaque ennemi effectivement projeté a 25 % de chance d'être hypnotisé ; les immunités habituelles s'appliquent.|Les alliés gagnent du terrain grâce au bond, sans bonus permanent de vitesse. Impossible à voler par les zombies à l'élastique.",
                "Champi-revirement discutait autrefois avec les visiteurs de la direction à prendre. Maintenant, il leur propose d'essayer le ressort. Ils comprennent généralement son point de vue en redescendant.", "Champi-hypnose + Champi-bond"),
            ["Rain-shroom"] = new("Champi-pluie", "Champi-pluie lance des gouttes d'eau et dépense des charges de glace pour projeter des glaçons plus puissants.",
                "S'empile jusqu'à trois sur une case. Immunisé au gel et à la glaciation.|Gagne 1 charge avec une boule de neige, 1 avec un trident de neige et 15 avec Champi-glace. Pot Glacé donne une charge toutes les 5 s à chaque Champi-pluie planté dedans.|Avec une charge, remplace une goutte par un glaçon et consomme exactement une charge : dégâts du projectile doublés, refroidissement profond et 40 points de cryogénie.|Le refroidissement profond ralentit aussi les Légionnaires du givre ; les Zombonis sont immunisés. Inflige quatre fois plus de dégâts aux zombies gelés.",
                "Il a pris son parapluie. La météo venait de l'intérieur de son panier.", "Champi-lob + Aloe Aqua"),
            ["Big Crunchweed"] = new("Herbe du Grand Écrasement", "Repousse les zombies avec des attaques de contact explosives et peut libérer un mini Grand Écrasement.",
                "À chaque attaque qui touche, 35 % de chances de libérer le bébé sauteur : six sauts vers l'avant, explosions à l'atterrissage et douze fragments cosmiques au dernier saut.|Le bébé inflige un huitième des dégâts du Grand Écrasement. Autres statistiques de l'Herbe-écraseuse.",
                "Elle appelle cela une petite expérience de jardinage. Le jardin a demandé un deuxième avis.", "Grand Écrasement + Herbe épineuse"),
            ["Lureweed"] = new("Herbe-leurre", "L'Herbe-leurre blesse les zombies qui marchent dessus et double ses dégâts de contact contre ceux qui portent du métal.",
                "Inflige 40 dégâts de contact au lieu de 20 tant que la cible porte un casque, un bouclier ou un outil métallique reconnu, encore équipé et intact.|Le bonus cesse si l'équipement est détruit ou retiré. N'arrache, ne vole et ne stocke aucun équipement.",
                "Sa pancarte indique STATIONNEMENT GRATUIT, pas PERÇAGE GRATUIT. Les seaux demandent réparation.", "Herbe épineuse + Champi-aimant"),
            ["Bolt-shroom"] = new("Champi-volt", "Champi-volt lance des spores électriques qui peuvent transmettre un éclair à un deuxième zombie.",
                "S'empile jusqu'à trois sur une case. Lance ses tirs en cloche sur les zombies de sa ligne.|Chaque impact a 20 % de chances d'électrocuter l'autre zombie hostile le plus proche, à moins de 1,6 unité de la victime.|L'éclair inflige les mêmes dégâts que le projectile et ne peut pas en déclencher un autre.",
                "On lui a conseillé de garder les pieds sur terre. Il a acheté un panier et complètement mal compris la consigne.", "Électronion + Champi-lob"),
            ["Mini Garlic"] = new("Mini-ail", "Mini-ail fait changer de ligne aux zombies qui le mordent et perd au maximum 10 PV par morsure.",
                "S'empile jusqu'à trois sur une case.|Les zombies qui le mordent changent de ligne. Chaque morsure retire au maximum 10 PV ; ce plafond ne couvre pas toutes les formes de dégâts.|Plante basse : évite les projectiles tirés en ligne droite.",
                "Mini-ail a préparé une pancarte : PAR ICI. Personne ne peut la lire à travers ses larmes.","Petit Champi + Ail"),
            ["Bamblocky"] = new("Bamblocky", "Bamblocky arrête les zombies en échangeant ses propres PV contre des dégâts de contact.",
                "S'empile jusqu'à trois sur une case. Immunisé à l'écrasement.|Au contact, élimine un zombie dont les PV ne dépassent pas les siens et perd autant de PV que cette victime en possédait.|Si le zombie a plus de PV, inflige des dégâts égaux à ses propres PV restants et se détruit.|Les autres plantes ne peuvent pas absorber les dégâts à sa place.",
                "Bamblocky n'est pas petit. Il garde simplement le reste de sa taille pour les urgences.","Petit Champi + Bam'bou"),
            ["Flashpoint-shroom"] = new("Champi-point éclair", "Champi-point éclair tire les projectiles de la Mitrailleuse Apocalypois et ajoute une spore glacée avec 20 % de chances à chaque tir.",
                "Dès qu'il prend peur, s'autodétruit, gèle les zombies hostiles à l'écran pendant 4 s et brûle sa ligne comme un Piment.|Dans les 5 x 5 cases autour de lui, Champi-rafale, Champi-véloce et Champi-vélocissime gagnent 25 % de dégâts et de cadence.|Les auras ne se cumulent pas ; le bonus disparaît hors de portée. Autres statistiques identiques à Champi-rafale.",
                "Champi-point éclair garde un extincteur et une couverture près de lui. Aucun des deux n'est pour lui.","Champi-rafale + Piment stalactite"),
            ["Stormion"] = new("Stormion", "Stormion frappe jusqu'à trois zombies proches avec des éclairs qui peuvent rebondir vers d'autres cibles.",
                "Carte d'amélioration à planter sur Électronion, jamais sur une case vide. Disponible dans la colonne des améliorations du Toit nocturne.|Choisit les trois zombies hostiles les plus proches dans un carré de 5 x 5 centré sur lui.|Chaque branche rebondit deux fois au maximum vers la cible hostile pas encore touchée la plus proche, à moins de 1,6 unité du dernier impact. Chaque rebond inflige la moitié des dégâts initiaux : 100, 50, 50 sans bonus.|Chaque zombie ne reçoit qu'un impact par salve, toutes branches confondues : neuf cibles maximum.",
                "Stormion a vérifié la météo. Trois risques d'orage, tous en même temps.","Carte d'amélioration sur Électronion"),
            ["Shrapnel-shroom"] = new("Champi-shrapnel", "Champi-shrapnel s'empile jusqu'à trois sur une case comme Petit Champi et lance des éclats toxiques perforants. Son tir spécial peut transformer une victime empoisonnée en nuage toxique ou en trou noir.",
                "Ultimizer : fusion de Champi-stalactite Gatling SP et d'Orbiteur d'Axions. Coût, recharge, robustesse, dégâts de base et cadence identiques au premier.|Conserve trois tirs ordinaires puis un tir spécial, la perforation et le modificateur de division des projectiles. Le poison remplace la glace : chaque impact non mortel empoisonne pendant 10 s et ajoute 5 points de poison.|Les cibles déjà empoisonnées subissent le bonus de dégâts du SP. Le tir spécial conserve ses dégâts de base x12 et inflige x48 sur une cible déjà empoisonnée.|Si le tir spécial tue directement un zombie déjà empoisonné avant l'impact : 75 % de chances de créer un nuage toxique du jeu, 25 % de créer le trou noir d'Orbiteur d'Axions à la place. Jamais les deux.|Aucun déclenchement sur un tir ordinaire, une victime sans poison préalable, une cible survivante ou des dégâts de poison ultérieurs.",
                "Champi-shrapnel colle une tête de mort sur chaque caisse, puis une deuxième pour être clair. Orbiteur d'Axions a demandé un manuel de sécurité. Il a reçu une troisième tête de mort.", "Champi-stalactite Gatling SP + Orbiteur d'Axions"),
            ["Flurry-shroom"] = new("Champi-rafale", "Champi-rafale accélère comme Champi-véloce, tire des pois gelés et gèle les zombies proches lorsqu'il prend peur.",
                "Conserve l'accélération, la peur et le rétablissement natifs de Champi-véloce.|Tire les projectiles du Pois Geleur avec leur ralentissement habituel.|À chaque passage en état de peur, gèle les zombies hostiles dans les 5 x 5 cases centrées sur lui pendant 4 s. Une seule impulsion par épisode de peur.|Statistiques de carte identiques à Champi-véloce. Fusionner celui-ci avec Champi-glace, ou Champi-peureux glacé avec Pisto-pois.",
                "Champi-rafale avait promis une petite brise. Le bulletin météo est maintenant sous la neige, et il préfère ne pas sortir pour le vérifier.", "Pisto-pois + Champi-peureux + Champi-glace"),
            ["Speediest-shroom"] = new("Champi-vélocissime", "Champi-vélocissime tire deux fois : le premier tir apporte la moitié du bonus de vitesse habituel, le second l'apporte entièrement.",
                "Deux tirs espacés de 0,15 s. Premier gain de vitesse natif x0,5, deuxième gain x1, sans dépasser la limite d'origine.|Conserve la peur, le rétablissement et les statistiques de carte de Champi-véloce.|Prendre peur annule le second tir en attente.",
                "Champi-vélocissime est arrivé en avance à sa fête surprise. Deux fois. Ses amis cherchent encore quelle arrivée célébrer.", "Champi-véloce + Pisto-pois"),
            ["Repeatato Mine"] = new("Mine Répétato", "Mine Répétato reprend les capacités de la Mine Patapois et tire deux fois de suite.",
                "Deux tirs espacés de 0,15 s par attaque, avec les dégâts de la Mine Patapois.|Conserve la maturation, l'accélération à l'approche des zombies et l'explosion de la plante d'origine.|Les statistiques de carte restent celles de la Mine Patapois.",
                "Mine Répétato vérifie toujours tout deux fois : les zombies, la mèche et la signature au bas de ses lettres. Son fournisseur de stylos est ravi.", "Pisto-pois + Mine Patapois"),
            ["Spruce Pot"] = new("Pot d'Épicéa", "Pot d'Épicéa accueille une plante et renforce les fusions de l'Épicéa Tireur d'Élite plantées dedans.",
                "Permet de planter sur une case de toit.|La plante à l'intérieur gagne 25 % de dégâts et de cadence si elle appartient à la famille des fusions de l'Épicéa Tireur d'Élite. La Baliste d'Épicéa est exclue.|Aucun bonus aux voisines ou aux autres familles. Les bonus ne se cumulent pas.|Le bonus cesse si la plante quitte le pot ou si le pot meurt, sans changement permanent des statistiques.",
                "Pot d'Épicéa a réglé chaque grain de terre à l'angle parfait. Son locataire a demandé un coussin. Il lui a proposé une aiguille de pin parfaitement calibrée.", "Épicéa Tireur d'Élite + Pot de Fleurs"),
            ["Tachyon Collider"] = new("Collisionneur de Tachyons", "Collisionneur de Tachyons tire dans les deux sens. Avec une fusion de Planterne, le rayon de Séparateur de Photons remplace ses projectiles et refroidit les zombies.",
                "Ultimizer : un rang au-dessus des Odyssées fortes. Coûte 1 000 soleils.|Tire une aiguille d'Épi-nator devant et deux successivement derrière toutes les 1,5 s : 300 dégâts chacune et effets habituels des aiguilles. Les tirs arrière rebondissent au bord de l'écran et reviennent, comme ceux de Pisto-double.|Une fusion de Planterne sur la même ligne active un laser glacé sur l'ennemi le plus proche : 600 dégâts/s et refroidissement, sans rayon de liaison.|Toutes les 200 éliminations personnelles, déclenche un ultime de 6 s. Le compteur violet conserve le surplus ; deux ultimes ne peuvent pas se chevaucher.|Sans fusion de Planterne : deux aiguilles devant et quatre derrière toutes les 0,3 s. Avec une fusion : deux rayons traversants à 1 500 dégâts/s chacun, avec refroidissement.|Poser une fusion de Planterne pendant les salves ultimes transforme uniquement son côté en rayon. L'autre continue à tirer. Le chrono ne repart pas à zéro ; l'ultime suivant réévalue la ligne.",
                "Collisionneur de Tachyons assure que ses expériences sont parfaitement sûres. Il a même les papiers pour le prouver, signés demain après-midi. L'inspectrice aimerait comprendre pourquoi sa signature figure déjà dessus.", "Séparateur de Photons + Épi-nator"),
            ["Solstice-shroom"] = new("Champi-solstice", "Champi-solstice projette les zombies et donne 25 soleils pour chacun d'eux.",
                "Repousse les zombies terrestres proches de sa ligne d'une case et demie, puis se repose 5 s.|Fait tomber un soleil de 25 par zombie réellement repoussé. Trois zombies rapportent donc 75 soleils.|Ne produit pas de soleil passivement. Ne peut pas être emporté par un Zombie à l'élastique.",
                "Champi-solstice a tout prévu pour le jour le plus long de l'année : petit-déjeuner au jardin, baignade, pique-nique, puis promenade avant le coucher du soleil. Chaque année, il en reste au petit-déjeuner. Il aime beaucoup le petit-déjeuner.", "Champi-bond + Tournesol"),
            ["Bamboom"] = new("Bamboom", "Bamboom percute les zombies comme Bam'bou, se soigne avec les explosions de cerise proches et explose à sa mort.",
                "Conserve les attaques de contact de Bam'bou et leur consommation de PV.|Une explosion de Cerise Explosive dans les 3 x 3 cases autour de lui rend 500 PV, sans dépasser ses PV maximum.|À sa mort, explose pour 1800 dégâts. Le retirer à la pelle ou le fusionner ne déclenche pas l'explosion.",
                "Bamboom s'occupe du feu d'artifice. Il a trié les couleurs, vérifié les mèches et préparé un petit discours. Personne n'a demandé de discours. Il le répète quand même, tout bas, pendant que les autres comptent à rebours.", "Bam'bou + Cerise Explosive"),
            ["Ceasarweed"] = new("Ortie de César", "Ortie de César lance davantage de salades lorsque des projectiles manquent leur cible.",
                "Lance 1 salade, plus le nombre de salades ratées à la salve précédente, jusqu'à 10. Les autres projectiles lobés ratés ajoutent aussi une salade.|Chaque salade touchée immobilise le zombie dans du beurre pendant 4 s.|Les zombies ordinaires et les Zombonis l'ignorent. Les Gargantuas peuvent l'attaquer.",
                "Ortie de César a apporté le déjeuner pour tout le monde. Personne n'a demandé à être resservi.", Conversion: "Herbe à clous <-> Lance-melon"),
            ["Solar Firnace"] = new("Four Solaire", "Four Solaire produit du soleil jusqu'à la fin de son compteur. Cliquez dessus pour prolonger sa durée.",
                "Un clic coûte 100 soleils et ajoute 45 s. Chaque prolongation coûte 50 soleils de plus.|Protège la plante sous lui du gel causé par la neige.|Reprend sa forme de Four Polaire quand le compteur atteint zéro.",
                "Son réveil sonne chaque matin. Il le paie pour revenir plus tard.", "Four Polaire + Tournesol"),
            ["Lotus Pumpkin"] = new("Citrouille Lotus", "Citrouille Lotus protège une plante et la soigne lorsqu'elle a assez de charges.",
                "Gagne des charges avec le temps et lorsqu'elle perd des PV.|À 5 charges, soigne la plante à l'intérieur de 600 PV maximum. Ne se soigne pas elle-même.",
                "Citrouille Lotus a toujours un pansement dans sa poche. Une poche ? Oui, sous la feuille. Non, pas celle-là.", "Citrouille + Lotus de Neige"),
            ["Bambnut"] = new("Bamb-noix", "Bamb-noix bloque les zombies et riposte lorsqu'ils le touchent.",
                "Plante défensive.|Contre-attaque les zombies qui le heurtent ou le mordent.",
                "Bamb-noix suit des cours de bambou depuis six mois. Il maîtrise déjà la leçon numéro un : ne pas plier.", "Bambou + Noix"),
            ["Iceberg-shroom"] = new("Champi-iceberg", "Champi-iceberg gèle les zombies deux fois plus longtemps que Champi-glace.",
                "Gèle les zombies pendant 8 s.|Les zombies immunisés au gel sont ralentis de 50 % pendant 8 s.",
                "Son chapeau ne rentre plus dans le réfrigérateur. Depuis, c'est le réfrigérateur qui vient chez lui.", "Champi-glace + Champi-glace"),
            ["Witchfire Pumpkin"] = new("Citrouille Sorcière", "Citrouille Sorcière renforce sa plante, puis la sacrifie pour déclencher deux explosions.",
                "Avant l'allumage : dégâts de la plante terrestre à l'intérieur x2, soins de 50 PV/s et dégâts de zone sur 1 x 1 égaux au tiers de ses dégâts.|Une fois allumée, sacrifie la plante et déclenche Champi-mort et Jalapeño : 1800 + 10 x énergie chacun.|Le sacrifice rapporte de l'énergie selon le coût de la plante. Les fusions de Champi-mort et Jalapeño rendent leur carte et rapportent 3600 énergie.|Gagne aussi de l'énergie grâce aux zombies enflammés ou irrités tués et aux explosions de Champi-mort proches.|À sa mort, déclenche les deux explosions sans sacrifier de plante.",
                "Sa recette de soupe est un secret de famille. On connaît tout de même un ingrédient : il faut une grande marmite.", "Citrouille Pyro + Citrouille Maudite",
                Modifiers: "Grenades : lance une bombe Champi-mort sur chaque ligne à la place de l'explosion locale.|Radiation : 100 dégâts toutes les 0,2 s autour d'elle. Les éliminations augmentent les dégâts et la portée."),
            ["Nutty Sharpshooter"] = new("Épicéa Blindé", "Épicéa Blindé tire des aiguilles qui transpercent et repoussent les zombies.",
                "Les aiguilles traversent une cible et repoussent les zombies touchés d'une demi-case.|N'ignore plus les armures de type 2.|Immunisé au gel et à la glaciation.",
                "Il a demandé une coque avec une fenêtre. Noix lui a proposé deux trous pour les yeux. Marché conclu.", "Épicéa Tireur d'Élite + Noix"),
            ["Inferno Torchflower"] = new("Tournesol Infernal", "Tournesol Infernal stocke le soleil une fois allumé. Cliquez dessus pour récupérer sa réserve.",
                "Avant l'allumage, produit du soleil normalement.|Chaque ligne de feu de Jalapeño reçue ajoute 50 énergie. Une fois allumé, stocke le soleil produit ou extrait.|Chaque tranche de 50 énergie ajoute 0,5 au multiplicateur. Un clic verse la réserve et remet l'énergie à zéro.",
                "« Je garde ça pour les jours de pluie. » Il fait beau depuis trois semaines et personne n'arrive à lui faire ouvrir sa tirelire.", Conversion: "Tournesol <-> Torche"),
            ["Pumpkin Podbomber"] = new("Citrouille Grenadière", "Citrouille Grenadière copie les tirs de la plante qu'elle protège.",
                "Copie le nombre de projectiles, les dégâts et les cibles d'un tireur de la famille Pois.|Tire à la moitié de sa cadence. Une salve sur quatre contient des pois explosifs.|Avec Pisto-cerise à l'intérieur, tous ses tirs sont explosifs, toutes les 3 s.|Retirer la coque à la pelle rend une carte de Pisto-grenade.",
                "Elle compte les salves avec ses doigts. Au quatrième tir, elle les met dans ses oreilles.", Conversion: "Citrouille <-> Pelle"),
            ["Cherry StarBomber"] = new("Carambombe", "Carambombe tire deux salves de cinq étoiles explosives.",
                "Lance les mêmes étoiles que les projectiles de Sulfateuse à Grenades traversant le bois étoilé infernal.",
                "Carambombe n'aime pas les horoscopes. Le sien annonce toujours une pluie d'étoiles, et elle doit tout nettoyer après.", Conversion: "Carambole <-> Pisto-pois",
                Modifiers: "Constellation guidée : les étoiles suivent les zombies.|Élan stellaire : après 3 cases, les étoiles grossissent et leurs dégâts doublent.|Renfort roulant : chaque Jugger-noix crée une Noix roulante sur sa ligne toutes les 60 s."),
            ["Not-a-pea"] = new("Pisto-scie", "Pisto-scie tire des pois dentés qui traversent les zombies et peuvent rester accrochés.",
                "Les pois traversent tous les zombies.|25 % de chances par cible d'y accrocher une scie.|La scie inflige 10 dégâts toutes les 1,5 s pendant 10 s.",
                "Le dentiste de Pisto-scie a pris sa retraite après le premier rendez-vous. Il avait pourtant acheté une nouvelle fraise.", "Chrysanfer + Pisto-pois"),
            ["Not-a-storm Commando"] = new("Commando Scieur", "Commando Scieur remplace les pois de Pois Commando par des pois dentés.",
                "Conserve la cadence, les angles de tir et le nombre de projectiles de Pois Commando.|Chaque projectile traverse les zombies et a 25 % de chances d'accrocher une scie à chaque cible.|Les scies infligent 10 dégâts toutes les 1,5 s pendant 10 s.",
                "Il a voulu se reconvertir dans la menuiserie. Premier jour : six canons braqués sur une étagère. Il est retourné au front.", "Chrysanfer + Pois Commando"),
            ["Frost Furflower"] = new("Tournesol Givré", "Tournesol Givré produit du soleil et en donne davantage lorsqu'il reçoit une boule de neige.",
                "Produit du soleil au rythme d'un Tournesol.|Une boule de neige reçue rapporte immédiatement 100 soleils.|Gèle alors les autres plantes sensibles au gel dans une zone de 3 x 3.",
                "Elle adore les batailles de boules de neige. Ses voisins préfèrent jouer aux cartes. De loin.", "Lichen Givré + Tournesol"),
            ["Doomtronion"] = new("Amp-mort", "Amp-mort frappe les zombies avec des éclairs irradiants qui peuvent provoquer une explosion.",
                "Chaque Amp-gnion ou Amp-mort inactif à portée ajoute 150 dégâts.|L'éclair se propage à 3 zombies maximum, pour la moitié des dégâts.|Irradie les cibles sensibles touchées.|Chaque cible a 25 % de chances de déclencher une explosion de Champi-mort à 1800 dégâts, sans cratère.",
                "Amp-mort dort avec une veilleuse. Elle n'est pas branchée.", "Amp-gnion + Champi-mort"),
            ["Lichen-pea"] = new("Pisto-lichen", "Pisto-lichen refroidit les zombies, mais risque de geler les plantes près de sa cible.",
                "Applique Froid à chaque cible touchée.|25 % de chances de geler 2 à 4 plantes sensibles au gel dans les 3 x 3 cases autour de la cible.",
                "« Gardez vos distances. » C'est écrit sur son pot, son paillasson et sa carte de visite.", "Lichen Givré + Pisto-pois"),
            ["Logic Blover"] = new("Troufle Logique", "Troufle Logique repousse les zombies et leur applique un effet aléatoire.",
                "Chaque zombie reçoit Braise, Froid, Beurre ou Poison, choisi séparément.|Tant qu'il est présent, utiliser Troufle, Troufle Chanceux ou Seigle imitateur ajoute respectivement 5 %, 15 % ou 16 % de chance aux cadeaux.|Chaque cadeau utilise la chance accumulée.|Un Grain d'or lui permet de souffler à nouveau contre 10000 pièces.",
                "Il a passé la nuit à calculer quel côté d'une pièce tomberait en premier. Au matin, il a perdu la pièce."),
            ["Solar Sharpshooter"] = new("Epicéa Tireur Solaire", "Epicéa Tireur Solaire produit du soleil pour chaque zombie touché.",
                "Les tirs traversent plusieurs zombies.|Chaque cible touchée rapporte 25 soleils.",
                "Epicéa Tireur Solaire tient les comptes de la pelouse. Les zombies sont dans la colonne des recettes.", "Épicéa Tireur d'Élite + Tournesol"),
            ["Sea Ballista"] = new("Baliste Marine", "Baliste Marine occupe deux cases d'eau et tire des carreaux qui explosent après l'impact.",
                "Plante aquatique de deux cases.|Les carreaux traversent deux cibles et explosent 0,3 s après avoir touché un zombie.|L'explosion repousse la cible.",
                "Elle a appris à nager avant de tirer. Pour récupérer les carreaux, il faut savoir faire les deux.", "Baliste Épicéa + Champi-mer"),
            ["Sea Sharpshooter"] = new("Epicéa Tireur des Mers", "Epicéa Tireur des Mers grandit en trois étapes. Ses tirs gagnent en puissance à chaque étape.",
                "Plante aquatique.|Grandit toutes les 30 s : dégâts de 20, puis 40, puis 60.",
                "Petit, il voulait être un grand arbre. Il n'avait pas précisé à quelle profondeur.", "Épicéa Tireur d'Élite + Champi-mer"),
            ["Three-Buckpeater"] = new("Triple Pisto-seau", "Triple Pisto-seau tire des pois de fer sur trois lignes.",
                "Attaque sa ligne et les deux lignes voisines.|Les pois repoussent les zombies et détruisent immédiatement les armures de type 2.",
                "Il a commandé un casque pour chaque tête. Le magasin lui a livré trois seaux. Il a gardé le reçu.", "Triple Pisto-pois + Seau"),
            ["Pineshooter"] = new("Pisto-sapin", "Pisto-sapin lance des arbres qui repoussent les zombies les uns contre les autres.",
                "Chaque arbre repousse le premier zombie touché.|Une collision entre deux zombies leur inflige 40 dégâts supplémentaires et les étourdit brièvement.|Immunisé au gel et à la glaciation.",
                "Il achète son sapin de Noël en gros. Le livreur refuse désormais de venir en décembre.", "Pisto-pois + Épicéa Tireur d'Élite"),
            ["Icytronion"] = new("Amp-glace", "Amp-glace lance des éclairs qui ralentissent les zombies et peuvent les geler.",
                "Chaque Amp-gnion ou Amp-glace inactif à portée ajoute 150 dégâts.|L'éclair se propage à 3 zombies maximum pour la moitié des dégâts.|Ralentit les cibles pendant 10 s, avec 25 % de chances de les geler.|Immunisé au gel et à la glaciation.",
                "Amp-glace garde les boissons fraîches aux pique-niques. Il faut juste penser à débrancher le grille-pain.", "Amp-gnion + Champi-glace"),
            ["Sakura Sharpshooter"] = new("Sakura Tireur d'Explosif", "Sakura Tireur d'Explosif tire des épines explosives et prolonge les explosions des Pisto-grenades proches.",
                "15 % de chances de provoquer une explosion de Cerise Explosive à l'impact.|Une cible touchée par un Pisto-grenade proche a 50 % de chances d'exploser à son tour pour les mêmes dégâts.|Une réaction réussie fait aussi exploser un zombie aléatoire dans les 3 x 3 cases voisines, pour la moitié des dégâts.",
                "La fête des fleurs a été déplacée à l'autre bout du jardin. Sakura Tireur d'Explosif a quand même reçu une invitation. Sans adresse.", "Cerise Explosive + Épicéa Tireur d'Élite"),
            ["Boreal Orchid"] = new("Orchidée Boréale", "Orchidée Boréale envoie une vague qui renforce les plantes nocturnes de sa ligne.",
                "La vague renforce les plantes pendant 10 s.|Dégâts, robustesse, cadence de tir, production et vitesse de déplacement des plantes nocturnes de la ligne +35 %.|Planterne reçoit aussi le bonus et produit des points boréaux au lieu des points Lumos.",
                "Orchidée Boréale fait pousser ses fleurs la nuit. Le jour, elle les recompte. Il en manque toujours une : elle la porte sur la tête."),
            ["Bounce-shroom"] = new("Champi-bond", "Champi-bond renvoie les zombies qui lui marchent dessus une case et demie en arrière.",
                "Peut projeter plusieurs zombies de sa ligne à la fois.|Se repose 5 s après un bond.|Ne peut pas être emporté par un Zombie à l'élastique.",
                "Champi-bond voulait un lit à ressorts. Il s'est contenté des ressorts."),
            ["Superaqua-shroom"] = new("Super Champi-sabre d'Eau", "Super Champi-sabre d'Eau frappe les zombies proches et accélère les tirs des Super Épicéas.",
                "Sa première entaille donne 1 charge de glace à chaque Super Épicéa du terrain et contre les signaux verts.|Chaque charge qu'il possède augmente leur cadence de 4 %, jusqu'à 60 %.|Gagne des charges sous l'effet du gel et du Four Infirmier. Maximum : 15.|Ses coups chargés infligent davantage de dégâts et appliquent du froid aux zombies.",
                "Il a fait aiguiser son chapeau. Le chapelier lui a demandé de ne plus saluer les clients à l'intérieur.", Conversion: "Épicéa Tireur d'Élite <-> Champi-sabre"),
            ["Pulse-shroom"] = new("Champi-pulse", "Champi-pulse projette les zombies et renforce les plantes nocturnes autour de lui.",
                "Chaque bond renforce les plantes nocturnes dans une zone de 3 x 3 pendant 10 s.|25 % de chances par bond de libérer une vague boréale sur toute la ligne.|Projette les zombies d'une case et demie. Repos : 5 s.",
                "Son groupe répète le soir. Champi-bond fait la batterie, Orchidée Boréale s'occupe des lumières. Les zombies n'ont pas de billet.", "Champi-bond + Orchidée Boréale"),
            ["Bomber Drone"] = new("Drone Bombardeur", "Drone Bombardeur survole la pelouse et tire des projectiles de Pisto-cerise.",
                "Plante volante.|Ses cerises n'explosent pas à l'impact.|Adopte la cadence du tireur droit sous lui si celui-ci tire plus vite qu'une fois toutes les 1,5 s.",
                "Il voulait livrer les courses. Le premier client a demandé pourquoi les cerises arrivaient par le toit.", "Pisto-cerise + Troufle"),
            ["Frostbite Drone"] = new("Drone Givré", "Drone Givré survole la pelouse et tire des pois glacés.",
                "Plante volante.|Ses pois ralentissent les zombies.|Adopte la cadence du tireur droit sous lui si celui-ci tire plus vite qu'une fois toutes les 1,5 s.",
                "La climatisation est en panne depuis mardi. Drone Givré a été élu employé du mois mercredi.", "Pois Glacé + Troufle"),
            ["Ice-Lord Cactus"] = new("Cactus Rois du Givre", "Cactus Rois du Givre adapte ses tirs aux zombies terrestres ou aériens.",
                "Tire trois projectiles sur les zombies au sol et un projectile sur ceux en l'air.|Dégâts aux zombies aériens x4.|Gèle les zombies pendant 8 s. Les cibles immunisées sont ralenties de 50 % pendant 8 s.",
                "Sa couronne fond tous les étés. Il appelle ça les vacances de la monarchie.", "Cactus de Glace + Champi-iceberg"),
            ["Scovilia Pepper"] = new("Piment Scovilia", "Piment Scovilia brûle les zombies sur trois lignes.",
                "Brûle sa ligne et les deux lignes voisines.",
                "« Une pincée suffira. » La casserole, la cuisinière et la cuisine ont disparu. Le cuisinier a commandé une pizza.", "Jalapeño + Jalapeño"),
            ["Atomray-shroom"] = new("Champi-rayon", "Champi-rayon ralentit sa cible et peut déclencher l'effet de Champi-omnicide.",
                "Ralentit sa cible pendant 3 s.|25 % de chances par attaque de déclencher un effet de Champi-omnicide sur la cible. Déclenche aussi cet effet à sa mort.|Chaque Planterne Atomique proche augmente sa cadence de 25 %, jusqu'à une attaque toutes les 0,5 s.",
                "Il a offert une lampe à son voisin. Le voisin lit désormais son journal à travers le mur.", Conversion: "Planterne <-> Champi-fumée"),
            ["Cherry Cabbage"] = new("Chou Cerise", "Chou Cerise frappe plus fort lorsque les zombies s'approchent de la maison.",
                "Dégâts de 40 à 160 selon la proximité de la maison.|Probabilité d'explosion de 15 % à 60 %, selon la même distance.|L'explosion inflige en zone autant de dégâts que le projectile.",
                "Son panneau dit : « Ne pas marcher sur la pelouse. » Les zombies le lisent généralement trop tard.", "Cerise Explosive + Lance-chou"),
            ["Lob-shroom"] = new("Champi-lob", "Champi-lob lance ses spores en cloche sur les zombies.",
                "Lance des spores de Champi-gnon.|Peut être empilé sur une même case, comme Champi-gnon.",
                "Champi-lob a acheté un panier pour aller au marché. Il s'en sert tous les jours. Il n'est toujours pas allé au marché."),
            ["Bumping-shroom"] = new("Champi-secousse", "Champi-secousse projette les zombies, puis lance trois spores.",
                "Empilez trois Champi-lobs sur une case, puis ajoutez Champi-bond.|Repousse les zombies terrestres proches d'environ 1,5 case.|Après le bond, vise les trois zombies les plus proches de sa ligne.|Se repose 5 s. Immunisé aux attaques des Zombies à l'élastique et Catapultes.",
                "Trois Champi-lobs se partagent le panier. Celui du milieu a insisté pour avoir une fenêtre.", "3 Champi-lobs + Champi-bond"),
            ["Spark-shroom"] = new("Champi-éclaire", "Champi-éclaire fait passer le courant entre les zombies qu'il projette et leurs voisins.",
                "Repousse les zombies terrestres proches d'environ 1,5 case.|Chaque zombie projeté électrocute le zombie le plus proche à portée d'Amp-gnion, sans s'électrocuter lui-même.|Se repose 5 s. Ne peut pas être emporté par un Zombie à l'élastique.",
                "Son père lui avait dit de ne jamais toucher une prise. Depuis, il laisse les zombies le faire.", "Amp-gnion + Champi-bond"),
            ["Sauerkraut-pult"] = new("Lance-choucroute", "Lance-choucroute change de tir selon la distance entre sa cible et la maison.",
                "De 1 à 5 cases de la maison : 300 dégâts sur une cible et Enflammé.|De 6 à 10 cases : 100 dégâts de zone et Poison.",
                "Il conserve ses munitions dans des bocaux étiquetés. Le seul sans étiquette est celui qu'il a oublié depuis l'hiver dernier.", "Lance-chou puant + Piment d'Espelette"),
            ["Saw-my-pot"] = new("Pot-scie", "Pot-scie augmente les dégâts des fusions de Chrysanfer plantées dessus.",
                "Dégâts des fusions de Chrysanfer sur ce pot +50 %.",
                "Pot-scie n'a jamais eu besoin de tondre autour de chez lui. La pelouse s'arrête avant.", "Chrysanfer + Pot de Fleur"),
            ["Vortex Pot"] = new("Pot Vortex", "Pot Vortex transforme la plante posée dessus en sa fusion avec Champi-glace.",
                "Renforce les fusions de Champi-glace plantées dessus.|Si aucune fusion avec Champi-glace n'existe, gèle les zombies du terrain.|Rend leur forme normale aux plantes grillées, comme Pot Glacé.",
                "On lui a confié une fleur en plastique. Elle aussi a fini par grelotter.", Conversion: "Pelle <-> Pot de Fleur"),
            ["Magnet-o-pea"] = new("Pisto-aimant", "Pisto-aimant change de munitions lorsqu'on lui donne un objet métallique.",
                "Absorbe les objets posés directement sur lui, sans les attirer à distance. Garde ses munitions jusqu'au prochain objet.|Seau, casque de football et disque temporel donnent des pois de fer, de casque et de portail.|Les boîtes explosives et fragments de Méga-noix donnent des projectiles explosifs.|Dégâts x2 contre les zombies qui portent encore du métal.",
                "« Tu as fini avec ton seau ? » Pisto-aimant demande toujours la permission. Il n'attend pas toujours la réponse.", "Champi-aimant + Pisto-pois")
        };

        internal static string TranslateApprovedNames(string text)
        {
            foreach (var pair in Entries.OrderByDescending(pair => pair.Key.Length))
                text = text.Replace(pair.Key, pair.Value.Name);
            return text;
        }

        internal static bool TryCreate(string englishName, string? usage,
            string[]? stats, out AlmanacEntry entry)
        {
            if (!Entries.TryGetValue(englishName, out Copy? copy))
            { entry = default; return false; }
            var info = new StringBuilder(copy.Summary).Append("\n\n");
            if (!string.IsNullOrEmpty(usage))
                info.Append("<color=#4A2900>Condition : ").Append(usage switch
                {
                    "Odyssey Mode" => "Mode Odyssée",
                    "Odyssey Mode | Strong Odyssey" => "Mode Odyssée | Odyssée forte",
                "Odyssey Mode (Strong)" => "Mode Odyssée (forte)",
                      "Odyssey Mode | Ultimizer" => "Mode Odyssée | Ultimizer",
                    "Odyssey Mode | Epic Odyssey" => "Mode Odyssée | Odyssée épique",
                    "Harvest Mode" => "Mode Récolte",
                    "Advanced Alt" => "Alternative avancée",
                    _ => usage
                }).Append("</color>\n");
            if (stats != null)
                for (int i = 0; i + 1 < stats.Length; i += 2)
                    info.Append("<color=black>").Append(StatLabel(stats[i]))
                        .Append(" : </color><color=#8B0000>")
                        .Append(StatValue(stats[i + 1])).Append("</color>\n");
            info.Append("<color=black>Spécial :</color>");
            foreach (string detail in copy.Details.Split('|'))
                info.Append("\n<color=black>-</color><color=#8B0000> ")
                    .Append(detail).Append("</color>");
            if (copy.Modifiers.Length > 0)
            {
                info.Append("\n\n<color=black>Modificateurs d'Odyssée :</color>");
                foreach (string modifier in copy.Modifiers.Split('|'))
                    info.Append("\n<color=#8B0000>- ").Append(modifier).Append("</color>");
            }
            var cost = new StringBuilder();
            if (copy.Recipe.Length > 0)
                cost.Append("\nFormule de fusion : <color=#8B0000>")
                    .Append(copy.Recipe).Append("</color>");
            if (copy.Conversion.Length > 0)
                cost.Append("\nConversion : <color=#8B0000>")
                    .Append(copy.Conversion).Append("</color>");
            if (englishName == "Stormion")
            {
                cost.Clear();
                cost.Append("Coût : <color=#8B0000>225 soleils</color>\nRecharge : <color=#8B0000>7,5 s</color>\nAmélioration : <color=#8B0000>À planter sur Électronion</color>");
            }
            entry = new AlmanacEntry(copy.Name, info.ToString()
                .Replace("Super Épicéas", "Épicéas Tireurs d'Exception")
                .Replace("Super Épicéa", "Épicéa Tireur d'Exception"),
                "<color=black>" + PlantFlavorText.Get(englishName,
                    PlantsPlusLanguage.French, copy.Lore) + "</color>", cost.ToString());
            return true;
        }

        private static string StatLabel(string label) => label switch
        {
            "Toughness" => "Robustesse", "Damage" => "Dégâts", "Lifetime" => "Durée", "Damage Reduction" => "Réduction de dégâts", "Reloading Time" => "Temps de rechargement",
            "Cooldown" => "Temps de recharge", "Gold Melon Damage" => "Dégâts des pastèques dorées", "Diamond Melon Damage" => "Dégâts des pastèques de diamant",
            "Sacrifice Cooldown" => "Intervalle entre sacrifices", "Sun Output" => "Production de soleil",
            "Maximum Energy" => "Énergie maximale", "Maximum Multiplier" => "Multiplicateur maximal",
            "Attack Rate" => "Cadence", "Projectile Damage" => "Dégâts des projectiles",
            "Attached Damage" => "Dégâts des scies", "Snowball Bonus" => "Bonus par boule de neige",
            "Sun per Hit" => "Soleils par cible", "Range" => "Portée", "Growth Interval" => "Croissance",
            "Attack Range" => "Portée d'attaque", "Ground Attack" => "Attaque au sol",
            "Air Attack" => "Attaque aérienne", "Demise Chance" => "Effet omnicide",
            "Spore Damage" => "Dégâts des spores", "Rest" => "Repos", "Recharge" => "Recharge",
            "Lightning Damage" => "Dégâts électriques", "Focus Damage" => "Dégâts concentrés",
            "Splash Damage" => "Dégâts de zone", "Damage Boost" => "Bonus de dégâts",
            "Boreal Wave" => "Vague boréale", "Melee Damage" => "Dégâts de mêlée",
            "Ice Charges" => "Charges de glace", _ => label
        };

        private static string StatValue(string value) => value
            .Replace("Up to 15", "15 maximum").Replace("Jalapeno damage", "Dégâts de Jalapeño")
            .Replace("50% of copied shooter", "50 % du tireur copié").Replace("per lane", "par ligne")
            .Replace("per attack", "par attaque").Replace("each", "par projectile")
            .Replace("Every ", "Toutes les ").Replace("Medium", "Moyenne")
            .Replace("Single lane", "Une ligne").Replace("tiles ahead", "cases devant").Replace("tiles", "cases").Replace("lanes", "lignes").Replace("Sun", "soleils")
            .Replace(" for ", " pendant ").Replace("1.5", "1,5").Replace("3.5", "3,5")
            .Replace("2.5", "2,5").Replace("×", "x").Replace("→", "->");
    }
}
