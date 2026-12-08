# Changelog

## 0.4.1 - 8 décembre 2026

- Ajout de la Bellaphone aux classes reconnues, avec une icône de dragon sur fond hexagonal.
- Icône embarquée et disponible hors connexion dans les vues normale et compacte.
- Configuration et raccourcis conservés.

## 0.4.0 — 30 novembre 2026

- Paramètres organisés en onglets Général, Raccourcis et Apparence ; option Dofus uniquement visible en tête de Général.
- Recherche des raccourcis par action, personnage ou combinaison ; ouverture directe du bon onglet depuis un personnage.
- Recherche sans distinction d'accents ni de casse, dans la liste et les raccourcis.
- Message sans résultat, effacement de la recherche, Ctrl + F et activation du personnage sélectionné avec Entrée.
- Export/import XML depuis Outils, validation avant application, résumé avant remplacement et sauvegarde de l'état précédent. L'import ne modifie pas le démarrage Windows ni la position du gestionnaire.
- Récupération automatique d'une sauvegarde valide si le fichier principal est illisible ou absent ; conservation de l'original et de la copie .bak saine.
- Refus d'écraser une configuration provenant d'un format futur plus récent.
- Textes et cadres d'accent éclaircis si nécessaire pour conserver leur contraste, y compris avec une couleur personnalisée sombre.
- Messages de conflit utilisant les noms lisibles des actions ; avertissement de récupération conservé si les notifications Windows sont indisponibles.
- Format de configuration 3 inchangé ; comportement du cycle, icônes approuvées et activation souris conservés.
- Compilation réussie et 168 tests validés ; 5 vérifications natives de raccourcis restent bloquées par l'environnement de test.

## 0.3.0 — 30 novembre 2026

- Mode optionnel limitant les raccourcis de personnages à Dofus au premier plan, désactivé par défaut.
- Pause/réactivation globale avec Ctrl + Alt + P ; F9 et la commande de reprise restent disponibles en pause et hors de Dofus.
- Retour au dernier personnage utilisé avec Ctrl + Alt + Retour arrière, indépendant du cycle d'origine et limité au profil actif.
- Migration du format de configuration en version 3 ; nouvelles combinaisons laissées libres si elles sont déjà utilisées.
- Conservation des enregistrements clavier inchangés lors des changements de contexte ; anti-répétition pour afficher, pause et retour au dernier personnage.
- Mémorisation de la position, de la taille et de la maximisation du gestionnaire, séparée pour les vues normale et compacte, sans remplir l'historique des réglages.
- Menu de barre système donnant accès aux personnages du profil, au retour et à la pause ; indicateurs de pause et de contexte.
- Conservation des icônes de classes validées et de la voie d'activation souris.
- 142 tests réussis ; 5 vérifications natives ignorées car RegisterHotKey est refusé dans l'environnement de test. Validation réelle des nouveaux raccourcis et de la géométrie à effectuer sur le PC.

## 0.2.2 — 30 novembre 2026

- Remplacement des symboles Ankama par les 19 créations personnalisées flat colorées validées par l’utilisateur.
- Tuiles hexagonales et PNG transparents, affichage à 28 px dans les deux vues.
- Couleurs et motifs de la proposition conservés ; seuls le fond de présentation et les textes ont été retirés pour l’export.
- Chargement embarqué et cache mémoire conservés, sans téléchargement.
- Aucun changement des profils, raccourcis ou de l’activation des fenêtres.

## 0.2.1 — 30 novembre 2026

- Remplacement des monogrammes par les 19 icônes de classes approuvées par l’utilisateur.
- Couleurs conservées, images de 28 px en vue normale et compacte, cadre de couleur du personnage conservé.
- Images embarquées, cache mémoire et normalisation des accents/casse ; aucun téléchargement à l’exécution.
- Indicateur neutre pour une classe non reconnue.
- Vérification des ressources et de leurs empreintes par rapport aux fichiers de la planche validée.

## 0.2.0 — 30 novembre 2026

- Profils de teams avec ordre, membres, principal et exclusions indépendants ; création et duplication.
- Migration des réglages 0.1.x sans perte des raccourcis personnalisés.
- Réinitialisation des raccourcis seuls, et nombre libre de combinaisons par action.
- Historique des dix dernières configurations modifiées, restauration validée et sauvegarde de l’état remplacé.
- Interface compacte, option toujours au premier plan et accent personnalisable avec contraste automatique.
- Surnoms, couleurs par personnage, badges de classe et recherche par nom/surnom/classe.
- Actualisation manuelle et association des fenêtres inconnues ou homonymes, sans persistance de HWND ni choix arbitraire.
- Notifications regroupées de connexion/déconnexion et diagnostic guidé avec réception clavier/souris et résultat d’activation.
- Nouveau logo sobre, PNG transparent et ICO multi-résolution intégrés à l’exécutable et à la barre système.
- Conservation de la correction souris validée en v0.1.1 et des raccourcis regroupés de la v0.1.2.

## 0.1.2 — 30 novembre 2026

- Regroupement des raccourcis dans les paramètres : une ligne par action et les différentes combinaisons côte à côte.
- Modification et effacement indépendants de chaque combinaison ; conservation de la configuration et de la détection des conflits.
- Fenêtre de paramètres élargie, avec retour à la ligne des combinaisons si la largeur disponible est insuffisante.
- Conservation du correctif souris de la v0.1.1, validé dans Dofus par l’utilisateur.

## 0.1.1 — 30 novembre 2026

- Correction ciblée de l’activation depuis les boutons latéraux lorsque le gestionnaire est en arrière-plan : nouvelle tentative Win32 avec association temporaire des files d’entrée après un refus direct.
- Conservation de la voie clavier qui fonctionne ; aucune touche ni aucun clic synthétique.
- Vérification de la fenêtre réellement au premier plan avant de déclarer l’activation réussie.
- Affichage du dernier raccourci reçu, avec son heure et sa source clavier/souris.
- Annulation des événements souris en attente après désactivation ou modification des raccourcis.
- Tests du repli d’activation, du nettoyage en cas d’erreur et de la transmission des événements souris.
- La validation réelle dans Dofus reste nécessaire.

## 0.1.0 — 29 novembre 2026

- Première application C# / WPF portable pour Windows 11.
- Détection dynamique des fenêtres Dofus Unity par métadonnées Win32, sans noms de personnages prédéfinis.
- Lecture des titres Unity réels, gestion des connexions, fermetures et changements de personnages.
- Ordre illimité par glisser-déposer, conservation des personnages hors ligne et du principal.
- Navigation suivante/précédente avec délai partagé de 120 ms ; raccourcis du script initial conservés.
- Raccourcis directs personnalisables par personnage, clavier et boutons latéraux.
- Détection des doublons internes et signalement des échecs d’enregistrement Windows.
- Sauvegarde atomique locale et récupération après configuration illisible.
- Barre système, démarrage minimisé et option de lancement avec Windows.
- Thème sombre explicite pour toutes les fenêtres ; correction du contraste texte/fond et des boutons verts.
- Tests de logique, de persistance, de thème et de détection native avec fenêtres de test.

