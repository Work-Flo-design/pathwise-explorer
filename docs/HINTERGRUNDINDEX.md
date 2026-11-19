# Hintergrundindex ab 0.7.4

Stand: 18.11.2026.

## Bedienung

Unter Einstellungen → Suchindex:
- „Index bei geschlossenem Fenster weiterführen“: standardmäßig an.
- „Bei Windows-Anmeldung im Hintergrund starten“: optional, standardmäßig aus. Übernehmen oder OK registriert den Autostart nur für das aktuelle Benutzerkonto.
- „Automatische Indexierung pausieren“ und Cacheverwaltung bleiben erhalten.

Das Symbol neben der Windows-Uhr öffnet PathWise oder die Einstellungen, pausiert/reaktiviert die automatische Erfassung und bietet „PathWise vollständig beenden“. Windows kann das Symbol im ausgeklappten Infobereich verbergen. Bei deaktiviertem Hintergrundbetrieb schließt das letzte Explorer-Fenster den Prozess vollständig. Die Hintergrundoption wird erst mit Übernehmen/OK wirksam; Abbrechen verändert keine Registrierung.

Vor einem Versionswechsel PathWise vollständig beenden, anschließend die neue EXE starten. Die bisherige Version 0.7.3 besitzt noch keinen Hintergrundbetrieb; dort genügt Schließen des Fensters. Bei späteren Versionen das Tray-Menü verwenden. Nach Verschieben eines portablen Programmordners Autostart in der neuen EXE erneut übernehmen; der Registrierungseintrag verweist auf einen absoluten Programmpfad. Installer und automatische Updates bleiben zurückgestellt.

## Aufbau und Besitz

Ein Prozess PathwiseExplorer.exe pro Benutzerprofil, mit oder ohne Explorer-Fenster. App und BackgroundIndexHost besitzen die gemeinsame SearchIndex-Instanz. Fenster borgen diese Instanz, melden ihre Beobachter beim Schließen ab und beenden den Index nicht. Der Kopf des Programms bzw. ein zweiter EXE-Start öffnet das Fenster in der bestehenden Instanz. Es gibt keine zweite Indexdatei für die Oberfläche und keinen Windows-Systemdienst.

session.lock im lokalen privaten PathwiseExplorer-Profil wird mit exklusiver Dateifreigabe für die Prozesslebensdauer gehalten. Das verhindert mehrere neue Indexbesitzer, auch beim erneuten Start einer portablen Kopie. Der Betrieb ohne Fenster besitzt keinen MainWindow-Objektbaum. Nach Fensterende werden Timer, Ereignisabonnements, Navigation und Suchaufträge freigegeben; erneutes Öffnen erzeugt ein Fenster mit den gespeicherten Einstellungen. Hintergrundlimit, Pause und Cache-Neuaufbau gelten für denselben Besitzer.

Aktivierung über eine lokale Named Pipe mit aus dem Profil abgeleitetem Namen, PipeOptions.CurrentUserOnly und gleicher Rechteebene. Das Protokoll akzeptiert ausschließlich ein festes Aktivierungsbyte, keine Dateipfade oder Befehlszeilen. Verbindungen sind zeitlich und in der Datenmenge begrenzt. Dateisperre und Pipe werden bei Prozessende freigegeben. Ältere Versionen vor 0.7.4 kennen diese Besitzsperre nicht und müssen vor dem Wechsel geschlossen werden.

## Start und Laufzeit

Autostart verwendet ausschließlich HKCU/Software/Microsoft/Windows/CurrentVersion/Run, Wert PathwiseExplorer:
"vollständiger Pfad zur PathwiseExplorer.exe" --background

Keine Administratorrechte, kein HKLM-Eintrag, keine Windows-Dienstinstallation, kein Installer. Vor Benutzeranmeldung arbeitet dieser Prozess nicht. Ein doppelter Autostart beendet nur den zusätzlichen Start. Der Autostartschalter registriert den Start; zusätzlich von Windows oder einer Organisation gesetzte Autostartsperren werden nicht umgangen.

Das Symbol wird über Shell_NotifyIconW und ein unsichtbares Nachrichtenfenster verwaltet. Verwendet wird das freigegebene Programmlogo aus der eigenen EXE. Nach Neustart der Windows-Taskleiste erneut hinzufügen, sofern Hintergrundbetrieb gewünscht ist; bei noch nicht verfügbarer Taskleiste später erneut versuchen. Keine weitere Bibliothek.

Alle fünf Sekunden nur den billigen Pausen-/Arbeitszustand abfragen, keine komplette Zählung des großen Index für den Tray-Text. Vollständige Zahlen nur bei geöffneten Einstellungen. Quellen etwa minütlich neu entdecken; langsame Shell-/Netzwerkermittlung außerhalb der Oberfläche und erst nach Anstoßen bekannter lokaler/Cloud-Wurzeln. Ein Hängen eines nativen Providers kann die Ermittlung einzelner Quellen verzögern; die unabhängige Oberfläche bleibt bedienbar.

