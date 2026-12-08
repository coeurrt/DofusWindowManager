# Dofus Window Manager — v0.1.2

Application Windows personnelle en C# / WPF, sans AutoHotkey ni bibliothèque tierce. Elle détecte les fenêtres Dofus, mémorise l’ordre des personnages et permet uniquement de changer la fenêtre Windows active.

## Lancer l’application

1. Extraire toute l’archive dans un dossier permanent.
2. Fermer le script AutoHotkey original pour libérer ses raccourcis.
3. Ouvrir **app/DofusWindowManager.exe** normalement, par double-clic, sans administrateur. Conserver le fichier .exe.config à ses côtés.
4. Ouvrir les comptes Dofus Unity. Faire glisser les personnages dans l’ordre souhaité.
5. Sélectionner le personnage principal puis cliquer **★ Principal**.
6. Utiliser **Raccourci** pour attribuer un accès direct à un personnage, ou **Paramètres** pour modifier toutes les combinaisons.

La croix ferme la fenêtre vers la barre système. **Quitter**, dans la fenêtre ou dans le menu de l’icône, arrête réellement le logiciel. Un second lancement réaffiche l’instance existante.

La cible est **.NET Framework 4.8**, compatible avec le runtime 4.8.1 inclus dans les versions récentes de Windows 11. Le dossier app contient l’exécutable compilé et sa configuration ; il ne faut installer ni AutoHotkey, ni SDK, ni package NuGet. Il s’agit d’une application portable qui utilise le runtime Windows, et non d’un binaire .NET moderne embarquant son propre runtime.

