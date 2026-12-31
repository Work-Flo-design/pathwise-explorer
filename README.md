# PathWise Explorer – Stand 0.8.5

Dateien und Ordner lassen sich mit einem weiteren Klick auf den markierten Namen direkt umbenennen. Ein Doppelklick auf einen rechts angezeigten Ordner wählt ihn in der mittleren Liste aus, wenn er dort sichtbar ist.

Das Einfügen eines Archivordners im geteilten Fenster läuft im Hintergrund mit Status und Abbruchmöglichkeit. PathWise übernimmt beim Export die Windows-Internetmarkierung, räumt temporäre Archivkopien auf und begrenzt die Entpackgrösse. 7-Zip muss unter `Program Files` geschützt installiert sein.

## Stand 0.8.4

Das Symbol im Windows-Infobereich zeigt «PathWise». Sichtbare Ordneransichten aktualisieren sich bei Dateiänderungen. Der Updater kann vorbereitete, signierte Pakete lokal installieren.

## Stand 0.8.3

Das Kontextmenü «Neu» verwendet die in Windows registrierten Einträge. Details zu Updatefehlern findest du unter **Ereignisanzeige → Windows-Protokolle → Anwendung** bei **PathWise Update (1001)**.

## Stand 0.8.2

Archive lassen sich mit vollständigem Pfad im normalen Ordnerverlauf öffnen. Kopieren und Einfügen funktionieren auch zwischen PathWise und geöffneten ZIP-Ordnern im Windows-Explorer. Externe USB-Laufwerke erhalten ein eigenes Symbol und unterstützte lokale Laufwerke bieten «Formatieren …» im Kontextmenü.

## Stand 0.8.1

Beschriftete Schaltflächen zeigen ein passendes Windows-Symbol neben dem Text.

## Stand 0.8.0

Archive per Doppelklick durchsuchen oder mit «Alle extrahieren …» entpacken. Unterstützt werden ZIP, RAR, 7z, TAR und komprimierte TAR-Varianten sowie CAB. Dateien und Ordner lassen sich aus dem Archiv kopieren oder herausziehen. ZIP-basierte Dokumente und technische Container lassen sich über «Inhalt anzeigen» in einem separaten Fenster prüfen.

