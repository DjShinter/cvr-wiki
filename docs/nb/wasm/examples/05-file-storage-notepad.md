---
title: "05: Notisblokk med fillagring"
description: En notisblokk for verdener som lagrer tekst på disken med FileStorage, ber om verdenstillatelser og tar imot inndata via hendelser i brukergrensesnittet.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Denne notisblokken lagrer tekst på spillerens datamaskin mellom besøk i verdenen. Spilleren skriver i et `TMP_InputField`. Knappene Save, Load og Clear lagrer teksten i en fil via `FileStorage`, leser den tilbake og sletter filen. Ved første innlasting ber skriptet spilleren om tillatelse til fillagring med en lagringskvote på 64 KB. Hvis spilleren avslår, fortsetter skriptet å fungere og viser en statusmelding. Fillagring er bare tilgjengelig i verdener.

## Sceneoppsett [#scene-setup]

1. Opprett et `Canvas` i verdenskoordinater i verdenen.
2. Legg til et underordnet objekt med et `TMP_InputField` for tekstinntasting. Feltet kan ha flere linjer.
3. Legg til et underordnet objekt med en `TextMeshProUGUI` for statusmeldinger, og eventuelt et til som viser teksten notisblokken laster inn.
4. Legg til tre underordnede objekter med en `Button` på hver, med navnene `SaveBtn`, `LoadBtn` og `ClearBtn`.
5. Opprett et GameObject med komponenten `Notepad`. Sett `Input Field` til inndatafeltet, `Status Label` til statusfeltet og `Display Label` til tekstfeltet for innlastet tekst (eller la det stå tomt). Standardverdien for `File Name` er `notepad.txt`.
6. Legg til en oppføring i listen On Value Changed (String) på inndatafeltet med `Notepad` som mål. Velg `OnTextChanged` fra den dynamiske delen øverst, slik at feltet sender gjeldende tekst ved hvert tastetrykk.
7. Velg henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnClearClicked` i listen On Click () på hver knapp.

## Kode [#code]

Skriptet er beregnet på verdener.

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

Du kan også laste ned skriptet som [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Skript har tilgang til `TMP_InputField`, inkludert `text` og `SetTextWithoutNotify`. Når skriptet laster inn tekst eller tømmer feltet, bruker det `SetTextWithoutNotify` slik at skrivingen til feltet ikke utløser On Value Changed og dermed et nytt kall til `OnTextChanged`. Som ved andre skriveoperasjoner må inndatafeltet ligge i din egen verden.

## Tillatelsesdialogen i spillet [#what-the-player-sees]

`WorldPermissions.Request(...)` i `Start` åpner Quick Menu med dialogen "World Requesting Permissions", som spør om spilleren vil gjennomgå tillatelsene. Spilleren kan velge Review eller Ignore. Review åpner siden Configure World Permissions, der File Storage og Read User Files er forhåndsinnstilt etter forespørselen og glidebryteren for lagringskvoten viser "File Storage Limit: 64 KB". Spilleren kan endre alle disse innstillingene og trykker deretter på Apply.

Spillet viser forespørselen høyst én gang per innlasting av verdenen, og bare når forespørselen avviker fra tillatelsene spilleren tidligere lagret for denne verdenen. Alle feltene teller med, også lagringskvoten. Hvis spilleren har flyttet glidebryteren til en annen verdi, regnes neste forespørsel etter et nytt besøk som forskjellig, og spillet viser dialogen igjen.

## Tillatelsesforløp [#permission-flow]

1. Merk at når verdenen lastes inn, leser spillet valgene spilleren har lagret for verdenen, og kjører `OnWorldPermissionsChanged` med disse tillatelsene. Spillet finner metoden etter navn, så den trenger ikke noe attributt. Ved første besøk er ingen tillatelser gitt ennå.
2. Send forespørselen fra `Start`. Forespørselen inkluderer `FileStorageReadRawFiles` fordi gjeldende spillbuild kaster et unntak første gang skriptet lagrer en ny fil uten denne tillatelsen (se [fillagring](../file-storage.md#differences-in-the-current-game-build)). Med `try`/`catch` rundt lagringskallet vises feilen på statuslinjen.
3. Trykk på Apply. Spillet lagrer spillerens valg og kjører `OnWorldPermissionsChanged` på nytt. Skriptet leser `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igjen og laster inn notatet.
4. Besøk verdenen på nytt. Spillet leverer de lagrede valgene på samme måte, slik at notatet lastes inn uten en forespørsel. `permissionsRequested` hindrer bare at skriptet spør to ganger i samme økt.

Spilleren kan senere åpne tillatelsessiden for verdenen fra spillets meny. Skriptet mottar da `OnWorldPermissionsChanged` på nytt når spilleren tar i bruk en endring. Siden om [verdenstillatelser](../world-permissions.md) beskriver forespørselen i detalj.

## Håndtering av avslag [#when-permission-is-denied]

