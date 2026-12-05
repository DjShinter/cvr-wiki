---
title: "05: Notizblock mit Dateispeicher"
description: Ein Notizblock für Welten, der Text über UI-Ereignisse entgegennimmt, Weltberechtigungen anfragt und Text mit FileStorage auf dem Datenträger speichert.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Dieser Notizblock läuft nur in Welten und speichert Text über Sitzungen hinweg auf dem Datenträger. Ein `TMP_InputField` löst `onValueChanged(string)` aus. Durch die Umleitung des persistenten UnityEvent-Aufrufs landet der Text in `OnTextChanged(string)`. Über die Buttons Save, Load und Clear kannst du Text mit `FileStorage` speichern, aus der Datei laden und löschen. Geladener Text erscheint wieder im Eingabefeld. Beim ersten Start fragt das Skript `FileStorageApiAllowed` mit einem Speicherkontingent von 64 KB an. Lehnt der Spieler ab, bleibt die Oberfläche bedienbar und zeigt eine Statusmeldung an.

## Szene einrichten (Weltkontext)

1. Erstelle einen `Canvas` im Weltkoordinatensystem.
2. Füge darunter ein `TMP_InputField` für die Texteingabe hinzu. Mehrzeilige Eingabe ist optional.
3. Lege darunter bei Bedarf ein `TextMeshProUGUI` an, das den geladenen Text zusätzlich anzeigt.
4. Lege darunter ein `TextMeshProUGUI` für Statusmeldungen an.
5. Füge unter dem Canvas drei `Button`-Objekte hinzu. Nenne sie `SaveBtn`, `LoadBtn` und `ClearBtn`.
6. Hänge das Skript `Notepad` an ein GameObject. Weise in `Input Field` das `TMP_InputField` zu und in `Display Label` die zusätzliche Textanzeige, falls du sie angelegt hast. Weise in `Status Label` die Statusanzeige zu. Der Standardwert für `File Name` ist `"notepad.txt"`.
7. Füge beim `TMP_InputField` in der Liste `On Value Changed (String)` einen Aufruf mit `Notepad` als Ziel hinzu und wähle den dynamischen Eintrag `OnTextChanged`. So wird bei jedem Tastendruck der aktuelle Text übergeben.
8. Verbinde `Button.OnClick ()` der drei Buttons jeweils mit `OnSaveClicked`, `OnLoadClicked` oder `OnClearClicked`.
9. Füge dem Wurzelobjekt der Welt einen `CCKWasmProjectDescriptor` hinzu.

## Code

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

Quelldatei `examples/05_Notepad.cs`.

`TMP_InputField` gehört zu den TMPro-Bindungen, einschließlich `text` und `SetTextWithoutNotify`. Beim Laden oder Leeren verwendet das Skript `SetTextWithoutNotify`, damit das Schreiben ins Feld nicht erneut `onValueChanged` auslöst und damit `OnTextChanged` aufruft. Beide Schreibzugriffe setzen voraus, dass das Feld zum eigenen Inhalt gehört (Geltungsbereich `Self`).

## Ablauf der Berechtigungsanfrage

1. Beim ersten Start ruft `Start` die Methode `WorldPermissions.Request(...)` auf. Die Seite mit den Berechtigungen öffnet sich. Dort kann der Spieler zustimmen, das Speicherkontingent anpassen oder die Anfrage ablehnen. Die Anfrage schließt `FileStorageReadRawFiles` ein, weil das erste Speichern einer neuen Datei im aktuellen Spielbuild ohne diese Berechtigung eine Ausnahme auslöst. Unter [Dateispeicher](../file-storage.md#differences-in-the-current-game-build) findest du die Details. Der `try`/`catch`-Block um den Speichervorgang meldet diesen Fall in der Statuszeile.
2. Der Host löst das Spielereignis `OnWorldPermissionsChanged` aus. Die Methode braucht kein Attribut, da sie anhand ihres Namens gefunden wird. Das Skript liest `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` erneut und aktualisiert die Statuszeile.
3. In späteren Sitzungen lädt ChilloutVR die gespeicherten Berechtigungen aus `WasmPermissions.json`, bevor das Skript startet. Nach einer Zustimmung ist `FileStorageApiAllowed` also bereits true. `permissionsRequested` verhindert nur eine zweite Anfrage in derselben Sitzung.

Der Spieler kann die Berechtigungen jederzeit in der ChilloutVR-Oberfläche ändern. Das Skript erhält dann erneut `OnWorldPermissionsChanged`. Unter [Weltberechtigungen](../world-permissions.md) siehst du, wie die Anfrage im Spiel aussieht.

## Dateien auf dem Datenträger

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Jede Datendatei beginnt mit `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`. Danach folgt der mit XOR verschlüsselte Inhalt. Das Skript schreibt zunächst in eine `.part.wasmdata`-Datei. Nach Abschluss des Schreibvorgangs ersetzt diese die alte Datei. Die vollständige API und das Dateiformat findest du unter [Dateispeicher](../file-storage.md).

## Berechtigungsmodell

`FileStorage.*`, `WorldPermissions.Request` und `WorldSettings.*` sind nur im Welt-Linker gebunden. In einem Prop- oder Avatar-Modul belegt der Host diese Importe mit leeren Stubs. Die Aufrufe bleiben dann ohne Wirkung und liefern Standardwerte zurück. In Welten prüft außerdem jeder `FileStorage`-Aufruf die Berechtigung `FileStorageApiAllowed` und das Speicherkontingent. Die Textverarbeitung und die Aufrufe `Encoding.UTF8.GetBytes` und `GetString` laufen als C#-Code im Gast und brauchen keine Bindung.

## Wenn die Berechtigung fehlt

Jeder Handler prüft vor dem Zugriff auf die Datei-API erneut `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` und fängt Ausnahmen beim Aufruf mit `try`/`catch` ab. Lehnt der Spieler die Berechtigung ab oder entzieht sie später, bleibt die Oberfläche bedienbar. Beim Speichern, Laden und Leeren zeigt die Statuszeile an, was schiefgelaufen ist.

## Erweiterungen

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Notizen | Ergänze eine mit `public` und `[ExternallyVisible]` deklarierte Methode `void SetFileName(string)` und rufe sie über ein `TMP_Dropdown` auf. |
| Automatisches Speichern | Setze in `OnTextChanged` ein Flag für ungespeicherte Änderungen. Speichere in `Update`, sobald eine Sekunde lang keine Eingabe mehr kam. |
| Anzeige des Speicherkontingents | Frage `FileStorage.GetTotalSize()` und `FileStorage.GetTotalCapacity()` alle paar Sekunden ab und zeige etwa `"Used: 12.3 KB of 64.0 KB"` an. |
| Binärformate | Erzeuge die zu speichernden Daten mit `WasmScripting.BufferWriter` und übergib `writer.Span` an `FileStorage.WriteFile`. Lies sie anschließend mit `new BufferReader(file.Bytes)` wieder ein. Das [Idle-Spiel](world/idle.md) verwendet dieses Verfahren. |

Unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) steht, wie die Zeichenkette aus dem Eingabefeld bei `OnTextChanged` ankommt.
