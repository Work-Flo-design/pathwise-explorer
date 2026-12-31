# Stand 0.8.5 – Archivkopien und direkte Bedienung

- Einfügen aus PathWise-Archiven nutzt die Windows-Zwischenablage und kopiert im Hintergrund. Das Ziel wird nach Abschluss aktualisiert. Laufende Kopien lassen sich abbrechen.
- Der weitere einzelne Klick auf einen markierten Namen öffnet die Bearbeitung direkt in der Liste. Doppelklicks auf bereits in der Mitte gelistete Ordner zeigen rechts deren Inhalt, während die mittlere Ebene erhalten bleibt.
- Das Archiv gibt die Windows-Internetmarkierung an exportierte Dateien weiter. Kann das Ziel die Markierung nicht speichern, meldet PathWise einen Fehler. Temporäre Exporte werden bei Abbruch bereinigt. Verwaiste Ordner werden beim Start und alle 30 Minuten gesucht und nach einem Tag entfernt. Aktive Kopien und Einträge in der Zwischenablage bleiben verfügbar.
- Grenzen für Archivaktionen: 16 GiB für temporäre Archivdaten, 128 GiB pro Entpackvorgang ins Dateisystem, 256 MiB Mindestreserve am Ziel, 30 Minuten Laufzeit und höchstens acht verschachtelte Archive. PathWise verwendet nur die geschützte 7-Zip-Installation unter `Program Files`.
- Gezielte Windows-Tests prüfen unter anderem die echte Zwischenablage im Splitmodus, die Internetmarkierung bei verschachtelten Archiven, den Abbruch sowie die direkte Umbenennung von Dateien und Ordnern.

## Stand 0.8.4 – Tooltip, Ordneransicht und Offline-Updates

Beim Zeigen auf das Symbol im Infobereich zeigt Windows den Standard-Tooltip «PathWise».

«Neuer Ordner» verwendet einen einfarbigen Ordnerumriss mit Plus unten links in der Textfarbe der Befehlsleiste. Sichtbare Dateilisten reagieren auf neue, gelöschte und umbenannte Einträge. Nach dem Entpacken werden die betroffenen Ansichten im Splittmodus aktualisiert.

Der Updater ab 0.8.4 lädt Programm-ZIP und Signatur gemeinsam herunter. Beide Installationshelfer prüfen die Signatur gegen den hinterlegten öffentlichen Schlüssel und installieren das vorbereitete Paket ohne GitHub-Zugriff. Die bestätigte Version muss neuer als die installierte sein. Für die Veröffentlichung signiert `tools/Sign-Update.ps1` das Programm-ZIP mit dem nicht exportierbaren PathWise-Schlüssel im Windows-Schlüsselspeicher. Die gleichnamige `.zip.sig` gehört neben das ZIP ins GitHub-Release. Die erstmalige Installation mit einem älteren Helfer folgt dem bisherigen Verfahren.

## Stand 0.8.3 – Kontextmenü «Neu» und Update-Protokoll

- «Neu» verwendet den Windows-Shell-Handler des Zielordners. Die Einträge umfassen die in Windows registrierten Programme und Vorlagen und werden beim Öffnen des Untermenüs frisch geladen.
- Der Update-Helfer erfasst Fehler in der Windows-Ereignisanzeige unter **Windows-Protokolle → Anwendung** mit der Quelle **PathWise Update** und Ereignis-ID **1001**. Der Eintrag enthält Update-Phase, Versionsangaben, die inneren Fehlermeldungen und bei abgelehnten Zertifikaten die TLS- und Kettenstatuswerte.

## Stand 0.8.2 – Archive im Ordnerverlauf und Laufwerksaktionen

- Archive erscheinen mit ihrem Dateitypsymbol in der mittleren Ordnerliste. Im Archiv folgen die beiden Listen der normalen Darstellung. Ordner haben eine leere Grössenspalte. Die Adressleiste zeigt den vollständigen Archivpfad, und «Zurück», «Vorwärts» und «Eine Ebene höher» arbeiten mit dem normalen Ordnerverlauf.
- Der Kopierweg aus PathWise verwendet die Windows-Dateiliste. PathWise kann ausserdem die virtuellen Ordner und Dateien aus dem ZIP-Ordner des Windows-Explorers über die Shell kopieren.
- «Neuer Ordner» zeigt einen Ordner mit einem Plus unten links. Externe USB-Laufwerke und Wechseldatenträger zeigen das Windows-Symbol für Wechsellaufwerke. «Formatieren …» öffnet für geeignete lokale Laufwerke den Windows-Dialog.

## Stand 0.8.1 – Symbole für Schaltflächen

Beschriftete PathWise-Schaltflächen zeigen in der Hauptansicht, in Einstellungen, Hilfe, Archiv- und Update-Dialogen ein Symbol aus der Windows-Schrift Segoe MDL2 Assets. Die Sortierrichtung, Fensterteilung und Update-Aktion zeigen das Symbol für den jeweiligen Zustand. Bei nötiger Administratorfreigabe zeigt die Update-Aktion das Windows-Schild.

## Stand 0.8.0 – Archive

- ZIP, RAR, 7z, TAR (auch GZIP, BZIP2, XZ, Zstandard und LZMA) und CAB öffnen schreibgeschützt in den vorhandenen Bereichen. ZIPX und übliche mehrteilige ZIP-, RAR- und 7z-Archive werden über das installierte 7-Zip gelesen. Passwortabfragen und verschachtelte Archive werden unterstützt.
- «Alle extrahieren …» schlägt einen gleichnamigen Ordner neben dem Archiv vor. Das Ziel ist wählbar. Bei Namenskonflikten stehen Ersetzen, Überspringen und Abbrechen zur Wahl. Kopieren und Drag-and-drop stellen die Auswahl als Windows-Dateiliste bereit.
- «Inhalt anzeigen» öffnet ZIP-basierte technische Container wie DOCX, XLSX, PPTX, ODF, APK, JAR und EPUB in einem separaten Fenster mit einer Liste. MSI, MSIX, ISO und Installer-EXE bleiben eine spätere Etappe.
- Archivfunktionen benötigen separat installiertes 7-Zip. Extraktionen prüfen die Zielpfade, überspringen Archivverknüpfungen und übernehmen Dateien erst nach erfolgreichem Entpacken.

## Stand 0.7.22 – Beschriftungen für den Update-Modus

Unter Einstellungen → Update zeigt «Update-Modus» die Optionen «Updates nur manuell suchen und installieren», «Updates beim Schliessen automatisch installieren» und «Bei verfügbaren Updates benachrichtigen». Gespeicherte Modi behalten ihre Bedeutung.

## Stand 0.7.21 – Kürzeres Updateintervall in der Testphase

Test-Releases während der Testphase mit `-p:PathwiseTestRelease=true` bauen. Bei eingeschalteten automatischen Updates beträgt das Prüfintervall dann fünf Minuten. Reguläre und finale Builds ohne diesen Schalter verwenden sechs Stunden. Die Prüfung beim Start und die Update-Modi gelten für beide Varianten.

## Stand 0.7.20 – UAC-Schild in der automatischen Update-Meldung

«Ja» zeigt das Windows-UAC-Schild, wenn PathWise für die anschliessende Installation eine Administratorfreigabe anfordern wird. Die Meldung verwendet dieselbe Prüfung des Installationspfads wie «Jetzt aktualisieren».

## Stand 0.7.19 – UAC in lokalen Programmordnern und Schild beim Update

Die UAC-Freigabe hängt vom Schreibzugriff und vom Schutz der lokalen Installation ab. Der Windows-Programmordner ist keine Voraussetzung mehr. Der Helfer akzeptiert lokale Volume-Pfade mit vertrauenswürdigen Zugriffsrechten für die Installation und ihre Vorfahren. Netzwerkpfade und durch normale Benutzer manipulierbare Pfade erhalten eine Fehlermeldung.

„Jetzt aktualisieren“ zeigt das Windows-UAC-Schild, wenn PathWise für die Installation eine Freigabe anfordern wird. Beim Suchen, Herunterladen und direkten Installieren bleibt die Schaltfläche ohne Schild.

## Stand 0.7.18 – Update in geschützten Programmordnern

Eine Schreibprüfung entscheidet, ob eine portable Installation das Update direkt anwenden kann. Für geeignete geschützte Installationen unter Windows „Programme“ holt ein separater Prozess die UAC-Freigabe ein. Der administrative Prozess prüft die Paketquelle über HTTPS und den SHA-256-Digest erneut. Er verwendet ausschliesslich den eigenen geschützten Programmordner als Ziel. Der Neustart erfolgt über den Hintergrundhelfer mit normalen Benutzerrechten. Eine abgelehnte Freigabe lässt den bisherigen Stand bestehen.

Beim vollständigen Beenden schliesst PathWise den Einstellungsdialog ausdrücklich. Der Dialog behält seine Anwendungsreferenz bis zum Ende des modalen Aufrufs.

## Stand 0.7.17 – Neustart nach einem Update

Nach einem Update beim Schliessen des letzten Fensters startet die neue Version ohne Fenster, wenn der Hintergrundindex aktiviert ist. Bei ausgeschaltetem Hintergrundbetrieb bleibt PathWise beendet. Sofortige Updates öffnen danach ein Explorer-Fenster.

## Stand 0.7.16 – Schneller sichtbare Suchtreffer und Updates (08.12.2026)

- Namenssuche rechts startet nach 100 ms Eingabepause. Enter und Lupe starten sofort. Die erste nichtleere Treffergruppe wird sofort übergeben, weitere Zwischenstände bleiben gebündelt. Beim ursprünglichen WPF-Vergleich sank die Zeit bis zur ersten sichtbaren Zeile während der Ersterfassung von 897–921 ms auf 321–327 ms.
- Einstellungen → Update. Die manuelle Schaltfläche wechselt zwischen «Jetzt suchen», «Jetzt herunterladen» und «Jetzt aktualisieren». Die automatische Auswahl hat drei Positionen: «Keine automatischen Updates» (Standard), Installation beim Schliessen des letzten Explorer-Fensters und Meldung bei verfügbarer Version. Im Popup lädt «Ja» das Paket, installiert und startet neu. «Später» lädt das Paket und installiert beim Schliessen. «Nein» speichert die übersprungene Version für künftige automatische Prüfungen. Eine manuelle Suche bleibt möglich. Die automatischen Modi prüfen beim Start und alle sechs Stunden. Laufende Dateiaktionen dürfen vor dem Schliessen fertig werden.
- Der Updater verwendet öffentlich verfügbare GitHub-Releases mit nummerierten Tags `vX.Y.Z`, einschliesslich der offiziellen Test-Releases. Historische `archive-` Tags und Git-Commits werden nicht als Update angeboten. Erwarteter Name `Pathwise-Explorer-X.Y.Z.zip` mit SHA-256-Digest von GitHub. Unterstützt werden portable x64-Programmpakete mit den vorhandenen Programmdateien. Download und Entpacken erfolgen im Benutzerprofil. Ein separater Prozess wartet auf Pathwise, aktualisiert die Programmdateien und setzt sie bei einem regulär erkannten Schreibfehler zurück. Das Programm-ZIP enthält LICENSE und THIRD_PARTY_NOTICES.md.
- GitHub-Repository seit 08.12.2026 öffentlich. Kommerzieller Einsatz kostenlos möglich, Verkauf des Programms, abgeleiteter Fassungen und von Codebestandteilen untersagt. Regeln zu Herstellerangaben und Projektbranding in [LICENSE](../LICENSE). Installer weiterhin separat zurückgestellt.

## Stand 0.7.15 – Fusszeile und Fensterstart (30.11.2026)

Die Fusszeile belegt im Normalbetrieb, beim Vorbereiten der Suche und nach dem Suchabschluss dieselbe Zeile. Bei aktiver Suche ersetzt der Suchstatus die Bestands- und Auswahlzahlen. Gezielte Rückmeldungen zu Dateiaktionen und Fehlern bleiben in dieser Zeile sichtbar. Die Leerlaufmeldung entfällt.

Die automatische Speicherorterkennung registriert ihre Quellen auf dem Hintergrundthread. Dort werden auch SQLite geöffnet und der gespeicherte Indexfortschritt geladen. Vorher lief dieser Teil nach der asynchronen Ermittlung erneut auf dem UI-Thread.

## Stand 0.7.14 – Fenster teilen (27.11.2026)

Der gleiche Explorerbereich wird oben und unten verwendet. Jede Hälfte verarbeitet Navigation, Auswahl, Verlauf und Suche separat. Die aktive Hälfte liefert die gemeinsame Adress-, Befehls- und Statusleiste. Beide Hälften nutzen den vorhandenen gemeinsamen Index und die bisherigen Windows-Dateiaktionen. Dateiänderungen aktualisieren bei Bedarf auch die andere Hälfte.

Der lokale Einstellungswert für den unteren Pfad wird beim Ausblenden oder Fensterschließen gespeichert. Splitmodus und Trennhöhe werden beim Programmstart nicht wiederhergestellt.

## Stand 0.7.13 – Wiederholungsfristen des Suchindex (20.11.2026)

Der Index speichert Wiederholungsfristen für Zugriffsverweigerungen, Sperrverletzungen und Netzwerkfehler pro Pfad im lokalen Suchindexordner. Der bestehende SQLite-Index wird übernommen. Fehler bei einzelnen Dateien stoppen den Ordnerabgleich nicht. F5 setzt die Frist für betroffene Pfade im angezeigten Bereich zurück. Zeiten und Bedienung stehen in [SUCHE.md](SUCHE.md).

Die 162 Kernprüfungen enthalten einen gezielten Test mit gespeicherten Fristen für eine einzelne Datei und einen Ordner. Er prüft, dass die übrigen Einträge für die Suche verfügbar bleiben und die Fristen nach einer manuellen Aktualisierung dauerhaft entfernt sind.

## Stand 0.7.2 – Suchfeld, Filterzahlen, Navigation, Einstellungen und Cache-Diagnose (18.11.2026)

Freigegebener Umfang während der Arbeit erweitert: großes Suchfeld mit Lupe, Filterzahlen; danach Übernehmen/OK ausschließlich im Einstellungsfenster, anschließend ausdrücklich auch die vorgemerkte Suchlöschung bei links/mittlerer Navigation. Cache-Zähler-/Schreibprobleme anhand Nutzerbericht untersucht und Diagnose/Freigaben korrigiert.

## Umsetzung

- PaneHeaderPanel bevorzugt 360 DIP für Suche, sinnvoll verkleinerbar bis 180 DIP; bei unzureichendem Platz Feld vollständig ausblenden, bevor Filterlabel/Titel gekürzt werden. Neue Regel ersetzt die frühere zehn-Zeichen-Vorgabe. Höhe von Pfadfeld Address.ActualHeight übernehmen, beide Kopfzeilen gleich hoch halten.
- Suchfeldstandardschrift, proportional angepasstes Kreuz mit Fokus zurück ins Feld und Windows-Lupenglyph über Segoe MDL2 Assets. Lupenbutton startet wie Enter sofort die bestehende Suche.
- Attached Properties HiddenCount/FilterPending pro CheckBox, vollständige/kompakte Beschriftungen für aus/ein/pending. Zähler aus EmptyPaths.Count, also sichtbare Listeneinträge bzw. ausgeblendete Zweige auf aktueller Ebene; keine zusätzliche rekursive Zählung. Unknown wie zuvor nicht ausblenden.
- Explizite Navigation links/mittlere Ordnerwahl leert SearchInput; außerdem .. per Doppelklick/Enter und freie mittlere Fläche. Alte Aufträge werden über bestehende Suchversion/Token abgebrochen. Die vorher nur vorgemerkte Änderung ist nun freigegeben und umgesetzt.
- SettingsWindow mit getrennten Übernehmen/OK-Buttons, nur OK ist Standardbutton. ApplySettingsAsync-Callback wendet Werte direkt an und speichert; Modal-Rückkehr löst keinen zusätzlichen Apply aus. Während laufender Übernahme Doppelausführung verhindern. Validierung sperrt beide Speicherbuttons. SaveSettings gibt Erfolg zurück, Fehler bleiben sichtbar/offen. Andere Dialoge unverändert.
- Cacheverbrauch plus wirksames Limit anzeigen, unabhängig vom gerade bearbeiteten Zahlenfeld. Eindeutige nicht erreichbare Quellen per Pfadmenge statt Zähler pro Versuch; erfolgreiche Quellprüfung entfernt alten Eintrag.
- Cache-Leser erlauben ReadWrite/Delete-Sharing. Bestehende Datensätze mit File.Replace atomar austauschen; File.Move nur für neue Ziele. Nachgestellter Konflikt mit offener Datei unter Windows war beim bisherigen Move trotz Sharing reproduzierbar. Fehleranzeige mit Exceptiontyp/HRESULT ohne private Pfade, Cache-Schreibfehler nach erfolgreichem Schreiben löschen.
- Speicherort weiterhin lokales Benutzerprofil %LOCALAPPDATA%/PathwiseExplorer/SearchIndex; automatische Erfassung beim normalen Start, Pausenschalter beachten. Limit ist Obergrenze, keine Sollbelegung. Bestandsschema unverändert, kein Zwangsneuaufbau.

## Validierung

Build ohne Warnungen/Fehler. 122 Kernprüfungen, 349 vollständige Fenster-/Integrationsprüfungen (471). Zusätzlich Headerdarstellung gezielt kontrolliert. Cachetests: absichtlich blockierender Leser erzeugt klaren Code; nach Freigabe erfolgreicher Write und alte Meldung verschwindet; kompatibler paralleler Leser erlaubt File.Replace. Wiederholte fehlgeschlagene Quelle zählt einmal, nach Erholung null.

UI prüft großes/höheres Feld, Lupe, Ausblendpriorität, unabhängige echte Filterzahlen und pending, linke/mittlere Suchlöschung, Apply bleibt offen, OK modal schließen, Schließen nach Apply verwirft neue Entwürfe, fehlgeschlagenes Speichern bleibt offen. Header beider Breiten und Settings als eigene WPF-Renderbilder geprüft; keine fremde Desktopautomation oder Originaländerungen.

## Zurückgestellt

Eigene/bearbeitbare Darstellungsprofile später, Updateprüfung/Installer unbefristet zurückgestellt. Projektlizenz vor öffentlicher Veröffentlichung noch auswählen; Repository bleibt privat.

---

# Vorheriger Stand 0.7.1 – Abbrechbare Suche, kompakte Köpfe und GB-Regler (18.11.2026)

Freigabe: Suche beschleunigen/bedienbar abbrechen, Kopfzeilen gemäß Zeichnung, Suchfeld mindestens zehn Zeichen, zuerst Feld verkleinern, danach Filterlabel, zuletzt Titel. Während Arbeit zusätzlich freigegeben: Cacheregler bis 5 GB in halben GB-Stufen, freie Zahleneingabe in GB auch darüber.

## Umsetzung

