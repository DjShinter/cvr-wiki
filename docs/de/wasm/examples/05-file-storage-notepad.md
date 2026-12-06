---
title: "05: Notizblock mit Dateispeicher"
description: Ein Notizblock für Welten, der Text über Ereignisse der Benutzeroberfläche entgegennimmt, Weltberechtigungen anfordert und den Text mit FileStorage auf dem Datenträger speichert.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Der Notizblock lässt sich nur in Welten verwenden und speichert Text über mehrere Sitzungen hinweg auf dem Datenträger. Wenn das `TMP_InputField` bei einer Änderung `onValueChanged(string)` auslöst, gibt der umgeleitete persistente UnityEvent-Aufruf den aktuellen Text an `OnTextChanged(string)` weiter. Über die Schaltflächen Save, Load und Clear lässt sich der Text mit `FileStorage` in einer Datei speichern, aus ihr laden oder löschen. Beim Laden übernimmt das Skript den Text wieder in das Eingabefeld. Beim ersten Start fordert das Skript die Berechtigung `FileStorageApiAllowed` mit einem Speicherkontingent von 64 KB an. Lehnt der Spieler die Anfrage ab, bleibt die Oberfläche bedienbar und zeigt eine Statusmeldung an.

## Einrichtung der Szene im Weltkontext [#scene-setup-world-context]

1. Einen `Canvas` im Weltkoordinatensystem anlegen.
2. Dem Canvas ein `TMP_InputField` für die Texteingabe hinzufügen und bei Bedarf die mehrzeilige Eingabe aktivieren.
3. Bei Bedarf unter dem Canvas ein `TextMeshProUGUI` anlegen, um den geladenen Text zusätzlich anzuzeigen.
4. Unter dem Canvas ein `TextMeshProUGUI` für Statusmeldungen anlegen.
5. Unter dem Canvas drei `Button`-Objekte mit den Namen `SaveBtn`, `LoadBtn` und `ClearBtn` hinzufügen.
6. Das Skript `Notepad` einem GameObject hinzufügen. Im Feld `Input Field` das `TMP_InputField` zuweisen und in `Display Label` die zusätzliche Textanzeige eintragen, sofern sie eingerichtet wurde. Andernfalls das Feld leer lassen. In `Status Label` die Statusanzeige zuweisen. Der Standardwert von `File Name` lautet `"notepad.txt"`.
7. Beim `TMP_InputField` in der Liste `On Value Changed (String)` einen Aufruf mit `Notepad` als Ziel hinzufügen und den dynamischen Eintrag `OnTextChanged` auswählen, damit bei jedem Tastendruck der aktuelle Text übergeben wird.
8. Die drei Schaltflächen der Reihe nach über `Button.OnClick ()` mit `OnSaveClicked`, `OnLoadClicked` und `OnClearClicked` verknüpfen.
9. Am Wurzelobjekt der Welt einen `CCKWasmProjectDescriptor` hinzufügen.

## Code [#code]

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

Das vollständige Beispiel steht in `examples/05_Notepad.cs`.

Die TMPro-Bindungen umfassen `TMP_InputField` einschließlich der Eigenschaft `text` und der Methode `SetTextWithoutNotify`. Beim Laden und Leeren setzt das Skript den Feldinhalt mit `SetTextWithoutNotify`, damit die Änderung kein `onValueChanged` und damit auch keinen erneuten Aufruf von `OnTextChanged` auslöst. Beide Schreibzugriffe sind nur möglich, wenn das Eingabefeld zum selben Inhalt gehört wie das Skript (Geltungsbereich `Self`).

## Ablauf der Berechtigungsanfrage [#permission-flow]

