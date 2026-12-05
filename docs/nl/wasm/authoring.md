---
title: Een WASM-script schrijven
description: "Schrijf zelf een CVR WASM-script door een C#-bestand aan te maken, over te erven van WasmBehaviour, gebeurtenissen af te handelen en het script via de projectdescriptor toe te voegen."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Een WASM-script is een C#-klasse die overerft van `WasmBehaviour`. Maak de klasse aan in een Unity-project met het pakket CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`). Plaats een `CCKWasmProjectDescriptor` op het hoofdobject van je avatar, prop of wereld. Zet de component van je script op een onderliggend GameObject of voeg het script toe aan de lijst `includedScripts` van de descriptor. Methoden met de naam van een waarde uit de enums `UnityEvents` of `GameEvents` worden automatisch herkend en tijdens het uitvoeren aangeroepen.

## Wat je nodig hebt

Gebruik een Unity-versie die bij de CVR CCK past en importeer het pakket `CVR.CCK.Wasm` in je project. Voor de eerste build heb je ook een internetverbinding nodig. Het buildproces downloadt de .NET 10 preview SDK, WASI SDK 25 en CCK WASM-module 0.0.86 naar `ChilloutVR/CVRBuildTools/` in je lokale map met toepassingsgegevens (`%LOCALAPPDATA%` op Windows).

## Een behaviour maken

