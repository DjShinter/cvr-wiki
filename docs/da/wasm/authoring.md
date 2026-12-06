---
title: Udvikling af et WASM-script
description: "Oprettelse af et WASM-script til CVR fra bunden med en C#-klasse, der nedarver fra WasmBehaviour, hændelsesmetoder og registrering i projektbeskrivelsen."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Et WASM-script er en C#-klasse, der nedarver fra `WasmBehaviour`. Opret klassen i et Unity-projekt med CCK Wasm-pakken via `Assets > Create > CVR Wasm Behavior (C#)`, og tilføj en `CCKWasmProjectDescriptor` på rodobjektet for din avatar, prop eller verden. Når projektbeskrivelsen er på plads, kan du enten tilføje scriptet som komponent på et vilkårligt underobjekt eller føje det til projektbeskrivelsens liste `includedScripts`. CCK finder automatisk metoder med samme navn som en værdi i enumtyperne `UnityEvents` eller `GameEvents`, så de bliver kaldt under kørsel.

## Forudsætninger [#prerequisites]

Brug en Unity-version, der er kompatibel med CVR CCK, og importér pakken `CVR.CCK.Wasm` i dit projekt. Det første build kræver en internetforbindelse, fordi CCK henter preview-versionen af .NET 10 SDK, WASI SDK 25 og CCK's WASM-modul 0.0.86 til `ChilloutVR/CVRBuildTools/` i din lokale mappe til programdata (`%LOCALAPPDATA%` på Windows).

## Oprettelse af en scriptkomponent [#create-a-behaviour]

