# Anforderungen: Pathwise Explorer

Stand: 15. November 2026. Aus dem Planungschat übernommen.

## Ziel und Technik

- Eigenständiger Datei-Explorer für Windows 11, zunächst für den Nutzer, auf Deutsch.
- Kostenlos und später öffentlich als Open Source verfügbar. Lizenzwahl noch offen.
- GitHub von Beginn an: Work-Flo-design/pathwise-explorer. Spätere Versionen sollen einfach veröffentlicht werden können.
- Geplante Basis: C#, WPF, .NET 10 LTS.
- Vorhandene Komponenten bevorzugen; Lizenzen samt Abhängigkeiten vor Übernahme prüfen, bei Unklarheit verzichten.

## Drei Bereiche und Navigation

- Links: gewohnte Baumstruktur. Reihenfolge: Favoriten; synchronisierte OneDrive-Speicherorte; über OneDrive synchronisierte SharePoint-Bibliotheken; bekannte lokale Ordner in üblicher Reihenfolge; Laufwerke nach Buchstaben inklusive Netzlaufwerke; Netzwerkadressen.
- Mitte: ausschließlich Ordner im aktuellen Navigationsort.
- Rechts: Ordner und Dateien.
- Auswahl links: Mitte zeigt die direkten Unterordner des gewählten Ortes, rechts dessen Ordner und Dateien. Die Ordner sind in diesem Zustand in Mitte und rechts identisch.
- Einfachklick auf einen Ordner in der Mitte: rechts dessen Inhalt anzeigen; Navigation der Mitte bleibt bestehen.
- Doppelklick auf einen Ordner in der Mitte: hineinnavigieren, Mitte zeigt dessen Unterordner, rechts dessen Ordner und Dateien.
- Doppelklick auf einen Ordner rechts: auch Mitte in diesen Ordner wechseln lassen.
- Doppelklick auf eine Datei: mit Standardprogramm öffnen.
- Zurück, Vorwärts, eine Ebene höher, bearbeitbare Adressleiste.
- Mehrfachauswahl, Drag-and-drop und übliche Tastenkürzel.
- Tabs können später folgen.
- Ergänzung 15.11.2026: Der Favoriten-Button soll nur die Markierung des vorher ausgewählten Knotens links entfernen. Links keinen anderen Knoten automatisch markieren.
- Ergänzung 15.11.2026: Mitte enthält immer oben einen „..“-Eintrag für die Navigation eine Ebene höher.
- Ergänzung 15.11.2026: Drag-and-drop mit Windows-Zusatztasten: Strg kopiert, Umschalt verschiebt, Alt oder Strg+Umschalt erstellt eine Verknüpfung.
- Ergänzung 15.11.2026: Nach Dateiaktionen Auswahl in der Mitte und zugehörigen rechten Inhalt erhalten. Nach „..“ den zuletzt verlassenen Ordner in der Mitte markieren.
- Ergänzung 15.11.2026: Klick auf eine freie Stelle der mittleren Liste entfernt die Auswahl und zeigt rechts wieder den Inhalt des aktuellen mittleren Navigationsortes. Scrollleisten verändern die Auswahl nicht.
- Ergänzung 15.11.2026: Verschieben in den eigenen Ordner soll wirkungslos sein; Kopieren in denselben Ordner erzeugt nummerierte Kopien mit (1), (2) usw. vor der Dateiendung.
- Ergänzung 15.11.2026: Lokal verfügbare Windows-Dateitypsymbole verwenden, ohne Grafikdateien von Windows oder Drittanbietern mitzuliefern.

## Zählung und Darstellung

- Beim Überfahren eines Ordnersymbols mit der Maus rekursive Anzahl von Unterordnern und Dateien getrennt anzeigen, z. B. „5 Unterordner, 10 Dateien“.
- Im Hintergrund zählen; währenddessen „Wird ermittelt …“ anzeigen. Oberfläche muss bedienbar bleiben.
- Ansichten rechts: kleine Symbole, große Symbole, kleine Vorschau, große Vorschau, Details.
- Vorschauen sind Miniaturansichten, kein separates Vorschaufenster.
- Miniaturen in Listenreihenfolge von oben nach unten laden, soweit für den Dateityp möglich.
- Dokumente wie Word, PDF und PowerPoint: erste Seite bzw. erste Folie. Video: möglichst erstes Bild. Tatsächliche Verfügbarkeit hängt von Windows und installierten Komponenten ab; bei fehlender Miniatur Dateisymbol anzeigen.
- Dateiendungen immer anzeigen.
- Versteckte Dateien und Systemdateien standardmäßig ausblenden. Nur über Einstellungen einblenden; bei jedem Programmstart automatisch wieder ausblenden.

## Menüband und Aktionen

- Einstellungen, Filter, Suche und Sortierung.
- Suche nach Namen im aktuellen rechten Ort und seinen Unterordnern. Suchergebnisse wirken ausschließlich auf den rechten Bereich.
- Filter schränken die rechte Liste ein, z. B. nach Dateityp.
- Schnellaktionen: Kopieren, Ausschneiden, Einfügen, Löschen, Neu, Umbenennen.
- Kontextmenü: Öffnen, Öffnen mit, Ausschneiden, Kopieren, Einfügen, Löschen, Umbenennen, als ZIP komprimieren, Pfad kopieren, Eigenschaften.
- Für ausführbare Dateien zusätzlich „Als Administrator ausführen“.
- Originale Windows-Dialoge für Eigenschaften und Öffnen mit verwenden, soweit verfügbar.
- Löschen standardmäßig in den Papierkorb, wenn unterstützt. Falls nur endgültiges Löschen möglich ist, vorher nachfragen.
- Shift + Entf: endgültig löschen. Bestätigungsdetails noch festlegen.
- Rückgängig für geeignete Dateiaktionen vorgesehen; Umfang und technische Grenzen vor Umsetzung festlegen.