Alle kall til `FileStorage` unntatt `GetTotalCapacity()` kaster et unntak når File Storage er slått av. Meldingen er `File Storage API is currently not permitted.`, fulgt av `You must request permissions from the user and the user must accept.` på neste linje. Derfor sjekker Save og Load først `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, og alle hendelsesbehandlerne legger filkallene i `try`/`catch` (Clear baserer seg bare på catch-blokken). Hvis spilleren avslår eller senere slår av tillatelsen, fungerer brukergrensesnittet fortsatt, og Save, Load og Clear viser hva som gikk galt på statuslinjen.

Andre mulige feil gjelder lagringskvoten (et skrivekall som ville overskride grensen, kaster et unntak med meldingen `The directory size limit was reach...`), grensen på 1000 filer og filnavn. Spillet fjerner tegn som ikke er tillatt i filnavn, forkorter navn til omtrent 100 tegn og avviser navn som ender på `.wasmdata`. I gjeldende spillbuild kaster `ReadFile` et unntak hvis filen ikke finnes, så skriptet sjekker `FileExists` først.

## Lagringsplassering [#where-the-note-is-saved]

Spillet lagrer dataene for hver verden under `%LOCALAPPDATA%\ChilloutVR\WorldData\`, i en mappe med verdens-ID-en som navn. Filene skriptet skriver, lagres kryptert i undermappen `LocalStorage`, mens spillerens valg av tillatelser lagres i `WasmPermissions.json` ved siden av denne mappen. Knappen Open Storage Folder på tillatelsessiden åpner mappen `LocalStorage`.

Build & Test gir verdenen en egen ID som er forskjellig fra ID-en til den opplastede verdenen. Dermed har en Build & Test-økt sin egen mappe, sitt eget lagrede notat og sine egne lagrede tillatelser, og den opplastede verdenen viser forespørselen på nytt. Tillatelsessiden (trykk på Review i dialogen) viser verdens-ID-en under tittelen. Knappen Open Storage Folder på siden åpner denne verdenens `LocalStorage`-mappe.

Hvis du vil begynne på nytt under testing, kan du slette `WasmPermissions.json` for å få forespørselen igjen, eller hele mappen for å fjerne det lagrede notatet også.

## Støttede innholdstyper [#where-it-works]

`FileStorage`, `WorldPermissions` og `OnWorldPermissionsChanged` er beregnet på verdener. I en prop kompileres kallene uten at de får noen virkning. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` forblir `false`, så skriptet blir stående med meldingen "Waiting for storage permission...". På en avatar kaster selv skrivingen til statusfeltet et unntak i gjeldende spillbuild, slik at ingenting vises. Avatarkopien på klienten til spilleren som bruker avataren, mottar riktignok verdenens `OnWorldPermissionsChanged`, men kallene til `FileStorage` har fortsatt ingen virkning (se [verdenstillatelser](../world-permissions.md#props-and-avatars)). Tekstbehandlingen og `Encoding.UTF8` fungerer i alle innholdstyper.

`FileStorage` er avgrenset til hver spiller og hver verden. Alle spillere har sin egen `notepad.txt` på sin egen datamaskin, og ingen andre kan lese den.

## Testing [#test-it]

1. Bruk Build & Test i byggeverktøyet til CCK. Tillatelsesforespørselen vises når verdenen lastes inn. Trykk på Review, sjekk at File Storage og Read User Files er slått på, og trykk på Apply. Statuslinjen viser "No saved note." (skriptet setter først "Permission granted.", men erstatter meldingen under innlasting i samme bilde).
2. Skriv inn noe og trykk på Save. Statuslinjen viser hvor mange byte som ble lagret.
3. Gå inn i verdenen igjen og trykk på Load (eller bare vent, siden skriptet laster inn teksten ved oppstart). Teksten kommer tilbake.
4. Slett `WasmPermissions.json` som beskrevet ovenfor, gå inn i verdenen igjen og trykk denne gangen på Ignore. Save, Load og Clear melder nå fra om den manglende tillatelsen, slik at feilen blir synlig.

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Flere notater | Legg til en `public` metode merket med `[ExternallyVisible]` med signaturen `void SetFileName(string)`, og koble den til en `TMP_Dropdown`. |
| Automatisk lagring | Sett et flagg for endret tekst i `OnTextChanged` og la `Update` lagre teksten etter ett sekund uten nye tastetrykk. |
| Visning av lagringskvote | Les `FileStorage.GetTotalSize()` og `FileStorage.GetTotalCapacity()` med noen sekunders mellomrom og vis `"Used: 12.3 KB of 64.0 KB"`. |
| Binærformater | Bruk `WasmScripting.BufferWriter` til å sette sammen dataene som skal lagres, og send `writer.Span` til `FileStorage.WriteFile`. Les dataene tilbake med `new BufferReader(file.Bytes)`, slik [spillet med passiv framdrift](world/idle.md) gjør. |

Siden om [omkobling av Unity-hendelser](../unity-events-rewiring.md) forklarer hvordan teksten fra inndatafeltet når frem til `OnTextChanged`.
