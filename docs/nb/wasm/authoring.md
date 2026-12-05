---
title: Skriv et WASM-skript
description: "Slik skriver du et WASM-skript for CVR fra bunnen av. Opprett C#-filen, la klassen arve fra WasmBehaviour, koble til hendelser og registrer skriptet i prosjektbeskrivelsen."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Et WASM-skript er en C#-klasse som arver fra `WasmBehaviour`. Opprett skriptet i et Unity-prosjekt med CCK Wasm-pakken (`Assets > Create > CVR Wasm Behavior (C#)`), og legg en `CCKWasmProjectDescriptor` på rotobjektet til avataren, rekvisitten eller verdenen. Legg så komponenten på et underobjekt, eller legg skriptet til i listen `includedScripts` i prosjektbeskrivelsen. Metoder som har samme navn som en verdi i enumene `UnityEvents` eller `GameEvents`, blir funnet automatisk og kalt når skriptet kjører.

## Før du begynner

Du trenger Unity-versjonen som passer til CVR CCK, og pakken `CVR.CCK.Wasm` må være importert i prosjektet. Første gang du bygger, trenger du også nettilgang. Byggeprosessen laster ned forhåndsversjonen av .NET 10 SDK, WASI SDK 25 og CCKs WASM-modul 0.0.86 til `ChilloutVR/CVRBuildTools/` i den lokale mappen for programdata (`%LOCALAPPDATA%` på Windows).

## Opprett en skriptklasse

Velg Assets > Create > CVR Wasm Behavior (C#) i Unity. Den nye filen får innholdet i denne malen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klassen må arve fra `WasmBehaviour`, direkte eller via en annen klasse. Hvis du vil legge instanser av klassen på GameObjects, må klassen være konkret. `WasmBuildProcessor` hopper over abstrakte typer i listen i prosjektbeskrivelsen.

Behold nøkkelordet `partial`. Både klassen som arver fra `WasmBehaviour`, og egne klasser som du merker med `[WasmSerialized]`, må deklareres som partielle. Byggeprosessen genererer den andre delen av klassen for å koble den til serialiseringen. En `WasmBehaviour`-klasse uten `partial` kompilerer fortsatt, men blir ikke serialisert riktig. Derfor er feilen lett å overse.

Du kan bruke et navnerom som gjelder hele filen, og du kan ha én toppnivåtype per fil. Byggeprosessen i CCK kompilerer bare filene den finner via de innsamlede filbanene. En hel Unity-`asmdef` blir ikke automatisk med.

## Koble til hendelser

Byggeprosessoren finner hendelser ut fra metodenavnet. Gi en offentlig eller privat metode samme navn som en verdi i en av de to enumene, så blir metoden kalt automatisk.

### Unity-hendelser (utvalg)

Her er de vanligste hendelsene. Du finner hele listen under [Hendelser](./events.md).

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

### Spillhendelser

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` utløses bare når instansen får en ny eier, og `Networking.GetInstanceOwner()` returnerer ingen faktisk spiller i gjeldende spillbygg. Dermed kan skriptet ikke bruke noen av dem til å slå opp den nåværende eieren. Hvis du vil la én spiller styre den delte tilstanden, kan du velge spilleren med lavest nettverks-ID som beskrevet under [Nettverk](networking.md#authority-patterns).

### Unity-hendelser som er sperret

`WasmBehaviour` har stubber for `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)`. Derfor kjøres disse aldri, selv om du definerer dem. Stubbene ligger i blokken `#if !CVR_SCRIPTING_ENVIRONMENT` i `WasmScripting.WasmBehaviour`.

## Serialiser tilstand

Offentlige felt serialiseres som standard. Med attributtene i `WasmScripting` kan du overstyre dette for hvert felt.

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

Uten attributt serialiseres primitive C#-typer (`int`, `bool`, `string`, `float`, ...), referanser til `UnityEngine.Object`, tabeller, `IList<T>` og `IDictionary<K,V>` som standard (kilde `WasmScripting.allow`). Du finner alle reglene under [Serialisering](serialization.md).

## Knytt skriptet til innholdsroten

Rotobjektet til avataren, rekvisitten eller verdenen må ha en `CCKWasmProjectDescriptor`. Legg den til i Inspector med `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Tabellen viser feltene i `WasmScripting.CCKWasmProjectDescriptor`.

| Felt | Formål |
| --- | --- |
| `enableDebugging` | Bygger med konfigurasjonen `Debug` (tar lengre tid og inkluderer feilsøkingssymboler). Slås også om automatisk i Play Mode. |
| `enableReflection` | Utelater `<IlcDisableReflection>true</IlcDisableReflection>` fra den genererte csproj-filen. Aktiverer refleksjon ved kjøring, men gjør `.wasm`-filen mye større. |
| `includedScripts[]` | C#-skript som kompileres inn i modulen selv om hierarkiet ikke har en komponent som bruker dem. Hver oppføring har `isActive` og en `MonoScript`-referanse. |
| `projectDefines[]` | Egne betingede kompileringssymboler (`isActive` og `define`). Navnene justeres automatisk til gyldige identifikatorer. |
| `externalProjectPath` | Filbane til din egen `.csproj`. Hvis du fyller ut feltet, kjører byggeprosessen `dotnet publish` direkte på filen, hopper over generering av en csproj-fil og bruker resultatet som modul. |

Byggeprosessen finner skript på to måter. Vanligvis legger du komponenten som arver fra `WasmBehaviour`, på et GameObject under rotobjektet, siden byggeprosessoren går gjennom hele hierarkiet. Du kan også legge `MonoScript` i `includedScripts`. Det passer for hjelpetyper eller tilbakekall du utløser dynamisk, uten at du legger til en komponent for dem.

## Betingede kompileringssymboler

Den genererte csproj-filen definerer alltid nøyaktig ett av symbolene `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_WORLD`, avhengig av hvilken innholdstype du bygger. Den tar også med eventuelle egne symboler fra `projectDefines`.

Kontekstsymbolet har fått mer å si. Fra CCK 4.0.2 Preview.3 bruker verdensmoduler verdenslenkeren, mens rekvisitt- og avatarmoduler bruker rekvisittlenkeren. Rekvisittlenkeren mangler objektoppretting, globale innstillinger for gjengivelse og fysikk, `Input`, GPU-beregninger, `World`, `WorldSettings`, `WorldPermissions` og `FileStorage`. Slike kall kompilerer i en rekvisitt eller avatar, men gjør ingenting ved kjøring. Legg derfor kode som bare skal kjøre i verdener, bak `#if CVR_SCRIPTING_CONTEXT_WORLD`. Se [avsnittet om lenkeren under Tillatelser](permissions.md#layer-1-the-linker).

