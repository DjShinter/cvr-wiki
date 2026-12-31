---
title: Verdenstilladelser
description: "Bed spilleren om valgfrie tilladelser til verdensscripts (faktiske bruger-id'er, fillager, egne filer), hvad spilleren ser, og hvordan svaret håndteres."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

Et verdensscript kan anmode spilleren om nogle valgfrie tilladelser, nemlig adgang til spillernes faktiske bruger-id'er, fillager med en lagerkvote og læsning af filer, som spilleren har lagt i verdenens lagermappe. Scriptet anmoder med `WorldPermissions.Request`, spilleren træffer sit valg på en side i Quick Menu, og scriptet modtager svaret i `OnWorldPermissionsChanged`. Kun verdensscripts kan anmode om tilladelser, og verdenen bør også fungere, hvis spilleren afslår.

## Adgang med hver tilladelse [#what-each-permission-unlocks]

Tilladelserne er felter i klassen `WasmScripting.WorldPermissions`. Standardværdierne er de værdier, som `new WorldPermissions()` har, før du tildeler felterne andre værdier.

| Felt | Type | Standardværdi | Giver adgang til | Uden tilladelsen |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` returnerer hver spillers faktiske bruger-id. | `GetUserId()` returnerer `00000000-0000-0000-0000-000000000000` for alle spillere. `GetUsername()` virker uanset tilladelsen. |
| `FileStorageApiAllowed` | `bool` | `false` | API'et til [Fillager](file-storage.md). | Alle kald til `FileStorage` undtagen `GetTotalCapacity()` kaster en undtagelse med en meddelelse, der begynder med `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Læsning af filer, som spilleren har kopieret til verdenens lagermappe. I det nuværende klientbuild giver det også `WriteFile` mulighed for at oprette en fil, der endnu ikke findes. | Forsøg på at læse eller slette en fil med et navn, som der ikke er gemt en fil under, kaster `ArgumentNullException`. Det samme gælder første skrivning til en ny fil. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | Lagerkvoten i byte for alt, hvad verdenen skriver. | Lagerkvoten er 0 i en verden, hvor spilleren aldrig har besvaret anmodningen. |
| `HttpApiAllowed` | `bool` | `false` | Ingen adgang endnu. Det nuværende klientbuild har intet HTTP-API til scripts. Spillet gemmer blot valget. | |
| `HttpAllowedDomains` | `string[]` | `null` | Ingen adgang endnu. Spillet viser domænerne til spilleren og gemmer dem sammen med spillerens valg. Hver post skal begynde med `https://`. | |

Spillerens valg om adgang til bruger-id'er gælder også uden for verdenens eget script. `Player.GetUserId()` returnerer en værdi ud fra valget for den verden, du befinder dig i. En prop på samme klient får derfor også adgang til faktiske id'er, når spilleren har givet verdenen tilladelse til det.

## Anmodning om tilladelser [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Angiv de tilladelser, verdenen har brug for, i et `WorldPermissions`-objekt, og send det til `Request`. Felter, du lader stå urørte, beholder deres standardværdier, så en anmodning om fillager samtidig er en anmodning om en lagerkvote på 4 MB.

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

`Request` returnerer med det samme uden at give dig svaret. Svaret kommer senere i `OnWorldPermissionsChanged`, eller slet ikke, hvis spilleren ignorerer tilladelsesdialogen. Disse regler afgør, om spilleren overhovedet får vist noget.

| Regel | Betydning for scriptet |
| --- | --- |
| Højst én tilladelsesdialog pr. indlæsning af verdenen | Den første anmodning, der åbner dialogen, bruger muligheden for den aktuelle indlæsning. Senere kald til `Request` under samme besøg har ingen virkning, selv hvis de beder om andre tilladelser. Når spilleren vender tilbage til verdenen, indlæser spillet den på ny. |
| Ingen dialog ved uændrede tilladelser | Hvis anmodningen svarer præcis til spillerens gemte valg for verdenen (alle flag, lagerkvoten og domænelisten), åbnes der ingen dialog. Enhver forskel åbner dialogen, også en anmodning om færre tilladelser. |
| Valg gemmes pr. verden | Spillet gemmer svaret for denne verden og læser det igen ved hvert senere besøg, også efter genstart af spillet. |
| Anmodning fra `Start` eller senere | Spillet nulstiller først begrænsningen på én dialog pr. indlæsning og læser de gemte valg, når verdenen er færdig med at indlæse. En anmodning i `Awake` eller under det kald til `OnWorldPermissionsChanged`, som verdenen modtager under indlæsningen, kan derfor gå tabt, hvis den forrige verden allerede viste en dialog. |
| Anmodning om en lagerkvote, der findes på skyderen | Dialogens skyder har kun faste trin, og når spilleren svarer, gemmes det trin, der ligger nærmest den ønskede kvote. Hvis kvoten i anmodningen ikke svarer til et trin, vil det gemte valg aldrig passe til anmodningen, og spilleren bliver spurgt igen ved hvert besøg. |
| Domæner skal begynde med `https://` | En tom post eller et andet URI-skema får `Request` til at kaste en undtagelse med meddelelsen `only https protocol is allowed in http api`, og spillet viser intet. Du kan derfor rette listen og anmode igen under samme besøg. |

