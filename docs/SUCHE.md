# Suche und Indexcache 0.7.3

Stand: 18.11.2026.

## Wiederholungsfristen ab 0.7.13

- Zugriffsverweigerungen werden nach einem Tag erneut geprüft. Bei weiteren Fehlern wächst die Frist auf zwei, vier und höchstens sieben Tage.
- Sperr- und Freigabeverletzungen beginnen bei fünf Minuten und werden bis höchstens vier Stunden gestaffelt. Erkannte Netzwerkfehler werden nach einer Wartezeit von 30 Sekunden wieder in den Abgleich aufgenommen, sobald die Ersterfassung abgeschlossen ist. Die Fristen sind früheste Zeitpunkte für erneute Prüfungen.
- Fristen gelten pro Pfad und bleiben beim Neustart erhalten. Kann nur eine einzelne Datei nicht gelesen werden, verarbeitet der Index die übrigen Einträge dieses Ordners. F5 hebt die Fristen für den angezeigten Bereich auf. Cache löschen oder neu aufbauen verwirft die Fristen.

## Bedienung

Das Suchfeld steht über dem rechten Dateibereich. Strg+F fokussiert es. Ohne echten Ordner, beispielsweise im virtuellen Schnellzugriff, ist es deaktiviert; zuerst einen Ordner wählen. Der Suchort ist immer der aktuelle rechte Ordner, einschließlich seiner sichtbaren Unterordner. Namen und Erweiterungen werden durchsucht, keine Dokumentinhalte und keine vollständigen Pfade.

Normale Wörter sind beliebige Namensbestandteile; mehrere Wörter werden mit UND verknüpft. Groß-/Kleinschreibung wird ignoriert. Wörter mit * oder ? werden als Muster für den gesamten Namen ausgewertet: *.pdf, bericht*.docx. Keine unscharfe Suche oder Windows-AQS-Syntax.

250 ms Eingabepause startet die Suche; Enter startet sofort. Veraltete Aufträge und Oberflächenrückmeldungen werden verworfen. Treffer erscheinen fortlaufend, Rückmeldungen werden gebündelt. Laufende Erfassung, Prüfung alter Daten und nicht erreichbare/geschützte Bereiche werden ausdrücklich unterschieden. Details erhält die Spalte Speicherort; ungeprüfte/offline Treffer tragen einen entsprechenden Zusatz.

Ein Ordnerwechsel links oder in der Mitte beendet die Suche und leert das Eingabefeld. Escape oder × stellt die vorherige Ordnerliste her. Trefferordner öffnen beendet die Suche. „Übergeordneten Ordner öffnen“ beendet sie, navigiert zum Fundort und markiert den Treffer. Bestehende Sortierung, Ansichten, Miniaturen, Auswahl und Dateiaktionen auf vollständigen Trefferpfaden bleiben bestehen.

Hidden-/Systemattribute werden bei der Erfassung gespeichert, bei der Suche gemäß Sitzungsschaltern gefiltert. Versteckte Unterbäume werden entsprechend nicht durchsucht. Null-Byte-Dateien zählen als Dateien.

## Speicher und Priorisierung

Eigenständiger Namens-/Metadatenindex unter %LOCALAPPDATA%/PathwiseExplorer/SearchIndex, pro Windows-Benutzer. Keine Zugangsdaten oder Dokumentinhalte. Nutzungszähler und letzter Suchzugriff pro Verzeichnis, keine gespeicherten Suchbegriffe.

Persistente JSON-Verzeichnissätze mit atomarem Dateiaustausch und Manifest. Kein Paket-/Lizenzzuwachs. Ein eigener Index ermöglicht die vereinbarte Verdrängungsregel auch für angebundene Netzwerk-/Cloudpfade, unabhängig von der konfigurierten Abdeckung des Windows-Suchdiensts. Nur Windows/.NET-Schnittstellen verwenden.

Der Reiter Suchindex zeigt Verbrauch und Limit in GB (1024-basierte Einheiten), Standard 1 GB. Regler 0,5..5 GB in halben GB-Schritten; freie Zahleneingabe unabhängig vom Reglerlimit, Punkt/Komma möglich. Bestehende ganze MB intern zur Kompatibilität erhalten; technischer Bereich 16 MB bis Int32.MaxValue MB. Limit berücksichtigt Datensatzdateien und reservierten Manifestbedarf; der angezeigte Verbrauch enthält das geschriebene Manifest. Dateisystem-Verwaltungs-/Blockbelegung und kurzfristige atomare Schreibdateien kommen technisch hinzu. Bei Speicherfehlern direkte Suche weiter ermöglichen und den Cachefehler anzeigen.

