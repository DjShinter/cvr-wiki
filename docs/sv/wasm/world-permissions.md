---
title: Världsbehörigheter
description: "Frivilliga behörigheter som världsskript begär (faktiska användar-ID:n, fillagring, spelarens egna filer), vad spelaren ser och hur svaret hanteras."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Ett världsskript kan begära spelarens godkännande för åtkomst till spelarnas faktiska användar-ID:n, fillagring med en lagringskvot och läsning av filer som spelaren har lagt i världens lagringsmapp. Skriptet använder `WorldPermissions.Request` för att begära behörigheter, spelaren gör sina val på en sida i Quick Menu och skriptet får svaret genom `OnWorldPermissionsChanged`. Bara världsskript kan begära dessa behörigheter, och världen bör fungera även om spelaren säger nej.

## Behörigheternas effekter [#what-each-permission-unlocks]

Behörigheterna är fält i klassen `WasmScripting.WorldPermissions`. Standardvärdena är de värden som objektet får med `new WorldPermissions()` innan något fält ändras.

| Fält | Typ | Standardvärde | Med behörighet | Utan behörighet |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` returnerar varje spelares faktiska användar-ID. | `GetUserId()` returnerar `00000000-0000-0000-0000-000000000000` för alla spelare. `GetUsername()` fungerar oavsett behörigheten. |
| `FileStorageApiAllowed` | `bool` | `false` | API:t för [fillagring](file-storage.md). | Alla anrop till `FileStorage` utom `GetTotalCapacity()` kastar ett undantag med ett meddelande som börjar med `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Läsning av filer som spelaren har kopierat till världens lagringsmapp. I den aktuella spelbuilden krävs behörigheten även för att `WriteFile` ska kunna skapa en fil som ännu inte finns. | Om ett filnamn saknar en sparad fil kastas `ArgumentNullException` vid läsning eller borttagning. Samma undantag kastas första gången en ny fil skrivs. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Lagringskvoten i byte för allt som världen skriver. | En värld där spelaren aldrig har besvarat begäran har en lagringskvot på 0. |
| `HttpApiAllowed` | `bool` | `false` | Inget ännu. Den aktuella spelbuilden saknar HTTP-API för skript, så valet sparas bara. | |
| `HttpAllowedDomains` | `string[]` | `null` | Inget ännu. Domänerna visas för spelaren och sparas tillsammans med spelarens val. Varje post måste börja med `https://`. | |

Valet för användar-ID gäller även utanför världens eget skript. `Player.GetUserId()` returnerar värden enligt valet för den aktuella världen, så en prop på samma klient får också faktiska ID:n när behörigheten har beviljats för världen.

## Begäran om behörigheter [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Ange vilka behörigheter världen behöver i ett objekt av typen `WorldPermissions` och skicka objektet till `Request`. Fält som lämnas oförändrade behåller sina standardvärden, så en begäran om fillagring omfattar även en lagringskvot på 4 MB.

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

`Request` returnerar omedelbart. Svaret kommer först senare i `OnWorldPermissionsChanged` och uteblir helt om spelaren ignorerar behörighetsförfrågan. Följande regler avgör vad som visas för spelaren.

| Regel | Betydelse för skriptet |
| --- | --- |
| Högst en behörighetsförfrågan per världsinläsning | Den första begäran som öppnar dialogrutan förbrukar möjligheten att fråga under det aktuella besöket. Senare anrop till `Request` under samma besök saknar effekt även om begäran skiljer sig från den första. När spelaren går in i världen igen läses den in på nytt. |
| Ingen förfrågan om valen är oförändrade | Om begäran exakt motsvarar spelarens sparade val för världen (samtliga flaggor, lagringskvoten och domänlistan) öppnas ingenting. Vid varje avvikelse visas förfrågan, även om färre behörigheter begärs. |
| Valen sparas för respektive värld | Svaret sparas för världen och läses in igen vid varje senare besök, även efter omstart av spelet. |
| Begäran från `Start` eller senare | Spelet återställer begränsningen till en förfrågan per inläsning och läser de sparade valen först när världen har lästs in helt. En begäran från `Awake` eller inifrån anropet till `OnWorldPermissionsChanged` under världens inläsning kan falla bort om en förfrågan redan visades i föregående värld. |
| Lagringskvot som motsvarar ett steg på reglaget | Reglaget i dialogrutan har bara fasta steg. Det värde som sparas i spelarens svar är steget närmast den begärda kvoten. Om den begärda kvoten inte motsvarar något steg kommer det sparade valet aldrig att överensstämma med begäran, och spelaren tillfrågas vid varje besök. |
| Domäner måste börja med `https://` | En tom post eller något annat URL-schema får `Request` att kasta ett undantag med meddelandet `only https protocol is allowed in http api`. Ingenting visas, så listan kan rättas och begäran skickas igen under samma besök. |

