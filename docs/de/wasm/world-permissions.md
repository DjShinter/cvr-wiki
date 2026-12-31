---
title: Weltberechtigungen
description: "Optionale Weltberechtigungen abfragen (echte Benutzer-IDs, Dateispeicher, eigene Dateien): Anzeige für Spieler und Verarbeitung der Antwort im Skript."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Ein Weltskript kann beim Spieler optionale Berechtigungen anfordern, um die echten Benutzer-IDs der Spieler abzurufen, Dateispeicher mit einem Speicherkontingent zu nutzen oder Dateien zu lesen, die der Spieler im Speicherordner der Welt abgelegt hat. Die Anfrage erfolgt über `WorldPermissions.Request`. Der Spieler trifft seine Entscheidung auf einer Seite im Quick Menu, und das Skript erhält die Antwort über `OnWorldPermissionsChanged`. Nur Weltskripte können diese Berechtigungen anfordern. Die Welt sollte auch dann weiter funktionieren, wenn der Spieler die Freigabe verweigert.

## Verfügbare Berechtigungen [#what-each-permission-unlocks]

Die Berechtigungen sind Felder der Klasse `WasmScripting.WorldPermissions`. Die angegebenen Standardwerte gelten unmittelbar nach `new WorldPermissions()`, bevor Felder gesetzt werden.

| Feld | Typ | Standardwert | Ermöglicht | Ohne Freigabe |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` gibt die echte Benutzer-ID jedes Spielers zurück. | `GetUserId()` gibt für jeden Spieler `00000000-0000-0000-0000-000000000000` zurück. `GetUsername()` funktioniert unabhängig von der Freigabe. |
| `FileStorageApiAllowed` | `bool` | `false` | Die [Dateispeicher-API](file-storage.md). | Jeder Aufruf von `FileStorage` außer `GetTotalCapacity()` löst eine Ausnahme aus, deren Meldung mit `File Storage API is currently not permitted.` beginnt. |
| `FileStorageReadRawFiles` | `bool` | `false` | Lesen von Dateien, die der Spieler in den Speicherordner der Welt kopiert hat. Im aktuellen Spiel-Build ist die Freigabe auch erforderlich, damit `WriteFile` eine noch nicht vorhandene Datei anlegen kann. | Beim Lesen oder Löschen einer Datei unter einem Namen, zu dem keine Datei gespeichert ist, wird `ArgumentNullException` ausgelöst. Dasselbe gilt beim erstmaligen Schreiben einer neuen Datei. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Das Speicherkontingent in Byte für alle Schreibvorgänge der Welt. | Hat der Spieler für die Welt noch keine Entscheidung getroffen, beträgt das Speicherkontingent 0. |
| `HttpApiAllowed` | `bool` | `false` | Derzeit ohne Funktion. Im aktuellen Spiel-Build gibt es keine HTTP-API für Skripte. Die Auswahl wird lediglich gespeichert. | |
| `HttpAllowedDomains` | `string[]` | `null` | Derzeit ohne Funktion. Die Domains werden dem Spieler angezeigt und zusammen mit seiner Auswahl gespeichert. Jeder Eintrag muss mit `https://` beginnen. | |

Die Freigabe der Benutzer-ID gilt über das Weltskript hinaus. `Player.GetUserId()` berücksichtigt die Auswahl für die aktuell besuchte Welt. Sobald die Freigabe erteilt wurde, erhält auch ein Prop auf demselben Client die echten IDs.

## Berechtigungsanfrage [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

