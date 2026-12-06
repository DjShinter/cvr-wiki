---
title: WASM-skript fra bunnen av
description: "Opprett et WASM-skript i C# for CVR, la klassen arve fra WasmBehaviour, koble til hendelser og registrer skriptet i prosjektbeskrivelsen."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Et WASM-skript er en C#-klasse som arver fra `WasmBehaviour`. Opprett skriptet i et Unity-prosjekt der du har importert CCK Wasm-pakken (`Assets > Create > CVR Wasm Behavior (C#)`), og legg til en `CCKWasmProjectDescriptor`-komponent på rotobjektet til avataren, proppen eller verdenen. Legg deretter skriptet til som komponent på et underordnet objekt, eller før det opp i listen `includedScripts` i prosjektbeskrivelsen. Byggeprosessoren gjenkjenner automatisk metoder med samme navn som en verdi i enumene `UnityEvents` eller `GameEvents`, slik at de blir kalt når skriptet kjører.

## Forutsetninger [#prerequisites]

Bruk Unity-versjonen som samsvarer med CVR CCK, og importer pakken `CVR.CCK.Wasm` i prosjektet. Første gang du bygger, må du også ha nettilgang fordi byggeprosessen laster ned forhåndsversjonen av .NET 10 SDK, WASI SDK 25 og CCKs WASM-modul 0.0.86 til `ChilloutVR/CVRBuildTools/` i mappen for lokale programdata (`%LOCALAPPDATA%` på Windows).

## Oppretting av en skriptklasse [#create-a-behaviour]

