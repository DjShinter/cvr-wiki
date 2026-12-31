---
title: "05: Notesblok med fillager"
description: En notesblok til verdener, som gemmer tekst på disken med FileStorage, anmoder om verdenstilladelser og modtager tekst via hændelser fra brugerfladen.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Notesblokken gemmer tekst på spillerens computer mellem besøg i verdenen. Spilleren skriver i et `TMP_InputField`, og knapperne Save, Load og Clear gemmer teksten i en fil med `FileStorage`, læser den tilbage og sletter den. Ved første indlæsning anmoder scriptet spilleren om adgang til fillageret med en kvote på 64 KB. Hvis spilleren afslår, fortsætter scriptet med at fungere og viser en statusbesked. Fillager er kun tilgængeligt i verdener.

## Sceneopsætning [#scene-setup]

1. Opret et `Canvas` i World Space i verdenen.
2. Tilføj et underobjekt med et `TMP_InputField` til tekstindtastning. Indtastning på flere linjer er valgfri.
3. Tilføj et underobjekt med en `TextMeshProUGUI` til statusbeskeder og eventuelt endnu et, der viser den indlæste tekst.
4. Tilføj tre underobjekter med en `Button` på hvert: `SaveBtn`, `LoadBtn` og `ClearBtn`.
5. Opret et GameObject med komponenten `Notepad`. Tilknyt inputfeltet i `Input Field`, statusfeltet i `Status Label` og tekstfeltet til visning af den indlæste tekst i `Display Label` (eller lad det sidste felt stå tomt). Standardværdien for `File Name` er `notepad.txt`.
6. Tilføj et kald i inputfeltets liste On Value Changed (String) med `Notepad` som mål, og vælg `OnTextChanged` i den dynamiske sektion øverst, så feltet sender den aktuelle tekst ved hvert tastetryk.
7. Vælg `OnSaveClicked`, `OnLoadClicked` eller `OnClearClicked` i hver knaps liste On Click ().

## Kode [#code]

Dette script er til verdener.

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

