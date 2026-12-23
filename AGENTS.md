# Projektregeln

- Mit dem Nutzer auf Deutsch und verständlich kommunizieren.
- Fragen zuerst beantworten. Alle besprochenen und festgelegten Änderungen in `docs/ANFORDERUNGEN.md` vormerken. Wenn der Nutzer «umsetzen» sagt, zuerst die konkreten Punkte für diese Runde auflisten und auf seine erneute ausdrückliche Bestätigung warten. Erst danach die bestätigten Punkte umsetzen. Die Freigabe gilt nur für diese Liste.
- Abgestimmte Anforderungen in docs/ANFORDERUNGEN.md beachten. Entscheidungen und Fortschritt in Projektdateien festhalten, damit weitere Chats anschließen können.
- Ziel: kostenlose, quelloffene Windows-11-Anwendung. Konkrete Projektlizenz ist noch offen und muss vor Veröffentlichung ausgewählt werden.
- Technische Richtung: C#, WPF, .NET 10 LTS. Wesentliche Abweichungen zuerst abstimmen.
- Windows-Funktionen und vorhandene Komponenten bevorzugen, wenn sie zuverlässig geeignet sind.
- Vor Übernahme einer externen Komponente deren konkrete Lizenz und die ihrer Abhängigkeiten prüfen. Bei Unklarheit nicht übernehmen. Quellen, Versionen, Lizenztexte und erforderliche Hinweise dokumentieren. Keine Lizenzkompatibilität ohne Prüfung behaupten.
- Keine Zugangsdaten, privaten Dateien, lokalen Benutzerpfade oder Testdaten aus Nutzerbeständen ins Repository übernehmen.
- Dateiverändernde Funktionen nur mit eigens angelegten Testdaten überprüfen. Keine echten Nutzerdateien für Lösch- oder Verschiebetests verwenden.
- Der Nutzer hat Test-Ordner im Projekt für Anzeige- und Navigationstests freigegeben. Vor Löschtests immer zuerst eine Kopie des benötigten Materials anlegen und ausschließlich diese Kopie löschen. Originale unverändert lassen. Testdateien und ihre Inhalte niemals in GitHub oder Auslieferungsarchive übernehmen.
- Cloud-Dateien für Zählung oder Miniaturansichten nicht ungefragt massenhaft herunterladen; Verhalten vor Umsetzung festlegen.
- Jede bestätigte, umgesetzte und getestete Version automatisch auf GitHub veröffentlichen. Die Bestätigung der Umsetzung umfasst diese Veröffentlichung. Dazu den Code pushen und ein nummeriertes Testrelease `vX.Y.Z` mit dem installierbaren Programm-ZIP `Pathwise-Explorer-X.Y.Z.zip` bereitstellen. Die Versionsnummer erhöhen und prüfen, dass der Update-Dienst das Paket findet. Änderungen der Repository-Sichtbarkeit benötigen eine eigene Freigabe.
- Ab 0.8.4 das Programm-ZIP vor dem Hochladen mit `tools/Sign-Update.ps1` signieren und die erzeugte `.zip.sig` gemeinsam mit dem ZIP veröffentlichen. Der private Schlüssel bleibt im Windows-Schlüsselspeicher. Der Updater prüft beide Dateien vor der Offline-Installation.
- Verbindliche Logoauswahl: Pathwise-Explorer-Logo-v3.png OHNE Schrift, MIT grünem Lämpchen. Beschriftete Fassung nicht verwenden. Seit 0.3.0 als Oberflächensymbol und Programmicon integriert.
- Seit 0.3.0 umgesetzt und beizubehalten: Links horizontalen Scrollbalken deaktivieren und zu lange Ordner-/Quellennamen bei schmalem Bereich mit … am Ende kürzen; Icons/Expander sichtbar halten. Als vom Nutzer gewünschte Erprobung behandeln.
- Seit 0.3.0 umgesetzt und beizubehalten: Rechts hebt ein Klick auf freie Fläche neben den Zeilen die Datei-/Ordnerauswahl vollständig auf; kein Navigationswechsel. Statusauswahlzahlen aktualisieren, Scrollleisten und Spaltenköpfe ausnehmen.

