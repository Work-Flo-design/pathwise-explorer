# Leistungsmessung 0.6.8

Datum: 17.11.2026. Vergleich mit 0.6.7 auf demselben Entwicklungsrechner, Release-Build, C#/WPF/.NET 10. Keine zusätzliche Bibliothek.

## Messmethode

Die reale WPF-Anwendung erhält 8000 künstliche BrowserEntry-Metadatensätze. Dateien werden dafür nicht geöffnet oder angelegt. Eine Datei ist ausgewählt. Nach zehn Aufwärmaufrufen werden 1000 Statusaktualisierungen und anschließend 20 unveränderte Sortier-/Darstellungsaufrufe auf dem UI-Thread gemessen. GC.GetAllocatedBytesForCurrentThread erfasst ausschließlich verwaltete Zuweisungen dieses Threads. Diagnoseaufruf: --self-test --performance-only.

| Ablauf | 0.6.7 | 0.6.8 | Zugewiesene Bytes vorher → nachher |
| --- | ---: | ---: | ---: |
| 1000 Statusaktualisierungen, 8000 Einträge | 970,81 ms | 1,75 ms | 129.160.040 → 504.040 |
| 20 unveränderte Sortier-/Darstellungsaufrufe, 8000 Einträge | 809,34 ms | 0,05 ms | 109.918.656 → 10.080 |

Ein exemplarischer Vorher-/Nachherlauf, keine statistische Gesamtaussage. Die Messung erfasst keine vollständige Bildschirmdarstellung, echten Verzeichniszugriff, Cloud-Latenz oder Übertragung von Miniaturen. Kein pauschaler Beschleunigungsfaktor für die gesamte Anwendung.

## Änderungen und Gültigkeitsregeln

- Sichtbare Ordner-/Dateizahlen und direkte Dateigrößensumme einmal je ausgetauschter Anzeigeliste berechnen. Auswahlzahlen und -größe aus AddedItems/RemovedItems nachführen; keine erneute Vollzählung bei jedem Auswahlereignis. Während Sortierung und Auswahlwiederherstellung Statusformatierung bündeln.
- Sortierung nur für den aktuellen unveränderlichen Verzeichnissnapshot merken, mit Sortierfeld und Richtung als Schlüssel. Neue Verzeichnisdaten erzwingen neue Sortierung/Summen; es gibt keinen dauerhaft zwischengespeicherten Dateisysteminhalt. Bei gleicher ungefilterter Reihenfolge ItemsSource erhalten, wodurch WPF Auswahl und sichtbare Container nicht erneut aufbauen muss.
- Spaltenklick ändert die ComboBox ohne zusätzlich ausgelöste doppelte Sortierung/Speicherung.
- Miniaturen: bisher beim 65. Eintrag vollständiges Cache.Clear, jetzt LRU-Verdrängung einzelner zuletzt nicht benötigter Einträge. Höchstens 256 Einträge und 32 MiB dekodierte Bilddaten im Cache, zuzüglich kleiner Verwaltungsdaten. Aktuell von der Oberfläche verwendete Bilder können darüber hinaus leben. Aufrufschlüssel weiterhin vollständiger Pfad, Auflösung, Ansichtstyp, Änderungszeit und Größe.
- Nach Warten auf einen der zwei Thumbnail-Slots Cache erneut prüfen. Bereits während der Wartezeit geladene Bilder nicht nochmals beim Windows-Provider anfordern.
- Windows-/Cloud-Miniaturextraktion, Qualität, Retry-Verhalten und Verbot von Cloud-Originaldownloads unverändert. Keine dauerhafte Datei-/Ordnercache-Schicht eingeführt.

## Korrektheitsprüfungen

Bestehende komplette Funktionssuite, neue Summen- und Cacheprüfungen einschließlich paralleler Zugriffe, Auswahl behalten, alle Sortierfelder/Richtungen, Snapshotwechsel mit geänderter Dateigröße und Select-all/Unselect-all. Große Ordner weiterhin in allen fünf Ansichten prüfen. Keine Nutzerdateien für Messung oder Dateiaktionstests verwenden.

