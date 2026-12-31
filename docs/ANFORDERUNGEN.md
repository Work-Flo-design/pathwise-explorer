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
- Ansichten rechts in Anlehnung an Windows Explorer: Extra große Symbole, Große Symbole, Mittelgroße Symbole, Kleine Symbole und Details. Liste, Kacheln und Inhalt sind auf ausdrücklichen Nutzerwunsch ausgeschlossen. Keine separaten Ansichtsarten „kleine/große Vorschau“.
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


## Für die nächste Änderung vorgemerkt – Papierkorb und gemeinsamer Schnellzugriff

- Windows-Papierkorb als eigenes Objekt links anzeigen. Vorerst das native Windows-Papierkorbfenster öffnen. Später den Papierkorb mit gleichem Erscheinungsbild und Bediengefühl direkt in PathWise integrieren.
- Ordner-Kontextmenü um „An Schnellzugriff anheften“ erweitern.
- Windows Explorer und PathWise sollen dieselben angehefteten Ordner verwenden und Änderungen aus beiden Richtungen berücksichtigen. Keine getrennte PathWise-Anheftungsliste. Die bisher fest vorgegebenen Favoriten vollständig durch diese Windows-Anheftungen ersetzen; keine automatische Verdopplung der unter „Dieser PC“ aufgeführten Benutzerordner. Auch der Favoriten-Startort und Favoriten-Button verwenden künftig diese Anheftungen. Eine leere Liste bleibt leer, bis Ordner angeheftet sind.
- „Von Schnellzugriff lösen“ für bereits angeheftete Ordner ist ebenfalls ausdrücklich gewünscht.
- Die technische Unterstützung auf Windows 11 ist vor Umsetzung zu prüfen; keine direkte Bearbeitung interner Windows-Schnellzugriffsdateien.

## Vorgemerkt: globale Vorgaben und Einstellungen je Ordner (15.11.2026)

- Menüpunkt „Einstellungen“ für globale Standards: Sortiermerkmal und Richtung, rechte Ansicht (Extra große Symbole, Große Symbole, Mittelgroße Symbole, Kleine Symbole, Details) und Fensterdesign (System übernehmen, Hell, Dunkel, Kontrastreich).
- Für einen Ordner gelten zunächst die globalen Vorgaben. Wird dort Sortierung oder Ansicht geändert, diese Abweichung pro Ordner lokal über Programmneustarts hinweg speichern und bei erneutem Anzeigen wiederherstellen. Maßgeblich ist der rechts tatsächlich angezeigte Ordner, auch bei einfacher Auswahl in der Mitte.
- Änderungen globaler Standards wirken auf Ordner ohne eigene Abweichung. Vorgeschlagene Ergänzung: Aktion „Für diesen Ordner auf globale Vorgaben zurücksetzen“.
- Versteckte und Systemdateien über Einstellungen einblendbar. Die bestehende Anforderung bleibt: nur für die laufende Sitzung; bei jedem Programmstart beide wieder ausblenden. Diese Schalter nicht als dauerhafte Ordnerabweichung speichern.
- Cloudquellen sollen ebenfalls Miniaturansichten erhalten. Zunächst Dateitypsymbol zeigen, dann asynchron durch verfügbare Inhaltsminiatur ersetzen. Falls keine Miniatur erzeugt werden kann, Dateitypsymbol behalten.
- Präzisierung des Nutzers: Windows-Miniaturdienste und vorhandene Cloudprovider-Miniaturen verwenden, damit für ein Vorschaubild möglichst kein vollständiger Dateiinhalt heruntergeladen werden muss. Die frühere binäre Rückfrage „Datei herunterladen oder nur Cache“ greift zu kurz und ist durch diese technische Prüfung ersetzt. Kein pauschaler Voll-Download-Fallback freigegeben.
- Technische Empfehlung: Nur tatsächliche Ordnerabweichungen in lokaler Benutzerkonfiguration speichern; keine Zusatzdateien in besuchten Ordnern, kein Synchronisieren oder Committen privater Pfadlisten.


## Präzisierung: Windows-Ansichten und Cloud-Miniaturen (15.11.2026)

- Die fünf ausgewählten Windows-Ansichten gelten sowohl für globale Vorgaben als auch für gespeicherte Abweichungen je Ordner. Liste, Kacheln und Inhalt entfallen ausdrücklich.
- Windows liefert Icon oder Inhaltsminiatur passend zur unterstützten Darstellung/Größe; zunächst Dateisymbol anzeigen und bei Verfügbarkeit asynchron durch Miniatur ersetzen. Vom Nutzer korrigiert: „Kleine Symbole“ zeigt Dateitypsymbole ohne Foto-Miniaturen. „Mittelgroße Symbole“, „Große Symbole“ und „Extra große Symbole“ zeigen verfügbare Inhaltsminiaturen entsprechend Windows Explorer; „Details“ bleibt die tabellarische Ansicht mit kleinen Dateitypsymbolen.
- Windows-Shell-Miniaturcache und registrierte Thumbnailanbieter bevorzugen. Cloudanbieter können Miniaturen für Platzhalter liefern, ohne die ganze Originaldatei lokal vorzuhalten. Abruf und Speicherung kleiner Vorschaudaten sind von Download des vollständigen Originals zu unterscheiden.
- Technische Kandidaten: IShellItemImageFactory.GetImage und IThumbnailCache; reine Cache-Abfrage allein deckt noch nicht separat vom Provider abrufbare Miniaturen ab. Gewöhnliche Extraktion ist keine Garantie gegen Hydrierung. Vor Freigabe Cloudzustand/Datentransfer mit eigens angelegten Cloud-Testdateien prüfen; ohne nachgewiesenen geeigneten Weg Dateisymbol beibehalten.
- Zusätzlich prüfen, ob eine eingebettete Windows-Shell-Ansicht über IExplorerBrowser besser geeignet ist als eigene WPF-Layouts. Keine Vorabentscheidung zum Austausch des rechten Bereichs: Zusammenspiel mit Drei-Bereiche-Navigation, gespeicherten Ansichten, Design, Auswahl und Dateiaktionen zuerst bewerten. C#/WPF/.NET 10 bleiben gesetzt.
- Keine zusätzlichen Bibliotheken oder fremden Beispielcode ohne konkrete Lizenzprüfung übernehmen.


## Verbindliche Etappen und Freigabe (15.11.2026)

1. Version 0.4.0: Papierkorb als eigener Eintrag links; zunächst natives Windows-Papierkorbfenster öffnen. In 0.4.0 umgesetzt; Nutzertest steht aus.
2. Version 0.5.0: gemeinsamer Windows-Schnellzugriff mit Anheften/Lösen und Ablösung der bisherigen Favoriten.
3. Version 0.6.0: Einstellungen, die fünf ausgewählten Windows-Ansichten, gespeicherte Abweichungen je Ordner und Miniaturen.
- Mit 0.5.0 und 0.6.0 ausdrücklich warten, bis der Nutzer 0.4.0 getestet und die Fortsetzung freigegeben hat.
- Die spätere Integration des Papierkorbinhalts direkt in PathWise bleibt ein gesonderter zukünftiger Schritt.


## Freigabe und Stand 0.5.0 (15.11.2026)

- Nutzer bestätigt: Papierkorb 0.4.0 funktioniert. Fortsetzung mit 0.5.0 ausdrücklich freigegeben.
- Gemeinsamer Windows-Schnellzugriff in 0.5.0 umgesetzt; feste PathWise-Favoriten entfernt. Startansicht und Button heißen entsprechend „Schnellzugriff“.
- Anheften/Lösen eines einzelnen Ordners verwendet Windows-Anheftungen; Änderungen aus Windows werden per Aktivierung, F5 und periodischem Abgleich im aktiven Fenster übernommen.
- 0.6.0 ausdrücklich noch nicht beginnen: erst nach Nutzertest von 0.5.0 und Freigabe fortsetzen. Diese Anweisung ersetzt die frühere Warteschranke vor 0.5.0.


## Papierkorb-Bedienung korrigiert in 0.5.1 (15.11.2026)

- Einfachklick markiert den Papierkorb, ohne ihn zu öffnen.
- Ziehen mit gedrückter linker Maustaste ändert ausschließlich die Reihenfolge der Hauptquellen. Auch beim Loslassen kein Papierkorbfenster öffnen.
- Doppelklick, Enter oder Kontextmenü „Öffnen“ öffnen den nativen Windows-Papierkorb.
- Diese Vorgabe ersetzt das zuvor implementierte Öffnen bei Einzelklick. 0.6.0 bleibt bis zum Test der aktuellen 0.5.x-Version und Freigabe zurückgestellt.

## Freigabe und Umsetzung 0.6.0 mit Fenstergrößen (15.11.2026)

