---
title: Ontwikkeling van WASM-scripts
description: "Ontwikkeling van een CVR WASM-script, van het C#-bestand en de subklasse van WasmBehaviour tot gebeurtenisafhandeling en registratie via de projectdescriptor."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

Een WASM-script is een C#-klasse die erft van `WasmBehaviour`. Maak de klasse aan in een Unity-project met het pakket CCK Wasm via `Assets > Create > CVR Wasm Behavior (C#)` en voeg een `CCKWasmProjectDescriptor` toe aan het hoofdobject van de avatar, prop of wereld. Plaats de scriptcomponent op een onderliggend GameObject of neem het script op in de lijst `includedScripts` van de projectdescriptor. De buildprocessor herkent methoden met de naam van een waarde uit de enum `UnityEvents` of `GameEvents` automatisch, zodat ze tijdens het uitvoeren bij de bijbehorende gebeurtenis worden aangeroepen.

## Vereisten [#prerequisites]

Gebruik de Unity-versie die bij de CVR CCK past en importeer het pakket `CVR.CCK.Wasm` in het project. De eerste build vereist een internetverbinding, omdat het buildproces de .NET 10 preview SDK, WASI SDK 25 en CCK WASM-module 0.0.86 downloadt naar `ChilloutVR/CVRBuildTools/` in de lokale map voor toepassingsgegevens (`%LOCALAPPDATA%` op Windows).

## Scriptklasse en sjabloon [#create-a-behaviour]

