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
