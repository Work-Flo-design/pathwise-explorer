# Suche und Indexcache 0.7.0

Stand: 18.11.2026.

## Bedienung

Das Suchfeld steht über dem rechten Dateibereich. Strg+F fokussiert es. Ohne echten Ordner, beispielsweise im virtuellen Schnellzugriff, ist es deaktiviert; zuerst einen Ordner wählen. Der Suchort ist immer der aktuelle rechte Ordner, einschließlich seiner sichtbaren Unterordner. Namen und Erweiterungen werden durchsucht, keine Dokumentinhalte und keine vollständigen Pfade.

Normale Wörter sind beliebige Namensbestandteile; mehrere Wörter werden mit UND verknüpft. Groß-/Kleinschreibung wird ignoriert. Wörter mit * oder ? werden als Muster für den gesamten Namen ausgewertet: *.pdf, bericht*.docx. Keine unscharfe Suche oder Windows-AQS-Syntax.

250 ms Eingabepause startet die Suche; Enter startet sofort. Veraltete Aufträge und Oberflächenrückmeldungen werden verworfen. Treffer erscheinen fortlaufend, Rückmeldungen werden gebündelt. Laufende Erfassung, Prüfung alter Daten und nicht erreichbare/geschützte Bereiche werden ausdrücklich unterschieden. Details erhält die Spalte Speicherort; ungeprüfte/offline Treffer tragen einen entsprechenden Zusatz.

Links/Mitte behalten den Suchtext und ändern den Suchort. Escape oder × stellt die vorherige Ordnerliste her. Trefferordner öffnen beendet die Suche. „Übergeordneten Ordner öffnen“ beendet sie, navigiert zum Fundort und markiert den Treffer. Bestehende Sortierung, Ansichten, Miniaturen, Auswahl und Dateiaktionen auf vollständigen Trefferpfaden bleiben bestehen.

Hidden-/Systemattribute werden bei der Erfassung gespeichert, bei der Suche gemäß Sitzungsschaltern gefiltert. Versteckte Unterbäume werden entsprechend nicht durchsucht. Null-Byte-Dateien zählen als Dateien.

## Speicher und Priorisierung

Eigenständiger Namens-/Metadatenindex unter %LOCALAPPDATA%/PathwiseExplorer/SearchIndex, pro Windows-Benutzer. Keine Zugangsdaten oder Dokumentinhalte. Nutzungszähler und letzter Suchzugriff pro Verzeichnis, keine gespeicherten Suchbegriffe.

Persistente JSON-Verzeichnissätze mit atomarem Dateiaustausch und Manifest. Kein Paket-/Lizenzzuwachs. Ein eigener Index ermöglicht die vereinbarte Verdrängungsregel auch für angebundene Netzwerk-/Cloudpfade, unabhängig von der konfigurierten Abdeckung des Windows-Suchdiensts. Nur Windows/.NET-Schnittstellen verwenden.

Der Reiter Suchindex zeigt Verbrauch und Limit, Standard 1024 MB (1024-basierte Einheiten), einstellbar 16..65536 MB. Limit berücksichtigt Datensatzdateien und reservierten Manifestbedarf; der angezeigte Verbrauch enthält das geschriebene Manifest. Dateisystem-Verwaltungs-/Blockbelegung und kurzfristige atomare Schreibdateien kommen technisch hinzu. Bei Speicherfehlern direkte Suche weiter ermöglichen und den Cachefehler anzeigen.

Bei Platzbedarf zuerst nie gesuchte Datensätze, dort ältere zuerst, entfernen. Für verwendete Datensätze kombinierten Häufigkeits-/Aktualitätswert verwenden: log2(Zugriffe+1) minus Alter in Tagen / 7. Verdrängung gilt auch für den RAM-Cache. Ein Satz oberhalb des verfügbaren Budgets wird direkt durchsucht und nicht dauerhaft gespeichert. Zusätzlicher RAM-Cache höchstens 128 Verzeichnissätze und geschätzte 32 MiB Eintragsdaten.