## Suche und Eigenschaften 0.7.3 (18.11.2026)

- Die Oberfläche verwendet SearchIndexedAsync: gespeicherte Verzeichnisse unabhängig vom nur sitzungsinternen validated-Set abfragen; keine vollständige Live-Nachprüfung nach Neustart in jeder Suchanfrage. Kandidatenfilter auch auf persistierte Daten anwenden. Fehlende/invalidierte Daten weiterhin vollständig nachlesen, Ergebnisse aus noch nicht validiertem Cache kennzeichnen. Hintergrundabgleich und F5 erhalten die Aktualisierung.
- Beleg der Trennung: eigener Test verschiebt die selbst angelegte Datenwurzel offline und fragt einen wieder geöffneten Index ab. Beide DLL-Namen ohne Quellzugriff gefunden, als ungeprüft gekennzeichnet; rund 1,9 ms bei nur zwei Treffern. Das ist ein Korrektheitsnachweis, kein Massendaten-Benchmark.
- Bestehender 2002-Dateien-Test: etwa 208 ms mit absichtlich 64-KiB-Cache; fünf warme Abfragen zusammen rund 24 ms. Messung mit ausreichendem Cache vs. Verdrängung, keine universelle Geschwindigkeitszusage.
- Eigene WPF-Metadatenquelle mit 150000 DLL-Treffern: vollständiger Lauf 0.7.3 maximale Eingabepause 217,18 ms, Leeren/Abbruch 27,62 ms. Veraltete Rückmeldungen werden weiter verworfen, Auswahl-/Sortierarbeit bleibt gebündelt.
- Hintergrundindex beseitigt fixe 5 ms je Ordner; kooperativer Yield alle 64 Abgleiche. Keine Umstellung auf Rust oder neue Fremdkomponente.
- Mehrfach-Eigenschaften: deduplizierte Wurzeln, HashSet für eindeutige Pfade, Berechnung und Cachelesung außerhalb der Oberfläche, Fortschrittsmeldungen höchstens etwa alle 150 ms und nur eine ausstehende Meldung. Indexschätzung wird vollständig durch Metadatenvalidierung ersetzt, nicht als exakter Livebestand ausgegeben.
- Cachegrenzen bleiben erhalten. Bei veränderten Eltern keine quadratischen Vergleiche ihrer Unterordnernamen; HashSet für neue Namen. Entfernte Unterbäume aus Statistiken und Cache entfernen. Alte Manifeste kompatibel ohne Originalzugriffe um Datei-Zählwerte ergänzen; laufende Suchaufträge haben Vorrang.

## Hintergrundbetrieb 0.7.4 (18.11.2026)

- Fensterschließen beendet UI-Aufträge und Timer und entfernt Indexbeobachter, während BackgroundIndexHost dieselbe Indexinstanz behält. Öffnen, zweiter Start und echte Suchabfragen mit derselben Objektidentität in isolierten Prozessen geprüft. Nach Neuaufbau korrekte Übernahme der neuen Instanz.
- Tray-Status alle fünf Sekunden über Activity (nur Paused/Working unter kurzer Sperre); keine Ordner-/Dateizählung oder Kopie des gesamten Manifests im normalen Hintergrund-Leerlauf. Vollständige Statistik nur bei geöffneten Einstellungen.
- Quellenermittlung außerhalb der UI, bekannte lokale/Cloud-Wurzeln vor potenziell langsamen Shell-/Netzwerkzielen beginnen. Neue Wurzeln an bestehenden Arbeiter anhängen; keine Voll-Neuerfassung bei jedem Fensteröffnen.
- Erkennt die Überwachung eine Ereignislücke, werden gespeicherte Sätze im betroffenen Teilbaum ausdrücklich nachgeführt; dies kann vorübergehend zusätzliche Last erzeugen. Wieder eingerichtete Beobachter dürfen diesen Abgleich nicht unterdrücken.
- Vollständiger Prüflauf: 136 Kern- und 379 Fenster-/Integrationsprüfungen. Synthetische 150000-DLL-Abfrage: maximale Eingabepause 98,07 ms, Leeren/Abbruch 17,51 ms. Einzelner Entwicklungsrechner-Lauf, keine Aussage über echte Cloud-/Netzwerk-Latenz.