- SearchOrdering: eigene stabile Merge-Sortierung mit Tokenprüfung beim Schlüsselaufbau, jeder 256. Mergeoperation und Ausgabe. Bisherige Regeln für alle fünf Felder/Richtungen, Eltern/Ordner und Namensgleichstände erhalten.
- Präsentationsschleife bereitet Treffer und Summen im Hintergrund vor, übergibt nur die neueste wartende Rückmeldung mit DispatcherPriority.Background und prüft Suchversion/Ort/Sortierung erneut. Änderung des Sortierfelds in der Suche ebenfalls asynchron.
- Bestehende Trefferarrays bei reinen Fortschrittsänderungen wiederverwenden. Core sammelt keine leeren Treffermengen je Verzeichnis, erstellt Gesamtsnapshots nur bei geänderten Treffern, meldet etwa alle 500 ms. Prüfung jedes Dateitreffers ist abbrechbar.
- ResultListView stellt Mehrfachauswahl als eine Auswahländerung wieder her statt pro Element mit voller Statusaktualisierung. Normale Sortierung weiterhin kompatibel.
- Änderungsbenachrichtigungen ohne UI-Post pro Dateisystemereignis zusammenfassen. Keine automatische Vollsuche nach jeder Änderung an C:; fertige Ansicht bleibt stabil, F5-Hinweis im Status. Index selbst wird weiterhin automatisch aktualisiert.
- Gesund überwachte Quellen bleiben bis zu einer gemeldeten Änderung validiert. Keine vollständigen 2-/5-Minuten-Wiederholungen für solche Quellen. Bei fehlender/ausgefallener Überwachung weiterhin Zeitvalidierung und periodischer Abgleich gespeicherter Bereiche. Attribute/Erstellungszeit zusätzlich beobachten.
- Manifest-Snapshot unter kurzer Sperre kopieren, Schreiben außerhalb der Suchsperre, gesonderte Flush-Sperre und 30-s-Intervall. Namenssignatur und Metadatenreserve außerhalb der Kern-Sperre berechnen. Indexformat unverändert.
- PaneHeaderPanel misst anhand der Standardschrift zwölf bzw. zehn Zeichen. Reihenfolge Suchfeld → Filterlabel → Titel eingehalten. Suche auf Höhe der Titelzeile, Standardschrift im Eingabefeld, Filter rechts. Fortschritt im vorhandenen unteren Statusbereich, Filterdetails im Tooltip. Linke/Mitte/Rechts-Mindestbreiten unverändert.
- GB-Regler .5..5, Schritte .5; Textfeld unabhängig davon, Punkt/Komma akzeptieren, auch über 5/64 GB. Gespeichert weiterhin ganze MB zur Kompatibilität (technisch 16 MB Mindestwert und positiver Int32-Bereich). Standard 1024 MB. Anzeige Verbrauch in GB.

## Validierung

Release-Build ohne Warnungen/Fehler. 117 Kernprüfungen, 337 vollständige Fenster-/Integrationsprüfungen. Anschließend reine Abstandskorrektur und gezielte Header-/Suchprüfungen erfolgreich wiederholt (6 bzw. 26 Prüfungen, in den 454 unterschiedlichen Prüfungen enthalten).

150000 synthetische DLL-Ergebnisse mit wiederholten Zwischenständen und gehaltenem Suchauftrag: Eingabe-Dispatcher läuft weiter; Escape/Leeren verwirft den Auftrag und alte Rückmeldungen und stellt normale Liste wieder her. Gemessene Abbruchzeit über die Läufe ca. 17–53 ms, längster Input-Abstand ca. 74–312 ms. Hardware-/Lastabhängig, kein Beleg für Laufzeit kompletter realer Laufwerkssuchen.

Sortiervergleich: alle Felder/Richtungen mit 12000 synthetischen Einträgen, Nullwerten und Gleichständen entsprechen bestehender stabiler Reihenfolge. Früher Abbruch gibt kein altes Präsentationsergebnis aus. Kopfzeilen bei Mindestbreite und GB-Einstellungen als eigene WPF-Bilder gerendert/visuell geprüft. Eigene Testdaten, laufende Benutzerinstanz weder beendet noch verändert.

---

# Vorheriger Stand 0.7.0 – Rechte Namenssuche und begrenzter Indexcache (18.11.2026)

Nutzer hat Suchfunktion, automatische Erfassung nur angebundener Speicher und einen anpassbaren nutzungspriorisierten Cache zur Umsetzung freigegeben. Keine Netzwerk-/Freigabensuche, keine Inhaltssuche. Alle besprochenen Details in docs/SUCHE.md.

## Umsetzung

- NameQuery: Namensbestandteile ohne Groß-/Kleinschreibung, mehrere Wörter UND, * und ? als ganze Namensmuster. Persistente Trigramm-Vorauswahl ohne Ausschluss möglicher echter Treffer.
- SearchIndex: Metadatensätze pro Verzeichnis plus atomisches Manifest, nutzungs-/altersbasierte Verdrängung, Standard 1024 MB. RAM-Cache begrenzt. Verdrängte/nie erfasste Bereiche direkt lesen, Offline-Ergebnisse deutlich markieren.
- Hintergrunddurchlauf nur bei geöffneter Anwendung, bekannte eingebundene Quellen priorisieren (lokal, Cloud, Netzwerk). Lokale Netzwerkverknüpfungen nur zu ausdrücklich hinterlegten UNC-Zielen auflösen, kein Netzwerkscan.
- Änderungsüberwachung, gebündelte Elternordner-Queue, periodischer Abgleich gespeicherter Bereiche, Live-Prüfung nach Neustart und begrenzte Suchparallelität. Cacheindex selbst aus Erfassung/Beobachtung ausnehmen.
- Suche über rechtem Bereich, 250 ms Tipp-Pause, Strg+F/Enter/Escape, Ergebnisse fortlaufend und zusammengefasst an UI melden. Links/Mitte bleiben unverändert und wechseln den Suchort bei gleichem Text.
- Speicherortspalte während Details-Suche, Kontextaktion Fundort öffnen/markieren, Trefferordner beendet Suche. Dynamisch geänderte Spalten in die vorhandene Breitenberechnung aufnehmen.
- Dritter Reiter Suchindex mit Verbrauch, Cachelimit 16..65536 MB, Pause, sofortigem Löschen/Neuaufbau. Lange IO außerhalb UI. Löschen pausiert Erfassung und startet nicht sofort die gerade abgebrochene Suche erneut.
- SavedSettings.Schema 5 mit IndexLimitMb und IndexPaused. Hidden/System bleiben Sitzungsschalter. Hilfe ergänzt und Versionsanzeige 0.7.0.
- Keine neue externe Komponente, bestehende Windows-/Cloud-Miniaturen unverändert. Nur Metadaten für Index/Suche; keine Originaldownloads. Details und Grenzen in docs/SUCHE.md.

## Weiter zurückgestellt

Eigene/bearbeitbare Darstellungsprofile später. Updateprüfung und Installer einschließlich Integrationen weiter unbefristet zurückgestellt. Repository privat; konkrete Projektlizenz vor öffentlicher Veröffentlichung auswählen.
Validierung: Release-Build ohne Warnungen oder Fehler. 106 Kern- und 326 Fenster-/Integrationsprüfungen bestanden (432 insgesamt), einschließlich automatischer Indexierung, Verdrängung, Offline-Daten, Suchnavigation, Cache löschen/Neuaufbau und bisheriger Windows-Funktionen. Einstellungsreiter Suchindex zusätzlich gerendert und visuell geprüft. Keine Nutzerdateien verändert.


---

# Vorheriger Stand 0.6.8 – Optimierung und numerische Darstellungseinstellungen (17.11.2026)

Nutzer hat ausdrücklich C#/WPF bestätigt und die Optimierung bei gleichem Funktionsumfang zusammen mit 0..3000 ms und Tastatureingabe für Wartezeit/Deckkraft freigegeben. Keine weiteren vorgemerkten Funktionen in diesen Auftrag aufnehmen.

## Umsetzung

- StatusSummary/EntryTotals: ein Durchlauf ohne temporäre Listen, UI merkt Gesamtsummen je angezeigtem Snapshot. Auswahländerungen inkrementell nachführen; bei Neuaufbau Auswahlereignisse zählen, aber Statusdarstellung erst einmal abschließend aktualisieren.
- Aktuellen sortierten Snapshot nach Listenreferenz, Feld und Richtung wiederverwenden. Unverändertes ungefiltertes ItemsSource nicht neu setzen. Neue Daten und andere Sortierung invalidieren die Ordnung. Keine globale Dateisystem-Zwischenspeicherung, Filter bleiben in ihrer Wirkung erhalten.
- Spaltenklick unterdrückt das zusätzlich ausgelöste SortPicker-Ereignis; ein Sortiervorgang und Speichern statt doppelt.
- Thread-sicherer eigener BoundedCache mit LRU für Miniaturen, 256 Einträge und 32 MiB Bilddaten. Keine Fremdkomponente. Nach Slot-Wartezeit erneuter Cachecheck. Native Windows-Extraktion, Cloud-Schutz, Qualität und Retries beibehalten.
- Darstellung: bearbeitbare Prozent-/Millisekundenfelder mit synchronisierten Reglern, ganze Zahlen 0..100 bzw. 0..3000. Millisekunden nicht auf bisherige 50er-Schritte runden. Leere/ungültige Eingaben sichtbar erklären, Übernehmen deaktivieren. Abbrechen weiterhin ohne Anwendung, Reset aktualisiert Zahlenfelder.
- Alte Verzögerungswerte über 3000 auf 3000 begrenzen; negative ungültige Werte fallen weiter auf Standard 500 zurück. Standards 500 ms und 75 %, Sitzungssichtbarkeit und alle Profile beibehalten.

## Leistung

Ausgangsmessung auf 0.6.7 vor Änderung: 1000 Statusupdates/8000 Einträge 970,81 ms und 129.160.040 zugewiesene Bytes; 20 unveränderte Sortierupdates 809,34 ms und 109.918.656 Bytes.
Gleicher synthetischer Ablauf nachher: 1,75 ms/504.040 Bytes bzw. 0,05 ms/10.080 Bytes. Grenzen ausdrücklich in docs/PERFORMANCE.md: UI-Thread-Aufrufe/Allokationen, kein Maß für vollständigen Renderdurchlauf oder echte Cloud-/Netzwerkleistung.

## Weiter vorgemerkt

- Suche ausschließlich rechts für 0.7.0.
- Eigene/bearbeitbare Darstellungsprofile später.
- Updateprüfung/Installer unbefristet zurückgestellt.
- Bei weiteren Umsetzungsaufträgen mit offenen Vormerkungen vor Beginn klären, welche gemeinsam umgesetzt werden sollen.
Validierung: Release-Build ohne Warnungen oder Fehler. 84 Kern- und 313 Fenster-/Integrationsprüfungen bestanden (397 insgesamt), einschließlich großer Ordner in allen Ansichten, Dateiaktionen an eigenen Testdaten, Schnellzugriff und Papierkorb. Eigene Einstellungsansicht zusätzlich gerendert und visuell kontrolliert.


---

# Vorheriger Stand 0.6.7 – Einheitliche Hover-Zeiten und Sichtbarkeitsfilter (17.11.2026)

## Umfang und Entscheidungen

- Alle drei Bereiche sollen dieselbe Mouseover-Wartezeit verwenden: aktuell und standardmäßig 500 ms, gespeichert unter Einstellungen → Darstellung.
- Im laufenden Auftrag zusätzlich die vorgemerkte Sichtbarkeitskorrektur aufgenommen: Ordnerfilter und Zähler berücksichtigen nur entsprechend Einstellungen sichtbare Dateien/Unterordner.
- Neue Arbeitsabsprache: Sind Änderungen vorgemerkt, vor dem nächsten Umsetzungsbeginn nachfragen, welche davon in die nächste Version gehören. Ausdrücklich zurückgestellte Punkte weiterhin nicht umsetzen.
- Suche rechts für 0.7.0, eigene/bearbeitbare Profile später. Updateprüfung/Installer unbefristet zurückgestellt.

## Umsetzung

- SavedSettings.Schema 4 mit TooltipDelayMilliseconds=500; fehlendes Feld in alten Einstellungen übernimmt 500. Ungültige Werte außerhalb 0..5000 fallen auf 500 zurück.
- Darstellung: Regler 0..5000 ms in 50-ms-Schritten, aktuelle Millisekundenanzeige und Rücksetzen auf 500 ms. Übernehmen speichert; Abbrechen verändert den angewendeten Wert nicht.
- Native Tooltips erhalten beim Zuweisen ihres Inhalts eine dynamische Ressourcenreferenz für InitialShowDelay. Konfiguration vor dem Hover-Timer statt erst ToolTipOpening. Gilt für FrameworkElement/FrameworkContentElement und neu erzeugte/recycelte Zeilen. BetweenShowDelay=0 unterbindet die beschleunigte Folgeanzeige.
- Manuelle mittlere Ordnerzählung verwendet denselben gespeicherten Wert; Änderung bricht eine wartende/angezeigte Zählung ab.
- FolderFilePresence.Probe nutzt FileVisibility.Includes wie DirectoryReader und FolderCounter, für Dateien und durchlaufene Unterordner. Systemattribute werden wie in der normalen Ansicht durch den Systemschalter gesteuert, auch bei gleichzeitigem Hidden-Attribut.
- Filter scannen mit unveränderlichem Snapshot der Sichtbarkeitsoptionen. Beim Sichtbarkeitswechsel aktive Scans abbrechen, rechte Snapshotkennung verwerfen und sichtbare Verzeichnisse aktualisieren. Bestehende zwei Scan-Slots erhalten. Keine Suche über sämtliche jemals besuchten Ordner; Zählungen weiterhin bei Bedarf.
- Metadatenprüfung, bestehendes Cloud-/Reparse-Verhalten und konservatives Unknown beibehalten. Ein unbekannter Zweig bleibt sichtbar; Zähler kann bei geschützten/umgeleiteten Bereichen weiterhin „Mindestens“ ausweisen. Keine neue Abhängigkeit.

## Validierung

Gezielte neue Prüfungen: Standard/Alt-JSON, gespeicherter Roundtrip, Rücksetzen, ungültiger Wert, sofortige Aktualisierung vorhandener Tooltipziele, neue Zeilen/Textziele, wartende mittlere Zählung und Abbruch bei Änderung. Darstellung als eigene WPF-Ansicht gerendert und visuell geprüft.
Kernprüfungen vergleichen alle Sichtbarkeitskombinationen von Hidden, System und beiden Attributen zwischen Listen, Zählung und Präsenzfilter, zusätzlich versteckte Unterordner. Fensterprüfungen schalten beide aktiven Filter mehrfach um und prüfen schnelle aufeinanderfolgende Sichtbarkeitswechsel.
Release-Build ohne Warnungen oder Fehler. 77 Kern- und 284 Fenster-/Integrationsprüfungen bestanden (361 insgesamt). Eigene Einstellungsansicht zusätzlich gerendert und visuell kontrolliert; keine Nutzerdateien verändert.


---

# Vorheriger Stand 0.6.6 – Darstellungsreiter und Tooltip-Deckkraft (17.11.2026)

Nutzer wünscht einen zweiten Einstellungsreiter Darstellung mit einstellbarer Hintergrunddeckkraft, Auslieferungsstandard 75 %. Profilbearbeitung/eigene Profile ausdrücklich erst später; Systemprofil soll weiterhin Windows folgen und nur die Deckkraft als Anpassung zulassen. Suche rechts inzwischen für 0.7.0 priorisiert, vor weiterer Designarbeit.

## Umsetzung

- SettingsWindow auf Allgemein/Darstellung umgestellt. Vorhandene Ansicht-/Sortier-/Sitzungssichtbarkeitseinstellungen in Allgemein, bestehende vier Designs in Darstellung.
- Slider 0..100 % in 1-Prozent-Schritten, Prozentanzeige, Zurücksetzen auf 75 %. Änderungen erst bei Übernehmen anwenden; Abbrechen ändert den aktuell angewendeten Wert nicht.
- SavedSettings.Schema 3 mit TooltipOpacity (Standard .75); ältere JSON ohne Feld übernehmen .75. Fehlerhafte Werte fallen auf .75 zurück. Capture/Apply/Save entsprechend erweitert, keine neue Datei in besuchten Ordnern.
- Eigene InformationBackgroundBrush aus RGB der aktuellen SurfaceBrush: Alpha zuerst vollständig setzen, dann vom Nutzer gewählte Brush.Opacity anwenden. Dadurch ist .75 tatsächlich 75 % Hintergrunddeckkraft, nicht .75 mal dem teilweise transparenten WPF-Basiswert. ToolTip.Opacity bleibt 1, TextBrush bleibt die bestehende Designressource.
- Alle PointerToolTips, manuelle Ordnerzählung und EntryInfoTip verwenden die neue Hintergrundressource. System-/Designwechsel aktualisieren Farbe und behalten den gewählten Prozentwert.
- ThemeMode.System und die bestehende Windows-Personalisierungskopplung erhalten. Keine Farb-/Schriftauswahl oder Profilbearbeitung neu eingebaut. Keine neue Bibliothek.
- Diagnose vor Umsetzung in isolierter .NET-10-WPF-Ressourcenabfrage: LayerFillColorDefaultBrush dunkel #4C3A3A3A (29,804 % deckend), hell #80FFFFFF (50,196 % deckend), Brush.Opacity jeweils 1. App-Tooltip hatte diese Flächenfarbe übernommen; kein eigener Windows-Regler für Tooltip-Deckkraft.

## Verifikation

Release-Build ohne Warnungen/Fehler. **61 Kern- und 259 Fenster-/Integrationsprüfungen bestanden (320).** Vollständiger Lauf einschließlich bestehender nativer Schnellzugriff-/Papierkorbprüfungen. Eigene Einstellungsansicht zusätzlich gerendert und visuell kontrolliert. Keine Nutzerdateien verändert.

Gezielte --display-settings-only-Prüfungen: Standard/Legacy-JSON .75, absoluter Alpha-Wert, Text unverändert, normale/Rich-Tooltips, Systemprofil, Tabreihenfolge, Slider und Reset, nicht vorzeitig angewendete Dialogwerte, Einstellungen-Roundtrip, ungültiger Wert und Endpunkte 0/100. Zusätzlich eigene WPF-Einstellungsansicht nach Tabwechsel als settings-darstellung-check.png gerendert und visuell geprüft: beide Reiter, Systemprofil, lesbare Beschriftungen, 75-%-Wert und Dialogbuttons vollständig sichtbar. Bild ausschließlich im ignorierten Buildverzeichnis, keine Aufnahme fremder Desktopinhalte.

Keine Nutzerdateien verändert. Konkrete Projektlizenz weiterhin vor öffentlicher Veröffentlichung auswählen; Sichtbarkeit unverändert privat. Updateprüfung/Installer unbefristet zurückgestellt.

## Noch vorgemerkt

- Gemeinsame Hidden-/System-Sichtbarkeitsregeln für Zählung und Ordnerfilter inklusive der besprochenen begrenzten Neuberechnung; noch nicht Teil dieser Darstellungserweiterung.
- **0.7.0: Suche nur im rechten Bereich; Priorität vor weiterer Designarbeit.**
- Eigene/bearbeitbare Darstellungsprofile später. System übernehmen darf außer Tooltip-Deckkraft keine eigenen Farb-/Schriftabweichungen speichern; genaue editierbare Profilfelder später festlegen.

---

# Vorheriger Stand 0.6.5 – Rekursive Ordnerfilter und Tooltip-Ecken (16.11.2026)

Nutzer hat die beiden vorgemerkten Änderungen zur Umsetzung freigegeben: unabhängige Filter über Mitte/Rechts und einheitliche Priorität der Tooltip-Ecken am Mauszeiger.

## Ordnerfilter