Velg Assets > Create > CVR Wasm Behavior (C#) i Unity for å opprette en fil med denne malen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klassen må arve fra `WasmBehaviour`, enten direkte eller via en annen klasse. Hvis du vil legge skriptet til som komponent på et GameObject, kan klassen ikke være abstrakt, siden `WasmBuildProcessor` hopper over abstrakte typer i listen i prosjektbeskrivelsen.

Behold nøkkelordet `partial` både på klasser som arver fra `WasmBehaviour`, og på egne klasser du merker med `[WasmSerialized]`. Byggeprosessen genererer den andre delen av hver klasse for å koble den til serialiseringskoden. En `WasmBehaviour`-klasse uten `partial` lar seg kompilere likevel, men serialiseringen blir feil, så dette er lett å overse.

Du kan bruke et navnerom som gjelder hele filen, og ha én type på toppnivå per fil. Byggeprosessoren i CCK kompilerer bare filene den har samlet inn filbanene til, så en hel Unity-`asmdef` blir ikke med automatisk.

## Kobling til hendelser [#hook-events]

Gi en offentlig eller privat metode samme navn som en verdi i en av de to enumene. Da kan byggeprosessoren koble metoden til hendelsen ut fra navnet, slik at metoden kalles automatisk.

### Unity-hendelser (utvalg) [#unity-events-subset]

Utvalget nedenfor dekker de vanligste Unity-hendelsene. Den fullstendige listen står under [Hendelser](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### Spillhendelser [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` utløses bare ved eierskifte, og `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbuild. Skriptet kan derfor ikke bruke noen av dem til å slå opp hvem som eier instansen. Hvis én spiller skal styre den delte tilstanden, velg spilleren med lavest nettverks-ID som beskrevet under [Nettverk](networking.md#authority-patterns).

### Sperrede Unity-hendelser [#disallowed-unity-events]

`WasmBehaviour` har stubber for `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)`, så disse hendelsesmetodene kjører aldri selv om du definerer dem. Stubbene ligger i blokken `#if !CVR_SCRIPTING_ENVIRONMENT` i `WasmScripting.WasmBehaviour`.

## Serialisering av tilstand [#serialize-state]

Som standard serialiserer CCK offentlige felt. Bruk attributtene i `WasmScripting` hvis du vil overstyre dette for et enkelt felt.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

For felt uten attributt omfatter standard serialisering primitive C#-typer (`int`, `bool`, `string`, `float`, ...), referanser til `UnityEngine.Object`, tabeller, `IList<T>` og `IDictionary<K,V>` (se `WasmScripting.allow`). [Serialisering](serialization.md) beskriver alle reglene.

## Skriptoppsett på rotobjektet [#attach-to-a-content-root]

Det øverste GameObject-et i avataren, proppen eller verdenen må ha en `CCKWasmProjectDescriptor`-komponent. Legg den til ved å velge `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` i Inspector. Tabellen viser feltene i `WasmScripting.CCKWasmProjectDescriptor`.

| Felt | Formål |
| --- | --- |
| `enableDebugging` | Bruker konfigurasjonen `Debug`, som gir feilsøkingssymboler og tar lengre tid å bygge. Innstillingen veksler også automatisk i Play Mode. |
| `enableReflection` | Utelater `<IlcDisableReflection>true</IlcDisableReflection>` fra den genererte csproj-filen, slik at refleksjon er tilgjengelig under kjøring. Det gjør `.wasm`-filen mye større. |
| `includedScripts[]` | C#-skript som blir med i modulen selv om ingen komponent i hierarkiet bruker dem. Hver oppføring består av `isActive` og en referanse til et `MonoScript`. |
| `projectDefines[]` | Egne betingede kompileringssymboler (`isActive` og `define`). Byggeprosessen tilpasser navnene automatisk slik at de blir gyldige identifikatorer. |
| `externalProjectPath` | Filbane til en egen `.csproj`. Hvis feltet er fylt ut, kjører byggeprosessen `dotnet publish` direkte på den oppgitte filen og bruker resultatet som modul uten å generere en csproj-fil. |

Byggeprosessoren går gjennom hierarkiet, så vanligvis holder det å legge skriptklassen som arver fra `WasmBehaviour`, på et valgfritt GameObject under rotobjektet. For hjelpetyper eller callbacker som kalles dynamisk uten å være lagt til som komponenter, kan du i stedet føre opp `MonoScript` i `includedScripts`.

## Betingede kompileringssymboler [#compile-defines]

Ut fra innholdstypen definerer den genererte csproj-filen alltid nøyaktig ett av symbolene `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_WORLD` og tar i tillegg med eventuelle egne symboler fra `projectDefines`.

Kontekstsymbolet har fått større betydning fra og med CCK 4.0.2 Preview.3. Verdensmoduler bruker nå verdenslenkeren, mens prop- og avatarmoduler bruker proplenkeren. Proplenkeren har ingen bindinger for objektoppretting, globale innstillinger for gjengivelse og fysikk, `Input`, GPU-beregninger, `World`, `WorldSettings`, `WorldPermissions` eller `FileStorage`. Slike kall lar seg kompilere i prop- og avatarskript, men får ingen virkning under kjøring. Bruk derfor `#if CVR_SCRIPTING_CONTEXT_WORLD` rundt kode som bare skal kjøre i verdener. [Avsnittet om lenkerne under Tillatelser](permissions.md#layer-1-the-linker) forklarer forskjellen.

Skriptmiljøet definerer også `CVR_SCRIPTING_ENVIRONMENT`, som `WasmScripting.WasmBehaviour` bruker øverst i filen. Med symbolet kan du holde verktøykode for Unity-editoren adskilt fra kode som kompileres til WASM, for eksempel ved å legge typer som bare brukes i editoren, bak `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Metodekall og Unity-hendelser [#invoke-and-call]

Inne i skriptet bruker du vanlige C#-metodekall. Når Unitys `UnityEvent`-system skal kalle skriptkomponenten, for eksempel via `Button.onClick`, sørger byggeprosessoren for at lagrede kall skrives om til å gå via `TriggerScriptEvent(...)`. [Omkobling av Unity-hendelser](unity-events-rewiring.md) beskriver hvordan det skjer.

## Gjeldende begrensninger [#current-limitations]

Serialiseringsgeneratoren krever at alle klasser som arver fra `WasmBehaviour`, og alle egne klasser merket med `[WasmSerialized]`, er deklarert med `partial`.

CCK utelater skript på prefaber utenfor hovedscenen når WASM-modulen bygges. Legg derfor objektene du trenger i hovedscenen, la dem være inaktive til de trengs, og instansier dem derfra. Et skript som går gjennom hierarkiet til en prefab utenfor scenen, får også en tillatelsesfeil, fordi innholdet i prefaben får tilgangsområdet `CVRScriptScopeContext.None`, som alle tilgangskontroller avviser.

I gjeldende klient får avatarens rotobjekt eierkonteksten `None`, slik at alle bindinger som kaller `CheckAccess`, kaster et unntak når et avatarskript kaller dem. [Avsnittet om skriptkontekst under Tillatelser](permissions.md#layer-2-the-script-context) beskriver tilgangskontrollen.

Felt av typen `ScriptableObject` støttes ikke, så legg delte data i serialiserte felt på en `WasmBehaviour`-komponent.

`[DefaultExecutionOrder]` påvirker ikke skriptenes kjørerekkefølge i forhold til systemene som er innebygd i Unity eller CVR. Unngå også å gjøre skript avhengige av rekkefølgen mellom komponenter i samme virtuelle maskin. Bruk `PostUpdate`, `PostLateUpdate` eller `PostFixedUpdate` når noe må kjøre etter alt annet (se [kjørerekkefølgen under Hendelser](events.md#execution-order)).

En `Animator`-komponent kan ikke animere felt på en `WasmBehaviour`-komponent, så bruk metodekall fra skriptet til å styre tilstanden.

`StartCoroutine` og asynkron kode kjører på den ene WASM-tråden uten å gi Unity kontrollen tilbake mellom asynkrone ventepunkter. Legg kode som skal kjøres med jevne mellomrom, i `Update` eller `FixedUpdate`.

## Kontroll før bygging [#before-you-build]

Sjekk at rotobjektet har en `CCKWasmProjectDescriptor`-komponent, og at alle typer du refererer til via `MonoScript`, arver fra `WasmBehaviour` og er deklarert med `partial`. Skriptet skal verken bruke utilgjengelige API-er som `Application`, `System.IO` og `System.Net` eller være avhengig av de sperrede Unity-hendelsene. Prop- og avatarskript skal heller ikke bruke API-er som er forbeholdt verdener. Se listen over [API-er som ikke er tilgjengelige](api/not-exposed.md).

Tilstand som skal følge med inn i spillet, må ligge i felt som enten følger standardreglene for serialisering eller er merket med `[WasmSerialized]`. Alle objekter av typen GameObject som du instansierer under kjøring, må allerede ligge i hovedscenen. De kan være inaktive. Kontroller at `WasmBehaviour`-komponenten ikke har felt av typen `ScriptableObject`.

## Kilde [#source]

| Kilde | Innhold |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Basisklassen for WASM-skript. Den arver fra `MonoBehaviour` og har tomme stubber for `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` og `OnConnectedToServer`. |
| Navnerommet `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Prosjektbeskrivelsens felt `enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines` og `externalProjectPath`. |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Unity bruker denne malen når du velger `Assets > Create > CVR Wasm Behavior (C#)`. |

## Relaterte sider [#related]

[Hendelser](events.md) viser alle hendelsene med signaturer. [Tillatelser](permissions.md) forklarer når et kall kan kaste `WasmAccessDeniedException`, og [Byggeprosessen](build-pipeline.md) beskriver hva CCK gjør når du trykker på byggeknappen.