1. Beim ersten Start aus `Start` die Methode `WorldPermissions.Request(...)` aufrufen. Daraufhin öffnet sich die Berechtigungsseite, auf der der Spieler zustimmen, das Speicherkontingent anpassen oder die Anfrage ablehnen kann. Die Anfrage umfasst `FileStorageReadRawFiles`, weil das erstmalige Speichern einer Datei im aktuellen Spiel-Build ohne diese Berechtigung eine Ausnahme auslöst. Die Einzelheiten sind unter [Dateispeicher](../file-storage.md#differences-in-the-current-game-build) beschrieben. Der `try`/`catch`-Block fängt die Ausnahme beim Speichern ab und meldet sie in der Statuszeile.
2. Auf das Spielereignis `OnWorldPermissionsChanged` reagieren, das der Host auslöst. Da die Methode anhand ihres Namens erkannt wird, benötigt sie kein Attribut. Das Skript liest `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` erneut aus und aktualisiert die Statuszeile.
3. In späteren Sitzungen die gespeicherten Berechtigungen wiederherstellen. ChilloutVR lädt sie vor dem Skriptstart aus `WasmPermissions.json`, sodass `FileStorageApiAllowed` nach erteilter Zustimmung bereits true ist. `permissionsRequested` verhindert lediglich eine zweite Anfrage innerhalb derselben Sitzung.

Der Spieler kann die Berechtigungen jederzeit in der Oberfläche von ChilloutVR ändern, woraufhin das Skript erneut `OnWorldPermissionsChanged` empfängt. Wie die Berechtigungsanfrage im Spiel angezeigt wird, ist unter [Weltberechtigungen](../world-permissions.md) dargestellt.

## Dateiablage auf dem Datenträger [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Jede Datendatei beginnt mit dem Header `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, auf den der mit XOR verschlüsselte Inhalt folgt. Das Skript schreibt zunächst in eine Datei mit der Endung `.part.wasmdata`, die nach Abschluss des Schreibvorgangs die bisherige Datei ersetzt. Die vollständige API und das Dateiformat sind unter [Dateispeicher](../file-storage.md) dokumentiert.

## Berechtigungsmodell [#permission-model]

Nur der Welt-Linker stellt Bindungen für `FileStorage.*`, `WorldPermissions.Request` und `WorldSettings.*` bereit. In Prop- und Avatar-Modulen hinterlegt der Host für diese Importe leere Stubs, sodass die Aufrufe ohne Wirkung bleiben und Standardwerte zurückgeben. Bei jedem `FileStorage`-Aufruf in einer Welt werden außerdem die Berechtigung `FileStorageApiAllowed` und das Speicherkontingent geprüft. Die Textverarbeitung einschließlich `Encoding.UTF8.GetBytes` und `GetString` läuft als C#-Code im Gast und benötigt keine API-Bindung.

## Was geschieht, wenn die Speicherberechtigung fehlt? [#when-permission-is-denied]

Jeder Ereignishandler prüft vor dem Zugriff auf die Datei-API erneut `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` und fängt beim Aufruf auftretende Ausnahmen mit `try`/`catch` ab. Auch wenn der Spieler die Anfrage ablehnt oder die Berechtigung später entzieht, bleibt die Oberfläche bedienbar. Beim Speichern, Laden oder Leeren meldet die Statuszeile den Grund, aus dem der Vorgang nicht abgeschlossen werden konnte.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Notizen | Eine als `public` deklarierte und mit `[ExternallyVisible]` gekennzeichnete Methode `void SetFileName(string)` ergänzen und über ein `TMP_Dropdown` aufrufen. |
| Automatisches Speichern | In `OnTextChanged` ein Flag für ungespeicherte Änderungen setzen und in `Update` speichern, sobald seit der letzten Texteingabe eine Sekunde vergangen ist. |
| Anzeige des Speicherkontingents | `FileStorage.GetTotalSize()` und `FileStorage.GetTotalCapacity()` alle paar Sekunden abfragen und daraus eine Anzeige wie `"Used: 12.3 KB of 64.0 KB"` erstellen. |
| Binärformate | Die zu speichernden Daten mit `WasmScripting.BufferWriter` erzeugen und `writer.Span` an `FileStorage.WriteFile` übergeben. Die Daten anschließend mit `new BufferReader(file.Bytes)` wieder einlesen. Das [Idle-Spiel](world/idle.md) verwendet dieses Verfahren. |

Unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) ist beschrieben, wie die Zeichenkette aus dem Eingabefeld an `OnTextChanged` übergeben wird.