FolderFilePresence.Probe verwendet ausschließlich Verzeichnislisten/Attribute und liefert Empty, ContainsFiles oder Unknown. Erst nach vollständig erfolgreicher Prüfung eines dateilosen Unterbaums Empty melden. Jede Datei zählt, einschließlich Null-Byte-/Hidden-/Systemeinträgen; Darstellung der Dateien folgt weiterhin den vorhandenen Sichtbarkeitsschaltern. Erste gefundene Datei beendet die Suche positiv.

Iterativer Durchlauf ohne feste Standard-Zeitgrenze, damit große lesbare leere Bäume tatsächlich fertig geprüft werden können. Explizites Zeitbudget bleibt für Aufrufer/Tests möglich und ergibt bei Ablauf Unknown. Abbruch zwischen Metadatenabfragen; ein bereits blockierter Windows-/Netzwerkaufruf ist nicht sofort unterbrechbar. Maximal zwei parallele Filterarbeiten auch bei abgebrochenen alten Aufträgen. Keine Dateistreams, Thumbnailabrufe oder expliziten Hydrierungsbefehle.

Reparse-Verzeichnisse über READ_ATTRIBUTES, OPEN_REPARSE_POINT und FILE_ATTRIBUTE_TAG_INFO prüfen. Nur bekannte IO_REPARSE_TAG_CLOUD-Varianten zur Metadatenauflistung zulassen; Junctions, Symlinks und unbekannte Umleitungen nicht verfolgen. Windows-Cloudanbieter können Verzeichnismetadaten aktualisieren. Unbekannte/geschützte/unlesbare Zweige sichtbar lassen und Anzahl als nicht prüfbar nennen. Keine Cloud-Originale gezielt herunterladen.

Mitte verwendet CollectionView-Filter auf unveränderter Ausgangsliste; „..“ bleibt erhalten. Wird die ausgewählte leere Vorschau ausgeblendet, rechts wieder den aktuellen Ordner zeigen. Rechts Filter vor vorhandener Sortierung anwenden; Dateien immer behalten. Rohlisten für Ausschalten erhalten, Status zählt sichtbare Einträge. Snapshot-/Abbruchschutz gegen verspätete Ergebnisse. Navigation, Aktualisieren und Dateiaktions-Refresh prüfen neue Verzeichnisdaten erneut. Linker Baum unverändert. Haken gelten für die Sitzung, Start ausgeschaltet; keine neue Konfigurationspersistenz.

## Tooltips

PointerToolTips registriert ToolTipOpening für FrameworkElement/FrameworkContentElement und bereitet gewöhnliche String-/Objekthinweise vor. Rich-EntryInfoTip und manuell geöffnete Ordnerzählung explizit an dieselbe Policy anschließen. WPF CustomPopupPlacementCallback statt eigener Popupimplementierung.

GetCursorPos, MonitorFromPoint und GetMonitorInfo liefern Pointer und Arbeitsfläche des jeweiligen Monitors. Über die CompositionTarget-DPI-Matrix in Koordinaten des PlacementTarget umrechnen. Priorität der Kästchenecke am Mauszeiger: unten links, oben links, unten rechts, oben rechts. Erste vollständig passende Position wählen. Bei größerem Kästchen als verfügbarer Arbeitsfläche Position begrenzen, statt außerhalb des Monitors zu setzen. Bei Größenänderungen verwendet WPF den Callback erneut. Abgelöste Visuals ohne PresentationSource sicher abfangen.

Keine neuen Bibliotheken oder übernommenen Quelltexte; eigene Deklarationen vorhandener Windows-APIs. Lokale Hilfe ergänzt.

## Verifikation

Release-Build 0 Warnungen/0 Fehler. 61 Kern- und 243 WPF-/Integrationsprüfungen bestanden (304), vollständiger Lauf mit --self-test --test-quick-access --test-recycle-bin-open. Nach Änderung der Standardlaufzeit für große Bäume betroffene Kern-/Filtertests und abschließenden vollständigen Fensterlauf erneut erfolgreich ausgeführt.

Neue Kernprüfungen: kompletter leerer Unterbaum, drei Ebenen tiefe Null-Byte-Datei und Vorfahren, versteckte/Systemdateien, fehlendes Verzeichnis als Unknown, explizites Zeitbudget, Abbruch und Cloudtag-Abgrenzung von Links/Junctions. Neue WPF-Gruppe --filter-tips-only: unabhängige Schalter, unveränderte Dateien/„..“, Auswahlbereinigung, neue Datei nach Refresh, Navigation entlang tiefer Dateikette, verworfene alte Aufträge, vier Eckenprioritäten und negative Monitorkoordinaten, gemeinsame Policy für normale und Rich-Tooltips.

Desktop-Sichtkontrolle konnte nicht ausgeführt werden: normaler Shellstart und Node/Computer-Use-Kernel scheitern an „setup refresh had errors“. Host-Befehle funktionieren über automatisch geprüfte Eskalation. Zwei Desktop-Kernelversuche fehlgeschlagen; keine Umgehung über andere Desktopautomation. Eigener isolierter --preview-Prozess mit eigenen Beispielen wieder geschlossen. Automatisierte echte WPF-Fenster-/Tooltipprüfungen bestanden. Reale Monitor-/DPI-Konstellationen sollte der Nutzer zusätzlich bestätigen.

Keine Nutzerdateien für Tests verwendet oder verändert. Bereits vorhandene unversionierte Programm-ZIP im Projektwurzelordner unangetastet und nicht für die Auslieferung verwendet. Updateprüfung/Installer weiterhin auf unbestimmte Zeit zurückgestellt.

Offizielle Referenzen:
- https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/how-to-specify-a-custom-popup-position
- https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_attribute_tag_info
- https://learn.microsoft.com/en-us/windows/win32/fileio/reparse-point-tags

---

# Vorheriger Stand 0.6.4 – Headerkontrast und gleichhohe Hilfe (16.11.2026)

Nutzer meldet helle Schrift auf hellblauem Hoverhintergrund der Spaltenköpfe und eine deutlich größere Hilfe-Schaltfläche. Gewünscht ausdrücklich nur Darstellungskorrektur ohne erneute umfangreiche Tests.

- Das weiterhin verwendete native WPF-Header-Template liefert die helle Hoverfläche; die eigene Grundschriftfarbe war für dunkle Flächen ausgelegt. IsMouseOver/IsPressed erhalten nun ausdrücklich HeaderInteractionTextBrush (normal Schwarz, im Kontrastmodus SystemColors.HighlightTextBrush). Native Header-/Gripper-/Sortierlogik bleibt bestehen.
- Einstellungen-Schaltfläche benannt; Höhe von Hilfe-Menü und oberstem Menüeintrag an deren ActualHeight gebunden. Menü-Padding/Margin null. Das Fluent-Header-Template enthält zusätzlich feste dekorative Border-/Grid-Margins; diese werden ausschließlich am obersten Hilfe-Eintrag beim Laden entfernt. Native Popup-/Untermenüvorlage unverändert, keine fremde Vorlage kopiert.
- Version auf 0.6.4 angehoben; bestehende About-Versionsprüfung entsprechend aktualisiert. Keine neue Komponente.
- Release-Build ohne Warnungen/Fehler. Isolierte --preview-Sichtkontrolle im dunklen Design bestätigt gleiche sichtbare Höhe, lesbare schwarze Hoverbeschriftung und weiterhin korrekt geöffnetes Hilfe-Untermenü.
- Auf ausdrücklichen Nutzerwunsch keine Kern-/Gesamt-Funktionstests erneut ausgeführt. Kurze Startprüfung des Auslieferungspakets vorgesehen. Vorherige umfangreiche Tests gelten als historischer Stand von 0.6.3, nicht als neu ausgeführt.
- Vorschauprozess nach Kontrolle geschlossen; keine Benutzereinstellungen gespeichert. Keine Nutzerdatei verändert. Updateprüfung und Installer weiterhin auf unbestimmte Zeit zurückgestellt.

---

# Vorheriger Stand 0.6.3 – Tastaturauswahl, Aufklapppfeile und Hilfe (16.11.2026)

Nutzer hat die ersten vier vorgemerkten Punkte freigegeben: größere Expander-Klickfläche, Tastaturauswahl nach Namensanfang, Hilfemenü, Über-Fenster. Automatische/manuelle Updateprüfung, integrierter Updater und Installer samt Integrationen bleiben ausdrücklich auf unbestimmte Zeit zurückgestellt. Die frühere Einplanung unmittelbar vor Veröffentlichung ist dadurch ersetzt.

## Umsetzung

- TreeView-Expander 18 × 18 passend zum benachbarten Icon. Transparenter Border im ToggleButton-Template macht das gesamte Quadrat hit-testbar; Pfeil unverändert kompakt. Expanderklicks bleiben von Datei-/Quellen-Drag ausgeschlossen.
- NamePrefixSearch in Core: Eingabetext sammeln, kulturabhängig ohne Beachtung der Groß-/Kleinschreibung in aktueller Reihenfolge suchen, bei fehlendem Treffer zum längsten passenden Präfix zurückfallen. Unicode-Textzeichen nicht zertrennen. Keine Dateisystemabfragen. 1500-ms-Pause und Ordnerwechsel setzen den Puffer zurück.
- PreviewTextInput in allen drei Bereichen, bestehende WPF-Standardsuche deaktiviert. Links nur bereits sichtbare Baumknoten durchsuchen; zusammengeklappte Kinder nicht auf Verdacht laden. Mitte nur Ordner ohne „..“, rechts Dateien und Ordner. Auswahl fokussieren und in den sichtbaren Bereich scrollen; keine Datei durch Eingabe öffnen. Mitte behält die vorhandene rechte Vorschaukopplung.
- Folgeeingaben in der Mitte bleiben während einer älteren laufenden Vorschau möglich; neuere Auswahl gewinnt über vorhandenen Versions-/Abbruchschutz. Textfelder und Tastenkürzel ausnehmen, AltGr-Texte zulassen. Klick/Bereichswechsel/Navigationstasten setzen Suchpuffer zurück. Klick auf freie Fläche fokussiert den entsprechenden Bereich und hebt weiterhin die Auswahl auf.
- Hilfemenü mit lokaler Hilfe und Über-Fenster. InfoWindow verwendet bestehende Systemdesignressourcen und das freigegebene Icon. Version aus der tatsächlichen App-Assembly, Projekt- und Releases-Link als feste HTTPS-Adressen. Kein Updateaufruf, keine Installationsfunktion, kein Netzabruf beim Öffnen des Fensters. Links öffnen erst auf Klick im Standardbrowser.
- Keine neuen externen Komponenten.

## Verifikation

Release-Build 0 Warnungen/0 Fehler. **53 Kern- und 227 WPF-/Integrationsprüfungen bestanden (280).** Vollständiger Lauf mit --self-test --test-quick-access --test-recycle-bin-open; vorhandene Windows-Anheftungen wiederhergestellt, Papierkorb nur geöffnet.

Neue Kernprüfungen: erster Treffer, a/ab/abc, längster Rückfall abc/ab/a, Groß-/Kleinschreibung, Pause, Ordnerwechsel, Umlaute/Unicodezeichen, kein Anfangstreffer und keine Steuerzeichen. Neue WPF-Prüfungen: Datei-/Ordnerauswahl rechts ohne Öffnen, echtes geroutetes TextInput, Auswahl/Fokus nach Freiflächenklick, schnelle mittlere Präfixfolge bei absichtlich verzögerter Vorschau, sichtbare Baumknoten, vier Expander-Ecken samt Drag-Ausschluss, IsExpanded-Bindung, Hilfemenü, tatsächliche Versionsangabe/URLs und lokale Anleitung. Optional --navigation-help-only führt diese neue WPF-Gruppe allein aus.

Manuelle visuelle Kontrolle mit eigenem --preview-Prozess: Hilfe rechts neben Einstellungen, aufklappbares Menü und Über-Fenster mit korrekter Version 0.6.3 und lesbaren Links im dunklen Design. Der isolierte Vorschauprozess wurde nach Kontrolle geschlossen; echte Benutzereinstellungen nicht geladen/gespeichert. Computer-Use konnte das Über-Fenster anzeigen, aber dessen getrennte Klick-Zielgeometrie nicht verlässlich zum Schließen adressieren; deshalb ausschließlich den verifizierten eigenen Vorschauprozess beendet. Automatisiertes reguläres Öffnen/Schließen beider Fenster bestand.

## GitHub-Auslieferung

Nutzer beauftragt, ZIP-Programmpakete auch als GitHub-Releases hochzuladen, insbesondere den aktuellen Stand. Repository über vorhandene Anmeldung als privat bestätigt; Sichtbarkeit unverändert. Zuvor keine Releases vorhanden.

Bereits hochgeladen und anhand Dateigröße sowie GitHub-SHA-256-Digest bestätigt: v0.3.0, v0.4.0, v0.5.0, v0.5.1, v0.6.0, v0.6.1 und v0.6.2, jeweils mit zugehörigem Quellcode-Commit. Alle als Testversion/prerelease gekennzeichnet. Historische ZIPs 0.1.0 bis 0.2.4 im Eintrag archive-before-0.3.0 gesammelt, da deren Quellcode nicht als Einzelcommit in der erhaltenen Git-Historie vorliegt. Der Archiveintrag erklärt ausdrücklich, dass seine automatisch erzeugten GitHub-Quellcodearchive keine historischen Einzelversionen darstellen.

Auslieferung von 0.6.3 erfolgt nach Commit und Paketprüfung ebenfalls als eigener Test-Release mit geprüfter ZIP. Nur Programm-ZIPs hochladen; keine Nutzerdateien, Testdaten, Arbeitsverzeichnisse, PDBs, Logs oder Einstellungen. Kein GitHub-Zugang in App oder Quellcode eingebaut. Zugang nur im Arbeitsspeicher des Release-Vorgangs über bestehende Git-Anmeldung verwendet.

---

# Vorheriger Stand 0.6.2 – Vorgemerkte Bedienungsänderungen (15.11.2026)

Alle Vormerkungen wurden vom Nutzer ausdrücklich zur Umsetzung freigegeben; die früheren Hinweise „noch nicht umsetzen“ sind damit aufgehoben. Während der Umsetzung zusätzlich beauftragt: doppelte Designauswahl aus der Kopfleiste entfernen und ausschließlich unter Einstellungen behalten.

## Umsetzung

1. EXE-Kontextmenü: „Als Administrator ausführen“ unmittelbar nach „Öffnen mit …“. Nur Reihenfolge geändert; native Adminausführung und UAC unverändert.
2. Strg + Mausrad ausschließlich im rechten Bereich: PreviewMouseWheel übernimmt bei gehaltenem Strg die Ansichtsauswahl. Größenreihenfolge Details -> Klein -> Mittelgroß -> Groß -> Extra groß; Mausrad nach oben vergrößert. Ganze und mehrere Rastschritte, akkumulierte Teilrasten und Grenzen berücksichtigen. Ohne Strg normales Scrollen. Auswahl erhalten und bestehende Ordnerpräferenz speichern. Keine Zoomaktion während Dateiaktionen/laufender Navigation.
3. Details-Scrollen: Nach Layout-/Templatewechsel tatsächlichen äußeren ScrollViewer und den der Kopfzeile ermitteln. Headeroffset an Zeilenoffset angleichen, Kopfzeilen-Viewport um vertikale Scrollleiste bereinigen. Sichtbarkeit aus tatsächlicher Spaltengesamtbreite und verfügbarem Viewport ableiten; bei passenden Spalten horizontal deaktivieren und alten Offset nullen. Bei Symbolansichten die ScrollChanged-Kopplung entfernen. Vorhandene Windows/WPF-Controls, Header und Gripper beibehalten; keine fremde ControlTemplate kopiert.
4. Tooltip auf dem ganzen Symbol-Listeneintrag statt nur Dateiname auf dem Text. Vollständiger Name, Dateigröße, Änderungsdatum; Ordner als Ordner ohne rekursive Größenberechnung. Nach Öffnen verfügbare Originalbildauflösung asynchron ergänzen. Schließen bricht wartende Anfrage ab. Designressourcen/Systemschrift und 500-ms-Anfangsverzögerung verwenden.
5. ThemePicker und „Darstellung“-Text vollständig aus der Kopfleiste entfernt, keine versteckte Ersatz-ComboBox. SettingsWindow bleibt einzige Designauswahl. Lade-/Speicher-/Testlogik greift direkt auf das bestehende Designmodell zu.

## Originalbildauflösung

Eigene Deklarationen für SHGetPropertyStoreFromParsingName/IPropertyStore und die UInt32-Eigenschaften System.Image.HorizontalSize/VerticalSize. PROPVARIANT nach Lesen freigeben. Eigene bestehende STA-Ausführung wiederverwenden; maximal zwei gleichzeitige Abrufe und begrenzter positiver Metadatencache.

Auf registrierten Cloud-Pfaden oder bei Online-/Recall-Attributen ausschließlich GPS_FASTPROPERTIESONLY | GPS_BESTEFFORT: keinen Propertyhandler laden und keine Datei-/Netzwerkinhalte zur Auflösung lesen. Fehlende Cloudwerte bleiben aus; kein Stream-/Originaldownload-Fallback. Lokal GPS_BESTEFFORT, ohne GPS_OPENSLOWITEM; Windows liest verfügbare Bildeigenschaften. Normale Dateigröße/Datum kommen bereits aus der Ordnerliste. Es wird niemals die Thumbnailauflösung als Originalauflösung ausgegeben.

## Verifikation

**Release-Build: 0 Warnungen, 0 Fehler. 41 Kern- und 206 WPF-/Integrationsprüfungen bestanden (247).** Vollständiger Lauf einschließlich nativer Schnellzugriff-/Papierkorbprüfungen. Dateiaktionen ausschließlich mit eigenen Testdaten; vorhandene Anheftungen wiederhergestellt. Kein vollständiges Sicherheitsaudit.

Gezielte Tests: EXE-Reihenfolge und fehlender Adminpunkt bei anderem Typ; Strg-Mausrad in beide Richtungen, Grenzen, Teilrasten, mehrere Schritte, Auswahlerhalt und Ordnerpräferenz; unverändertes normales Scrollen. Echte Windows-Metadaten eines selbst erzeugten 640x480-PNG und echter geöffneter Tooltip; Basisangaben/Tooltip auf allen vier Symbolansichten; Fast-Only-Cloudvertrag und Abbruch.

Layoutprüfungen ohne manuelles erstes Vergrößern: passende Spalten ohne Scrollbalken/Leerstrecke, überbreite Spalte mit Scrollbalken, reale Header-/Zeilenkoordinaten bei Offset 240 (Abweichung 1 Pixel), rechter Endanschlag mit vertikaler Scrollleiste, kleiner werdende Spalten mit Reset beider Offsets, Bereichsverkleinerung und Wechsel Symbol/Details. Zusätzlich kein ThemePicker im Hauptfenster und alle vier Designoptionen weiter im Einstellungsfenster.

Manuelle visuelle Kontrolle über Computer-Use-Skill mit isoliertem --preview-Prozess, ohne Benutzereinstellungen: aufgeräumte Kopfleiste, dunkle große Symbolansicht mit eigenem Testbild und großer Windows-Dateitypgrafik. Preview anschließend geschlossen. Test-Ordner/Test-Ordner.zip nicht verwendet. Keine neue externe Komponente und keine Änderung der Repository-Sichtbarkeit. Projektlizenz weiterhin vor öffentlicher Veröffentlichung festlegen.

Offizielle Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-shgetpropertystorefromparsingname
- https://learn.microsoft.com/en-us/windows/win32/api/propsys/ne-propsys-getpropertystoreflags
- https://learn.microsoft.com/en-us/windows/win32/properties/props-system-image-horizontalsize