- Ganze 0.6.0 ausdrücklich freigegeben; frühere Warteschranken aufgehoben.
- Fenstergröße, maximierten Zustand/Restoregröße und Breiten aller drei Bereiche beim Schließen merken.
- Ohne gespeicherte Bereichsbreiten links und Mitte je ein Viertel, rechts die Hälfte der verfügbaren Inhaltsbreite (1:1:2). Bestehende Breiten übernehmen.
- Globale Vorgaben für Design, Sortierfeld/-richtung und genau fünf Ansichten: Extra große, Große, Mittelgroße, Kleine Symbole und Details. Liste/Kacheln/Inhalt entfallen.
- Ansicht-/Sortieränderungen je rechtem Ordner speichern; Zurücksetzen auf globale Vorgaben anbieten.
- Hidden/System getrennt für laufende Sitzung einblenden, nach Neustart aus. Systemschalter umfasst auch kombinierte System-/Hidden-Attribute.
- Drei größere Symbolansichten mit verfügbaren Windows-Miniaturen; Kleine/Details mit Dateitypsymbolen. Zuerst Icon, dann asynchron Miniatur. Kein vollständiger Cloud-Originaldownload als Rückfall.
- In 0.6.0 umgesetzt; eigene Online-OneDrive-JPEG-Testkopie blieb bei erfolgreichem Miniaturabruf online-only. Prüfungen/Einschränkungen siehe STAND.md.

## Korrektur und Ergänzung 0.6.1 (15.11.2026)

- Symbolansichten müssen auch in Ordnern mit über 7500 Bildern weitere Objekte beim Scrollen sichtbar nachladen; Details funktioniert bereits.
- Dateien ohne Inhaltsvorschau sollen die bestmöglichen verfügbaren Windows-Dateitypsymbole in passender Auflösung verwenden. Keine Vergrößerung ausschließlich des 16-Pixel-Icons. Keine Umzeichnung fremder Icons in vermeintliche Vektorfassungen.
- In 0.6.1 korrigiert: visuelle Container-Wiederanbindung, erneuter Ladebeginn recycelter Bilder, native Windows-Typicons bis 256 Pixel. Verifikation mit 8000 synthetischen Einträgen; echte Nutzerbilder nicht für Tests verwenden.

## Vorgemerkt für die nächste Anpassung – noch nicht umsetzen (15.11.2026)

- Bei .exe-Dateien im Kontextmenü „Als Administrator ausführen“ direkt unter „Öffnen mit …“ einordnen.
- Nutzer hat ausdrücklich nur das Vormerken beauftragt. Jetzt keine Codeänderung, keinen Build und keine neue Programmversion dafür erstellen.

## Weitere Vormerkung für die nächste Anpassung (15.11.2026)

- Im rechten Dateibereich mit Strg (Ctrl) + Mausrad die Ansichtsgröße ändern.
- Ausschließlich vormerken; noch nicht im Programm umsetzen. Die vorherige Vormerkung zur Position von „Als Administrator ausführen“ bleibt bestehen.

## Vorgemerkt: horizontales Scrollen in der rechten Detailsansicht (15.11.2026)

- Nutzer meldet in 0.6.1: Horizontales Scrollen verschiebt die Datei-/Ordnerzeilen, während die Spaltenüberschriften stehen bleiben.
- Für die nächste Anpassung korrigieren: Spaltenüberschriften und Zeilen horizontal synchron bewegen, sodass die Werte unter den zugehörigen Überschriften bleiben.
- Horizontalen Scrollbalken nur anzeigen, wenn die tatsächliche Spaltengesamtbreite den verfügbaren sichtbaren Bereich überschreitet. Keine unnötige horizontale Scrollstrecke, wenn alle Spalten hineinpassen.
- Ausschließlich vorgemerkt; Nutzer hat noch keine Umsetzung beauftragt. Bisherige Vormerkungen (Position von „Als Administrator ausführen“ und Strg + Mausrad zur Ansichtsgröße) bleiben bestehen.

### Ergänzende Beobachtung zum horizontalen Scrollbalken (15.11.2026)

- Der zunächst unnötige horizontale Scrollbalken verschwindet, sobald der Nutzer die Bereichsbreite verändert.
- Anschließend verhält sich seine Sichtbarkeit korrekt: Beim Verkleinern des rechten Bereichs bleibt er ausgeblendet, solange alle Spalten noch Platz haben.
- Bei der späteren Fehlersuche daher insbesondere die anfängliche Berechnung/Aktualisierung von Inhalts- und Viewportbreite sowie den durch Größenänderung ausgelösten Layoutabgleich prüfen. Dies ist eine Prüfrichtung, noch keine bestätigte Ursache.
- Die vorgemerkte Synchronisierung von Spaltenüberschriften und Zeilen bleibt erforderlich. Weiterhin nur dokumentieren, noch nicht umsetzen.

## Vorgemerkt: Detail-Tooltips in Symbolansichten (15.11.2026)

- Im rechten Bereich bei allen Ansichten außer Details beim Mouseover Dateigröße und Änderungsdatum anzeigen.
- Bei Bildern nach Möglichkeit zusätzlich die originale Bildauflösung (Breite × Höhe in Pixeln) anzeigen, sofern dies mit geringem Aufwand über verfügbare Metadaten möglich ist.
- Falls die Bildauflösung unverhältnismäßigen Aufwand erfordert oder dafür ein Cloud-Original zusätzlich heruntergeladen werden müsste, Dateigröße und Änderungsdatum genügen lassen. Die Größe des Miniaturbilds nicht als Originalauflösung ausgeben.
- Gehört zu den vorgemerkten Anpassungen; noch keine Umsetzung starten. Bisherige Vormerkungen bleiben bestehen.

## Freigabe und Umsetzung aller Vormerkungen in 0.6.2 (15.11.2026)

- Nutzer hat alle vorgemerkten Anpassungen ausdrücklich zur Umsetzung in der nächsten Version freigegeben. Frühere „noch nicht umsetzen“-Hinweise sind für diese Punkte aufgehoben.
- Umgesetzt: Adminpunkt bei .exe direkt unter Öffnen mit; Strg + Mausrad ändert die rechte Ansicht in der bestehenden fünfstufigen Größenreihenfolge; gemeinsame horizontale Bewegung von Kopfzeile und Inhalt mit Scrollbalken nur bei tatsächlichem Überstand; Detail-Tooltips in Symbolansichten mit Größe/Änderungsdatum und verfügbarer Originalbildauflösung.
- Zusätzlich während Umsetzung freigegeben und umgesetzt: Darstellung-Dropdown aus der Kopfleiste vollständig entfernen; Designauswahl ausschließlich im Einstellungsmenü erhalten.
- Bildauflösung bei Cloudpfaden nur aus schnell verfügbaren Windows-Metadaten, kein Originaldownload. Fehlende Auflösung verhindert den Tooltip mit Basisangaben nicht.
- Version 0.6.2. Verifikation und Bedienungsdetails siehe aktueller Stand in STAND.md.

## Vorgemerkt nach 0.6.2: Hilfemenü und Über-Fenster – noch nicht umsetzen (15.11.2026)

- Rechts neben „Einstellungen“ einen Menüpunkt „Hilfe“ ergänzen.
- Darunter die Auswahl „Hilfe“ und „Über PathWise Explorer“ anbieten. Etablierte Schreibweise des Programms beibehalten.
- Im Über-Fenster die installierte Programmversion und einen anklickbaren GitHub-Link zur Quelle der aktuellen Version anzeigen.
- Nutzer fragt zusätzlich nach Erkennung einer neueren Version. Technisch über GitHub-Releases möglich. Empfehlung: zunächst manuell ausgelöste Prüfung mit Zuständen aktuell/neue Version verfügbar/nicht prüfbar. Offline-/API-/Zugriffsfehler niemals als „aktuell“ ausgeben. Noch keine abschließende Entscheidung zur automatischen/manuellen Auslösung.
- Veröffentlichte Releases als verlässliche Versionsquelle planen; Commit-Sicherung im Repository ist noch kein Release. Bei privatem Repository ist für die Abfrage Zugriff erforderlich. Keine Zugangsdaten in die Anwendung einbauen. Keine Veröffentlichung oder Sichtbarkeitsänderung damit beauftragt.
- Ausschließlich vormerken. Gehört nicht zur fertig geprüften Implementierung 0.6.2; noch keinen Code dafür schreiben.
- Referenz: https://docs.github.com/en/rest/releases/releases#get-the-latest-release

## Verbindlich vor Veröffentlichung einplanen: Updateprüfung und Installer (15.11.2026)

- Nutzer bestätigt ausdrücklich: nur vormerken, noch nicht umsetzen. Erst in der Vorbereitung der tatsächlichen Veröffentlichung durchführen; keine Veröffentlichung oder Änderung der Repository-Sichtbarkeit damit freigegeben.
- Updateprüfung entsprechend Empfehlung: In Einstellungen ein-/ausschaltbare Prüfung beim Programmstart. Bei neuer Version wegklickbare Meldung mit „Später“ und Link zur Downloadseite. Zusätzlich manuelle Prüfung im geplanten Über-Fenster. Offline-/API-Fehler nicht als „aktuell“ ausgeben.
- Versionsquelle sind künftig fertige GitHub-Releases samt installierbarem Programmpaket. Vorerst kein selbsttätiges Überschreiben der laufenden Installation. Ein vollständiger integrierter Updater bleibt eine spätere eigene Erweiterung.
- Vor Veröffentlichung einen Installer vorsehen: Installation für aktuellen Benutzer; mit Administratorrechten zusätzlich wählbar für alle Benutzer. Gewünschte unterstützte Integrationen einzeln auswählbar, insbesondere Startmenüeintrag und Windows-Kontextmenü (z. B. „Mit PathWise Explorer öffnen“). Keine automatische Ersetzung des Windows-Standardexplorers.
- Bei Installation für alle Benutzer Programm und gewählte unterstützte Startmenü-/Kontextmenüregistrierungen systemweit einrichten. Einstellungen weiterhin je Benutzer getrennt halten; späteres Update/Deinstallation müssen den Installationsumfang berücksichtigen.
- An Taskleiste anheften ebenfalls als Nutzerwunsch vormerken, mit Windows-Grenze: Laut Microsoft darf die Taskbar-Pinning-API nicht aus dem Installer aufgerufen werden; sie benötigt eine aktive Anwendung, ausdrückliche Nutzerinteraktion und Zustimmung. Daher unterstütztes Anheftangebot nach Installation/Programmstart für den jeweiligen Benutzer planen. Kein stilles Anheften in fremden Benutzerprofilen und keine Umgehung von Windows-Vorgaben.
- Installertechnik und etwaige Komponenten später auswählen und deren Lizenzen/Abhängigkeiten vor Übernahme prüfen. Noch kein Installerprojekt, keine Registry- oder Systemänderungen, kein Build für diese Vormerkung.
- Referenzen: https://learn.microsoft.com/en-us/windows/win32/msi/installation-context und https://learn.microsoft.com/en-us/windows/apps/develop/windows-integration/pin-to-taskbar

