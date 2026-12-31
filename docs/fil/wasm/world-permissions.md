---
title: Mga pahintulot sa world
description: "Paghingi ng pahintulot sa manlalaro para sa world script (tunay na user ID, storage ng file, sariling file), ang makikita at paghawak ng sagot."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Maaaring humingi ang world script ng pahintulot sa manlalaro para sa ilang opsyonal na kakayahan. Kabilang dito ang pagkuha ng aktuwal na user ID ng mga manlalaro, paggamit ng storage ng file na may quota, at pagbasa ng mga file na inilagay ng manlalaro sa folder ng storage ng world. Sa `WorldPermissions.Request` humihingi ng pahintulot ang script, sa isang pahina ng Quick Menu nagpapasya ang manlalaro, at sa `OnWorldPermissionsChanged` natatanggap ng script ang sagot. Mga script ng world lamang ang maaaring humingi ng pahintulot, at dapat gumana pa rin ang world kahit tumanggi ang manlalaro.

## Mga kakayahang pinapahintulutan [#what-each-permission-unlocks]

Mga field ng class na `WasmScripting.WorldPermissions` ang mga pahintulot. Ang mga default na value ay ang mga value ng `new WorldPermissions()` bago magtakda ng anuman.

| Field | Uri | Default | Kapag pinayagan | Kapag hindi pinayagan |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | Ibinabalik ng `Player.GetUserId()` ang aktuwal na user ID ng bawat manlalaro. | Nagbabalik ang `GetUserId()` ng `00000000-0000-0000-0000-000000000000` para sa bawat manlalaro. Gumagana ang `GetUsername()` may pahintulot man o wala. |
| `FileStorageApiAllowed` | `bool` | `false` | Ang API para sa [Storage ng file](file-storage.md). | Naglalabas ng exception ang bawat tawag sa `FileStorage` maliban sa `GetTotalCapacity()`, na may mensaheng nagsisimula sa `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Pagbasa ng mga file na kinopya ng manlalaro sa folder ng storage ng world. Sa kasalukuyang build ng laro, ito rin ang nagpapahintulot sa `WriteFile` na gumawa ng file na wala pa. | Naglalabas ng `ArgumentNullException` kapag walang naka-save na file sa pangalang binabasa o dine-delete, pati sa unang pagsulat sa bagong file. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Quota sa byte para sa lahat ng isinusulat ng world. | 0 ang quota ng world na hindi pa sinasagot ng manlalaro ang kahilingan. |
| `HttpApiAllowed` | `bool` | `false` | Wala pa. Walang HTTP API para sa mga script sa kasalukuyang build ng laro. Sine-save lamang ang pasya. | |
| `HttpAllowedDomains` | `string[]` | `null` | Wala pa. Ipinapakita sa manlalaro ang mga domain at sine-save ang mga ito kasama ng pasya. Kailangang magsimula sa `https://` ang bawat entry. | |

Hindi limitado sa sariling script ng world ang pasya tungkol sa user ID. Nakabatay ang sagot ng `Player.GetUserId()` sa pasya para sa kasalukuyang world, kaya makakakuha rin ng aktuwal na ID ang prop sa parehong client kapag pinayagan na ang world.

## Paghingi ng pahintulot [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Itakda sa isang `WorldPermissions` ang mga kailangan ng world at ipasa ito sa `Request`. Mananatili ang default na value ng mga field na hindi binago, kaya kasama sa kahilingan para sa storage ng file ang quota na 4 MB.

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

Bumabalik agad ang `Request`. Hindi nito ibinabalik ang sagot. Matatanggap iyon kalaunan sa `OnWorldPermissionsChanged`, o posibleng walang sagot kung hindi pinansin ng manlalaro ang prompt. Batay sa mga tuntuning ito kung may makikita ang manlalaro:

