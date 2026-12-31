---
title: World Permissions
description: Ask the player for a world script's optional capabilities (real user IDs, file storage and its quota, reading their own files), what the player sees, and how your script learns and handles the answer.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
---

A world script can ask the player for a few optional capabilities: the real user IDs of players, file storage with a quota, and reading files the player put in the world's storage folder. You ask with `WorldPermissions.Request`, the player decides on a page in the Quick Menu, and your script hears the answer in `OnWorldPermissionsChanged`. Only world scripts can ask, and a world should keep working when the player says no.

## What each permission unlocks

The permissions are fields on the `WasmScripting.WorldPermissions` class. The defaults are what a `new WorldPermissions()` holds before you set anything.

| Field | Type | Default | What it unlocks | Without it |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` returns each player's real user ID. | `GetUserId()` returns `00000000-0000-0000-0000-000000000000` for every player. `GetUsername()` works either way. |
| `FileStorageApiAllowed` | `bool` | `false` | The [File Storage](file-storage.md) API. | Every `FileStorage` call except `GetTotalCapacity()` throws, with a message that starts `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Reading files the player copied into the world's storage folder. In the current game build it is also what lets `WriteFile` create a file that does not exist yet. | Reading or deleting a name that has no saved file throws `ArgumentNullException`, and so does the first write of a new file. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | The quota in bytes for everything the world writes. | A world the player has never answered has a quota of 0. |
| `HttpApiAllowed` | `bool` | `false` | Nothing yet. There is no HTTP API for scripts in the current game build; the choice is only saved. | |
| `HttpAllowedDomains` | `string[]` | `null` | Nothing yet. The domains are shown to the player and saved with their choice. Every entry must start with `https://`. | |

The user ID choice is not limited to the world's own script. `Player.GetUserId()` answers according to the choice for the world you are in, so a prop on the same client also gets real IDs once the world has been allowed them.

## Asking

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Fill in a `WorldPermissions` with what the world needs and pass it to `Request`. Fields you leave alone keep their defaults, so a request for file storage also asks for a 4 MB quota.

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

`Request` returns straight away. It never tells you the answer; that arrives later in `OnWorldPermissionsChanged`, or never if the player ignores the prompt. These rules decide whether the player sees anything at all:

| Rule | What it means for your script |
| --- | --- |
| At most one prompt per world load | The first request that opens the prompt uses up the world load. Any later `Request` in the same visit does nothing, even if it asks for something different. Rejoining the world starts a new load. |
| No prompt when nothing differs | If the request matches the choices the player saved for this world exactly (every flag, the quota and the domain list), nothing opens. Any difference opens the prompt, asking for less included. |
| Choices are remembered per world | The answer is saved for this world and is read again on every later visit, across game restarts. |
| Ask from `Start` or later | The game resets the once per load limit and reads the saved choices only after the world has finished loading. A request made in `Awake`, or inside the `OnWorldPermissionsChanged` call the world gets while it loads, can be dropped when the previous world already showed a prompt. |
| Ask for a quota the slider offers | The prompt's slider only has fixed steps, and the player's answer saves the step nearest to what you asked for. If your quota is not a step, the saved choice never matches your request and the player is asked again on every visit. |
| Domains must start with `https://` | An empty entry or any other scheme makes `Request` throw with the message `only https protocol is allowed in http api`, and nothing is shown. Since nothing was shown, you can fix the list and ask again in the same visit. |

The quota steps are 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 and 768 KB, the same numbers in MB, then 1, 2, 3, 4, 6, 8, 12 and 16 GB, where 1 KB is 1024 bytes. The default of 4 MB is one of them, and so is `64 * 1024`.

Because a partial answer is saved as it is, a player who turned something off differs from your request on the next visit and is asked again, once per visit. That is usually what you want. If you would rather ask only once, skip the request when the player has already answered:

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

## What the player sees

A request opens the Quick Menu with a dialog titled "World Requesting Permissions" that reads "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" It has two buttons, Review and Ignore.

Ignore closes the menu. Nothing is saved and your script is not told, so treat silence as a refusal for this visit. Review opens the "Configure World Permissions" page, with the world ID under the title and an explanation that the toggles are preset to the world's recommended settings.

| Control | What it does |
| --- | --- |
| User Identity | Sets `AccessUserIdentity`. Its tooltip says it covers the username too, but only the user ID is gated. |
| File Storage | Sets `FileStorageApiAllowed`. |
| Read User Files | Sets `FileStorageReadRawFiles`. Greyed out while File Storage is off. |
| Open Storage Folder | Opens the world's `LocalStorage` folder in Explorer (under Proton, in Wine's own file browser). |
| File Storage Limit | A slider over the quota steps, showing the value as text such as "4 MB". Greyed out while File Storage is off. |
| HTTPS Requests | Sets `HttpApiAllowed`, with the domains you listed shown underneath. |
| Apply | Saves the choices for this world and sends them to your script. |

