---
title: Uitvoering van scripts
description: "Uitvoeringsomgeving van ChilloutVR WASM-scripts, wat scripts delen, waarom objectreferenties handles zijn, tijdsbudget per aanroep en uitzonderingen."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Bij het bouwen van een wereld, prop of avatar compileert de CCK alle bijbehorende scripts tot één WebAssembly-module. Het spel voert die module naast de content uit in een sandbox. Deze pagina beschrijft wat scripts onderling delen, waartoe ze toegang hebben, waarom objectreferenties iets anders werken dan in gewone Unity-code, hoelang een aanroep mag duren en hoe het spel met uitzonderingen omgaat.

## Eén module per content [#one-module-per-content]

Elk geladen exemplaar van een wereld, prop of avatar krijgt een eigen actieve kopie van de module.

| Content | Actieve exemplaren |
| --- | --- |
| Wereld | Eén op elke client, zolang de wereld geladen is. |
| Prop | Eén per gespawnde prop, op elke client die de prop laadt en de scripts laat draaien. Twee exemplaren van dezelfde prop delen niets. |
| Avatar | Eén per speler die de avatar draagt, op elke client die de avatar van die speler laadt en de scripts laat draaien. |

Alle scripts binnen dezelfde content delen hun module. Ze kunnen in hun velden referenties naar elkaar bewaren, elkaar vinden met `GetComponent<T>()`, elkaars openbare methoden aanroepen en `static`-velden delen. Die aanroepen blijven binnen de module en kosten daardoor evenveel als andere C#-aanroepen. Scripts van verschillende content hebben geen toegang tot elkaar. Een prop kan geen wereldscript aanroepen en `GetComponent<T>()` vindt voor een scripttype alleen scripts binnen de eigen content.