---

# Vorheriger Stand 0.6.1 – Große Ordner scrollen, scharfe Dateitypsymbole (15.11.2026)

Nutzer meldet: persönlicher OneDrive-Ordner mit über 7500 Fotos, alle vier Symbolansichten werden nach wenig Scrollen leer; Details funktioniert. Zusätzlich unscharfe stark vergrößerte Dateitypsymbole bei fehlender Vorschau. Gewünscht ist die bestmögliche Windows-Darstellung.

## Ursache und Korrektur

Der alte Virtualisierungs-Test prüfte nur ContainerFromIndex und die Zahl realisierter Objekte. Ein Generatorobjekt konnte weiterhin existieren, obwohl es nicht mehr am sichtbaren Panel hing. Neuer Test mit echter TransformToAncestor-/Sichtbarkeitsprüfung reproduzierte den Fehler vor der Änderung. MeasureOverride prüft nun zusätzlich den tatsächlichen visuellen Parent und fügt auch bereits generierte, aber abgetrennte Container wieder ein.

Zweiter reproduzierter Fehler: Ein recyceltes ThumbnailIcon war bereits geladen und korrekt gebunden, zeigte aber nach Scrollen weiter das geometrische Rückfallsymbol. Loaded bzw. neue Daten konnten nach der letzten LayoutUpdated-Benachrichtigung eintreffen. Loaded und Reset planen deshalb eine erneute Sichtbarkeitsprüfung nach dem Layout (DispatcherPriority.Loaded). Die bestehenden Abbruch-/Versionsschutzmechanismen bleiben erhalten.

## Dateitypsymbole

WindowsIcons.GetAsync akzeptiert Pixelgröße; Cache trennt Dateityp und Auflösung. SHGetFileInfo mit SHGFI_USEFILEATTRIBUTES | SHGFI_SYSICONINDEX ermittelt den Typindex ausschließlich aus synthetischem Namen/Attributen. SHGetImageList/IImageList.GetIcon liefert passende 32-/48-/256-Pixel-Ressourcen, 16 Pixel bleiben für kleine Ansichten. Kein Zugriff auf Dokumente, EXE-Inhalte oder Cloud-Originale zur Iconextraktion. HICON und COM-Objekte freigeben; Systemlisten nur lesen. Bei fehlender großer Ressource normaler Windows-Iconrückfall.

ThumbnailIcon zeigt das passend aufgelöste Typsymbol bereits vor der Inhaltsminiatur und behält es bei fehlender Miniatur. Ordner erhalten ebenfalls hochaufgelöste Windows-Typicons. HighQuality-Bitmapfilter beim Skalieren. Die Windows-Ressourcen können selbst niedriger aufgelöst sein; keine erfundenen Details oder umgezeichneten fremden Icons. Geometrische eigene Rückfallsymbole bleiben skalierbar.

Eigenes app.manifest mit Common-Controls 6 entsprechend IImageList-Anforderung und unverändert asInvoker/ohne Adminanforderung. Keine zusätzliche Bibliothek oder übernommener Beispielcode.

## Prüfungen

Neue Suite mit 8000 synthetischen Bildeinträgen, die ausschließlich ein selbst erzeugtes lokales PNG wiederverwenden; keine 8000 echten Nutzerbilder, keine Cloud-Downloads. Alle vier Symbolansichten: ScrollOwner, Mausrad, 40 wiederholte Scrollschritte, Seitenwechsel, Mitte, Ende, zurück zum Anfang, tatsächlich sichtbare/korrekt gebundene Container und Bildquelle. Realisierung unter 150 Einträgen. Native 48-/256-Pixel-Dateitypsymbole, 256-Pixel-Ordnersymbol, getrennte Auflösungen und Darstellung eines nicht vorhandenen Dokuments ohne Vorschau. Die bisherigen Details-, Dateiaktions-, Schnellzugriff- und Papierkorbtests bleiben enthalten.

Release-Build ohne Warnungen/Fehler. 41 Kern- und 178 WPF-/Integrationsprüfungen bestanden (219). Vollständiger Lauf mit --self-test --test-quick-access --test-recycle-bin-open; native Anheftungen wiederhergestellt und Papierkorb nur geöffnet. Die neuen 37 Prüfungen ergänzen die 141 aus 0.6.0. Kein vollständiges Sicherheitsaudit.

Cloud-Miniaturabruf aus 0.6.0 nicht verändert; kein erneuter Cloud-Downloadtest nötig. Persönliche 7500 Fotos weder gelesen noch verändert. Nutzer soll anschließend seinen großen OneDrive-Ordner mit der neuen EXE in allen vier Symbolansichten prüfen.

Offizielle API-Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetimagelist
- https://learn.microsoft.com/en-us/windows/win32/api/commoncontrols/nf-commoncontrols-iimagelist-geticon

---


Vorgemerkt, noch nicht freigegeben: Bei .exe-Dateien „Als Administrator ausführen“ im Kontextmenü direkt unter „Öffnen mit …“ setzen. Nutzer wünscht aktuell ausschließlich Vormerken; keine Umsetzung/Version dafür starten.

# Vorheriger Stand 0.6.0 – Ansichten, Einstellungen und Fenstergrößen (15.11.2026)

Der Nutzer hat die gesamte 0.6.0 ausdrücklich freigegeben. Frühere Warteschranken sind aufgehoben.

## Umsetzung

Fünf Ansichten rechts: Extra große, Große, Mittelgroße, Kleine Symbole, Details. Die drei größeren verwenden verfügbare Inhaltsminiaturen; Kleine/Details Dateitypsymbole. Einstellungen enthalten globale Ansicht, Sortierung/Richtung, Design und zwei Sitzungsschalter für Hidden/System. Änderungen im Hauptfenster werden für den rechts angezeigten Ordner gespeichert. Ordner zurücksetzen entfernt nur dessen Abweichungen.

SettingsStore schreibt atomar in die vorhandene lokale Benutzerkonfiguration; nullable FolderPreferences enthalten nur Ordnerabweichungen. Keine Dateien in besuchten Ordnern. Alle drei Bereichsbreiten werden als proportionale Gewichte zusammen mit Fenstergröße, Maximierung und normalen RestoreBounds gespeichert. Standard ohne gespeicherte Breiten 1:1:2, Migration älterer Zwei-Breiten-Einstellungen. Hidden/System nicht serialisieren, bei jedem Start ausblenden; Baum, Listen und Zählung berücksichtigen die Schalter. Versionsschutz gegen überholte Baum-Ergebnisse.

Vorhandener WPF-ListView mit GridView für Details bleibt erhalten, einschließlich Kontextmenüs, Drag-and-drop und Design. Eigener virtualisierender Symbol-Panel realisiert sichtbare Zeilen mit Puffer. IExplorerBrowser würde die bisherige WPF-Interaktion/Design/Navigationskopplung ersetzen und wurde deshalb hier nicht eingeführt; native Bilddienste werden direkt verwendet.

## Miniaturen und Cloud

Eigene COM-Deklarationen für IShellItemImageFactory, IInitializeWithItem und IThumbnailProvider; keine zusätzlichen Pakete oder übernommenen Quelltexte. Erst Dateitypsymbol, danach Miniatur. DPI-bezogene Größen, gefrorene WPF-Bitmaps, Freigabe von HBITMAP/DC/COM, maximal zwei parallele native Abrufe und 64 positive Cacheeinträge. Abbruch/Versionsschutz bei Navigation und Recycling; nur sichtbare Einträge fordern Bilder an.

Windows-Cache via THUMBNAILONLY | INCACHEONLY. Lokale Dateien über vorhandene Windows-Anbieter. Online-/Recall-Dateien ausschließlich über den registrierten Cloud-Thumbnailanbieter aus SyncRootManager und IInitializeWithItem; kein Öffnen des Originals als Datei/Stream und kein Voll-Download-Fallback. E_PENDING/WTS_EXTRACTIONPENDING mit lebendem Anbieter auf gepumptem Hintergrund-STA abwarten. OneDrive publiziert die Antwort hier im gemeinsamen Windows-Cache; während des Wartens erneut abfragen. Ohne Antwort bleibt das Icon.

PDF/Office/Video verwenden die vom installierten Anbieter gewählte Miniatur (üblicherweise erste Seite/Bild), keine Garantie für alle Formate. Business-/SharePoint-Konfigurationen nicht einzeln vollständig geprüft.

## Verifikation

Release-Build 0 Warnungen/0 Fehler. **41 Kern- und 141 WPF-/Integrationsprüfungen bestanden (182)**. Vollständiger Fensterlauf mit --self-test --test-quick-access --test-recycle-bin-open. Enthalten: fünf Ansichten/Auswahlerhalt, globale Vorgaben/Ordnerabweichungen/Reset, Einstellungen-Roundtrip, normale/maximierte Fenstergröße, drei Bereichsgewichte, Standard 25/25/50, Legacy-Migration/fehlende Breiten/beschädigtes JSON, echte lokale PNG-Miniatur, Abbruch, 1000 Einträge mit begrenzter Realisierung/ScrollIntoView bis zum Ende, Freiflächenklick und Sitzungssichtbarkeit.

Separater gezielter Ansichtslauf --self-test --appearance-only --test-cloud-thumbnails: 32 Prüfungen erfolgreich, davon vier echte Cloud-Nachweise. Eigene OneDrive-JPEG-Testkopie vor/nach Abruf online-only; Miniatur über registrierten Anbieter/Windows-Cache; lokales Testoriginal erhalten. Dieser Lauf erfolgte vor Ergänzung einer weiteren Prüfung fehlender Bereichsbreiten; übrige Prüfungen überschneiden sich mit dem vollen Lauf.

Optionaler Cloudtest benötigt PATHWISE_CLOUD_TEST_COPY mit eigener vorbereiteter Online-Kopie sample.jpg im OneDriveConsumer-Unterordner Pathwise-Thumbnail-Test-<32-stellige GUID ohne Bindestriche>. Der Test löscht anschließend ausschließlich diese Kopie und ihren leeren Testordner. Ohne Vorbereitung nicht aktivieren. Keine Cloud-Dehydrierungs-/Setup-Schnittstellen im Programm.

Manuelle visuelle Prüfung mit --preview und synthetischen Bildern: große Symbolansicht mit Fotominiaturen und Einstellungenfenster im dunklen Design. Preview lädt/speichert keine Benutzereinstellungen. Details-Kopfzeile zusätzlich ausdrücklich an vorhandenen dynamischen Headerstil gebunden; Spaltenbreitentests bestanden.

Dateiaktionen ausschließlich an eigenen Testdaten/Kopien. Native Schnellzugriff-Anheftungen auf vorherigen Bestand zurückgesetzt; Papierkorb nur geöffnet. Test-Ordner/Test-Ordner.zip weder gelesen noch übernommen. Keine neue externe Komponente. Projektlizenz vor öffentlicher Veröffentlichung weiterhin offen; kein vollständiges Sicherheitsaudit.

Durch Nutzer prüfen: alle Ansichten, globale Vorgaben gegenüber Ordnerabweichungen, Fenster/Bereichsbreiten nach Wiederöffnen normal/maximiert und eigene Cloud-Dateitypen.

Offizielle Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellitemimagefactory-getimage
- https://learn.microsoft.com/en-us/windows/win32/api/thumbcache/nn-thumbcache-ithumbnailprovider
- https://learn.microsoft.com/en-us/windows/win32/api/propsys/nn-propsys-iinitializewithitem

---

# Vorheriger Stand 0.5.1 – Papierkorb-Korrektur (15.11.2026)

Nutzer meldet: Beim Ansetzen einer Ziehaktion auf den Papierkorb öffnet bereits der native Papierkorb; Umordnen dadurch nicht möglich. Beschlossene Umsetzung anhand der vom Nutzer genannten Alternativen: Öffnen erst per Doppelklick. Ein einfacher Klick markiert den Eintrag, Drag-and-drop ordnet ihn wie andere Hauptquellen um, Loslassen öffnet kein Fenster. Enter und Kontextmenü-Öffnen bleiben erhalten.

Ursache waren der Öffnungsaufruf in Location_Selected und der besondere MouseDown-Zweig für einen bereits markierten Papierkorb, der canStartDrag ausschaltete. Beide Öffnungspfade entfernt. MouseDoubleClick öffnet nur beim linken Mausknopf am Papierkorb-Eintrag und nicht während eines laufenden Drags. Frühere Unterdrückungsvariable für Rechtsklick ist nicht mehr nötig. Tooltip/Status erklären die Bedienung. Ansicht und Navigation bleiben erhalten.

Verifikation: Release-Build 0 Warnungen/0 Fehler. 35 Kern- und 108 WPF-/Integrationsprüfungen erfolgreich (143), Lauf mit --self-test --test-recycle-bin-open. Neue Regressionen prüfen ausbleibendes Öffnen bei Auswahl und MouseDown, aktiven Quell-Dragkandidaten bei bereits ausgewähltem Papierkorb, Umordnen ohne Öffnen, MouseUp ohne Öffnen, Doppelklick, wiederholtes Öffnen, Enter und Kontextmenü. Test-Quellenreihenfolge danach wiederhergestellt. Native Papierkorböffnung erneut erfolgreich. Keine Papierkorbeinträge verändert und kein Papierkorb geleert. Physische Mausführung beim Ziehen soll der Nutzer noch bestätigen. Die separaten realen Schnellzugriff-Pin-/Unpin-Tests von 0.5.0 wurden nicht wiederholt; deren UI-Regressionen sind im Testlauf enthalten.

Lokales Nutzer-Testarchiv zusätzlich in .gitignore ausgeschlossen; weder geöffnet noch verändert oder in Auslieferung/Commit übernommen.

Diese Version gehört zur freigegebenen 0.5.x-Etappe. **0.6.0 nicht beginnen, bis der Nutzer die aktuelle Version getestet und die Fortsetzung ausdrücklich freigegeben hat.**

---

# Vorheriger Stand 0.5.0 – Gemeinsamer Windows-Schnellzugriff (15.11.2026)

Nutzer hat Papierkorb 0.4.0 erfolgreich getestet und 0.5.0 freigegeben. Ausschließlich Schnellzugriff implementiert. **0.6.0 bleibt bis zum Nutzertest von 0.5.0 und ausdrücklicher Fortsetzungsfreigabe zurückgestellt.**

WindowsQuickAccess liest den Shell-Namespace 679F85CB-0220-4080-B29B-5540CC05AAB6 via Shell.Application. System.Home.IsPinned trennt echte Anheftungen von häufig/zuletzt verwendeten Einträgen. Nur Ordner mit vollständigem Dateisystempfad und ohne doppelte Pfade übernehmen; nicht auf Erreichbarkeit aller Orte prüfen. Keine Dokumentinhalte laden. Alle COM-Objekte bleiben auf dem jeweiligen STA und werden freigegeben; Zugriffe per Semaphore serialisieren.

Anheften/Lösen verwendet die auf diesem Windows-11-Zielsystem geprüften Shell-Verben pintohome und unpinfromhome. Lösen erfolgt am Eintrag des Schnellzugriff-Namespace. Die Änderung wird durch erneutes Lesen des tatsächlichen Windows-Anheftungsstatus bestätigt (maximal zehn Sekunden warten). Bereits gewünschter Zustand ist eine wirkungslose Aktion. Keine direkte Bearbeitung von Registry, AutomaticDestinations oder Jump Lists. Keine neuen Pakete oder fremden Quelltexte.

Diese spezifischen Namespace-/Property-/Verb-Bezeichner sind keine zugesicherte versionsübergreifende Verwaltungs-API. Vorhandene allgemeine COM-/Shell-Funktionen sind dokumentiert; die konkrete Kombination wurde auf dem Nutzerrechner geprüft. Bei fehlender Unterstützung oder Fehlern Statusmeldung statt separater PathWise-Ersatzliste. Virtuelle Orte ohne Dateisystempfad werden ausgelassen.

Oberfläche: Schnellzugriff statt bisheriger Favoriten als Root, Startansicht und Toolbarbutton. Bisherige hardcodierte Benutzerordner-Favoriten entfernt; bekannte Benutzerordner bleiben unter Dieser PC. Einzelne ausgewählte Ordner in Links/Mitte/Rechts erhalten Anheften/Lösen im Kontextmenü. Interne @favorites-/favorites-Schlüssel zur Kompatibilität bestehender Navigations-/Quellenreihenfolge beibehalten. Keine private Anheftungsliste in Einstellungen speichern.

Abgleich beim Wiederaktivieren, F5 und alle fünf Sekunden während aktivem Fenster; inaktive Fenster werden nicht ständig abgefragt. Shell-Lesen blockiert nicht den UI-Thread. Alte Snapshots per Versionsnummer verwerfen; verzögerte Root-Navigation darf eine neuere Ordnernavigation nicht ersetzen. Neue Daten im Baum abgleichen und vorhandene Knoten/Expansion erhalten. Schnellzugriff-Listen bei laufender Navigation nicht neu aufbauen; nötigen Abgleich bis zur nächsten Gelegenheit vormerken. Lese-/Aktionsfehler erhalten den vorherigen Bestand und erfinden keinen Erfolg.

Verifikation: Release-Build 0 Warnungen/0 Fehler. 35 Kern- und 109 Fenster-/Integrationsprüfungen bestanden (144). Voller Lauf mit --self-test --test-quick-access --test-recycle-bin-open. Neue Prüfungen: leere echte Anheftungen ohne Ersatzliste; beide Listen und Baum; Reihenfolge/Expansion; Kontextbefehle; Ordnerinhalt/Navigation erhalten; externe Abgleichänderungen; Fehlerzustände; verspätete Snapshots und Navigationsabsichten. Native Tests heften nur einen neu angelegten Testordner an, prüfen Windows -> PathWise und PathWise -> Windows, lösen ihn wieder und vergleichen den vorherigen Windows-Anheftungsbestand. Vorhandene Nutzeranheftungen und Test-Ordner unverändert. Papierkorb nur geöffnet, nicht geleert.

Noch durch Nutzer prüfen: Kontextmenüs in der praktischen Bedienung, Anheften/Lösen im Windows Explorer bei laufendem PathWise, Aktualisierung beim Fensterwechsel/F5 sowie persönliche Cloud-/Netzwerk-Anheftungen. Keine Miniaturen oder neuen Ansichten in dieser Version.

Offizielle Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/shell/folderitem-invokeverb
- https://learn.microsoft.com/en-us/windows/win32/shell/folderitem2-extendedproperty
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows

---

# Vorheriger Stand 0.4.0 – Windows-Papierkorb (15.11.2026)

Umgesetzt ausschließlich die erste, vom Nutzer vorgezogene Etappe: eigener Papierkorb-Eintrag links mit Windows-Namespace-Icon, Öffnen des nativen Papierkorbfensters. ShellActions löst FOLDERID_RecycleBinFolder über SHGetKnownFolderIDList für den aktuellen Benutzer auf und startet ausschließlich das Verb „open“ via ShellExecuteEx/SEE_MASK_IDLIST. PIDL im finally per ILFree freigeben. Eigener STA-Thread hält Windows-Aufrufe von der WPF-Oberfläche fern. Keine neue Bibliothek.

