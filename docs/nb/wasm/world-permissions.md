---
title: Verdenstillatelser
description: "Be spilleren om valgfrie tillatelser for verdensskript (faktiske bruker-ID-er, fillagring, egne filer), hva spilleren ser og hvordan svaret håndteres."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Et verdensskript kan be spilleren om noen tilleggstillatelser for å lese spillernes faktiske bruker-ID-er, lagre filer innenfor en lagringskvote og lese filer spilleren har lagt i verdenens lagringsmappe. Skriptet ber om tillatelsene med `WorldPermissions.Request`, spilleren velger på en side i Quick Menu, og skriptet mottar svaret i `OnWorldPermissionsChanged`. Bare verdensskript kan be om tillatelsene, og verdenen bør også fungere hvis spilleren avslår.

## Virkningen av hver tillatelse [#what-each-permission-unlocks]

Tillatelsene er felt i klassen `WasmScripting.WorldPermissions`. Standardverdiene er verdiene i en `new WorldPermissions()` før du setter noen av feltene.

| Felt | Type | Standardverdi | Med tillatelsen | Uten tillatelsen |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` returnerer hver spillers faktiske bruker-ID. | `GetUserId()` returnerer `00000000-0000-0000-0000-000000000000` for alle spillere. `GetUsername()` virker uansett. |
| `FileStorageApiAllowed` | `bool` | `false` | API-et for [fillagring](file-storage.md). | Alle kall til `FileStorage` unntatt `GetTotalCapacity()` kaster et unntak med en melding som begynner med `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Lesing av filer spilleren har kopiert til verdenens lagringsmappe. I gjeldende spillbuild kreves den også for at `WriteFile` skal kunne opprette en fil som ennå ikke finnes. | Hvis skriptet prøver å lese eller slette en fil med et navn som ikke finnes blant de lagrede filene, kastes `ArgumentNullException`. Det samme skjer første gang skriptet skriver en ny fil. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Lagringskvoten i byte for alt verdenen skriver. | Lagringskvoten er 0 for en verden der spilleren ennå ikke har svart på forespørselen. |
| `HttpApiAllowed` | `bool` | `false` | Foreløpig ingen funksjon. Gjeldende spillbuild har ikke noe HTTP-API for skript, så spillet lagrer bare valget. | |
| `HttpAllowedDomains` | `string[]` | `null` | Foreløpig ingen funksjon. Spillet viser domenene til spilleren og lagrer dem sammen med valget. Alle oppføringer må begynne med `https://`. | |

Valget om bruker-ID gjelder også utenfor verdenens eget skript. `Player.GetUserId()` returnerer verdier i henhold til valget for verdenen du befinner deg i. En prop på samme klient får dermed også de faktiske bruker-ID-ene når spilleren har gitt verdenen tillatelse.

## Forespørsel om tillatelser [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Fyll ut en `WorldPermissions` med det verdenen trenger, og send den til `Request`. Felt du ikke setter, beholder standardverdiene. En forespørsel om fillagring omfatter dermed også en lagringskvote på 4 MB.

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

`Request` returnerer umiddelbart. Svaret kommer senere i `OnWorldPermissionsChanged`, eller uteblir helt hvis spilleren ignorerer dialogboksen. Skriptet får aldri svaret fra selve kallet. Følgende regler avgjør om spilleren ser en dialogboks.

| Regel | Betydning for skriptet |
| --- | --- |
| Høyst én dialogboks per innlasting av verdenen | Den første forespørselen som åpner dialogboksen, bruker opp denne muligheten. Senere kall til `Request` under samme besøk har ingen virkning, selv om de ber om noe annet. Når spilleren går inn i verdenen på nytt, lastes den inn på nytt. |
| Ingen dialogboks når valgene er like | Hvis forespørselen er nøyaktig lik valgene spilleren har lagret for verdenen (alle flagg, lagringskvoten og domenelisten), åpnes ingenting. Enhver forskjell åpner dialogboksen, også når skriptet ber om færre tillatelser. |
| Valgene lagres per verden | Spillet lagrer svaret for verdenen og leser det ved alle senere besøk, også etter omstart av spillet. |
| Forespørsel fra `Start` eller senere | Spillet nullstiller grensen på én dialogboks per innlasting og leser de lagrede valgene først når verdenen er ferdig lastet inn. En forespørsel fra `Awake` eller inne i kallet til `OnWorldPermissionsChanged` under innlasting kan bli forkastet hvis den forrige verdenen allerede viste en dialogboks. |
| Lagringskvote som finnes på glidebryteren | Glidebryteren i dialogboksen har bare faste trinn, og spillerens svar lagrer trinnet nærmest kvoten skriptet ber om. Hvis kvoten ikke tilsvarer et trinn, samsvarer det lagrede valget aldri med forespørselen, og spilleren får spørsmålet på hvert besøk. |
| Domener må begynne med `https://` | En tom oppføring eller et annet URL-skjema får `Request` til å kaste et unntak med meldingen `only https protocol is allowed in http api`. Ingen dialogboks vises, så du kan rette listen og be om tillatelse på nytt under samme besøk. |

