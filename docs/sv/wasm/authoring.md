---
title: Arbeta med skript
description: "Så skriver du ett WASM-skript för CVR från grunden, från C#-filen och klassen som ärver WasmBehaviour till händelserna och registreringen i projektbeskrivaren."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Ett WASM-skript är en C#-klass som ärver från `WasmBehaviour`. Skapa skriptet i ett Unity-projekt med CCK Wasm-paketet (`Assets > Create > CVR Wasm Behavior (C#)`) och lägg till en `CCKWasmProjectDescriptor` på rotobjektet för avataren, propen eller världen. Lägg sedan komponenten på ett barnobjekt eller lägg till skriptet i projektbeskrivarens lista `includedScripts`. Metoder med namn som motsvarar ett värde i uppräkningstyperna `UnityEvents` eller `GameEvents` identifieras automatiskt och anropas vid körtid.

## Förutsättningar

Använd den Unity-version som CVR CCK kräver och importera paketet `CVR.CCK.Wasm` i projektet. Första gången du bygger behöver du också en internetanslutning. Byggprocessen laddar då ner förhandsversionen av .NET 10 SDK, WASI SDK 25 och CCK:s WASM-modul 0.0.86 till `ChilloutVR/CVRBuildTools/` i mappen för lokala programdata (`%LOCALAPPDATA%` i Windows).

## Skapa en skriptkomponent

