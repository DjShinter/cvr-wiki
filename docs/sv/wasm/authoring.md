---
title: Skriptarbete i WASM
description: "Arbetsgången för ett nytt WASM-skript i CVR med en C#-klass som ärver från WasmBehaviour, händelsehanterare och registrering i projektbeskrivaren."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Ett WASM-skript skrivs som en C#-klass som ärver från `WasmBehaviour`. I ett Unity-projekt med CCK Wasm-paketet skapas skriptet via `Assets > Create > CVR Wasm Behavior (C#)`, och på avatarens, propens eller världens rotobjekt läggs komponenten `CCKWasmProjectDescriptor` till. Därefter läggs skriptkomponenten på ett valfritt barnobjekt eller så registreras skriptet i projektbeskrivarens lista `includedScripts`. Metoder som har samma namn som ett värde i uppräkningstypen `UnityEvents` eller `GameEvents` identifieras automatiskt och anropas vid körning.

## Förutsättningar [#prerequisites]

Projektet ska använda den Unity-version som CVR CCK kräver och ha paketet `CVR.CCK.Wasm` importerat. Första gången innehållet byggs krävs också en internetanslutning, eftersom byggprocessen då laddar ner förhandsversionen av .NET 10 SDK, WASI SDK 25 och version 0.0.86 av CCK:s WASM-modul till `ChilloutVR/CVRBuildTools/` i mappen för lokala programdata (`%LOCALAPPDATA%` i Windows).

## Skriptkomponentens klass [#create-a-behaviour]

