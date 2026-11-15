# Aktueller Stand 0.3.0 – 15.11.2026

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