| Tuntunin | Epekto sa script |
| --- | --- |
| Hanggang isang prompt sa bawat pag-load ng world | Ang unang kahilingang nagbubukas ng prompt ang gumagamit sa pagkakataong iyon sa pag-load ng world. Wala nang epekto ang anumang kasunod na `Request` sa parehong pagbisita, kahit iba ang hinihingi nito. Panibagong pag-load ang muling pagsali sa world. |
| Walang prompt kapag walang pagkakaiba | Kapag eksaktong katugma ng kahilingan ang mga pasyang na-save ng manlalaro para sa world (bawat flag, ang quota at ang listahan ng mga domain), walang magbubukas. Magbubukas ang prompt kung may anumang pagkakaiba, kahit mas kaunti ang hinihingi. |
| Pagpapanatili ng mga pasya sa bawat world | Sine-save ang sagot para sa world na ito at binabasa muli sa bawat susunod na pagbisita, kahit matapos i-restart ang laro. |
| Kahilingan mula sa `Start` o pagkatapos nito | Pagkatapos lamang ma-load nang buo ang world nire-reset ng laro ang limitasyong isang beses kada pag-load at binabasa ang mga naka-save na pasya. Maaaring balewalain ang kahilingan sa `Awake` o sa loob ng tawag sa `OnWorldPermissionsChanged` habang naglo-load ang world kung nakapagpakita na ng prompt ang nakaraang world. |
| Quota mula sa mga value ng slider | Mga nakatakdang value lamang ang nasa slider ng prompt, at ang pinakamalapit na value sa hiniling na quota ang sine-save sa sagot ng manlalaro. Kung wala sa mga nakatakdang value ang quota sa kahilingan, hindi kailanman tutugma rito ang naka-save na pasya at tatanungin muli ang manlalaro sa bawat pagbisita. |
| Kailangang magsimula ang mga domain sa `https://` | Kapag may entry na walang laman o gumagamit ng ibang scheme, naglalabas ang `Request` ng exception na may mensaheng `only https protocol is allowed in http api`, at walang ipinapakita. Dahil walang naipakitang prompt, maaaring ayusin ang listahan at humingi muli ng pahintulot sa parehong pagbisita. |

Ang mga nakatakdang quota ay 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 at 768 KB, ang parehong mga numero sa MB, pagkatapos ay 1, 2, 3, 4, 6, 8, 12 at 16 GB, kung saan 1024 byte ang 1 KB. Kabilang dito ang default na 4 MB at ang `64 * 1024`.

Dahil sine-save ang sagot kahit bahagya lamang ang pinayagan, iba na sa kahilingan ang pasya ng manlalarong nag-off ng isang pahintulot sa susunod na pagbisita. Tatanungin muli ang manlalaro nang isang beses kada pagbisita. Karaniwan, ito ang gustong mangyari. Kung isang beses lang dapat magtanong, laktawan ang kahilingan kapag nakasagot na ang manlalaro:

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

## Mga nakikita ng manlalaro [#what-the-player-sees]

Binubuksan ng kahilingan ang Quick Menu na may dialog na pinamagatang "World Requesting Permissions" at may mensaheng "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" May dalawang button, Review at Ignore.

Isinasara ng Ignore ang menu. Walang sine-save at walang abisong natatanggap ang script, kaya ituring na pagtanggi sa kasalukuyang pagbisita ang kawalan ng sagot. Binubuksan ng Review ang pahinang "Configure World Permissions" na may world ID sa ilalim ng pamagat at paliwanag na nakatakda ang mga toggle sa mga setting na inirerekomenda ng world.

| Kontrol | Gamit |
| --- | --- |
| User Identity | Itinatakda ang `AccessUserIdentity`. Nakasaad sa tooltip na sakop din nito ang username, pero user ID lamang ang nangangailangan ng pahintulot. |
| File Storage | Itinatakda ang `FileStorageApiAllowed`. |
| Read User Files | Itinatakda ang `FileStorageReadRawFiles`. Naka-disable habang naka-off ang File Storage. |
| Open Storage Folder | Binubuksan ang folder na `LocalStorage` ng world sa Explorer (sa Proton, sa sariling file browser ng Wine). |
| File Storage Limit | Slider para sa mga nakatakdang quota na ipinapakita ang value bilang teksto gaya ng "4 MB". Naka-disable habang naka-off ang File Storage. |
| HTTPS Requests | Itinatakda ang `HttpApiAllowed`, at ipinapakita sa ilalim ang mga domain na nakalista sa kahilingan. |
| Apply | Sine-save ang mga pasya para sa world at ipinapadala ang mga ito sa script. |