Auswahl öffnet das Windows-Fenster und stellt die vorherige Baum-Markierung ohne neue Navigation wieder her. Mitte/rechts bleiben erhalten. Rechtsklick öffnet den Papierkorb nicht, sondern bietet ausschließlich „Öffnen“. Enter und erneute Aktivierung funktionieren ebenfalls. Startfehler werden als Statusmeldung behandelt. Der virtuelle Tag @recyclebin ist kein Dateisystempfad: keine Unterordnerenumeration, keine normalen Dateiaktionen, keine eingehenden Dateidrops. Papierkorbinhalte werden nicht durch eigenen Code gelesen, geleert oder wiederhergestellt.

Verifikation: Release-Build 0 Warnungen/0 Fehler. 35 Kern- und 91 WPF-/Integrationsprüfungen bestanden (126). Neue Prüfungen umfassen Symbol, unabhängige Quelle, wiederholtes Aktivieren, erhaltene Ansichten/Navigation, Kontextmenü, Ausschluss von Dateiaktionen und Fehlerbehandlung. Mit --self-test --test-recycle-bin-open wurde zusätzlich der echte Windows-Aufruf ausgeführt und von Windows erfolgreich angenommen. Ohne diesen Zusatzschalter startet der Selbsttest kein echtes Papierkorbfenster. Native Darstellung und Bedienung werden nun vom Nutzer getestet. Kein Papierkorb geleert und keine vorhandenen Papierkorbeinträge verändert. Sonstige Dateiaktionstests nutzen ausschließlich eigene Testdaten.

Verbindliche Reihenfolge:
1. 0.4.0 Papierkorb – umgesetzt, Nutzertest ausstehend.
2. 0.5.0 gemeinsamer Windows-Schnellzugriff – nicht begonnen.
3. 0.6.0 Einstellungen, fünf Windows-Ansichten, Ordnerabweichungen und Miniaturen – nicht begonnen.

Nutzeranweisung: Mit 0.5.0 und 0.6.0 warten, bis der Nutzer den Papierkorb getestet und die Fortsetzung freigegeben hat. Die nachstehenden Planungsnotizen bleiben Anforderungen für spätere Etappen und sind kein Auftrag, diese jetzt zu implementieren.

Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shlobj_core/nf-shlobj_core-shgetknownfolderidlist
- https://learn.microsoft.com/en-us/windows/win32/api/shellapi/ns-shellapi-shellexecuteinfow

---

# Vorheriger Stand 0.3.0 – 15.11.2026

Die sechs freigegebenen Anpassungen sind implementiert. Frühere Vormerkungen weiter unten beschreiben die Entstehung und sind mit diesem Stand erledigt.

1. Windows-Design: WPF-Fluent ThemeMode.System, explizite Light/Dark-Overrides, Kontrast über SystemColors. Dynamische SystemFonts für Familie/Größe. UserPreferenceChanged und SystemParameters.StaticPropertyChanged werden auf dem UI-Dispatcher verarbeitet; Ereignisse beim Schließen abmelden. Die dokumentierte .NET-10-Fluent-API trägt derzeit WPF0001; Unterdrückung nur an den betroffenen Stellen. Eigene Zeilentemplates explizit zuweisen, damit Fluent die kompakte Darstellung nicht ersetzt.
2. Laden: bisherige Zeilen bleiben sichtbar; kein IsEnabled=false mit abweichenden Disabled-Farben. Veraltete Ergebnisse weiterhin per Abbruch/Versionsnummer abgesichert. Während des Ladens keine Dateioperationen auf alten Einträgen.
3. Cloudicons: registrierte Namespace-CLSIDs/TargetFolderPath/DefaultIcon und SyncRootManager/UserSyncRoots/IconResource ausschließlich lesen. Genauesten passenden Stamm verwenden. SHDefExtractIcon mit eingefrorenem BitmapSource, HICONs freigeben; bei fehlender Registrierung Rückfall auf Windows-Ordnersymbol. Keine kopierten Windows-/Office-Grafiken und keine neuen Abhängigkeiten.
4. Links ScrollViewer.HorizontalScrollBarVisibility=Disabled, begrenztes Grid mit Icon und CharacterEllipsis-Beschriftung. Unterbäume behalten Einrückung und Expander.
5. Rechts freier Klick hebt Auswahl ohne Navigation auf. Header, Gripper und Scrollbars ausgenommen. Test löst ein Mausereignis aus und prüft Auswahl, Ort und Status.
6. Freigegebenes unbeschriftetes Logo v3 in Assets, PNG für Oberfläche/Fenster und ICO mit mehreren Größen für EXE. Beschriftetes Logo nicht verwendet.

Erstellt mit OpenAI Codex (GPT-6). Exakte Modellvariante/Build-ID nicht verlässlich verfügbar; keine erfundene Versionsnummer. Programmversion ist davon getrennt 0.3.0.

Prüfung: Release-Build 0 Warnungen/0 Fehler. 35 Kern- und 82 WPF-/Integrationsprüfungen erfolgreich (117). Dazu künstlich verzögerte Navigation/Vorschau, Fluent Light/Dark, explizite Overrides bei Systembenachrichtigung, Systemschrift, längster Cloud-Stamm mit Pfadgrenzenschutz, echter Blankflächen-Klick, gemessene Textkürzung und eingebettetes Logo. Dateiaktionen nur mit eigenen Testdaten, Löschung an zuvor erzeugter Kopie. Nutzer-Test-Ordner unverändert und in .gitignore ausgeschlossen.

Praktisch noch am Zielsystem prüfen: laufender echter Windows-Personalisierungswechsel, Erkennbarkeit des kleinen Logos und konkrete Business-/SharePoint-Symbole. Tests simulieren keinen echten OS-Personalisierungswechsel und keinen angemeldeten Cloudprovider. Keine Aussage über ein vollständiges Security-Audit.

GitHub-Abgleich 15.11.2026 abgeschlossen: Quellcode-Commit 44c3f988c69eeb3eb3a1e675bee958a3d640f041 auf origin/main hochgeladen und per ls-remote bestätigt. README und Repository-Kurzbeschreibung enthalten „Erstellt mit OpenAI Codex (GPT-6)“. Repository bleibt privat; kein Release und keine Sichtbarkeitsänderung. Die Projektlizenz ist weiterhin vor öffentlicher Veröffentlichung auszuwählen.

---

# Projektstand – 15. November 2026

## Ergebnis

Erster WPF-Navigationsprototyp, Version 0.1.0. Keine Dateioperationen zum Löschen oder Verändern implementiert.

## Umsetzung

Pathwise.Core enthält die Metadatenauflistung und Navigationshistorie. Pathwise.App enthält Fenster, Ereignisbehandlung, Speicherortermittlung und Darstellungseinstellungen. Pathwise.Checks ist ein eigenständig ausführbares Prüfprogramm ohne externe Testbibliotheken.

Zugriff auf Dateien erfolgt für die Listen über Metadaten, nicht über das Lesen der Inhalte. Erst ein ausdrückliches Öffnen einer Datei startet deren zugeordnetes Programm. Die Auswahl eines Ordners lädt nur eine Verzeichnisebene, nicht dessen vollständigen Baum.

## Validierung

- Release-Build: erfolgreich ohne Warnungen oder Fehler.
- 12 Prüfungen mit synthetischen Testdaten: Favoritenstart der Historie; Zurück/Vorwärts; Verzweigung; gleiche Pfade; Ordnersortierung; Dateiendungen; Größenmetadaten; Ausschluss versteckter und Systemdateien; Abbruch; nicht vorhandene Ordner.
- 13 Prüfungen am tatsächlich gestarteten WPF-Fenster: Favoritenstart; Aufteilung Mitte/rechts; Auswahl nur rechts; Ordnerwechsel; Zurück/Vorwärts; nicht vorhandener Pfad; vier Designoptionen; Rückkehr zu Favoriten.
- Zusätzlicher Fensterstarttest erfolgreich.
- Der Nutzer hat Test-Ordner bereitgestellt. Er wird nur lesend für Metadatentests verwendet; seine Originaldateien werden nicht verändert oder ausgeführt. Löschtests künftig ausschließlich mit zuvor erstellten Kopien. Dieser Ordner ist in .gitignore ausgeschlossen und wird nicht ausgeliefert.
- Keine visuelle oder interaktive Bedienprüfung abgeschlossen: Die Fernbedienung des Fensters wurde nicht freigegeben. Eine manuelle Prüfung auf dem Zielsystem bleibt erforderlich.
- OneDrive-/SharePoint-Ermittlung, Netzlaufwerke, Designs bei unterschiedlichen Windows-Kontrasteinstellungen und Tastatur-/Screenreader-Bedienung benötigen weitere praktische Tests.

## Übernahme ins Repository

Der Prototyp wurde wegen fehlendem Schreibzugriff auf den Projektordner in einem separaten freigegebenen Arbeitsbereich erstellt. Im ursprünglichen Repository wurden während dieser Umsetzung keine Dateien geändert und keine Commits oder Uploads ausgeführt.

Das Quellcodearchiv enthält nur Projektdateien, keine .git-Daten, Build-Zwischenstände, Benutzereinstellungen, Zugangsdaten oder Nutzer-Testdateien. Seinen Inhalt bei Übernahme in den bestehenden Projektordner entpacken und die Änderungen vor dem Commit in GitHub Desktop prüfen. Das vorhandene .git-Verzeichnis und Test-Ordner bleiben erhalten.

## Nächste Schritte

1. Navigation manuell ausprobieren und gegebenenfalls korrigieren.
2. Quellcode in das bestehende Repository übernehmen und Entwicklungsschritt speichern.
3. Lizenz festlegen, bevor das Projekt öffentlich wird.
4. Sichere Dateiaktionen mit Kopien der Testdaten ergänzen.

## Korrektur 0.1.1 – blockierender Start

Nutzerbericht: Fenster bleibt beim Start weiß und reagiert nicht.

Mögliche Ursache im Code: Vor dem ersten Rendern wurden bekannte Ordner und Cloud-Orte synchron auf Existenz geprüft sowie IsReady/VolumeLabel sämtlicher Laufwerke abgefragt. Besonders getrennte Netzlaufwerke können dabei lange blockieren. Die konkrete Ursache auf dem Nutzerrechner wurde nicht durch eine Laufzeitaufzeichnung bestätigt.

Korrektur: Zuerst Fenster rendern, Speicherortermittlung anschließend im Hintergrund. Bekannte Ordner werden ohne Erreichbarkeitsprüfung ermittelt. Beim Start keine Abfrage von Laufwerksbereitschaft oder VolumeLabel. Erreichbarkeit wird erst bei tatsächlichem Öffnen des Ortes geprüft, im Hintergrund. Fehlende Favoriten können deshalb als Einträge erscheinen und bei Auswahl einen Fehler melden.

Zusätzlich werden unbehandelte Fehler verständlich angezeigt und soweit möglich lokal unter LocalApplicationData/PathwiseExplorer/startup-error.log dokumentiert. Keine Übertragung des Berichts.

Validierung: Release-Build ohne Warnungen/Fehler. Alle 14 Fensterprüfungen bestanden, einschließlich neuer Prüfung mit absichtlich zurückgehaltener Speicherortermittlung: Oberfläche und Navigation bleiben nutzbar. Eine Bestätigung durch erneuten manuellen Start auf dem Nutzerrechner steht aus.

## Korrektur 0.1.2 – Absturz beim Aufklappen des Baums

Vom Nutzer bereitgestellter Fehlerbericht bestätigt InvalidOperationException in Node_Expanded: Im Task.Run-Delegaten wurde node.Tag gelesen, eine WPF-DependencyProperty des UI-Threads.

Korrektur: Pfadstring auf dem UI-Thread erfassen, nur diesen String in die Hintergrundauflistung geben. Baumänderungen erfolgen nach await wieder auf dem UI-Thread. Paralleles mehrfaches Laden desselben Knotens wird verhindert. Nicht erreichbare Speicherorte sowie lokale InvalidOperationExceptions beim Laden werden am Baumknoten behandelt; die Anwendung bleibt geöffnet. Unerwartete InvalidOperationExceptions werden zusätzlich lokal protokolliert.

Validierung: Release-Build ohne Warnungen/Fehler. Alle 19 Fensterprüfungen bestanden. Fünf zusätzliche Prüfungen lösen die echte Expanded-Ereignisbehandlung aus: Testwurzel, Unterebene, Zuklappen/Wiederaufklappen, fehlender Ordner ohne Programmende sowie tatsächliches Systemlaufwerk (nur Metadaten lesen). Die bisherigen Fensterprüfungen bleiben bestanden. Persönliche Testdateien wurden nicht verändert.

## Version 0.2.0 – Dateiaktionen, Sortierung und Ergänzungen

Umgesetzt: Favoriten-Button hebt nur die linke Auswahl auf; erneute Auswahl des vorherigen Knotens funktioniert. Mitte enthält immer zuerst den virtuellen Parent-Eintrag „..“; Doppelklick/Enter navigiert hinauf. Kontextmenüs und Schnellaktionen, Kopieren/Ausschneiden/Einfügen mit Windows-Dateizwischenablage, native Dateiaktionen und Dialoge, neue Ordner, Umbenennen, normales und endgültiges Löschen, eigene sichere ZIP-Erstellung, echte Shell-Verknüpfungen, Eigenschaften, Öffnen mit sowie explizites runas für EXE-Dateien. Sortierung rechts nach Name, Typ, numerischer Größe und Erstellungs-/Änderungszeit in beiden Richtungen. Sortierauswahl wird gespeichert.

Drag-and-drop: CF_HDROP-Dateisystempfade, drei Bereiche als Ziele; Dateien und Ordner als Quellen. Strg/Shift/Alt/Ctrl+Shift werden laufend ausgewertet und Cursoraktion angepasst. Ohne Modifier Standard über Laufwerks-/Freigabewurzel. Beim Drop bleibt der OLE-Aufruf bis zum Abschluss der nativen Operation offen; Dispatcher-Pump hält die Oberfläche währenddessen bedienbar. Für bereits nativ durchgeführte Moves werden Performed DropEffect=None und Logical Performed DropEffect=Move an die Quelle gemeldet, damit sie nicht nochmals löscht. Externe Programme müssen diese Shell-Formate unterstützen. Keine virtuellen Anhänge ohne Dateipfad.

Dateisicherheit: Native IFileOperation läuft auf einem eigenen STA-Thread. Keine stillen Überschreibflags im normalen Betrieb. Papierkorb und Warnung bei endgültigem Fallback sind gesetzt; Shift+Delete ist eine getrennte explizit bestätigte Aktion. Laufende Dateiaktionen verhindern versehentliches Schließen. Die zentrale Validierung sperrt ganze Laufwerks-/Freigabewurzeln und Kopieren/Verschieben eines Ordners in sich selbst. ZIP und LNK werden zunächst unter eindeutigem temporären Namen erzeugt und anschließend ohne Überschreiben an den Zielnamen verschoben. ZIP-Rekursion folgt keinen Verzeichnis-Reparsepoints. Tests mit stillen Shell-Flags verwenden ausschließlich eigens erzeugte, kollisionsfreie Daten.

Validierung des finalen Builds: 0 Warnungen, 0 Fehler. 27 Kernprüfungen und 41 WPF-/Integrationsprüfungen bestanden (68 insgesamt). Dazu gehören echte Windows-Kopier-/Verschiebe-/Umbenennungs-/Neuanlageaktionen, Verknüpfungsziel, ZIP-Inhalt und endgültiges Löschen einer zuvor erzeugten Kopie. Das Original wurde auf unveränderten Inhalt geprüft. Der Laufwerkswurzel-Schutz wurde ausschließlich durch die reine Validierungsfunktion getestet, ohne eine Dateioperation auf der Wurzel anzufordern. Test-Ordner des Nutzers blieb unberührt.

Noch manuell zu prüfen: tatsächliche Maus-Drag-and-drop-Sequenzen und Modifierwechsel mit externem Explorer, Abbruch und Konfliktdialoge, Papierkorb und dessen Fallback, Eigenschaften/Öffnen-mit-Dialoge und UAC. Kein vollständiges Security-Audit. Automatische Laufwerkswahl erkennt keine abweichenden Volumes hinter Mountpoints oder unterschiedliche Namen für denselben Speicherort. In solchen Fällen können Modifier die Aktion explizit bestimmen.

Historischer Stand: Bis 0.2.4 lagen die Dateien wegen fehlendem Schreibzugriff getrennt vom GitHub-Arbeitsordner. Für 0.3.0 wurden die Quellen in den tatsächlichen Repository-Arbeitsordner übernommen. Ein lokaler Commit ist von einem Upload zu unterscheiden.

## Version 0.2.1 – Auswahl, gleiches Ziel und Windows-Symbole

Nutzerberichte: Nach Drag-and-drop verlor die Mitte ihre Auswahl und rechts erschien der übergeordnete Inhalt. Ursache war eine doppelte, asynchron konkurrierende Aktualisierung nach internem Drop sowie das Zusammenklappen von Baumknoten beim Invalidieren. Korrektur: Auswahl und rechten Ort explizit erfassen und nach der Aktualisierung wiederherstellen; rechtes Laden ist jetzt direkt awaitbar. Interne Drops lösen keine zweite Quellaktualisierung mehr aus. Baumänderungen gleichen vorhandene Knoten ab und erhalten die aufgeklappten Knoten, statt sie pauschal zusammenzuklappen. Auswahlereignisse während rein interner Anpassungen werden unterdrückt.

Verschieben auf denselben Elternpfad wird beim Ermitteln der Dropaktion als None behandelt und zusätzlich zentral vor der nativen Dateioperation herausgefiltert. Kopieren in denselben Ordner erhält pro Datei einen expliziten freien Namen mit numerischem Suffix vor der Dateiendung. Bereits vorhandene Dateien und im selben Auftrag reservierte Namen werden berücksichtigt. Zwischenzeitlich konkurrierende Fremdänderungen unterliegen weiterhin dem nativen Windows-Konfliktdialog; keine stillen Überschreibflags im normalen Betrieb. Verschiedene Aliaspfade für denselben physischen Ordner werden noch nicht über Datei-IDs vereinheitlicht.

Nach Doppelklick/Enter auf „..“ (auch Aufwärtsbutton/Alt+Oben) wird nach dem Laden des Elternordners der verlassene Ordner in der Mitte markiert und rechts entsprechend angezeigt.

Windows-Symbole: neue ShellIcon-Komponente lädt die lokal registrierten Ordner-/Dateitypsymbole asynchron mit SHGetFileInfo und SHGFI_USEFILEATTRIBUTES. Die Abfrage öffnet keine konkreten Nutzerdateien und startet keine Programme. HICON-Ressourcen werden mit DestroyIcon freigegeben; eingefrorene WPF-Bilder werden pro Erweiterung zwischengespeichert (Cache begrenzt). Keine extrahierten Grafikdateien oder neuen Bibliotheken werden ausgeliefert. Dateitypsymbole sind keine individuellen eingebetteten EXE-, Linkziel- oder benutzerdefinierten Ordnersymbole.

Validierung: finaler Release-Build ohne Warnungen oder Fehler. 29 Kernprüfungen und 50 Fenster-/Integrationsprüfungen bestanden, insgesamt 79. Neue Prüfungen betreffen wirkungslose Eigenordner-Moves, zwei nummerierte Kopien bei erhaltenem Original, Parent-Markierung, wiederholte Ansichtserneuerung, tatsächliches Verschieben einer Testkopie über die UI-Transferpipeline bei erhaltener Mittelmarkierung/rechtem Inhalt/aufgeklapptem Baum und native Iconabfrage samt Cache. Ausschließlich eigens erzeugte Daten wurden verändert.

