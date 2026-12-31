---
title: "05: Notizblock mit Dateispeicher"
description: "Ein Notizblock für Welten, der Text mit FileStorage auf dem Datenträger speichert, Weltberechtigungen anfordert und Eingaben per UI-Ereignis erhält."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Dieser Notizblock für Welten speichert Text über mehrere Besuche hinweg auf dem Computer des Spielers. Der Spieler gibt Text in ein `TMP_InputField` ein und kann ihn über die Schaltflächen Save, Load und Clear mit `FileStorage` in einer Datei speichern, daraus laden und löschen. Beim ersten Laden fordert das Skript die Berechtigung für den Dateispeicher mit einem Speicherkontingent von 64 KB an. Auch bei einer Ablehnung bleibt es mit einer entsprechenden Statusmeldung funktionsfähig. Dateispeicher gibt es nur in Welten.

## Einrichtung der Szene [#scene-setup]

1. In der Welt einen `Canvas` im Weltkoordinatensystem anlegen.
2. Darunter ein `TMP_InputField` für die Texteingabe hinzufügen und bei Bedarf die mehrzeilige Eingabe aktivieren.
3. Ein untergeordnetes `TextMeshProUGUI` für Statusmeldungen und bei Bedarf ein zweites für die zusätzliche Anzeige des geladenen Textes hinzufügen.
4. Drei untergeordnete `Button`-Objekte hinzufügen: `SaveBtn`, `LoadBtn` und `ClearBtn`.
5. Ein GameObject mit der Komponente `Notepad` anlegen. In `Input Field` das Eingabefeld, in `Status Label` die Statusanzeige und in `Display Label` die zusätzliche Textanzeige zuweisen (oder dieses Feld leer lassen). Der Standardwert von `File Name` lautet `notepad.txt`.
6. In der Liste On Value Changed (String) des Eingabefeldes einen Eintrag mit `Notepad` als Ziel hinzufügen und im oberen dynamischen Abschnitt `OnTextChanged` auswählen, damit bei jedem Tastendruck der aktuelle Text übergeben wird.
7. In der Liste On Click () der jeweiligen Schaltfläche `OnSaveClicked`, `OnLoadClicked` oder `OnClearClicked` auswählen.

## Code [#code]

Dieses Skript ist für Welten vorgesehen.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

Das Skript steht auch unter [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs) zum Download bereit.

Skripte können auf `TMP_InputField` einschließlich `text` und `SetTextWithoutNotify` zugreifen. Beim Laden oder Leeren verwendet das Skript `SetTextWithoutNotify`, damit die Änderung des Feldinhalts über On Value Changed keinen erneuten Aufruf von `OnTextChanged` auslöst. Wie jeder Schreibzugriff ist dies nur bei einem Eingabefeld möglich, das zur eigenen Welt gehört.

## Anzeige für den Spieler [#what-the-player-sees]

`WorldPermissions.Request(...)` in `Start` öffnet das Quick Menu mit der Abfrage "World Requesting Permissions" und den Schaltflächen Review und Ignore. Sie fragt den Spieler, ob er die Berechtigungen prüfen möchte. Review öffnet die Seite Configure World Permissions mit den angeforderten Voreinstellungen für File Storage, Read User Files und einen Schieberegler für das Speicherkontingent mit der Anzeige "File Storage Limit: 64 KB". Der Spieler kann jede Einstellung ändern und mit Apply bestätigen.

Das Spiel zeigt die Abfrage höchstens einmal pro Weltladevorgang an und nur, wenn die angeforderten Berechtigungen von den zuvor für diese Welt gespeicherten Einstellungen des Spielers abweichen. Dabei werden alle Felder einschließlich des Speicherkontingents berücksichtigt. Hat der Spieler den Schieberegler auf einen anderen Wert gestellt, gilt die nächste Anfrage nach einem erneuten Beitritt als abweichend und löst die Abfrage erneut aus.