Bei Platzbedarf zuerst nie gesuchte Datensätze, dort ältere zuerst, entfernen. Für verwendete Datensätze kombinierten Häufigkeits-/Aktualitätswert verwenden: log2(Zugriffe+1) minus Alter in Tagen / 7. Verdrängung gilt auch für den RAM-Cache. Ein Satz oberhalb des verfügbaren Budgets wird direkt durchsucht und nicht dauerhaft gespeichert. Zusätzlicher RAM-Cache höchstens 128 Verzeichnissätze und geschätzte 32 MiB Eintragsdaten.

Ein kompaktes Trigramm-Bloomfilter je Verzeichnis schließt unmögliche Namenskandidaten vor dem Laden der vollständigen Dateiliste aus. Es kann zusätzliche Kandidaten zulassen, darf echte Treffer niemals ausschließen. Verzeichnisreferenzen im Manifest erhalten die vollständige Traversierung. Kurze Wörter/Muster ohne verwertbare Trigramme prüfen vollständige Namenslisten.

Fehlende oder verdrängte Cachebereiche immer direkt lesen. Unzugängliche Quellen mit gespeicherten Daten als ungeprüft/offline anzeigen, ohne Daten als aktuell zu behaupten. Ohne Cache und ohne erreichbare Quelle unvollständige Suche anzeigen.

## Hintergrundarbeit und Aktualität

Beim normalen Start bekannte angebundene Pfade aus Navigation/Schnellzugriff/Laufwerken erfassen, außerdem ausdrücklich hinterlegte UNC-Ziele der lokalen Netzwerkverknüpfungen. Kein Server-, Freigabe- oder Netzwerkscan. Lokale Quellen zuerst, registrierte Cloudquellen später, Netzwerkquellen zuletzt. Es wird nicht behauptet, die physische Geschwindigkeit jedes SSD-/HDD-Geräts zu messen.

Ein gedrosselter Hintergrunddurchlauf; maximal zwei Vordergrundsuchaufträge. Dateisystembeobachter für überlappende Wurzeln zusammenfassen und außerhalb der UI einrichten. Änderungsereignisse pro Elternordner bündeln, auch während Pause. Umbenannte/gelöschte Verzeichnisse und Beobachterfehler invalidieren die betroffenen Bereiche.

Cache nach Programmneustart vor seiner Live-Prüfung für frühe Treffer verwenden, danach direkt überprüfen. Validierte, verlässlich überwachte Datensätze bis zur gemeldeten Änderung verwenden. Für nicht überwachte bzw. ausgefallene Quellen nach zwei Minuten erneut prüfen und gespeicherte Bereiche etwa alle fünf Minuten im Hintergrund abgleichen. Fertige Suchergebnisse bei Dateiänderungen mit F5-Hinweis markieren, statt die gesamte Suche automatisch neu zu starten. Bei einer vollständigen Suchabfrage unbekannte Bereiche direkt lesen. F5 invalidiert den Suchbereich. Nicht mehr gespeicherte Bereiche nicht ständig über einen automatischen Vollscan neu aufbauen.

Die automatische Erfassung läuft nur bei geöffnetem Programm. Pause stoppt die automatische Erfassung, eine ausdrücklich gestartete Suche darf weiter lesen/speichern. Cache löschen wirkt sofort, pausiert automatische Erfassung und verändert keine Originale; die nächste Suchanfrage darf benötigte Daten erneut speichern. Neu aufbauen leert den Index und startet die bekannten Quellen erneut.

Junctions und symbolische Verzeichnislinks nicht verfolgen. Erkannte Cloud-Verzeichnisplatzhalter ausschließlich über Namen-/Attributmetadaten behandeln, keine Datei-/Streamöffnung und keine Originalhydrierung für Suche/Indexierung. Native blockierende Netzwerkaufrufe können erst nach Rückkehr auf einen Abbruch reagieren; die Oberfläche bleibt unabhängig davon bedienbar.

## Prüfung und Messgrenzen

Eigene synthetische Dateien/Ordner, keine Nutzerbestände verändert. Prüfen: Wort-/Mustersuche, Hidden-/Systemregeln, rekursive Vollständigkeit, Absage alter Suchanfragen, Neustart, Offline-Treffer, geänderte/gelöschte Dateien, automatische Beobachtung, Größenlimit, Nutzungsvorrang und Vermeiden von Verdrängungs-Neuaufbauschleifen.