Offene praktische Prüfung: echte Mausabfolge auf dem Nutzerrechner sowie externe Shell-Quellen/Ziele. Keine allgemeine Lizenzfreigabe zur Weiterverteilung fremder Icons behauptet; die App zeigt die lokale Shell-Ausgabe über die dokumentierte Schnittstelle an.

Ergänzung derselben Version nach weiterer Nutzeranweisung: Ein Klick in den freien Bereich der mittleren Liste entfernt ihre Auswahl und lädt rechts den aktuellen Navigationsort. Klicks auf ScrollBar/Thumb werden ausdrücklich nicht abgefangen. Der rechte Ladepfad ist versioniert, sodass ältere Vorschauergebnisse das Zurücksetzen nicht überschreiben. Zusätzliche WPF-Prüfung bestanden. Abschließender Stand: Release-Build ohne Warnungen/Fehler, 29 Kernprüfungen und 51 WPF-/Integrationsprüfungen, insgesamt 80 bestanden.
Die abschließende Fassung dieses Stands wird als Version 0.2.2 ausgeliefert; Funktionsumfang und Prüfergebnisse entsprechen dem oben beschriebenen abschließenden Stand.

## Version 0.2.3 – einheitliche Rückmeldung, Status und Ordnerzählung

Nutzerpräferenz: Einzelklick auf .. soll keine neue Auswahl setzen und keinen anderen rechten Inhalt anzeigen. Der Preview-Maushandler unterdrückt die normale Listenauswahl für diesen Eintrag; Doppelklick navigiert einmal nach oben. Die separate Doppelklickbehandlung ignoriert .., damit keine doppelte Navigation entsteht. Enter bleibt für die Tastaturnavigation verfügbar. Die bestehende Regel zum Markieren des verlassenen Ordners nach dem Hochgehen bleibt erhalten.

Die drei Bereiche verwenden eigene aufeinander abgestimmte Zeilenvorlagen mit denselben Ressourcen für Hover, Auswahl und Tastaturfokus. Baumvorlage erhält Expander, Hierarchie und PART_Header; Listenvorlage unterscheidet normale Ordnerzeilen und GridView-Detailzeilen. Die bestehende transparente Rückmeldung richtet sich nun nach denselben Farben, auch ohne Tastaturfokus.

Statuszusammenfassung ist von Betriebs-/Fehlermeldungen getrennt: Ordner-/Dateianzahl und Summe der direkt angezeigten Dateigrössen sind immer sichtbar. Bei ausgewählten Dateien zusätzlich Anzahl und Summe der gewählten Dateigrössen; ausgewählte Ordner werden separat gezählt. Die Summe verwendet Dezimalarithmetik, um ein Überlaufen bei vielen grossen Dateien zu vermeiden.

Die Hoverzählung startet nach 1000 ms auf einer normalen Mittelzeile, zeigt zunächst Wird ermittelt und aktualisiert den Tooltip mit rekursiver Anzahl. Abbruch bei Wegbewegen, Navigation, Mausklick und Schliessen. Höchstens zwei Hintergrundzählungen gleichzeitig; 15 Sekunden kooperatives Budget. Es werden ausschliesslich Metadaten gelesen, keine Größen oder Inhalte für diese Zählung. Versteckte und Systemdateien bleiben ausgeschlossen. Junctions, Symlinks und andere Verzeichnis-Reparsepoints (darunter manche Cloud-Verzeichnisse) werden nicht verfolgt und das Ergebnis wird als mindestens/unvollständig bezeichnet. Ein blockierender nativer Netzwerk-Leseaufruf kann nicht hart unterbrochen werden; Oberfläche bleibt davon unabhängig.

Validierung: 35 Kernprüfungen und 55 Fenster-/Integrationsprüfungen bestanden, insgesamt 90. Neue Tests prüfen rekursive Zählung und Ausschlüsse, Abbruch/Budget/unvollständige Orte, Gesamt-/Auswahlgrössen, wirkungslose einfache Parent-Aktivierung, Statusaktualisierung bei Auswahl und die tatsächlich generierten mittleren bzw. rechten Zeilentemplates. Release-Build ohne Warnungen/Fehler. Eine manuelle Prüfung der Mausoptik und des Tooltip-Timings auf dem Zielrechner steht aus.

## Version 0.2.4 – Quellenreihenfolge und Layout

Linker Baum: Eigener sitzungsgebundener Text-Datentyp für Quellenreihenfolge, strikt von CF_HDROP-Dateioperationen getrennt. Nur registrierte oberste Quellen sind Dragquellen. Unterordner/einzelne Laufwerke können nicht umgeordnet werden. Eingehende Dateidrops werden ohne Dateiaktion zurückgewiesen, auch die allgemeine Zielermittlung liefert links null. Reordering verschiebt bestehende UI-Knoten, erhält Unterbaum und Auswahl und löst keine Navigation aus. Quelle vor/nach Ziel richtet sich nach oberer/unterer Hälfte des Quellheaders; die Statusmeldung bezeichnet das Ziel. SourceOrder ergänzt abwärtskompatibel die lokale Settings-Datei. Keine Änderung an Speicherorten oder Dateidaten.

Rechte Liste: ItemContainer ist linksbündig und exakt auf Summe der aktuellen Spaltenbreiten plus Rand begrenzt. Die Messgröße folgt GridViewColumn.PropertyChanged, einschließlich ActualWidth bei automatischer Breite. Hover reagiert auf die tatsächliche Zeilenfläche. Header, Thumb, ScrollBar und ToggleButton sind vom Datei-Dragstart ausgeschlossen; damit bleibt der native Spaltengripper bedienbar.

Bereichstrenner: Alle drei Inhalts-Spalten verwenden Star-Gewichte, auch nach Laden früherer Pixelbreiteneinstellungen. GridSplitter arbeitet explizit zwischen Vorgänger/Nachfolger; Mindestbreiten links 180, Mitte 200, rechts 320 bleiben erhalten. Inhaltsgrid ist zusätzlich auf Fenstergrenzen beschnitten.

Darstellung: Gemeinsamer vertikaler Zeileninnenabstand von 3 statt 7; Pfeil und Icon auf kompakte Höhe abgestimmt. Ordnerzählung startet nach 500 statt 1000 ms. Navigationssymbole werden über SHGetFileInfo bzw. SHParseDisplayName/PIDL aus Windows bezogen; Systemquellen wie Dieser PC verwenden Shell-Objekte. Maximal vier gleichzeitige Iconabfragen für Navigation; keine Grafikressourcen werden mitgeliefert. Nicht verfügbare bzw. abweichende Shell-/Cloudprovider-Symbole können auf das generische Symbol zurückfallen.

Validierung: finaler Release-Build ohne Warnungen/Fehler. 35 Kernprüfungen und 68 WPF-/Integrationsprüfungen bestanden, insgesamt 103. Neue Prüfungen: komplette Quelle bei erhaltener Unterauswahl umordnen; Laufwerkskind ablehnen; Dateidrop/gefälschtes Ticket ablehnen; eigene Quelltickets und Reihenfolge; tatsächliche rechte Zeilengrenze bei breitem Viewport; Header-/Gripper-Dateidrag-Sperre; nativen Gripper mit DragStarted/DragDelta/DragCompleted bewegen; Auto-Fit-Breiten; Splitter an beide Grenzen; kompakte Padding-Werte; echte Windows-Navigationsicons. Manuelle Prüfung der Mausführung und providerabhängigen Symbole auf dem Nutzerrechner bleibt erforderlich.

## Festgelegtes Logo für die nächste Programmänderung

Der Nutzer hat das zuletzt freigegebene Logo OHNE Schrift ausgewählt: Pathwise-Explorer-Logo-v3.png (graues Laufwerk mit grünem Lämpchen, links geneigter stimmiger Ordner, gegensinnig geneigtes Dokument mit leichtem Überstand rechts). Die anschließende beschriftete Fassung PathWise-Explorer-Logo-beschriftet.png NICHT verwenden.

Bei der nächsten vom Nutzer gestarteten Programmänderung das freigegebene Logo als Ersatz für das bisherige einfache Ordnersymbol in der Oberfläche und als Windows-Programmicon integrieren; dazu geeignete kleine PNG-/ICO-Größen ableiten und Lesbarkeit prüfen. Aktuell ist keine Einbindung erfolgt. Der Nutzer möchte die weitere Programmarbeit erst nach seiner nächsten Rückmeldung fortsetzen.

## Für die nächste Programmänderung vorgemerkt: linke Beschriftungen

Der Nutzer möchte ausprobieren, dass bei schmalem linken Navigationsbereich kein horizontaler Scrollbalken erscheint. Zu lange Ordner-/Quellennamen sollen an der verfügbaren Breite abgeschnitten und am Ende mit Auslassungspunkten (…) dargestellt werden (TextTrimming CharacterEllipsis). Icons und Expander sollen sichtbar bleiben. Erst mit der nächsten angeforderten Programmänderung umsetzen, noch keine UI-Änderung in dieser Vormerkung.

## Für die nächste Programmänderung vorgemerkt: rechte Auswahl aufheben

Der Nutzer möchte, dass ein Klick auf die freie Fläche rechts neben den Dateizeilen im rechten Bereich die Auswahl aller dort markierten Dateien und Ordner aufhebt. Kein Ordnerwechsel und keine Dateiaktion. Die Statuszusammenfassung soll anschließend wieder ohne Auswahlzahlen erscheinen. Scrollleisten und Spaltenköpfe sollen dadurch nicht ihre normale Bedienung verlieren. Erst bei der nächsten angeforderten Programmänderung umsetzen.

## Neue Vormerkungen – noch nicht umgesetzt (15.11.2026)

- Windows-Papierkorb als eigenes Objekt im linken Navigationsbereich anzeigen, mit passendem Windows-Symbol. Gemeint ist der Windows-Papierkorb des aktuellen Benutzers. Vom Nutzer festgelegt: Vorerst das native Windows-Papierkorbfenster öffnen; später direkt in PathWise mit gleichem Erscheinungsbild und Bediengefühl integrieren. Keine gewöhnliche Ordnerauflistung von $Recycle.Bin verwenden.
- Kontextmenü für Ordner: „An Schnellzugriff anheften“. Dieselben Windows-Anheftungen in Windows Explorer und PathWise verwenden: Anheften in einer Anwendung soll sich in beiden widerspiegeln. Die bisherigen fest vorgegebenen PathWise-Favoriten vollständig ersetzen: ausschließlich die Windows-Anheftungen verwenden. Benutzerordner bleiben unter „Dieser PC“; in Favoriten nur bei tatsächlicher Anheftung anzeigen. Favoriten-Startort und Toolbarbutton ebenfalls auf die gemeinsame Liste umstellen; keine automatische Ersatzliste bei fehlenden Anheftungen. Änderungen aus Windows müssen beim Aktualisieren bzw. bei geeigneten Shell-Benachrichtigungen übernommen werden.
- Vom Nutzer bestätigt: „Von Schnellzugriff lösen“ für bereits angeheftete Ordner ebenfalls anbieten. Angeheftete Ordner von automatisch häufig/zuletzt verwendeten Elementen unterscheiden.
- Empfohlene Umsetzung: Papierkorb getrennt prüfen. Beim Schnellzugriff erst tatsächliche Windows-Anheftungen korrekt lesen und anzeigen, danach Anheften/Lösen und wechselseitige Aktualisierung gemeinsam ergänzen. Keine direkten Änderungen an internen AutomaticDestinations-/Jump-List-Dateien.
- Technische Prüfung offen: Microsoft dokumentiert die allgemeine Ausführung verfügbarer Shell-Kontextbefehle (FolderItem.InvokeVerb); damit ist eine versionsübergreifend garantierte spezielle Schnellzugriff-Schnittstelle noch nicht nachgewiesen. Konkrete Windows-11-Kompatibilität vor Zusage und Aktivierung testen.
- Nutzer bestätigt: Mit PathWise in seinen OneDrive-Syncordner kopierte Datei wurde erfolgreich durch die OneDrive-App synchronisiert. Dies ist eine praktische Nutzerrückmeldung, kein vollständiger Cloud-Integrationstest.
- Diese Vormerkung ändert ausschließlich Projektdokumentation. Noch keine neue Programmversion und kein Upload.

Referenzen zur späteren Umsetzung:
- https://learn.microsoft.com/en-us/windows/win32/shell/folderitem-invokeverb
- https://learn.microsoft.com/en-us/windows/win32/shell/knownfolderid
- https://support.microsoft.com/en-au/windows/experience/fileexplorer/file-explorer-in-windows

## Frühere Planung: fünf Ansichten rechts (durch acht Windows-Ansichten unten ersetzt)

Nutzer weist darauf hin, dass die ursprünglich vereinbarten fünf Ansichten weiterhin fehlen: kleine Symbole, große Symbole, kleine Vorschau, große Vorschau und Details. Codeprüfung bestätigt: Contents verwendet derzeit fest ein GridView ohne Ansichtsumschalter; nur Details ist implementiert.

Für die nächste Umsetzung vormerken:
- Ansichtsumschalter für den rechten Bereich; links und Mitte bleiben unverändert. Gewählte Ansicht gemäß vorhandener Anforderung lokal speichern.
- Kleine/große Symbole verwenden Windows-Dateitypsymbole. Kleine/große Vorschau zeigen Inhaltsminiaturen, kein separates Vorschaufenster. Dateiendungen immer anzeigen.
- Vorhandene Auswahl, Sortierung, Dateiaktionen, Tastaturbedienung, Kontextmenüs und Drag-and-drop in allen Ansichten erhalten. Die Begrenzung auf Informationsspalten betrifft die Detailsansicht; Symbolansichten erhalten passende Kachelflächen.
- Miniaturen asynchron und möglichst in sichtbarer Listenreihenfolge laden. Vorhandene Windows-Thumbnailanbieter bevorzugen; ohne verfügbare Miniatur Dateisymbol zeigen. Erste Seite/Folie bzw. erstes Videobild bleibt das Ziel, ist mit allgemeinen Windows-Thumbnailanbietern aber nicht für jeden Dateityp garantiert.
- Cloudverhalten vor Miniaturumsetzung festlegen; keine ungefragten Downloads von Online-Dateien. Mögliche Startregel zur Abstimmung: bei Online-Platzhaltern nur bereits lokal verfügbare Miniaturen, sonst Dateisymbol.
- Empfohlene technische Teilung: zunächst Ansichtsumschaltung/Symbolgrößen und gespeicherte Auswahl, danach Inhaltsminiaturen und deren Cloud-/Providerverhalten. Zusammenhängend planbar, getrennt prüfen.
- Noch keine Codeänderung; Teil der laufenden Sammlung für die nächste Version.


## Planung: Einstellungen und Ordneransichten (15.11.2026)

Nutzer schlägt globale Vorgaben im Menü „Einstellungen“ und automatisch gemerkte Abweichungen je Ordner vor. Empfohlen: gemeinsam mit dem Ansichtsumschalter umsetzen; Sortierung einschließlich Richtung, Anzeigeart und globales Fensterdesign. Rechts angezeigter Pfad ist der Schlüssel für Ordneransichten. Nur geänderte Werte lokal speichern; globale Änderungen nicht über gespeicherte Abweichungen legen. Als Bedienergänzung wird ein Zurücksetzen des aktuellen Ordners auf globale Vorgaben empfohlen. Keine Dateien in Nutzerordner schreiben. Private gespeicherte Pfade gehören nicht ins Repository.

Versteckte/Systemdateien bleiben gemäß ursprünglicher Anforderung eine Sitzungseinstellung und werden beim nächsten Programmstart wieder ausgeblendet.

Cloudminiaturen vom Nutzer ausdrücklich gewünscht: zunächst Dateisymbol, danach bei Verfügbarkeit Miniatur im selben Eintrag. Die bisher vorgeschlagene reine Cachebeschränkung ist keine getroffene Nutzerentscheidung. Die anfängliche binäre Downloadfrage wurde durch den unten präzisierten Auftrag zur Nutzung der Windows-/Cloud-Miniaturdienste ersetzt. Kein pauschaler Voll-Download-Fallback freigegeben.

Weiterhin ausschließlich Planung/Dokumentation; kein Programmcode geändert.


## Zwischenstand: acht Windows-Ansichten (unten auf fünf eingeschränkt)

Nutzer ersetzt die bisherigen fünf Ansichten ausdrücklich durch die acht Windows-Explorer-Ansichten aus seinem Screenshot: Extra große Symbole, Große Symbole, Mittelgroße Symbole, Kleine Symbole, Liste, Details, Kacheln, Inhalt. Globale Vorgaben und gespeicherte Ordnerabweichungen verwenden diese acht Modi. Die älteren Fünf-Modi-Abschnitte sind insoweit überholt.

Cloudminiaturen: Ein vollständiger Dateidownload ist nicht grundsätzlich nötig. Windows unterstützt Miniaturanbieter für Cloud-Platzhalter; vorhandene Miniaturen können aus dem Shell-Cache oder vom Provider stammen. Frühere Frage „Voll-Download oder nur lokaler Cache“ war zu eng. Ziel: Vorschaubilder wie Windows abrufen, zunächst Icon und danach verfügbare Miniatur, keine eigenen Massendownloads von Originalen. Standard-GetImage/Extraktion ist jedoch kein verlässlicher Ausschluss von Hydrierung für beliebige Provider. Vor Implementierung tatsächliche Verfügbarkeit und Downloadverhalten auf dem Zielsystem mit eigenen Testdateien untersuchen. Durch spätere Nutzerkorrektur überholt: Bei „Kleine Symbole“ ausdrücklich keine Foto-Miniaturen anzeigen.

Zur Wiederverwendung evaluieren: IShellItemImageFactory/GetImage, IThumbnailCache und registrierte Thumbnailanbieter; alternativ Windows-Shell-Ansicht per IExplorerBrowser einbetten. Die Einbettung ist eine zu bewertende Option, keine beschlossene Umstellung. Vorab Designintegration, Navigationsereignisse, Auswahl/Drag-and-drop, eigene Dateiaktionen und Ordnerspeicherung prüfen. Keine Bibliotheken oder Beispielquellen übernommen.

Offizielle Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellitemimagefactory-getimage
- https://learn.microsoft.com/en-us/windows/win32/api/thumbcache/ne-thumbcache-wts_flags
- https://learn.microsoft.com/en-us/uwp/schemas/appxpackage/uapmanifestschema/element-cloudfiles-thumbnailproviderhandler
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nn-shobjidl_core-iexplorerbrowser

Nur Dokumentation geändert; Umsetzung steht aus.


## Verbindliche Einschränkung der Ansichten (15.11.2026)

Nutzer streicht ausdrücklich Liste, Kacheln und Inhalt. Verbleibende Ansichten rechts: Extra große Symbole, Große Symbole, Mittelgroße Symbole, Kleine Symbole, Details. Diese Auswahl ersetzt den vorherigen Acht-Modi-Plan und gilt für Ansichtsumschalter, globale Vorgaben und gespeicherte Ordnerabweichungen. Frühere getrennte Vorschau-Modi bleiben verworfen. Miniaturverhalten und bevorzugte Wiederverwendung der Windows-Dienste bleiben unverändert geplant.

Ausschließlich Dokumentation angepasst; kein Programmcode geändert.


## Korrektur zum Miniaturverhalten (15.11.2026)

