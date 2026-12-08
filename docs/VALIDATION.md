# Validation de la livraison

## Mise à jour 0.2.2

L’utilisateur a validé la proposition de 19 icônes flat colorées dans des tuiles hexagonales. Une version transparente de production est exportée en PNG individuels. La matrice reste identique : bouclier, patte, pièces, crâne, sablier, dés, plume, épée, arc, feuille, goutte, tonneau, bombe, masque, engrenage, portails, rune, loup et lance.

Les tests vérifient que les images embarquées correspondent au manifeste des exports, que les 19 classes sont chargées et que les variantes d’accents/casse partagent le cache. Les rendus normale et compacte sont inspectés. Aucun changement du fonctionnement Windows n’est introduit.

## Mise à jour 0.2.1

Les 19 symboles de classes ont été présentés sur une planche puis approuvés par l’utilisateur avant intégration. Les PNG originaux sont embarqués dans l’exécutable ; leurs empreintes SHA-256 sont comparées au manifeste de la proposition approuvée.

Les tests vérifient le chargement des 19 ressources, le cache d’images figées, les variantes d’accents et de casse, le cas d’une classe inconnue et les rendus WPF des vues normale et compacte. La logique de profils, de détection et d’activation n’est pas modifiée par cette mise à jour.

## Mise à jour 0.2.0

Compilation vérifiée avec avertissements traités comme erreurs. Le rapport joint contient les résultats exécutés, sans comptabiliser les vérifications natives ignorées comme réussies.

Couverture ajoutée : migration d’une configuration v1, ordre/principal/raccourcis conservés, duplication indépendante des profils, nombre libre de combinaisons et conflits, remise à zéro des raccourcis seuls, historique borné à dix sauvegardes, restauration et préservation de l’état remplacé, exclusion réversible, alias/couleurs, badges, recherche, premier scan sans notifications massives, connexion/déconnexion, associations inconnues et homonymes, vérification des métadonnées et absence de choix arbitraire après redémarrage.

Les interfaces principale, compacte, paramètres, profils et diagnostic sont rendues hors écran avec des données fictives pour inspecter l’agencement. Le logo est chargé depuis la ressource compilée. Ces rendus ne prouvent pas le comportement natif sur le bureau.

À vérifier sur le PC avec Dofus : création et duplication d’une vraie team ; ordre et principal après changement de profil ; ajout/modification/effacement d’une combinaison ; exclusion puis réintégration ; mode compact et toujours au premier plan sur les écrans utilisés ; association visuelle des fenêtres réelles ; notifications Windows ; diagnostic avec Dofus au premier plan ; restauration choisie par l’utilisateur. La voie d’activation souris précédemment validée est conservée.

## Mise à jour 0.1.2

Le fonctionnement des boutons souris de la v0.1.1 a été confirmé par l’utilisateur dans Dofus. La v0.1.2 conserve cette activation et modifie uniquement l’affichage des raccourcis : une ligne par action, combinaisons modifiables séparément.

Le panneau WPF est vérifié automatiquement : une ligne unique pour suivant et principal, présence des deux combinaisons, conservation des entrées et de leurs index indépendants après regroupement, absence de mutation de la configuration d’origine. Une inspection visuelle du nouvel agencement n’a pas été effectuée automatiquement sur le bureau.

## Mise à jour 0.1.1

Le clavier fonctionne avec Dofus au premier plan d’après le retour utilisateur. Les boutons souris ne basculent les fenêtres que lorsque le gestionnaire est actif dans la version 0.1.0.

La 0.1.1 introduit un repli d’activation réservé à la voie souris après un refus direct. La cause exacte du défaut n’a pas pu être reproduite dans Dofus dans l’environnement automatisé ; ce repli traite l’hypothèse du droit de mise au premier plan et ajoute un diagnostic permettant de distinguer cette situation d’un clic non reçu.

Les nouveaux tests isolés vérifient :