## Mehrfenster und Bedienung 0.7.5 (19.11.2026)

- Ein Hintergrundindex trotz mehrerer Fenster, keine weitere Indexkopie pro Fenster. Eigenständige Navigation/Auswahl und Bereinigung der Fensterbeobachter bleiben erhalten.
- Gezielte Prüfungen mit zwei/drei Fenstern, globaler Einstellungszusammenführung sowie Kopieren/Verschieben/Verknüpfen über eigene Datei-Drops. Wiederholte Prozessendeprüfungen und Abschaltzustand vor weiteren Aktivierungen.
- Vollständiger Lauf: 530 Prüfungen. Synthetisch 150000 DLL-Treffer: 178,72 ms größte Eingabepause, 26,50 ms Leeren/Abbruch. Abschließender gezielter Suchlauf nach Anpassung der Cache-Übernahme: 150,47 ms bzw. 36,15 ms. Einzelne Entwicklungsrechner-Läufe, keine allgemeine Geschwindigkeitszusage.
- Hilfe als lokal erzeugtes FlowDocument, automatisch umbrechend; Textbreite und Erreichbarkeit des Endes auch im schmalen/kleinen Fenster geprüft. Keine neue Fremdbibliothek.

## Start und Suche 0.7.6 (19.11.2026)

- Explorer-Erstellung vor Initialisierung von Infobereich und automatischer Erfassung. Lokale Navigation hängt beim Aufbau nicht mehr vom Antworttempo des Windows-Schnellzugriffs ab. Speicherquellen für den Hintergrundindex werden aus einem einzigen Pfad ermittelt, unabhängig von der Fensterzahl.
- Beim Öffnen des Index einmal die vorhandenen Cachedateien auflisten. Das Manifest direkt aus UTF-8 lesen, die tatsächlichen Datensatzgrößen beim Einlesen erfassen und fehlende Dateiteile erkennen. Das vermeidet einen Dateitest und eine erneute Serialisierung pro Manifest-Eintrag.
- Bei Suchanfragen sind die gespeicherten Kindpfade bereits geprüft. Der Namensfilter prüft nur die für die Anfrage belegten Stellen. Trefferobjekte nur kopieren, wenn sich ihr Offline-Kennzeichen ändert.
- Unverändertes Speicherformat. Die Tests decken bestehende Cachedateien, Offline-Kennzeichnung, Suchabbruch und direktes Nachlesen fehlender Bereiche ab.

Messung mit 4’001 Ordnern, 32’000 eigenen Dateien und demselben gespeicherten Cache. Release-Binärdateien von 0.7.5 und 0.7.6, sieben Wiederholungen je Version nach einem Aufwärmlauf. Angegeben sind Mediane der Indexöffnung und der Abfrage im Kern, ohne Eingabepause oder WPF-Darstellung. Die Trefferzahlen wurden in jedem Lauf überprüft.

| Vorgang | 0.7.5 | 0.7.6 |
| --- | ---: | ---: |
| Gespeicherten Index öffnen | 686,1 ms | 194,0 ms |
| Name ohne Treffer | 28,3 ms | 9,6 ms |
| Namensbestandteil mit 4’000 Treffern | 1’404,0 ms | 1’341,1 ms |
| *.txt mit 32’000 Treffern | 1’416,6 ms | 1’330,1 ms |

Bei vielen Treffern überwiegt das Lesen gespeicherter Verzeichnislisten. Die Messung bildet weder Netzlaufwerke noch eine laufende Ersterfassung ab.
## Vergleich JSON und SQLite für den Suchindex