Every toggle starts at what you asked for, but the player can flip any of them and move the slider up or down before pressing Apply. So the answer can be all of it, part of it (storage without Read User Files, or a smaller quota than you asked for), or nothing at all, and your script has to handle each case.

## When your script learns the answer

Define either form of the event on any `WasmBehaviour` in the world:

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

It runs once while the world loads, with the choices this player saved for the world (everything off and a quota of 0 if they never answered), and again every time the player presses Apply for this world, from the prompt or later from the menu. It reaches every behaviour that defines it, including ones on inactive objects. `WorldPermissions.CurrentPermissions` is updated before the event runs, and the parameter, if you use it, is that same object. Until the first call arrives, `CurrentPermissions` holds the class defaults shown in the first table.

Inside the event the new choice already applies to `FileStorage`, so you can load a save right there. `Player.GetUserId()` is the exception: when the call comes from the player pressing Apply, `GetUserId()` still answers with the previous choice until the event has returned. Read user IDs a frame later, for example by setting a flag that `Update` acts on.

Catch your exceptions inside this event. Most events catch and log an exception that escapes your code, but this one does not: the call stops at that script, the scripts that had not had their turn miss it (`WorldPermissions.CurrentPermissions` already holds the new choice), and the log shows a `TrapException` without your exception or its message. Your scripts keep running and get later events, but if it happens after the player pressed Apply, `Player.GetUserId()` keeps answering with the previous choice until the world is loaded again.

## Changing or revoking a choice later

A player can change their answer at any time. In the main menu, open the world's details page and press Permissions. The same page opens with the saved choices, and Apply becomes available once something changed. If it is the world they are in, your script gets `OnWorldPermissionsChanged` right away.

That includes taking permissions away. When File Storage is turned off, every `FileStorage` call throws again from that moment, so stop saving in the event rather than waiting for the next save to fail.

## Props and avatars

The API exists in props and avatars, but it does nothing useful there. `Request` compiles and returns without a prompt or an exception. A prop never receives `OnWorldPermissionsChanged`, so its `CurrentPermissions` keeps the class defaults. The same goes for other players' copies of an avatar. On the wearer's own client, the current game build does send the world's `OnWorldPermissionsChanged` to the avatar, so there `CurrentPermissions` mirrors the world's choices; the avatar still cannot ask for anything or use `FileStorage`. If code is shared between content types, wrap the permission part in `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testing

The game saves the answer in `WasmPermissions.json` inside the world's folder, next to the `LocalStorage` folder that file storage uses.

| System | Folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux with Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` inside the Steam library that holds the game |

The world ID is the one shown under the title of the permissions page. A Build & Test session does not use the published world's ID; the CCK gives the test build its own ID, so test sessions keep their own choices and files.

1. Build & Test the world and answer the prompt.
2. Leave the world, delete `WasmPermissions.json` (or the whole world folder to clear saves as well), and load the world again. The file is read when the world loads, so deleting it while you are in the world changes nothing until the next load.
3. Repeat with each answer: Apply with everything on, Apply with File Storage on and Read User Files off, Apply with everything off, a lower quota than you asked for, and Ignore.
4. On a published world, change the answer from the world's details page while you are in it, and check that the script follows.

Log what the event gives you, such as `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, because the game itself writes nothing about the prompt to the log. [Compiler Errors and Debugging](errors-and-debugging.md#where-the-log-is) says where to find it.

## Complete example

This world script remembers the music volume between visits. Without storage it still works, the volume just resets on the next visit, and a label tells the player why. With storage but without Read User Files it can update a save that already exists but cannot create one in the current game build, so it says so. A value the player picks before allowing storage is kept and saved once storage arrives, and a failed write (a quota set too small, or storage turned off a moment ago) is logged without breaking the slider.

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

Wire a UI Slider's On Value Changed to `SetVolume` and assign the music source and a text label in the inspector. Then go through the test steps above: each answer should leave the slider working, and only the full answer should bring the volume back on the next visit.

## Related

[File Storage](file-storage.md) covers the API these permissions unlock, its quota and the current game build's quirks. [Permissions](permissions.md) covers the checks every script is under regardless of what the player allows, and [Networking](networking.md) needs no permission at all.