Kies in Unity Assets > Create > CVR Wasm Behavior (C#) om een bestand aan te maken op basis van dit sjabloon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

De klasse moet rechtstreeks of via een tussenklasse erven van `WasmBehaviour`. Voor een component op een GameObject is een concrete klasse nodig, want `WasmBuildProcessor` slaat abstracte typen in de lijst van de projectdescriptor over.

Behoud het sleutelwoord `partial`. Zowel een subklasse van `WasmBehaviour` als een eigen klasse met `[WasmSerialized]` moet partieel zijn, omdat het buildproces het aanvullende klassedeel genereert dat de serializer nodig heeft. Een `WasmBehaviour`-klasse zonder `partial` compileert wel, waardoor het gemakkelijk onopgemerkt blijft dat de serialisatie niet goed werkt.

Een naamruimte die voor het hele bestand geldt, wordt ondersteund, evenals één type op het hoogste niveau per bestand. De CCK compileert uitsluitend de bestanden waarvan de paden zijn verzameld en verwerkt een Unity-`asmdef` dus niet als geheel.

## Afhandeling van gebeurtenissen [#hook-events]

De buildprocessor koppelt methoden aan gebeurtenissen op basis van hun naam. Geef een openbare of privémethode de naam van een waarde uit een van beide enums, zodat die bij de bijbehorende gebeurtenis automatisch wordt aangeroepen.

### Veelgebruikte Unity-gebeurtenissen [#unity-events-subset]

De volledige an de meest gebruikte Unity-gebeurtenissen. De pagina [Gebeurtenissen](./events.md) bevat de volledige lijst.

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

### Spelgebeurtenissen [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

`OnInstanceOwnerChange` treedt alleen op wanneer de eigenaar verandert en `Networking.GetInstanceOwner()` geeft in de huidige spelbuild geen daadwerkelijke speler terug. Daarmee kan een script via geen van beide bepalen wie op dat moment de eigenaar is. Gebruik het patroon met het laagste netwerk-ID uit [Netwerkcommunicatie](networking.md#authority-patterns) om één speler de gedeelde toestand te laten bepalen.

### Uitgeschakelde Unity-gebeurtenissen [#disallowed-unity-events]

Omdat `WasmBehaviour` stubs gebruikt voor `OnServerInitialized`, `OnConnectedToServer`, `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus(bool)` en `OnApplicationPause(bool)`, worden deze gebeurtenismethoden nooit uitgevoerd, ook als het script ze definieert. De stubs staan in het blok `#if !CVR_SCRIPTING_ENVIRONMENT` van `WasmScripting.WasmBehaviour`.

## Serialisatie van toestand [#serialize-state]

Openbare velden worden standaard geserialiseerd, tenzij een attribuut uit `WasmScripting` voor het betreffende veld anders bepaalt.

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

De standaardserialisatie zonder attribuut geldt voor primitieve C#-typen (`int`, `bool`, `string`, `float`, enzovoort), verwijzingen naar `UnityEngine.Object`, arrays, `IList<T>` en `IDictionary<K,V>`, zoals vastgelegd in `WasmScripting.allow`. De volledige regels staan op de pagina [Serialisatie](serialization.md).

## Scriptregistratie via het hoofdobject [#attach-to-a-content-root]

Op het GameObject dat als hoofdobject van de avatar, prop of wereld dient, is een `CCKWasmProjectDescriptor` vereist. Voeg de component in de Inspector toe via `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. Hieronder staan de velden van `WasmScripting.CCKWasmProjectDescriptor`.

| Veld | Doel |
| --- | --- |
| `enableDebugging` | Gebruikt de configuratie `Debug`, die langzamer is en debugsymbolen bevat. In Play Mode schakelt deze instelling ook automatisch om. |
| `enableReflection` | Laat `<IlcDisableReflection>true</IlcDisableReflection>` weg uit het gegenereerde csproj-bestand, zodat reflectie tijdens het uitvoeren mogelijk is. Het `.wasm`-bestand wordt daardoor aanzienlijk groter. |
| `includedScripts[]` | C#-scripts die in de module worden gecompileerd, ook wanneer de hiërarchie geen component bevat die deze scripts gebruikt. Elke vermelding bevat `isActive` en een verwijzing naar een `MonoScript`. |
| `projectDefines[]` | Eigen preprocessorsymbolen (`isActive` en `define`). Het buildproces maakt van de namen automatisch geldige identifiers. |
| `externalProjectPath` | Pad naar een eigen `.csproj`. Als dit veld is ingevuld, voert het buildproces `dotnet publish` rechtstreeks uit op dat bestand en gebruikt het de uitvoer als module. De stap die een csproj-bestand genereert, vervalt dan. |

Er zijn twee manieren om een script in de build op te nemen. Doorgaans volstaat het om de subklasse van `WasmBehaviour` naar een GameObject in de hiërarchie van het hoofdobject te slepen, omdat de buildprocessor die hiërarchie doorzoekt. Voeg het `MonoScript` toe aan `includedScripts` voor hulptypen of voor dynamisch aangeroepen callbacks die nooit als component worden toegevoegd.

## Preprocessorsymbolen voor compilatie [#compile-defines]

Het gegenereerde csproj-bestand definieert, afhankelijk van het te bouwen contenttype, altijd precies één van de drie symbolen `CVR_SCRIPTING_CONTEXT_AVATAR`, `CVR_SCRIPTING_CONTEXT_PROP` en `CVR_SCRIPTING_CONTEXT_WORLD`, plus de eigen preprocessorsymbolen uit `projectDefines`.

Het definitiesymbool voor de contextext is belangrijker geworden sinds CCK 4.0.2 Preview.3. Wereldmodules gebruiken sindsdien de wereldlinker en prop- en avatarmodules de proplinker. De proplinker biedt geen bindings voor het aanmaken van objecten, globale render- en fysica-instellingen, `Input`, GPU-berekeningen, `World`, `WorldSettings`, `WorldPermissions` of `FileStorage`. Aanroepen daarvan compileren in prop- en avatarscripts, maar hebben tijdens het uitvoeren geen effect. Plaats code die alleen voor werelden bestemd is daarom binnen `#if CVR_SCRIPTING_CONTEXT_WORLD`. Het [gedeelte over de linker op de pagina Rechten](permissions.md#layer-1-the-linker) licht de verdeling toe.

In de scriptomgeving is ook `CVR_SCRIPTING_ENVIRONMENT` gedefinieerd. Bovenaan de definitie van `WasmScripting.WasmBehaviour` staat een toepassing daarvan. Met dit symbool blijven hulpmiddelen voor de Unity-editor gescheiden van code die voor WASM wordt gecompileerd. Plaats bijvoorbeeld typen die alleen in de editor beschikbaar zijn binnen `#if !CVR_SCRIPTING_ENVIRONMENT`.

## Aanroepen vanuit scripts en Unity [#invoke-and-call]

Binnen een script volstaan gewone C#-methodeaanroepen. Aanroepen vanuit een `UnityEvent`, zoals `Button.onClick`, bereiken de scriptinstantie automatisch doordat de buildprocessor opgeslagen aanroepen omleidt via `TriggerScriptEvent(...)`. De pagina [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) beschrijft hoe dat werkt.

## Huidige beperkingen [#current-limitations]

Zoals hierboven beschreven heeft de serialisatiegenerator `WasmBehaviour`-subklassen en eigen klassen met `[WasmSerialized]` nodig die als `partial` zijn gedeclareerd.

De CCK kan scripts op prefabs buiten de hoofdscène niet meenemen in de WASM-module. Plaats de benodigde objecten daarom in de hoofdscène, laat ze inactief tot ze nodig zijn en maak van daaruit instanties aan. Ook het doorlopen van prefabs buiten een scène levert toegangsfouten op, omdat de prefabinhoud de scope `CVRScriptScopeContext.None` krijgt en alle toegangscontroles die scope weigeren.

In de huidige client krijgt het hoofdobject van een avatar de eigenaarscontext `None`. Daardoor wordt een avatarscript geweigerd en leidt elke binding die `CheckAccess` aanroept tot een uitzondering. Het [gedeelte over de scriptcontext op de pagina Rechten](permissions.md#layer-2-the-script-context) geeft de achtergrond.

Omdat velden van het type `ScriptableObject` niet worden ondersteund, moeten gedeelde gegevens in geserialiseerde velden van een `WasmBehaviour`-component staan.

`[DefaultExecutionOrder]` heeft geen invloed op de volgorde waarin scripts draaien ten opzichte van de ingebouwde systemen van Unity en CVR. Ook de volgorde tussen scriptinstanties binnen één VM is niet gegarandeerd. Gebruik `PostUpdate`, `PostLateUpdate` of `PostFixedUpdate` voor code die pas na de overige code mag draaien. Zie [Uitvoeringsvolgorde op de pagina Gebeurtenissen](events.md#execution-order).

Omdat een `Animator` geen velden op een `WasmBehaviour` kan animeren, verloopt de aansturing van die toestand via methodeaanroepen vanuit een script.

`StartCoroutine` en asynchrone code draaien op de enige WASM-thread, waarbij tussen await-bewerkingen de besturing niet teruggaat naar Unity. Voer terugkerende taken uit in `Update` of `FixedUpdate`.

## Controles vóór de build [#before-you-build]

Controleer of het hoofdobject een `CCKWasmProjectDescriptor` heeft en of elk type waarnaar een `MonoScript` verwijst zowel van `WasmBehaviour` erft als `partial` is. Vermijd API's die niet beschikbaar zijn, zoals `Application`, `System.IO` en `System.Net`, en gebruik API's die alleen voor werelden bestemd zijn uitsluitend in wereldscripts. De lijst staat op de pagina [Niet beschikbaar](api/not-exposed.md). Controleer ook of het script zonder de hierboven genoemde uitgeschakelde Unity-gebeurtenissen werkt.

Toestand die bij de overgang naar het spelen behouden moet blijven, hoort in velden die aan de standaardregels voor serialisatie voldoen of het attribuut `[WasmSerialized]` hebben. Elk GameObject waarvan het script tijdens het uitvoeren een instantie maakt, moet al in de hoofdscène staan en mag daar inactief zijn. Velden van `WasmBehaviour` mogen niet van het type `ScriptableObject` zijn.

## Bron [#source]

| Bron | Inhoud |
| --- | --- |
| `WasmScripting.WasmBehaviour` | De `MonoBehaviour`-basisklasse voor WASM-scripts, met lege stubs voor `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` en `OnConnectedToServer`. |
| De naamruimte `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute`, `SerializationAttributes` (`WasmSerialized`, `NonWasmSerialized`), `WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | Projectdescriptor met de velden `enableDebugging`, `enableReflection`, `includedScripts`, `projectDefines` en `externalProjectPath`. |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | Bestandssjabloon voor het menu-item `Assets > Create > CVR Wasm Behavior (C#)`. |

## Verwante onderwerpen [#related]

Het volledige overzicht van gebeurtenissen en hun signaturen staat op de pagina [Gebeurtenissen](events.md). [Rechten](permissions.md) legt uit waarom een aanroep tot een `WasmAccessDeniedException` kan leiden. [Buildproces](build-pipeline.md) beschrijft welke stappen de CCK uitvoert zodra de buildknop wordt ingedrukt.