Lagringskvoten kan ställas in på 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 och 768 KB, samma värden i MB samt 1, 2, 3, 4, 6, 8, 12 och 16 GB, där 1 KB motsvarar 1024 byte. Både standardvärdet 4 MB och `64 * 1024` motsvarar varsitt steg.

Eftersom ett delvis godkännande sparas som det är, skiljer sig en spelares sparade val från begäran vid nästa besök om spelaren stängde av något. Spelaren tillfrågas då igen en gång per besök, vilket oftast är önskvärt. Om förfrågan bara ska visas en gång kan begäran hoppas över när spelaren redan har svarat.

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

## Behörighetssidan för spelaren [#what-the-player-sees]

En begäran öppnar Quick Menu med en dialogruta med titeln "World Requesting Permissions" och texten "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" Där finns knapparna Review och Ignore.

Ignore stänger menyn. Inga val sparas och skriptet får inget meddelande, så ett uteblivet svar bör behandlas som ett avslag för det aktuella besöket. Review öppnar sidan "Configure World Permissions", med världens ID under titeln och en förklaring av att av/på-knapparna är förinställda enligt världens rekommenderade inställningar.

| Reglage och knappar | Funktion |
| --- | --- |
| User Identity | Ställer in `AccessUserIdentity`. Verktygstipset anger att även användarnamnet omfattas, men bara användar-ID:t kräver behörigheten. |
| File Storage | Ställer in `FileStorageApiAllowed`. |
| Read User Files | Ställer in `FileStorageReadRawFiles`. Inaktiverad när File Storage är av. |
| Open Storage Folder | Öppnar världens mapp `LocalStorage` i Utforskaren (under Proton i Wines egen filhanterare). |
| File Storage Limit | Ett reglage med de fasta stegen för lagringskvoten. Värdet visas som text, exempelvis "4 MB". Inaktiverat när File Storage är av. |
| HTTPS Requests | Ställer in `HttpApiAllowed`. De domäner som anges i begäran visas nedanför. |
| Apply | Sparar valen för världen och skickar dem till skriptet. |

Alla av/på-knappar är förinställda enligt begäran, men spelaren kan ändra var och en av dem och höja eller sänka lagringskvoten innan Apply väljs. Skriptet måste alltså kunna hantera att spelaren godkänner allt, bara en del (exempelvis fillagring utan Read User Files eller en lägre lagringskvot än den begärda) eller ingenting alls.

## Skriptets mottagning av svaret [#when-your-script-learns-the-answer]

Definiera någon av följande varianter av händelsen på en valfri `WasmBehaviour` i världen.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Händelsen utlöses en gång medan världen läses in, med de val som spelaren har sparat för världen (allt avstängt och en lagringskvot på 0 om spelaren aldrig har svarat). Därefter utlöses den varje gång spelaren väljer Apply för världen, antingen i samband med förfrågan eller senare via menyn. Alla skriptkomponenter som definierar händelsen får den, även komponenter på inaktiva objekt. `WorldPermissions.CurrentPermissions` uppdateras innan händelsehanteraren körs, och om parametern används innehåller den samma objekt. Fram till det första anropet innehåller `CurrentPermissions` klassens standardvärden enligt den första tabellen.

När händelsehanteraren körs gäller spelarens nya val redan för `FileStorage`, så sparade data kan läsas in direkt där. `Player.GetUserId()` är undantaget: när händelsen utlöses av att spelaren väljer Apply fortsätter `GetUserId()` att returnera värden enligt det tidigare valet tills händelseanropet har slutförts. Läs användar-ID:n en bildruta senare, exempelvis genom en flagga som `Update` reagerar på.

Fånga undantag i själva händelsehanteraren. Vid de flesta händelser fångas och loggas undantag som lämnar skriptkoden, men här avbryts anropet vid skriptet som kastar undantaget. Skripten som ännu inte har fått händelsen går miste om den (`WorldPermissions.CurrentPermissions` innehåller redan det nya valet), och i loggen visas en `TrapException` utan det ursprungliga undantaget eller dess meddelande. Skripten fortsätter att köras och får senare händelser. Om det inträffar efter att spelaren har valt Apply fortsätter dock `Player.GetUserId()` att returnera värden enligt det tidigare valet tills världen läses in igen.