Maßgebliche Nutzerpräzisierung: Windows-Explorer-Verhalten für die fünf ausgewählten Ansichten übernehmen. „Kleine Symbole“ ohne Foto-Vorschau, nur Dateitypsymbole. „Mittelgroße Symbole“, „Große Symbole“ und „Extra große Symbole“ zeigen verfügbare Inhaltsminiaturen; bis zur Verfügbarkeit bzw. bei fehlender Miniatur Dateitypsymbol. „Details“ bleibt tabellarisch mit kleinen Dateitypsymbolen. Frühere Forderung nach Foto-Miniaturen bereits bei kleinen Symbolen ist aufgehoben. Liste, Kacheln und Inhalt bleiben ausgeschlossen. Globale Vorgaben und Ordnerabweichungen bleiben vorgesehen.

Nur Planungsdokumentation geändert.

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

### GitHub-Auslieferung 0.6.3 abgeschlossen (16.11.2026)

- Code-Commit 4950e42 als v0.6.3 mit Programm-ZIP bereitgestellt: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.6.3
- Paketstart erfolgreich; Programmarchiv enthält ausschließlich sieben Auslieferungsdateien.
- Unabhängiger API-Abgleich bestätigt insgesamt neun Test-/Archiveinträge mit 16 Programm-ZIPs (0.1.0 bis 0.6.3). Aktuelle ZIP erneut nach Größe und SHA-256-Digest mit lokaler Datei verglichen.
- SHA-256 der Programm-ZIP 0.6.3: d511ff8eb1e9c144936697bd1f98557f6d4590f43a73bb29dace97584af1bd4a.
- Repository-Sichtbarkeit unverändert privat; keine Zugangsdaten im Repository oder Programm.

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

### Auslieferung 0.6.5 bestätigt (16.11.2026)

- Code-Commit 8c290c8, Paketstart und Archivinhaltsprüfung erfolgreich.
- GitHub-Test-Release mit verifizierter Programm-ZIP: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.6.5
- SHA-256: 35c8aa76b3ccaba061f07f59ed2735598581189dffb79d1122a1b6bacfb4fc62.
- Repository weiterhin privat. Vorhandene unversionierte ZIP im Projektwurzelordner blieb unverändert.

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

### Auslieferung 0.6.6 bestätigt (17.11.2026)

- Code-Commit 48b2cf2; Startprüfung und Archivinhaltsprüfung erfolgreich.
- GitHub-Test-Release mit Programm-ZIP: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.6.6
- Dateigröße und SHA-256 auf GitHub mit lokalem Paket abgeglichen: 95a83a2804bf40812ef12038db9094894f68ad66ad9bbffd5604be85377eab7a.
- Keine Testbilder/Benutzereinstellungen in Archiven. Repository weiterhin privat; vorhandene unversionierte ZIP im Projektwurzelordner unverändert.

### Auslieferung 0.6.7 bestätigt (17.11.2026)

- Code-Commit: 889a0440b357718a1617dabc8cf1ac8d09ef2b91.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.6.7
- Programm-ZIP: Pathwise-Explorer-0.6.7.zip, 422728 Bytes, 7 freigegebene Dateien. SHA-256: 668a8e645606752381211321b039f2201008f75eb8e4d1db8dbafb0fbe2ca6eb.
- Lokales Quellcodearchiv aus dem Code-Commit: 74 Einträge. Keine Nutzer-Testdateien, Konfigurationen, PDBs oder Protokolle in den Archiven.
- Paketstart erfolgreich; Uploadgröße und GitHub-SHA-256 mit lokalem ZIP verglichen. Repository vor Upload als privat geprüft, Sichtbarkeit unverändert.
- Die bereits vorhandene lokale ZIP der Version 0.6.4 im Projektwurzelverzeichnis bleibt unberührt und unversioniert.

### Auslieferung 0.6.8 bestätigt (17.11.2026)

- Code-Commit: e4d3c2c7977185979d26c6bc7212f2d5a8ca5192.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.6.8
- Programm-ZIP: Pathwise-Explorer-0.6.8.zip, 428996 Bytes, 7 Dateien. SHA-256: a8730b0a960184e1e57b9bb0fcbde1c04faa07349e252ad5979e5b030216d72d.
- Lokales Quellcodearchiv aus Code-Commit: 77 Einträge. Beide Archive ohne Testdaten, Benutzerkonfigurationen oder Buildprotokolle geprüft.
- Paketstart erfolgreich. GitHub-Uploadgröße und SHA-256 entsprechen dem lokalen ZIP. Sichtbarkeit vor Upload privat geprüft und unverändert belassen.
- Historische lokale ZIP 0.6.4 im Projektstamm unberührt und weiterhin unversioniert.

### Auslieferung 0.7.0 bestätigt (18.11.2026)

- Code-Commit: e3d6f70cb5e35b3688df5d9f6ac352ebe94d426e.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.7.0
- Programm-ZIP: Pathwise-Explorer-0.7.0.zip, 456938 Bytes, 7 freigegebene Dateien. SHA-256: 148a2134b8edcf64ca940d2aef06b8b8f50a1248b934ad3c28332589a40ef3e2.
- Lokales Quellcodearchiv aus Code-Commit: 82 Einträge. Beide Archive ohne Nutzer-Testbestände, Cache-/Indexdateien, lokale Einstellungen oder Testprotokolle geprüft.
- Paketstart erfolgreich. Uploadgröße und GitHub-SHA-256 mit lokalem ZIP verglichen. Repository vor Upload als privat geprüft, Sichtbarkeit unverändert.
- Keine automatisierte Erfassung echter Nutzerbestände während der Prüfung; nur eigene synthetische Daten. Automatische Quellenindexierung in Selbst-/Smoke-/Vorschaumodus deaktiviert.
- Historische lokale ZIP 0.6.4 im Projektstamm unberührt und weiterhin unversioniert.

### Auslieferung 0.7.1 bestätigt (18.11.2026)

- Code-Commit: 4e01c723e825e75f7948772e89c6eb0558c4df63.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.7.1
- Programm-ZIP: Pathwise-Explorer-0.7.1.zip, 465848 Bytes, 7 Dateien. SHA-256: bd14fa0a0a2306ddb9cd88949be2847d44ad6887540c46e8030c6981449332d0.
- Lokales Quellcodearchiv aus Code-Commit: 86 Einträge. Beide Archive ohne private Indexdaten, Konfigurationen, Nutzer-Testbestände oder Diagnosebilder/-protokolle geprüft.
- Entpacktes Paket erfolgreich gestartet. GitHub-Größe und SHA-256 stimmen mit lokalem ZIP überein; Repository vor Upload privat geprüft und unverändert.
- Bestehender Benutzerindex bleibt erhalten. Vor Versionswechsel alte Instanz schließen; keine laufende Benutzerinstanz durch die Tests beendet.
- Historische lokale ZIP 0.6.4 im Projektstamm unberührt und unversioniert.

### Auslieferung 0.7.2 bestätigt (18.11.2026)

- Code-Commit: e1c550a4e3910935d3cc821db930f997d60cc666.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.7.2
- Programm-ZIP: Pathwise-Explorer-0.7.2.zip, 470455 Bytes, 7 Dateien. SHA-256: 63c9c23e767ac95caa5e558b38e8a165b0630bb00ac82b7c7ca9f85371dfb9c4.
- Lokales Quellcodearchiv aus Code-Commit: 86 Einträge. Archive ohne private Index-/Konfigurationsdateien, Nutzer-Testbestände oder Diagnosebilder/-protokolle geprüft.
- Entpacktes Paket erfolgreich gestartet. GitHub-Größe und SHA-256 stimmen mit lokalem ZIP überein; Sichtbarkeit vor Upload als privat geprüft und unverändert.
- Vollständige Suite: 122 Kern- und 349 Fensterprüfungen. Abschließende Diagnosebildkorrektur nur im Test-Renderer, anschließend Headerchecks erneut erfolgreich und Bilder geprüft.
- Bestehender Benutzerindex und Programmdateien anderer Versionen nicht verändert. Historische lokale ZIP 0.6.4 bleibt unversioniert/unberührt.

### Diagnose zur Indexierungsdauer nach Nutzerbericht (18.11.2026)

- Nutzer sieht bei Suche nach .iso auf C: sechs Treffer und 4759 Ordner und bezweifelt Hintergrundindexierung.
- Codeprüfung: angezeigte Ordnerzahl stammt aus der aktuellen Suchabfrage, nicht aus dem Gesamtfortschritt des Hintergrunddurchlaufs.
- Hintergrunddurchlauf hat Task.Delay(5) je verarbeitetem Verzeichnis, zusätzlich Metadaten-/Cachearbeit. Bei 200000 Verzeichnissen allein nominell etwa 17 Minuten Pause; keine gemessene Gesamtlaufzeit oder Restzeit.
- validated wird nicht persistiert und beginnt nach Neustart leer. Cache wird zwar wiederverwendet, aber noch nicht in dieser Sitzung validierte Bereiche bei der Suchabfrage erneut live gelesen. Das erklärt lange Erst-/Neustartsuchen trotz vorhandenem Cache; längeres Warten allein beseitigt die Architekturgrenze nicht.
- Cacheverdrängung bedeutet außerdem, dass vollständiger Durchlauf nicht vollständige dauerhafte Cacheabdeckung garantiert. Globale Fortschritts-/Restzeitanzeige fehlt.
- Nur Diagnose festgehalten; keine weitere Such-/Indeximplementierung in diesem Schritt freigegeben oder begonnen.

### Diagnose: gleichbleibender Cache bei laufender Aktivitätsanzeige (18.11.2026)

- Keine zusätzliche feste 1-GB-Grenze im geprüften Code gefunden; Evict und Save verwenden das aktive konfigurierbare Limit.
- IndexStatistics.Working wird sowohl beim ersten Durchlauf als auch bei erneuter Verarbeitung durch Änderungsereignisse/Abgleich gesetzt. Die UI nennt beides „Speicherorte werden im Hintergrund erfasst“; daher kein Beleg für noch wachsenden Erstindex.
- Stabile Größe ist bei Umschreiben vorhandener Datensätze oder übersprungenen unzugänglichen Quellen möglich. Ohne gesonderten Erstlauf-/Neuerfassungsfortschritt lässt sich dessen Abschluss aus der Anzeige nicht sicher ableiten.
- Read-only-Prozessprüfung zeigte eine laufende Instanz 0.7.2; keine parallele alte Version festgestellt. Keine Instanz verändert und kein Benutzerindex ausgelesen.
- Nur Diagnose, keine weitere Programmänderung in diesem Schritt.

### Umsetzung 0.7.3 (18.11.2026)

- Gesammelte Nutzerfreigabe einschließlich nachträglicher Auswahl-Fußzeilengestaltung umgesetzt. Zurückgestellte Funktionen nicht ergänzt.
- SearchIndexedAsync verwendet gespeicherte Namensfilter/Dateilisten unabhängig von der sitzungsinternen Validierungsmenge. Fehlende/verdrängte Bereiche werden weiter direkt gelesen. Explizite Invalidierung/F5 erzwingt Live-Metadaten; unverifizierte Cachetreffer bleiben gekennzeichnet. Bisherige SearchAsync bleibt interne vollständige Validierungsschnittstelle.
- Hintergrundindex ohne fixe 5-ms-Pause je Verzeichnis; stattdessen kooperativ nach 64 Verzeichnissen abgeben. Keine Geschwindigkeitsgarantie für langsame Provider.
- Indexstatistik zeigt eindeutige gespeicherte Ordner und Dateien, Cache/Limit, Erstlaufstatus, Abgleiche dieser Sitzung, unerreichbare Bereiche und Erklärung gleichbleibender Cachegröße. Erstlaufabschluss je Quellenkonfiguration lokal gespeichert. Alte Dateizahlen aus Cachedateien im Hintergrund nachtragen; laufende Suche hat Vorrang. Gelöschte Unterbäume aus dem Cache entfernen.
- Mehrfach-Eigenschaften mit vorläufigem Cacheergebnis und anschließender eigener Metadatenprüfung. Überlappende Auswahl deduplizieren, Hidden/System mitzählen, Verzeichnislinks auslassen/als unvollständig markieren. Einzelauswahl behält native Windows-Eigenschaften.
- Titellimit 20 Unicode-Textzeichen einschließlich Ellipse vor Headerbreitenberechnung; Pfad-Tooltips und Mindestbreiten unverändert.
- Einstellungen: OK, Abbrechen, Übernehmen rechtsbündig. Normale Fußzeile Gesamtbestand | Auswahl, jeweils Ordner · Dateien · Größe; Suche ohne Doppelzeile/Größen/technische Fortschrittszahlen.

- Validierung 0.7.3: Build ohne Warnungen/Fehler, 134 Kern- und 355 Fenster-/Integrationsprüfungen bestanden (489). Such-/Headerprüfungen gezielt vorab 42 bestanden. Einstellungsreiter und schmale/breite Header gerendert und visuell geprüft. Synthetisch 150000 DLL-Treffer: maximal 217,18 ms Eingabepause, 27,62 ms Leeren/Abbruch. Nur eigens erzeugte Testdaten, keine Nutzerdateien verändert.

### Auslieferung 0.7.3 bestätigt (18.11.2026)

- Code-Commit: c03438c6fc0bc928e21b879628593e35fabc1aef.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.7.3
- Programm-ZIP: Pathwise-Explorer-0.7.3.zip, 480427 Bytes, 7 freigegebene Dateien. SHA-256: 400c57b54d839641ad631fb596675e889d596971c1fc8014d2436b0494c2abf4.
- Lokales Quellcodearchiv aus Code-Commit: 89 Einträge. Beide Archive ohne private Cache-/Indexdaten, Benutzerkonfigurationen, Nutzer-Testbestände oder Testprotokolle geprüft.
- Entpacktes Paket erfolgreich gestartet. GitHub-Uploadgröße und SHA-256 stimmen mit lokalem ZIP überein; Repository vor Upload als privat geprüft und unverändert.
- Vollständige Suite: 134 Kern- und 355 Fenster-/Integrationsprüfungen (489). Bestehende Nutzerinstanz und deren Suchindex nicht verändert. Historische lokale ZIP 0.6.4 weiterhin unversioniert/unberührt.

### Umsetzung 0.7.4 – Hintergrundindex (18.11.2026)

- App-Lebensdauer von MainWindow getrennt, gemeinsamer BackgroundIndexHost pro Benutzerprofil. Fensterschließen beendet bei aktivem Hintergrundbetrieb weder Prozess noch Index. UI-Aufträge, Timer und Beobachter abmelden; Fenster später neu erstellen und gespeicherte Größen/Ansichten laden.
- Exklusiver Profilbesitz und lokale, benutzerbeschränkte Pipe für feste Fensteraktivierung. Weitere Starts leiten zum bestehenden Prozess weiter. Kein zweiter schreibender Indexbesitzer neuer Versionen.
- Native Windows-Infobereichsanzeige mit freigegebenem eigenen Logo: Öffnen, Einstellungen, Indexpause/Fortsetzen, vollständig Beenden. Symbole nach Taskleisten-Neustart nur bei gewünschtem Hintergrundbetrieb wiederherstellen.
- Einstellungen → Suchindex: Hintergrundbetrieb (Standard an), Autostart bei Benutzeranmeldung (Standard aus). HKCU-Run, keine Systemrechte und keine Dienstinstallation. Gespeicherte Schema-6-Erweiterung kompatibel; Index-/Ordnerdaten unverändert weiterverwenden.
- Quellen unabhängig vom Fenster ermitteln: schnelle/Cloud-Quellen zuerst starten, explizite Shell-/Netzwerkziele anschließend; etwa minütlich erneut entdecken und neue Wurzeln anhängen. Hintergrund-Leerlauf verwendet Activity statt großer Statistikneuberechnung.
- Überwachungslücken: betroffene gespeicherte Sätze explizit zur Metadatenreparatur vormerken, auch wenn Beobachter inzwischen wieder funktioniert. 64-KiB-Puffer, parallele Registrierungsversuche bündeln, fehlerhafte Beobachter freigeben.
- Details und Plattformquellen in docs/HINTERGRUNDINDEX.md. Updateprüfung/Installer und übrige zurückgestellte Funktionen unverändert.

- Abschlussprüfung 0.7.4: Build ohne Warnungen/Fehler, 136 Kern- und 379 Fenster-/Integrationsprüfungen bestanden (515). Isolierte Mehrprozessprüfung umfasst tatsächliche gemeinsame Suche und Instanzwechsel nach Neuaufbau. Native Tray-Registrierung und GUID-Autostart-Testschlüssel geprüft. Echter Nutzer-Autostart und laufende 0.7.3-Instanz unverändert; keine Nutzerdateien mutiert. Suchtest 150000 DLLs: 98,07 ms maximale Eingabepause, 17,51 ms Abbruch. Suchindex-Einstellungen gerendert und visuell geprüft.

### Auslieferung 0.7.4 bestätigt (18.11.2026)

- Code-Commit: 1e24f89533edb9dbcc38d4400eff3a3a6fca1e19.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.7.4
- Programm-ZIP: Pathwise-Explorer-0.7.4.zip, 500164 Bytes, 7 freigegebene Dateien. SHA-256: 96e25b592908df29f76eed5a2517974eae875cd4b59cbb474ae50af6dd2223a0.
- Lokales Quellcodearchiv aus Code-Commit: 97 Einträge. Beide Archive ohne private Index-/Cachedateien, Einstellungen, Nutzer-Testbestände oder Testprotokolle geprüft.
- Entpacktes Paket erfolgreich gestartet. GitHub-Uploadgröße und SHA-256 entsprechen dem lokalen ZIP; Repository vor Upload als privat geprüft und unverändert.
- 136 Kern- und 379 Fenster-/Integrationsprüfungen (515). Native Tray-Registrierung, eigene GUID-Autostartregistrierung, fensterloser Testprozess, gemeinsame Suche/Indexneuaufbau und kontrolliertes Prozessende geprüft. Echten Autostart nicht geändert; laufende Nutzerinstanz 0.7.3 unberührt.
- Vor Versionswechsel alte Instanz schließen; ab dieser Version vollständig über das Tray-Menü beenden. Bestehender Benutzerindex bleibt erhalten. Historische lokale ZIP 0.6.4 weiterhin unversioniert/unberührt.

### Neue Vormerkungen nach 0.7.4 (18.11.2026)

- Mehrfach-Eigenschaften künftig mit lesbarer Größe und zusätzlichem exaktem Byte-Wert.
- Oberflächenweit Texte auf das absolute Minimum reduzieren; kurze positive Hinweise wie „Versteckte und Systemdateien inklusive.“ Nicht enthaltene Funktionen nicht erläutern. Ausführliche Erklärung bleibt unter Hilfe; vorläufige/unvollständige Ergebnisse weiterhin knapp kennzeichnen.
- Nur dokumentiert, noch nicht umgesetzt. Version 0.7.4 unverändert.

### Konkretisierte Vormerkung: Suchindex-Texte (18.11.2026)

- Rot gestrichene Erklärungstexte im Suchindex-Reiter bei nächster Version entfernen; Zahlen, kurze Zustände und Bedienelemente erhalten.
- Unter Cache-Schaltflächen künftig: „Neu aufbauen löscht zuerst den gesamten Cache.“ Kein Hinweis auf unbetroffene Daten.
- Zusatz „Größe und Pause werden mit Übernehmen oder OK angewendet“ entfernen; freies Größenfeld weiterhin kurz erklären. Ausführliche Hintergründe unter Hilfe.
- Nur dokumentiert, keine Programmänderung.
- Nutzer meldet anschließend: Seit 0.7.4 lässt sich kein zweites Explorer-Fenster mehr öffnen. Ursache: Ein-Instanz-Aktivierung öffnet/aktiviert ausschließlich App.explorer. Ein einziger Indexbesitzer setzt keine Beschränkung auf ein Explorer-Fenster voraus. Noch keine neue Umsetzung freigegeben.