## Quellen, Aktualität und Grenzen

Nur vorhandene Laufwerke, bekannte Benutzerordner einschließlich Downloads, registrierte Cloudpfade, angeheftete Ordner und ausdrücklich hinterlegte Netzwerkziele. Keine Server-/Freigabensuche und keine Graph-Anmeldung. Bestehender Cache bleibt im lokalen Benutzerprofil kompatibel, Größenlimit/Verdrängung unverändert. Keine Inhaltsöffnung oder Cloud-Originaldownloads für die Erfassung.

Erster Metadatendurchlauf; danach Änderungsereignisse pro Elternordner bündeln. Auch OneDrive-Synchronisierung erzeugt lokale Änderungen, sobald sie im angebundenen lokalen Namensraum angekommen sind. Nicht synchronisierte reine Cloudbereiche werden nicht dadurch sichtbar. Nach Neustart Metadatenabgleich, da Änderungen während Prozessende/Ausschalten möglich bleiben.

Später entdeckte Quellen an den bestehenden Arbeiter anhängen. Fehlerhafte Überwachungen freigeben und erneut einrichten, vor parallelen Doppelregistrierungen schützen. Benachrichtigungspuffer 64 KiB. Bei erkannten Überwachungslücken alle noch gespeicherten Sätze im betroffenen Teilbaum zur erneuten Metadatenprüfung vormerken; erneutes Einrichten eines Beobachters darf diese Reparatur nicht überspringen. Unerreichbare Quellen später erneut versuchen. Vollständige Ereignisverlustfreiheit wird nicht behauptet. Suchabfragen können verdrängte Daten weiterhin direkt lesen, auch bei pausierter automatischer Erfassung.

## Prüfung

Isolierter --session-probe=<GUID>-Modus unter work/session-probe-<GUID> mit eigener Datenwurzel, Einstellungen, Cache, Besitzsperre und Pipe. Keine echten Nutzerquellen indexieren, keinen echten Autostart ändern. Der Modus akzeptiert keinen frei wählbaren Profilpfad. Tests steuern nur ihre selbst gestarteten Prozesse und entfernen ausschließlich deren eigene GUID-Daten.

Geprüft werden fensterloser Start, Änderungen bei geschlossenem Fenster, gemeinsame Indexidentität bei realer Suche, zweiter Programmstart, Pause/Fortsetzen, Neuaufbau und anschließende Suche mit der neuen gemeinsamen Instanz, vollständiges Beenden und Freigabe des Besitzes. Native Tray-Registrierung mit dem eigenen Programmsymbol und Menüaktionen. Autostartregistrierung/-entfernung ausschließlich in einem eigens angelegten GUID-Testschlüssel, nicht im echten Run-Schlüssel.

## Plattformquellen

- [Windows-Autostart bei Anmeldung](https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys)
- [Lokale Pipe auf denselben Benutzer und dieselbe Rechteebene beschränken](https://learn.microsoft.com/en-us/dotnet/api/system.io.pipes.pipeoptions?view=net-10.0)
- [Windows-Infobereich](https://learn.microsoft.com/en-us/windows/win32/shell/notification-area)
- [Benachrichtigungsstruktur](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/ns-shellapi-notifyicondataw)
- [Dateiüberwachung und Puffergrenzen](https://learn.microsoft.com/en-us/dotnet/api/system.io.filesystemwatcher.internalbuffersize?view=net-10.0)

## Mehrere Fenster ab 0.7.5

Ein gemeinsamer Prozess kann mehrere unabhängige Explorer-Fenster besitzen. Ein normaler zusätzlicher EXE-Start, Strg+N, „Neues Fenster“ oder der entsprechende Tray-Menüpunkt erzeugt ein weiteres Fenster. Der normale Öffnen-Eintrag im Tray aktiviert ein vorhandenes Fenster oder öffnet das erste. Bei deaktiviertem Hintergrundbetrieb beendet erst das letzte geschlossene Fenster den Prozess. Vollständig Beenden prüft zuerst, ob in einem Fenster eine Dateiaktion läuft, und schließt dann alle Fenster.

Globale Einstellungen werden synchronisiert; Navigation und laufende Auswahl bleiben pro Fenster. Speichern führt nur die gegenüber dem Ausgangsstand tatsächlich veränderten Ordnerpräferenzen und globalen Werte in den aktuellen Stand zusammen. Fenstergeometrie stammt vom jeweils speichernden Fenster. Ein einzelner Einstellungsdialog verhindert konkurrierende Übernahmeaktionen. Nach einem Index-Neuaufbau borgen spätere Abfragen aus allen Fenstern die neue gemeinsame Instanz.

Die isolierte Probe umfasst zwei/drei Fenster, erneutes Öffnen, Dateitransfers über echte Drop-Ereignisse, CF_HDROP-Payload und die korrekte Rückmeldung beim nativen Verschieben. Die ursprüngliche Beschränkung auf ein Fenster ist damit aufgehoben.
