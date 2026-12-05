---
title: Hurtigstart
description: 'Skriv, bygg og kjør ditt første CVR WASM-skript, som skriver "Hello, world!" i loggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Her lager du et CVR WASM-skript fra bunnen av. Installer CCK Wasm-pakken, legg til en `CCKWasmProjectDescriptor` på innholdsroten, skriv en `WasmBehaviour` som logger "Hello, world!", og bygg og last opp innholdet. Hvis du har skrevet et Unity-skript før, tar det under fem minutter.

## Dette trenger du

Bruk Unity-versjonen som passer til CVR CCK, og importer pakken `CVR.CCK.Wasm` i prosjektet ditt. Første gang du bygger, trenger du også nettforbindelse. Byggeprosessen laster ned forhåndsversjonen av .NET 10 SDK, WASI SDK 25 og CCKs WASM-modul 0.0.86 til `ChilloutVR/CVRBuildTools/` i den lokale mappen for programdata.

## Status

Spillet kan allerede kjøre WASM-skript på grenen public-scripting, som følger den stabile utgivelsen, og på public-nightly. CCK-versjonen med WASM-støtte som du trenger for å bygge dem, er fortsatt under lukket testing med invitasjon. På sikt er planen at WASM skal erstatte Lua-skripting i CVR.

## Trinn 1. Opprett skriptet

Velg `Assets > Create > CVR Wasm Behavior (C#)` i Unity og gi fila navnet `HelloWorld.cs`. Da får du denne malen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Tre deler av malen er viktige.

| Del | Hvorfor den trengs |
| --- | --- |
| `using WasmScripting;` | Navnerommet inneholder `WasmBehaviour` og serialiseringsattributtene. |
| `: WasmBehaviour` | Alle skript du skriver for WASM, arver fra denne klassen. Du arver dermed indirekte fra `MonoBehaviour`. |
| `partial` | Påkrevd. Kildekodegeneratoren for serialisering lager en tilhørende del av klassen under byggingen. |

## Trinn 2. Skriv en hilsen

Legg inn et loggkall i `Start()`.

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

`Debug.Log(string)` er bundet til loggsystemet i CVR. Strengen vises derfor i konsollen i Unity i Play Mode og i CVR-loggen når du kjører skriptet i spillet.

## Trinn 3. Legg skriptet på et GameObject

1. Legg en enkel form i scenen med `GameObject > 3D Object > Cube`.
2. Velg kuben.
3. Klikk på Add Component i Inspector, søk etter `HelloWorld` og legg til komponenten.

## Trinn 4. Sett opp prosjektbeskrivelsen

Rotobjektet for avataren, rekvisitten eller verdenen trenger en `CCKWasmProjectDescriptor`. Bruk en rekvisitt eller en verden til den første testen. I den nåværende klienten kaster avatarskript unntak ved alle kall som gjør en tilgangskontroll. Det gjelder nesten alle Unity-kall (se [Tillatelser](permissions.md#layer-2-the-script-context)). `Debug.Log` har ingen tilgangskontroll, så akkurat dette eksemplet kan også kjøres på en avatar. Det neste du prøver, vil sannsynligvis kaste et unntak.

1. Velg innholdsroten.
2. Velg Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Behold standardverdiene. Byggeprosessoren finner `WasmBehaviour`-komponentene automatisk.

Hvis `HelloWorld` ligger på et GameObject som ennå ikke er et underobjekt av innholdsroten, flytter du objektet dit i hierarkiet.

## Trinn 5. Bygg

Følg den vanlige byggeprosessen i CCK. For en rekvisitt velger du `CVRSpawnable` og klikker på Upload. For en avatar eller verden bruker du den tilsvarende opplastingsknappen. Første gang du bygger, viser konsollen i Unity fremdriftsindikatorene `Installing .NET SDK` og `Installing WASI SDK`. Dette oppsettet tar noen minutter og skjer bare én gang. Etterpå ligger verktøyene i bufferen, og byggingen tar noen sekunder.

Modulen lagres i `Assets/WasmModule.wasm`. CCK legger til en `WasmVMAnchor` på innholdsroten som peker til modulen.

## Trinn 6. Se i loggen

Når du går inn i en instans med innholdet du bygde, laster CVR inn WASM-modulen og sender hendelsen `Start`. Du skal se denne linja i klientloggen, eller i konsollen i Unity hvis du tester i Play Mode.

```text
Hello, world!
```

## Videre lesing

[Skriptskriving](authoring.md) går gjennom hele arbeidsflyten, serialiseringsattributtene og feltene i prosjektbeskrivelsen. [Hendelser](events.md) viser hva mer du kan håndtere, som `Update`, `OnPlayerJoined` og triggerhendelser. [Tillatelser](permissions.md) forklarer hvorfor noen kall kaster unntak og hvordan du kan strukturere koden etter reglene i sandkassen.

[Eksempler](/wasm/examples/) tar deg trinn for trinn fram til et komplett racingsystem. [Ytelse](performance.md) viser hvordan du holder skriptet raskt etter hvert som det vokser.

## Hvis noe gikk galt

[Feilsøking](troubleshooting.md) dekker vanlige problemer når du skal i gang. Nedlastingen ved første bygg kan stoppe opp, en type som ser ut til å være importert kan gi `error CS0103`, et kall kan kaste `WasmAccessDeniedException`, eller skriptet kan kompilere uten at det skjer noe når du kjører det.
