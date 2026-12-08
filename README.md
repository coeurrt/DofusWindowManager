# Dofus Window Manager — v0.4.1

Application Windows personnelle C# / WPF pour gérer les fenêtres Dofus Unity. Aucun AutoHotkey, aucune dépendance NuGet, aucune lecture de mémoire de jeu et aucune action en jeu.

## Installer ou mettre à jour

1. Quitter l’ancienne version depuis son bouton **Quitter** ou son icône de barre système.
2. Extraire l’archive dans un dossier permanent.
3. Lancer **app/DofusWindowManager.exe** normalement, sans administrateur. Garder son fichier .exe.config à côté.
4. Les réglages des versions précédentes sont repris automatiquement. Depuis la v0.1.x, ordre, principal et raccourcis deviennent le profil **Tous les personnages**. Depuis la v0.2.x, les profils et raccourcis personnalisés sont conservés.
5. Garder un exemplaire de l'ancienne archive si vous souhaitez revenir à une ancienne version. La v0.4.1 conserve le format de configuration 3 de la v0.3.0. Les versions 0.2.x et antérieures demandent une sauvegarde compatible avec leur ancien format. Une configuration créée dans un format futur plus récent est refusée sans être remplacée.

Le runtime cible est .NET Framework 4.8, compatible avec 4.8.1. Il est inclus dans Windows 11 : aucun SDK ni runtime supplémentaire n’est requis sur une installation Windows 11 standard. [Documentation Microsoft](https://learn.microsoft.com/fr-fr/dotnet/framework/install/on-windows-and-server).

## Trouver les options

**Paramètres** est organisé en trois onglets :

| Onglet | Contenu |
| --- | --- |
| Général | Dofus uniquement, notifications, lancement Windows, barre système et position du gestionnaire |
| Raccourcis | Recherche d'une action ou d'une combinaison, modification, ajout et remise à zéro |
| Apparence | Toujours au premier plan, vue compacte et couleur d'accent |

Les changements sont appliqués avec **Enregistrer** ; **Annuler** les abandonne. Les raccourcis globaux sont suspendus pendant cette fenêtre et pendant les dialogues d'import/export.

## Profils de teams

Le sélecteur en haut choisit le profil actif. **Profils** permet de créer, nommer, dupliquer ou supprimer un profil, de sélectionner ses personnages et son principal. Au moins un profil est conservé.

- Chaque profil a son propre ordre, son principal et ses exclusions du cycle.
- **Inclure automatiquement tous les personnages** ajoute aussi les futurs personnages détectés.
- Un profil de team avec une composition choisie n’ajoute pas les nouveaux personnages tout seul : les cocher dans Profils.
- Le glisser-déposer et **★ Principal** modifient uniquement le profil actif.
- Les raccourcis, surnoms et couleurs sont communs à tous les profils.
- Une duplication copie l’ordre, les membres, le principal et les exclusions ; les deux profils restent ensuite indépendants.

## Personnages et apparence

Sélectionner un personnage puis **Personnaliser** pour changer son surnom d’affichage, sa couleur ou l’exclure du cycle dans le profil actuel. Le nom réellement détecté reste utilisé pour l’identification. Une couleur vide suit l’accent global.

Le menu **···** permet aussi d’exclure ou de réintégrer un personnage, de le déplacer et d’oublier une entrée déconnectée. Une exclusion reste enregistrée jusqu’à réintégration ; le principal et les raccourcis directs peuvent toujours activer ce personnage.

Les classes utilisent désormais 20 icônes personnalisées, dont la Bellaphone ajoutée en 0.4.1 dans le style flat coloré : fonds hexagonaux et pictogrammes simples. Elles remplacent les symboles officiels de la v0.2.1. Les images transparentes sont affichées à 28 px dans les vues normale et compacte, avec le cadre de couleur du personnage. Le nom complet apparaît au survol. La dernière classe connue reste mémorisée hors ligne. Un point d’interrogation remplace l’icône quand la classe n’est pas reconnue.

Les PNG sont embarqués dans l’exécutable et chargés en mémoire une seule fois par classe : aucun téléchargement au lancement ni dépendance à un dossier d’images externe. La reconnaissance accepte notamment Féca/Feca, Crâ/Cra, Xélor/Xelor et Écaflip/Ecaflip. Origine et empreintes des images : Assets/ClassIcons/sources.json dans le projet. Il s’agit de créations personnalisées pour le logiciel, pas des icônes officielles du jeu.

La recherche filtre nom, surnom et classe, sans tenir compte des majuscules ni des accents : « feca » retrouve « Féca ». **Ctrl + F** place le curseur dans la recherche. **Échap** ou le bouton **×** efface le filtre. Une recherche sans résultat affiche un message. Elle ne modifie pas l'ordre ni les personnages parcourus par les raccourcis. Dans la liste, **Entrée** active le personnage connecté sélectionné.

**Compact** bascule vers une petite liste ; **Vue complète** revient à l'interface normale. Le menu Outils reste accessible en mode compact. Dans **Paramètres → Apparence**, activer **Toujours au premier plan** et choisir la couleur d'accent avec les pastilles ou un code #RRGGBB. Les notifications se règlent dans **Général**. Si un accent ou une couleur de personnage est trop sombre, les petits libellés et cadres sont éclaircis pour rester visibles sur le fond sombre ; la valeur enregistrée et la couleur des boutons restent celles choisies.

Le logo est intégré à la fenêtre, à l’exécutable et à la barre système. Son PNG transparent et son ICO multi-résolution sont fournis dans les sources, sous Assets.

## Raccourcis

Une ligne par action, avec toutes ses combinaisons côte à côte. Cliquer une combinaison pour la modifier ou l’effacer. Le bouton **+** sur une ligne ajoute une combinaison supplémentaire. Il n’y a pas de limite propre à l’application ; les réservations de raccourcis restent soumises à Windows.

Le champ de recherche de l'onglet **Raccourcis** filtre les actions, les noms/surnoms des personnages et les combinaisons, sans accents ni distinction de casse. Effacer le filtre réaffiche toutes les lignes sans changer les raccourcis. Le bouton Raccourcis d'un personnage ouvre directement cet onglet.

| Action | Valeur initiale |
| --- | --- |
| Suivant | Alt + Échap ou Souris 2 |
| Précédent | Alt + Maj + Échap |
| Principal du profil actif | Alt + ² ou Souris 1 |
| Définir le principal depuis Dofus | Ctrl + Alt + ² |
| Placer le personnage actif au rang 1 à 4 du profil | Ctrl + Alt + touches 1 à 4 de la rangée supérieure |
| Afficher le gestionnaire | F9 |
| Suspendre / réactiver les raccourcis | Ctrl + Alt + P |
| Dernier personnage utilisé | Ctrl + Alt + Retour arrière |
| Accès direct par personnage | À définir |

Sur AZERTY français, les touches 1 à 4 correspondent à & é " '. Le bouton permettant d’ajouter un rang supplémentaire reste disponible. **Rétablir les raccourcis par défaut** remet uniquement les raccourcis à zéro ; profils, ordre, principaux et apparence sont conservés. Les combinaisons sont stockées sous forme de codes de touches Windows ; les recapturer après un changement de disposition clavier si nécessaire.

Les doublons internes sont refusés lors de l’enregistrement. Les raccourcis occupés ou refusés par Windows sont signalés. Les raccourcis sont suspendus pendant les fenêtres de modification, mais restent actifs dans le diagnostic guidé. Échap seul annule une capture. F12 est réservé et n’est pas proposé.

À la mise à jour, les deux nouveaux raccourcis ne sont attribués que si leur combinaison n'est pas déjà utilisée dans la configuration. Sinon, l'action est ajoutée avec **Non défini**, à personnaliser dans Paramètres. Aucun ancien raccourci n'est remplacé.

La pause suspend les raccourcis de gestion des personnages. **Afficher l'application** et **Suspendre / réactiver** restent disponibles pour retrouver le gestionnaire et sortir de pause, sauf pendant une fenêtre de modification. Le bouton de la fenêtre et le menu de barre système permettent aussi de reprendre.

Dans **Paramètres → Général**, **Dofus uniquement : raccourcis de personnages actifs dans le jeu** est désactivé par défaut. L'activer libère les raccourcis de personnages hors de Dofus ; les boutons latéraux retrouvent leur usage dans les autres applications. Les actions Afficher et Pause restent globales, même si leurs combinaisons ont été personnalisées. Les notifications de premier plan mettent à jour les enregistrements clavier ; une vérification au déclenchement bloque aussi les actions devenues hors contexte. Le contrôle périodique de deux secondes reste un secours si une notification Windows manque.

**Dernier personnage utilisé** revient au dernier autre personnage connecté du profil actif, y compris après un clic manuel entre deux fenêtres de jeu. Depuis une autre application, il retrouve le personnage le plus récemment utilisé ; deux utilisations successives dans Dofus alternent entre les deux derniers. Cet historique est indépendant du curseur du cycle et repart à zéro au changement de profil ou au redémarrage. Les entrées déconnectées sont ignorées. L'action existe aussi dans Outils et dans le menu de barre système.

Le cycle conserve le comportement du script : délai partagé de 120 ms, retour au début/à la fin, curseur inchangé après un clic manuel dans Dofus. Revenir au principal ou activer directement un personnage recale ce curseur. Les personnages déconnectés et ceux exclus du cycle sont ignorés.

Le correctif souris validé en v0.1.1 est conservé. Après un refus direct, la voie souris peut associer temporairement la file d’entrée du gestionnaire à celle de la fenêtre au premier plan, demander l’activation puis les dissocier. Aucune touche ni aucun clic synthétique n’est généré.

## Détection et associations manuelles

La détection utilise les métadonnées Win32 des processus Dofus.exe / Dofus Unity.exe / DofusUnity.exe, leurs titres et les notifications de fenêtres, avec un contrôle de secours toutes les deux secondes. **↻** actualise immédiatement.

Les titres du type **Personnage - Classe - 3.7.14.18 - Release** et **Personnage - Dofus …** sont reconnus. Une fenêtre non reconnue ou ambiguë apparaît comme **À associer manuellement**.

**Associer** ouvre la liste des fenêtres Dofus. Le bouton **Afficher la fenêtre sélectionnée** permet d’identifier visuellement le compte ; aucun clic ni action en jeu n’est effectué. Choisir ensuite un personnage mémorisé ou créer une identité distincte, par exemple « Nom · serveur A ».

Les HWND ne sont jamais enregistrés dans la configuration :

- Une association de session reste valable tant que PID, HWND, classe et titre correspondent.
- Un titre de personnage reconnu et strictement unique peut être retrouvé après reconnexion par son titre exact.
- Les titres inconnus, génériques ou strictement identiques demandent une nouvelle association après reconnexion ou redémarrage. Les noms/surnoms restent mémorisés.
- Un changement de titre ou de version peut demander une nouvelle association manuelle.
- Deux homonymes aux titres identiques ne sont jamais départagés automatiquement. Le jeu n’expose pas toujours le serveur dans son titre.

## Sauvegardes et notifications

Configuration locale :

    %LOCALAPPDATA%\DofusWindowManager\settings.xml

L’écriture est atomique. Le fichier settings.xml.bak est conservé et les **10 dernières configurations modifiées** sont archivées dans backups. Une sauvegarde identique n’ajoute pas de révision.

La position, la taille et l'état maximisé du gestionnaire sont mémorisés séparément pour les vues normale et compacte dans **window-state.xml**, dans le même dossier. Cette option est activée par défaut et peut être désactivée dans Paramètres. Ces écritures ne remplissent pas l'historique des dix configurations. Les positions devenues entièrement hors écran sont réajustées par Windows à la restauration. Seule la fenêtre du gestionnaire est concernée.

Dans **Outils → Sauvegardes et restauration**, choisir une révision et appliquer. La restauration valide son contenu et sauvegarde l’état actuel avant de le remplacer. Elle comprend profils, raccourcis et apparence. L’option de démarrage Windows reste synchronisée avec l’entrée réellement présente dans la session Windows.

Si settings.xml est illisible ou absent, le gestionnaire essaie d'abord **settings.xml.bak**, puis l'historique du plus récent au plus ancien, en validant chaque fichier. Les valeurs par défaut ne sont utilisées que si aucune sauvegarde valide n'est disponible. Un fichier principal illisible est conservé sous un nom **.invalid-date-identifiant** avant remplacement. Lors de la sauvegarde des réglages récupérés, la copie .bak saine reste intacte. Le message en bas du gestionnaire indique la récupération ; les détails sont dans **errors.log**. Un format futur inconnu arrête le chargement sans remplacer les réglages.

Les notifications regroupent brièvement les connexions/déconnexions, sans notification massive au lancement. Leur affichage dépend de Windows et peut être désactivé dans Paramètres.

## Exporter ou importer les réglages

**Outils → Exporter la configuration…** crée un fichier XML transportable avec les profils, personnages mémorisés, raccourcis et préférences. L'export peut servir de sauvegarde externe ou être transféré avec l'application. Il contient les noms et surnoms enregistrés. Choisir un emplacement hors du dossier interne des réglages ; aucun HWND ni accès aux comptes du jeu n'est exporté.

**Outils → Importer une configuration…** valide le fichier choisi, affiche le nombre de profils, personnages et combinaisons, puis demande d'appliquer le remplacement. L'état actuel est sauvegardé avant le remplacement et reste accessible dans **Sauvegardes et restauration**. Un fichier invalide n'est pas appliqué. Le lancement au démarrage de Windows et la position de la fenêtre restent propres à ce PC ; l'import n'inscrit rien dans le registre Windows. Les associations ambiguës restent à refaire selon les règles ci-dessus. Le profil incluant tous les personnages peut ajouter les comptes détectés localement après l'import.

## Diagnostic guidé

**Diagnostic**, ou **Outils → Diagnostic guidé** en mode compact, propose cinq étapes :

1. Détection : nombre de fenêtres et associations en attente ; actualisation immédiate.
2. Clavier : réception d’un vrai raccourci clavier.
3. Souris : réception d’un vrai bouton latéral.
4. Activation : vérification que la fenêtre cible passe effectivement au premier plan.
5. Conflits et résultat : erreurs d’enregistrement Windows, dernier raccourci et résultat d’activation.

Le diagnostic reste ouvert sans suspendre les raccourcis. Cliquer dans Dofus pour tester les étapes clavier/souris. Si la réception est validée mais l’activation refusée, vérifier que les deux applications sont lancées normalement, dans la même session, sans différence de privilèges. Aucun contournement par simulation de touche n’est implémenté.

## Barre système et démarrage

La croix masque le logiciel. **Quitter**, dans la fenêtre, le menu Outils ou l’icône de barre système, l’arrête réellement. Un second lancement réaffiche l’instance existante.

Un clic droit sur l'icône propose les personnages du profil actif, dans leur ordre, avec le principal marqué d'une étoile et les comptes déconnectés grisés. Une sélection active explicitement le personnage, même si les raccourcis sont en pause. Le menu permet aussi de revenir au dernier personnage et de suspendre/réactiver les raccourcis. Un point orange indique la pause ; un point gris indique que le mode Dofus uniquement attend une fenêtre de jeu. Le survol donne le statut en texte.

**Lancer avec Windows** écrit uniquement dans la clé Run de l’utilisateur courant. Après déplacement du dossier de l’application, désactiver puis réactiver cette option pour actualiser le chemin. **Démarrer dans la barre système** masque la fenêtre au lancement ; l’option de réduction contrôle le bouton Réduire.

## Compiler et tester

Dans le dossier source, avec PowerShell :

    .\build.ps1
    .\test.ps1

Les scripts utilisent le compilateur C# et les assemblages WPF Windows, sans téléchargement. Pour un dossier de sortie différent :

    .\build.ps1 -OutputDirectory .\artifacts\release-0.4.1
    .\test.ps1 -AppDirectory .\artifacts\release-0.4.1

Alternative : DofusWindowManager.sln dans Visual Studio, développement de bureau .NET et outils de ciblage .NET Framework 4.8. Le XAML et le logo sont des ressources embarquées. tools/MakeIcon.ps1 convertit le logo fourni en ICO multi-résolution ; aucune génération d’image ni accès réseau n’est nécessaire pour compiler.

Un profil de test isolé peut être choisi :

    DofusWindowManager.exe --data-dir "C:\chemin\profil-test"

| Dossier source | Rôle |
| --- | --- |
| Core | Configuration, migration, profils, personnages et cycle |
| Native | API Win32 |
| Services | Détection, activation, raccourcis, persistance et sauvegardes |
| UI / Views | Fenêtres WPF, thème et contrôleur |
| Assets | Logo PNG et ICO |
| tests | Tests et rendus de démonstration, sans action sur le jeu |

Les tests utilisent des profils distincts et une petite fenêtre native de test hors écran. Leur exécutable se nomme Dofus.exe pour vérifier le filtre de processus sur son propre processus ; il n’est pas le jeu. Le rapport test-results.txt indique aussi les vérifications ignorées lorsque Windows refuse les opérations dans l’environnement de test.

Consulter docs/FEATURES-0.2.0.md pour les 19 améliorations choisies, et docs/VALIDATION.md pour les tests manuels restants. Les aperçus dans docs sont des rendus WPF avec des personnages fictifs, pas des captures des comptes de l’utilisateur.

L’application gère uniquement les fenêtres Windows. Elle ne lit pas la mémoire du jeu, n’injecte aucun code, n’envoie aucun paquet réseau et ne transmet aucune action de jeu à un ou plusieurs comptes. Cette portée ne constitue pas une certification par Ankama.