Nagsisimula ang bawat toggle sa value na hiniling ng script, pero maaaring baguhin ng manlalaro ang alinman sa mga ito at itaas o ibaba ang slider bago pindutin ang Apply. Kaya maaaring payagan ang lahat, ang ilan lamang (storage na walang Read User Files, o quota na mas mababa sa hiniling), o wala. Kailangang kayanin ng script ang bawat sitwasyon.

## Pagtanggap ng sagot sa script [#when-your-script-learns-the-answer]

Ideklara ang alinman sa dalawang anyo ng event sa anumang `WasmBehaviour` sa world:

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Tinatawag ito nang isang beses habang naglo-load ang world, kasama ang mga pasyang na-save ng manlalaro para sa world (naka-off ang lahat at 0 ang quota kung hindi pa nakasagot), at muli sa tuwing pinipindot ng manlalaro ang Apply para sa world na ito, mula sa prompt o kalaunan mula sa menu. Natatanggap ito ng bawat behaviour na nagdedeklara ng event, kasama ang mga nasa inactive na object. Naka-update na ang `WorldPermissions.CurrentPermissions` bago tumakbo ang event, at kung may parameter, iyon din ang object na matatanggap nito. Hanggang sa unang tawag, ang mga default na value ng class na nasa unang talahanayan ang laman ng `CurrentPermissions`.

Sa loob ng event, nakalapat na sa `FileStorage` ang bagong pasya, kaya puwede nang mag-load ng save doon mismo. May pagbubukod para sa `Player.GetUserId()`. Kapag tinawag ang event dahil pinindot ng manlalaro ang Apply, batay pa rin sa nakaraang pasya ang sagot ng `GetUserId()` hanggang matapos ang event. Basahin ang mga user ID sa kasunod na frame, halimbawa sa pamamagitan ng pagtatakda ng flag na gagamitin ng `Update`.

Hulihin ang mga exception sa loob ng event na ito. Sa karamihan ng mga event, hinuhuli at isinusulat sa log ang exception na hindi nahuli ng script, pero hindi ito ginagawa sa event na ito. Humihinto ang tawag sa mismong script na iyon, kaya hindi na ito matatanggap ng mga script na hindi pa natatawag (nasa `WorldPermissions.CurrentPermissions` na ang bagong pasya), at `TrapException` ang makikita sa log nang walang orihinal na exception o mensahe nito. Patuloy na tumatakbo ang mga script at natatanggap ang mga susunod na event, pero kung nangyari ito pagkatapos pindutin ng manlalaro ang Apply, batay pa rin sa nakaraang pasya ang sagot ng `Player.GetUserId()` hanggang ma-load muli ang world.

## Pagbabago o pagbawi ng pahintulot pagkatapos magpasya [#changing-or-revoking-a-choice-later]

Maaaring baguhin ng manlalaro ang sagot anumang oras. Sa main menu, buksan ang pahina ng mga detalye ng world at pindutin ang Permissions. Magbubukas ang parehong pahina na may mga naka-save na pasya, at magagamit ang Apply kapag may binago. Kung iyon ang kasalukuyang world ng manlalaro, matatanggap agad ng script ang `OnWorldPermissionsChanged`.

Kasama rito ang pagbawi ng mga pahintulot. Kapag in-off ang File Storage, maglalabas muli ng exception ang bawat tawag sa `FileStorage` mula sa sandaling iyon, kaya ihinto ang pag-save sa event pa lang bago pa mabigo ang kasunod na pag-save.

## Mga prop at avatar [#props-and-avatars]