Välj Assets > Create > CVR Wasm Behavior (C#) i Unity. Den nya filen skapas från den här mallen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klassen måste ärva från `WasmBehaviour`, direkt eller via en annan klass. Om du vill lägga till instanser av klassen på spelobjekt måste den vara konkret. `WasmBuildProcessor` hoppar över abstrakta typer i projektbeskrivarens lista.

Behåll nyckelordet `partial`. Både klassen som ärver `WasmBehaviour` och egna klasser som du märker med `[WasmSerialized]` måste vara partiella. Byggprocessen genererar resten av klassen för att koppla den till serialiseraren. Det är lätt att missa eftersom en `WasmBehaviour`-klass utan `partial` fortfarande kompileras, trots att serialiseringen blir fel.

Du kan använda en filomfattande namnrymd och ha en enda typ på toppnivå per fil. CCK:s byggprocess kompilerar bara de filer den samlar in, även om filerna ingår i en större Unity-`asmdef`.

## Hantera händelser

Byggprocessorn hittar händelsehanterare utifrån metodnamnet. Ge en publik eller privat metod samma namn som ett värde i någon av de två uppräkningstyperna så anropas den automatiskt.

### Vanliga Unity-händelser

Hela listan finns på sidan [Händelser](./events.md).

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

### Spelhändelser

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` utlöses bara när ägaren byts ut. I det aktuella spelbygget returnerar `Networking.GetInstanceOwner()` ingen riktig spelare. Skriptet kan därför inte ta reda på vem ägaren är med någon av dem. Om du vill låta en spelare styra delat tillstånd, använd mönstret med lägsta nätverks-ID från [Nätverk](networking.md#authority-patterns).

### Unity-händelser som inte körs

`WasmBehaviour` innehåller stubbar för `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` och `OnApplicationPause(bool)`. De körs aldrig, även om du definierar dem. Stubbarna finns i blocket `#if !CVR_SCRIPTING_ENVIRONMENT` i `WasmScripting.WasmBehaviour`.

## Serialisera tillstånd

Publika fält serialiseras som standard. Med attributen i `WasmScripting` kan du styra vilka fält som serialiseras.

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

Utan attribut serialiseras primitiva C#-typer (`int`, `bool`, `string`, `float`, ...), referenser till `UnityEngine.Object`, arrayer, `IList<T>` och `IDictionary<K,V>` som standard enligt `WasmScripting.allow`. Du hittar alla regler i [Serialisering](serialization.md).

## Koppla skriptet till innehållets rotobjekt

Rotobjektet för avataren, propen eller världen måste ha en `CCKWasmProjectDescriptor`. Lägg till den i Inspector via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Fälten i `WasmScripting.CCKWasmProjectDescriptor` beskrivs i tabellen.

| Fält | Syfte |
| --- | --- |
| `enableDebugging` | Bygger med konfigurationen `Debug`, som är långsammare och inkluderar felsökningssymboler. Växlas också automatiskt i Play Mode. |
| `enableReflection` | Utelämnar `<IlcDisableReflection>true</IlcDisableReflection>` ur den genererade csproj-filen. Det aktiverar reflektion vid körtid och gör filen `.wasm` mycket större. |
| `includedScripts[]` | C#-skript som kompileras in i modulen även om ingen komponent i hierarkin använder dem. Varje post har `isActive` och en `MonoScript`-referens. |
| `projectDefines[]` | Egna preprocessorsymboler (`isActive` och `define`). Namnen justeras automatiskt så att de blir giltiga identifierare. |
| `externalProjectPath` | Sökväg till din egen `.csproj`. Om du anger en sökväg hoppar byggprocessen över genereringen av csproj-filen, kör `dotnet publish` direkt på din fil och använder resultatet som modul. |

Byggprocessen hittar skript på två sätt. Vanligtvis lägger du klassen som ärver `WasmBehaviour` på ett spelobjekt i rotobjektets hierarki, som byggprocessorn söker igenom. Du kan också lägga till `MonoScript` i `includedScripts`. Det passar för hjälptyper och återanrop som du gör dynamiskt utan att lägga till dem som komponenter.

## Preprocessorsymboler vid kompilering

Den genererade csproj-filen definierar alltid exakt en av `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` och `CVR_SCRIPTING_CONTEXT_WORLD`, beroende på vilken typ av innehåll du bygger. Dessutom definieras egna symboler från `projectDefines`.

Kontextsymbolen har fått större betydelse. Sedan CCK 4.0.2 Preview.3 länkas världsmoduler mot världslänkaren, medan prop- och avatarmoduler länkas mot prop-länkaren. Prop-länkaren saknar funktioner för att skapa objekt, ändra globala renderings- och fysikinställningar, använda `Input` eller göra GPU-beräkningar. Den saknar också `World`, `WorldSettings`, `WorldPermissions` och `FileStorage`. Sådana anrop går att kompilera från propskript och avatarskript men får ingen effekt vid körtid. Lägg därför kod som bara fungerar i världar bakom `#if CVR_SCRIPTING_CONTEXT_WORLD`. Se [avsnittet om länkare i Behörigheter](permissions.md#layer-1-the-linker) för hur uppdelningen fungerar.

I skriptmiljön är även `CVR_SCRIPTING_ENVIRONMENT` definierad (`WasmScripting.WasmBehaviour` använder symbolen längst upp i filen). Med den kan du skilja verktyg för Unity-redigeraren från kod som kompileras för WASM. Lägg till exempel typer som bara hör till redigeraren bakom `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Anropa metoder

Anrop inom ditt skript är vanliga C#-metodanrop. Byggprocessorn hanterar anrop som kommer från Unitys `UnityEvent`-system (till exempel `Button.onClick`) till din skriptkomponent. Den skriver om beständiga anrop så att de går via `TriggerScriptEvent(...)`. Se [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Aktuella begränsningar

Varje klass som ärver `WasmBehaviour` och varje egen klass med `[WasmSerialized]` måste vara `partial` för att byggprocessen ska kunna generera serialiseringskoden.

På grund av en begränsning i CCK kommer skript på prefabs utanför huvudscenen inte med i WASM-modulen. Lägg de objekt du behöver i huvudscenen, låt dem vara inaktiva tills de behövs och instansiera dem därifrån. Om du går igenom hierarkin i en prefab utanför scenen kastas också behörighetsundantag. Systemet ger prefabens innehåll åtkomstomfånget `CVRScriptScopeContext.None`, som alla åtkomstkontroller avvisar.

Avatarskript klarar inte åtkomstkontrollerna i den aktuella klienten. En avatarrot får ägarkontexten `None`, så alla bindningar som anropar `CheckAccess` kastar ett undantag för avatarer. Läs mer i [avsnittet om skriptkontext i Behörigheter](permissions.md#layer-2-the-script-context).

Fält av typen `ScriptableObject` stöds inte. Spara delade data i serialiserade fält på en `WasmBehaviour`-komponent.

`[DefaultExecutionOrder]` påverkar inte när dina skript körs i förhållande till de inbyggda systemen i Unity eller CVR. Undvik också att förlita dig på ordningen mellan skriptkomponenter i samma virtuella maskin. När något behöver köras efter allt annat använder du `PostUpdate`, `PostLateUpdate` eller `PostFixedUpdate` (se [körordning i Händelser](events.md#execution-order)).

En `Animator` kan inte animera fält på en `WasmBehaviour`, så styr tillståndet genom att anropa metoder från skriptet.

`StartCoroutine` och asynkrona anrop körs på den enda WASM-tråden och lämnar inte tillbaka kontrollen till Unity mellan väntestegen. Lägg återkommande arbete i `Update` eller `FixedUpdate`.

## Innan du bygger

Kontrollera att rotobjektet har en `CCKWasmProjectDescriptor` och att varje refererad `MonoScript`-typ ärver `WasmBehaviour` och är `partial`. Undvik API:er som saknas, till exempel `Application`, `System.IO` och `System.Net`. Använd API:er som bara fungerar i världar enbart i världsskript (se [API:er som saknas](api/not-exposed.md)) och undvik Unity-händelserna som listas ovan.

Tillstånd som ska följa med när spelet startar måste ligga i fält som följer standardreglerna för serialisering eller har attributet `[WasmSerialized]`. Alla spelobjekt som du instansierar vid körtid måste redan finnas i huvudscenen. De får vara inaktiverade. Kontrollera också att `WasmBehaviour` saknar fält av typen `ScriptableObject`.

## Källa

| Källa | Innehåll |
| --- | --- |
| `WasmScripting.WasmBehaviour` | Basklassen av typen `MonoBehaviour` som WASM-skript ärver från. Den innehåller även de tomma stubbarna för `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` och `OnConnectedToServer`. |
| Namnrymden `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`) och `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Projektbeskrivarens fält (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Mallen som används av `Assets > Create > CVR Wasm Behavior (C#)`. |

## Relaterat

[Händelser](events.md) listar alla händelser med signaturer. [Behörigheter](permissions.md) förklarar varför ett anrop kan kasta `WasmAccessDeniedException`. [Byggprocessen](build-pipeline.md) beskriver vad som händer när du trycker på byggknappen i CCK.