## Senare ändring eller återkallelse av behörigheter [#changing-or-revoking-a-choice-later]

Spelaren kan ändra sitt svar när som helst. Öppna världens detaljsida i huvudmenyn och välj Permissions. Samma sida öppnas med de sparade valen, och Apply blir tillgängligt när något ändras. Om spelaren befinner sig i den berörda världen får skriptet omedelbart `OnWorldPermissionsChanged`.

Det gäller även när behörigheter återkallas. När File Storage stängs av kastar alla anrop till `FileStorage` återigen undantag från och med det att valet tillämpas. Stoppa därför fortsatt sparning i händelsehanteraren, innan nästa sparförsök misslyckas.

## Props och avatarer [#props-and-avatars]

API:t finns på props och avatarer men har ingen användbar effekt där. `Request` går att kompilera och returnerar utan att visa någon förfrågan eller kasta ett undantag. En prop får aldrig `OnWorldPermissionsChanged`, så dess `CurrentPermissions` behåller klassens standardvärden. Detsamma gäller kopior av avataren hos andra spelare. På klienten hos spelaren som bär avataren skickar den aktuella spelbuilden dock världens `OnWorldPermissionsChanged` till avataren, så dess `CurrentPermissions` återspeglar världens val. Avataren kan fortfarande varken begära behörigheter eller använda `FileStorage`. Om flera innehållstyper delar kod, omge den del som hanterar behörigheter med `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testning [#testing]

Spelet sparar svaret i `WasmPermissions.json` i världens mapp, bredvid mappen `LocalStorage` som används för fillagring.

| System | Mapp |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` i det Steam-bibliotek där spelet är installerat |

Världens ID visas under titeln på behörighetssidan. Vid Build & Test tilldelar CCK testbuilden ett eget ID som skiljer sig från den publicerade världens ID, så testsessioner har egna val och filer.

1. Kör Build & Test för världen och besvara behörighetsförfrågan.
2. Lämna världen, ta bort `WasmPermissions.json` (eller hela världens mapp för att även rensa sparade data) och läs in världen på nytt. Filen läses när världen läses in, så om den tas bort under ett besök påverkas ingenting förrän nästa inläsning.
3. Upprepa med varje svar: Apply med allt påslaget, Apply med File Storage på och Read User Files av, Apply med allt avstängt, en lägre lagringskvot än den begärda samt Ignore.
4. Ändra svaret från den publicerade världens detaljsida under ett pågående besök i världen och kontrollera att skriptet reagerar på ändringen.

Logga de värden som händelsen ger, exempelvis med `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, eftersom själva spelet inte skriver något om behörighetsförfrågan i loggen. [Kompileringsfel och felsökning](errors-and-debugging.md#where-the-log-is) beskriver var loggen finns.

## Fullständigt exempel [#complete-example]

Det här världsskriptet sparar musikvolymen mellan besök. Det fungerar även utan fillagring, men volymen återställs vid nästa besök och en textetikett förklarar varför för spelaren. Med fillagring men utan Read User Files kan skriptet uppdatera en befintlig sparfil, men inte skapa någon ny i den aktuella spelbuilden. Även detta anges i texten. Ett värde som spelaren har valt innan fillagring tilläts behålls och sparas så snart behörigheten beviljas. Om skrivningen misslyckas (för att lagringskvoten är för liten eller fillagring just har stängts av) loggas felet utan att reglaget slutar fungera.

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

Koppla On Value Changed på en Slider i gränssnittet till `SetVolume` och tilldela musikens ljudkälla och en textetikett i Inspector. Gå sedan igenom teststegen ovan. Reglaget ska fungera vid alla svar, och bara om spelaren godkänner hela begäran ska volymen återställas till det sparade värdet vid nästa besök.

## Vidare läsning [#related]

[Fillagring](file-storage.md) beskriver API:t som behörigheterna ger tillgång till, lagringskvoten och särdragen i den aktuella spelbuilden. [Behörigheter](permissions.md) beskriver de kontroller som varje skript omfattas av oavsett vilka behörigheter spelaren beviljar. [Nätverksanrop](networking.md) kräver inga sådana behörigheter.
