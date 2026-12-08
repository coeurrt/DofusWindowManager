# Analyse de dofus-switch.ahk

Le fichier fourni utilise AutoHotkey v2. Il ne comporte pas de noms de personnages codés en dur. Ses quatre raccourcis d’enregistrement créent un tableau de HWND uniquement en mémoire. Le principal est aussi un HWND en mémoire.

| Comportement original | v0.1.0 |
| --- | --- |
| Ctrl+Alt+& / é / " / ' enregistre la fenêtre active aux rangs 1–4 | Même combinaison par défaut, avec déplacement de l’entrée du personnage au rang demandé |
| Ctrl+Alt+² mémorise la fenêtre active comme principal | Mémorise l’identité d’un personnage Dofus actif |
| Alt+² et XButton1 activent le principal | Conservé ; synchronise le curseur de cycle |
| Alt+Échap et XButton2 avancent le curseur | Conservé, avec retour au début |
| Alt+Maj+Échap recule le curseur | Conservé, avec retour à la fin |
| LastSwitch partagé, minimum 120 ms | Conservé entre les deux directions |
| Un clic manuel dans Dofus ne modifie pas DofusIndex | Conservé |
| F9 affiche l’état dans une MsgBox | Affiche la fenêtre principale actualisée |
| Échec silencieux si le HWND n’existe plus | Statut hors ligne et message en cas d’activation impossible |

## Adaptations explicites

1. L’enregistrement manuel n’est plus nécessaire : les personnages sont détectés et persistés automatiquement.
2. Un rang manuel **déplace** une entrée au lieu d’écraser le HWND d’un autre compte ou de créer des doublons. Un rang supérieur au nombre de personnages place l’entrée à la fin ; il ne crée pas de trou.
3. Les personnages hors ligne sont ignorés par le cycle. Le script pouvait consommer un appui sur une case fermée.
4. Le raccourci d’enregistrement du principal accepte uniquement un personnage Dofus identifié. Le script d’origine pouvait enregistrer n’importe quelle application active.
5. Le principal se reconnecte par identité au lieu de perdre sa référence avec son ancien HWND.
6. F9 ouvre l’interface, sans boîte de dialogue bloquante.
7. L’activation directe par raccourci ou par bouton de l’interface recale aussi le curseur ; ces actions n’existaient pas dans le script.
8. Aucun WinWaitActive bloquant de 200 ms n’est utilisé. SetForegroundWindow est appelé immédiatement et son refus est signalé.
9. Les confirmations MsgBox après enregistrement deviennent des messages dans la fenêtre.

Le comportement ne peut donc pas être décrit comme identique dans tous les cas limites. Ces adaptations permettent la détection automatique, la persistance et la gestion propre des fenêtres fermées demandées.