De faste trinnene for lagringskvoten er 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 og 768 KB, de samme tallene i MB, og deretter 1, 2, 3, 4, 6, 8, 12 og 16 GB, der 1 KB er 1024 byte. Både standardverdien på 4 MB og `64 * 1024` er blant trinnene.

Spillet lagrer også delvise svar akkurat slik spilleren har valgt. Hvis spilleren slo av en tillatelse, avviker valgene derfor fra forespørselen ved neste besøk, og spilleren får spørsmålet på nytt, én gang per besøk. Som regel er dette ønskelig. Hvis du bare vil spørre én gang, kan skriptet hoppe over forespørselen når spilleren allerede har svart.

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

## Spillerens dialogboks og valg [#what-the-player-sees]

En forespørsel åpner Quick Menu med dialogboksen «World Requesting Permissions» og teksten «This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?» Den har to knapper, Review og Ignore.

Ignore lukker menyen. Spillet verken lagrer et svar eller varsler skriptet, så la skriptet behandle et uteblitt svar som et avslag for dette besøket. Review åpner siden «Configure World Permissions», med verdens ID under tittelen og en forklaring om at av/på-bryterne er forhåndsinnstilt etter verdenens anbefalte innstillinger.

| Kontroll | Virkning |
| --- | --- |
| User Identity | Setter `AccessUserIdentity`. Verktøytipset sier at tillatelsen også gjelder brukernavnet, men bare bruker-ID-en krever tillatelse. |
| File Storage | Setter `FileStorageApiAllowed`. |
| Read User Files | Setter `FileStorageReadRawFiles`. Nedtonet når File Storage er slått av. |
| Open Storage Folder | Åpner verdenens `LocalStorage`-mappe i Filutforsker (i Wines egen filbehandler under Proton). |
| File Storage Limit | Glidebryter med de faste trinnene for lagringskvoten og en tekst som viser verdien, for eksempel «4 MB». Nedtonet når File Storage er slått av. |
| HTTPS Requests | Setter `HttpApiAllowed`. Domenene skriptet har oppgitt, vises nedenfor. |
| Apply | Lagrer valgene for verdenen og sender dem til skriptet. |

Alle av/på-bryterne står i utgangspunktet slik skriptet ba om, men spilleren kan endre hver av dem og flytte glidebryteren opp eller ned før Apply trykkes. Spilleren kan dermed gi alle tillatelsene, bare noen av dem (fillagring uten Read User Files eller en mindre lagringskvote enn forespurt) eller avslå alle. Skriptet må håndtere hvert av utfallene.

## Mottak av svaret i skriptet [#when-your-script-learns-the-answer]

Definer hendelsen i en av disse to formene på en hvilken som helst `WasmBehaviour` i verdenen.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Hendelsen utløses én gang mens verdenen lastes inn, med valgene spilleren har lagret for verdenen (alt slått av og en lagringskvote på 0 hvis spilleren aldri har svart). Den utløses på nytt hver gang spilleren trykker Apply for denne verdenen, enten via dialogboksen eller senere fra menyen. Alle skriptkomponenter som definerer hendelsen, mottar den, også de som sitter på inaktive objekter. Spillet oppdaterer `WorldPermissions.CurrentPermissions` før hendelsen utløses. Hvis metoden tar imot parameteren, viser den til det samme objektet. Frem til det første kallet inneholder `CurrentPermissions` standardverdiene for klassen i den første tabellen.

Inne i hendelsen gjelder de nye valgene allerede for `FileStorage`, så skriptet kan lese en lagret tilstand med en gang. `Player.GetUserId()` er unntaket. Når spilleren trykker Apply, returnerer `GetUserId()` fortsatt verdier i henhold til det forrige valget frem til hendelsesbehandleren returnerer. Les bruker-ID-ene ett bilde senere, for eksempel ved å sette et flagg som `Update` reagerer på.

Fang unntakene i selve hendelsesbehandleren. De fleste hendelser fanger og logger unntak som forplanter seg ut av koden din, men denne gjør det ikke. Kallet stopper ved skriptet som kastet unntaket, og skriptene som ennå ikke har fått sin tur, går glipp av hendelsen (`WorldPermissions.CurrentPermissions` inneholder allerede det nye valget). Loggen viser en `TrapException` uten det opprinnelige unntaket eller tilhørende melding. Skriptene fortsetter å kjøre og mottar senere hendelser, men hvis dette skjer etter at spilleren har trykket Apply, fortsetter `Player.GetUserId()` å returnere verdier etter det forrige valget frem til verdenen lastes inn på nytt.