## Vorgemerkt: größere Klickfläche für Aufklapppfeile links (16.11.2026)

- Im linken Navigationsbaum soll das gesamte Quadrat um den kleinen Aufklapppfeil vor einem Ordner auf Klick reagieren, nicht nur der Pfeil selbst.
- Quadratbreite und -höhe ungefähr entsprechend der Höhe des benachbarten Ordnersymbols bemessen. Sichtbaren Pfeil kompakt beibehalten.
- Nutzer hat ausdrücklich auf „vormerken“ präzisiert. Noch nicht umsetzen; keine Codeänderung oder neue Version dafür erstellen.

## Vorgemerkt: Tastaturauswahl nach Namensanfang im fokussierten Bereich (16.11.2026)

- Im aktuell fokussierten Navigations-/Listenbereich durch aufeinanderfolgende Texteingabe den ersten Eintrag mit passendem Namensanfang markieren und sichtbar machen.
- Links und Mitte gilt dies für Ordner; rechts für Ordner und Dateien.
- Rückfall auf den längsten passenden eingegebenen Präfix: Bei „abc“ zuerst ersten Treffer mit „abc“ wählen; fehlt dieser, Treffer mit „ab“ beibehalten/wählen; fehlt auch dieser, ersten Treffer mit „a“ beibehalten/wählen.
- Nur vormerken, noch nicht umsetzen. Vorhandene Vormerkungen und die Warteschranke für Updateprüfung/Installer bis zur Veröffentlichungsvorbereitung bleiben bestehen.

## Freigabe und Umsetzung 0.6.3 (16.11.2026)

- Erste vier vorgemerkte Punkte zur Umsetzung freigegeben: größere Klickfläche um linke Aufklapppfeile, Tastaturauswahl mit Präfix-Rückfall, Hilfe-Menü rechts neben Einstellungen, Über-Fenster mit installierter Version und GitHub-Links.
- In 0.6.3 umgesetzt. Tastaturauswahl verwendet erste passende Einträge in aktueller Reihenfolge und Rückfall auf längsten passenden Anfang. Neue Eingabe nach 1,5 Sekunden Pause, Bereichs-/Ordnerwechsel oder Klick. Bereits sichtbare Baumknoten durchsuchen, keine verborgenen Kinder vorausladen.
- Updateprüfung (automatisch/manuell), vollständiger Updater und Installer mit Startmenü-/Kontextmenü-/Taskleistenintegration auf unbestimmte Zeit zurückstellen; frühere Veröffentlichungsvorbereitung dafür aufgehoben. Über-Fenster enthält derzeit ausschließlich Versionsangabe und Links, keine Versionsabfrage.
- Zusätzlich vom Nutzer beauftragt: ZIP-Programmpakete für jeweilige Releases auf GitHub bereitstellen, insbesondere aktuellste Version. Bestehende Sichtbarkeit nicht verändern. Ältere Pakete ohne passenden Quellcode-Commit in gekennzeichnetem Archiv bereitstellen.

## Darstellungskorrektur 0.6.4 (16.11.2026)

- Hover-/Pressed-Beschriftung der rechten Spaltenköpfe kontrastreich darstellen; helle Schrift auf heller WPF-Hoverfläche korrigieren.
- Hilfe-Menü in der Kopfleiste sichtbar genauso hoch wie Einstellungen gestalten; lesbare Beschriftung und bestehendes Untermenü beibehalten.
- Nutzer wünscht ausdrücklich keine erneute umfangreiche Funktionsprüfung für diese Darstellungskorrektur. Build, kurze Sichtkontrolle und Startprüfung genügen.
- In 0.6.4 umgesetzt; Details im aktuellen STAND.md.

## Vorgemerkt: rekursiver Ordnerfilter und Tooltip-Positionierung (16.11.2026)

Nur für die nächste Änderung dokumentieren; Nutzer hat noch keine Umsetzung freigegeben.

### Ordnerfilter mit je einem Haken über Mitte und Rechts

- Über dem mittleren und dem rechten Bereich jeweils einen eigenen auswählbaren Haken für den Ordnerfilter anbieten.
- Ein Ordner bleibt sichtbar, wenn er selbst oder irgendein tieferer Unterordner mindestens eine Datei enthält. Die gesamte Ordnerkette zu einer solchen Datei bleibt sichtbar.
- Ordner ausblenden, deren kompletter Unterbaum keine Datei enthält, selbst wenn darin beliebig viele weitere leere Unterordner liegen.
- Beispiel: Liegt eine Datei erst drei Ebenen tiefer, alle zu ihr führenden Ordner anzeigen; benachbarte vollständig dateilose Zweige ausblenden.
- Filter betrifft die Ordneranzeige im jeweils zugehörigen mittleren/rechten Bereich; kein Löschen oder Verändern von Ordnern. Dateien rechts bleiben als Dateien aufgelistet.
- Bei späterer Umsetzung ausschließlich Verzeichnis-/Dateimetadaten für Existenzprüfung verwenden, keine Dateiinhalte oder Cloud-Originale herunterladen. Abfragefehler nicht ungeprüft als „leer“ behandeln.

### Position aller Mouseover-Kästchen / Tooltips

- Alle Mouseover-Kästchen sollen relativ zum Mauszeiger positioniert werden, statt den Zeiger zu überdecken.
- Gewünschte Priorität der Ecke des Kästchens am Mauszeiger:
  1. Untere linke Ecke am Zeiger: Kästchen oberhalb und rechts des Zeigers.
  2. Bei Platzmangel obere linke Ecke am Zeiger: Kästchen unterhalb und rechts.
  3. Danach untere rechte Ecke am Zeiger: Kästchen oberhalb und links.
  4. Zuletzt obere rechte Ecke am Zeiger: Kästchen unterhalb und links.
- Tatsächliche Kästchengröße und verfügbare Bildschirm-Arbeitsfläche bei der Wahl berücksichtigen. Gilt für alle Mouseover-Hinweise, einschließlich Ordnerzählung und Datei-Detailtooltips.

## Freigabe und Umsetzung 0.6.5 (16.11.2026)

- Nutzer hat rekursive Ordnerfilter und Tooltip-Positionierung ausdrücklich zur Umsetzung freigegeben.
- Beide unabhängigen Filter in 0.6.5 umgesetzt; Standard aus, aktuell Sitzungseinstellung. Nur sicher dateilose Unterbäume ausblenden, unklare Zweige sichtbar lassen. Dateien rechts und „..“ in der Mitte erhalten.
- Alle Dateien einschließlich Null-Byte-/Hidden-/Systemdateien zählen zur Existenzprüfung. Die bestehende Einstellung zum Anzeigen verborgener Dateien bleibt erhalten.
- Tooltip-Eckenpriorität umgesetzt: unten links, oben links, unten rechts, oben rechts am Zeiger; Arbeitsfläche/DPI und aktuelle Größe berücksichtigen.
- Metadatenprüfung ohne Originaldateiinhalte; Abbruch und Hintergrundausführung. Keine Veränderung/Löschung von Ordnern oder Dateien. Testergebnisse/Einschränkungen siehe STAND.md.

## Für nächste Version: gemeinsame Sichtbarkeitsregeln für Zählung und Ordnerfilter (17.11.2026)

- Nutzer präzisiert die gewünschte Regel: Ordnerzählung und rekursiver Ausblendfilter sollen dieselben Sichtbarkeitseinstellungen wie die Dateiliste berücksichtigen.
- Standardmäßig versteckte und Systemdateien in beiden Prüfungen ignorieren. Werden versteckte Dateien in Einstellungen eingeblendet, diese auch zählen und bei der Entscheidung „Unterbaum enthält Dateien“ berücksichtigen. Entsprechend für eingeblendete Systemdateien.
- Ebenso die Sichtbarkeit der durchlaufenen Unterordner berücksichtigen: Dateien in aktuell ausgeblendeten Verzeichniszweigen dürfen einen ansonsten sichtbaren leeren Zweig nicht als gefüllt behandeln.
- Gemeinsame bestehende FileVisibility-Regel für beide Sitzungsschalter verwenden, einschließlich kombinierter Hidden-/Systemattribute. Keine voneinander abweichenden Regeln in Dateiliste, Zählung und Filter.
- Änderungen der Schalter sollen laufende Prüfungen verwerfen/abbrechen und Zählung sowie beide aktiven Ordnerfilter neu berechnen. Neustart blendet Hidden/System weiter aus und die Prüfungen verwenden wieder diese Vorgabe.
- Ersetzt die Regel aus 0.6.5, dass Hidden/System immer als vorhandene Dateien zählen. Null-Byte-Dateien zählen weiterhin, sofern sie nach den Sichtbarkeitsregeln sichtbar sind.
- Shared-Ordnerdurchlauf ebenfalls auf konsistente Cloud-/Reparse-Behandlung prüfen; unbekannte oder unzugängliche Zweige weiterhin nicht fälschlich als leer behandeln. Keine Dateiinhalte oder Cloud-Originale herunterladen.
- Für die nächste Version festgehalten. In diesem Schritt ausschließlich Anforderung dokumentiert; noch keine Programmänderung.

