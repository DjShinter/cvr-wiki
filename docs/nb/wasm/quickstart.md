---
title: Hurtigstart med WASM
description: 'Skriv, bygg og kjør ditt første WASM-skript for ChilloutVR, med en «Hello, world!»-melding i spilloggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

Denne veiledningen viser hvordan du går fra et tomt skript til en melding i spilloggen. Du oppretter en `WasmBehaviour`, legger den på et objekt i en verden, bygger med Build & Test og finner meldingen i loggen. Har du skrevet et Unity-skript før, tar det noen minutter i tillegg til engangsnedlastingen av verktøyene.

## Forutsetninger [#what-you-need]

Bruk betagrenen public-scripting av ChilloutVR (public-nightly fungerer også). På standardgrenen fjerner spillet WASM-skript fra alle verdener, propper og avatarer det laster inn, så skriptet kjører aldri. I Unity trenger du et prosjekt med ChilloutVR CCK og WASM-skriptpakken, med en editorversjon fra 2021.3.19f1 til 2022.3.61f1 på Windows eller Linux og Windows som byggemål. CCK avviser editorversjoner utenfor dette intervallet med «Unity version '...' is not supported.» På Linux må du legge til Windows Build Support som beskrevet på [Linux](/linux). WASM-utgaven av CCK er fortsatt under lukket testing, og API-et endres fremdeles mellom utgivelser.

Den første builden laster ned kompileringsverktøyene og krever derfor en nettforbindelse og noen minutters ventetid. Senere builds tar noen sekunder.

## Trinn 1. Oppretting av skriptet [#step-1-create-the-script]

Velg Create > CVR Wasm Behavior (C#) i Project-vinduet og gi filen navnet `HelloWorld`. Åpne filen og legg til en logglinje i `Start`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Tre deler av malen er viktige. `using WasmScripting;` importerer `WasmBehaviour` og attributtene. `: WasmBehaviour` erstatter `MonoBehaviour`, som skriptene ikke kan bruke. `partial` er påkrevd fordi byggeprosessen genererer den andre delen av klassen. Merket `[HelloWorld]` først i meldingen gjør det lett å finne den i loggen, siden loggen ikke oppgir hvilket skript som skrev linjen.

## Trinn 2. Skriptkomponenten i innholdet [#step-2-put-it-in-your-content]

Bruk en verden til den første testen. I gjeldende spillbuild setter Build & Test ikke ut propper (ChilloutVR viser «Loading local test prop», men ingenting dukker opp), og avatarskript kaster unntak ved nesten alle kall (se [Avatarskript](permissions.md#avatar-scripts)). Hvis du vil prøve et propskript, last opp proppen og sett den ut.

1. Marker et objekt i verdensscenen. Et tomt objekt holder.
2. Velg Add Component i Inspector, søk etter `HelloWorld` og legg til komponenten.

Det trengs ikke noe annet oppsett. CCK finner skriptet når du bygger.

## Trinn 3. Bygging og testing [#step-3-build-and-test]

1. Åpne kontrollpanelet i CCK og velg verdenen din.
2. Bytt byggemodus til Local Test og trykk på Build & Test.
3. Vent under den første builden mens fremdriftsindikatoren viser «Installing .NET SDK», «Installing WASI SDK» og «Installing CCK Wasm Module». Deretter kjører «Compiling Wasm», og ChilloutVR starter med innholdet ditt.

Hvis byggingen mislykkes, viser de røde linjene i Console i Unity hva som gikk galt. [Byggeprosess](build-pipeline.md#where-build-errors-appear) forklarer hvordan du leser dem.

## Trinn 4. Kontroll av loggmeldingen [#step-4-find-your-message]

Du trenger ikke å bli med i en instans. ChilloutVR forlater instansen du er i og laster verdenen inn i en lokal testinstans der du er alene, med meldingen «Loading local test world». Skriptet kjører `Start` så snart verdenen er lastet inn. Åpne spilloggen og søk etter `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

På Windows heter loggen `Player.log` og ligger i `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Under Proton ligger den i den tilsvarende mappen i spillets Proton-prefiks, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. I spillet åpner Settings > Support > Open Logs Folder loggmappen. Spillet oppretter en ny logg ved hver oppstart, så sjekk loggen før du starter på nytt. [Kompileringsfeil og feilsøking](errors-and-debugging.md) forklarer mer om hvordan du leser den.

## Videre lesing [#what-to-read-next]

[Skriptskriving](authoring.md) beskriver reglene for skriptklasser og hvordan skript samarbeider. [Hendelser](events.md) viser alt skriptet kan reagere på, som `Update`, `OnPlayerJoined` og triggerhendelser, mens [Tilgang for skript](permissions.md) forklarer hvorfor enkelte kall kaster unntak. [Livssyklusen til skript](runtime-lifecycle.md) viser hva som kjøres når, og på hvilke klienter.

[Eksempler](/wasm/examples/) bygger videre på dette til et komplett system for billøp, og [Feilsøking](troubleshooting.md) dekker vanlige problemer ved første oppsett, som en første build som ser ut til å ha stoppet opp, en type som kompilerer i Unity, men ikke under bygging, og et skript som kompilerer uten å gjøre noe.
