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