Ein kompaktes Trigramm-Bloomfilter je Verzeichnis schließt unmögliche Namenskandidaten vor dem Laden der vollständigen Dateiliste aus. Es kann zusätzliche Kandidaten zulassen, darf echte Treffer niemals ausschließen. Verzeichnisreferenzen im Manifest erhalten die vollständige Traversierung. Kurze Wörter/Muster ohne verwertbare Trigramme prüfen vollständige Namenslisten.

Fehlende oder verdrängte Cachebereiche immer direkt lesen. Unzugängliche Quellen mit gespeicherten Daten als ungeprüft/offline anzeigen, ohne Daten als aktuell zu behaupten. Ohne Cache und ohne erreichbare Quelle unvollständige Suche anzeigen.

## Hintergrundarbeit und Aktualität

Beim normalen Start bekannte angebundene Pfade aus Navigation/Schnellzugriff/Laufwerken erfassen, außerdem ausdrücklich hinterlegte UNC-Ziele der lokalen Netzwerkverknüpfungen. Kein Server-, Freigabe- oder Netzwerkscan. Lokale Quellen zuerst, registrierte Cloudquellen später, Netzwerkquellen zuletzt. Es wird nicht behauptet, die physische Geschwindigkeit jedes SSD-/HDD-Geräts zu messen.

Ein gedrosselter Hintergrunddurchlauf; maximal zwei Vordergrundsuchaufträge. Dateisystembeobachter für überlappende Wurzeln zusammenfassen und außerhalb der UI einrichten. Änderungsereignisse pro Elternordner bündeln, auch während Pause. Umbenannte/gelöschte Verzeichnisse und Beobachterfehler invalidieren die betroffenen Bereiche.

Cache nach Programmneustart vor seiner Live-Prüfung für frühe Treffer verwenden, danach direkt überprüfen. Validierte Datensätze spätestens nach zwei Minuten erneut prüfen; zusätzlich gespeicherte Bereiche etwa alle fünf Minuten im Hintergrund abgleichen. Bei einer vollständigen Suchabfrage unbekannte Bereiche direkt lesen. F5 invalidiert den Suchbereich. Nicht mehr gespeicherte Bereiche nicht ständig über einen automatischen Vollscan neu aufbauen.

Die automatische Erfassung läuft nur bei geöffnetem Programm. Pause stoppt die automatische Erfassung, eine ausdrücklich gestartete Suche darf weiter lesen/speichern. Cache löschen wirkt sofort, pausiert automatische Erfassung und verändert keine Originale; die nächste Suchanfrage darf benötigte Daten erneut speichern. Neu aufbauen leert den Index und startet die bekannten Quellen erneut.

Junctions und symbolische Verzeichnislinks nicht verfolgen. Erkannte Cloud-Verzeichnisplatzhalter ausschließlich über Namen-/Attributmetadaten behandeln, keine Datei-/Streamöffnung und keine Originalhydrierung für Suche/Indexierung. Native blockierende Netzwerkaufrufe können erst nach Rückkehr auf einen Abbruch reagieren; die Oberfläche bleibt unabhängig davon bedienbar.

## Prüfung und Messgrenzen

Eigene synthetische Dateien/Ordner, keine Nutzerbestände verändert. Prüfen: Wort-/Mustersuche, Hidden-/Systemregeln, rekursive Vollständigkeit, Absage alter Suchanfragen, Neustart, Offline-Treffer, geänderte/gelöschte Dateien, automatische Beobachtung, Größenlimit, Nutzungsvorrang und Vermeiden von Verdrängungs-Neuaufbauschleifen.

Größerer lokaler Test: 2002 künstliche Dateien, absichtlich 64 KiB Cache; vollständige Suche trotz Verdrängung ca. 164–178 ms. Fünf warme Suchläufe mit ausreichendem Cache zusammen ca. 34–39 ms. Einzelne Entwicklungsrechner-Läufe, ohne statistische Aussage oder Zusage für echte Netzwerk-/Cloud-Latenzen.