May API sa mga prop at avatar, pero wala itong kapaki-pakinabang na epekto roon. Nagko-compile ang `Request` at bumabalik nang walang prompt o exception. Hindi kailanman natatanggap ng prop ang `OnWorldPermissionsChanged`, kaya nananatili sa mga default na value ng class ang `CurrentPermissions` nito. Ganoon din sa mga kopya ng avatar sa client ng ibang manlalaro. Sa sariling client ng gumagamit ng avatar, ipinapadala ng kasalukuyang build ng laro sa avatar ang `OnWorldPermissionsChanged` ng world, kaya tumutugma roon ang `CurrentPermissions` sa mga pasya para sa world. Hindi pa rin maaaring humingi ng pahintulot ang avatar o gumamit ng `FileStorage`. Kung ginagamit ang parehong code sa iba't ibang uri ng content, ilagay ang bahagi para sa pahintulot sa loob ng `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Pagsubok [#testing]

Sine-save ng laro ang sagot sa `WasmPermissions.json` sa loob ng folder ng world, katabi ng folder na `LocalStorage` na ginagamit para sa storage ng file.

| System | Folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux na may Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` sa loob ng Steam library na kinalalagyan ng laro |

Ang world ID ay ang nakalagay sa ilalim ng pamagat ng pahina ng mga pahintulot. Hindi ginagamit ng session ng Build & Test ang ID ng na-publish na world. Nagbibigay ang CCK ng sariling ID sa test build, kaya may sariling mga pasya at file ang mga test session.

1. Gamitin ang Build & Test para sa world at sagutin ang prompt.
2. Umalis sa world, i-delete ang `WasmPermissions.json` (o ang buong folder ng world para burahin din ang mga save), at i-load muli ang world. Binabasa ang file kapag naglo-load ang world, kaya walang magbabago kung ide-delete ito habang nasa world pa, hanggang sa kasunod na pag-load.
3. Ulitin sa bawat sagot: Apply na naka-on ang lahat, Apply na naka-on ang File Storage at naka-off ang Read User Files, Apply na naka-off ang lahat, mas mababang quota kaysa sa hiniling, at Ignore.
4. Sa isang na-publish na world, baguhin ang sagot mula sa pahina ng mga detalye ng world habang nasa world na iyon at suriin kung sumusunod ang script.

Isulat sa log ang ibinabalik ng event, gaya ng `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, dahil walang isinusulat ang laro sa log tungkol sa prompt. Nasa [Mga error ng compiler at pag-debug ng mga script](errors-and-debugging.md#where-the-log-is) ang lokasyon nito.

## Kumpletong halimbawa [#complete-example]

Naaalala ng world script na ito ang volume ng musika sa pagitan ng mga pagbisita. Gumagana pa rin ito kahit walang access sa storage, pero bumabalik sa panimulang value ang volume sa susunod na pagbisita, at ipinapaliwanag ng isang label sa manlalaro ang dahilan. Kapag pinayagan ang storage pero hindi ang Read User Files, puwedeng i-update ng script ang kasalukuyang save pero hindi ito makakagawa ng bago sa kasalukuyang build ng laro, kaya ipinapakita rin iyon sa label. Pinapanatili ang value na pinili ng manlalaro bago payagan ang storage at sine-save ito kapag pinayagan na. Kapag nabigo ang pagsulat (masyadong maliit ang quota o kapapatay lang ng storage), isinusulat ito sa log habang patuloy na gumagana ang slider.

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

Ikonekta ang On Value Changed ng UI Slider sa `SetVolume` at i-assign ang source ng musika at text label sa Inspector. Pagkatapos, sundin ang mga hakbang sa pagsubok sa itaas. Dapat gumagana pa rin ang slider sa bawat sagot, at sa susunod na pagbisita ay dapat maibalik lamang ang volume kapag ibinigay ang buong pahintulot.

## Mga kaugnay na pahina [#related]

Nasa [Storage ng file](file-storage.md) ang API na magagamit kapag ibinigay ang mga pahintulot na ito, ang quota nito at ang mga kakaibang limitasyon sa kasalukuyang build ng laro. Inilalarawan sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) ang mga pagsusuring laging isinasagawa sa bawat script anuman ang pinayagan ng manlalaro, at hindi kailangan ng anumang pahintulot para sa [Networking](networking.md).