## Ergänzende Vormerkung: Neuberechnung mit begrenztem Aufwand (17.11.2026)

- Nutzer bestätigt: gemeinsame Sichtbarkeitsregeln und die besprochenen Performance-Maßnahmen für die nächste Änderung vormerken, noch nicht umsetzen.
- Nach Änderung von Hidden-/System-Sichtbarkeit nur eingeschaltete Ordnerfilter im Hintergrund neu berechnen. Währenddessen bisherige Anzeige soweit möglich beibehalten; Bedienung nicht durch die rekursive Prüfung blockieren.
- Bei erneuter Änderung oder Navigation veraltete Aufträge abbrechen und Ergebnisse nicht mehr anwenden. Begrenzte Parallelität der vorhandenen Filterprüfung beibehalten.
- Existenzprüfung eines Zweigs beim ersten nach den Sichtbarkeitsregeln passenden Dateitreffer positiv beenden; zum Nachweis „leer“ bleibt vollständige Prüfung erforderlich.
- Mouseover-Zählung nicht pauschal für alle Ordner vorab durchführen, sondern bei nächstem Verweilen mit den aktuellen Sichtbarkeitsschaltern neu ermitteln.
- Nur Namen/Metadaten lesen, keine Dateiinhalte oder Cloud-Originale herunterladen. Aufwand hängt von Verzeichnisumfang und Speicherort ab; große Cloud-/Netzwerkbäume bei Umsetzung mit geeigneten eigenen Testdaten prüfen.

## Vorgemerkt für 0.7.0: Suche im rechten Bereich (17.11.2026)

- Nutzer priorisiert die Suchfunktion für den rechten Dateibereich für Version 0.7.0.
- Suche hat Vorrang vor weiterer Designarbeit, insbesondere der späteren Bearbeitung/Erstellung eigener Darstellungsprofile.
- Suche soll sich auf den rechten Bereich auswirken; linke und mittlere Navigation nicht durch Suchergebnisse ersetzen.
- Noch nicht implementieren. Suchumfang und konkrete Suchmodi vor Umsetzung passend festlegen; keine Inhalts-/Cloud-Originaldownloads als stillen Suchstandard voraussetzen.

## Darstellungsreiter und Tooltip-Deckkraft 0.6.6 (17.11.2026)

- Zweiter Reiter „Darstellung“ in Einstellungen. Vorhandene allgemeine Einstellungen im ersten Reiter „Allgemein“ erhalten.
- Tooltip-Hintergrunddeckkraft einstellbar, Auslieferungsstandard 75 %, lokal speichern. Deckkraft ausschließlich auf den Hintergrund anwenden, nicht auf den Text oder das ganze Kästchen; keine Multiplikation mit bereits transparenter Designfarbe.
- In 0.6.6 umgesetzt mit Prozentregler 0..100 und Rücksetzen auf 75 %. Auch alte Einstellungen ohne Feld verwenden .75.
- Farben/Schrift bei System übernehmen weiter aus aktueller Windows-/WPF-Darstellung. In einer späteren Profilbearbeitung Systemprofil gegen sonstige Änderungen schützen; nur Deckkraft editierbar.
- Eigene Profile und Bearbeitung anderer Profile ausdrücklich für später vormerken, noch nicht umsetzen.
- Rechte Suchfunktion für 0.7.0 hat nach neuer Nutzerpriorität Vorrang vor dieser späteren Profilbearbeitung. Updateprüfung/Installer bleiben zurückgestellt.

## Mouseover-Wartezeit und Sichtbarkeitsfilter 0.6.7 (17.11.2026)

- Gleiche Wartezeit links/Mitte/rechts, aktuell und als Standard 500 ms. Unter Darstellung gespeichert einstellbar, 0..5000 ms, Rücksetzen auf 500 ms. Keine beschleunigte Folgeanzeige beim Wechsel zwischen Einträgen.
- Beide rekursiven Ordnerfilter beachten dieselben Hidden-/System-Sichtbarkeitsregeln wie die Anzeige und Zählung, einschließlich Unterordnern. Sichtbarkeitswechsel bricht alte Scans ab und berechnet aktive Ansichten neu; Zählungen bleiben bedarfsgesteuert. Keine Cloud-Originaldownloads. Unknown bleibt sichtbar, unvollständige Zähler entsprechend gekennzeichnet.
- Vorgehensweise: Bei vorgemerkten Punkten vor dem nächsten Umsetzungsbeginn fragen, welche zusammen umgesetzt werden sollen. Suche rechts 0.7.0, Profilbearbeitung später, Updateprüfung/Installer unbefristet zurückgestellt.

## Optimierung und Zahleneingaben 0.6.8 (17.11.2026)

- C#/WPF und .NET 10 beibehalten. Vorhandenen Funktionsumfang erhalten, gezielt messen und wiederholte Berechnungen/Listenaufbauten sowie Miniaturcache-Verwerfungen reduzieren. Keine unbemerkten veralteten Dateisystemdaten durch neue Caches.
- Verzögerung auf 0..3000 ms begrenzen, Standard 500 ms. Tastatureingabe als ganze Zahl zusätzlich zum Regler, auch Werte zwischen bisherigen 50-ms-Schritten. Ältere größere gespeicherte Werte auf 3000 begrenzen.
- Hintergrunddeckkraft zusätzlich als ganze Prozentzahl 0..100 eingeben, Standard 75 %. Regler/Zahlenfeld synchron; ungültige Eingaben verhindern Übernehmen, Abbrechen ohne Änderungen.
- Suche 0.7.0, Profilbearbeitung später und Update/Installer weiterhin zurückgestellt.

## Suchfunktion 0.7.0 – Klärung und Cachefreigabe (17.11.2026)

- Nutzer möchte mit der rechten Suche fortfahren und zunächst offene Details klären. Geschwindigkeit hat hohe Priorität; bei Bedarf Indexierung und lokale Cachedateien ausdrücklich erlaubt, solange der Speicherbedarf nicht übermäßig wird.
- Bereits vereinbart: Namenssuche im aktuellen rechten Ort einschließlich Unterordnern; Suchergebnisse ausschließlich rechts.
- Noch festzulegen: zusätzliche Inhaltssuche, genaue Suchsyntax, Indexierungsumfang und Aktualität/offline verfügbare Ergebnisse, Ergebnisnavigation, Cachebudget/-verwaltung.
- Cachefreigabe erlaubt keine Übernahme privater Pfadlisten oder Indexdateien ins Repository/Auslieferung. Cloud-Originaldownloads weiterhin nicht freigegeben. Erste Erfassung noch nicht indexierter Orte braucht Zeit; Teil-/Alt-Ergebnisse als solche kennzeichnen.
- In diesem Klärungsschritt noch keine Suchimplementierung und keine Indexierung echter Nutzerdaten begonnen.

### Nutzerentscheidungen zur Suche 0.7.0 (17.11.2026)

- Namenssuche für Dateien/Ordner einschließlich Erweiterungen, keine Inhaltssuche.
- Namensbestandteile ohne Groß-/Kleinschreibung; mehrere Wörter alle erforderlich, Reihenfolge beliebig. Platzhalter wie *.pdf und bericht*.docx unterstützen.
- Automatische Indexierung aller Speicherorte gewünscht, schnelle Speicher zuerst. Genauer Umfang von „alle“ (bekannte eingebundene Quellen vs. zusätzliche Netzwerksuche) noch klären.
- Suche während Eingabe nach ca. 250 ms Pause, laufende Treffer und klare Kennzeichnung noch laufender Erfassung.
- Speicherort bei Suchtreffern, Dateien normal öffnen, übergeordneten Ordner öffnen und Treffer markieren; Suche leeren/Escape stellt Ordneransicht wieder her.
- Weiterer Einstellungsreiter für Suchindex/Cache mit Löschen und Neu aufbauen.
- Metadaten-/Namensindex lokal, keine Cloud-Originaldownloads; Sichtbarkeit versteckter/Systemdateien wie eingestellt.
- Noch zu präzisieren: Verhalten beim Wechsel des Suchordners und Größe/Erreichen des Indexbudgets. Indexierung bislang nicht gestartet.

## Freigegebene Suchumsetzung 0.7.0 (18.11.2026)