Het contentfilter Scripts van een speler bepaalt of de scripts van een avatar of prop überhaupt op diens client draaien. Standaard voert de client die alleen uit voor de eigen avatar en props en die van vrienden (zie [Clients die scripts uitvoeren](runtime-lifecycle.md#who-runs-your-code)). Wereldscripts draaien altijd.

Omdat elke client een eigen exemplaar uitvoert, draait `Start` eenmaal per client, verschillen willekeurige getallen per client en verandert een veld alleen op de client die de code uitvoert. Bepaal welke client de regie heeft (zie [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md#who-runs-your-code)) en gebruik [Netwerkcommunicatie](networking.md) om de overige clients te informeren.

## Toegang vanuit scripts [#what-a-script-can-reach]

Drie regels bepalen of een aanroep werkt.

Het contenttype bepaalt welke API beschikbaar is. Wereldscripts hebben toegang tot de volledige API. Prop- en avatarscripts krijgen een kleinere verzameling API-elementen, zonder de hieronder vermelde mogelijkheden voor het aanmaken van objecten, globale instellingen, invoer en werelddiensten. Een dergelijke aanroep vanuit een prop of avatar compileert en laadt, maar heeft vervolgens geen effect.

Het eigenaarschap bepaalt welke objecten een script mag wijzigen. De meeste getters werken op elk object waarnaar het script een referentie kan verkrijgen, maar setters en methoden die iets wijzigen werken alleen op objecten binnen de eigen content. [Toegang tot objecten vanuit scripts](permissions.md) beschrijft de regels en de uitzondering bij een overtreding.

Avatarscripts vormen in de huidige spelbuild een bijzonder geval. Elk API-element met een eigenaarscontrole leidt in avatarscripts tot een uitzondering. Dat geldt voor vrijwel alle Unity-API-elementen. Zie [Avatarscripts](permissions.md#avatar-scripts).

### Aanroepen voor wereldscripts [#what-only-world-scripts-can-call]

| Groep | API-elementen |
| --- | --- |
| Invoer en GPU-bewerkingen | `Input`, `Graphics` (props behouden de overload van `Graphics.DrawMeshInstanced` met twaalf argumenten die eindigt op `Camera`, `LightProbeUsage` en `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objecten aanmaken | `Object.Instantiate`, `GameObject.AddComponent` voor Unity-componenten, en constructors zoals `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, de meeste overloads van `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globale instellingen | Setters van `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, de schaduwinstellingen van `QualitySettings`, `Random.InitState`, NavMesh-gegevens en links, `NavMeshSurface.BuildNavMesh`. |
| Renderen op aanvraag | `Camera.Render` en de varianten daarvan, commandobuffers voor camera's, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` en `GetData`. |
| CVR-diensten | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Het toevoegen van een eigen script met `gameObject.AddComponent<MyScript>()` leidt in de huidige spelbuild in wereld- en propscripts tot een uitzondering. Het logbestand toont `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Plaats het script in Unity op het object, indien nodig uitgeschakeld, en schakel het vanuit de code in. De details per type staan onder [Beschikbare bindings](api/bindings-surface.mdx).

Een aanroep die alleen voor werelden beschikbaar is, geeft in een prop of avatar een standaardwaarde terug, zoals `0`, `false`, een nulvector of `null`. Als de aanroep een object teruggeeft, ontstaat een objectreferentie die niet `null` is, maar nergens bruikbaar naar verwijst. De eerste aanroep daarop mislukt of werkt op het verkeerde object. Sluit dergelijke aanroepen met `#if CVR_SCRIPTING_CONTEXT_WORLD` uit van prop- en avatarbuilds (zie [Ontwikkeling van WASM-scripts](authoring.md#compile-defines)), zodat controle van de retourwaarde niet nodig is.

## Objectreferenties als handles [#object-references-are-handles]

Een `GameObject`, `Transform`, `Player` of ander spelobject wordt in het script vertegenwoordigd door een kleine handle waarmee het spel bij elke aanroep het object opzoekt. Dat heeft drie gevolgen.

`obj == null` en `if (obj)` controleren bij het spel of het object nog bestaat. Zodra het object is vernietigd, is `obj == null` dus waar en `if (obj)` onwaar, net zoals in Unity. `obj is null`, `obj?.Member` en `obj ?? other` kijken alleen naar de C#-referentie en herkennen een vernietigd object niet. Elke vergelijking met `== null` op een spelobject leidt tot een aanroep van het spel. Vermijd daarom duizenden van dergelijke controles per frame.

Twee referenties naar hetzelfde object zijn bij een vergelijking met `==` gelijk, ook als ze afkomstig zijn uit verschillende aanroepen. `ReferenceEquals` werkt hiervoor niet.

Een handle heeft alleen betekenis binnen de actieve module die deze heeft ontvangen. Sla de waarde niet op met `FileStorage` en verstuur deze niet in een netwerkbericht. Een andere client, of dezelfde client na het herladen, gebruikt andere handles. Verstuur een stabiele waarde, zoals `player.GetNetworkId()`, de index van een onderliggend object of een index in een arrayveld.

Dit prop- of wereldscript bewaart tijdens het uitvoeren een `Player` en verstuurt alleen het netwerk-ID van de speler:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## Eén thread en één aanroep tegelijk [#one-thread-one-call-at-a-time]

Het spel roept de module vanuit de hoofdthread van Unity aan, steeds één aanroep tegelijk. De module heeft geen eigen threads. Een lock is overbodig en wachten binnen een aanroep is niet mogelijk. `StartCoroutine`, `Invoke` en `InvokeRepeating` bestaan niet en veroorzaken een compilatiefout. Een `async`-methode die bij een `await` moet wachten, kan later niet worden hervat, omdat het spel de module alleen uitvoert wanneer het een gebeurtenis verstuurt. Verdeel het werk via `Update` over meerdere frames met eigen timers.

Elke gebonden aanroep controleert of deze op de hoofdthread draait. Zo niet, dan volgt een `InvalidOperationException` met de melding `<member> must be called from the main thread.` Bij gewone gebeurtenisafhandeling komt deze melding niet voor.

## Tijdsbudget [#the-time-budget]

Elke aanroep van de module, zoals één `Update` voor alle scripts of één triggergebeurtenis, heeft een tijdslimiet. Die limiet is afhankelijk van een budget dat in de loop van de tijd wordt aangevuld.

| | Wereld | Prop of avatar |
| --- | --- | --- |
| Maximale duur van één aanroep | 200 ms | 50 ms |
| Kortste limiet bij een uitgeput budget | 10 ms | 2 ms |
| Aanvulling van het budget | 200 ms per seconde | 50 ms per seconde |
| Omvang van het budget | 10 s | 0,5 s |

Een wereldscript kan daardoor gemiddeld 20% van de werkelijke tijd gebruiken en een prop- of avatarscript 5%. Totdat het eerste frame van de content is uitgevoerd, mag een aanroep het volledige budget gebruiken. Hierdoor is er meer tijd voor het laden en voor de eerste `Start`-aanroepen. De tijdmeting loopt vanaf het moment dat het spel de module aanroept totdat de module terugkeert. Tijd besteed aan spelaanroepen telt dus ook mee. Zie [Limieten](limits.md#compute-budget) voor de details.

Wanneer een aanroep de limiet overschrijdt, breekt het spel de uitvoering onmiddellijk af. Vanaf dat punt wordt niets meer uitgevoerd, ook geen `catch` of `finally`. Scripts die tijdens die aanroep nog niet aan de beurt waren, worden overgeslagen. Het spel registreert een `TrapException` in het logbestand en blijft gebeurtenissen versturen, maar een module die midden in de uitvoering van de code is gestopt, herstelt zich niet. Elke volgende aanroep van die content mislukt direct met opnieuw een `TrapException`, zodat geen van de scripts meer draait totdat de content opnieuw is geladen. Behandel de limiet als een harde bovengrens, want de gevolgen beperken zich niet tot één overgeslagen frame. Als de limiet wordt bereikt terwijl het spel de scripts aanmaakt en de waarden uit de Inspector toepast, stopt het spel ook met het versturen van gebeurtenissen (zie hieronder).

## Uitzonderingen in scripts [#when-your-script-throws]

Het gevolg van een niet-afgevangen uitzondering hangt af van de plaats waar die optreedt.

| Plaats van de uitzondering | Gevolg |
| --- | --- |
| Een afzonderlijke gebeurtenis zoals `Start`, `OnTriggerEnter` of een methode die een knop aanroept | De aanroep stopt, de module registreert de uitzondering als fout en het script blijft draaien. |
| Een framegebeurtenis zoals `Update`, `LateUpdate`, `FixedUpdate` of een `Post`-gebeurtenis, of een gebeurtenis voor alle scripts tegelijk, zoals `OnPlayerJoined`, `OnPropSpawned` of `OnInputReady` | De aanroep stopt voor alle scripts tegelijk. Scripts die nog niet aan de beurt waren, missen de gebeurtenis voor dit frame (zie [Uitvoeringsvolgorde](events.md#execution-order)). Bij de volgende aanroep draaien alle scripts weer. |
| Een constructor, een veldinitialisatie of `OnAfterDeserialize` | De hele module stopt. Het logbestand toont `WasmVM threw a trap exception:` en geen enkel script van die content ontvangt nog een gebeurtenis totdat de content opnieuw is geladen. |

De componenten blijven in alle gevallen ingeschakeld en spelers krijgen geen melding te zien. Vang uitzonderingen in risicovolle code zelf af met `try` en `catch` en houd constructors en veldinitialisaties eenvoudig. Voer de verdere initialisatie uit in `Awake` of `Start`.

Wanneer een aanroep van het spel mislukt, bijvoorbeeld bij het wijzigen van een object buiten de eigen content, registreert het spel `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` in het logbestand en geeft het een uitzondering door aan het script. In de huidige spelbuild is die uitzondering altijd een `WasmScripting.WasmRemoteException`, ongeacht de oorspronkelijke uitzondering in het spel. Een `catch (WasmAccessDeniedException)` kan deze dus nooit afvangen en compileert bovendien niet. In de WASM-build bevindt die klasse zich niet in de naamruimte `WasmScripting`, waardoor de CCK-build mislukt met `CS0246`. `WasmRemoteException` bestaat alleen in de module, waardoor verwijzing naar die naam in Unity zelf een compilatiefout geeft. Vang `Exception` af en lees de bijbehorende melding uit. Dat is de melding van het spel, zoals `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` In een Debug-build bereikt elke uitzondering binnen een `try`-blok de bijbehorende `catch` verpakt in een andere uitzondering (zie [Buildproces](build-pipeline.md#debug-and-release-builds)). Lees daarom `e.GetBaseException()` uit, die in beide builds dezelfde uitzondering teruggeeft:

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

Roep `CVR.CVRUtils.CrashVM()` aan om de eigen module bewust te stoppen. Het spel registreert `Purposely crashing the WasmVM.` in het logbestand en verstuurt geen gebeurtenissen meer naar die content. De klasse bestaat alleen in de module en niet in de Unity-editor. Plaats de aanroep daarom binnen `#if CVR_SCRIPTING_ENVIRONMENT`.

## Reflectie uitgeschakeld [#reflection-is-off]

De CCK bouwt de module standaard zonder reflectiemetadata, zodat deze klein blijft. Code die tijdens het uitvoeren op naam naar typen of API-elementen zoekt, zoals `Type.GetType`, `GetMethod` of `Activator.CreateInstance`, werkt niet. Gebruik een `switch` of een tabel met delegates, of schakel Enable Reflection in de projectdescriptor in. Houd in dat laatste geval rekening met een veel grotere module (zie [Buildproces](build-pipeline.md#project-descriptor)).

## Verwante onderwerpen [#related]

[Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) behandelt wanneer elk deel van het script draait, [Toegang tot objecten vanuit scripts](permissions.md) beschrijft de regels voor eigenaarschap, [Gebeurtenissen](events.md) bevat alle gebeurtenissen die scripts kunnen ontvangen en [Limieten](limits.md) geeft de grenzen voor uitvoeringstijd, opslag en netwerkcommunicatie.
