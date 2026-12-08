# Historique Git reconstruit

Les commits de version proviennent des sources originales des archives ZIP. Chaque tag a ete verifie fichier par fichier, octet par octet. Les executables distribues ne sont pas inclus dans Git.

Les dates de commit correspondent a la reconstruction. Elles ne representent pas les dates originales de developpement. Aucun commit intermediaire absent des archives n'a ete invente.

| Version | Etat |
| --- | --- |
| 0.1.0 | Sources importees et verifiees, tag v0.1.0 |
| 0.1.1 | Sources importees et verifiees, tag v0.1.1 |
| 0.1.2 | Sources importees et verifiees, tag v0.1.2 |
| 0.2.0 | Sources importees et verifiees, tag v0.2.0 |
| 0.2.1 | Sources importees et verifiees, tag v0.2.1 |
| 0.2.2 | Sources importees et verifiees, tag v0.2.2 |
| 0.3.0 | Sources importees et verifiees, tag v0.3.0 |
| 0.4.0 | Sources importees et verifiees, tag v0.4.0 |
| 0.4.1 | Sources importees et verifiees, tag v0.4.1 |

Pour completer les versions manquantes avant la premiere publication, placer tous les ZIP originaux dans un dossier et relancer `tools/reconstruct-history.py --archives CHEMIN_DES_ZIP --destination NOUVEAU_DOSSIER` avec Python 3 et Git. Le script exige une destination nouvelle et refuse par defaut toute archive manquante.

Le depot GitHub distant est https://github.com/coeurrt/DofusWindowManager. Ne jamais remplacer par force un historique deja partage sans coordination.

