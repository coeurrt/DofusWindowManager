# Validation de la livraison

## Mise à jour 0.4.1 — Bellaphone

Compilation réussie avec les avertissements traités comme erreurs. 169 tests réussis, 5 contrôles natifs de raccourcis ignorés (erreur Windows 5 dans l'environnement isolé). Le titre Unity Bellaphone, le cache et le chargement des 20 icônes embarquées, leurs empreintes et leurs coins transparents sont vérifiés. Les vues normale et compacte ont été rendues avec une Bellaphone fictive et inspectées. La détection d'un personnage Bellaphone réel reste à vérifier dans Dofus 3.8.


## Mise à jour 0.4.0

Compilation Release réussie, avertissements traités comme erreurs. **168 tests réussis et 5 vérifications natives ignorées** : RegisterHotKey renvoie toujours l'erreur Windows 5 dans l'environnement isolé. Le détail figure dans test-results.txt.

Les scénarios supplémentaires vérifient la récupération depuis .bak, le repli sur l'historique si .bak est abîmé, le fichier principal absent, l'absence de toute sauvegarde valide, la conservation de l'original corrompu sans doublon et la préservation du .bak sain lors de la sauvegarde suivante. Un fichier utilisant un format futur est refusé sans modification. Les scénarios utilisent des dossiers de test séparés.

L'export/import est vérifié par relecture du XML, conservation des profils et raccourcis, remplacement atomique, refus d'écraser le dossier interne, rejet des DTD/entités externes, sauvegarde de l'état précédent, import invalide sans effet et maintien du statut de lancement Windows. Aucun démarrage Windows réel n'est modifié par ces tests.

La recherche est vérifiée avec accents, casse, nom réel masqué par un surnom, libellé de combinaison, résultat vide et effacement. Le bouton d'accès aux raccourcis sélectionne le bon onglet. Un accent sombre conserve des textes lisibles avec un contraste d'au moins 4,5:1 contre la surface des cartes, sans modifier la valeur sauvegardée. Les vues principale, compacte, les trois onglets des paramètres, profils et diagnostic sont rendus hors écran avec des personnages fictifs et inspectés.

À essayer sur le PC :

1. Ouvrir **Paramètres → Général** et vérifier le mode Dofus uniquement ; parcourir les trois onglets à l'échelle Windows utilisée.
2. Chercher une action et un personnage dans Raccourcis, modifier une combinaison puis Annuler, recommencer puis Enregistrer.
3. Exporter via Outils vers un dossier choisi ; réimporter le fichier, vérifier le résumé et Annuler avant de réessayer en appliquant. Vérifier ensuite la présence de l'état remplacé dans Sauvegardes et restauration.
4. Vérifier Ctrl + F, Échap et Entrée dans la fenêtre principale, sans confusion avec les raccourcis globaux du jeu.
5. Tester normalement les raccourcis clavier et les deux boutons latéraux dans Dofus et hors de Dofus. Le parcours de la v0.3.0 pour pause, dernier personnage, barre système et multi-écran reste pertinent.

Les dialogues de fichiers natifs, le focus physique et les périphériques réels ne sont pas validés par les rendus hors écran. Aucun fichier de configuration réel de l'utilisateur n'est volontairement corrompu ou importé pour tester cette livraison.

## Mise à jour 0.3.0

Compilation Release réussie avec avertissements traités comme erreurs. Rapport : **142 tests réussis, 5 vérifications natives ignorées** (RegisterHotKey, erreur Windows 5 dans l'environnement isolé). Les tests ignorés ne sont pas comptabilisés comme réussis.

Couverture ajoutée : migration v2 vers v3 sans écraser une combinaison existante ; règles de pause et de contexte ; maintien des raccourcis de reprise ; retour au dernier personnage après activation ou clic manuel, hors jeu, déconnexion et changement de profil ; sérialisation des deux dispositions, rejet des coordonnées invalides et du fichier corrompu, absence de pollution des sauvegardes ; lecture native de la position d'une fenêtre de test cachée.

Un adaptateur Win32 simulé vérifie les enregistrements incrémentaux et leur nettoyage, la conservation de la commande de reprise pendant les transitions, les modificateurs anti-répétition, la suspension complète en édition et le blocage d'un message devenu hors contexte. Le callback souris est aussi testé hors contexte : transmission normale sans action. Ces tests ne remplacent pas un essai des périphériques physiques.

Les cinq interfaces sont rendues hors écran avec des personnages fictifs, puis inspectées. Aucun jeu réel n'est activé par cette procédure. À essayer avec l'exécutable lancé normalement :

1. **Pause** : Ctrl + Alt + P, puis vérifier que les raccourcis de personnages sont libérés et que F9 et Ctrl + Alt + P restent utilisables, même gestionnaire masqué.
2. **Dofus uniquement** : activer l'option, tester les deux boutons latéraux dans Dofus puis dans un navigateur ; changer plusieurs fois de fenêtre, vérifier aussi Alt + Échap. Le mode est désactivé par défaut.
3. **Dernier personnage** : visiter A puis B par clic manuel, essayer Ctrl + Alt + Retour arrière deux fois ; tester depuis une autre application, après déconnexion et après changement de profil.
4. **Barre système** : ouvrir le menu, activer un compte, vérifier l'ordre, le principal, les comptes déconnectés et les statuts actif/pause/hors Dofus. Vérifier aussi le retour au dernier personnage.
5. **Position** : déplacer/redimensionner les deux vues, maximiser, réduire, masquer, quitter puis relancer. Tester les écrans et les échelles Windows utilisés, puis un débranchement d'écran secondaire. Vérifier aussi le démarrage minimisé.
6. **Migration** : vérifier les raccourcis personnalisés conservés. Si Ctrl + Alt + P ou Retour arrière était déjà occupé dans l'application, la nouvelle action doit rester non définie.

La voie souris validée par l'utilisateur en v0.1.1 est conservée. L'observation native du premier plan, la libération effective des touches par Windows, les menus de barre système et la restauration multi-écran nécessitent encore ces essais réels.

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