- Nur angebundene Quellen und hinterlegte Netzwerkziele; kein Netzwerk-/Freigabenscan. Namenssuche rechts rekursiv, 250 ms Pause, UND-Wörter und Platzhalter.
- Suchtext bei Links-/Mittewechsel behalten; Trefferordner/Fundort beendet Suche, Fundort markiert Treffer. Escape/× stellt normale Ansicht wieder her.
- Größenlimit als echte Verdrängungsgrenze für Indexdaten statt bloßer Warnschwelle: 1024 MB Standard, einstellbar 16..65536 MB. Häufig/kürzlich gesuchte Bereiche bevorzugen; nie gesuchte/alte Datensätze zuerst verwerfen. Verdrängte Bereiche bei Suche direkt nachlesen, kein automatischer endloser Neuaufbau.
- Dritter Einstellungsreiter Suchindex: Verbrauch, Limit, Pause, Löschen und Neu aufbauen. Cachelöschung pausiert Erfassung, Originale bleiben unverändert. Indexierung nur im geöffneten Programm, gespeicherte Daten beim Neustart prüfen/weiterverwenden. Keine Inhalts-/Cloud-Originaldownloads.
- Vollständige technische Gültigkeitsregeln, Leistungsgrenzen und Cachekosten in docs/SUCHE.md dokumentiert.

## Freigegebene Anpassungen 0.7.1 (18.11.2026)

- Große Suchergebnisse dürfen die Bedienung/Abbruchfunktion nicht blockieren. Trefferaufbereitung aus UI auslagern, überholte Aufträge/Rückmeldungen verwerfen. Suchneustartschleifen durch Dateisystemänderungen beseitigen; F5 für die bewusste Aktualisierung fertiger Ergebnisse.
- Kopfzeilen: Suchfeld neben Titel an rechter Seite, Filter ganz rechts. Höhe an Titelzeile, Eingabetext Standardschrift. Mittel-/Rechts-Kopf gleich hoch, bisherige Bereichsmindestbreiten behalten. Bei Platzmangel zuerst Suchfeld bis zehn Zeichen Mindestbreite, danach Checkboxtext „Mit Dateien“, zuletzt Ordnername mit … kürzen.
- Zusätzliche Freigabe: Cacheregler .5..5 GB in .5-GB-Stufen. Freies Zahlenfeld ebenfalls GB, unabhängig vom Reglerlimit, Standard 1 GB. Anzeige des Verbrauchs in GB. Bestehende gespeicherte Größen/Indexdaten erhalten.

## Vorgemerkt: Suche bei Navigationswechsel beenden (18.11.2026)

- Neuer Nutzerwunsch: Wechsel des Ordners links oder in der Mitte soll die aktuelle Suche abbrechen und das Suchfeld leeren.
- Ersetzt bei künftiger Umsetzung die bisherige Regel, den Suchtext bei solchen Wechseln beizubehalten.
- Zunächst ausdrücklich nur vorgemerkt. Anschließend vom Nutzer mit „die vorgemerkten Sachen auch gleich“ für die laufende Version 0.7.2 freigegeben und umgesetzt.

## Freigegeben und umgesetzt 0.7.2 (18.11.2026)

- Größeres Explorer-ähnliches Suchfeld auf Höhe des Pfadfelds, Standardschrift, Lupe rechts und angepasstes Löschkreuz. Bei sehr schmalem Bereich Suchfeld zuerst ausblenden; Bereichsmindestbreiten beibehalten. Frühere zehn-Zeichen-Vorgabe durch neue Größe ersetzt.
- Gesetzter Haken ersetzt Filterbeschreibung durch Zahl ausgeblendeter Ordner der jeweiligen Liste. Pendant für Mitte/Rechts, Prüfung als pending kennzeichnen.
- Suchabbruch und Leeren bei links-/mittlerem Ordnerwechsel nachträglich für diese Version freigegeben.
- Nur Einstellungsfenster: Übernehmen speichert und bleibt offen, OK speichert und schließt. Nicht übernommene Entwürfe beim Schließen verwerfen; Fehler sichtbar, keine Wirkung auf andere Dialogtypen.
- Nutzerbericht Cache plateau/Fehlerzähler: aktives Limit anzeigen, unterschiedliche unerreichbare Pfade zählen, Schreibfehlercode ausgeben/bei Erfolg entfernen, paralleles Lesen/Dateiersetzen robust gestalten.

## Vorgemerkt: Schaltflächen im Einstellungsfenster (18.11.2026)

- Bei der nächsten Änderung die Schaltflächen ausschließlich im Einstellungsfenster von links nach rechts als OK, Abbrechen, Übernehmen anordnen.
- Die gesamte Schaltflächengruppe bleibt rechtsbündig.
- Bestehende Bedeutung erhalten: OK speichert/schließt, Abbrechen verwirft nicht übernommene Entwürfe, Übernehmen speichert/bleibt offen.
- Jetzt nur vormerken, noch keine Oberflächenänderung.

## Anpassungswunsch: lange Ordnertitel vor dem Suchfeld kürzen (18.11.2026)

- Nutzer berichtet: Suchfeld verschwindet bei langem Ordnernamen zu früh.
- Ordnernamen über 20 Zeichen zuerst kürzen und mit … kennzeichnen, bevor das Suchfeld wegen Platzmangels reduziert/ausgeblendet wird.
- Vollständiger Name/Pfad im Tooltip erhalten, Bereichsmindestbreiten beibehalten.
- Vor Umsetzung noch Umfang mit offener Vormerkung zur Buttonreihenfolge im Einstellungsfenster abstimmen. Indexarchitektur bisher nur diagnostiziert, keine Umsetzung freigegeben.

## Ergänzungswunsch: globaler Indexstatus in Einstellungen (18.11.2026)

- Globale Hinweise im Reiter Einstellungen → Suchindex anzeigen: erster Durchlauf läuft, erster Durchlauf abgeschlossen, spätere Änderungen werden aktualisiert; Pause bzw. Wartezustände klar unterscheiden.
- Anzahl tatsächlich im aktuellen Index gespeicherter Ordner UND Dateien anzeigen, nicht nur die Zahl der Verzeichnisdatensätze. Doppelzählungen vermeiden und verdrängte/entfernte Indexeinträge bei den Zahlen berücksichtigen.
- Cacheverbrauch und aktives Limit daneben beibehalten.
- Fortschritt einer konkreten Suchanfrage im rechten Bereich davon getrennt darstellen; deren Ordnerzähler nicht als globale Indexabdeckung ausgeben.
- Mit den noch offenen Anpassungen zur Titelkürzung und Buttonreihenfolge vor der nächsten Umsetzung abstimmen. Bisher keine neue Such-/Indeximplementierung begonnen.

## Vorgemerkt: Mehrfach-Eigenschaften und übersichtliche Fußzeile (18.11.2026)

- Kontextmenü Eigenschaften für mehrere rechts ausgewählte Dateien/Ordner aktivieren.
- Eigenschaften sollen direkte Auswahlzahlen und rekursive Gesamtzahlen einschließlich darunterliegender Ordner/Dateien sowie Gesamtgröße anzeigen.
- Vor Umsetzung präzisieren: Einbeziehung versteckter/Systemdateien unabhängig von Ansicht; eindeutige Zählung überlappender Auswahl (Elternordner plus ausgewähltes Kind); logische Dateigröße vs. belegter Datenträgerplatz.
- Empfehlungen zur Abstimmung: direkte Auswahl und rekursiven Gesamtbestand getrennt ausweisen, denselben Pfad im Gesamtbestand nur einmal zählen, Hidden/System für vollständige Eigenschaften mit erfassen, nur Metadaten lesen/keine Cloud-Originaldownloads, unzugängliche Bereiche als unvollständig kennzeichnen, Berechnung asynchron abbrechbar.
- Nutzer bemängelt doppelte normale Fußzeileninformationen bei vollständiger Auswahl. Darstellung vor Umsetzung entsprechend vereinfachen; normales Auswahlverhalten mit bisherigen Gesamt-/Auswahlregeln abstimmen.
- Während Suche nur gefundene Dateien/Ordner und Suche läuft/abgeschlossen in der Fußzeile. Keine Größen, doppelte Auswahlzahlen, Anzahl durchlaufener Ordner oder zusätzliche technische Fortschrittsdetails dort. Globaler Indexstatus gehört in die Einstellungen.
- Ausdrücklich zunächst vormerken; noch keine Implementierung.

## Freigegeben und umgesetzt 0.7.3 (18.11.2026)

- „Tu alles“ gibt die gesammelten Punkte einschließlich Trennung von Indexsuche und Hintergrundaktualisierung frei. Kein weiterer Freigabestopp erforderlich. Update/Installer, eigene Darstellungsprofile und integrierter Papierkorb bleiben ausdrücklich zurückgestellt.
- Rechts-/Mitte-Titel über 20 Textzeichen zuerst auf 19 Zeichen plus … kürzen, bevor das Suchfeld schrumpft/verschwindet. Vollständiger Pfad bleibt Tooltip, Mindestbreiten bleiben.
- Nur Einstellungen: rechtsbündig von links nach rechts OK, Abbrechen, Übernehmen. Bedeutung unverändert.
- Suchfußzeile ausschließlich gefundene Ordner-/Dateizahlen und läuft/abgeschlossen. Globale Indexzahlen/-phase in Einstellungen; keine Summengröße, Auswahl- oder Traversierungszahlen im Suchstatus.
- Nach Rücknahme der vermuteten Doppelzählung wurde normale Fußzeile ausdrücklich nur gestalterisch neu freigegeben: Gesamtordner · Gesamtdateien · Größe gesamt | ausgewählte Ordner · ausgewählte Dateien · Größe ausgewählt. Nur ein Trennstrich, nicht ausgewählte Objekttypen im Auswahlteil weglassen.
- Mehrfach-Eigenschaften unabhängig von Suche: direkte Auswahl, deduplizierte rekursive Ordner-/Dateizahlen und logische Dateigröße; versteckte/Systemdateien einschließen. Indexschätzung vorläufig, danach asynchron und abbrechbar sämtliche Metadaten prüfen. Unzugängliche/verknüpfte Bereiche als unvollständig kennzeichnen. Keine Cloud-Inhaltsdownloads.
- Indexsuche nutzt persistierte Verzeichnisse unmittelbar, auch nach Neustart; ursprünglichen Speicherort nur für fehlende oder ausdrücklich invalidierte Daten lesen. Hintergrundabgleich getrennt, F5 erzwingt Prüfung. Alte/ungeprüfte Treffer im Speicherort kennzeichnen.