Größerer lokaler Test: 2002 künstliche Dateien, absichtlich 64 KiB Cache; vollständige Suche trotz Verdrängung ca. 164–178 ms. Fünf warme Suchläufe mit ausreichendem Cache zusammen ca. 34–39 ms. Einzelne Entwicklungsrechner-Läufe, ohne statistische Aussage oder Zusage für echte Netzwerk-/Cloud-Latenzen.

## Anpassung 0.7.1 (18.11.2026)

- Breite Suche nach .dll blockierte durch wiederholte UI-Sortierung/Listenaufbau und ereignisgesteuerte Suchneustarts. Trefferaufbereitung nun im Hintergrund, kooperativ abbrechbar und Eingaben gegenüber Rückmeldungen priorisiert. Keine erneute Gesamtanzeige bei bloßen Fortschrittsänderungen.
- Fertige Ergebnisse bleiben bei Dateiänderungen stabil; Status fordert F5 zum Aktualisieren an. Automatische Indexnachführung bleibt bestehen. Nicht überwachte oder ausgefallene Quellen weiterhin verifizieren; gesund überwachte Bereiche nicht zyklisch vollständig erneut lesen.
- Fortschritt unten im vorhandenen Statusbereich; Kopfzeilen beider Dateibereiche bleiben gleich hoch. Reihenfolge bei Platzmangel: Suchfeld 12 → 10 Zeichen, Filtertext kürzen, erst dann Ordnertitel.
- Cachelimit/-verbrauch in GB. Regler 0,5–5 GB, halbe GB-Schritte. Zahlenfeld unabhängig und auch oberhalb von 5 GB nutzbar. Speicherung in MB kompatibel beibehalten; bestehender Index kann weiterverwendet werden.
- Manifest schreiben außerhalb der zentralen Suchsperre, etwa alle 30 Sekunden/bei Abschluss der Anwendung. Temporäre native Speicherzugriffe können nach einem UI-Abbruch noch bis zu ihrer Rückkehr auslaufen; alte Treffer werden nicht mehr angewendet.

## Anpassung 0.7.2 (18.11.2026)

- Suchfeld ungefähr Explorer-breit, bevorzugt 360 DIP, Höhe gleich Pfadfeld. Lupe rechts startet Suche, Löschkreuz proportional zur neuen Höhe. Bei wenig Breite Suche zuerst ausblenden; Mindestbreiten der Bereiche erhalten.
- Gesetzter Ordnerfilter zeigt die Zahl tatsächlich ausgeblendeter Ordner der jeweiligen Liste, etwa „3 Ordner ausgeblendet“, alternativ verkürzt. Während Prüfung kein unbekanntes Ergebnis als feste Zahl ausgeben.
- Navigation links/Mitte bricht ab und leert die Suche; ersetzt die bisherige Beibehaltungsregel. Die vorgemerkte Regel wurde während der Arbeit ausdrücklich zur Umsetzung freigegeben.
- Nur SettingsWindow: Übernehmen speichert/offen, OK speichert/schließen, Abbrechen ohne neue Übernahme. Cache-Schaltflächen wie vorher sofort wirksam.
- Cacheort: %LOCALAPPDATA%/PathwiseExplorer/SearchIndex. Automatische Erfassung bei Start, sofern nicht pausiert; Limit keine Sollbelegung. Verbrauch neben wirksamem Limit anzeigen.
- Fehlerstatistik zählt unterschiedliche bekannte unerreichbare Quellen, nicht Fehlversuche; nach erfolgreicher Prüfung entfernen. Cache-Schreibfehler mit Typ/HRESULT und nach erfolgreichem Folgeschreiben zurücksetzen. Bei parallelem Lesen atomare Dateiersetzung mit passenden FileShare-Flags.

## Anpassung 0.7.3 (18.11.2026)

Die Anwendung verwendet für Benutzersuchen jetzt SearchIndexedAsync. Gespeicherte Namensfilter und Verzeichnislisten werden unmittelbar abgefragt, ohne nach Neustart jeden vorhandenen Satz am Originalspeicher zu validieren. Kandidatenausschluss und rekursive Sichtbarkeitsregeln bleiben erhalten. Fehlende/verdrängte Sätze werden wie bisher direkt gelesen; sehr breite Suchbegriffe können entsprechend mehr lokale Cachelisten laden. Kein zusätzlicher Datenbank- oder Bibliotheksbedarf. SearchAsync bleibt für bewusst vollständige Validierung und deren Tests erhalten.