Välj Assets > Create > CVR Wasm Behavior (C#) i Unity för att skapa en fil från följande mall.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Klassen måste ärva från `WasmBehaviour`, antingen direkt eller via en annan klass. För att kunna läggas till på ett GameObject måste den vara konkret, eftersom `WasmBuildProcessor` hoppar över abstrakta typer i projektbeskrivarens lista.

Behåll nyckelordet `partial` i klassen som ärver `WasmBehaviour` och i egna klasser med attributet `[WasmSerialized]`. Klasserna måste vara partiella för att byggprocessen ska kunna generera den del av varje klass som kopplar den till serialiseraren. Felet är lätt att förbise eftersom en `WasmBehaviour`-klass går att kompilera även utan `partial`, trots att den då inte serialiseras korrekt.

Det går bra att använda en filomfattande namnrymd och att ha en enda typ på toppnivå per fil. CCK kompilerar bara de filer som byggprocessen samlar in. Andra filer som omfattas av samma Unity-`asmdef` följer inte med automatiskt.

## Händelsehanterare [#hook-events]

Byggprocessorn känner igen händelsehanterare på metodnamnet. En publik eller privat metod som har samma namn som ett värde i någon av de två uppräkningstyperna anropas automatiskt.

### Vanliga Unity-händelser [#unity-events-subset]

Här är ett urval av de vanligaste Unity-händelserna. Den fullständiga listan finns under [Händelser](./events.md).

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

### Spelhändelser [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` utlöses bara när instansen byter ägare, och `Networking.GetInstanceOwner()` returnerar ingen faktisk spelare i den aktuella spelbuilden. Ingetdera ger alltså skriptet besked om vem som äger instansen. För att ge en spelare skrivrätt till gemensamt tillstånd används mönstret i [Nätverk](networking.md#authority-patterns), där spelaren med lägst nätverks-ID väljs.

### Unity-händelser utan stöd [#disallowed-unity-events]

`WasmBehaviour` har stubbar för `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` och `OnApplicationPause(bool)`, så metoderna körs aldrig, även om skriptet definierar dem. Stubbarna ligger i blocket `#if !CVR_SCRIPTING_ENVIRONMENT` i `WasmScripting.WasmBehaviour`.

## Serialisering av tillstånd [#serialize-state]

Publika fält serialiseras som standard, men attributen i `WasmScripting` gör det möjligt att ändra beteendet för enskilda fält.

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

För fält utan attribut serialiseras primitiva C#-typer (`int`, `bool`, `string`, `float`, ...), referenser till `UnityEngine.Object`, arrayer, `IList<T>` och `IDictionary<K,V>` som standard enligt `WasmScripting.allow`. De fullständiga reglerna finns under [Serialisering](serialization.md).

## Projektbeskrivaren på innehållets rotobjekt [#attach-to-a-content-root]

Avatarens, propens eller världens rotobjekt måste ha komponenten `CCKWasmProjectDescriptor`. Lägg till komponenten via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor` i Inspector. Tabellen visar fälten i `WasmScripting.CCKWasmProjectDescriptor`.

| Fält | Funktion |
| --- | --- |
| `enableDebugging` | Byggprocessen använder konfigurationen `Debug`, som ger en långsammare modul med felsökningssymboler. Inställningen växlas också automatiskt i Play Mode. |
| `enableReflection` | Byggprocessen utelämnar `<IlcDisableReflection>true</IlcDisableReflection>` ur den genererade csproj-filen så att modulen stöder reflektion vid körning. Filen med ändelsen `.wasm` blir då betydligt större. |
| `includedScripts[]` | Listade C#-skript kompileras in i modulen även om ingen komponent i hierarkin använder dem. Varje post innehåller `isActive` och en referens till `MonoScript`. |
| `projectDefines[]` | Egna preprocessorsymboler med fälten `isActive` och `define`. Byggprocessen anpassar namnen automatiskt till giltiga identifierare. |
| `externalProjectPath` | Sökväg till en egen projektfil med ändelsen `.csproj`. Om en sökväg anges kör byggprocessen `dotnet publish` direkt på den filen och använder resultatet som modul, utan att generera någon projektfil. |

Skript som ärver från `WasmBehaviour` läggs vanligen till som komponenter på valfria GameObject i rotobjektets hierarki, där byggprocessorn hittar dem. För hjälptyper eller återanrop som anropas dynamiskt och aldrig läggs till som komponenter kan i stället motsvarande `MonoScript` läggas till i `includedScripts`.

## Preprocessorsymboler vid kompilering [#compile-defines]

I den genererade csproj-filen definieras alltid exakt en av symbolerna `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` och `CVR_SCRIPTING_CONTEXT_WORLD`. Innehållstypen avgör vilken det blir, och eventuella egna symboler från `projectDefines` läggs till utöver den.

Kontextsymbolen har fått större betydelse sedan CCK 4.0.2 Preview.3, då världsmoduler började länkas mot världslänkaren och prop- och avatarmoduler mot proplänkaren. Proplänkaren saknar bindningar för att skapa objekt eller ändra globala renderings- och fysikinställningar, och ger heller ingen åtkomst till `Input`, GPU-beräkningar, `World`, `WorldSettings`, `WorldPermissions` eller `FileStorage`. Anrop till de bindningarna går att kompilera även för props och avatarer, men får ingen effekt vid körning. Lägg därför kod som bara fungerar i världar i ett villkorligt block med `#if CVR_SCRIPTING_CONTEXT_WORLD`. Uppdelningen beskrivs i [avsnittet om länkaren i Behörigheter](permissions.md#layer-1-the-linker).

I skriptmiljön är också `CVR_SCRIPTING_ENVIRONMENT` definierad, en symbol som `WasmScripting.WasmBehaviour` använder längst upp i filen. Den skiljer verktygskod för Unity-redigeraren från kod som kompileras för WASM. Till exempel kan typer som bara behövs i redigeraren ligga i ett block med `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Metodanrop [#invoke-and-call]

Inom ett skript används vanliga C#-metodanrop. För anrop från Unitys system för `UnityEvent` till en skriptkomponent, exempelvis från `Button.onClick`, skriver byggprocessorn om de beständiga anropen så att de går via `TriggerScriptEvent(...)`. Förloppet beskrivs i [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Aktuella begränsningar [#current-limitations]

Kodgeneratorn för serialisering kräver att alla underklasser till `WasmBehaviour` och alla egna klasser med attributet `[WasmSerialized]` deklareras som `partial`.

På grund av en begränsning i CCK kommer skript på prefabs utanför huvudscenen inte med när WASM-modulen byggs. Lägg de objekt som behövs i huvudscenen och låt dem vara inaktiva tills de ska instansieras därifrån. Om ett skript går igenom hierarkin i en prefab utanför scenen kastas dessutom behörighetsundantag, eftersom prefabens innehåll får åtkomstomfånget `CVRScriptScopeContext.None` och därmed avvisas i varje åtkomstkontroll.

I den aktuella klienten får avatarens rotobjekt ägarkontexten `None`. Avatarens skript underkänns därför i åtkomstkontrollerna, och varje bindning som anropar `CheckAccess` kastar ett undantag för avatarskript. Bakgrunden beskrivs i [avsnittet om skriptkontext i Behörigheter](permissions.md#layer-2-the-script-context).

Eftersom fält av typen `ScriptableObject` saknar stöd behöver gemensamma data sparas i serialiserade fält på en `WasmBehaviour`-komponent.

`[DefaultExecutionOrder]` påverkar inte när skripten körs i förhållande till Unitys eller CVR:s inbyggda system. Skripten bör heller inte förlita sig på någon viss körordning mellan komponenter i samma virtuella maskin. När kod behöver köras efter allt annat kan den läggas i `PostUpdate`, `PostLateUpdate` eller `PostFixedUpdate`, som beskrivs i [avsnittet om körordning i Händelser](events.md#execution-order).

Eftersom en `Animator` inte kan animera fält i en `WasmBehaviour` behöver skriptet styra tillståndet genom metodanrop.

Både `StartCoroutine` och asynkron kod körs på WASM-modulens enda tråd utan att lämna tillbaka kontrollen till Unity mellan asynkrona väntesteg. Lägg därför återkommande arbete i `Update` eller `FixedUpdate`.

## Byggförberedelser [#before-you-build]

Kontrollera att komponenten `CCKWasmProjectDescriptor` finns på rotobjektet och att varje typ som refereras via `MonoScript` ärver från `WasmBehaviour` och deklareras som `partial`. Skriptet bör undvika API:er som saknar stöd, exempelvis `Application`, `System.IO` och `System.Net`. För props och avatarer gäller det även API:er som bara fungerar i världar (se [API:er som saknas](api/not-exposed.md)). Skriptet bör heller inte förlita sig på de Unity-händelser som saknar stöd enligt avsnittet ovan.

Tillstånd som ska följa med in i spelet måste sparas i fält som serialiseras enligt standardreglerna eller har attributet `[WasmSerialized]`. De GameObject som ska instansieras vid körning måste redan finnas i huvudscenen, där de kan ligga inaktiva tills de behövs. Skriptkomponenten `WasmBehaviour` får inte heller innehålla fält av typen `ScriptableObject`.

## Källa [#source]

| Källa | Innehåll |
| --- | --- |
| `WasmScripting.WasmBehaviour` | WASM-skriptens basklass, som i sin tur ärver från `MonoBehaviour` och även innehåller tomma stubbar för `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` och `OnConnectedToServer`. |
| Namnrymden `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`) och `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Projektbeskrivaren med fälten `enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines` och `externalProjectPath`. |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Filmall för menyvalet `Assets > Create > CVR Wasm Behavior (C#)`. |

## Vidare läsning [#related]

[Händelser](events.md) listar samtliga händelser och deras signaturer, och [Behörigheter](permissions.md) förklarar varför ett anrop kan kasta `WasmAccessDeniedException`. Vad CCK gör när byggknappen används beskrivs i [Byggprocessen](build-pipeline.md).