Kies in Unity Assets > Create > CVR Wasm Behavior (C#). Het nieuwe bestand begint met dit sjabloon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

De klasse moet direct of via een andere klasse overerven van `WasmBehaviour`. Wil je instanties op GameObjects plaatsen, dan moet je klasse concreet zijn. `WasmBuildProcessor` slaat abstracte typen in de lijst van de descriptor over.

Laat het sleutelwoord `partial` staan. Zowel de subklasse van `WasmBehaviour` als elke eigen klasse met `[WasmSerialized]` moet partieel zijn. Tijdens de build wordt het andere deel van de klasse gegenereerd om die op de serializer aan te sluiten. Een `WasmBehaviour`-klasse zonder `partial` compileert wel, maar kan niet goed worden geserialiseerd. Daardoor zie je die fout gemakkelijk over het hoofd.

Je kunt een naamruimte gebruiken die voor het hele bestand geldt of één type op het hoogste niveau per bestand plaatsen. De CCK compileert alleen de bestanden waarvan het de paden verzamelt. Een Unity-`asmdef` wordt dus niet als geheel gecompileerd.

## Gebeurtenissen afhandelen

De buildprocessor koppelt gebeurtenissen op basis van de methodenaam. Geef een publieke of private methode de naam van een waarde uit een van beide enums. De methode wordt dan automatisch aangeroepen.

### Veelgebruikte Unity-gebeurtenissen

De volledige lijst staat op de pagina [Gebeurtenissen](./events.md).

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

### Spelgebeurtenissen

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` wordt alleen aangeroepen als de eigenaar verandert. `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Geen van beide vertelt je script wie de eigenaar op dat moment is. Wil je één speler zeggenschap over de gedeelde toestand geven, gebruik dan het patroon met het laagste netwerk-ID uit [Netwerkcommunicatie](networking.md#authority-patterns).

### Niet-toegestane Unity-gebeurtenissen

`WasmBehaviour` heeft stubs voor `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` en `OnApplicationPause(bool)`. Deze methoden worden nooit uitgevoerd, ook als je ze definieert. De stubs staan in het blok `#if !CVR_SCRIPTING_ENVIRONMENT` van `WasmScripting.WasmBehaviour`.

## Toestand serialiseren

Publieke velden worden standaard geserialiseerd. Met de attributen in `WasmScripting` kun je dat per veld aanpassen.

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

Zonder attribuut worden primitieve C#-typen (`int`, `bool`, `string`, `float`, enzovoort), verwijzingen naar `UnityEngine.Object`, arrays, `IList<T>` en `IDictionary<K,V>` standaard geserialiseerd (bron `WasmScripting.allow`). Zie [Serialisatie](serialization.md) voor alle regels.

## Een script aan content koppelen

Het hoofdobject van de avatar, prop of wereld moet een `CCKWasmProjectDescriptor` hebben. Voeg deze toe vanuit de Inspector via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. De velden van `WasmScripting.CCKWasmProjectDescriptor` staan hieronder.

| Veld | Doel |
| --- | --- |
| `enableDebugging` | Bouw met de configuratie `Debug` (langzamer, met debugsymbolen). Wordt in Play Mode ook automatisch omgeschakeld. |
| `enableReflection` | Laat `<IlcDisableReflection>true</IlcDisableReflection>` weg uit het gegenereerde csproj-bestand. Hiermee kun je reflectie tijdens het uitvoeren gebruiken en wordt het `.wasm`-bestand een stuk groter. |
| `includedScripts[]` | C#-scripts die in de module worden gecompileerd, ook als geen enkele component in de hiërarchie ze gebruikt. Elk item bevat `isActive` en een verwijzing naar een `MonoScript`. |
| `projectDefines[]` | Eigen definitiesymbolen voor de preprocessor (`isActive` en `define`). Namen worden automatisch aangepast tot geldige identifiers. |
| `externalProjectPath` | Pad naar je eigen `.csproj`. Als je dit instelt, voert het buildproces `dotnet publish` rechtstreeks uit op dat bestand. Het genereert dan geen csproj-bestand en gebruikt de uitvoer als module. |

Het buildproces kan je script op twee manieren meenemen. Meestal sleep je je subklasse van `WasmBehaviour` naar een GameObject in de hiërarchie van het hoofdobject. De buildprocessor doorzoekt die hiërarchie. Je kunt de `MonoScript` ook aan `includedScripts` toevoegen. Doe dat voor hulptypen of voor callbacks die je dynamisch aanroept en die je nooit als component toevoegt.

## Definitiesymbolen bij het compileren

Het gegenereerde csproj-bestand definieert altijd precies één van `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` of `CVR_SCRIPTING_CONTEXT_WORLD`, afhankelijk van het contenttype dat je bouwt. Daar komen de eigen definitiesymbolen uit `projectDefines` bij.

Het definitiesymbool voor de context is belangrijker dan voorheen. Sinds CCK 4.0.2 Preview.3 wordt een wereldmodule aan de wereldlinker gekoppeld. Prop- en avatarmodules gebruiken de proplinker, waarmee je geen objecten kunt aanmaken, geen globale render- en fysica-instellingen kunt wijzigen en geen toegang hebt tot `Input`, GPU-berekeningen, `World`, `WorldSettings`, `WorldPermissions` of `FileStorage`. Zulke aanroepen compileren in een prop- of avatarscript, maar hebben tijdens het uitvoeren geen effect. Zet code die alleen voor werelden bedoeld is daarom achter `#if CVR_SCRIPTING_CONTEXT_WORLD`. Het [gedeelte over de linker bij Rechten](permissions.md#layer-1-the-linker) legt het verschil uit.

In de scriptomgeving is ook `CVR_SCRIPTING_ENVIRONMENT` gedefinieerd (`WasmScripting.WasmBehaviour` gebruikt het bovenaan het bestand). Daarmee kun je code voor hulpmiddelen in de Unity-editor apart houden van code die voor WASM wordt gecompileerd. Zet bijvoorbeeld typen die alleen in de editor beschikbaar zijn achter `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Methoden aanroepen

Binnen je script gebruik je gewone C#-methodeaanroepen. Aanroepen vanuit het `UnityEvent`-systeem van Unity (bijvoorbeeld `Button.onClick`) naar je behaviour worden automatisch afgehandeld. De buildprocessor herschrijft opgeslagen aanroepen zodat ze via `TriggerScriptEvent(...)` lopen. Zie [Unity-gebeurtenissen omleiden](unity-events-rewiring.md) voor de details.

## Huidige beperkingen

Elke subklasse van `WasmBehaviour` en elke eigen klasse met `[WasmSerialized]` moet `partial` zijn. De serialisatiegenerator heeft dat nodig.

De CCK neemt scripts op prefabs buiten de hoofdscène niet op in de WASM-module. Zet de objecten die je nodig hebt in de hoofdscène, laat ze uitgeschakeld tot je ze nodig hebt en instantieer ze van daaruit. Ook het doorlopen van prefabs buiten een scène levert fouten bij de toegangscontrole op. Het systeem dat de scope bepaalt, geeft de prefabinhoud namelijk `CVRScriptScopeContext.None`, en elke toegangscontrole weigert die scope.

Avatarscripts komen in de huidige client niet door de toegangscontrole. Het hoofdobject van een avatar krijgt eigenaarscontext `None`, dus elke binding die `CheckAccess` aanroept, gooit in een avatar een uitzondering. De achtergrond staat in het [gedeelte over de scriptcontext bij Rechten](permissions.md#layer-2-the-script-context).

Velden van het type `ScriptableObject` worden niet ondersteund. Bewaar gedeelde gegevens in geserialiseerde velden op een `WasmBehaviour`-component.

`[DefaultExecutionOrder]` verandert de uitvoeringsvolgorde van je scripts ten opzichte van de ingebouwde systemen van Unity en CVR niet. Ga ook binnen één VM niet uit van een vaste volgorde tussen behaviours. Gebruik `PostUpdate`, `PostLateUpdate` of `PostFixedUpdate` als iets pas na al het andere moet draaien (zie [Uitvoeringsvolgorde bij Gebeurtenissen](events.md#execution-order)).

Een `Animator` kan velden op een `WasmBehaviour` niet animeren. Stuur die toestand aan door vanuit een script methoden aan te roepen.

`StartCoroutine` en asynchrone patronen draaien op de enige WASM-thread en geven tussen await-bewerkingen de controle niet terug aan Unity. Doe terugkerend werk in `Update` of `FixedUpdate`.

## Voordat je bouwt

Controleer of het hoofdobject een `CCKWasmProjectDescriptor` heeft, of elk type waarnaar een `MonoScript` verwijst van `WasmBehaviour` overerft en of elk van die typen `partial` is. Laat je script geen onbeschikbare API's gebruiken, zoals `Application`, `System.IO` en `System.Net`. Gebruik API's die alleen voor werelden beschikbaar zijn ook niet in props of avatars (zie de lijst bij [Niet beschikbaar](api/not-exposed.md)). Zorg dat je script ook niet afhankelijk is van de niet-toegestane Unity-gebeurtenissen hierboven.

Toestand die je tijdens het spelen nodig hebt, moet in velden staan die aan de standaardregels voor serialisatie voldoen of `[WasmSerialized]` hebben. Elk GameObject dat je tijdens het uitvoeren instantieert, moet al in de hoofdscène staan. Het mag daar uitgeschakeld zijn. De `WasmBehaviour` mag geen velden van het type `ScriptableObject` hebben.

## Bron

| Bron | Inhoud |
| --- | --- |
| `WasmScripting.WasmBehaviour` | De `MonoBehaviour`-basisklasse waar WASM-scripts van overerven. Bevat ook de lege stubs voor `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` en `OnConnectedToServer`. |
| De naamruimte `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Velden van de descriptor (`enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines`, `externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Het sjabloon dat `Assets > Create > CVR Wasm Behavior (C#)` gebruikt. |

## Zie ook

[Gebeurtenissen](events.md) geeft een volledig overzicht van de gebeurtenissen met hun signaturen. [Rechten](permissions.md) legt uit waarom een aanroep een `WasmAccessDeniedException` kan opleveren. [Buildproces](build-pipeline.md) beschrijft wat er gebeurt als je op de bouwknop van de CCK klikt.