## OneDrive und SharePoint

- Bereits über die OneDrive-App synchronisierte Speicherorte einbinden; keinen eigenen Synchronisierungsdienst entwickeln.
- Synchronisationsstatus anzeigen.
- „Immer auf diesem Gerät behalten“ und „Speicherplatz freigeben“ unterstützen, soweit zugängliche Windows-/Provider-Schnittstellen dies ermöglichen.
- Cloud-Spezialfunktionen früh prototypisch prüfen; vollständige Explorer-Gleichheit nicht ungeprüft voraussetzen.

## Einstellungen und Start

- Immer bei den Favoriten starten; ein zuletzt geöffneter Ordner wird nicht als Startort wiederhergestellt.
- Fenstergröße, Bereichsbreiten, Ansicht und Sortierung merken.
- Designauswahl speichern: System übernehmen (Standard), Hell, Dunkel, Kontrastreich.
- Systemmodus soll dem Windows-Thema folgen.

## Vorgeschlagene Reihenfolge

1. Projektgrundlage, Versionsverwaltung, Anforderungen und Lizenzentscheidung.
2. Lauffähiger Prototyp mit drei Bereichen und Navigation.
3. Dateiaktionen und sichere Fehlerbehandlung.
4. Ansichten, Miniaturen, Suche und Filter.
5. Cloud-/Netzwerkintegration, Zugänglichkeit und Einstellungen.
6. Installationspaket, automatisierte Erstellung und veröffentlichbare Versionen.

## Noch konkretisieren

- Projektlizenz und Urheberangabe.
- Welche Ordner die Favoriten anfangs enthalten und wie sie verwaltet werden.
- Verhalten rekursiver Zählung bei versteckten Dateien, nicht erreichbaren Orten, Verknüpfungen und Cloud-Platzhaltern.
- Exakte Suchsyntax, Sortierreihenfolge und Details-Spalten.
- Umgang mit Namenskonflikten, Drag-and-drop zwischen Laufwerken und dauerhaftem Löschen.
- Automatische Aktualisierung und Veröffentlichungsformat.
- Ergänzung 15.11.2026: Ein einfacher linker Klick auf .. behält die vorherige Mittelmarkierung und rechten Inhalt bei; nur Doppelklick/Enter navigiert.
- Ergänzung 15.11.2026: Hover- und Auswahlrückmeldung in allen drei Bereichen wie in der Mitte vereinheitlichen.
- Ergänzung 15.11.2026: Status zeigt Dateigesamtgrösse des angezeigten Ordners, bei ausgewählten Dateien zusätzlich Anzahl und Gesamtgrösse der Auswahl.
- Ergänzung 15.11.2026: Nach einer Sekunde Hover in der Mitte rekursive Anzahl von Unterordnern und Dateien ohne Größen anzeigen. Unvollständige Zählungen kenntlich machen, Cloud-Dateiinhalte nicht herunterladen.
- Ergänzung 15.11.2026: Links Drag-and-drop nur zum Umordnen vollständiger oberster Quellen, insbesondere Laufwerke als Gruppe und einzelne OneDrive-/SharePoint-Quellen. Keine Datei-Drops links und keine einzeln verschiebbaren Laufwerke.
- Ergänzung 15.11.2026: Rechts Zeilen-/Hoverfläche auf Ende der letzten Spalte begrenzen; manuelles Spaltenziehen erhalten.
- Ergänzung 15.11.2026: Bereichstrenner müssen Mindestbreiten auf beiden Seiten und Fenstergrenzen respektieren. Zeilenabstand in allen Bereichen kompakter.
- Ergänzung 15.11.2026: Ordner-Hoverzählung nach 0,5 Sekunden; links vor Beschriftungen lokal verfügbare Windows-Symbole anzeigen.

- Ergänzung 15.11.2026 / 0.3.0: Im Systemmodus Änderungen der Windows-Personalisierung während der Laufzeit übernehmen; explizite Designwahl bleibt möglich. Systemschrift, Systemschriftgröße, Fensterrahmen und verfügbare Fluent-Farben verwenden.
- Ergänzung 15.11.2026 / 0.3.0: Beim Laden kein Aufblitzen durch deaktivierte oder vorzeitig geleerte Listen.
- Ergänzung 15.11.2026 / 0.3.0: Geschäftliche OneDrive-/SharePoint-Quellen mit registrierten Windows-Symbolen, soweit verfügbar.
- Ergänzung 15.11.2026 / 0.3.0: Links Namen mit … kürzen statt horizontal zu scrollen; rechts Auswahl bei freiem Klick aufheben.
- Ergänzung 15.11.2026 / 0.3.0: Unbeschriftetes freigegebenes Logo v3 mit grünem Lämpchen als App- und Programmicon.
- Ergänzung 15.11.2026 / 0.3.0: In GitHub-Beschreibung und README Erstellung mit OpenAI Codex (GPT-6) nennen. Programmversion und Modellfamilie unterscheiden.
