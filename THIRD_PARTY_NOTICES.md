# Komponentenstand des Prototyps

Seit 0.8.0 werden Archivfunktionen über das separat installierte 7-Zip von Igor Pavlov ausgeführt. Getestet mit [7-Zip 26.06](https://github.com/ip7z/7zip/releases/tag/26.06). PathWise liefert weder 7-Zip-Dateien noch dessen Quellcode mit. Für 7-Zip gelten die [Lizenzhinweise des Herstellers](https://www.7-zip.org/license.txt), einschliesslich LGPL, BSD und unRAR-Einschränkung.

Der Quellcode des Prototyps enthält keine übernommenen Drittanbieter-Bibliotheken aus fremden Softwareprodukten kopierten Grafikdateien. Es werden keine zusätzlichen NuGet-Pakete bezogen.

Verwendete Plattform: .NET 10, WPF und Windows-Schnittstellen. Die Programmversion wird frameworkabhängig ausgeliefert und verwendet das auf dem Zielrechner installierte .NET Windows Desktop Runtime. Die Runtime wird diesem Archiv nicht beigelegt.

Einzelne Oberflächensymbole verwenden unter Windows installierte Systemschriftarten; Schriftdateien werden nicht mitgeliefert. Ab Version 0.2.1 werden Dateityp- und Ordnersymbole zur Laufzeit über SHGetFileInfo mit SHGFI_USEFILEATTRIBUTES bezogen. Es werden keine aus Windows oder anderen Anwendungen kopierten Grafikressourcen mitgeliefert. Einfache Rückfallsymbole sind eigene WPF-Geometrien.

Ab Version 0.2.0 werden die dokumentierten Windows-Shell-Schnittstellen IFileOperation, IShellLinkW/IPersistFile, SHOpenWithDialog und ShellExecuteEx über eigene Schnittstellendeklarationen verwendet. Es wird keine externe Shell-Bibliothek eingebunden. Referenzen:

- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nn-shobjidl_core-ifileoperation
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ifileoperation-setoperationflags
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nn-shobjidl_core-ishelllinkw
- https://learn.microsoft.com/en-us/windows/win32/shell/datascenarios
- https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetfileinfow

Für spätere zusätzliche Komponenten müssen vor Übernahme konkrete Version, Herkunft, Lizenz, Abhängigkeiten und notwendige Lizenzhinweise dokumentiert werden. Für den Projektcode gilt die [Pathwise Explorer Source License](LICENSE).
Ab Version 0.2.4 werden Navigationsicons zusätzlich über SHParseDisplayName und SHGetFileInfo mit PIDL bzw. registriertem Ordnerpfad bezogen. Es werden weiterhin keine kopierten Icondateien oder zusätzlichen Bibliotheken mitgeliefert.


Ab 0.3.0 wird das vom Nutzer freigegebene, mit Bildgenerierung erstellte Logo ohne Schrift als PNG/ICO mitgeliefert. Es wurden dafür keine Windows-, Office- oder Fremdprogramm-Icons kopiert. Die Regeln für Namen und Logo stehen in der [Pathwise Explorer Source License](LICENSE).

WPF-Fluent ist Teil der installierten .NET-10-WPF-Plattform; keine zusätzlichen Pakete. Cloudprovider-Icons werden ausschließlich aus den auf dem Zielrechner registrierten Ressourcen zur Laufzeit abgefragt und nicht im Archiv verteilt. Ergänzende Windows-Schnittstelle: SHDefExtractIcon.

Ab 0.4.0 wird der Windows-Papierkorb als virtueller bekannter Ordner über SHGetKnownFolderIDList und ShellExecuteEx geöffnet; die von Windows erzeugte PIDL wird mit ILFree freigegeben. Keine zusätzliche Bibliothek und keine übernommenen Quelltexte. Das Papierkorbsymbol wird zur Laufzeit über die vorhandene Windows-Shell-Abfrage geladen.


Ab 0.5.0 verwendet PathWise die installierte Windows Shell.Application über COM (eigene Aufrufe, keine zusätzliche Bibliothek). Die Liste angehefteter Ordner und die Befehle pintohome/unpinfromhome werden auf dem jeweiligen Windows-System abgefragt/ausgeführt. Es werden weder Windows-Quelltexte noch Jump-List-Dateien übernommen oder ausgeliefert. Allgemeine API-Referenz: https://learn.microsoft.com/en-us/windows/win32/shell/folderitem-invokeverb . Die spezifischen Schnellzugriff-Bezeichner sind nicht vollständig als versionsunabhängige Verwaltungs-API dokumentiert; Kompatibilitätsgrenze siehe README.

Ab 0.6.0 werden IShellItemImageFactory, IInitializeWithItem und IThumbnailProvider über eigene COM-Deklarationen genutzt. Registrierte Cloud-Thumbnailanbieter werden auf dem Zielsystem geladen; deren Binärdateien werden nicht mitgeliefert. Lokale Miniaturen verwenden installierte Windows-Anbieter. Synthetische Testbilder verwenden WPF. Der virtualisierende Symbol-Panel ist eigene Implementierung. Keine zusätzliche UI-/Thumbnail-Bibliothek, keine neuen NuGet-Abhängigkeiten und kein kopierter Beispielcode.
Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-ishellitemimagefactory-getimage
- https://learn.microsoft.com/en-us/windows/win32/api/thumbcache/nn-thumbcache-ithumbnailprovider
- https://learn.microsoft.com/en-us/windows/win32/api/propsys/nn-propsys-iinitializewithitem

Ab 0.6.1 verwendet die Anwendung SHGetImageList und eine eigene IImageList-Schnittstellendeklaration (benötigtes VTable-Präfix) zum ausschließlich lesenden Abruf installierter Windows-Systemicons in 32/48/256 Pixel. Typindex über SHGetFileInfo/SHGFI_USEFILEATTRIBUTES mit synthetischem Namen. app.manifest aktiviert die installierten Common Controls 6. Keine Windows-/Office-Icondateien, Plattformbibliotheken oder fremden Beispielimplementierungen werden mitgeliefert.
Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shgetimagelist
- https://learn.microsoft.com/en-us/windows/win32/api/commoncontrols/nf-commoncontrols-iimagelist-geticon

Ab 0.6.2 werden Windows-Dateieigenschaften über eigene SHGetPropertyStoreFromParsingName/IPropertyStore-/PROPVARIANT-Deklarationen gelesen. Installierte Windows-Propertyhandler werden nicht mitgeliefert; für Cloudpfade werden sie durch GPS_FASTPROPERTIESONLY nicht geladen. Tooltips/Scrollkopplung/Strg-Mausrad sind eigene Erweiterungen vorhandener WPF-Controls, ohne übernommene ControlTemplates oder neue Pakete. Keine neue Drittanbieter-Abhängigkeit.
Referenzen:
- https://learn.microsoft.com/en-us/windows/win32/api/shobjidl_core/nf-shobjidl_core-shgetpropertystorefromparsingname
- https://learn.microsoft.com/en-us/windows/win32/api/propsys/ne-propsys-getpropertystoreflags

Ab 0.6.5 werden für Ordnerfilter eigene Windows-Deklarationen zu CreateFile/FILE_ATTRIBUTE_TAG_INFO/GetFileInformationByHandleEx verwendet, ausschließlich für Verzeichnis-/Reparse-Metadaten. Tooltips verwenden vorhandene WPF-CustomPopupPlacementCallback-Funktion sowie eigene GetCursorPos-/MonitorFromPoint-/GetMonitorInfo-Deklarationen. Keine zusätzliche Bibliothek, keine übernommenen Beispielvorlagen, keine mitgelieferten Systemkomponenten.
Referenzen:
- https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/how-to-specify-a-custom-popup-position
- https://learn.microsoft.com/en-us/windows/win32/api/winbase/ns-winbase-file_attribute_tag_info

Ab 0.7.4: Hintergrundbetrieb nutzt ausschließlich bestehende Windows/.NET-Plattformschnittstellen: lokale Named Pipes mit CurrentUserOnly, benutzerspezifische HKCU-Run-Registrierung, Shell_NotifyIconW/NOTIFYICONDATAW, RegisterWindowMessageW, ExtractIconExW, DestroyIcon, SetForegroundWindow und PostMessageW. Eigene Interop-Deklarationen nach dokumentierten APIs; keine fremde Tray-/Dienstbibliothek oder Beispielimplementierung übernommen. Programmsymbol aus eigener freigegebener EXE-Ressource; keine zusätzlichen Windows-Binärdateien verteilt. Framework-/Plattformbasis weiterhin .NET 10 LTS und Windows 11. Quellen in docs/HINTERGRUNDINDEX.md.

Ab 0.7.6 nutzt die Quellenzuordnung WNetGetConnectionW sowie CreateFileW und IOCTL_STORAGE_QUERY_PROPERTY aus Windows. Die Ziehdarstellung kombiniert einen eigenen gezeichneten Zeiger mit vorhandenen Windows-Dateitypsymbolen zur Laufzeit. Keine zusätzliche Bibliothek oder Windows-Icondatei wird mitgeliefert.

Ab 0.7.7 greift PathWise über eigene P/Invoke-Deklarationen auf winsqlite3.dll aus Windows System32 zu. Die Windows-Systembibliothek und SQLite-Quellcode werden nicht mitgeliefert. Der Entwicklungsrechner meldete SQLite 3.53.4. Die tatsächlich verwendete Version hängt von Windows ab. Upstream SQLite steht in der Public Domain. Keine zusätzliche NuGet-Abhängigkeit. [Microsoft zur Windows-SQLite-Variante](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/custom-versions) · [SQLite-Lizenzhinweise](https://www.sqlite.org/copyright.html)
