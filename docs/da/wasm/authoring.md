---
title: Skriv et WASM-script
description: "Skriv et WASM-script til CVR fra bunden. Opret C#-filen, nedarv fra WasmBehaviour, tilknyt hændelser, og registrer scriptet i projektbeskrivelsen."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Et WASM-script er en C#-klasse, der nedarver fra `WasmBehaviour`. Opret scriptet i et Unity-projekt med CCK Wasm-pakken via `Assets > Create > CVR Wasm Behavior (C#)`. Tilføj en `CCKWasmProjectDescriptor` på rodobjektet for din avatar, prop eller verden. Tilføj derefter scriptet som komponent på et underobjekt, eller føj det til projektbeskrivelsens liste `includedScripts`. Metoder med samme navn som en værdi i enumtyperne `UnityEvents` eller `GameEvents` registreres automatisk og kaldes under kørsel.

## Forudsætninger

Brug den Unity-version, der passer til CVR CCK, og importer pakken `CVR.CCK.Wasm` i dit projekt. Første gang du bygger, skal du også have en internetforbindelse. CCK henter preview-versionen af .NET 10 SDK, WASI SDK 25 og CCK's WASM-modul 0.0.86 til `ChilloutVR/CVRBuildTools/` i din lokale mappe til programdata (`%LOCALAPPDATA%` på Windows).

## Opret en scriptkomponent