I skriptmiljøet er også `CVR_SCRIPTING_ENVIRONMENT` definert (`WasmScripting.WasmBehaviour` bruker det øverst i filen). Med dette symbolet kan du skille verktøykode for Unity-editoren fra kode som kompileres til WASM. Du kan for eksempel legge typer som bare brukes i editoren, bak `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Kall metoder i skriptet

Kall inne i skriptet er vanlige C#-metodekall. Byggeprosessoren håndterer kall til skriptkomponenten fra Unitys `UnityEvent`-system, for eksempel `Button.onClick`. Den skriver om lagrede kall slik at de går gjennom `TriggerScriptEvent(...)`. [Omkobling av Unity-hendelser](unity-events-rewiring.md) viser hvordan.

## Gjeldende begrensninger

Alle klasser som arver fra `WasmBehaviour`, og alle egne klasser med `[WasmSerialized]` må være `partial`. Det trenger koden som genererer serialiseringen.

CCK tar ikke med skript på prefab-ressurser utenfor hovedscenen i WASM-modulen. Legg objektene du trenger i hovedscenen, la dem være inaktive til du trenger dem, og instansier dem derfra. Du får også tillatelsesfeil hvis du går gjennom hierarkiet til en prefab utenfor scenen. Oppslaget av tilgangsområde merker innholdet i prefab-ressursen med `CVRScriptScopeContext.None`, som avvises i alle tilgangskontroller.

Avatarskript blir avvist i tilgangskontrollene i gjeldende klient. Et rotobjekt på en avatar får eierkonteksten `None`. Derfor kaster alle bindinger som kaller `CheckAccess`, et unntak for avatarskript. Se [avsnittet om skriptkontekst under Tillatelser](permissions.md#layer-2-the-script-context).

Felt av typen `ScriptableObject` støttes ikke. Bruk serialiserte felt på en `WasmBehaviour`-komponent til delte data.

`[DefaultExecutionOrder]` endrer ikke når skriptene dine kjører i forhold til de innebygde systemene i Unity eller CVR. Rekkefølgen mellom skriptkomponenter i samme virtuelle maskin er heller ikke noe du kan stole på. Når noe må kjøre etter alt annet, bruk `PostUpdate`, `PostLateUpdate` eller `PostFixedUpdate` (se [kjørerekkefølgen under Hendelser](events.md#execution-order)).

En `Animator` kan ikke animere felt på en `WasmBehaviour`. Styr tilstanden med metodekall fra skriptet.

`StartCoroutine` og asynkrone kall kjører på den eneste WASM-tråden og gir ikke kontrollen tilbake til Unity mellom ventepunktene. Gjør arbeid som skal gjentas, i `Update` eller `FixedUpdate`.

## Før du bygger

Sjekk at rotobjektet har en `CCKWasmProjectDescriptor`, og at alle refererte `MonoScript`-typer arver fra `WasmBehaviour` og er `partial`. Unngå utilgjengelige API-er som `Application`, `System.IO` og `System.Net`, og hold API-er som bare er for verdener, ute av rekvisitt- og avatarskript (se listen under [API-er som ikke er tilgjengelige](api/not-exposed.md)). Sjekk også at skriptet klarer seg uten Unity-hendelsene som er sperret.

Lagre tilstand som skal følge med inn i spillet, i felt som følger standardreglene for serialisering eller har `[WasmSerialized]`. Alle objekter av typen GameObject som du vil instansiere ved kjøring, må allerede ligge i hovedscenen. De kan være deaktivert. Sjekk også at `WasmBehaviour` ikke har `ScriptableObject`-felt.

## Kilde

| Kilde | Innhold |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Basisklassen av typen `MonoBehaviour` som WASM-skript arver fra. Den inneholder også de tomme stubbene for `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Navnerommet `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Feltene i prosjektbeskrivelsen (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Malen som brukes av `Assets > Create > CVR Wasm Behavior (C#)`. |

## Relatert

[Hendelser](events.md) har den fullstendige listen over hendelser med signaturer. [Tillatelser](permissions.md) forklarer hvorfor et kall kan kaste `WasmAccessDeniedException`, og [Byggeprosessen](build-pipeline.md) beskriver hva som skjer når du trykker på byggeknappen i CCK.