- Aktuelle Etappenregel: Der Nutzer hat 0.6.0 einschließlich Einstellungen, fünf Ansichten, Miniaturen und gespeicherter Fenster-/Bereichsgrößen freigegeben. Ohne gespeicherte Breiten Standardverhältnis links:Mitte:rechts = 1:1:2. Versteckte/Systemdateien bleiben Sitzungsschalter und werden beim Neustart ausgeblendet.

- Stand 0.6.2: Alle bis dahin vorgemerkten Bedienungsänderungen sind vom Nutzer zur Umsetzung freigegeben. Designauswahl ausschließlich in Einstellungen, keine doppelte Auswahl in der Kopfleiste. Tooltip-Bildauflösung für Cloudpfade ausschließlich aus schnellen Metadaten ohne Originaldownload.

- Updateprüfung und Installer einschließlich Integrationen sind seit Freigabe von 0.6.3 auf unbestimmte Zeit zurückgestellt. Nicht ohne neue Nutzerfreigabe umsetzen.

- Stand 0.6.3: Expander-Klickfläche, Tastaturauswahl, Hilfe/Über freigegeben und umgesetzt. ZIP-Programmpakete auf Nutzeranweisung zusätzlich als GitHub-Test-Releases bereitstellen; keine Sichtbarkeitsänderung. Historische Pakete ohne passenden Git-Commit als Archiv kennzeichnen.

- Stand 0.6.5: unabhängige rekursive Ordnerfilter Mitte/Rechts und gemeinsame Tooltip-Eckenplatzierung freigegeben. Nur sicher dateilose Unterbäume ausblenden; Unknown sichtbar lassen. Prüfung nur Metadaten, keine Cloud-Originale; Junctions/Symlinks nicht verfolgen. Tooltip-Ecken am Zeiger unten links -> oben links -> unten rechts -> oben rechts.

- Stand 0.6.6: zweiter Einstellungsreiter Darstellung und gespeicherte Tooltip-Hintergrunddeckkraft mit Standard 75 %. Systemprofil folgt Windows; nur Deckkraft unabhängig anpassbar. Eigene/bearbeitbare Profile später. Suche rechts für 0.7.0 hat Vorrang vor weiterer Designarbeit.

- Stand 0.6.7: Einheitliche gespeicherte Tooltip-Wartezeit, Standard 500 ms, unter Darstellung einstellbar. Ordnerfilter und Zähler folgen den sichtbaren Hidden-/System-Einstellungen. Vor dem nächsten Umsetzungsbeginn bei vorgemerkten Punkten nachfragen, welche gemeinsam umgesetzt werden sollen. Ausdrücklich zurückgestellte Funktionen bleiben ausgenommen.

- Stand 0.6.8 freigegeben: gezielte Optimierung bei gleichem Funktionsumfang in C#/WPF, Wartezeit 0..3000 ms und zusätzliche Tastatureingabe für Wartezeit/Deckkraft. 500 ms/75 % bleiben Standards; ältere Werte über 3000 auf 3000 begrenzen. Keine anderen vorgemerkten Funktionen hinzufügen. Messungen und Gültigkeitsregeln in docs/PERFORMANCE.md.

- Stand 0.7.0 freigegeben/umgesetzt: rechte rekursive Namenssuche und nutzungspriorisierter Indexcache, Standard 1024 MB, Reiter Suchindex mit Verbrauch/Limit/Pause/Löschen/Neuaufbau. Nur angebundene Quellen, kein Netzwerkscan, keine Inhaltssuche oder Cloud-Originaldownloads. Verdrängte Bereiche direkt nachsuchen; nicht als leer behandeln. Details/Grenzen in docs/SUCHE.md. Index-/Cachedateien mit privaten Metadaten niemals in Repository oder Auslieferung übernehmen.