## Freigegeben 0.7.4: eigener Hintergrundindex pro Benutzer (18.11.2026)

- Nutzer „mach es so“ gibt die besprochene Architektur frei: einmalige Erfassung, danach laufende Änderungsüberwachung auch bei geschlossenem Explorer-Fenster; ein gemeinsamer Index für Hintergrund und Oberfläche.
- Hintergrundprozess ab Benutzeranmeldung optional, normale Benutzerrechte, kein Windows-Systemdienst. Hintergrundbetrieb ein-/ausschaltbar, Pause/Status und Symbol neben der Uhr mit Öffnen/Einstellungen/Pause/Fortsetzen/vollständig Beenden.
- Hintergrundbetrieb standardmäßig an; Autostart als bewusste Option in Einstellungen standardmäßig aus. Für diese Funktion ist ausschließlich benutzerspezifischer Autostart freigegeben. Das hebt die Zurückstellung des Installers und seiner übrigen Integrationen nicht auf.
- Wiederaufnahme/Abgleich bei Start, Verbindungs- und Überwachungsfehlern; keine Behauptung lückenloser Ereignisse. Nur angebundene Speicherorte, keine Cloud-Originaldownloads.
- Keine zusätzliche Umsetzung von Windows-Search-Anbindung, Graph-Zugriff, Updates, Installer, eigenen Darstellungsprofilen oder integriertem Papierkorb.

## Vorgemerkt für die nächste Änderung: Byte-Größe und knappe Oberfläche (18.11.2026)

- Mehrfach-Eigenschaften: zusätzlich zur lesbaren Größe in KB/MB/GB/TB usw. die exakte Gesamtgröße in Byte anzeigen, ohne Rundung; gut lesbare Tausendertrennung gemäß Programmgebietsschema.
- Oberflächentexte in allen Bereichen auf das notwendige Minimum kürzen. Beispiel im Eigenschaftenfenster: „Versteckte und Systemdateien inklusive.“
- Nicht enthaltene bzw. nicht ausgeführte Funktionen dort nicht beschreiben. Ausführliche Anleitungen/Erklärungen ausschließlich unter Hilfe beibehalten bzw. dorthin verlagern. Erforderliche Hinweise auf vorläufige oder unvollständige Ergebnisse kurz und eindeutig erhalten.
- Nutzer verlangt ausdrücklich nur Vormerkung für die nächste Änderung; jetzt keine Programmänderung, kein Build und kein Release.

## Konkretisierung der Textkürzung: Suchindex (18.11.2026)

- Für die nächste Version vormerken, noch nicht umsetzen: alle im Nutzer-Screenshot rot gestrichenen Erklärungstexte im Reiter Suchindex entfernen.
- Entfernen: Einleitung zu gespeicherten Namen/Metadaten und ausgeschlossenen Inhalten/Netzwerksuche; erläuternder Betriebsmodus-Satz; längerer Absatz zu Cacheabdeckung/Verdrängung/gleichbleibendem Verbrauch/Aktualität; ausführlicher Überwachungs-Reparaturtext; Erklärung zum gemeinsamen Index/Tray/Autostart/Programmverschieben; Nutzungsvorrang-/Direktlese-/Hintergrundabsatz; bisheriger langer Hinweis unter den Cache-Schaltflächen.
- Zahlen, kurzer Lauf-/Pausenstatus, Verzeichnisabgleiche und Anzahl unerreichbarer/geschützter Bereiche sowie Bedienelemente erhalten. Zustände wie laufende Reparatur bei Bedarf knapp benennen; keinen langen Erklärungssatz dafür anzeigen.
- Beim freien Größenfeld nur „Im Zahlenfeld sind auch andere Größen und Werte über 5 GB möglich.“ stehen lassen; den Zusatz zu Übernehmen/OK entfernen.
- Unter „Cache löschen“ und „Neu aufbauen“ als knappen Ersatz verwenden: „Neu aufbauen löscht zuerst den gesamten Cache.“
- Allgemeine Schreibregel weiter bekräftigt: nicht erläutern, was unberührt oder nicht betroffen ist. Ausführliche Anleitung ausschließlich unter Hilfe.

## Mehrere Fenster wieder ermöglichen (18.11.2026)

- Nutzer bestätigt ausdrücklich: mehrere Explorer-Fenster werden benötigt und sollen wieder möglich sein.
- Hintergrundprozess/Index weiterhin einmalig; mehrere unabhängige Explorer-Fenster desselben Prozesses zulassen. Bisherige Einfenster-Aktivierung ab 0.7.4 korrigieren.
- Nutzer fragt nach Drag-and-drop über Fenstergrenzen. Vorhandener Code exportiert/akzeptiert Windows-Dateilisten (DataFormats.FileDrop) mit Copy/Move/Link; bei der Korrektur Übertragung zwischen PathWise-Fenstern und nach Möglichkeit mit Windows-Explorer gezielt mit eigenen Testdaten prüfen.
- Vor Umsetzungsbeginn Umfang angefragt: Mehrfenster-Korrektur gemeinsam mit exakter Byte-Größe und Textkürzungen oder jetzt nur Mehrfenster. Antwort noch ausstehend; keine Programmänderung begonnen.

## Weitere Vormerkung: Darstellung und Verweildauer (18.11.2026)

- Nutzer sammelt weiter; ausdrücklich noch nichts umsetzen. Die zuvor angefragte Bündelung ist damit vertagt.
- Unter Darstellung künftig „Verweildauer“ statt „Wartezeit“ für die Verzögerung bis zum Erscheinen der Mouseover-Informationen verwenden. Bedeutung/Wertebereich unverändert: Verzögerung vor dem Anzeigen, nicht Anzeigedauer.
- Gemäß Screenshot außerdem die rot markierten Erläuterungszusätze kürzen: unter Darstellungsprofil nur die knappe Aussage zur Übernahme der Windows-Einstellungen behalten; Zusatz zur unabhängigen Anpassung von Deckkraft/Wartezeit entfernen.
- Bei Deckkraft nur „0 % = durchsichtig · 100 % = vollständig deckend.“ behalten; Erläuterung über Hintergrund statt Schrift entfernen.
- Bei Verweildauer nur „0 bis 3000 ms.“ behalten; Erläuterung zu allen Bereichen/Eintragswechsel und Umrechnung von 500 ms entfernen. Ausführliche Erklärung weiterhin in Hilfe möglich.

## Weitere Vormerkung: Allgemein (18.11.2026)

- Im Reiter Allgemein „Gelten für Ordner ohne eigene Einstellung.“ durch „Standardwerte für den rechten Bereich“ ersetzen.
- Weiterhin nur sammeln, noch keine Umsetzung.
- Auf Nutzerfrage zur mittleren Liste geprüft: deren Reihenfolge ist aktuell fest nach Name aufsteigend, mit .. an erster Stelle. Änderbare Sortierung und globale Sortiervorgaben betreffen ausschließlich rechts. Eine Sortiererweiterung für Mitte wurde damit noch nicht beauftragt.

## Freigabe 0.7.5 und Fortsetzung (19.11.2026)

- Nutzer hat alle kürzlich besprochenen Änderungen für 0.7.5 gemeinsam freigegeben; nach ausdrücklicher Pause jetzt mit „mach weiter“ wieder aufgenommen. Keine erneute Umfangsfrage erforderlich.
- Mehrere unabhängige Explorer-Fenster bei weiterhin einem Hintergrundindex; neue Fenster per Schaltfläche, Strg+N, zusätzlichem EXE-Start und Tray-Menü. Fensterschließen lässt andere Fenster bestehen; ohne Hintergrundbetrieb endet der Prozess erst nach Schließen des letzten Fensters.
- Drag-and-drop zwischen Fenstern mit eigenen Dateien prüfen, einschließlich Strg/Kopieren, Umschalt/Verschieben, Alt/Verknüpfung und Windows-Dateilistenformat.
- Mehrfach-Eigenschaften: lesbare Größe plus exakte Byte-Zahl; kurze Texte und eindeutige Vorläufig-/Unvollständig-Kennzeichnung.
- Alle vorgemerkten Oberflächenkürzungen aus den Screenshots, „Verweildauer“ und „Standardwerte für den rechten Bereich“ gemeinsam umsetzen.
- Hilfe als ausführliche, verständliche Benutzeranleitung neu schreiben. Hilfefenster scrollbar und frei größenverstellbar; schließen bleibt erreichbar.
- Mittlere Sortierung bleibt unverändert. Installer, Updates, eigene Darstellungsprofile und integrierter Papierkorb bleiben zurückgestellt.