Die automatische Hintergrundprüfung aktualisiert Quellen unabhängig davon. Noch nicht in dieser Sitzung überprüfte Treffer sind als ungeprüft/offline gekennzeichnet. F5 invalidiert den gewählten Bereich und erzwingt erneutes Lesen; Änderungen an fertigen Ergebnissen werden im Tooltip des Suchfelds als F5-Hinweis angezeigt. Ein abgeschlossener Suchlauf ist keine Garantie für die Aktualität sämtlicher zwischengespeicherter Daten.

Einstellungen zeigen erste Erfassung, abgeschlossenen Erstlauf und laufenden späteren Abgleich getrennt. Der Erstlaufabschluss wird für die konkrete Liste angebundener Wurzeln in completed-roots.json im privaten Cache gespeichert. Nach Neustart trotzdem Abgleich durchführen, um Änderungen während geschlossener Anwendung zu erfassen. Ein Durchlaufabschluss ist weder vollständige Erreichbarkeit noch vollständige dauerhafte Cacheabdeckung: Fehler und Verdrängung bleiben möglich. Der Zähler „Verzeichnisabgleiche“ zählt Arbeit dieser Sitzung, keinen Prozentfortschritt.

Ordnerzahl ist die eindeutige Vereinigung gespeicherter Verzeichnissätze und ihrer gespeicherten Ordnernamen. Dateizahl ist die Summe ihrer unmittelbaren Dateinamen, einschließlich Hidden/System. Dateien in nicht mehr gecachten Unterbäumen zählen nicht; ein verbliebener Ordnername kann dennoch im übergeordneten Cache vorhanden sein. Alte Manifeste ohne Dateizahl werden nur aus ihren lokalen Cachelisten nachgezählt, währenddessen gekennzeichnet. Gelöschte Unterbäume beim Elternabgleich entfernen.

Der Cache ist ein Limit, kein Füllziel. Aktualisierung vorhandener Namen kann trotz weiterlaufender Aktivität nahezu denselben Platz belegen. Laufstatus und Zahlen stehen in Einstellungen; die Suchfußzeile zeigt ausschließlich gefundene Ordner, Dateien und läuft/abgeschlossen.

Mehrfach-Eigenschaften: Indexdaten ausschließlich als vorläufige Schätzung. Anschließend alle ausgewählten eindeutigen Wurzeln und Nachfahren anhand von Dateisystemmetadaten prüfen, Hidden/System eingeschlossen. Logische Dateigrößen, keine Inhaltsöffnung, keine Cloud-Originaldownloads. Junctions/Symlinks nicht verfolgen; erkannte Cloudverzeichnisse per Metadaten auflisten. Unzugängliche Bereiche unvollständig markieren. Überlappende Auswahl deduplizieren. Abbruch und Fensterschließen beenden weitere Berechnung; ein bereits blockierender nativer Provider-Aufruf kann erst bei seiner Rückkehr reagieren.

## Hintergrundbetrieb 0.7.4 (18.11.2026)

Die bisherige Begrenzung der automatischen Erfassung auf ein geöffnetes Explorer-Fenster ist ersetzt: standardmäßig arbeitet ein gemeinsamer Index auch bei geschlossenem Fenster weiter. Unter Suchindex Hintergrundbetrieb deaktivieren oder über das Symbol neben der Uhr vollständig beenden. Autostart bei Windows-Anmeldung separat optional, Standard aus. Cacheort/-budget und Suchregeln bleiben bestehen. Fenster und Hintergrund verwenden dasselbe SearchIndex-Objekt; bei Neuaufbau borgen nachfolgende Abfragen die neue gemeinsame Instanz.

Quellen im Hintergrund neu ermitteln, vorhandenen Arbeiter um später angebundene Quellen ergänzen. Nach erkannten Überwachungslücken gespeicherte Sätze des betroffenen Bereichs ausdrücklich nachprüfen, auch wenn die Überwachung bereits wieder eingerichtet ist. Dauerbetrieb ersetzt keine Fehler-/Wiederaufnahmeprüfung. Kein neuer Windows-Suchindex- oder Graph-Zugriff. Vollständige Bedienung und Grenzen in HINTERGRUNDINDEX.md.

## SQLite ab 0.7.7