Scriptet kan også hentes som [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Scripts kan bruge `TMP_InputField`, herunder `text` og `SetTextWithoutNotify`. Scriptet bruger `SetTextWithoutNotify`, når det indlæser eller rydder teksten, så skrivningen til feltet ikke udløser On Value Changed og dermed et nyt kald til `OnTextChanged`. Som ved enhver skrivning skal inputfeltet være en del af din egen verden.

## Anmodningen i spillet [#what-the-player-sees]

`WorldPermissions.Request(...)` i `Start` åbner Quick Menu med beskeden "World Requesting Permissions", hvor spilleren kan vælge at gennemgå tilladelserne med Review eller afvise anmodningen med Ignore. Review åbner siden Configure World Permissions, hvor de ønskede indstillinger allerede er valgt: File Storage, Read User Files og en skyder for lagerkvoten med teksten "File Storage Limit: 64 KB". Spilleren kan ændre hver af indstillingerne og trykker derefter på Apply.

Spillet viser højst anmodningen én gang pr. indlæsning af verdenen, og kun hvis de tilladelser, du anmoder om, afviger fra spillerens tidligere gemte valg for verdenen. Alle felter tæller med, også lagerkvoten. Hvis spilleren har ændret skyderen til en anden værdi, regnes den næste anmodning som forskellig, når spilleren kommer ind i verdenen igen, og spillet viser anmodningen på ny.

## Forløb for anmodning om tilladelser [#permission-flow]

1. Når verdenen indlæses, læser spillet spillerens gemte valg for verdenen og kører din `OnWorldPermissionsChanged` med dem. Spillet finder metoden ved navn, så den behøver ingen attribut. Ved første besøg er der endnu ingen tilladelser.
2. `Start` sender anmodningen. Den omfatter `FileStorageReadRawFiles`, fordi det aktuelle klientbuild ellers kaster en undtagelse, første gang scriptet gemmer en ny fil (se [Fillager](../file-storage.md#differences-in-the-current-game-build)). En `try`/`catch` omkring gemmekaldet sørger for, at fejlen vises i statuslinjen.
3. Når spilleren trykker på Apply, gemmer spillet valgene, og `OnWorldPermissionsChanged` kører igen. Scriptet læser `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på ny og indlæser noten.
4. Ved senere besøg får scriptet de gemte valg på samme måde, så noten indlæses uden en anmodning. `permissionsRequested` forhindrer kun, at scriptet anmoder to gange i samme session.

Spilleren kan senere åbne verdenens tilladelsesside igen fra spillets menu. Scriptet modtager `OnWorldPermissionsChanged` igen, når spilleren anvender en ændring. [Verdenstilladelser](../world-permissions.md) gennemgår anmodningen i detaljer.

## Manglende tilladelse [#when-permission-is-denied]

Alle kald til `FileStorage` undtagen `GetTotalCapacity()` kaster en undtagelse, mens File Storage er slået fra. Fejlmeddelelsen er `File Storage API is currently not permitted.` efterfulgt af `You must request permissions from the user and the user must accept.` på næste linje. Derfor kontrollerer Save og Load først `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, og hver hændelsesmetode omslutter filkaldene med `try`/`catch` (Clear bruger kun catch-delen). Hvis spilleren afslår eller senere slår tilladelsen fra, fungerer brugerfladen stadig, og Save, Load og Clear viser i statuslinjen, hvad der gik galt.

Andre mulige fejl vedrører kvoten (en skrivning, der ville overskride grænsen, kaster en undtagelse med teksten `The directory size limit was reach...`), grænsen på 1000 filer og filnavne. Tegn, der ikke er tilladt i filnavne, fjernes, navnene afkortes til omkring 100 tegn, og navne, der ender på `.wasmdata`, afvises. I det aktuelle klientbuild kaster `ReadFile` en undtagelse, hvis filen ikke findes, så scriptet kontrollerer først `FileExists`.

## Notens placering [#where-the-note-is-saved]

Spillet gemmer hver verdens data under `%LOCALAPPDATA%\ChilloutVR\WorldData\` i en mappe med verdens-id'et som navn. De filer, dit script skriver, gemmes krypteret i undermappen `LocalStorage`, og spillerens valg af tilladelser gemmes i filen `WasmPermissions.json` ved siden af. Knappen Open Storage Folder på tilladelsessiden åbner mappen `LocalStorage`.

Build & Test giver verdenen sit eget id, som er forskelligt fra den uploadede verdens id. En Build & Test-session har derfor sin egen mappe, sin egen gemte note og sine egne gemte valg. Den uploadede verden viser anmodningen igen. Tilladelsessiden (tryk på Review i anmodningen) viser verdens-id'et under titlen, og knappen Open Storage Folder åbner den pågældende verdens mappe `LocalStorage`.

Hvis du vil starte forfra under afprøvningen, så slet `WasmPermissions.json` for at få anmodningen igen, eller slet hele mappen for også at fjerne den gemte note.

## Anvendelsesområder [#where-it-works]

`FileStorage`, `WorldPermissions` og `OnWorldPermissionsChanged` er beregnet til verdener. I en prop kompilerer kaldene, men har ingen virkning. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` forbliver `false`, så dette script bliver ved med at vise "Waiting for storage permission...". På en avatar kaster selv skrivningen til statusfeltet en undtagelse i det aktuelle klientbuild, så der vises slet intet. Den lokale spillers egen kopi af avataren modtager ganske vist verdens `OnWorldPermissionsChanged`, men dens kald til `FileStorage` har stadig ingen virkning ([Verdenstilladelser](../world-permissions.md#props-and-avatars)). Tekstbehandlingen og `Encoding.UTF8` fungerer i alle indholdstyper.

`FileStorage` er adskilt for hver spiller og hver verden. Hver spiller har sin egen `notepad.txt` på sin egen computer, som ingen andre kan læse.

## Afprøvning [#test-it]

1. Brug Build & Test i CCK's buildpanel. Når anmodningen om tilladelser vises ved indlæsning af verdenen, så tryk på Review, kontrollér, at File Storage og Read User Files er slået til, og tryk på Apply. Statuslinjen viser "No saved note." (scriptet viser først "Permission granted.", men indlæsningen erstatter teksten i samme billede).
2. Skriv noget, og tryk på Save. Statuslinjen viser antallet af gemte byte.
3. Gå ind i verdenen igen, og tryk på Load (eller vent blot, da scriptet indlæser noten ved start). Teksten kommer tilbage.
4. Slet `WasmPermissions.json` som beskrevet ovenfor, gå ind i verdenen igen, og tryk denne gang på Ignore. Save, Load og Clear viser nu, at tilladelsen mangler, så fejlen ikke går ubemærket hen.

## Udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Flere noter | Tilføj en `public` metode med attributten `[ExternallyVisible]` og signaturen `void SetFileName(string)`, og lad en `TMP_Dropdown` kalde den. |
| Automatisk lagring | Markér teksten som ændret med et flag i `OnTextChanged`, og gem fra `Update`, når spilleren ikke har skrevet i ét sekund. |
| Kvotevisning | Hent forbrug og kapacitet med få sekunders mellemrum via `FileStorage.GetTotalSize()` og `FileStorage.GetTotalCapacity()`, og vis `"Used: 12.3 KB of 64.0 KB"`. |
| Binære formater | Saml de data, der skal gemmes, med `WasmScripting.BufferWriter`, og giv `writer.Span` som argument til `FileStorage.WriteFile`. Læs dataene tilbage med `new BufferReader(file.Bytes)`. Eksemplet [Passivt spil](world/idle.md) viser denne fremgangsmåde. |

[Omlægning af Unity-hændelser](../unity-events-rewiring.md) beskriver, hvordan teksten fra inputfeltet når frem til `OnTextChanged`.