## Vorgemerkt nach 0.7.5: Drag-and-drop nach Quelle und Ziehdarstellung (19.11.2026)

- Nutzer verlangt ausdrücklich nur Vormerkung für die nächste Anpassung; jetzt keine Programmänderung/kein Release.
- Standardaktion ohne Zusatztasten: innerhalb derselben Quelle verschieben, beim Wechsel der Quelle kopieren. Quellen sind eigene OneDrive-Konten, SharePoint-Seiten, lokale Laufwerke und Netzlaufwerke/-freigaben. Cloudquellen auch bei gleichem lokalen Laufwerksbuchstaben getrennt behandeln.
- Bestehende Tastenvorgaben beibehalten: Strg kopieren, Umschalt verschieben, Alt bzw. Strg+Umschalt Verknüpfung. Bei gemischten Quellen standardmäßig kopieren, sobald mindestens ein Quelle-Ziel-Wechsel vorliegt.
- Quellenidentität bei Umsetzung über registrierte Cloud-/SharePoint-Zuordnung prüfen; nicht bloß Laufwerksbuchstaben oder Anzeigenamen vergleichen. SharePoint-Seitenzuordnung bei mehreren synchronisierten Bibliotheken berücksichtigen; erkennbare Laufwerks-/UNC-Aliase derselben Netzwerkquelle nicht unnötig trennen.
- Kleines Aktionssymbol für Kopieren/Verschieben/Verknüpfen etwas vergrößern. Aktuell keine eigene Pixelgröße: WPF/Windows-Standardcursor ohne GiveFeedback-Anpassung. Exakte Größe des Zusatzzeichens nicht aus dem Programmcode bestimmbar; hängt von Windows-Cursor und Skalierung ab. Neue Zielgröße noch nicht festgelegt.
- Beim Ziehen Dateitypsymbol am Zeiger mitführen, immer in kleiner Darstellung entsprechend Kleine Symbole/Details, unabhängig von aktueller Ansicht. Vorhandene kleine Darstellung verwendet 16 logische Pixel (DIP), physisch DPI-skaliert. Keine große Miniatur als Ziehbild.

### Konkretisierte Größe des Drag-Aktionszeichens (19.11.2026)

- Nutzer legt die Vergrößerung fest: kleines weißes Kästchen samt Aktionszeichen beim Ziehen um 50 % gegenüber der bisherigen Darstellung vergrößern (Faktor 1,5 in Breite und Höhe, DPI-gerecht).
- Gemeint ist das Plus-/Kopierzeichen bzw. entsprechendes Verschiebe-/Verknüpfungszeichen, nicht die Dateisymbol-Ziehvorschau. Deren kleine Darstellung bleibt separat vorgemerkt.
- Ersetzt die zuvor noch offene Zielgröße. Ausdrücklich erst bei der nächsten Anpassung; jetzt nicht umsetzen.

## Vorgemerkt: Reihenfolge der initialen Indexierung (19.11.2026)

- Nutzer legt für die erste Erfassung folgende feste Reihenfolge fest:
  1. C: zuerst das Profil des aktuell angemeldeten Benutzers, anschließend den übrigen Inhalt von C:.
  2. Weitere interne lokale Laufwerke, danach angeschlossene externe Laufwerke und USB-Datenträger.
  3. Angebundene Netzlaufwerke, anschließend bereits hinterlegte Netzwerkadressen entsprechend Windows-Explorer.
  4. Synchronisierte SharePoint-Quellen.
  5. Geschäftliches OneDrive, danach privates OneDrive.
- Explizit keine Netzwerksuche nach weiteren Servern/Freigaben.
- Synchronisierte Cloudpfade beim früheren Durchlauf lokaler Laufwerke/Benutzerordner zurückstellen, damit die festgelegte Cloud-Reihenfolge tatsächlich eingehalten wird. Doppelzählungen bzw. doppelte Erstverarbeitung vermeiden.
- Die Reihenfolge betrifft den initialen Durchlauf. Priorität laufender Änderungsnachführung und aktiver Suchanfragen dadurch noch nicht neu festgelegt.
- Mit den weiteren vorgemerkten Änderungen sammeln; noch keine Programmänderung begonnen.

## Freigabe 0.7.6 (19.11.2026)

- Start und Suche durch gezielte Messung und Codeänderungen beschleunigen. Bestehende Funktionen und Suchabdeckung erhalten.
- Die seit 0.7.5 vorgemerkte Quellenreihenfolge der Ersterfassung sowie Drag-and-drop-Regeln und Ziehdarstellung gemeinsam umsetzen. Freigabe „setze es gleich um!“.

## Freigabe 0.7.7

- Nutzer beauftragt den Vergleich eines gemeinsamen Explorer-/Indexprozesses mit zwei Prozessen und die anschliessende Umstellung. Vorrang haben Bedienbarkeit während des Neuaufbaus, Suchrückmeldung und Abbruch.
- Ergebnis siehe PERFORMANCE.md. PathWise verwendet einen Prozess mit SQLite, einem Hintergrundarbeiter und separaten Lese-/Schreibverbindungen. Der vorhandene Hintergrundbetrieb, mehrere Fenster, Suchregeln und der Cachepfad bleiben erhalten.

## Vorgemerkt nach 0.7.8: Codex-Modellangabe in Hilfe / Über

- Beim nächsten Update die Angabe „GPT-6“ in „Hilfe → Über PathWise Explorer“ präzisieren. Gewünscht ist das bei der Entwicklung des Updates tatsächlich verwendete Codex-Modell mit der gewählten Denkstufe, sofern beides bestätigt ist. Gewünschte Schreibweise für die zuletzt vom Nutzer genannte Einstellung: „Codex · GPT-6.2 Sol · Mittel“.
- Die Angabe bezeichnet die Entwicklung des jeweiligen Builds. Der Nutzer nennt GPT-6.2 Sol mit Denkstufe Mittel als Einstellung für die weitere Entwicklung.
- Beim nächsten Update dieselbe bestätigte Modellangabe auch in der Beschreibung des GitHub-Repositorys verwenden.

## Freigabe 0.7.9

- Einstellungen → Suchindex zeigt eine Quelle je Laufwerk, angebundener Netzwerkadresse oder synchronisiertem Speicherort. Das Benutzerprofil zählt zu seinem Laufwerk. Jede Zeile hat Namen, Symbol und Text für ausstehend, laufend, erstellt, Aktualisierung, veraltet, nicht erreichbar oder pausiert. Diese Übersicht erscheint ausschliesslich im Einstellungsreiter.
- Bestätigte Modellangabe „Codex · GPT-6.2 Sol · Mittel“ in Über PathWise Explorer, README und GitHub-Repository-Beschreibung übernehmen.
- Nach Bestätigung, dass alle alten JSON-Datendateien entfernt sind, die einmalige Übernahme von JSON in SQLite aus dem Programm entfernen. Der vorhandene SQLite-Bestand ist Grundlage der neuen Version.

## Freigabe 0.7.10

- Beim Neustart den Verzeichnisabgleich an seinem letzten gespeicherten Stand fortsetzen. Bereits gespeicherte SQLite-Metadaten sofort weiterverwenden. Der Verzeichniszähler wird mit dem gespeicherten Stand wiederhergestellt.
- Cache löschen und Neu aufbauen verwerfen den gespeicherten Scanstand absichtlich. Angebundene Quellen behalten ihre vereinbarte Priorität. Änderungen an der Quellenliste lassen den Fortschritt unveränderter Quellen bestehen.

## Vorgemerkt nach 0.7.10: Indexwarteschlange und Quellenstatus

- Doppelte Ordneraufträge in der Warteschlange vermeiden. Bereits besuchte Unterordner bei einem Nachabgleich nicht erneut als Erstaufträge einreihen.
- Nachabgleiche während der Ersterfassung pro Ordner sammeln und erst nach dem ersten Durchlauf aller erreichbaren Quellen abarbeiten. Nicht erreichbare Quellen für spätere Versuche vormerken, ohne die übrigen Quellen zu blockieren.
- Den Status pro Quelle stabil anzeigen. Zwischen zwei Ordnern derselben laufenden Quelle nicht kurz auf „Indexierung ausstehend“ wechseln. Die Übersicht bleibt im Einstellungsreiter Suchindex.
- Vormerkung. Umsetzung erst nach ausdrücklicher Freigabe durch den Nutzer.

## Freigabe 0.7.11

- Der Nutzer hat die Optimierung der Indexwarteschlange und der Quellenanzeige freigegeben. Die Ersterfassung bearbeitet alle angebundenen Quellen einmal. Anschliessend folgen die währenddessen pfadweise gebündelten Nachabgleiche. Unerreichbare Quellen werden für spätere Versuche zurückgestellt.
- Nur Test- und Entwicklungsbuilds schliessen den Projektordner work aus. Normale Release-Builds enthalten diesen gerätespezifischen Ausschluss nicht. Weitere pauschale Pfadausschlüsse sind keine Voraussetzung für die Optimierung.

## Freigabe 0.7.12

- Bei Auswahl eines Ordners links oder in der Mitte dessen SQLite-Suchdaten im Hintergrund kompakt vorladen. Der rechts gezeigte Ordner bestimmt den Suchbereich. Bis zur Bereitstellung die bestehende SQLite-Suche verwenden.
- Bei einem Ordnerwechsel laufendes Vorladen abbrechen und den bisherigen Geltungsbereich freigeben. Das zusammengefasste Budget für vorgeladene Daten beträgt pro PathWise-Prozess höchstens 500 MiB.

