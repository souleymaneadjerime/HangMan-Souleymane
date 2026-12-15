using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;        // pour changer la couleur du chrono (Brushes)
using System.Windows.Threading;    // pour le DispatcherTimer (le chrono)

namespace Hangman
{
    public partial class MainWindow : Window
    {
        // Nombre d'erreurs maximum autorisées
        private const int MAX_ERREURS = 7;

        // Durée d'une partie en secondes
        private const int DUREE_PARTIE = 45;

        // Liste des mots possibles (pays, en majuscules et sans accent
        // car le clavier va de A à Z). Tu peux en ajouter ou les remplacer.
        private readonly string[] pays =
        {
            "FRANCE", "ALLEMAGNE", "ESPAGNE", "ITALIE", "PORTUGAL", "JAPON",
            "BRESIL", "CANADA", "MAROC", "SENEGAL", "ALGERIE", "TUNISIE",
            "ARGENTINE", "AUSTRALIE", "EGYPTE", "MEXIQUE", "NORVEGE", "SUEDE",
            "TURQUIE", "ISLANDE", "COLOMBIE", "MADAGASCAR"
        };

        private readonly Random hasard = new Random();

        private string motSecret;                    // le pays à deviner
        private int erreurs;                         // nombre d'erreurs commises
        private HashSet<char> lettresTrouvees;       // les bonnes lettres déjà trouvées
        private UIElement[] partiesCorps;            // les 7 morceaux du bonhomme, dans l'ordre

        private DispatcherTimer chrono;              // le timer WPF (il "tique" toutes les secondes)
        private int tempsRestant;                    // secondes qui restent

        public MainWindow()
        {
            InitializeComponent();

            // On range les 7 parties du dessin dans un tableau, dans l'ordre d'apparition :
            // partiesCorps[0] = tête (Terre), [1] = corps, ... [6] = pieds
            partiesCorps = new UIElement[]
            {
                Pendu_Tete, Pendu_Corps, Pendu_BrasG, Pendu_BrasD,
                Pendu_JambeG, Pendu_JambeD, Pendu_Pieds
            };

            // On crée le timer : il appelle Chrono_Tick toutes les 1 seconde
            chrono = new DispatcherTimer();
            chrono.Interval = TimeSpan.FromSeconds(1);
            chrono.Tick += Chrono_Tick;

            NouvellePartie();
        }

        // ===== Lance une nouvelle partie =====
        private void NouvellePartie()
        {
            // 1) On choisit un pays au hasard
            motSecret = pays[hasard.Next(pays.Length)];

            // 2) On remet tout à zéro
            erreurs = 0;
            lettresTrouvees = new HashSet<char>();
            TB_Erreurs.Text = "Erreurs : 0 / " + MAX_ERREURS;
            TB_Message.Text = "Choisis une lettre !";

            // 3) On cache tout le bonhomme
            foreach (UIElement partie in partiesCorps)
                partie.Visibility = Visibility.Hidden;

            // 4) On réactive toutes les lettres du clavier
            foreach (Button b in Grid_Clavier.Children.OfType<Button>())
                b.IsEnabled = true;

            // 5) On affiche le mot avec des _
            AfficherMot();

            // 6) On relance le chrono à 45 secondes
            tempsRestant = DUREE_PARTIE;
            AfficherTemps();
            chrono.Start();
        }

        // ===== Affiche le mot : lettres trouvées visibles, les autres en "_" =====
        private void AfficherMot()
        {
            // Pour chaque lettre du mot : si elle est trouvée on l'affiche, sinon "_"
            // string.Join met un espace entre chaque caractère (plus lisible)
            TB_Mot.Text = string.Join(" ",
                motSecret.Select(c => lettresTrouvees.Contains(c) ? c.ToString() : "_"));
        }

        // ===== Clic sur une lettre du clavier (les 26 boutons utilisent cette méthode) =====
        private void BTN_Lettre_Click(object sender, RoutedEventArgs e)
        {
            // sender = le bouton sur lequel on a cliqué ; on récupère sa lettre
            Button bouton = (Button)sender;
            char lettre = bouton.Content.ToString()[0];

            // On désactive le bouton : on ne peut pas rejouer la même lettre
            bouton.IsEnabled = false;

            if (motSecret.Contains(lettre))
            {
                // --- Bonne lettre ---
                lettresTrouvees.Add(lettre);
                AfficherMot();
                TB_Message.Text = "Bien joué, la lettre " + lettre + " est dans le mot !";

                // Si le mot ne contient plus de "_", c'est gagné
                if (!TB_Mot.Text.Contains("_"))
                    FinDePartie(true);
            }
            else
            {
                // --- Mauvaise lettre : une partie du corps apparaît ---
                // erreurs vaut 0 avant : partiesCorps[0] (la tête) apparaît à la 1re erreur
                partiesCorps[erreurs].Visibility = Visibility.Visible;
                erreurs++;
                TB_Erreurs.Text = "Erreurs : " + erreurs + " / " + MAX_ERREURS;
                TB_Message.Text = "Raté, pas de " + lettre + " dans le mot.";

                // 7 erreurs : perdu
                if (erreurs >= MAX_ERREURS)
                    FinDePartie(false);
            }
        }

        // ===== Appelée toutes les secondes par le timer =====
        private void Chrono_Tick(object sender, EventArgs e)
        {
            tempsRestant--;          // une seconde de moins
            AfficherTemps();

            // Plus de temps : la partie est perdue
            if (tempsRestant <= 0)
                FinDePartie(false, true);
        }

        // ===== Met à jour l'affichage du chrono =====
        private void AfficherTemps()
        {
            TB_Timer.Text = "⏱ " + tempsRestant + " s";

            // Les 10 dernières secondes, le chrono passe en rouge pour mettre la pression
            if (tempsRestant <= 10)
                TB_Timer.Foreground = Brushes.Red;
            else
                TB_Timer.Foreground = Brushes.Gold;
        }

        // ===== Fin de partie (gagnée ou perdue) =====
        // tempsEcoule = true si on a perdu parce que le chrono est arrivé à 0
        private void FinDePartie(bool gagne, bool tempsEcoule = false)
        {
            // On arrête le chrono, la partie est terminée
            chrono.Stop();

            // On bloque tout le clavier
            foreach (Button b in Grid_Clavier.Children.OfType<Button>())
                b.IsEnabled = false;

            if (gagne)
            {
                TB_Message.Text = "🎉 Bravo, tu as trouvé : " + motSecret + " !";
            }
            else
            {
                // On révèle le mot
                TB_Mot.Text = string.Join(" ", motSecret.ToCharArray());

                if (tempsEcoule)
                    TB_Message.Text = "⏰ Temps écoulé ! Le pays était : " + motSecret;
                else
                    TB_Message.Text = "💀 Perdu... Le pays était : " + motSecret;
            }
        }

        // ===== Bouton "Recommencer" =====
        private void BTN_Recommencer_Click(object sender, RoutedEventArgs e)
        {
            NouvellePartie();
        }

        // ===== Menu contextuel (clic droit) =====
        private void Menu_Recommencer_Click(object sender, RoutedEventArgs e)
        {
            NouvellePartie();
        }

        private void Menu_Quitter_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}