- Stand 0.7.1: große Suchtreffer im Hintergrund abbrechbar aufbereiten; keine Vollsuchneustarts durch normale Dateisystemaktivität, F5-Hinweis für fertige Treffer. Kompakte Header: Suchfeld 12→10 Zeichen, Filterlabel kürzen, Titel zuletzt; bestehende Pane-Mindestbreiten erhalten. Cacheregler .5–5 GB in halben GB-Stufen, freies Zahlenfeld auch darüber, Anzeige in GB, Standard 1 GB. Details/Validierung in docs/STAND.md.

- Stand 0.7.2: Suchfeld Explorer-ähnlich groß und pfadfeldhoch, mit Lupe/Kreuz; bei Enge zuerst ausblenden (ersetzt zehn-Zeichen-Regel). Checkbox bei gesetztem Filter mit Anzahl ausgeblendeter Listeneinträge. Navigation links/Mitte beendet und leert Suche, nun freigegeben. Nur Einstellungsfenster: Übernehmen offen, OK schließen. Cache-Diagnose mit aktivem Limit/eindeutigen Fehlerpfaden/HRESULT und atomarer Ersetzung verbessert. Index weiterhin im lokalen Benutzerprofil, kompatibel zum Bestand.

- Stand 0.7.3 freigegeben: direkte persistierte Indexsuche unabhängig von Hintergrundvalidierung; globale Ordner-/Dateizahlen und Erstlauf-/Abgleichstatus in Einstellungen; rekursive, abbrechbare Mehrfach-Eigenschaften einschließlich Hidden/System und deduplizierter Auswahl. Titel über 20 Textzeichen vor Suchfeld kürzen, volle Pfad-Tooltips erhalten. Einstellungen rechtsbündig OK/Abbrechen/Übernehmen. Normale Fußzeile Gesamtbestand | Auswahl jeweils Ordner · Dateien · Größe; Suche nur gefundene Ordner/Dateien und Laufstatus. Eigene Profile und integrierter Papierkorb weiterhin später; Update/Installer weiterhin unbefristet zurückgestellt.

- Stand 0.7.4 vom Nutzer mit „mach es so“ freigegeben: gemeinsamer benutzerspezifischer Hintergrundindex auch ohne Explorer-Fenster, optionaler Autostart bei Windows-Anmeldung (Standard aus), Hintergrundbetrieb Standard an, Tray Öffnen/Einstellungen/Pause/Fortsetzen/vollständig Beenden. HKCU-Autostart ist nur für diese Funktion freigegeben; Installer/Updates/sonstige Integrationen bleiben zurückgestellt. Ein Indexbesitzer je Profil, IPC nur gleicher Benutzer/Rechteebene; keine echten Nutzerquellen/Autostarteinträge für Tests. Eigene Prozessfixtures und GUID-Registrierungsschlüssel verwenden. Details docs/HINTERGRUNDINDEX.md.

- Stand 0.7.5 freigegeben/umgesetzt: alle kürzlich gesammelten Änderungen gemeinsam. Mehrere unabhängige Fenster pro Indexprozess (Schaltfläche, Strg+N, EXE, Tray), gemeinsame globale Einstellungen und verlustfrei zusammengeführte Ordnerpräferenzen. Eigenschaften zusätzlich mit exakten Bytes. Oberflächentexte knapp, „Verweildauer“, Allgemein „Standardwerte für den rechten Bereich“. Ausführliche Benutzeranleitung unter Hilfe, scrollbar und frei größenverstellbar. Mitte weiter Name aufsteigend. Länger zurückgestellte Funktionen unverändert.

- Stand 0.7.6: Start entlasten und Indexöffnung/Namenssuche optimieren, Cacheformat kompatibel. Ersterfassung in vereinbarter Reihenfolge vom Benutzerprofil auf C: bis privatem OneDrive. Der Datei-Drop führt bei erkannten Quellengrenzen standardmäßig Kopieren aus, innerhalb einer Quelle Verschieben. Windows-Dateilistenformat und Umschalttasten erhalten. Ziehzeiger mit 16-DIP-Dateisymbol und 18-DIP-Aktionskästchen.
