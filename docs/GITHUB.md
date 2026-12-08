# GitHub

Le compte GitHub connecté est `coeurrt`. Le nom prévu pour le dépôt est `DofusWindowManager`.

L'historique local contient les neuf versions de la 0.1.0 à la 0.4.1, avec un commit et un tag par archive source. Les tags ont été vérifiés contre les ZIP, fichier par fichier et octet par octet. Le fichier `history-sources.json` conserve les empreintes des archives.

## Mettre en ligne

1. Créer sur GitHub un dépôt privé nommé `DofusWindowManager`, sans README, licence ni `.gitignore`.
2. Ouvrir `tools/Publish-GitHub.cmd` depuis l'Explorateur Windows, ou exécuter depuis le dossier du dépôt :

   ```powershell
   & 'C:\Program Files\Git\bin\git.exe' push --atomic https://github.com/coeurrt/DofusWindowManager.git main --tags
   ```

La commande envoie la branche et tous les tags ensemble, sans forcer le remplacement d'un historique distant. Git peut ouvrir la connexion GitHub habituelle.

Le script est utile lorsque l'environnement de travail isolé ne dispose pas d'accès réseau sortant pour Git. Il s'exécute sur le PC de l'utilisateur avec ses accès Git habituels.