Lagerkvotens trin er 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 og 768 KB, de samme tal i MB og derefter 1, 2, 3, 4, 6, 8, 12 og 16 GB, hvor 1 KB er 1024 byte. Både standardværdien på 4 MB og `64 * 1024` svarer til et af trinnene.

Spillet gemmer et delvist svar, som det er. Hvis spilleren slog noget fra, vil det gemte valg derfor afvige fra anmodningen ved næste besøg, så spilleren bliver spurgt igen én gang pr. besøg. Det er normalt den ønskede adfærd. Hvis du kun vil spørge én gang, kan scriptet springe anmodningen over, når spilleren allerede har svaret.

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

## Spillerens tilladelsesdialog [#what-the-player-sees]

En anmodning åbner Quick Menu med en dialog med titlen "World Requesting Permissions" og teksten "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" Dialogen har to knapper, Review og Ignore.

Ignore lukker menuen. Spillet gemmer intet og giver ikke scriptet besked, så behandl manglende svar som et afslag for det aktuelle besøg. Review åbner siden "Configure World Permissions" med verdenens id under titlen og en forklaring på, at indstillingerne på forhånd er sat til verdenens anbefalede værdier.

| Betjeningselement | Funktion |
| --- | --- |
| User Identity | Angiver værdien af `AccessUserIdentity`. Værktøjstippet siger, at tilladelsen også omfatter brugernavnet, men kun bruger-id'et er omfattet af adgangskontrollen. |
| File Storage | Angiver værdien af `FileStorageApiAllowed`. |
| Read User Files | Angiver værdien af `FileStorageReadRawFiles`. Kan ikke ændres, mens File Storage er slået fra. |
| Open Storage Folder | Åbner verdenens mappe `LocalStorage` i Stifinder (under Proton i Wines egen filhåndtering). |
| File Storage Limit | En skyder med lagerkvotens faste trin, som viser værdien som tekst, f.eks. "4 MB". Kan ikke ændres, mens File Storage er slået fra. |
| HTTPS Requests | Angiver værdien af `HttpApiAllowed` og viser de domæner, du har angivet, nedenunder. |
| Apply | Gemmer valgene for denne verden og sender dem til scriptet. |

Alle indstillinger har til at begynde med de værdier, scriptet anmodede om, men spilleren kan slå hver tilladelse til eller fra og flytte skyderen op eller ned, før vedkommende trykker på Apply. Spilleren kan altså godkende alle tilladelser, nogle af dem (f.eks. fillager uden Read User Files eller en mindre lagerkvote end ønsket) eller afslå dem alle. Scriptet skal kunne håndtere alle tilfælde.

## Modtagelse af spillerens svar [#when-your-script-learns-the-answer]

Definér en af de to former for hændelsen på en vilkårlig `WasmBehaviour` i verdenen.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Hændelsesmetoden kaldes én gang under indlæsningen af verdenen med de valg, som spilleren har gemt for verdenen (alle tilladelser slået fra og en lagerkvote på 0, hvis spilleren aldrig har svaret). Den kaldes igen, hver gang spilleren trykker på Apply for verdenen, enten via dialogen eller senere fra menuen. Alle scriptkomponenter, der definerer metoden, modtager hændelsen, også komponenter på inaktive objekter. Spillet opdaterer `WorldPermissions.CurrentPermissions`, inden hændelsesmetoden kaldes, og parameteren henviser til det samme objekt, hvis du bruger den. Indtil det første kald indeholder `CurrentPermissions` klassens standardværdier fra den første tabel.

Det nye valg gælder allerede for `FileStorage` inde i hændelsesmetoden, så scriptet kan indlæse en gemmefil med det samme. `Player.GetUserId()` er undtagelsen. Når hændelsen skyldes, at spilleren trykkede på Apply, returnerer `GetUserId()` stadig en værdi ud fra det forrige valg, indtil hændelsesmetoden er afsluttet. Læs bruger-id'erne ét billede senere, f.eks. ved at sætte et flag, som `Update` reagerer på.

Fang undtagelser i selve hændelsesmetoden. Ved de fleste hændelser fanger og logger spillet undtagelser, som scriptet ikke selv fanger. Ved denne hændelse stopper kaldet ved det pågældende script, og de scripts, der endnu ikke har modtaget hændelsen, bliver sprunget over (`WorldPermissions.CurrentPermissions` indeholder allerede det nye valg). Loggen viser en `TrapException` uden scriptets oprindelige undtagelse eller meddelelse. Dine scripts kører videre og modtager senere hændelser, men hvis det sker, efter at spilleren har trykket på Apply, bliver `Player.GetUserId()` ved med at returnere værdier ud fra det forrige valg, indtil verdenen indlæses igen.

