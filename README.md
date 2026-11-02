# Don Camillo · Personalverwaltung

Offline-Arbeitsplatz für eine Pizzeria. C#, WPF und die Windows-SQLite-Bibliothek. Zielsystem ist Windows 10/11 x64 mit aktiviertem .NET Framework 4.x.

## Einrichtung vom USB-Stick

Den Inhalt des USB-Pakets vollständig entpacken und auf den Stick kopieren. Am Ziel-PC unter dem vorgesehenen Windows-Benutzer Einrichten.cmd ausführen. Die Einrichtung kopiert die Anwendung lokal, erstellt eine Desktop-Verknüpfung und öffnet die Admin-Anmeldung. Bei einem neuen Arbeitsplatz lautet das Startpasswort 123. Vorhandene Arbeitsplätze behalten ihr Passwort. Für Änderungen auf der Anmeldeseite IT-Support wählen, das Support-Passwort bestätigen und im folgenden Fenster das neue Admin-Passwort zweimal eingeben.

## Erster Monat

Unter Personal Name, Rolle, Stundenlohn, dessen Gültigkeitsmonat, Jahresurlaub und Anfangsguthaben in Minuten eintragen. Schichten mit Beginn, Ende und optionaler Pause buchen. Eine Nachtschicht gehört zum Monat ihres Beginns. Eine fehlerhafte offene Schicht kann entfernt und neu eingetragen werden.

Urlaub wird tageweise für geplante Arbeitstage erfasst. Vor jedem Abschluss den für Arbeitsstunden verfügbaren Bruttobetrag von der Lohnabrechnung übernehmen. Urlaubsentgelt und sonstige Vergütungen werden extern ermittelt. Die Software führt das Stundenkonto und beurteilt den Minijob-Status nicht. Der Abschluss bewertet das Guthaben zum für diesen Monat hinterlegten Lohn. Den ersten Monat mit erfassten Zeiten zuerst abschließen, anschließend lückenlos monatlich fortfahren. Bestätigte Abschlüsse sperren den Zeitraum. Vor einem Abschluss empfiehlt sich eine Sicherung.

## Daten und Sicherung

Die Datenbank liegt unter %LOCALAPPDATA%\DonCamillo\Personal.db im Windows-Benutzerprofil. Das Admin-Passwort schützt den App-Zugang, die Datenbank ist unverschlüsselt. Sicherungen über die Ansicht Sicherung erstellen oder wiederherstellen. Beim Wiederherstellen wird der aktuelle Bestand im Datenordner gesichert. Danach gilt das Admin-Passwort der eingespielten Sicherung.

## Build und Prüfung

DonCamillo.csproj mit dem 64-Bit-MSBuild des Windows .NET Frameworks bauen. Test.ps1 mit Windows PowerShell im STA-Modus aus dem Projektordner ausführen. Die Prüfung verwendet eine separate Testdatenbank.

Im Monatsabschluss zeigt die Teamliste die Arbeitszeit je Person einschließlich Personen ohne Schichten. Nach Namen oder Rolle suchen und nach Namen oder Stunden sortieren. Über Arbeitszeiten bearbeiten einzelne offene Schichten korrigieren oder hinzufügen. Das Auszahlungsbudget wird erst unter Abrechnung öffnen benötigt.


V4: Arbeitszeitmodelle im eigenen Fenster pro Person mit Stundenlohn und monatlichem Budget pflegen. In der Abrechnung ein Modell auswählen oder direkt hinzufügen. Der Modelllohn gilt für die betreffende Abrechnung. PDF-Sicherungen enthalten den lesbaren Bericht und den vollständigen eingebetteten Datenbestand und können über Sicherung wiederherstellen eingespielt werden.
