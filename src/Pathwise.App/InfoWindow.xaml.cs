using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace Pathwise.App;

public partial class InfoWindow : Window
{
    internal const string RepositoryUrl = "https://github.com/Work-Flo-design/pathwise-explorer";
    internal const string ReleasesUrl = RepositoryUrl + "/releases";
    internal static string ProgramVersion => typeof(MainWindow).Assembly.GetName().Version?.ToString(3) ?? "Unbekannt";

    internal InfoWindow(bool about)
    {
        InitializeComponent();
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 40);
        Title = Heading.Text = about ? "Über PathWise Explorer" : "Hilfe";
        if (about)
        {
            VersionText.Text = "Installierte Version: " + ProgramVersion;
            VersionText.Visibility = Links.Visibility = Visibility.Visible;
            ProjectLink.NavigateUri = new Uri(RepositoryUrl);
            DownloadsLink.NavigateUri = new Uri(ReleasesUrl);
            Body.Text = "Kostenloser Datei-Explorer für Windows 11 mit drei Bereichen.\n\nErstellt mit OpenAI Codex (GPT-6).\n\nAuf GitHub findest du den Projektstand und die verfügbaren Programmpakete.";
        }
        else Body.Text =
            "Navigation\nLinks wählst du einen Speicherort. Mitte zeigt seine Unterordner; rechts siehst du Ordner und Dateien. Ein Klick in der Mitte zeigt deren Inhalt rechts. Doppelklick öffnet einen Ordner; „..“ führt eine Ebene zurück.\n\n"
            + "Tastaturauswahl\nTippe im fokussierten Bereich einen Namensanfang, zum Beispiel „abc“. Der erste passende Eintrag wird markiert. Fehlt „abc“, bleibt der längste passende Anfang „ab“ oder „a“. Nach 1,5 Sekunden Pause, einem Mausklick oder einem Bereichswechsel beginnt eine neue Eingabe. Rechts werden auch Dateien gefunden.\n\n"
            + "Ansichten und Details\nDie Ansicht rechts wählst du oben oder mit Strg + Mausrad. Symbolansichten zeigen beim Verweilen Dateigröße und Änderungsdatum; bei Bildern nach Möglichkeit die Originalauflösung. Ansicht und Sortierung werden je Ordner gespeichert.\n\n"
            + "Ordnerfilter\nDie Haken über Mitte und Rechts arbeiten unabhängig. Ein Ordner bleibt sichtbar, wenn irgendwo in seinem Unterbaum eine Datei liegt. Leere Dateien zählen ebenfalls; versteckte und Systemdateien nur entsprechend den Sitzungseinstellungen. Nicht prüfbare Zweige bleiben sichtbar. Die Prüfung läuft im Hintergrund; Ausschalten oder Navigieren bricht sie ab.\n\n"
            + "Suche rechts\nStrg+F fokussiert die Namenssuche im rechten Ordner und seinen Unterordnern. Mehrere Wörter müssen alle im Namen vorkommen; *.pdf und bericht*.docx sind möglich. Keine Inhaltssuche. Treffer zeigen unter Details ihren Speicherort. Escape oder × beendet die Suche. Ordnerwechsel links/Mitte beendet und leert die Suche; ein Trefferordner oder „Übergeordneten Ordner öffnen“ beendet die Suche.\n\n"
            + "Suchindex\nUnter Einstellungen → Suchindex sind Cachegröße, Pause, Löschen und Neuaufbau verfügbar. Erfasst werden nur angebundene Speicherorte, schnelle lokale zuerst. Keine Netzwerkfreigabensuche, keine Cloud-Originaldownloads. Verdrängte oder neue Bereiche werden bei der Suche direkt gelesen. Nicht erreichbare gespeicherte Treffer sind als ungeprüft/offline markiert. Löschen und Neuaufbau wirken sofort; mit aktiviertem Hintergrundbetrieb läuft die Erfassung auch bei geschlossenem Fenster.\n\n"
            + "Hintergrundbetrieb\nUnter Einstellungen → Suchindex kannst du den Hintergrundbetrieb und den optionalen Start bei Windows-Anmeldung einstellen. Das Symbol neben der Uhr öffnet das Fenster, pausiert die Indexierung oder beendet PathWise vollständig. Vor einem Versionswechsel bitte vollständig beenden.\n\n"
            + "Dateiaktionen\nStrg+C/X/V: Kopieren/Ausschneiden/Einfügen. F2: Umbenennen. Entf: Papierkorb; Umschalt+Entf: endgültig löschen. Beim Ziehen erzwingt Strg Kopieren, Umschalt Verschieben und Alt eine Verknüpfung.\n\n"
            + "Speicherorte und Einstellungen\nLinks lassen sich ganze Hauptquellen durch Ziehen umordnen. Papierkorb per Doppelklick, Enter oder Kontextmenü öffnen. Ordner über das Kontextmenü an den gemeinsamen Windows-Schnellzugriff anheften oder lösen.\n\n"
            + "Unter Einstellungen findest du globale Ansicht, Sortierung und Design. Versteckte und Systemdateien lassen sich nur für die laufende Sitzung einblenden. „Ordner zurücksetzen“ übernimmt wieder die globalen Vorgaben.";
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    private void Link_Navigate(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        if (e.Uri.AbsoluteUri != RepositoryUrl && e.Uri.AbsoluteUri != ReleasesUrl) return;
        try { Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        { MessageBox.Show(this, "Der GitHub-Link konnte nicht geöffnet werden: " + ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Information); }
    }
}

public partial class MainWindow
{
    private void Help_Click(object sender, RoutedEventArgs e) => new InfoWindow(false) { Owner = this }.ShowDialog();
    private void About_Click(object sender, RoutedEventArgs e) => new InfoWindow(true) { Owner = this }.ShowDialog();
}