Für Archivfunktionen wird ein lokal installiertes [7-Zip](https://www.7-zip.org/) benötigt.

## Stand 0.7.22

Unter Einstellungen → Update stehen die drei Update-Modi mit neuen Beschriftungen zur Auswahl.

## Stand 0.7.21

Testpakete prüfen bei eingeschalteten automatischen Updates alle fünf Minuten. Reguläre Builds prüfen alle sechs Stunden.

## Stand 0.7.20

Auch «Ja» in der automatischen Update-Meldung zeigt das Windows-UAC-Schild, wenn die Installation Administratorrechte benötigt.

## Stand 0.7.19

Updates können die Administratorfreigabe auch in geschützten lokalen Programmordnern ausserhalb von „Programme“ anfordern. Die Schaltfläche «Jetzt aktualisieren» zeigt dann das Windows-UAC-Schild.

## Stand 0.7.18

Updates für geschützte Installationen unter Windows „Programme“ können eine Administratorfreigabe für die Installation anfordern. Der Einstellungsdialog wird beim Update sauber geschlossen.

## Stand 0.7.17

Beim Update nach dem Schliessen des letzten Fensters startet PathWise wieder ohne Fenster, sofern der Hintergrundindex aktiviert ist.

## Stand 0.7.16

- Die Suche rechts startet nach 100 ms Eingabepause und zeigt den ersten Trefferstapel sofort an. Der bestehende Suchindex wird weiterverwendet.
- Unter **Einstellungen → Update** lässt sich manuell suchen, herunterladen und aktualisieren. Automatische Updates lassen sich ausschalten, beim Schliessen installieren oder per Popup anbieten. «Nein» überspringt die angebotene Version. «Später» bereitet das Update für das Schliessen des letzten Fensters vor.

Beim ersten Wechsel von 0.7.15 auf 0.7.16 das neue ZIP aus den [offiziellen GitHub-Releases](https://github.com/Work-Flo-design/pathwise-explorer/releases) laden und vollständig entpacken. Vor dem Start der neuen Fassung die alte über das Symbol neben der Uhr vollständig beenden.

## Stand 0.7.15

- Die Fusszeile zeigt die Ordner- und Dateizahlen oder den Suchstatus in derselben Zeile.
- Die Initialisierung des Suchindex läuft im Hintergrund, damit sie den Fensterstart nicht blockiert.

- **Fenster teilen** öffnet drei weitere Bereiche unter der bisherigen Ansicht. Die Trennlinie ist verschiebbar. Navigation und Suche sind unabhängig, die gemeinsame Befehlsleiste folgt der markierten Hälfte.
- Die untere Hälfte beginnt beim ersten Öffnen am oben angezeigten Ort und merkt sich ihren letzten Pfad. PathWise startet mit einer Hälfte.

- Der Suchindex prüft geschützte und gesperrte Pfade mit wachsenden Abständen erneut. Vorübergehende Netzwerkfehler werden schneller geprüft. F5 erlaubt im angezeigten Bereich einen sofortigen neuen Versuch.

- Ordnerwechsel laden die Suchdaten aus SQLite kompakt im Hintergrund. Die SQLite-Suche ist währenddessen verfügbar. Alle Fenster teilen ein Vorladebudget von 500 MiB.

- Die Ersterfassung arbeitet ihre deduplizierte Warteschlange ab, bevor gebündelte Nachabgleiche folgen.

- Unter Einstellungen → Suchindex steht der Status je Laufwerk, Netzwerkadresse und Cloudquelle. Der bestehende SQLite-Index wird weiterverwendet.

- Die Oberfläche startet vor der Hintergrundinitialisierung. Der Schnellzugriff wird nachgeladen, ohne die übrige Navigation abzuwarten.
- Beim Öffnen eines vorhandenen Index werden Cachedateien gemeinsam ermittelt. Die Suche verwendet vorab geprüfte Kindpfade und prüft Namen effizienter.
- Ersterfassung in der vereinbarten Reihenfolge: Benutzerprofil auf C:, restliches C:, weitere interne Laufwerke, externe Laufwerke, Netzlaufwerke, hinterlegte Netzwerkadressen, SharePoint, geschäftliches und privates OneDrive.
- Beim Ziehen verschiebt PathWise innerhalb einer erkannten Quelle und kopiert beim Quellenwechsel. Strg, Umschalt und Alt steuern die Aktion weiterhin direkt.
- Der Ziehzeiger zeigt ein kleines Dateitypsymbol mit 16 logischen Pixeln. Das eigene Aktionskästchen nutzt 18 logische Pixel, entsprechend Faktor 1,5 auf einer Referenz von 12.

Vor dem Versionswechsel PathWise über das Symbol neben der Uhr vollständig beenden. Bestehende Cachedateien werden weiterverwendet. Bei einem neuen Programmordner die gewünschte Autostarteinstellung erneut übernehmen.

Erstellt mit OpenAI Codex · GPT-6.2 Sol · Mittel.

---

# PathWise Explorer – Stand 0.7.5

- **Mehrere Fenster:** „Neues Fenster“, Strg+N, erneuter EXE-Start oder das Tray-Menü. Navigation und Auswahl bleiben pro Fenster getrennt; alle Fenster nutzen denselben Hintergrundindex.
- **Dateiübertragung zwischen Fenstern:** Kopieren, Verschieben und Verknüpfung mit den Windows-Zusatztasten geprüft. Globale Einstellungen und Ordnerpräferenzen werden beim Speichern zusammengeführt.
- **Mehrfach-Eigenschaften:** lesbare Größe plus exakte Byte-Zahl, beispielsweise 1.2 MB (1’234’567 Byte).
- **Knappe Oberfläche:** alle vorgemerkten Textkürzungen, „Verweildauer“, „Standardwerte für den rechten Bereich“ und „Neu aufbauen löscht zuerst den gesamten Cache.“
- **Neue Benutzeranleitung:** klare Abschnitte und Beispiele unter Hilfe. Fenster frei vergrößern/verkleinern, Text scrollen, Schließen bleibt sichtbar.

**136 Kern- und 394 Fenster-/Integrationsprüfungen bestanden (530 insgesamt).** Mehrfensterbetrieb, echter Datei-Drop-Pfad und natives Windows-Dateilistenformat mit eigens angelegten Testdateien geprüft. Hilfe breit/schmal, gekürzte Einstellungen und Byte-Anzeige visuell kontrolliert.

Vor dem Start **0.7.4 über das Symbol neben der Uhr vollständig beenden**. Nach Wechsel des Programmordners den gewünschten Autostart in der neuen Version erneut übernehmen.

Erstellt mit **OpenAI Codex (GPT-6)**. Installer, automatische Updates, eigene Darstellungsprofile und integrierter Papierkorb bleiben zurückgestellt. Projektlizenz vor öffentlicher Veröffentlichung noch festzulegen.

---

# PathWise Explorer – Stand 0.7.4

- **Gemeinsamer Hintergrundindex:** arbeitet standardmäßig auch nach Schließen des Explorer-Fensters weiter. Erneutes Öffnen verwendet denselben Prozess und Index.
- **Symbol neben der Windows-Uhr:** Explorer öffnen, Einstellungen, Indexierung pausieren/fortsetzen und PathWise vollständig beenden.
- **Optionaler Autostart:** unter Einstellungen → Suchindex „Bei Windows-Anmeldung im Hintergrund starten“ aktivieren und übernehmen. Standardmäßig aus, nur für das aktuelle Benutzerkonto, ohne Administratorrechte.
- **Kontrollierbar:** Hintergrundbetrieb deaktivieren; dann beendet Fensterschließen PathWise vollständig. Cachegröße, Pause und Neuaufbau gelten gemeinsam für Fenster und Hintergrund.
- Später verfügbare angebundene Speicherorte ergänzen; erkannte Überwachungslücken im Hintergrund abgleichen. Keine Netzwerkfreigabensuche, keine Cloud-Originaldownloads.
- Im Leerlauf nur den Betriebszustand für das Symbol abfragen; große Indexstatistik erst bei geöffneten Einstellungen berechnen.

**136 Kern- und 379 Fenster-/Integrationsprüfungen bestanden (515 insgesamt).** Echte isolierte Testprozesse prüfen fensterlose Erfassung, Änderungen, Wiederöffnen, gemeinsame Suche, Neuaufbau, Pause/Fortsetzen und vollständiges Beenden. Keine echten Nutzerquellen indexiert und keinen echten Autostart verändert. Einstellungen visuell geprüft.

Vor dem Wechsel von 0.7.3 das alte Fenster schließen. Ab 0.7.4 vor weiteren Versionswechseln über das Symbol neben der Uhr **„PathWise vollständig beenden“** wählen. Nach Verschieben des Programmordners Autostart in der neuen EXE erneut übernehmen.

Bestehender Benutzerindex bleibt erhalten. Details: [Hintergrundindex](docs/HINTERGRUNDINDEX.md). Installer und automatische Updates bleiben zurückgestellt. Erstellt mit **OpenAI Codex (GPT-6)**; Projektlizenz vor öffentlicher Veröffentlichung noch festzulegen.

---

# PathWise Explorer – Stand 0.7.3

- **Direkte Indexsuche:** gespeicherte Ordner werden auch nach Neustart unmittelbar durchsucht. Die Aktualisierung läuft getrennt im Hintergrund; fehlende Cachebereiche werden weiterhin am Speicherort gelesen. F5 erzwingt eine erneute Prüfung, ungeprüfte Cachetreffer sind gekennzeichnet.
- **Indexstatus in Einstellungen:** eindeutige Ordner- und Dateizahlen, Erstlauf/Abgleich/Pause, Verbrauch und Limit. Gleichbleibender Cacheverbrauch ist bei Aktualisierungen normal; das Limit ist kein Füllziel.
- **Mehrfach-Eigenschaften:** vorläufige Indexwerte, danach abbrechbare rekursive Metadatenprüfung mit Dateizahlen und Gesamtgröße. Überlappende Auswahlen einmal zählen, versteckte/Systemdateien einschließen. Keine Cloud-Originaldownloads.
- **Übersichtlichere Fußzeilen:** Gesamtbestand | Auswahl, jeweils Ordner · Dateien · Größe. Bei Suche nur gefundene Ordner/Dateien und läuft/abgeschlossen.
- Lange Kopfzeilentitel auf 20 Textzeichen einschließlich … kürzen, bevor die Suche weichen muss. Vollständiger Pfad bleibt im Tooltip.
- Einstellungen rechtsbündig: **OK · Abbrechen · Übernehmen**, mit bisheriger Wirkung.

**134 Kern- und 355 Fensterprüfungen bestanden (489 insgesamt).** Im synthetischen Test mit 150000 DLL-Treffern: maximale Eingabepause 217 ms, Leeren/Abbruch 28 ms. Einzelner Entwicklungsrechner-Lauf; keine Zeitgarantie für echte Cloud-/Netzwerkzugriffe. Einzel-Eigenschaften weiterhin über Windows.

Bestehenden Index beibehalten, alte Programmversion vor Versionswechsel schließen. Updatefunktion, Installer, eigene Darstellungsprofile und integrierter Papierkorb bleiben zurückgestellt. Erstellt mit **OpenAI Codex (GPT-6)**. Projektlizenz vor öffentlicher Veröffentlichung noch festzulegen.

---

# PathWise Explorer – Stand 0.7.2

- **Größeres Suchfeld:** etwa 360 DIP bevorzugte Breite, gleich hoch wie das Pfadfeld oben. Standardschrift, Lupe ganz rechts und angepasstes Löschkreuz. Bei schmalem Bereich verschwindet die Suche zuerst; bestehende Bereichsmindestbreiten bleiben erhalten.
- **Ordnerfilter mit Zähler:** Bei gesetztem Haken beispielsweise „3 Ordner ausgeblendet“, während der Ermittlung ein Prüfhinweis. Mitte und rechts zählen unabhängig ihre tatsächlich ausgeblendeten Listeneinträge.
- **Ordnerwechsel links/Mitte beendet und leert die Suche**, einschließlich Navigation über .. und Rückkehr zur aktuellen Ordnerliste.
- **Nur im Einstellungsfenster:** Übernehmen speichert und lässt offen, OK speichert und schließt. Abbrechen verwirft noch nicht übernommene Eingaben. Speicherfehler bleiben im Dialog sichtbar.
- **Cache-Diagnose:** Verbrauch und tatsächlich aktives Limit gleichzeitig anzeigen. Unterschiedliche unerreichbare Ordner statt wiederholter Fehlversuche zählen; erholte Quellen entfernen. Schreibfehler mit Fehlercode, erfolgreiche Folge-Schreibvorgänge löschen die alte Fehlermeldung.
- Atomarer Austausch bestehender Cachedateien und passende Lesefreigaben beheben einen nachgestellten Windows-Konflikt bei gleichzeitigen Zugriffen.

Der Suchindex liegt weiterhin unter **%LOCALAPPDATA%\PathwiseExplorer\SearchIndex**, im lokalen Benutzerprofil. Bestehende Indexdaten und Einstellungen werden weiterverwendet. Die Indexierung startet bei geöffnetem Programm automatisch, sofern nicht pausiert. Das Größenlimit ist eine Obergrenze, kein Füllziel.

122 Kern- und 349 Fenster-/Integrationsprüfungen bestanden (471 insgesamt). Kopfzeilen bei schmaler/breiter Ansicht und Einstellungsfenster visuell geprüft; abschließende reine Diagnosebildkorrektur gezielt nachgeprüft. Keine Nutzerdateien verändert.

Alte Version schließen, neue EXE starten. Updateprüfung und Installer bleiben zurückgestellt, Repository privat. Erstellt mit **OpenAI Codex (GPT-6)**.

---

# PathWise Explorer – Stand 0.7.1

- **Große Suchergebnisse bleiben bedienbar:** abbrechbare Sortierung und Summenberechnung im Hintergrund, gebündelte Rückmeldungen mit niedriger UI-Priorität, keine erneuten Listenaufbauten bei unveränderten Treffern. Escape oder × bricht ab und stellt den normalen Ordner wieder her.
- Keine endlosen Suchneustarts durch Dateisystemaktivität. Indexdaten werden weiter nachgeführt; Änderungen an bereits angezeigten Ergebnissen werden mit **„Inhalt geändert – F5 aktualisiert“** kenntlich gemacht.
- **Kompakte Kopfzeilen:** Titel links, Suchfeld und Ordnerfilter rechts in derselben Zeile. Suchfeld zunächst von zwölf auf mindestens zehn Zeichen verkleinern, dann Filterbeschriftung zu „Mit Dateien“, zuletzt Titel mit … kürzen. Bisherige Bereichsmindestbreiten erhalten.
- **Cache in GB:** Regler **0,5–5 GB in 0,5-GB-Schritten**, Zahlenfeld unabhängig davon auch für größere und andere Werte. Verbrauch ebenfalls in GB anzeigen. Standard bleibt 1 GB; vorhandene MB-Einstellungen und Indexdaten bleiben erhalten.
- Verlässliche Änderungsüberwachung verwenden, statt unveränderte überwachte Quellen alle paar Minuten erneut komplett zu lesen. Manifest außerhalb der Suchsperre schreiben.

117 Kern- und 337 Fenster-/Integrationsprüfungen bestanden (454 insgesamt). Nach der abschließenden Abstandskorrektur gezielte Such-/Layoutprüfungen erneut erfolgreich. Mit 150000 künstlichen DLL-Treffern Eingabe und Abbruch geprüft; im letzten gezielten Lauf maximal 74 ms Eingabepause, Abbruch/Ansichtsrückkehr rund 17 ms. Entwicklungsrechnerwerte, keine universelle Geschwindigkeitszusage.

Zum Versionswechsel die alte Anwendung schließen und die neue EXE starten. Kein Cache-Neuaufbau erforderlich. Erste Erfassung und Zugriffe auf langsame Speicher können weiterhin dauern; die Oberflächenbedienung wartet auf diese Arbeit nicht synchron.

C#, WPF und .NET 10 beibehalten. Keine neue Fremdbibliothek. Updateprüfung/Installer weiterhin zurückgestellt, Repository privat. Erstellt mit **OpenAI Codex (GPT-6)**.

---

# PathWise Explorer – Stand 0.7.0

**Die Suche im rechten Bereich ist verfügbar.**

- Namen von Dateien und Ordnern im aktuellen rechten Ordner und seinen Unterordnern durchsuchen; keine Dateiinhalte.
- Suche während der Eingabe nach 250 ms Pause, ohne Groß-/Kleinschreibung. Alle eingegebenen Wörter müssen vorkommen; Platzhalter wie `*.pdf` und `bericht*.docx` sind möglich.
- Links und Mitte wechseln den Suchort bei unverändertem Text. Escape oder × stellt die normale Ansicht wieder her. Ein Trefferordner oder „Übergeordneten Ordner öffnen“ beendet die Suche; am Fundort wird der Treffer markiert.
- In Details erscheint während der Suche die Spalte Speicherort. Gespeicherte Treffer nicht erreichbarer Quellen sind als ungeprüft/offline gekennzeichnet. Laufende und unvollständige Erfassung wird angezeigt.
- Neuer Reiter **Einstellungen → Suchindex**: aktueller Verbrauch, einstellbares Limit **16–65536 MB**, Standard **1024 MB**, automatische Erfassung pausieren, Cache löschen und neu aufbauen.
- Häufig und kürzlich durchsuchte Orte bevorzugt behalten. Verdrängte Daten bei einer Suche direkt nachlesen; ein fehlender Cache ist kein Nachweis fehlender Treffer.
- Nur angebundene Speicherorte, lokale Speicher vor Cloud-/Netzwerkquellen. Keine Suche nach weiteren Netzwerkfreigaben, keine Administratorrechte und keine Cloud-Originaldownloads für den Index.
- Indexierung nur bei geöffnetem Programm; der Index wird beim Neustart wiederverwendet. Cache löschen pausiert automatische Erfassung und baut die aktuelle Suche nicht sofort neu auf.

Der erste Durchlauf großer oder langsamer Quellen kann dauern. Bereits gespeicherte Treffer erscheinen vor ihrer erneuten Prüfung. Netzwerk-/Cloud-Latenzen lassen sich durch einen Cache nicht vollständig vermeiden. Details: [Suchfunktion und Indexcache](docs/SUCHE.md).

C#, WPF und .NET 10 beibehalten; keine neue Fremdbibliothek. Eigene Darstellungsprofile später, Updateprüfung und Installer weiterhin zurückgestellt. Erstellt mit **OpenAI Codex (GPT-6)**. Repository bleibt privat, Projektlizenz vor öffentlicher Veröffentlichung noch festlegen.
Validierung: Release-Build ohne Warnungen oder Fehler. 106 Kern- und 326 Fenster-/Integrationsprüfungen bestanden (432 insgesamt), einschließlich automatischer Indexierung, Verdrängung, Offline-Daten, Suchnavigation, Cache löschen/Neuaufbau und bisheriger Windows-Funktionen. Einstellungsreiter Suchindex zusätzlich gerendert und visuell geprüft. Keine Nutzerdateien verändert.


---

# PathWise Explorer – Stand 0.6.8

- **Optimierung bei gleichem Funktionsumfang:** Statussummen werden bei Auswahländerungen gezielt nachgeführt. Unveränderte Sortierungen verwenden den aktuellen Snapshot erneut, und der Miniaturcache verdrängt einzelne alte Bilder statt alle zugleich zu verwerfen.
- **Mouseover-Wartezeit: 0–3000 ms**, weiterhin Standard 500 ms. Direkte Tastatureingabe zusätzlich zum Regler; jeder ganzzahlige Millisekundenwert ist möglich. Ältere gespeicherte Werte über 3000 ms werden auf 3000 ms begrenzt.
- **Deckkraft: 0–100 %** zusätzlich per Tastatur, weiterhin Standard 75 %. Ungültige oder leere Eingaben verhindern Übernehmen und erhalten eine verständliche Meldung.
- C#, WPF und .NET 10 bleiben bestehen. Keine neue externe Komponente.

Gezielte Messung mit 8000 künstlichen Einträgen: 1000 Statusaktualisierungen rund 2 statt 971 ms. Unveränderte Sortierung erzeugt keinen erneuten Listenaufbau. Messgrenzen und genaue Werte in [docs/PERFORMANCE.md](docs/PERFORMANCE.md); keine allgemeine Geschwindigkeitszusage für Cloud- oder Netzlaufwerke.

Suche rechts für 0.7.0 und eigene Darstellungsprofile bleiben vorgemerkt. Updateprüfung und Installer weiterhin unbefristet zurückgestellt. Erstellt mit **OpenAI Codex (GPT-6)**. Repository bleibt privat; Projektlizenz vor öffentlicher Veröffentlichung noch auswählen.
Validierung: Release-Build ohne Warnungen oder Fehler. 84 Kern- und 313 Fenster-/Integrationsprüfungen bestanden (397 insgesamt), einschließlich großer Ordner in allen Ansichten, Dateiaktionen an eigenen Testdaten, Schnellzugriff und Papierkorb. Eigene Einstellungsansicht zusätzlich gerendert und visuell kontrolliert.


---

# PathWise Explorer – Stand 0.6.7

- Einheitliche Mouseover-Wartezeit links, in der Mitte und rechts: **500 ms** als aktueller und Auslieferungsstandard. Unter **Einstellungen → Darstellung** zwischen 0 und 5000 ms einstellbar, gespeichert und auf 500 ms rücksetzbar. Auch beim Wechsel zwischen Hinweisen wird die gewählte Wartezeit eingehalten.
- Die rekursiven Ordnerfilter verwenden dieselben Regeln für versteckte und Systemdateien wie Anzeige und Zähler. Nur aktuell sichtbare Dateien halten einen Ordnerzweig sichtbar. Versteckte Unterordner werden ebenfalls entsprechend übersprungen.
- Sichtbarkeit umschalten bricht laufende Filter ab und berechnet nur die aktiven Ansichten neu. Ordnerzählungen starten weiterhin erst beim Mouseover. Keine zusätzliche vollständige Indizierung, keine Cloud-Originaldownloads.
- Nicht sicher prüfbare Zweige bleiben sichtbar; unvollständige Zählungen bleiben als solche gekennzeichnet.

System übernehmen folgt weiterhin Windows. Tooltip-Deckkraft und Wartezeit sind unabhängig einstellbar. Eigene Profile bleiben vorgemerkt; Suche rechts ist für 0.7.0 vorgesehen. Updateprüfung und Installer bleiben auf unbestimmte Zeit zurückgestellt.

Erstellt mit **OpenAI Codex (GPT-6)**. Repository unverändert privat; konkrete Projektlizenz vor öffentlicher Veröffentlichung noch festlegen.
Release-Build ohne Warnungen oder Fehler. 77 Kern- und 284 Fenster-/Integrationsprüfungen bestanden (361 insgesamt). Eigene Einstellungsansicht zusätzlich gerendert und visuell kontrolliert; keine Nutzerdateien verändert.


---

# PathWise Explorer – Stand 0.6.6

**Einstellungen haben jetzt zwei Reiter: Allgemein und Darstellung.**

Unter Darstellung stehen die vorhandenen vier Profile und die **Hintergrunddeckkraft der Mouseover-Informationen**. Einstellbar von 0 bis 100 Prozent; Standard bei Auslieferung und bei älteren Einstellungen ohne diesen Wert: **75 % Deckkraft**. Der Wert wird lokal gespeichert. „Auf 75 % zurücksetzen“ stellt den Standard wieder her.

Der Regler verändert ausschließlich den Hintergrund, nicht die Schrift oder den gesamten Tooltip. Die Deckkraft ist ein absoluter Wert und wird nicht zusätzlich mit der Transparenz einer Windows-Designfarbe multipliziert. Dies gilt einheitlich für Dateiinfos, Ordnerzählung und gewöhnliche Hinweise.

**System übernehmen** folgt weiterhin der aktuellen Windows-/WPF-Darstellung. Farben und Schrift bleiben systemgesteuert; die Tooltip-Hintergrunddeckkraft ist davon unabhängig einstellbar.

Eigene Profile und die Bearbeitung vorhandener Profile sind noch nicht enthalten. Sie sind für später vorgesehen; „System übernehmen“ soll dabei mit Ausnahme der Deckkraft unveränderbar bleiben. **Die Suche rechts ist für 0.7.0 vorgemerkt und hat Vorrang vor weiterer Designarbeit.**

Release-Build ohne Warnungen/Fehler. **61 Kern- und 259 Fenster-/Integrationsprüfungen bestanden (320).** Vollständiger Lauf einschließlich bestehender nativer Schnellzugriff-/Papierkorbprüfungen. Eigene Einstellungsansicht zusätzlich gerendert und visuell kontrolliert. Keine Nutzerdateien verändert.

Erstellt mit **OpenAI Codex (GPT-6)**. Updateprüfung und Installer bleiben zurückgestellt.

---

# Vorheriger Stand 0.6.5

- **Je ein Ordnerfilter über Mitte und Rechts:** „Nur Ordner mit Dateien“ blendet ausschließlich Zweige aus, deren kompletter Unterbaum keine Datei enthält. Ordnerketten zu tiefer liegenden Dateien bleiben sichtbar. Dateien rechts und der Navigationsbaum links bleiben erhalten.
- Beide Haken arbeiten unabhängig und sind beim Programmstart ausgeschaltet. Abschalten zeigt die ursprünglichen Einträge wieder; F5 prüft die Verzeichnisse erneut.
- Die Prüfung läuft im Hintergrund und lässt sich durch Abschalten oder Navigation abbrechen. Null-Byte-Dateien sowie versteckte/Systemdateien zählen als vorhandene Dateien. Ihre normale Sichtbarkeitseinstellung bleibt davon unberührt. Nicht erreichbare oder nicht sicher prüfbare Zweige bleiben sichtbar.
- **Einheitliche Tooltip-Position:** Mauszeiger an der unteren linken Kästchenecke; bei Platzmangel obere linke, dann untere rechte und zuletzt obere rechte Ecke. Die Bildschirm-Arbeitsfläche einschließlich mehrerer Monitore und die aktuelle Kästchengröße werden berücksichtigt.

Keine Datei wird durch die Filter verändert. Es werden ausschließlich Verzeichnis-/Dateimetadaten gelesen, keine Originaldateiinhalte oder Thumbnaildaten. Cloudanbieter können dafür Ordnerlisten/Metadaten liefern. Junctions, symbolische Verzeichnislinks und unbekannte Umleitungen werden nicht verfolgt und bleiben als nicht sicher prüfbar sichtbar.

Release-Build ohne Warnungen/Fehler. 61 Kern- und 243 Fenster-/Integrationsprüfungen bestanden (304). Die zusätzliche Desktop-Sichtkontrolle war wegen eines Startfehlers der Automationsumgebung nicht verfügbar; die automatisierten Filter-, Fenster- und Platzierungsprüfungen sind erfolgreich.

Erstellt mit **OpenAI Codex (GPT-6)**. Updateprüfung und Installer weiterhin zurückgestellt.

---

# Vorheriger Stand 0.6.4

Kleine Darstellungskorrektur:
- Spaltenköpfe zeigen beim Hover und Drücken gut lesbare dunkle Schrift auf dem hellen WPF-Hervorhebungshintergrund. Im Kontrastmodus werden Windows-Kontrastfarben verwendet.
- „Hilfe“ hat dieselbe Höhe wie „Einstellungen“. Zusätzliche dekorative Abstände des nativen Menü-Headers werden angeglichen; Menü und Unterpunkte bleiben erhalten.

Prüfung wie vom Nutzer gewünscht begrenzt: Release-Build ohne Warnungen/Fehler und gezielte visuelle Kontrolle der beiden betroffenen Stellen. Keine erneute vollständige Funktionsprüfung. Die folgenden älteren Testzahlen beziehen sich auf ihre jeweilige Version.

Erstellt mit **OpenAI Codex (GPT-6)**. Updateprüfung und Installer bleiben zurückgestellt.

---

# Vorheriger Stand 0.6.3

- **Größere Klickfläche links:** Das gesamte 18 × 18 große Quadrat um den Aufklapppfeil ist anklickbar; das sichtbare Pfeilsymbol bleibt kompakt.
- **Tastaturauswahl im fokussierten Bereich:** Einen Namensanfang eingeben, um den ersten passenden Eintrag zu markieren und sichtbar zu machen. Links/Mitte für Ordner, rechts für Ordner und Dateien. Fehlt „abc“, bleibt der längste passende Anfang „ab“ oder „a“. Nach 1,5 Sekunden Pause, einem Mausklick oder Bereichswechsel beginnt eine neue Eingabe.
- **Hilfe** rechts neben Einstellungen mit einer lokalen Bedienungsanleitung.
- **Über PathWise Explorer** zeigt die installierte Programmversion und Links zum GitHub-Projekt sowie zu den Versionen und Downloads.

**53 Kern- und 227 Fenster-/Integrationsprüfungen bestanden (280).** Release-Build ohne Warnungen oder Fehler. Dateiaktionen ausschließlich an eigenen Testdaten; kein vollständiges Sicherheitsaudit.

**Updateprüfung und Installer bleiben auf unbestimmte Zeit zurückgestellt.** Hilfe/Über lösen keine automatische Internetabfrage aus. GitHub öffnet erst beim Anklicken eines Links.

Die Programmpakete werden zusätzlich unter https://github.com/Work-Flo-design/pathwise-explorer/releases als Test-Releases bereitgestellt. Pakete ab 0.3.0 gehören zu ihren jeweiligen Quellcode-Commits. Ältere Versionen liegen in einem gekennzeichneten Archiveintrag. Das Repository bleibt vorerst privat; keine Änderung seiner Sichtbarkeit.

Erstellt mit **OpenAI Codex (GPT-6)**.

---

# Vorheriger Stand 0.6.2

Die vorgemerkten Bedienungsänderungen sind umgesetzt:

- Bei .exe-Dateien steht **Als Administrator ausführen** direkt unter **Öffnen mit …**.
- **Strg + Mausrad** im rechten Bereich wechselt zwischen Details, Kleinen, Mittelgroßen, Großen und Extra großen Symbolen. Nach oben vergrößern, nach unten verkleinern; die Ansicht wird wie die manuelle Auswahl je Ordner gespeichert. Normales Scrollen bleibt erhalten.
- In Details scrollen Spaltenköpfe und Zeilen horizontal gemeinsam. Der Scrollbalken erscheint nur, wenn die tatsächliche Spaltenbreite den sichtbaren Bereich überschreitet; unnötige anfängliche Scrollstrecken werden entfernt.
- Tooltips in allen vier Symbolansichten zeigen den vollständigen Namen, Dateigröße und Änderungsdatum. Bei Bildern kommt die Originalauflösung hinzu, wenn Windows sie bereitstellt. Bei Ordnern wird keine erfundene Dateigröße angezeigt.
- **Darstellung nur unter Einstellungen:** Die doppelte Designauswahl in der Kopfleiste wurde entfernt. System, Hell, Dunkel und Kontrastreich bleiben im Einstellungsfenster verfügbar.

Bildauflösung wird beim Öffnen des Tooltips im Hintergrund aus Windows-Dateieigenschaften gelesen. Für Cloud-Pfade ausschließlich schnell verfügbare Metadaten abfragen, ohne Originaldownload; fehlen sie, zeigt der Tooltip die Basisangaben. Originalauflösung und Miniaturgröße werden nicht verwechselt. Keine neue Bibliothek.

**Release-Build: 0 Warnungen, 0 Fehler. 41 Kern- und 206 WPF-/Integrationsprüfungen bestanden (247).** Vollständiger Lauf einschließlich nativer Schnellzugriff-/Papierkorbprüfungen. Dateiaktionen ausschließlich mit eigenen Testdaten; vorhandene Anheftungen wiederhergestellt. Kein vollständiges Sicherheitsaudit.

Erstellt mit **OpenAI Codex (GPT-6)**. Frühere Versionsabschnitte beschreiben den Verlauf und werden durch den aktuellen Stand ergänzt.

---

# Vorheriger Stand 0.6.1

**Korrektur für große Ordner:** Symbolansichten laden beim Scrollen wieder weitere Einträge und Miniaturen. Wiederverwendete Einträge werden zuverlässig mit der sichtbaren Liste verbunden; Bildabrufe starten nach dem Einblenden erneut.

**Bessere Dateitypsymbole:** Dateien ohne Vorschau und Ordner verwenden die passenden großen Windows-Symbole aus den Systembildlisten (bis 256 Pixel), statt ein 16-Pixel-Bild zu vergrößern. Abfrage nach Dateityp und Größe, ohne das Original zu öffnen. Die Qualität bleibt durch die vom jeweiligen Programm bereitgestellten Iconressourcen begrenzt. Eigene Rückfallsymbole sind skalierbare WPF-Geometrien; fremde Symbole werden nicht kopiert oder umgezeichnet.

Regressionstest mit **8000 synthetischen Bildeinträgen** in allen vier Symbolansichten: Mausrad, wiederholtes Scrollen, Seitenwechsel, Sprünge in die Mitte und ans Ende sowie Zurückscrollen. Geprüft werden tatsächlich sichtbare Einträge und Bildbindungen, nicht nur interne Generatorobjekte. Zusätzlich native 48-/256-Pixel-Icons und die Darstellung ohne Vorschau. Details und alle Einstellungen aus 0.6.0 bleiben erhalten. Release-Build ohne Warnungen/Fehler; **41 Kern- und 178 Fenster-/Integrationsprüfungen bestanden (219)**. Technische Ergebnisse siehe docs/STAND.md.

Erstellt mit **OpenAI Codex (GPT-6)**. Kostenloses Projekt; konkrete Open-Source-Lizenz weiterhin vor öffentlicher Veröffentlichung auszuwählen.

---

# Vorheriger Stand 0.6.0

Kostenloser, künftig quelloffener Datei-Explorer für Windows 11. Erstellt mit **OpenAI Codex (GPT-6)**.

- **Einstellungen:** globale Vorgaben für Ansicht, Sortierung und Design. Ansicht/Sortierung je Ordner werden bei Änderung im Hauptfenster separat gespeichert; **Ordner zurücksetzen** entfernt dessen Abweichungen.
- Fünf Ansichten rechts: **Extra große Symbole, Große Symbole, Mittelgroße Symbole, Kleine Symbole, Details**. Die drei größeren Ansichten zeigen verfügbare Inhaltsminiaturen. Kleine Symbole und Details zeigen Dateitypsymbole. Dateiendungen bleiben Bestandteil des Namens.
- Fenstergröße, maximierter Zustand samt Wiederherstellungsgröße und Breiten aller drei Bereiche werden lokal gespeichert. Ohne gespeicherte Bereichsbreiten gilt links:Mitte:rechts **1:1:2** (25/25/50 Prozent der verfügbaren Inhaltsbreite). Bestehende Einstellungen werden übernommen.
- Versteckte und Systemdateien sind getrennt für die Sitzung einblendbar und nach jedem Neustart wieder ausgeblendet.
- Zuerst Dateitypsymbol, danach asynchrone Windows-Miniatur. Abrufe nur für sichtbare Einträge, maximal zwei parallel und begrenzter Speichercache. Kein vollständiger Cloud-Originaldownload als Rückfall. Ohne geeignete Miniatur bleibt das Icon.

Cloudminiaturen verwenden den Windows-Cache und registrierte Cloudanbieter. Eine eigene Online-OneDrive-JPEG-Testkopie blieb vor und nach erfolgreichem Abruf online-only. Nicht alle Dateitypen und Business-/SharePoint-Konfigurationen wurden einzeln geprüft. Office/PDF/Video verwenden die Miniaturen installierter Windows-Anbieter; keine vollständige Dokumentvorschau.

**Prüfung:** Release-Build ohne Warnungen/Fehler, **41 Kern- und 141 Fenster-/Integrationsprüfungen bestanden (182)**, einschließlich nativer Schnellzugriff-/Papierkorbtests. Separat vier erfolgreiche Cloud-Nachweise. Nur eigene Testdaten verändert. Kein vollständiges Sicherheitsaudit.

Das Archiv vollständig entpacken und **PathwiseExplorer.exe** öffnen. Alle Dateien zusammen lassen; .NET 10 Windows Desktop Runtime erforderlich. Vorhandener gemeinsamer Schnellzugriff und Papierkorbbedienung aus 0.5.1 bleiben erhalten. Einstellungen/Ordnerpfade liegen ausschließlich in der lokalen Benutzerkonfiguration, niemals in besuchten Ordnern oder im Auslieferungsarchiv.

Die folgenden Abschnitte beschreiben den bisherigen Entwicklungsverlauf; ihre früheren Warteschranken und Angaben zu noch fehlenden Ansichten sind durch 0.6.0 ersetzt. Aktuelle technische Details: docs/STAND.md. Die Projektlizenz bleibt vor öffentlicher Veröffentlichung auszuwählen.

---

# Pathwise Explorer

Kostenloser, künftig quelloffener Datei-Explorer für Windows 11 mit drei Bereichen.

## Vorheriger Stand 0.5.1 – Papierkorb umordnen ohne Öffnen

Ein einfacher Klick auf „Papierkorb“ markiert den Eintrag. Mit gedrückter linker Maustaste lässt er sich in der Quellenliste umordnen; das Loslassen öffnet kein Fenster. Öffnen erfolgt erst per **Doppelklick**, **Enter** oder **„Öffnen“ im Kontextmenü**. Mitte/rechts behalten ihren bisherigen Ordnerinhalt.

Korrigiert wurde das vorzeitige Öffnen bereits beim Auswählen bzw. Drücken auf den Eintrag, das den Beginn einer Ziehaktion verhinderte.

Release-Build ohne Warnungen/Fehler; **35 Kern- und 108 WPF-/Integrationsprüfungen bestanden (143)**. Geprüft wurden Auswahl, MouseDown/Up, Umordnungsfunktion, Doppelklick, Enter, Kontextmenü und der echte Windows-Papierkorb-Aufruf. Vorhandene Papierkorbinhalte bleiben unverändert. Die zusätzlichen nativen Schnellzugriff-Anheftungstests von 0.5.0 wurden für diese Papierkorbkorrektur nicht erneut aktiviert.

Erstellt mit **OpenAI Codex (GPT-6)**. 0.6.0 bleibt bis zum Nutzertest der aktuellen 0.5.x-Version und ausdrücklicher Freigabe zurückgestellt.

## Vorheriger Stand 0.5.0 – Gemeinsamer Windows-Schnellzugriff

Die bisherigen fest vorgegebenen Favoriten sind vollständig durch den **Windows-Schnellzugriff** ersetzt. PathWise zeigt nur tatsächlich angeheftete Dateisystemordner an. Häufig/zuletzt verwendete Einträge werden nicht als Anheftungen übernommen. Die üblichen Benutzerordner bleiben zusätzlich unter „Dieser PC“ erreichbar; im Schnellzugriff erscheinen sie nur bei tatsächlicher Windows-Anheftung.

- Startansicht, linker Eintrag und Toolbarbutton verwenden dieselbe Windows-Liste.
- Rechtsklick auf einen einzelnen Ordner: „An Schnellzugriff anheften“ bzw. „Von Schnellzugriff lösen“.
- Anheften/Lösen wirkt auf die gemeinsame Windows-Liste. Es werden keine Dateien verschoben oder gelöscht.
- Änderungen aus dem Windows Explorer werden bei erneutem Aktivieren von PathWise, mit F5 und bei aktivem PathWise-Fenster etwa alle fünf Sekunden abgeglichen. In Windows gegebenenfalls ebenfalls aktualisieren.
- Bereits aufgeklappte Quellen bleiben beim Abgleich erhalten. Eine laufende Ordnernavigation wird nicht durch ältere Abfragen überschrieben.
- Keine zusätzliche PathWise-Anheftungsliste und keine direkten Änderungen an Windows-Jump-List-Dateien.

Die Integration verwendet auf dem Zielsystem vorhandene Windows-Shell-Eigenschaften und -Befehle. Die konkreten Schnellzugriff-Bezeichner sind nicht als vollständige versionsunabhängige Verwaltungs-API dokumentiert; zukünftige Windows-Änderungen können Anpassungen erfordern. Fehler werden angezeigt, statt eine lokale Ersatzliste vorzutäuschen. Virtuelle Shell-Orte ohne Dateisystempfad werden derzeit nicht als angeheftete Ordner dargestellt.

Erstellt mit **OpenAI Codex (GPT-6)**. Release-Build ohne Warnungen/Fehler. **35 Kern- und 109 WPF-/Integrationsprüfungen bestanden (144)**, einschließlich realem Anheften/Lösen ausschließlich eines eigenen Testordners, Erhalt der vorherigen Windows-Anheftungen und erneutem Papierkorb-Aufruf.

Version **0.6.0 mit Einstellungen, Ansichten und Miniaturen beginnt erst nach Nutzertest und ausdrücklicher Freigabe von 0.5.0**. Papierkorb 0.4.0 wurde vom Nutzer erfolgreich getestet.

## Vorheriger Stand 0.4.0 – Windows-Papierkorb

Links gibt es den eigenen Eintrag **Papierkorb** mit dem Windows-Papierkorbsymbol. Ein Klick öffnet den nativen Windows-Papierkorb in einem eigenen Fenster. Im Kontextmenü steht „Öffnen“. Die bisherige Ordneransicht und Navigation in PathWise bleiben erhalten. Der Eintrag ist kein gewöhnlicher Dateiordner und nimmt keine Datei-Drops an.

Die Papierkorbinhalte selbst werden in dieser Version ausschließlich im Windows-Fenster bedient. Eine spätere Einbettung in PathWise ist vorgesehen.

Erstellt mit **OpenAI Codex (GPT-6)**. Build ohne Warnungen/Fehler; 35 Kern- und 91 Fenster-/Integrationsprüfungen erfolgreich (126 insgesamt, einschließlich des ausdrücklich aktivierten echten Windows-Papierkorb-Aufrufs). Die automatisierten Tests leeren den Windows-Papierkorb nicht und verändern seine Inhalte nicht.

Reihenfolge der nächsten Etappen: **0.5.0 gemeinsamer Windows-Schnellzugriff**, danach **0.6.0 Einstellungen und Ansichten**. Beide Etappen beginnen erst, nachdem der Nutzer 0.4.0 getestet und die Fortsetzung freigegeben hat. Die bisherigen Favoriten und die Detailsansicht bleiben in 0.4.0 deshalb auf dem bisherigen Stand.

## Vorheriger Stand 0.3.0 – Windows-Design und Bedienung

Erstellt mit **OpenAI Codex (GPT-6)**. Diese Angabe bezeichnet die für Version 0.3.0 ausgewiesene Modellfamilie; eine genauere Modellvariante oder Build-ID ist in dieser Sitzung nicht verlässlich verfügbar.

Neu in 0.3.0:

- „System übernehmen“ verwendet das Windows-Fluent-Design und reagiert auf Änderungen der Windows-Personalisierung, einschließlich Hell/Dunkel, Akzent und Kontrast. Hell, Dunkel und Kontrastreich bleiben ausdrücklich auswählbar. Systemschrift und Systemschriftgröße werden über dynamische WPF-Systemressourcen bezogen. Nicht jede Windows-/Explorer-spezifische Anpassung ist als allgemeine Systemvorgabe verfügbar.
- Beim Laden bleiben die bisherigen Inhalte mit ihren aktiven Designfarben sichtbar. Dateiaktionen auf diesen alten Inhalten sind bis zum Abschluss gesperrt.
- OneDrive-/SharePoint-Quellen verwenden, soweit vorhanden, die registrierten Windows-Namespace-/Providericons. Es werden keine fremden Icondateien mitgeliefert und keine Dokumentinhalte heruntergeladen.
- Links kein horizontaler Scrollbalken; lange Namen enden mit Auslassungspunkten.
- Ein Klick auf freie Fläche rechts hebt die Auswahl auf. Spaltenköpfe und Scrollleisten behalten ihre Funktion.
- Freigegebenes Logo ohne Schrift mit grünem Lämpchen als Oberflächen-, Fenster- und EXE-Icon.

Validierung: Release-Build ohne Warnungen/Fehler; **35 Kernprüfungen und 82 WPF-/Integrationsprüfungen bestanden (117 insgesamt)**. Dateiaktionen wurden ausschließlich mit eigens erzeugten Testdaten geprüft. Echte Personalisierungswechsel während der Benutzung und die konkreten Business-/SharePoint-Registrierungen sollten zusätzlich auf dem Zielrechner geprüft werden. Kein vollständiges Sicherheitsaudit.

Bereits umgesetzt:

- Links: Baumstruktur mit Favoriten, bekannten Benutzerordnern und Laufwerken. Registrierte OneDrive-/SharePoint-Synchronisierungsordner werden, soweit ermittelbar, hinzugefügt.
- Mitte: nur Unterordner des aktuellen Ortes.
- Rechts: Ordner und Dateien mit vollständiger Dateiendung, Typ, Größe und Änderungsdatum.
- Einfachklick in der Mitte zeigt Inhalt rechts; Doppelklick navigiert in den Ordner.
- Doppelklick rechts öffnet einen Ordner oder eine Datei mit dem Windows-Standardprogramm.
- Zurück, Vorwärts, eine Ebene höher, bearbeitbare Adressleiste und Aktualisieren.
- Start bei den Favoriten; zunächst Desktop, Dokumente, Downloads, Bilder, Musik und Videos, soweit vorhanden. Die angehefteten Favoriten des Windows Explorers werden noch nicht übernommen.
- Mehrfachauswahl rechts; veränderbare Bereichsbreiten.
- Versteckte und Systemdateien bleiben ausgeblendet. Das Einblenden folgt später.
- System-, helles, dunkles und kontrastreiches Farbschema; Fenstergröße, Bereichsbreiten und Design werden lokal gespeichert.
- Ordnerlesen im Hintergrund mit Schutz vor veralteten Ergebnissen bei schneller Navigation.
- Der Favoriten-Button entfernt nur die bisherige Markierung links und zeigt Favoriten in Mitte und rechts.
- In der Mitte steht immer zuerst „..“. Doppelklick oder Enter navigiert zum übergeordneten Ordner; am Laufwerksstamm zu den Favoriten.
- Rechts sortieren nach Name, Dateityp, Größe, Erstellungs- oder Änderungsdatum; auf-/absteigend. Bedienung über Spaltenköpfe oder Auswahl oben. Ordner bleiben vor Dateien.
- Kontextmenüs für Öffnen, Öffnen mit, Ausschneiden, Kopieren, Einfügen, Löschen, Umbenennen, neuer Ordner, ZIP, Pfad kopieren und Eigenschaften. Bei EXE-Dateien zusätzlich als Administrator ausführen.
- Schnellaktionen und Tastenkürzel: Strg+C/X/V, F2, Entf, Umschalt+Entf, Strg+Umschalt+N und Alt+Enter.
- Drag-and-drop von Dateisystemobjekten zwischen Mitte/rechts und kompatiblen Windows-Anwendungen: Strg kopiert, Umschalt verschiebt, Alt oder Strg+Umschalt erzeugt echte Verknüpfungen. Ohne Zusatztaste: gleiche Laufwerks-/Freigabewurzel verschiebt, unterschiedliche kopiert.
- Dateiaktionen erfolgen über die Windows-Shell mit ihren Konflikt-, Fortschritts- und Abbruchdialogen. Löschen fragt zunächst in der App nach. Normalerweise Papierkorb, Umschalt+Entf endgültig. Laufwerkswurzeln sind für Dateiaktionen gesperrt.
- Nach Dateiaktionen bleiben die Auswahl in der Mitte, der rechte Vorschauort und aufgeklappte Baumknoten erhalten. „..“ markiert nach dem Hochgehen den gerade verlassenen Ordner in der Mitte.
- Ein Klick auf eine freie Stelle in der mittleren Liste entfernt die Auswahl und zeigt rechts wieder den aktuellen Ordnerinhalt. Scrollleisten sind davon ausgenommen.
- Verschieben in denselben Ordner ist eine wirkungslose Aktion ohne Überschreibdialog. Kopieren in denselben Ordner erzeugt Namen wie „Datei (1).jpg“, „Datei (2).jpg“ und erhält die vorhandenen Dateien.
- Datei- und Ordnersymbole stammen aus der lokal registrierten Windows-Shell-Zuordnung. Sie werden im Hintergrund pro Dateityp geladen und zwischengespeichert, ohne Dokumentinhalte zu lesen. Individuelle eingebettete EXE-Symbole, Verknüpfungsziel-Symbole und benutzerdefinierte Ordnersymbole sind noch nicht enthalten.

Noch nicht umgesetzt: Such-/Filterfunktionen, weitere Ansichten, Miniaturansichten, frei verwaltbare Favoriten, OneDrive-Status und Cloud-Aktionen, vollständige Netzwerk-/Shell-Integration, eigener Rückgängig-Button, Installer und Updates. Cloud-Spezialfunktionen und Zugänglichkeit benötigen weitere Tests auf dem Zielsystem.

Einschränkungen: Virtuelle Drag-and-drop-Objekte ohne Dateisystempfad werden nicht übernommen. Bei ungewöhnlichen Volume-Mountpoints oder mehreren Namen für dasselbe Laufwerk kann die automatisch gewählte Aktion abweichen; die Zusatztasten bestimmen die Aktion explizit. ZIP-Erstellung überschreibt keine vorhandenen Archive und folgt nicht rekursiv in umgeleitete Verzeichnisse. Eigenschaften und Öffnen mit sind bislang auf eine ausgewählte Datei bzw. einen Ordner beschränkt. Die Interaktion mit externen Programmen, die Papierkorb-Fallbackdialoge und UAC brauchen noch manuelle Zielsystemtests.

## Starten

Das Programmarchiv vollständig entpacken und PathwiseExplorer.exe doppelklicken. Dateien im entpackten Ordner zusammen lassen. Die Anwendung benötigt die .NET 10 Windows Desktop Runtime; bei Installation des passenden SDK/Visual Studio ist diese normalerweise bereits vorhanden.

## Entwickeln

Windows 11 und .NET 10 SDK 10.0.404 oder ein kompatibles Patchupdate sind erforderlich. PathwiseExplorer.sln in Visual Studio öffnen und Pathwise.App als Startprojekt verwenden.

Alternativ:

```powershell
dotnet restore PathwiseExplorer.sln --configfile NuGet.Config
dotnet build PathwiseExplorer.sln -c Release --no-restore
dotnet run --project src/Pathwise.App --no-restore
```

NuGet.Config enthält absichtlich keine Paketquellen: Der Prototyp benötigt keine zusätzlichen NuGet-Pakete. Bei späterer Bibliotheksauswahl Quellen und Lizenzprüfung gezielt ergänzen.

## Prüfungen

```powershell
dotnet run --project tests/Pathwise.Checks -c Release
```

Das erzeugte Programm kann mit --self-test gestartet werden. Es prüft sein Fenster und native Dateiaktionen anhand eigener Testdaten in einem eindeutig benannten Unterordner von work neben der EXE, schreibt window-checks.txt neben die EXE und schließt sich anschließend. Löschtests erfolgen ausschließlich an zuvor erstellten Kopien; die ursprüngliche Testdatei wird auf unveränderten Inhalt geprüft. Bei einem Fehler wird ein Exitcode ungleich null gesetzt. --smoke-test prüft ausschließlich den Fensterstart. Beide Testmodi speichern keine Benutzereinstellungen.

Weitere Details: docs/ANFORDERUNGEN.md und docs/STAND.md.

## Lizenz und Komponenten

Der Quellcode steht unter der [Pathwise Explorer Source License](LICENSE). Private und geschäftliche Nutzung sind kostenlos erlaubt. Das Programm, Teile des Codes und abgeleitete Fassungen dürfen kostenlos weitergegeben werden. Ihr Verkauf und ihre Aufnahme in kostenpflichtige Pakete sind untersagt. Abgeleitete Fassungen verwenden einen eigenen Produktnamen und ein eigenes Logo. Die Namen der ursprünglichen Mitwirkenden dürfen nicht als Hersteller- oder Empfehlungsangabe verwendet werden. Die [Komponentenhinweise](THIRD_PARTY_NOTICES.md) beschreiben die verwendeten Plattformkomponenten.

Repository: https://github.com/Work-Flo-design/pathwise-explorer



## Bedienungsergänzungen 0.2.3

Ein einfacher linker Mausklick auf .. ändert weder die bisherige Mittelmarkierung noch den rechten Inhalt. Doppelklick navigiert nach oben. Hover- und Auswahlfarben sind für Baum und beide Listen vereinheitlicht, einschliesslich inaktiver Auswahl. Die Statusleiste zeigt direkte Dateigesamtgrössen und bei Dateiauswahl zusätzlich Anzahl und Auswahlgrösse. Ordnerauswahl wird getrennt genannt; Verzeichnisgrössen werden nicht als Dateigrösse ausgegeben.

Nach einer halben Sekunde Verweilen auf einem normalen Ordner in der Mitte erscheint eine rekursive Zählung, ohne Grössen. Die Hintergrundzählung ist abbrechbar, auf zwei gleichzeitige Läufe begrenzt und besitzt ein kooperatives Zeitbudget. Versteckte/Systemeinträge und umgeleitete Verzeichnisse werden nicht durchlaufen; unvollständige Ergebnisse werden ausdrücklich gekennzeichnet. Es werden keine Dateiinhalte gelesen oder Cloud-Dateidownloads angefordert.


## Quellen und Layout 0.2.4

Links dient Drag-and-drop ausschliesslich dem Umordnen kompletter Hauptquellen. Favoriten, Dieser PC, Laufwerke als Gruppe, Netzwerkadressen sowie einzelne OneDrive-/SharePoint-Hauptquellen lassen sich vor/nach anderen Hauptquellen einordnen. Unterordner und einzelne Laufwerke sind keine Dragquellen. Dateisystem-Drops werden links nicht angenommen. Die Reihenfolge wird in lokalen Einstellungen gespeichert.

Die rechte Zeilenfläche endet an der letzten Informationsspalte und folgt manuellen sowie automatischen Breitenänderungen. Spaltenköpfe und ihre Ziehgriffe können keinen Datei-Drag mehr starten. Drei proportionale Inhaltsbereiche mit expliziten Mindestbreiten halten die Trennlinien im Fenster. Kompakte Zeilen mit drei Pixeln oberem/unterem Innenabstand. Navigationssymbole werden für bekannte Ordner, Laufwerke und registrierte Quellen asynchron von Windows geladen; bei fehlender Shell-Ausgabe bleibt ein Rückfallsymbol.