## Ændring eller tilbagekaldelse af tilladelser [#changing-or-revoking-a-choice-later]

Spilleren kan til enhver tid ændre sit svar. Åbn verdenens detaljeside i hovedmenuen, og tryk på Permissions. Den samme side åbnes med de gemte valg, og Apply bliver tilgængelig, når spilleren ændrer noget. Hvis spilleren befinder sig i den pågældende verden, modtager scriptet straks `OnWorldPermissionsChanged`.

Spilleren kan også tilbagekalde tilladelser. Når File Storage slås fra, kaster alle kald til `FileStorage` igen en undtagelse fra det øjeblik. Lad derfor scriptet stoppe med at gemme i hændelsesmetoden, før næste forsøg på at gemme fejler.

## Props og avatarer [#props-and-avatars]

API'et findes på props og avatarer, men har ingen praktisk virkning dér. `Request` kan kompileres og returnerer uden at åbne en dialog eller kaste en undtagelse. En prop modtager aldrig `OnWorldPermissionsChanged`, så dens `CurrentPermissions` beholder klassens standardværdier. Det samme gælder andre spilleres kopier af en avatar. I det nuværende klientbuild sender spillet dog verdenens `OnWorldPermissionsChanged` til avataren på klienten hos spilleren, der bruger den. Her afspejler `CurrentPermissions` altså verdenens tilladelser, selv om avataren stadig hverken kan anmode om tilladelser eller bruge `FileStorage`. Hvis flere indholdstyper deler kode, så omslut den del, der håndterer tilladelser, med `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Test [#testing]

Spillet gemmer svaret i `WasmPermissions.json` i verdenens mappe ved siden af mappen `LocalStorage`, som fillageret bruger.

| System | Mappe |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` i det Steam-bibliotek, hvor spillet er installeret |

Verdenens id er det, der står under titlen på tilladelsessiden. Ved Build & Test tildeler CCK testbuildet sit eget id i stedet for at bruge den udgivne verdens id. Testsessioner har derfor deres egne gemte valg og filer.

1. Brug Build & Test på verdenen, og besvar tilladelsesdialogen.
2. Forlad verdenen, slet `WasmPermissions.json` (eller hele verdenens mappe for også at slette gemte data), og indlæs verdenen igen. Spillet læser filen under indlæsningen af verdenen, så hvis du sletter den, mens du er i verdenen, ændrer det først noget ved næste indlæsning.
3. Gentag med hvert svar. Tryk på Apply med alt slået til, med File Storage slået til og Read User Files slået fra, med alt slået fra og med en mindre kvote end den, scriptet anmodede om. Prøv også Ignore.
4. Skift svaret på en udgivet verdens detaljeside, mens du befinder dig i verdenen, og kontrollér, at scriptet reagerer på ændringen.

Skriv det, som hændelsen giver scriptet, til loggen, f.eks. `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, fordi spillet ikke selv skriver noget om tilladelsesdialogen til loggen. [Fejlfinding i WASM-scripts](errors-and-debugging.md#where-the-log-is) beskriver, hvor loggen findes.

## Komplet eksempel [#complete-example]

Dette verdensscript husker musikkens lydstyrke fra besøg til besøg. Det virker også uden fillager, men lydstyrken nulstilles ved næste besøg, og et tekstfelt fortæller spilleren hvorfor. Med tilladelse til fillager, men uden Read User Files, kan scriptet opdatere en eksisterende gemmefil, men ikke oprette en i det nuværende klientbuild. Det fremgår også af teksten. Hvis spilleren vælger en værdi, før fillageret er tilladt, beholder scriptet værdien og gemmer den, når det får tilladelse. Hvis en skrivning mislykkes (fordi lagerkvoten er for lille, eller spilleren netop har slået fillageret fra), skriver scriptet fejlen til loggen, og skyderen virker stadig.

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

Tilknyt On Value Changed på en UI Slider til `SetVolume`, og tildel lydkilden til musikken og et tekstfelt i Inspector. Gennemgå derefter testtrinnene ovenfor. Skyderen bør virke med hvert svar, men kun med fuld tilladelse bør lydstyrken blive gendannet ved næste besøg.

## Relaterede sider [#related]

[Fillager](file-storage.md) gennemgår API'et, som disse tilladelser giver adgang til, dets lagerkvote og særreglerne i det nuværende klientbuild. [Tilladelser](permissions.md) beskriver de kontroller, som alle scripts er underlagt, uanset hvad spilleren tillader. [Netværk](networking.md) kræver ingen tilladelse overhovedet.
