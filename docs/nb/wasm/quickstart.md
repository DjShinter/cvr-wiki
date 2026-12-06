---
title: Hurtigstart med WASM
description: 'Skriv og bygg ditt første WASM-skript for ChilloutVR, og se «Hello, world!» i loggen når skriptet kjører.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Denne veiledningen tar deg fra installasjon av CCK Wasm-pakken til opplasting av innhold med et kjørbart WASM-skript. Du legger til en `CCKWasmProjectDescriptor` på innholdets rotobjekt og skriver en `WasmBehaviour` som logger «Hello, world!», før du bygger og laster opp innholdet. Har du skrevet et Unity-skript før, tar det under fem minutter.

## Forutsetninger [#what-you-need]

Bruk Unity-versjonen som passer til CVR CCK, og importer `CVR.CCK.Wasm` i prosjektet. Den første builden krever også nettforbindelse, fordi byggeprosessen laster ned forhåndsversjonen av .NET 10 SDK, WASI SDK 25 og versjon 0.0.86 av CCKs WASM-modul til `ChilloutVR/CVRBuildTools/` under mappen for lokale programdata.

## Status for spill og CCK [#status]

Spillet kjører allerede WASM-skript både på public-scripting, som følger den stabile utgivelsen, og på public-nightly. CCK-versjonen som trengs for å bygge skriptene, er fortsatt under lukket testing og er bare tilgjengelig på invitasjon. På sikt er planen at WASM skal erstatte Lua-skripting i CVR.

## Trinn 1. Oppretting av skriptet [#step-1-create-the-script]

Velg `Assets > Create > CVR Wasm Behavior (C#)` i Unity og gi filen navnet `HelloWorld.cs`. Det nye skriptet ser slik ut.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Tre deler av malen er sentrale for WASM-skriptet.

| Del av malen | Funksjon |
| --- | --- |
| `using WasmScripting;` | Importerer navnerommet med `WasmBehaviour` og serialiseringsattributtene. |
| `: WasmBehaviour` | Alle WASM-skript arver fra denne klassen og dermed indirekte fra `MonoBehaviour`. |
| `partial` | Påkrevd fordi kildekodegeneratoren oppretter en egen del av klassen for serialisering under bygging. |

## Trinn 2. Loggmelding ved oppstart [#step-2-say-hello]

Legg loggkallet i `Start()`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` er koblet til loggsystemet i CVR og skriver strengen til Console i Unity under Play Mode og til spilloggen når skriptet kjører i spillet.

## Trinn 3. Skriptkomponenten på et GameObject [#step-3-attach-to-a-gameobject]

1. Legg til en av Unitys grunnformer i scenen ved å velge `GameObject > 3D Object > Cube`.
2. Marker kuben.
3. Klikk på Add Component i Inspector, finn `HelloWorld` i søket og legg til komponenten.

## Trinn 4. Prosjektbeskrivelse på rotobjektet [#step-4-wire-a-content-descriptor]

En `CCKWasmProjectDescriptor` må ligge på GameObject-et som er rotobjekt for avataren, proppen eller verdenen. Bruk en prop eller en verden til den første testen. I gjeldende klient kaster avatarskript et unntak ved alle kall som kontrollerer tilgangen, noe nesten alle Unity-kall gjør (se [Tillatelser](permissions.md#layer-2-the-script-context)). Dette eksemplet fungerer også på en avatar fordi `Debug.Log` ikke kontrollerer tilgangen, men det neste du prøver, vil sannsynligvis kaste et unntak.

1. Marker innholdets rotobjekt.
2. Åpne Add Component og velg ChilloutVR Editor > CCK Wasm Project Descriptor.
3. La alle feltene stå med standardverdiene, så finner byggeprosessoren `WasmBehaviour`-komponentene automatisk.

Hvis GameObject-et med `HelloWorld` ligger et annet sted i hierarkiet, flytter du det inn under innholdets rotobjekt.

## Trinn 5. Bygging og opplasting [#step-5-build]

Følg den vanlige arbeidsflyten i CCK. For en prop velger du `CVRSpawnable` og klikker på Upload, mens du bruker den tilsvarende opplastingsknappen for en avatar eller en verden. Under den første builden viser Console i Unity framdriftsindikatorene `Installing .NET SDK` og `Installing WASI SDK`. Installasjonen tar noen minutter og skjer bare én gang. Deretter gjenbruker byggeprosessen filene fra mellomlageret, slik at en build tar noen sekunder.

CCK lagrer modulen i `Assets/WasmModule.wasm` og legger en `WasmVMAnchor` med en referanse til modulen på innholdets rotobjekt.

## Trinn 6. Kontroll av loggmeldingen [#step-6-see-the-log]

Når du går inn i en instans med det ferdigbygde innholdet, laster CVR inn WASM-modulen og sender hendelsen `Start`. Meldingen skal da vises i klientloggen, eller i Console i Unity hvis du tester i Play Mode.

```text
Hello, world!
```

## Videre lesing [#what-to-read-next]

[WASM-skript fra bunnen av](authoring.md) beskriver hele arbeidsflyten, serialiseringsattributtene og feltene i prosjektbeskrivelsen. [Hendelser](events.md) viser hvilke andre hendelser skriptet kan håndtere, blant annet `Update`, `OnPlayerJoined` og triggerhendelser. I [Tillatelser](permissions.md) står det hvorfor noen kall kaster unntak, og hvordan du kan tilpasse koden til reglene i sandkassen.

[Eksempler](/wasm/examples/) bygger trinnvis opp et komplett system for billøp, mens [Ytelse](performance.md) viser hvordan du holder skriptet raskt etter hvert som det vokser.

## Feilsøking [#if-something-went-wrong]

[Feilsøking](troubleshooting.md) dekker de vanlige problemene ved første oppsett. Nedlastingen kan stoppe opp under den første builden, og en type som ser ut til å være importert, kan gi `error CS0103`. Veiledningen tar også for seg `WasmAccessDeniedException` og skript som kompilerer uten å gi noen synlig virkning når de kjøres.