In einer Instanz von `WorldPermissions` werden die benötigten Berechtigungen gesetzt und anschließend an `Request` übergeben. Felder, die nicht gesetzt werden, behalten ihren Standardwert. Eine Anfrage für Dateispeicher umfasst somit auch ein Speicherkontingent von 4 MB.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` kehrt sofort zurück. Die Antwort erhält das Skript später über `OnWorldPermissionsChanged`. Ignoriert der Spieler die Berechtigungsabfrage, bleibt die Antwort ganz aus. Ob die Abfrage überhaupt angezeigt wird, hängt von folgenden Regeln ab.

| Regel | Auswirkung auf das Skript |
| --- | --- |
| Höchstens eine Berechtigungsabfrage pro Ladevorgang der Welt | Sobald eine Anfrage die Abfrage geöffnet hat, ist das Limit für diesen Ladevorgang erreicht. Jeder weitere Aufruf von `Request` während desselben Besuchs bleibt wirkungslos, auch wenn andere Berechtigungen angefordert werden. Beim erneuten Betreten wird die Welt neu geladen. |
| Keine Abfrage bei identischer Auswahl | Entspricht die Anfrage exakt der gespeicherten Auswahl des Spielers für die Welt (alle Flags, das Speicherkontingent und die Domainliste), wird keine Abfrage geöffnet. Jede Abweichung führt zur Anzeige, auch wenn weniger Berechtigungen angefordert werden. |
| Speicherung der Auswahl pro Welt | Die Antwort wird für diese Welt gespeichert und bei jedem späteren Besuch erneut gelesen, auch nach einem Neustart des Spiels. |
| Anfrage ab `Start` | Erst nach dem vollständigen Laden der Welt setzt das Spiel das Limit auf eine Abfrage pro Ladevorgang zurück und liest die gespeicherte Auswahl. Eine Anfrage in `Awake` oder innerhalb des Aufrufs von `OnWorldPermissionsChanged` beim Laden der Welt kann verworfen werden, wenn in der vorherigen Welt bereits eine Abfrage angezeigt wurde. |
| Speicherkontingent aus den Stufen des Schiebereglers | Der Schieberegler der Berechtigungsabfrage bietet nur feste Stufen. Die gespeicherte Antwort enthält die Stufe, die dem angeforderten Wert am nächsten liegt. Entspricht das angeforderte Kontingent keiner Stufe, stimmt die gespeicherte Auswahl nie mit der Anfrage überein, sodass bei jedem Besuch erneut eine Abfrage erscheint. |
| Domains müssen mit `https://` beginnen | Ein leerer Eintrag oder ein anderes URL-Schema führt in `Request` zu einer Ausnahme mit der Meldung `only https protocol is allowed in http api`. Es wird keine Abfrage angezeigt. Daher lässt sich die Liste korrigieren und die Anfrage während desselben Besuchs erneut stellen. |

Für das Speicherkontingent sind die Stufen 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 und 768 KB vorgesehen, dieselben Zahlen in MB sowie 1, 2, 3, 4, 6, 8, 12 und 16 GB. Dabei entspricht 1 KB 1024 Byte. Sowohl der Standardwert von 4 MB als auch `64 * 1024` entsprechen einer dieser Stufen.