## Endring eller tilbaketrekking av tillatelser [#changing-or-revoking-a-choice-later]

Spilleren kan endre svaret når som helst. Åpne detaljsiden for verdenen i hovedmenyen og trykk Permissions. Den samme tillatelsessiden åpnes med de lagrede valgene, og Apply blir tilgjengelig så snart noe er endret. Hvis spilleren befinner seg i den aktuelle verdenen, mottar skriptet `OnWorldPermissionsChanged` umiddelbart.

Dette gjelder også når spilleren trekker en tillatelse tilbake. Når File Storage slås av, kaster alle kall til `FileStorage` igjen unntak fra det øyeblikket. Stopp derfor lagringen i hendelsesbehandleren før neste lagringsforsøk feiler.

## Propper og avatarer [#props-and-avatars]

API-et finnes også i propper og avatarer, men har ingen praktisk nytte der. `Request` kompilerer og returnerer uten å vise en dialogboks eller kaste et unntak. En prop mottar aldri `OnWorldPermissionsChanged`, så proppens `CurrentPermissions` beholder standardverdiene for klassen. Det samme gjelder avatarkopiene på andre spilleres klienter. På klienten til spilleren som bruker avataren, sender gjeldende spillbuild også verdenens `OnWorldPermissionsChanged` til avataren. Der gjenspeiler `CurrentPermissions` derfor valgene for verdenen, men avataren kan fortsatt verken be om tillatelser eller bruke `FileStorage`. Hvis du deler kode mellom innholdstypene, kan du avgrense delen som gjelder tillatelser, med `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testing [#testing]

Spillet lagrer svaret i `WasmPermissions.json` i verdenens mappe, ved siden av `LocalStorage`-mappen som brukes til fillagring.

| System | Mappe |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` i Steam-biblioteket der spillet ligger |

Verdens ID vises under tittelen på tillatelsessiden. Under en Build & Test-økt gir CCK testbuilden en egen ID, forskjellig fra den publiserte verdenens ID. Testøktene har dermed sine egne valg og filer.

1. Bygg og test verdenen med Build & Test, og svar på forespørselen.
2. Forlat verdenen, slett `WasmPermissions.json` (eller hele verdenens mappe hvis du også vil fjerne lagrede data), og last inn verdenen på nytt. Spillet leser filen når verdenen lastes inn, så hvis du sletter den mens du er i verdenen, får det først virkning ved neste innlasting.
3. Gjenta med hvert av svarene. Trykk Apply med alt slått på, med File Storage på og Read User Files av, med alt av og med en mindre lagringskvote enn forespurt. Prøv også Ignore.
4. Endre svaret fra detaljsiden til en publisert verden mens du befinner deg i den, og kontroller at skriptet tilpasser seg.

Logg verdiene fra hendelsen, for eksempel med `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, fordi spillet selv ikke skriver noe om dialogboksen i loggen. [Kompileringsfeil og feilsøking](errors-and-debugging.md#where-the-log-is) beskriver hvor du finner loggen.

## Fullstendig eksempel [#complete-example]

Dette verdensskriptet husker musikkvolumet mellom besøk. Også uten fillagring fungerer volumkontrollen, men ved neste besøk går volumet tilbake til startverdien. Et tekstfelt forklarer spilleren hvorfor. Med tillatelse til fillagring, men uten Read User Files, kan skriptet oppdatere en eksisterende lagringsfil, men i gjeldende spillbuild kan det ikke opprette en ny. Skriptet gir beskjed om dette. Skriptet beholder volumet spilleren velger før fillagring tillates, og lagrer verdien når tillatelsen gis. Hvis et skriveforsøk feiler (for eksempel fordi lagringskvoten er for liten eller tillatelsen nettopp ble trukket tilbake), logger skriptet feilen uten at glidebryteren slutter å virke.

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

Koble On Value Changed på en UI Slider til `SetVolume`, og tilordne musikkens lydkilde og et tekstfelt i Inspector. Gå deretter gjennom testtrinnene ovenfor. Glidebryteren skal fungere uansett hva spilleren svarer, og volumet skal bare gjenopprettes ved neste besøk hvis spilleren ga alle tillatelsene.

## Relatert dokumentasjon [#related]

[Fillagring](file-storage.md) beskriver API-et disse tillatelsene gir tilgang til, lagringskvoten og særegenhetene i gjeldende spillbuild. [Tilgang for skript](permissions.md) beskriver tilgangskontrollene som gjelder alle skript uansett hvilke tillatelser spilleren gir. [Nettverk](networking.md) krever ingen tillatelse.