## Ablauf der Berechtigungsanfrage [#permission-flow]

1. Beim Laden der Welt liest das Spiel die für diese Welt gespeicherten Einstellungen des Spielers und ruft `OnWorldPermissionsChanged` mit diesen Einstellungen auf. Die Methode wird anhand ihres Namens erkannt und benötigt daher kein Attribut. Beim ersten Besuch ist noch keine Berechtigung erteilt.
2. `Start` sendet die Anfrage. Sie umfasst `FileStorageReadRawFiles`, weil das erstmalige Speichern einer neuen Datei im aktuellen Spiel-Build ohne diese Berechtigung eine Ausnahme auslöst (siehe [Dateispeicher](../file-storage.md#differences-in-the-current-game-build)). Der `try`/`catch`-Block beim Speichern meldet diesen Fall in der Statuszeile.
3. Sobald der Spieler Apply auswählt, speichert das Spiel seine Einstellungen und ruft `OnWorldPermissionsChanged` erneut auf. Das Skript liest `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` erneut aus und lädt die Notiz.
4. Bei späteren Besuchen werden die gespeicherten Einstellungen auf dieselbe Weise übermittelt, sodass die Notiz ohne Abfrage geladen wird. `permissionsRequested` verhindert lediglich eine zweite Anfrage des Skripts innerhalb derselben Sitzung.

Der Spieler kann die Berechtigungsseite der Welt später erneut über das Spielmenü öffnen. Sobald er eine Änderung bestätigt, empfängt das Skript nochmals `OnWorldPermissionsChanged`. Unter [Weltberechtigungen](../world-permissions.md) ist die Abfrage ausführlich beschrieben.

## Was geschieht, wenn die Berechtigung fehlt? [#when-permission-is-denied]

Bei deaktiviertem File Storage lösen alle Aufrufe von `FileStorage` außer `GetTotalCapacity()` eine Ausnahme aus. Die Meldung lautet `File Storage API is currently not permitted.`, gefolgt von `You must request permissions from the user and the user must accept.` in einer zweiten Zeile. Deshalb prüfen Save und Load zuerst `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`. Jeder Ereignishandler fängt Ausnahmen bei Dateizugriffen mit `try`/`catch` ab (Clear verlässt sich allein auf die Ausnahmebehandlung). Lehnt der Spieler die Anfrage ab oder deaktiviert er die Berechtigung später, bleibt die Benutzeroberfläche bedienbar. Save, Load und Clear zeigen die Ursache des Fehlers in der Statuszeile an.

Weitere Fehlerquellen sind das Speicherkontingent (ein Schreibzugriff, der das Limit überschreiten würde, löst die Ausnahme `The directory size limit was reach...` aus), die Begrenzung auf 1000 Dateien und die Dateinamen. Unzulässige Zeichen werden aus Dateinamen entfernt, Namen werden auf ungefähr 100 Zeichen gekürzt und Namen mit der Endung `.wasmdata` werden abgelehnt. Im aktuellen Spiel-Build löst `ReadFile` bei einer nicht existierenden Datei eine Ausnahme aus, weshalb das Skript zuerst `FileExists` prüft.

## Speicherort der Notiz [#where-the-note-is-saved]

Das Spiel legt die Daten jeder Welt unter `%LOCALAPPDATA%\ChilloutVR\WorldData\` in einem nach der ID der Welt benannten Ordner ab. Das Skript speichert seine Dateien verschlüsselt im Unterordner `LocalStorage`. Die Berechtigungseinstellungen des Spielers liegen daneben in `WasmPermissions.json`. Die Schaltfläche Open Storage Folder auf der Berechtigungsseite öffnet den Ordner `LocalStorage`.

Build & Test weist der Welt eine eigene ID zu, die sich von der ID der hochgeladenen Welt unterscheidet. Eine Build & Test-Sitzung hat daher einen eigenen Ordner, eine eigene gespeicherte Notiz und eigene Berechtigungseinstellungen. Beim Besuch der hochgeladenen Welt erscheint die Abfrage erneut. Auf der Berechtigungsseite (über Review in der Abfrage erreichbar) steht die ID der Welt unter dem Seitentitel. Die Schaltfläche Open Storage Folder öffnet den Ordner `LocalStorage` dieser Welt.

Um beim Test von vorne zu beginnen, lässt sich `WasmPermissions.json` löschen, sodass die Abfrage erneut erscheint. Durch Löschen des gesamten Ordners wird auch die gespeicherte Notiz entfernt.

## Unterstützte Inhaltstypen [#where-it-works]

`FileStorage`, `WorldPermissions` und `OnWorldPermissionsChanged` sind für Welten vorgesehen. In einem Prop lassen sich die Aufrufe kompilieren, bleiben aber ohne Wirkung. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` bleibt `false`, sodass dieses Skript dauerhaft "Waiting for storage permission..." anzeigt. Bei einem Avatar löst im aktuellen Spiel-Build bereits der Schreibzugriff auf die Statusanzeige eine Ausnahme aus, sodass überhaupt keine Anzeige erfolgt. Die eigene Kopie des Avatars beim Avatarträger empfängt zwar das Ereignis `OnWorldPermissionsChanged` der Welt, die Aufrufe von `FileStorage` bleiben aber ohne Wirkung ([Weltberechtigungen](../world-permissions.md#props-and-avatars)). Die Textverarbeitung und `Encoding.UTF8` funktionieren in allen Inhaltstypen.

`FileStorage` ist je Spieler und Welt getrennt. Jeder Spieler hat eine eigene `notepad.txt` auf seinem Computer, die kein anderer Spieler lesen kann.

## Test [#test-it]

1. Im CCK-Builder Build & Test verwenden. Beim Laden der Welt erscheint die Berechtigungsabfrage. Review auswählen, prüfen, ob File Storage und Read User Files aktiviert sind, und Apply auswählen. In der Statuszeile erscheint "No saved note." (das Skript setzt zunächst "Permission granted.", ersetzt die Meldung aber beim Laden noch im selben Frame).
2. Einen Text eingeben und Save auswählen. Die Statuszeile zeigt die Anzahl der gespeicherten Bytes an.
3. Der Welt erneut beitreten und Load auswählen (oder abwarten, da das Skript beim Start lädt). Der gespeicherte Text erscheint erneut.
4. `WasmPermissions.json` wie oben beschrieben löschen, der Welt erneut beitreten und diesmal Ignore auswählen. Save, Load und Clear melden nun die fehlende Berechtigung, anstatt ohne Fehlermeldung zu scheitern.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Notizen | Eine als `public` deklarierte und mit `[ExternallyVisible]` gekennzeichnete Methode `void SetFileName(string)` ergänzen und über ein `TMP_Dropdown` aufrufen. |
| Automatisches Speichern | In `OnTextChanged` ein Flag für ungespeicherte Änderungen setzen und in `Update` speichern, sobald seit der letzten Texteingabe eine Sekunde vergangen ist. |
| Anzeige des Speicherkontingents | `FileStorage.GetTotalSize()` und `FileStorage.GetTotalCapacity()` alle paar Sekunden abfragen und daraus eine Anzeige wie `"Used: 12.3 KB of 64.0 KB"` erstellen. |
| Binärformate | Die zu speichernden Daten mit `WasmScripting.BufferWriter` erzeugen und `writer.Span` an `FileStorage.WriteFile` übergeben. Anschließend die Daten mit `new BufferReader(file.Bytes)` wieder einlesen. Das [Idle-Spiel](world/idle.md) verwendet dieses Verfahren. |

Unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) ist beschrieben, wie der Text aus dem Eingabefeld an `OnTextChanged` übergeben wird.