### Freigabe Mehrfenster, Bündelung noch offen (18.11.2026)

- „Unbedingt“ bestätigt Mehrfenster-Korrektur, gemeinsamer Hintergrundindex bleibt.
- Dateilisten-Drag-and-drop bereits fensterübergreifend vorgesehen; praktische Mehrfensterprüfung folgt mit eigenen Testdaten.
- Vor Beginn Auswahl angefragt: gemeinsam mit vorgemerkter Byte-Anzeige/Textkürzung oder nur Mehrfenster. Noch keine Umsetzung.

### Sammlung fortgesetzt: Verweildauer (18.11.2026)

- Nutzer hat die Umsetzung bis zum Abschluss seiner Sammlung zurückgestellt.
- Darstellung: „Wartezeit“ zu „Verweildauer“ umbenennen; Funktion weiterhin Verzögerung vor Tooltip-Anzeige.
- Rot markierte Erläuterungszusätze unter Darstellungsprofil, Deckkraft und Verzögerungsbereich wie in ANFORDERUNGEN.md kürzen. Nur vorgemerkt, keine Programmänderung.

### Sammlung: Text im Reiter Allgemein (18.11.2026)

- Künftig „Standardwerte für den rechten Bereich“ statt „Gelten für Ordner ohne eigene Einstellung.“ Noch nicht umgesetzt.
- Sortierumfang bestätigt: Mitte fest Name aufsteigend, .. zuerst; auswählbare Sortierung nur rechts.

### Laufende Umsetzung 0.7.5 (19.11.2026)

- Gemeinsame Freigabe aller kürzlich gesammelten Punkte am 18.11.; nach Nutzerpause am 19.11. fortgesetzt.
- Byte-Anzeige und vorgemerkte Oberflächentexte angepasst. Neue ausführliche Benutzeranleitung mit FlowDocument, Scrollen und verstellbarem Hilfefenster angelegt.
- Mehrfenster-Steuerung mit gemeinsamen Indexbesitzer, Neu-Fenster-Schaltfläche/Strg+N/EXE/Tray. Globale Einstellungen und Ordnerpräferenzen gegen gegenseitiges Überschreiben zusammenführen.
- Gezielte Tests bestätigen Kopieren, Verschieben und Verknüpfen zwischen zwei Fenstern einschließlich nativem CF_HDROP und Move-Rückmeldung. Keine Nutzerdateien verwendet.
- Abschluss und vollständige Prüfungen noch offen; derzeit Diagnose einer Verzögerung beim Beenden des letzten Testfensters. Noch keine Version 0.7.5 ausgeliefert.

### Abschluss 0.7.5 (19.11.2026)

- Alle acht kürzlich freigegebenen Punkte umgesetzt. Mehrere Explorer-Fenster mit unabhängigem Ort/Auswahl, gemeinsamer Indexinstanz und neuen Fenstern per Schaltfläche/Strg+N/EXE/Tray. Ohne Hintergrundbetrieb beendet erst das letzte Fenster den Prozess.
- Dreiseitiger Vergleich gespeicherter Einstellungen verhindert veraltete globale Werte bzw. Verlust anderer Ordnerpräferenzen beim Speichern eines zweiten Fensters. Globale Werte werden pro Prozess synchronisiert; nur ein Einstellungsdialog gleichzeitig. Übernahmewerte vor asynchroner Cachekonfiguration festhalten.
- Neues Herunterfahren früh markieren, damit keine Aktivierung oder Test-Statistik nach Beginn des Abbaus startet. Kontrollierter Abbau mehrfach geprüft; Diagnose ausschließlich im isolierten Probeprofil.
- Dateiübertragungsprüfung nutzt zwei echte PathWise-Fenster und deren Drop-Ereignisse mit eigenen Dateien; Strg kopiert, Umschalt verschiebt, Alt erstellt native Verknüpfung. OLE-CF_HDROP über IDataObject/GetData und DragQueryFile geprüft; optimierte Move-Rückmeldung vermeidet zweite Quellenlöschung. Kein automatisierter Maus-End-to-End-Lauf im Windows-Explorer behauptet.
- Mehrfach-Eigenschaften zeigen gerundete lesbare Größe plus ungerundete Byte-Zahl mit Gebietsschema-Tausendertrennung. Unterordner-/Hidden-/Systemzählung und Vorläufig-/Unvollständig-Zustände unverändert.
- Alle markierten Oberflächenerklärungen gekürzt, Verweildauer und Allgemein-Beschriftung umgesetzt; ausführliche Anleitung in UserGuide.cs mit 14 Abschnitten. Hilfefenster mit FlowDocumentScrollViewer, Größenänderung und fest erreichbarem Schließen; About weiter kompakt.
- Build ohne Warnungen/Fehler. Vollständige Suite: 136 Kern- und 394 Fenster-/Integrationsprüfungen, insgesamt 530. Danach Cache-Übernahme gezielt mit 43 Such-/Einstellungsprüfungen nachgeprüft, abschließende reine Einzahlkorrektur in Eigenschaften neu gebaut.
- Hilfe in breiter und schmaler Ansicht einschließlich Ende, Suchindex/Darstellung und Byte-Anzeige gerendert/visuell geprüft. Keine Nutzerdateien verändert; echter Nutzerautostart nicht geändert.

### Auslieferung 0.7.5 bestätigt (19.11.2026)

- Code-Commit: 3351d196e3fd0d5d4974d1314d8cb346f4d0d46e.
- GitHub-Test-Release: https://github.com/Work-Flo-design/pathwise-explorer/releases/tag/v0.7.5
- Programm-ZIP: Pathwise-Explorer-0.7.5.zip, 512152 Bytes, 7 freigegebene Dateien. SHA-256: 1363a2a0f6fc285100f13a972086653d71385fca5ac4dc8e52e0373b4baad7f9.
- Lokales Quellcodearchiv aus Code-Commit: 100 Einträge. Archive auf private Indexdaten, Einstellungen, Testbestände und Diagnoseausgaben geprüft.
- Entpacktes Paket erfolgreich gestartet. Uploadgröße und GitHub-SHA-256 entsprechen dem lokalen ZIP; Repository vor Upload als privat geprüft, Sichtbarkeit unverändert.
- Alle kürzlich freigegebenen Punkte abgeschlossen; länger zurückgestellte Funktionen unverändert. Vor Start alte 0.7.4 über den Infobereich vollständig beenden. Historische lokale ZIP 0.6.4 weiterhin unversioniert/unberührt.

### Neue Vormerkung: Drag-and-drop (19.11.2026)

- Quellenbezogene Standardaktion: gleiche Quelle verschieben, andere Quelle kopieren; eigene Cloudkonten/SharePoint-Seiten auch auf demselben Laufwerk unterscheiden. Modifier-Tasten unverändert.
- Aktionszeichen größer und kleine Dateisymbol-Ziehvorschau wünschen. Aktueller Aktionscursor wird von Windows/WPF gestellt, eigene Badge-Größe nicht definiert; Kleine-Symbole-Darstellung im Code 16 DIP.
- Derzeitige Aktionsregel verwendet nur Path.GetPathRoot, unterscheidet daher getrennte Cloudquellen auf C: noch nicht.
- Ausschließlich vorgemerkt. Keine Codeänderung begonnen.

- Drag-Aktionszeichen konkretisiert: weißes Kästchen einschließlich Zeichen künftig 50 % größer (1,5-fache Abmessungen), nicht das mitgeführte Dateisymbol. Weiterhin nur vorgemerkt, keine Umsetzung.

### Vormerkung: initiale Quellenreihenfolge (19.11.2026)

- C: aktuelles Benutzerprofil vor restlichem C:; weitere interne Laufwerke vor externen/USB; Netzlaufwerke vor hinterlegten Netzwerkadressen; danach SharePoint-Sync, geschäftliches OneDrive, privates OneDrive.
- Kein Netzwerk-/Freigabenscan. Cloudpfade aus früheren lokalen Durchläufen zurückstellen.
- Nur dokumentiert; Änderungsnachführung und aktive Suche nicht neu priorisiert.

### Umsetzung 0.7.6 (19.11.2026)

- Ein zentraler Hintergrundstart pro Profil. Windows-Schnellzugriff und Infobereich werden nachgelagert. Die Navigation auf bekannte lokale Orte bleibt während der Ermittlung verfügbar.
- Bestehender Index lädt seine Dateiliste einmal. Beim Start werden Manifestdatensätze direkt aus UTF-8 gelesen und Kindpfade einmal validiert. Suchabfragen prüfen nur benötigte Namensfilter-Positionen und vermeiden unnötige Kopien vorhandener Treffer.
- Ersterfassung verwendet getrennte Prioritäten für Benutzerprofil auf C:, restliches C:, interne und externe Laufwerke, Netzlaufwerke, Netzwerkadressen, SharePoint, geschäftliches und privates OneDrive. Registrierte Cloudwurzeln gelten auch innerhalb lokaler Profile als eigene Grenzen. Bereits über ein zugeordnetes Netzlaufwerk abgedeckte UNC-Ziele werden nicht erneut automatisch erfasst.
- Dateiquellen beim Drop anhand des spezifischsten erkannten Cloudpfads oder der Laufwerks-/Freigabewurzel erkennen. SharePoint-Bibliotheken mit bekannter gemeinsamer Site-URL zusammenfassen. Fehlt diese Zuordnung, zählt jede Bibliothek als eigene Quelle. Netzlaufwerk und zugehörige UNC-Freigabe teilen eine Quellenidentität. Dateiaktionen verwenden weiterhin die Windows-Übertragung.
- Ziehzeiger mit 16 DIP Dateitypsymbol und 18 DIP Aktionskästchen. 18 DIP entsprechen einer Vergrößerung um 50 % auf der gewählten Referenz von 12 DIP. Die Größe des bisherigen Windows-Cursorzeichens wurde nicht gemessen.
- Gemessene Indexöffnung 686,1 → 194,0 ms und Abfrage ohne Treffer 28,3 → 9,6 ms. Details und breitere Suchfälle in PERFORMANCE.md.
- Build ohne Warnungen und Fehler. 137 Kernprüfungen, 43 gezielte Such-/Fensterprüfungen und 37 gezielte Hintergrund-/Mehrfensterprüfungen bestanden. Der separate 150.000-Treffer-Test ergab für 0.7.5 229,4 ms größte Eingabepause und 84,5 ms Abbruch, für 0.7.6 207,4 ms und 62,6 ms. Im vollständigen kombinierten Lauf überschritt die Eingabepause die 500-ms-Testgrenze (1.145,4 ms); der Abbruch blieb mit 89,7 ms unter der Grenze. Das Gesamtprüfergebnis ist damit nicht grün. Native CF_HDROP-Übertragung sowie Laden der eigenen Windows-Ziehzeiger wurden mit synthetischen Daten geprüft.
- Auslieferung bestätigt. Portables Paket mit sieben Dateien gestartet und als privates GitHub-Test-Release v0.7.6 bereitgestellt. GitHub- und lokale Prüfsumme stimmen überein (SHA-256 38474596b0abf98d958bc1abcb6234560d5b1dfed57f835d0fa04fb7d77f67fc). Programmstand 8bdb985.

### Umsetzung 0.7.7

- Prozessvergleich mit SQLite abgeschlossen. Ein Prozess lieferte schnellere Suchrückmeldungen, zwei Prozesse einen kürzeren Neuaufbau. Die 0.7.7 verwendet SQLite im gemeinsamen Anwendungsprozess. Messwerte und Ausreisser stehen in PERFORMANCE.md.
- Neues Format im benutzerspezifischen Suchcache mit schrittweiser Übernahme der alten JSON-Sätze. FTS5 und getrennte WAL-Verbindungen im gemeinsamen Prozess. Suchscope, Offline-Treffer, Cacheverdrängung, Pause, Neuaufbau und mehrere unabhängige Fenster geprüft.
- Release-Build ohne Warnungen oder Fehler. 140 Kernprüfungen und 390 Fenster-/Integrationsprüfungen bestanden. Gezielte Läufe für Suche und Hintergrundbetrieb bestanden zusätzlich. Im ersten kombinierten Lauf erreichte ein Testprozess beim Beenden das Zeitlimit. Die gezielte Prüfung und die vollständige Wiederholung liefen durch.
- Portables ZIP lokal bereitgestellt und Paketstart geprüft. SHA-256 EE1E11D0FD2DF49168873C364529255E8C178794310C23F4DCE9C78568BAB7F8.

### Umsetzung 0.7.8

- Die Rückmeldung zur stockenden JSON-Übernahme war nachvollziehbar. Bei mehreren Stichproben in 0.7.7 blieben rund 159’000 alte Datendateien bestehen, während SQLite weitere Schreibzugriffe zeigte. Der aktive Benutzerindex wurde nur gelesen.
- Während der Suche reduziert 0.7.8 das Tempo der Übernahme und setzt sie fort. Bereits ungültig gemeldete Ordner können ihre alten Metadaten ungeprüft übernehmen. Vorübergehende Lesefehler und gesperrte, bereits übernommene JSON-Dateien werden erneut behandelt. In Einstellungen unter Suchindex wird der verbleibende Bestand angezeigt.
- Regressionstest mit eigener exklusiv gesperrter und invalidierter JSON-Datei bestanden. Nach Freigabe wird die Datei übernommen und entfernt. 142 Kernprüfungen und 43 gezielte Such-/Fensterprüfungen bestanden.

### Umsetzung 0.7.9

- Einstellungen → Suchindex zeigt den Status je Speicherquelle. Laufwerksunterordner wie das Benutzerprofil werden zum Laufwerk gezählt. Netzwerkadressen und synchronisierte Speicherorte erscheinen separat. Abgeschlossene Ersterfassungen werden pro Quelle über Neustarts gespeichert. Die Anzeige befindet sich ausschliesslich im Einstellungsreiter.
- Nach Bestätigung des Nutzers und lesender Prüfung ohne alte Datendateien ist die JSON-zu-SQLite-Migration entfernt. Der bestehende SQLite-Index wird weiterverwendet.
- Modellangabe „OpenAI Codex · GPT-6.2 Sol · Mittel“ in Über und README hinterlegt und die aktualisierte GitHub-Repository-Beschreibung bestätigt.
- Release-Build ohne Warnungen oder Fehler. 141 Kernprüfungen und 392 Fenster-/Integrationsprüfungen bestanden. Portables ZIP lokal bereitgestellt und gestartet. SHA-256 C375A92A12E3F9518251AA826B1B4BA20112AA152EA98690FA411389893B3DF6.

### Umsetzung 0.7.10

- Verzeichnisabgleich speichert Warteschlange, bereits besuchte Pfade und den Zähler periodisch sowie bei regulärem Programmende. Beim Neustart wird der gespeicherte Durchlauf fortgesetzt. Geänderte Quellen werden einzeln nacherfasst. Kein Fortschrittsspeicher aus 0.7.9 verfügbar, bestehende SQLite-Metadaten bleiben direkt nutzbar.
- Cache löschen und Neu aufbauen verwerfen auch den Scanstand. Wiederaufnahme eines unterbrochenen und eines abgeschlossenen Durchlaufs, neu hinzugefügte Quelle und Reset mit eigenen Testdaten geprüft.
- Release-Build ohne Warnungen oder Fehler, 147 Kernprüfungen und 96 gezielte Fenster-/Integrationsprüfungen bestanden. Portables ZIP lokal bereitgestellt und Paketstart geprüft. SHA-256 2135E15D742A4E2C8A876D4D2CD0755AC7744208892BAEF116323F10B4E9ECF9.

### Umsetzung 0.7.11

- Erstaufträge und Nachabgleiche werden getrennt abgearbeitet. Neue Meldungen werden pro Pfad gebündelt. Während der Ersterfassung zurückgestellte Nachabgleiche und Überwachungslücken bleiben auch in Speicherpunkten erhalten. Beim Laden alter Speicherpunkte werden doppelte und schon bearbeitete Erstaufträge aussortiert.
- Aktive Quellen behalten ihren Status zwischen aufeinanderfolgenden Ordnern. Der synthetische Test mit 6’001 gespeicherten Aufträgen reduzierte die Warteschlange auf zwei sinnvolle Aufträge und bestätigte die Ersterfassung vor dem Nachabgleich.
- Der lokale Entwicklungsbuild schliesst ausschliesslich den Projektordner work aus. Beim Standard-Release fehlt der Ausschluss. Das erneute Aufnehmen des Ordners mit vorhandenem Speicherpunkt wurde geprüft.
- 152 Kernprüfungen und 140 gezielte Fensterprüfungen bestanden. Im kombinierten Fenstertest erreichte das Beenden eines Testprozesses erneut das bekannte Zeitlimit. Der gezielte Hintergrundtest bestand. Lokales Entwicklungs-ZIP und Paketstart geprüft. SHA-256 52D158468B62DA1129028147192D23F868963F32014471D5220EC3378F0BD0D6.

### GitHub-Test-Releases (20.11.2026)

- Der Nutzer hat die Bereitstellung der fehlenden Versionen im privaten GitHub-Repository mit versionsbezogenen Beschreibungen freigegeben und wünscht GitHub-Test-Releases auch für künftige Programmupdates.
- 0.7.7 bis 0.7.10 als historische Testpakete mit den Tags archive-v0.7.7 bis archive-v0.7.10 bereitgestellt. Die Git-Tags verwenden den nachweisbaren Stand 0.7.6 als Anker. Die automatisch erzeugten Quellcode-Archive gehören zu diesem Anker. Aus den historischen Upload-Kopien wurden lokale PDB-Pfade entfernt. Start und GitHub-Prüfsummen geprüft.
- 0.7.11 aus Commit 24ad0ce als private Testversion mit Tag v0.7.11 bereitgestellt. Build ohne lokalen Entwicklungs-Testpfad. Start und GitHub-Prüfsumme geprüft. SHA-256 D3E6B481D91912B95F30A5D778F30FFD53E43D666D1F85B4E96BBC96F7658755.

### Umsetzung 0.7.12 (20.11.2026)

- SQLite-Suchdaten für den ausgewählten Ordner werden beim Wechsel links oder in der Mitte über eine separate Leseverbindung vorbereitet. Der alte Ladevorgang wird abgebrochen. Suchanfragen können die gewöhnliche SQLite-Suche jederzeit nutzen. Nach dem Vorladen dienen nur weiterhin gültige Verzeichnissätze als RAM-Quelle.
- Ein konservativ berechnetes Prozessbudget von 500 MiB wird über alle Fenster und in Verwendung befindliche Vorladedaten geteilt. Grösse, Zeitstempel, Unicode-Namen, Sichtbarkeit, Programmwechsel des Suchbereichs, Änderung eines vorbereiteten Ordners und Budgetfreigabe geprüft.
- 159 Kern- und 142 gezielte Fenstertests bestanden. Beim ersten Hintergrundfenstertest erreichte ein Testprozess das bekannte Zeitlimit beim Beenden. Die Wiederholung bestand. Entwicklungs-ZIP lokal erstellt und gestartet.
- Private GitHub-Testversion v0.7.12 aus Commit b763fc0 bereitgestellt. Start und GitHub-Prüfsumme bestätigt. SHA-256 81AA0576D56E22C59E28DD6ECD06C657484691E08191461BF12994294605CE32.