Source Microsoft : [versions de .NET Framework incluses dans Windows](https://learn.microsoft.com/fr-fr/dotnet/framework/install/on-windows-and-server).

## Raccourcis repris du script

| Action | Raccourci initial |
| --- | --- |
| Personnage suivant | Alt + Échap ou Souris 2 (XButton2) |
| Personnage précédent | Alt + Maj + Échap |
| Revenir au principal | Alt + ² ou Souris 1 (XButton1) |
| Définir le personnage actif comme principal | Ctrl + Alt + ² |
| Placer le personnage actif au rang 1 à 4 | Ctrl + Alt + touches 1 à 4 de la rangée supérieure |
| Afficher la liste | F9 |
| Activer directement un personnage | À définir pour chaque personnage |

Sur AZERTY français, les touches de la rangée supérieure correspondent à **& é " '**. Les raccourcis sont stockés sous forme de codes de touches Windows ; après un changement de disposition clavier, les recapturer si nécessaire. Le caractère ² est résolu à partir de la disposition clavier au premier lancement.

Tous les raccourcis se modifient en cliquant leur combinaison. Échap seul annule la capture ; le bouton **Effacer** retire la combinaison. F12 est réservé à Windows et n’est pas proposé. Un bouton permet d’ajouter autant de raccourcis de rang que nécessaire. Le nombre de personnages n’est pas limité à quatre.

Depuis la v0.1.2, chaque action apparaît une seule fois dans les paramètres, avec ses combinaisons côte à côte : **Personnage suivant → Alt + Échap | Souris 2**, **Revenir au principal → Alt + ² | Souris 1**. Chaque bouton reste modifiable ou effaçable séparément. Les raccourcis déjà enregistrés sont conservés.

Les doublons internes sont refusés. Les combinaisons déjà occupées ou refusées par Windows sont signalées dans la fenêtre principale ; les autres raccourcis restent utilisables. Les raccourcis sont suspendus pendant leur modification. Les deux boutons latéraux sont interceptés seulement lorsqu’une combinaison correspond ; aucune entrée n’est renvoyée au jeu. Les conflits de pilotes souris ou d’autres hooks ne peuvent pas tous être détectés automatiquement.

## Ordre, principal et reconnexions

- Au premier lancement, les fenêtres détectées sont ajoutées dans un ordre initial stable pour cette session (PID), puis l’ordre est celui choisi par glisser-déposer.
- Un personnage fermé reste visible comme **Déconnecté**. Son ordre, son raccourci et son éventuel statut principal sont conservés.
- Les fenêtres en cours de connexion, ou dont le titre n’est pas reconnu, sont affichées en attente. Elles ne participent pas au cycle tant qu’aucun personnage n’est identifié.
- Les titres Unity de type **Personnage - Classe - 3.7.14.18 - Release** sont reconnus. Le nom du personnage sert d’identité, sans classe ni version. La variante **Personnage - Dofus …** est aussi prise en charge.
- Un changement de personnage ajoute ou retrouve sa propre entrée ; l’ancien personnage reste mémorisé hors ligne.
- Deux fenêtres portant la même identité sont signalées comme ambiguës et ne sont pas activées automatiquement. Le titre du jeu n’expose pas toujours le serveur : deux personnages homonymes peuvent nécessiter une évolution de l’identification.
- Le menu **···** propose monter, descendre et oublier un personnage déconnecté.

Le cycle suivant/précédent conserve le curseur du script : il ne se recale pas sur un simple clic manuel dans Dofus. Revenir au principal, activer un personnage dans l’application ou utiliser son raccourci direct recale ce curseur. Le délai de **120 ms** est partagé entre suivant et précédent. Le maintien d’une touche conserve la répétition clavier ; ce délai limite les changements.

Les différences délibérées par rapport au script sont détaillées dans **docs/SCRIPT_ANALYSIS.md**.

## Paramètres et fichiers locaux

La configuration est sauvegardée automatiquement dans :

    %LOCALAPPDATA%\DofusWindowManager\settings.xml

L’écriture est atomique, avec une sauvegarde settings.xml.bak. Un fichier illisible est conservé sous un nom .invalid-date avant de charger les valeurs par défaut. Les erreurs vont dans errors.log. Les fenêtres Windows et leurs handles ne sont pas persistés.

L’option de lancement Windows écrit uniquement dans la clé Run de l’utilisateur courant ; elle ne demande pas de droits administrateur. Placer l’application dans son dossier définitif avant d’activer cette option. Après un déplacement du dossier, désactiver puis réactiver l’option. Windows peut aussi désactiver une entrée via les paramètres des applications de démarrage.

**Démarrer dans la barre système** masque la fenêtre au lancement. **Réduire dans la barre système** contrôle le bouton de réduction. La croix conserve toujours l’application dans la barre système.

Pour isoler une configuration de développement :

    DofusWindowManager.exe --data-dir "C:\chemin\profil-test"

## Compiler et tester

Depuis le dossier des sources, dans PowerShell :

    .\build.ps1
    .\test.ps1

La compilation utilise le compilateur C# fourni avec .NET Framework Windows et les assemblages WPF installés. Elle ne télécharge rien. Si votre stratégie PowerShell bloque les scripts, les examiner puis les autoriser selon votre politique locale, ou utiliser Visual Studio.

Le binaire est produit dans **artifacts/app/**. Pour changer ce dossier :

    .\build.ps1 -OutputDirectory .\artifacts\release
    .\test.ps1 -AppDirectory .\artifacts\release

Alternative : ouvrir **DofusWindowManager.sln** dans Visual Studio avec le développement de bureau .NET et les outils de ciblage .NET Framework 4.8, puis compiler en Release. Le XAML est embarqué comme ressource et chargé à l’exécution ; le projet ne dépend pas d’un générateur XAML ni d’un SDK .NET moderne.

Les tests utilisent des profils distincts et une minuscule fenêtre de test hors écran. Le programme de test se nomme Dofus.exe afin de vérifier le filtre natif sur son propre processus ; il n’est pas le jeu et n’est pas livré dans le dossier app.

## Architecture

| Dossier | Rôle |
| --- | --- |
| Core | Configuration, identité des personnages, analyse des titres, curseur de navigation |
| Native | Déclarations Win32 et interrogation limitée des métadonnées des processus |
| Services | EnumWindows, notifications de fenêtres, activation, raccourcis, persistance, démarrage Windows |
| UI | Contrôleur d’état, fenêtres principale et de paramètres, capture de raccourcis |
| Views | XAML du thème sombre et de la liste |
| tests | Tests sans dépendance externe |

La détection combine les notifications WinEvent avec un contrôle de secours toutes les deux secondes, sans boucle active. Les événements sont regroupés sur 130 ms. Un seul relevé de métadonnées est effectué par PID et par scan. Les handles de processus sont refermés immédiatement. L’activation vérifie le HWND, le PID, la classe de fenêtre et le personnage avant SetForegroundWindow, et restaure une fenêtre réduite.

Les raccourcis clavier utilisent RegisterHotKey. Seuls les boutons latéraux configurés nécessitent un hook souris Win32 hors processus ; le programme n’installe aucun hook dans Dofus.

Depuis la v0.1.1, la voie souris dispose d’une nouvelle tentative d’activation : si Windows refuse l’appel direct, le gestionnaire associe temporairement sa file d’entrée à celle de la fenêtre au premier plan, demande l’activation puis les dissocie immédiatement. Aucun événement clavier/souris n’est généré, aucun réglage Windows n’est modifié. La voie clavier reste inchangée. La réussite dépend toujours de Windows ; cette correction doit être vérifiée avec les boutons physiques dans Dofus.

Le bas de la fenêtre affiche maintenant l’heure, la source (Clavier/Souris) et l’action du dernier raccourci reçu. Si cette ligne change mais que la fenêtre ne bascule pas, le message indique un refus d’activation. Si elle ne change pas, le clic n’est pas arrivé au gestionnaire. Les actions souris déjà en attente sont annulées lors d’une mise en pause ou d’une modification des raccourcis.

## Validation et limites

Consulter **docs/VALIDATION.md** pour les résultats de cette livraison et les tests manuels restants. La compilation et les tests locaux ne prouvent pas le comportement réel des raccourcis dans Dofus.

Les contrôles automatisés de l’environnement de développement n’ont pas accès aux fenêtres Dofus du bureau et Windows y refuse l’enregistrement des raccourcis globaux (erreur 5). **Lancer l’exécutable extrait normalement sur le bureau** pour les essais réels. Si aucun compte n’apparaît, vérifier d’abord que Dofus Unity est ouvert dans la même session Windows et avec le même niveau de privilège. Le filtre accepte les exécutables Dofus.exe, Dofus Unity.exe et DofusUnity.exe ; les exécutables renommés ne sont pas pris en charge.

Windows peut refuser une mise au premier plan. Le logiciel signale l’échec et ne contourne pas ce refus par simulation de touche. Un Dofus lancé en administrateur peut aussi limiter les interactions d’une application lancée normalement.

L’application ne lit aucune mémoire de jeu, n’injecte aucun code, n’utilise aucun paquet réseau, ne clique pas dans le jeu et n’envoie aucune touche à un ou plusieurs comptes. Elle n’automatise que la sélection de fenêtres Windows. Cette portée technique ne constitue pas une certification par Ankama.
