using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace DofusWindowManager.UI
{
    public sealed class DiagnosticsWindow : Window
    {
        private readonly ManagerController controller;
        private readonly Func<IList<string>> errors;
        private readonly TextBlock detection, keyboard, mouse, activation, details;
        private int keyboardStart, mouseStart, activationStart;
        public DiagnosticsWindow(Window owner, ManagerController controller, Func<IList<string>> errors)
        {
            this.controller = controller; this.errors = errors;
            var panel = DialogUi.Setup(this, owner, "Diagnostic guidé", 660, 660);
            DialogUi.Label(panel, "Cette fenêtre reste ouverte pendant les essais. Le diagnostic ne suspend pas les raccourcis.");
            detection = Step(panel, "1 · Détection", "Ouvre Dofus, puis actualise. Associe manuellement les titres non reconnus si nécessaire.");
            DialogUi.Button(panel, "Actualiser la détection", controller.Windows.Refresh);
            keyboard = Step(panel, "2 · Clavier", "Clique dans Dofus puis utilise un raccourci clavier. Le test valide la réception, sans simuler de touche.");
            mouse = Step(panel, "3 · Souris", "Dofus au premier plan, appuie sur Souris 1 ou Souris 2.");
            activation = Step(panel, "4 · Activation", "Une réception réussie ne suffit pas : la fenêtre cible doit effectivement passer au premier plan.");
            details = Step(panel, "5 · Conflits et résultat", "En cas de refus, lance Dofus et le gestionnaire normalement dans la même session Windows.");
            DialogUi.Button(panel, "Activer les raccourcis", delegate { controller.Config.Enabled = true; controller.ApplyChanges(); });
            DialogUi.Button(panel, "Recommencer les étapes clavier / souris", Reset);
            DialogUi.Button(panel, "Fermer", Close);
            controller.Updated += Refresh; Closed += delegate { controller.Updated -= Refresh; }; Reset();
        }
        private static TextBlock Step(Panel panel, string title, string instruction)
        {
            panel.Children.Add(new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(3, 16, 3, 3) });
            DialogUi.Label(panel, instruction);
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(3), Foreground = (System.Windows.Media.Brush)Application.Current.FindResource("Muted") };
            panel.Children.Add(status); return status;
        }
        private void Reset()
        {
            keyboardStart = controller.KeyboardEvents; mouseStart = controller.MouseEvents; activationStart = controller.ActivationAttempts; Refresh();
        }
        private void Refresh()
        {
            detection.Text = controller.WindowCount + " fenêtre(s), " + controller.PendingCount + " à associer. " +
                (controller.Windows.EventsAvailable ? "Notifications Windows actives." : "Contrôle périodique de secours actif.");
            keyboard.Text = controller.KeyboardEvents > keyboardStart ? "✓ Raccourci clavier reçu." : "En attente d’un appui clavier réel.";
            mouse.Text = controller.MouseEvents > mouseStart ? "✓ Raccourci souris reçu." : "En attente d’un bouton latéral réel.";
            activation.Text = controller.ActivationAttempts <= activationStart ? "En attente d’une activation." :
                controller.LastActivationSucceeded == true ? "✓ Fenêtre cible confirmée au premier plan." : "Activation refusée ou fenêtre devenue indisponible.";
            if (controller.ActivationAttempts > activationStart) activation.Text += " Cible : " + controller.LastActivationTarget + ".";
            var conflicts = errors();
            details.Text = (!controller.Config.Enabled ? "Raccourcis en pause. " : "") + (conflicts.Count == 0 ? "Aucun conflit d’enregistrement signalé." : String.Join(" ", conflicts)) +
                "\n" + (controller.LastShortcut ?? "Aucun raccourci reçu.") + "\n" + (controller.Message ?? "");
            if (controller.Config.OnlyDofus) details.Text += "\nMode Dofus uniquement : clique dans le jeu avant de tester les raccourcis de bascule.";
        }
    }
}