Vælg Assets > Create > CVR Wasm Behavior (C#) i Unity for at oprette en C#-fil ud fra denne skabelon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klassen skal nedarve fra `WasmBehaviour`, enten direkte eller via en anden klasse. Hvis du vil tilføje scriptet som komponent på et GameObject, skal klassen være konkret, da `WasmBuildProcessor` springer abstrakte typer i projektbeskrivelsens liste over.

Behold nøgleordet `partial` både på underklasser af `WasmBehaviour` og på de klasser, du markerer med `[WasmSerialized]`, så CCK under build kan generere resten af klassen og knytte den til serialiseringen. Fejlen kan være svær at opdage, fordi en `WasmBehaviour`-klasse uden `partial` stadig kan kompileres, selv om den ikke serialiseres korrekt.

Både filafgrænsede navnerum og en enkelt type på øverste niveau pr. fil er understøttet. CCK kompilerer kun de filer, buildprocessoren finder, selv hvis de indgår i en større Unity-`asmdef`.

## Hændelsesmetoder [#hook-events]

Buildprocessoren bruger metodernes navne til at knytte dem til hændelser. Giv en offentlig eller privat metode navn efter en værdi i en af de to enumtyper, så bliver metoden kaldt automatisk.

### Udvalgte Unity-hændelser [#unity-events-subset]

De mest almindelige Unity-hændelser er vist her, og den fulde liste står under [Hændelser](./events.md).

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

### Spilhændelser [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` udløses kun ved ejerskifte, og `Networking.GetInstanceOwner()` returnerer ingen spiller i det aktuelle klientbuild. Scriptet kan derfor ikke bruge nogen af dem til at fastslå, hvem der ejer instansen. Skal én spiller styre den fælles tilstand, så brug fremgangsmåden med det laveste netværks-id fra [Netværk](networking.md#authority-patterns).

### Ikke-understøttede Unity-hændelser [#disallowed-unity-events]

`WasmBehaviour` har tomme stubbe for `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)`. Metoderne bliver derfor aldrig kørt, selv hvis du definerer dem. Stubbene ligger i blokken `#if !CVR_SCRIPTING_ENVIRONMENT` i `WasmScripting.WasmBehaviour`.

## Serialisering af tilstand [#serialize-state]

CCK serialiserer som standard offentlige felter, men med attributterne i `WasmScripting` kan du ændre det for hvert felt.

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

Uden en attribut serialiserer CCK som standard C#'s primitive typer (`int`, `bool`, `string`, `float` osv.), referencer til `UnityEngine.Object`, arrays, `IList<T>` og `IDictionary<K,V>` (jf. `WasmScripting.allow`). De fulde regler står under [Serialisering](serialization.md).

## Projektbeskrivelsen på indholdets rodobjekt [#attach-to-a-content-root]

På rodobjektet for din avatar, prop eller verden skal der sidde en `CCKWasmProjectDescriptor`. Tilføj komponenten i Inspector via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Tabellen viser felterne i `WasmScripting.CCKWasmProjectDescriptor`.

| Felt | Formål |
| --- | --- |
| `enableDebugging` | Bruger buildkonfigurationen `Debug`, som er langsommere og medtager fejlfindingssymboler. Feltet slås desuden automatisk til og fra i Play Mode. |
| `enableReflection` | Udelader `<IlcDisableReflection>true</IlcDisableReflection>` fra den genererede csproj-fil, så refleksion virker under kørsel. Det gør `.wasm`-filen væsentligt større. |
| `includedScripts[]` | C#-scripts, som CCK kompilerer ind i modulet, selv om der ikke er en komponent i hierarkiet, der bruger dem. Hver post indeholder `isActive` og en reference til `MonoScript`. |
| `projectDefines[]` | Brugerdefinerede præprocessorsymboler (`isActive` og `define`). CCK tilpasser automatisk navnene til gyldige identifikatorer. |
| `externalProjectPath` | Sti til din egen `.csproj`-fil. Når feltet er udfyldt, springer CCK genereringen af en csproj-fil over, kører `dotnet publish` direkte på den angivne fil og bruger resultatet som modul. |

CCK kan finde et script på to måder. Det sædvanlige er at tilføje underklassen af `WasmBehaviour` som komponent på et GameObject under rodobjektet, hvor buildprocessoren finder den, når den gennemgår hierarkiet. Du kan også føje scriptets `MonoScript` til `includedScripts`. Brug den mulighed til hjælpetyper eller til scripts med callbacks, som du kalder dynamisk uden at tilføje scriptet som komponent.

## Præprocessorsymboler [#compile-defines]

Den genererede csproj-fil definerer altid præcis ét af de tre symboler `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` og `CVR_SCRIPTING_CONTEXT_WORLD` alt efter indholdstypen i buildet. Filen definerer også eventuelle brugerdefinerede symboler fra `projectDefines`.

Kontekstsymbolet har fået større betydning siden CCK 4.0.2 Preview.3, hvor verdensmoduler begyndte at bruge verdenslinkeren, mens moduler til props og avatarer bruger proplinkeren. Proplinkeren giver ikke adgang til oprettelse af objekter, globale indstillinger for rendering og fysik, `Input`, GPU-beregninger, `World`, `WorldSettings`, `WorldPermissions` eller `FileStorage`. Kald til de API'er kan godt kompileres til en prop eller avatar, men de har ingen virkning under kørsel, så læg kode, der er forbeholdt verdener, bag `#if CVR_SCRIPTING_CONTEXT_WORLD`. Forskellen er beskrevet i [afsnittet om linkeren under Tilladelser](permissions.md#layer-1-the-linker).

I scriptmiljøet er symbolet `CVR_SCRIPTING_ENVIRONMENT` også defineret (`WasmScripting.WasmBehaviour` bruger det øverst i filen). Med symbolet kan værktøjer til Unity-editoren holdes adskilt fra den kode, der kompileres til WASM, f.eks. ved at placere typer, der kun bruges i editoren, bag `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Kald fra scripts og Unity-hændelser [#invoke-and-call]

Kald i scriptet er almindelige C#-metodekald. Kald fra Unitys `UnityEvent`-system, f.eks. via `Button.onClick`, kræver ingen særskilt håndtering i scriptkomponenten. Buildprocessoren omskriver kaldene til de faste hændelseslyttere, så de går gennem `TriggerScriptEvent(...)`. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md).

## Begrænsninger i den aktuelle version [#current-limitations]

Serialiseringsgeneratoren kræver som beskrevet ovenfor, at alle underklasser af `WasmBehaviour` og alle brugerdefinerede klasser markeret med `[WasmSerialized]` er `partial`.

CCK kan ikke medtage scripts fra prefabs uden for hovedscenen i WASM-modulet. Placér de nødvendige objekter i hovedscenen, lad dem være inaktive, indtil de skal bruges, og instansiér dem derfra. Forsøg på at gennemgå hierarkiet i prefabs uden for scenen giver også adgangsfejl, fordi spillet tildeler indholdet adgangsområdet `CVRScriptScopeContext.None`, som alle adgangskontroller afviser.

I den aktuelle klient afvises avatarscripts ved adgangskontrollen, fordi avatarens rodobjekt får ejerkonteksten `None`. Derfor kaster enhver binding, der kalder `CheckAccess`, en undtagelse for avatarscripts. Baggrunden er beskrevet i [afsnittet om scriptkontekst under Tilladelser](permissions.md#layer-2-the-script-context).

Felter af typen `ScriptableObject` understøttes ikke, så gem fælles data i serialiserede felter på en `WasmBehaviour`-komponent.

`[DefaultExecutionOrder]` ændrer ikke scriptenes kørselsrækkefølge i forhold til de indbyggede systemer i Unity eller CVR. Regn heller ikke med en bestemt rækkefølge mellem scriptkomponenter i samme VM. Brug `PostUpdate`, `PostLateUpdate` eller `PostFixedUpdate`, hvis noget skal køre efter alt det øvrige (se [Kørselsrækkefølge under Hændelser](events.md#execution-order)).

En `Animator` kan ikke animere felter på en `WasmBehaviour`, så styr tilstanden med metodekald fra scriptet.

`StartCoroutine` og asynkron kode kører på WASM's ene tråd uden at give Unity styringen tilbage mellem await-udtryk. Brug `Update` eller `FixedUpdate` til opgaver, der skal køre jævnligt.

## Kontrol før build [#before-you-build]

Kontrollér, at rodobjektet har en `CCKWasmProjectDescriptor`, og at alle typer, der refereres til med `MonoScript`, nedarver fra `WasmBehaviour` og er `partial`. Undgå API'er, der ikke er tilgængelige, f.eks. `Application`, `System.IO` og `System.Net`. Undgå også API'er, der er forbeholdt verdener, hvis scriptet skal bruges på en prop eller avatar (se [API'er uden bindinger](api/not-exposed.md)). Scriptet må heller ikke være afhængigt af de Unity-hændelser, der er angivet som ikke-understøttede ovenfor.

Gem den tilstand, der skal med ind i spillet, i felter, som enten følger standardreglerne for serialisering eller er markeret med `[WasmSerialized]`. Alle GameObjects, som scriptet instansierer under kørsel, skal allerede ligge i hovedscenen, hvor de gerne må være inaktive. En `WasmBehaviour` må ikke have felter af typen `ScriptableObject`.

## Kilde [#source]

| Kilde | Indhold |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Den `MonoBehaviour`-basisklasse, som WASM-scripts nedarver fra, med tomme stubbe for `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` og `OnConnectedToServer`. |
| Navnerummet `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Projektbeskrivelsens felter (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines` og `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Skabelon til `Assets > Create > CVR Wasm Behavior (C#)`. |

## Relaterede sider [#related]

[Hændelser](events.md) viser hele kataloget med signaturer, og [Tilladelser](permissions.md) forklarer, hvorfor et kald kan udløse `WasmAccessDeniedException`. [Buildforløbet](build-pipeline.md) gennemgår, hvad der sker, når du starter et build med CCK's buildknap.