Vælg Assets > Create > CVR Wasm Behavior (C#) i Unity. Unity opretter filen ud fra denne skabelon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klassen skal nedarve fra `WasmBehaviour`, enten direkte eller gennem en anden klasse. Hvis du vil tilføje instanser på GameObjects, skal klassen være konkret. `WasmBuildProcessor` springer abstrakte typer på listen i projektbeskrivelsen over.

Behold nøgleordet `partial`. Det gælder både underklasser af `WasmBehaviour` og dine egne klasser med attributten `[WasmSerialized]`. CCK genererer den anden del af klassen under build, så den kan bruges af serialiseringen. En `WasmBehaviour`-klasse uden `partial` kan stadig kompileres, men den serialiseres ikke korrekt. Derfor er fejlen nem at overse.

Du kan bruge et filafgrænset navnerum, og en enkelt type på øverste niveau pr. fil. CCK kompilerer kun de filer, den har samlet, selv hvis de indgår i en større Unity-`asmdef`.

## Tilknyt hændelser

Buildprocessoren finder hændelser ud fra metodernes navne. Giv en offentlig eller privat metode samme navn som en værdi i en af de to enumtyper, så bliver den kaldt automatisk.

### Udvalgte Unity-hændelser

Her er de mest almindelige. Du finder hele listen under [Hændelser](./events.md).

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

### Spilhændelser

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` udløses først, når ejeren skifter, og `Networking.GetInstanceOwner()` returnerer ingen rigtig spiller i det aktuelle spilbuild. Ingen af delene fortæller derfor scriptet, hvem ejeren er. Hvis én spiller skal styre den fælles tilstand, så brug mønstret med det laveste netværks-id fra [Netværk](networking.md#authority-patterns).

### Unity-hændelser, der ikke understøttes

`WasmBehaviour` erstatter `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` med tomme stubs. Hændelserne kører derfor aldrig, selv hvis du definerer dem. Stubbene ligger i blokken `#if !CVR_SCRIPTING_ENVIRONMENT` i `WasmScripting.WasmBehaviour`.

## Serialiser tilstand

Offentlige felter serialiseres som standard. Du kan ændre det for hvert felt med attributterne i `WasmScripting`.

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

Uden en attribut serialiseres C#'s simple typer (`int`, `bool`, `string`, `float` osv.), referencer til `UnityEngine.Object`, arrays, `IList<T>` og `IDictionary<K,V>` som standard (kilde `WasmScripting.allow`). Se alle reglerne under [Serialisering](serialization.md).

## Tilføj komponenten på indholdets rodobjekt

Rodobjektet for din avatar, prop eller verden skal have en `CCKWasmProjectDescriptor`. Tilføj den i Inspector via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Felterne i `WasmScripting.CCKWasmProjectDescriptor` er beskrevet her.

| Felt | Formål |
| --- | --- |
| `enableDebugging` | Bygger med konfigurationen `Debug`, som er langsommere og inkluderer fejlfindingssymboler. Feltet slås også til og fra automatisk i Play Mode. |
| `enableReflection` | Udelader `<IlcDisableReflection>true</IlcDisableReflection>` fra den genererede csproj-fil, så refleksion virker under kørsel. Det giver en væsentligt større `.wasm`-fil. |
| `includedScripts[]` | C#-scripts, der kompileres ind i modulet, selv hvis hierarkiet ikke har en komponent, der bruger dem. Hver post har `isActive` og en `MonoScript`-reference. |
| `projectDefines[]` | Dine egne præprocessorsymboler (`isActive` og `define`). CCK tilpasser automatisk navnene, så de er gyldige identifikatorer. |
| `externalProjectPath` | Sti til din egen `.csproj`-fil. Hvis du udfylder feltet, kører CCK `dotnet publish` direkte på filen, springer genereringen af en csproj-fil over og bruger resultatet som modul. |

CCK finder scriptet på to måder. Normalt tilføjer du din underklasse af `WasmBehaviour` som komponent på et GameObject under rodobjektet, så CCK finder den, når den gennemgår hierarkiet. Du kan også føje scriptets `MonoScript` til `includedScripts`. Brug den mulighed til hjælpetyper eller tilbagekald, du udløser dynamisk og aldrig tilføjer som komponenter.

## Symboler ved kompilering

Den genererede csproj-fil definerer altid præcis ét af symbolerne `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` eller `CVR_SCRIPTING_CONTEXT_WORLD` ud fra den indholdstype, du bygger. Den definerer også eventuelle symboler fra `projectDefines`.

Kontekstsymbolet er vigtigere end før. Siden CCK 4.0.2 Preview.3 linkes verdensmoduler med linkeren til verdener, mens prop- og avatarmoduler linkes med linkeren til props. Den udelader oprettelse af objekter, globale indstillinger for rendering og fysik, `Input`, GPU-beregninger, `World`, `WorldSettings`, `WorldPermissions` og `FileStorage`. Kald til de funktioner kan kompileres i en prop eller avatar, men de har ingen virkning under kørsel. Læg derfor kode, der kun er til verdener, bag `#if CVR_SCRIPTING_CONTEXT_WORLD`. Se [afsnittet om linkeren under Tilladelser](permissions.md#layer-1-the-linker).

I scriptmiljøet er `CVR_SCRIPTING_ENVIRONMENT` også defineret (`WasmScripting.WasmBehaviour` bruger det øverst i filen). Med det kan du adskille værktøjer til Unity-editoren fra kode, der kompileres til WASM. Læg f.eks. typer, der kun bruges i editoren, bag `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Kald fra scripts og Unity-hændelser

Brug almindelige C#-metodekald inde i dit script. CCK håndterer kald fra Unitys `UnityEvent`-system til din scriptkomponent, f.eks. `Button.onClick`. Under build omskriver CCK kaldene til de faste hændelseslyttere, så de går gennem `TriggerScriptEvent(...)`. Se [Omlægning af UnityEvents](unity-events-rewiring.md).

## Nuværende begrænsninger

Alle underklasser af `WasmBehaviour` og dine egne klasser med attributten `[WasmSerialized]` skal være `partial`, så generatoren kan tilføje serialiseringskoden.

CCK medtager kun scripts på prefabs, hvis de er i hovedscenen. Placér de objekter, du skal bruge, i hovedscenen, lad dem være inaktive, indtil du skal bruge dem, og instansiér dem derfra. Hvis du gennemgår hierarkiet i en prefab uden for scenen, får du også tilladelsesfejl. Spillet giver indholdet adgangsområdet `CVRScriptScopeContext.None`, som alle adgangskontroller afviser.

I den aktuelle klient kommer avatarscripts ikke igennem adgangskontrollen. En avatars rodobjekt får ejerkonteksten `None`, så alle bindinger, der kalder `CheckAccess`, kaster en undtagelse for avatarscripts. Se [afsnittet om scriptkontekst under Tilladelser](permissions.md#layer-2-the-script-context).

Felter af typen `ScriptableObject` understøttes ikke. Læg fælles data i serialiserede felter på en `WasmBehaviour`-komponent.

`[DefaultExecutionOrder]` ændrer ikke, hvornår dine scripts kører i forhold til de indbyggede systemer i Unity eller CVR. Regn heller ikke med en bestemt rækkefølge mellem scriptkomponenter i samme VM. Brug `PostUpdate`, `PostLateUpdate` eller `PostFixedUpdate`, hvis noget skal køre til sidst (se [Kørselsrækkefølge under Hændelser](events.md#execution-order)).

En `Animator` kan ikke animere felter på en `WasmBehaviour`. Styr tilstanden med metodekald fra scriptet.

`StartCoroutine` og asynkron kode kører på den ene WASM-tråd og giver ikke styringen tilbage til Unity mellem await-udtryk. Læg arbejde, der skal gentages, i `Update` eller `FixedUpdate`.

## Inden du bygger

Kontrollér, at rodobjektet har en `CCKWasmProjectDescriptor`, og at hver type, du refererer til med `MonoScript`, nedarver fra `WasmBehaviour` og er `partial`. Undgå utilgængelige API'er som `Application`, `System.IO` og `System.Net` samt API'er, der kun virker i verdener, hvis du skriver til en prop eller avatar (se [API'er uden bindinger](api/not-exposed.md)). Brug kun de understøttede Unity-hændelser.

Gem den tilstand, der skal følge med ind i spillet, i felter, der følger standardreglerne for serialisering, eller som har attributten `[WasmSerialized]`. Alle GameObjects, du instansierer under kørsel, skal allerede være i hovedscenen. De må gerne være inaktive. Hold din `WasmBehaviour` fri for felter af typen `ScriptableObject`.

## Kilde

| Kilde | Indhold |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Basisklassen af typen `MonoBehaviour`, som WASM-scripts nedarver fra. Den indeholder også tomme stubs for `OnGUI` / `OnApplicationQuit` / `OnApplicationFocus` / `OnApplicationPause` / `OnServerInitialized` / `OnConnectedToServer`. |
| Navnerummet `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Felterne i projektbeskrivelsen (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Skabelonen, som `Assets > Create > CVR Wasm Behavior (C#)` bruger. |

## Se også

[Hændelser](events.md) viser alle hændelser med deres signaturer. [Tilladelser](permissions.md) forklarer, hvorfor et kald kan kaste `WasmAccessDeniedException`. [Buildforløb](build-pipeline.md) gennemgår, hvad der sker, når du bygger med CCK.
