# Validation de la livraison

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