## Freigabe 0.7.14

- Ein umschaltbarer horizontaler Splitmodus zeigt oben und unten jeweils Baum, Ordnerliste und Inhalt. Die Trennlinie ist verschiebbar. Pfad, Verlauf und Suche bleiben pro Hälfte unabhängig.
- Die untere Hälfte zeigt beim ersten Öffnen den oben sichtbaren Ordner. Danach wird ihr letzter Pfad wieder geöffnet. Das Programm startet mit einer Hälfte.
- Adressfeld, Befehlsleiste und Tastenkürzel folgen der markierten aktiven Hälfte. Kopieren, Ausschneiden und Einfügen funktionieren zwischen beiden Hälften. Beim Ziehen gelten die Quellenregeln und Zusatztasten der normalen Ansicht.

## Freigabe 0.8.0 – Archive

- ZIP, RAR, 7z, TAR samt komprimierten Varianten und CAB direkt in der Ordnerstruktur von PathWise anzeigen. Für diese Formate „Alle extrahieren …“ anbieten.
- Ein Doppelklick auf ein gewöhnliches Archiv führt in die PathWise-Archivansicht. Über „Öffnen mit …“ bleibt ein externes Programm wählbar.
- Archive schreibgeschützt anzeigen. Einzelne Dateien und Ordner lassen sich per Strg+C / Strg+V oder per Drag-and-drop aus dem Archiv herauskopieren.
- „Alle extrahieren …“ schlägt einen gleichnamigen Ordner neben dem Archiv vor. Das Ziel ist änderbar. Bei Konflikten mit vorhandenen Dateien nachfragen.
- Mehrteilige und passwortgeschützte Archive öffnen. Verschachtelte Archive möglichst in derselben Etappe öffnen. Bei fehlenden Teilen, falschem Passwort, beschädigten Archiven oder nicht unterstützten Varianten eine verständliche Fehlermeldung anzeigen.
- Bei technischen Containern ist der Doppelklick dem zugeordneten Programm vorbehalten. «Inhalt anzeigen» öffnet ZIP-basierte Container wie DOCX, XLSX, PPTX, ODF, APK, JAR und EPUB in einem separaten Fenster mit einem Bereich. MSI, MSIX, ISO und Installer-EXE bleiben für eine spätere Etappe vorgesehen.

## Freigabe 0.8.2 – Symbol «Neuer Ordner»

- Auf der Schaltfläche «Neuer Ordner» das Ordnersymbol aus der Dateiliste mit einem Plus unten links anzeigen.

## Freigabe 0.8.2 – ZIP-Navigation

- ZIPs wie Ordner in die vorhandene Ordnerstruktur und Navigation einbinden. In der Ordnerliste das ZIP-Symbol beibehalten.
- Im ZIP dieselbe Darstellung wie in der normalen Ordneransicht verwenden, inklusive Datei- und Ordnersymbolen. Die Grössenspalte für Ordner wie ausserhalb des ZIPs leer lassen. Bei tatsächlich leeren Dateien weiterhin 0 Byte anzeigen.
- In der Adressleiste den vollständigen Pfad anzeigen, etwa `C:\Downloads\Archiv.zip\Unterordner`. Der Archivname inklusive `.zip` ist ein Pfadabschnitt.
- «Zurück» und «Vorwärts» folgen dem normalen Verlauf. «Eine Ebene höher» führt vom ZIP-Unterordner zur ZIP-Wurzel und von dort zum übergeordneten Windows-Ordner.
- Dateien und ganze Ordner, die im geöffneten ZIP im Windows-Explorer mit Strg+C kopiert wurden, mit Strg+V oder «Einfügen» in einen beschreibbaren Ordner in PathWise übernehmen. Die Ordnerstruktur beibehalten. Normales Einfügen aus der Windows-Zwischenablage weiterhin unterstützen.
- Dateien und ganze Ordner aus einem in PathWise geöffneten ZIP mit Strg+C oder «Kopieren» übernehmen. Mit Strg+V oder «Einfügen» im beschreibbaren Zielordner ablegen, auch beim Wechsel von der oberen Archivansicht in die untere Hälfte des Splittmodus und beim Wechsel von PathWise zum Windows-Explorer. Beim Kopieren eines Ordners Unterordner und Dateien mitnehmen. Archiv und Archiveinträge bleiben schreibgeschützt.

## Freigabe 0.8.2 – Laufwerkssymbole und Formatieren

- In der Laufwerksliste Wechseldatenträger und externe USB-Festplatten oder USB-SSDs mit einem passenden Symbol kennzeichnen. Bei USB-HDDs und USB-SSDs den Anschlusstyp berücksichtigen, auch wenn Windows das Laufwerk als Festplatte meldet.
- «Formatieren …» im Kontextmenü eines lokalen Laufwerks anbieten, wenn Windows das Laufwerk formatieren kann. Der Eintrag öffnet den Windows-Formatierungsdialog für das ausgewählte Laufwerk. Dort bestätigt der Nutzer die Formatierung. Für Netzlaufwerke, Systemlaufwerke und Ordner ist der Eintrag nicht verfügbar.

## Freigabe 0.8.3 – Kontextmenü «Neu» und Update-Protokoll

- Im Kontextmenü «Neuer Ordner …» durch ein Untermenü «Neu» ersetzen. Ordner, Verknüpfungen und die aktuell in Windows registrierten Dateitypen zum Erstellen anbieten. Neue Einträge installierter Programme übernehmen, sobald sie im Windows-Menü verfügbar sind.
- Updatefehler im Windows-Anwendungsprotokoll erfassen. Festhalten, in welcher Phase die Aktualisierung fehlgeschlagen ist, welche Version betroffen ist und welcher innere Fehler oder Zertifikatsstatus vorliegt.

## Freigabe 0.8.4 – Tooltip im Infobereich

- Beim Überfahren des PathWise-Symbols im Windows-Infobereich den Tooltip «PathWise» anzeigen.

## Freigabe 0.8.4 – Aktualisierung der Ansicht
- Nach dem Erstellen eines Objekts, dem Entpacken eines Archivs oder dem Kopieren in einen Ordner die betroffene Ansicht automatisch aktualisieren. Im Splittmodus alle betroffenen Fensterhälften aktualisieren.

## Freigabe 0.8.4 – Symbol «Neuer Ordner» im Stil der Befehlsleiste

- Einfarbiger Ordnerumriss mit Lasche oben links und Plus unten links. Gleiche Grösse und Strichstärke wie die benachbarten Schaltflächensymbole. Für helle und dunkle Darstellung die jeweilige Textfarbe der Schaltfläche verwenden.

## Freigabe 0.8.4 – Update aus vorbereitetem Paket installieren

- Das Update vor der Installationsfreigabe herunterladen, prüfen und vorbereiten. Bei manueller und automatischer Installation das vorbereitete Paket lokal verwenden. Auch ein Installationshelfer mit Administratorrechten soll ohne erneute Versionsabfrage und ohne zweiten Download auskommen.
- Vor dem Installieren den Inhalt und die Herkunft des lokalen Pakets anhand eines vertrauenswürdigen, offline prüfbaren Nachweises kontrollieren. Bei erhöhten Rechten darf dieser Nachweis nicht allein aus demselben benutzerbeschreibbaren Cache stammen. Ein fehlendes oder ungültiges Paket vor Änderungen an der Installation zurückweisen.

## Freigabe 0.8.5 – Archivschutz und direkte Bedienung

- Den Hänger beim Kopieren aus ZIP im Splitmodus beheben. Zwischenablage und Kopieren im Hintergrund bearbeiten, Status und Abbruch für längere Vorgänge anzeigen und das Ziel aktualisieren.
- Beim Doppelklick auf einen rechts sichtbaren Ordner den entsprechenden Ordner in der Mitte markieren, sofern er dort angezeigt wird, und dessen Inhalt rechts anzeigen.
- Das direkte Umbenennen per Klick auf den bereits markierten Namen gilt für Dateien und Ordner. Doppelklick bleibt für das Öffnen beziehungsweise die vereinbarte Ordnernavigation reserviert.
- Beim Entpacken, Kopieren und Ziehen die Windows-Internetmarkierung des Quellarchivs übernehmen, auch bei verschachtelten Archiven.
- Abgebrochene oder fehlgeschlagene temporäre Exporte sofort bereinigen. Verwaiste Archivkopien beim Start und regelmässig im Hintergrund entfernen. Kopien für laufende Vorgänge oder die Zwischenablage behalten, solange sie benötigt werden.
- Entpackte Daten anhand der tatsächlich geschriebenen Bytes begrenzen, freien Speicher prüfen sowie Laufzeit und Verschachtelung begrenzen. Das gilt auch beim Öffnen von komprimierten TAR-Archiven.
- 7-Zip nur aus einem geschützten 7-Zip-Installationsordner unter Program Files laden. Die Suche nach 7z.exe und 7z.dll neben PathWise entfernen. Archivschutz, Abbruch und das Zurückweisen ungültig signierter Updates mit eigenen Testdaten prüfen.
- In der Beschreibung des GitHub-Releases einen direkten Downloadlink zum jeweiligen Programm-ZIP gut sichtbar platzieren.