Auch eine teilweise Freigabe wird unverändert gespeichert. Hat ein Spieler einzelne Berechtigungen deaktiviert, weicht seine gespeicherte Auswahl beim nächsten Besuch von der Anfrage ab und die Abfrage erscheint erneut, höchstens einmal pro Besuch. Dieses Verhalten ist in der Regel erwünscht. Soll die Abfrage nur einmal erscheinen, lässt sich die Anfrage bei bereits beantworteter Abfrage überspringen.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Anzeige für den Spieler [#what-the-player-sees]

Eine Anfrage öffnet das Quick Menu mit einem Dialog mit dem Titel „World Requesting Permissions“ und dem Text „This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?“ Der Dialog enthält die beiden Schaltflächen Review und Ignore.

Ignore schließt das Menü. Die Auswahl wird nicht gespeichert und das Skript erhält keine Rückmeldung. Eine ausbleibende Antwort sollte daher für diesen Besuch als Verweigerung gelten. Review öffnet die Seite „Configure World Permissions“. Unter dem Titel steht die Welt-ID, außerdem weist ein Text darauf hin, dass die Schalter mit den von der Welt empfohlenen Einstellungen vorbelegt sind.

| Bedienelement | Funktion |
| --- | --- |
| User Identity | Setzt `AccessUserIdentity`. Der Tooltip nennt auch den Benutzernamen, tatsächlich hängt nur die Benutzer-ID von der Freigabe ab. |
| File Storage | Setzt `FileStorageApiAllowed`. |
| Read User Files | Setzt `FileStorageReadRawFiles`. Ist File Storage deaktiviert, ist der Schalter ausgegraut. |
| Open Storage Folder | Öffnet den Ordner `LocalStorage` der Welt im Explorer (unter Proton im Dateibrowser von Wine). |
| File Storage Limit | Schieberegler für die festgelegten Speicherkontingente. Der Wert wird als Text angezeigt, etwa „4 MB“. Ist File Storage deaktiviert, ist der Regler ausgegraut. |
| HTTPS Requests | Setzt `HttpApiAllowed`. Darunter werden die in der Anfrage angegebenen Domains angezeigt. |
| Apply | Speichert die Auswahl für diese Welt und übermittelt sie an das Skript. |

Die Schalter sind entsprechend der Anfrage vorbelegt. Vor dem Betätigen von Apply kann der Spieler jedoch jeden Schalter umlegen und den Schieberegler in beide Richtungen verschieben. Die Antwort kann folglich alle Berechtigungen, nur einen Teil davon (etwa Dateispeicher ohne Read User Files oder ein geringeres Kontingent als angefordert) oder gar keine umfassen. Das Skript muss alle Fälle berücksichtigen.

## Empfang der Antwort im Skript [#when-your-script-learns-the-answer]

Das Ereignis lässt sich in einer der beiden folgenden Formen auf einem beliebigen `WasmBehaviour` in der Welt definieren.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Das Ereignis wird einmal beim Laden der Welt mit der für diesen Spieler gespeicherten Auswahl ausgelöst (alle Berechtigungen deaktiviert und ein Kontingent von 0, wenn noch keine Antwort vorliegt). Außerdem wird es jedes Mal ausgelöst, wenn der Spieler für diese Welt Apply betätigt, sowohl in der Berechtigungsabfrage als auch später im Menü. Alle Behaviours, die das Ereignis definieren, erhalten es, auch auf inaktiven Objekten. `WorldPermissions.CurrentPermissions` wird vor dem Ereignis aktualisiert. Der optionale Parameter verweist auf dasselbe Objekt. Bis zum ersten Aufruf enthält `CurrentPermissions` die Standardwerte der Klasse aus der ersten Tabelle.

Innerhalb des Ereignisses gilt für `FileStorage` bereits die neue Auswahl, sodass sich dort ein Spielstand laden lässt. Eine Ausnahme bildet `Player.GetUserId()`. Wenn das Ereignis durch Betätigen von Apply ausgelöst wird, verwendet `GetUserId()` noch die vorherige Auswahl, bis der Ereignisaufruf beendet ist. Benutzer-IDs sollten daher erst einen Frame später gelesen werden, beispielsweise mithilfe eines Flags, das in `Update` ausgewertet wird.

Ausnahmen sollten innerhalb dieses Ereignisses abgefangen werden. Bei den meisten Ereignissen fängt das Spiel Ausnahmen ab, die aus dem Skript nach außen gelangen, und protokolliert sie. Hier bricht jedoch der Ereignisaufruf beim betroffenen Skript ab. Skripte, die noch nicht an der Reihe waren, erhalten das Ereignis nicht (`WorldPermissions.CurrentPermissions` enthält bereits die neue Auswahl). Im Log erscheint eine `TrapException` ohne die ursprüngliche Ausnahme oder deren Meldung. Die Skripte laufen weiter und erhalten spätere Ereignisse. Tritt der Fehler jedoch nach dem Betätigen von Apply auf, verwendet `Player.GetUserId()` weiterhin die vorherige Auswahl, bis die Welt erneut geladen wird.

## Nachträgliches Ändern oder Widerrufen der Auswahl [#changing-or-revoking-a-choice-later]

Der Spieler kann seine Antwort jederzeit ändern. Dazu wird im Hauptmenü die Detailseite der Welt geöffnet und Permissions ausgewählt. Es öffnet sich dieselbe Seite mit der gespeicherten Auswahl. Sobald etwas geändert wurde, lässt sich Apply betätigen. Befindet sich der Spieler gerade in dieser Welt, erhält das Skript sofort `OnWorldPermissionsChanged`.

Auf diese Weise lassen sich auch Berechtigungen entziehen. Wird File Storage deaktiviert, lösen ab diesem Zeitpunkt alle Aufrufe von `FileStorage` wieder eine Ausnahme aus. Das Skript sollte deshalb bereits im Ereignis das Speichern einstellen, bevor der nächste Speichervorgang fehlschlägt.

## Props und Avatare [#props-and-avatars]

Die API ist auch in Props und Avataren vorhanden, bietet dort aber keine Möglichkeit zur Freigabe. `Request` lässt sich kompilieren und kehrt ohne Abfrage oder Ausnahme zurück. Ein Prop erhält nie `OnWorldPermissionsChanged`, sodass `CurrentPermissions` die Standardwerte der Klasse behält. Dasselbe gilt für Kopien eines Avatars auf den Clients anderer Spieler. Auf dem Client des Avatarträgers stellt der aktuelle Spiel-Build dem Avatar das Ereignis `OnWorldPermissionsChanged` der Welt zu, sodass `CurrentPermissions` dort die Auswahl für die Welt widerspiegelt. Der Avatar kann trotzdem weder Berechtigungen anfordern noch `FileStorage` nutzen. Wird Code für mehrere Inhaltstypen verwendet, lässt sich der für Weltberechtigungen zuständige Abschnitt mit `#if CVR_SCRIPTING_CONTEXT_WORLD` umschließen.

## Tests [#testing]

Das Spiel speichert die Antwort in `WasmPermissions.json` im Ordner der Welt, neben dem vom Dateispeicher genutzten Ordner `LocalStorage`.

| System | Ordner |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux mit Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` innerhalb der Steam-Bibliothek, in der das Spiel installiert ist |

Die Welt-ID steht unter dem Titel der Berechtigungsseite. Bei Build & Test wird eine eigene, vom CCK für den Test-Build vergebene ID verwendet. Testsitzungen haben daher unabhängig von der veröffentlichten Welt ihre eigene gespeicherte Auswahl und ihre eigenen Dateien.

1. Die Welt mit Build & Test erstellen und starten, dann die Berechtigungsabfrage beantworten.
2. Die Welt verlassen, `WasmPermissions.json` löschen (oder den gesamten Weltordner, um auch die gespeicherten Dateien zu entfernen) und die Welt erneut laden. Die Datei wird beim Laden der Welt gelesen. Wird sie während des Aufenthalts in der Welt gelöscht, hat das bis zum nächsten Ladevorgang keine Wirkung.
3. Den Vorgang mit jeder Antwort wiederholen: Apply mit allen Berechtigungen aktiviert, Apply mit aktiviertem File Storage und deaktiviertem Read User Files, Apply mit allen Berechtigungen deaktiviert, ein geringeres Speicherkontingent als angefordert sowie Ignore.
4. In einer veröffentlichten Welt während des Aufenthalts darin die Antwort auf der Detailseite der Welt ändern und prüfen, ob das Skript entsprechend reagiert.

Die vom Ereignis gelieferten Werte sollten beispielsweise mit `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)` protokolliert werden, da das Spiel selbst keine Einträge zur Berechtigungsabfrage ins Log schreibt. Unter [Compilerfehler und Debugging](errors-and-debugging.md#where-the-log-is) ist der Speicherort des Logs beschrieben.

## Vollständiges Beispiel [#complete-example]

Dieses Weltskript speichert die Musiklautstärke für spätere Besuche. Auch ohne Dateispeicher funktioniert die Lautstärkeregelung. Die Lautstärke wird dann beim nächsten Besuch zurückgesetzt, und ein Textfeld erläutert dem Spieler den Grund dafür. Ist der Dateispeicher freigegeben, Read User Files jedoch deaktiviert, kann das Skript im aktuellen Spiel-Build eine vorhandene Speicherdatei aktualisieren, aber keine neue anlegen. Auch darauf weist der Text hin. Ein vor der Freigabe des Dateispeichers eingestellter Wert bleibt erhalten und wird gespeichert, sobald der Dateispeicher freigegeben wird. Ein fehlgeschlagener Schreibvorgang (etwa wegen eines zu kleinen Kontingents oder eines gerade erfolgten Widerrufs der Freigabe) wird protokolliert, ohne die Funktion des Schiebereglers zu beeinträchtigen.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Das Ereignis On Value Changed eines UI Sliders wird mit `SetVolume` verbunden. Im Inspector werden die Audioquelle für die Musik und ein Textfeld zugewiesen. Anschließend werden die obigen Testschritte durchgeführt. Bei jeder Antwort sollte der Schieberegler funktionsfähig bleiben. Nur bei vollständiger Freigabe sollte beim nächsten Besuch die Lautstärke wiederhergestellt werden.

## Verwandte Themen [#related]

[Dateispeicher](file-storage.md) behandelt die durch diese Berechtigungen freigegebene API, das Speicherkontingent und die Besonderheiten des aktuellen Spiel-Builds. Unter [Berechtigungen](permissions.md) sind die Zugriffsprüfungen beschrieben, die für jedes Skript unabhängig von den erteilten Freigaben gelten. [Netzwerkfunktionen](networking.md) erfordern keine Weltberechtigungen.