- Le succès direct sans changement de la voie clavier.
- La tentative d’activation souris après refus, et la dissociation systématique après succès, échec ou exception.
- L’absence d’association à un thread identique ou à une fenêtre signalée bloquée.
- La confirmation par la fenêtre réellement au premier plan, plutôt que par la seule valeur de retour de l’appel Win32.
- Le routage des callbacks souris vers leur voie d’activation dédiée, sans génération d’événement Windows.
- L’annulation des clics déjà en attente après mise en pause et le maintien du filtrage des événements injectés.
- L’affichage de la source du dernier raccourci reçu.

**Test utilisateur prioritaire :** quitter la 0.1.0, lancer la 0.1.1, cliquer dans une fenêtre Dofus puis essayer Souris 2 et Souris 1, gestionnaire visible en arrière-plan puis masqué dans la barre système. Si la bascule échoue, relever le dernier raccourci reçu et le message d’activation. Aucune activation réelle de Dofus n’a été effectuée automatiquement pour valider ce correctif.

Références Win32 : [SetForegroundWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow) et [AttachThreadInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-attachthreadinput). Ces API ne garantissent pas le succès dans tous les contextes.

## Réalisé

- Compilation Release via le compilateur Windows .NET Framework, avertissements traités comme erreurs.
- Tests automatisés sans package tiers ; rapport joint dans test-results.txt.
- Analyse des titres Unity observés sur le bureau, y compris noms contenant des tirets.
- Normalisation des identités ; stabilité malgré changement de version ou de classe.
- Cycle dans les deux directions, bouclage, seuil exact de 120 ms partagé, principal et comptes hors ligne.
- Sauvegarde/relecture, remplacement atomique, fichier de secours, configuration corrompue.
- Neuf personnages, réorganisation, déconnexion, reconnexion avec nouveau HWND, changement de personnage, titre ambigu et fenêtre en attente.
- Vérification des couleurs effectives des trois fenêtres WPF et du texte du bouton d’activation.
- Détection native, changement de titre et fermeture d’une fenêtre de test créée par le processus de test.

Les scénarios de configuration utilisent des données fictives dans des dossiers de test. Aucune fermeture, reconnexion ni action en jeu n’a été effectuée sur les comptes réels.

## Limites rencontrées

L’accès automatisé au bureau a été interrompu par l’utilisateur avec Échap. Le premier affichage a montré un fond blanc, signalé par l’utilisateur ; le thème est maintenant appliqué explicitement à chaque classe de fenêtre et couvert par les tests. La version corrigée n’a pas fait l’objet d’une seconde inspection visuelle complète.

L’environnement d’exécution isole les processus de test des fenêtres de jeu du bureau. La détection de la fenêtre de test réussit, mais les fenêtres Dofus réelles ne sont pas énumérées dans ce contexte. RegisterHotKey y renvoie l’erreur Windows 5 ; les cinq tests d’intégration des raccourcis sont marqués SKIP, et non réussis.

## À vérifier avec l’exécutable lancé normalement

- Détection des comptes déjà ouverts, puis ouverture/fermeture d’un compte supplémentaire.
- Noms reconnus, indicateur du premier plan, fenêtres réduites restaurées.
- Chacun des raccourcis du script sur le clavier AZERTY et les deux boutons latéraux physiques.
- Conservation du curseur après un clic manuel dans Dofus, recalage après retour au principal.
- Raccourci direct par personnage, doublon refusé et conflit avec une autre application.
- Désactivation/réactivation : les touches et boutons doivent retrouver leur comportement normal.
- Glisser-déposer, fermeture de l’application, relance et conservation du même ordre.
- Reconnexion au même personnage et changement de personnage sur une fenêtre existante.
- Barre système, croix, réduction, F9, second lancement et Quitter.
- Démarrage avec Windows et démarrage minimisé, si ces options sont activées.
- Contraste des fenêtres principale, paramètres et capture ; mise à l’échelle Windows et écran secondaire.
- Consommation CPU/RAM au repos pendant plusieurs minutes. Aucune mesure chiffrée de performance réelle n’est revendiquée.

Une restriction d’accès Windows est signalée ; aucun contournement par injection ou simulation de touche n’est implémenté.