Der Cache verwendet index.sqlite3 im bisherigen Verzeichnis des lokalen Benutzerprofils. SQLite gehört zum installierten Windows. Die Fenster und der Hintergrundarbeiter teilen einen Anwendungsprozess mit eigenen Verbindungen zum Lesen und Schreiben. WAL ermöglicht parallele Abfragen während der Erfassung. Der Index nutzt FTS5-Trigramme, soweit die Windows-Bibliothek sie unterstützt. Für sehr breite Trefferlisten arbeitet die Suche weiter ordnerweise. Alle Namensregeln und Sichtbarkeitsschalter werden auch auf vorgefilterte Treffer angewendet. [SQLite-WAL-Dokumentation](https://www.sqlite.org/wal.html)

Vorhandene JSON-Metadaten werden im Hintergrund schrittweise übernommen. Bis zur Übernahme stehen alte Sätze weiterhin für Suche und Offline-Treffer zur Verfügung. Der Zugriff auf neue oder verdrängte Bereiche verwendet weiterhin die Dateisystemmetadaten. Wenn SQLite nicht geöffnet werden kann, zeigt PathWise einen Hinweis und verwendet den JSON-Speicher.

Beim Limit berechnet PathWise die Belegung durch die gespeicherten Einträge samt geschätztem Verwaltungsbedarf und verdrängt nach bisheriger Nutzungspriorität. Die Anzeige misst die Cachedateien einschliesslich SQLite-Journal und vorübergehend verbliebener Altdaten. Journal und freie Seiten werden periodisch zurückgeführt. Deshalb kann der angezeigte Platz zeitweise über dem aktiven Limit liegen.

## Verzeichnisabgleich fortsetzen ab 0.7.10

PathWise speichert die offenen und bereits besuchten Verzeichnisse samt Zähler in scan-progress.json neben dem SQLite-Index. Bei laufendem Abgleich wird der Speicherpunkt ungefähr alle 15 Sekunden erneuert und beim regulären Beenden abschliessend gespeichert. Nach einem erzwungenen Abbruch gilt der letzte vollständig geschriebene Speicherpunkt. Nach einem Neustart werden zuerst die offenen Verzeichnisse abgeglichen. Früher durchlaufene Ordner folgen bei Leerlauf in begrenzten Blöcken, um Änderungen während der Schliesszeit zu berücksichtigen.

Ohne verwendbaren Speicherpunkt, etwa beim ersten Wechsel von 0.7.9 auf 0.7.10, beginnt der Abgleich einmal bei null. SQLite und daraus verfügbare Suchtreffer bleiben erhalten. Eine veränderte Quellenliste verwirft nur die ausgetauschten Bereiche. Cache löschen und Neu aufbauen verwerfen den gesamten Scanstand.

## Ersterfassung und Nachabgleich ab 0.7.11

Die Ersterfassung hat Vorrang. Währenddessen sammelt PathWise Änderungsmeldungen und Hinweise auf Überwachungslücken. Der Indexer arbeitet diese nach dem ersten Durchlauf aller Quellen ab. Ordner, die schon besucht wurden oder bereits in der Warteschlange stehen, werden nicht noch einmal als Erstauftrag eingereiht. Alte Speicherpunkte werden beim Laden entsprechend bereinigt. Nicht erreichbare Ordner werden als solche gezählt und später erneut geprüft. Die Quellenanzeige hält den aktiven Status zwischen aufeinanderfolgenden Ordnern derselben Quelle.

Debug-Builds und lokale Testpakete mit PathwiseDevelopmentIndex=true verwenden den Projektordner work als befristeten Ausschluss für Tests. Die Option ist im Standard-Release aus. Sobald ein Build ohne Ausschluss den bestehenden Speicherpunkt lädt, wird der zuvor ausgesparte Teilbaum als neuer Auftrag aufgenommen.

## Kompakte RAM-Suche ab 0.7.12

Beim Wechsel des rechts gezeigten Ordners bereitet PathWise Suchdaten für ihn und seine Unterordner vor. Eine separate SQLite-Leseverbindung lädt Namen, Attribute, Grösse und Zeitstempel. Der Ordnerpfad wird pro Gruppe gespeichert. Während der Vorbereitung ist die reguläre Suche verfügbar. Ein Ordnerwechsel bricht die Vorbereitung ab. Mehrere Fenster teilen sich ein konservativ berechnetes Speicherbudget von 500 MiB für angefangene und vorbereitete RAM-Daten. Trefferanzeige, native SQLite-Puffer und übriger Anwendungs-RAM zählen separat.

Wenn ein Bereich das Budget überschreitet, übernimmt PathWise die vollständig geladenen Ordner. Fehlende, verdrängte und nach der RAM-Aufnahme geänderte Indexsätze werden über den bisherigen Suchweg geprüft. Die Suche verwendet weiterhin die bestehenden Sichtbarkeitsregeln und liest für das Vorladen keine Datei- oder Cloudinhalte. Der SQLite-Index behält sein bisheriges Datenformat.
