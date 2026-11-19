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