Gemessen auf dem Windows-Entwicklungsrechner mit .NET 10 im Release-Build. Der JSON-Pfad nutzt SearchIndex aus 0.7.6 (9864053). Der SQLite-Prototyp nutzt die Windows-Bibliothek winsqlite3.dll (SQLite 3.53.4), WAL mit synchronous=NORMAL und einen FTS5-Trigrammindex für Namensbestandteile ab drei Zeichen. Bei kürzeren Suchbegriffen prüft der Prototyp alle gespeicherten Namen. Die Nutzdaten pro Eintrag bleiben auch bei SQLite JSON, damit bei Treffern dieselben Metadaten verarbeitet werden. FTS5 ist im Testsystem verfügbar. [SQLite-Dokumentation zu FTS5](https://www.sqlite.org/fts5.html#the_trigram_tokenizer)

Beide Varianten erhalten dieselben synthetischen Metadaten für 4’041 Ordner und 96’000 Dateien. Der Aufbau umfasst das Speichern des vollständigen Index und das Schließen. SQLite schreibt je bis zu 100 Ordner in einer Transaktion. Die Aktualisierung umfasst jeweils einen Ordner mit 24 Dateien, der JSON-Manifest-Flush bzw. der SQLite-Checkpoint ist separat erfasst. Der SQLite-Löschtest schließt, entfernt und erstellt die Testdatenbank neu. Die Suche öffnet den jeweiligen Speicher neu und misst danach bis zur vollständigen Treffermenge. Die Trefferpfade wurden je Messung mit der erwarteten Menge abgeglichen. Median aus drei Durchläufen je Variante nach einem Aufwärmlauf mit wechselnder Reihenfolge. Der Windows-Dateicache wurde nicht geleert.

| Vorgang | JSON 0.7.6 | SQLite-Prototyp |
| --- | ---: | ---: |
| Index aufbauen und speichern | 26,63 s | 10,96 s |
| Gespeicherten Index öffnen | 115,77 ms | 3,89 ms |
| Suche ohne Treffer | 9,73 ms | 0,64 ms |
| Namensbestandteil, 4’000 Treffer | 1’985,73 ms | 97,30 ms |
| *.dll, 28’000 Treffer | 1’709,76 ms | 428,97 ms |
| Ordnername, 40 Treffer | 48,98 ms | 4,71 ms |
| Zwei Zeichen, 40 Treffer | 1’777,67 ms | 184,17 ms |
| Einen Ordner aktualisieren | 31,06 ms | 4,15 ms |
| Manifest-Flush bzw. WAL-Checkpoint nach den Updates | 35,61 ms | 18,65 ms |
| Cache leeren | 2’257,36 ms | 29,86 ms |
| Dateigröße gesamt nach dem Schließen (MB dezimal) | 59,80 MB | 85,52 MB |
| Cachedateien nach dem Schließen | 4’042 | 1 |

Der Prototyp durchsucht einen vollständig erfassten, sichtbaren Suchbereich. Der JSON-Code führt dabei zusätzlich seine reguläre Suchnutzungsstatistik, während SQLite nur die Abfrage ausführt. Die Messung umfasst weder die Dateisystem-Erfassung noch die WPF-Darstellung oder gleichzeitige Hintergrundschreibvorgänge. Für eine Umstellung sind insbesondere Reaktionszeit und Suchabbruch beim gleichzeitigen Neuaufbau sowie das Verhalten bei unvollständigen Quellen zu prüfen.

## SQLite und Prozessaufteilung (0.7.7)

WPF-Testfenster mit dem SQLite-Prototyp. Pro Durchlauf Neuaufbau aus 2’400 künstlichen Ordnern und 192’000 Dateieinträgen, 50 Ordner je Schreibtransaktion. Gleiche WAL-Datenbank mit FTS5, separate Leseverbindung und gleiches Fenster für beide Varianten. Der Schreibarbeiter lief entweder als Hintergrundthread im Fensterprozess oder in einer zweiten Instanz. Sechs Durchläufe je Variante, Reihenfolge paarweise gewechselt.

Die Suche begann nach 500 gespeicherten Ordnern. Sie lieferte je 13’500 DLL-Treffer. Erster Suchtreffer bezeichnet den Zeitpunkt, zu dem das Fenster die erste Gruppe von 64 Treffern übernimmt. Ein breiter zweiter Suchlauf wurde per Input-Dispatcher abgebrochen. Ein Solltakt von 16 ms am WPF-Dispatcher liefert die Eingabelücken als Näherung für die Bedienbarkeit. Ein Designwechsel der Oberfläche war nicht Teil der Last.

| Median | Ein Prozess | Zwei Prozesse |
| --- | ---: | ---: |
| Erste 64 Treffer | 80,1 ms | 174,3 ms |
| Alle 13’500 Treffer | 581,0 ms | 738,3 ms |
| Eingabelücke, 99. Perzentil je Lauf | 40,8 ms | 41,3 ms |
| Längste Eingabelücke je Lauf | 90,3 ms | 134,3 ms |
| Abbruchbedienung ab Einreihung des Eingabeereignisses | 1,7 ms | 1,6 ms |
| Abbruch bis zum Ende der Sucharbeit ab Eingabebehandlung | 7,1 ms | 5,9 ms |
| Neuaufbau komplett | 31,0 s | 26,8 s |

Die grösste einzelne Eingabelücke lag bei 835 ms im Einprozesslauf und bei 201 ms im Zweiprozesslauf. Die Messung liefert keine Garantie gegen einzelne Hänger. Zwei Prozesse erreichten den kürzeren Neuaufbau, ein Prozess typischerweise die schnelleren Suchrückmeldungen. Deshalb bleibt PathWise bei einem Prozess mit getrennten Verbindungen für Lesebetrieb und Schreiben. Die Messwerte stammen vom Prototyp mit synthetischen Metadaten. Dateisystem-Provider, Netzlaufwerke, die vollständige Explorer-Oberfläche und die Datenmigration haben andere Laufzeiten.

## SQLite-Dateiwachstum und Metadatenlesen (19.11.2026)

Der Vergleich verwendet SQLite 3.53.4 aus Windows mit dem PathWise-Schreibpfad, WAL, FTS5 und einer Transaktion je Ordner. Je Durchlauf werden 5’100 künstliche Ordner mit 244’800 Dateieinträgen in einen frischen Testindex geschrieben. Drei Paarläufe in wechselnder Reihenfolge nach einem kurzen Aufwärmlauf. In der Blockvariante setzt sqlite3_file_control den Dateivergrösserungsschritt auf 100 MiB. Die Testdatenbank wuchs tatsächlich in drei Schritten auf 100, 200 und 300 MiB. Beide Varianten enthielten anschliessend 5’100 Ordner, 244’800 Dateien und lieferten 81’600 DLL-Treffer. [SQLite-Dateivergrösserung](https://sqlite.org/c3ref/c_fcntl_begin_atomic_write.html)

Die Metadaten wurden in drei separaten Läufen mit der regulären PathWise-Verzeichnisleseroutine aus 244’800 eigens erzeugten lokalen Dateien erfasst. Das Erzeugen der Testdaten zählt nicht zur Messung. Der Windows-Dateisystemcache wurde nicht geleert. Die SQLite-Zeit umfasst das Aufbereiten und Schreiben der Indexdaten sowie das Schliessen der Datenbank.

| Schritt | Normales Wachstum | 100-MiB-Schritte |
| --- | ---: | ---: |
| Metadaten lesen, gemeinsamer Median | 1,39 s | 1,39 s |
| Indexdaten aufbereiten und schreiben, Median | 26,04 s | 25,27 s |
| Rechnerische Summe der getrennten Messungen | 27,43 s | 26,66 s |
| SQLite-Dateigrösse nach dem Schliessen | 242,1 MiB | 300,0 MiB |

Der lokale Metadatenabruf dauerte 1,25–1,72 s, rund 5 % der rechnerischen Summe bei normalem Wachstum. Die paarweise Differenz beim Schreiben betrug zwischen 0,44 und 2,55 s. Die Median-Differenz liegt bei 0,77 s bzw. 3,0 % Schreibzeit und 2,8 % der rechnerischen Summe. Die blockweise gewachsene Hauptdatei war 57,9 MiB grösser, bei gleicher per PRAGMA page_count gemeldeter Seitenzahl. Die Summe ist eine Einordnung der beiden getrennten Phasen. Anbieternetz, echtes Cloud-Dateisystem, Windows-Änderungsüberwachung und Oberflächenarbeit waren ausserhalb des Messaufbaus.

## Suchprototypen mit 1,1 Millionen Einträgen (20.11.2026)

Der Suchtest verwendet ein eigenständiges SQLite-Schema mit 200’000 Ordnerpfaden und 1’100’000 synthetischen Suchobjekten, davon 200’000 Ordner und 900’000 Dateien. SQLite verwendet FTS5-Trigramme ab drei Zeichen, instr(upper(name), …) für die Zweizeichensuche und gibt Treffer in Blöcken zu 128 Pfaden aus. Die RAM-Variante lädt alle Namen, pro Eintrag eine numerische Ordnerreferenz und Sichtbarkeitsflags. Jeder Ordnerpfad wird einmal gehalten. Namensregeln, Trefferanzahlen und ID-Prüfsummen stimmen zwischen beiden Varianten überein.

Drei neue Prozesse je Variante in wechselnder Reihenfolge. Je Prozess ein erster Projektlauf sowie drei Wiederholungen aller Suchfälle mit geöffneter Datenbank bzw. fertig geladenem RAM. Erster Treffer misst den ersten aufbereiteten Pfad, erste Ausgabe den ersten Block mit bis zu 128 Pfaden. Der Test verwirft die ausgegebenen Blöcke. WPF-Darstellung, vollständige Metadaten, Hintergrundschreibvorgänge und Dateisystem-Fallbacks liegen ausserhalb der Messung. Der Windows-Dateicache wurde nicht geleert.

| Anfrage | Treffer | SQLite erster Treffer / erste Ausgabe / gesamt | RAM erster Treffer / erste Ausgabe / gesamt |
| --- | ---: | ---: | ---: |
| Projektordner, rechnung | 284 | 0,98 / 1,59 / 2,28 ms | 0,05 / 0,23 / 0,39 ms |
| Ganzes Laufwerk, seltener Name | 8 | 1,78 / 4,62 / 4,62 ms | 1,16 / 15,37 / 15,38 ms |
| Ganzes Laufwerk, zwei Zeichen QZ | 2’803 | 0,30 / 32,87 / 572,57 ms | 0,07 / 1,08 / 18,66 ms |
| Ganzes Laufwerk, *.dll | 173’463 | 2,38 / 2,74 / 404,76 ms | 0,92 / 1,10 / 253,16 ms |
| Ganzes Laufwerk, kein Treffer | 0 | – / – / 0,48 ms | – / – / 18,13 ms |

SQLite öffnen dauerte 2,74 ms. Alle 1,1 Millionen Einträge in der RAM-Darstellung laden dauerte 609 ms. Die Summe aus Vorbereitung und erster Projektabfrage lag für den ersten Treffer im Median bei 21 ms (SQLite) bzw. 617 ms (RAM). Die zusätzliche residente Speichermenge nach Vorbereitung lag bei 1,1 bzw. 144,5 MiB, die zusätzliche Spitze während Vorbereitung und Suchserie bei 24,6 bzw. 161,3 MiB, jeweils gegenüber dem Ausgangswert desselben Prozesses. Die RAM-Variante enthielt nach dem Laden etwa 139 MiB verwaltete Daten.
