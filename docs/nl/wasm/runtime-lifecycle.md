---
title: Levenscyclus tijdens het uitvoeren
description: Wanneer een ChilloutVR WASM-script start, de volgorde van de constructor, Inspector-waarden, Awake, OnEnable en Start, de uitvoering per frame en per client, en wat er gebeurt bij het verwijderen van content of het herladen van een wereld.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "85f7cf74fe72"
---

Een WASM-script volgt de gebruikelijke volgorde van Unity (`Awake`, `OnEnable`, `Start` en daarna de framegebeurtenissen), met enkele voorafgaande stappen waarin het spel de waarden uit de Inspector toepast. Wereldscripts draaien op elke client. Avatar- en propscripts draaien alleen op clients waar het contentfilter Scripts ze toestaat. Deze pagina behandelt de levenscyclus van een script, van het laden tot het verwijderen, en beschrijft hoe die te testen is.

## Start van scripts [#when-your-scripts-start]

| Content | Startmoment van de module |
| --- | --- |
| Wereld | Tijdens het laden van de wereldscène, voordat een object in de scène `Awake` uitvoert. |
| Prop | Tijdens het laden van de prop, voordat deze verschijnt. |
| Avatar | Tijdens het laden van de avatar voor een speler, voordat deze verschijnt. |

De eerste keer dat een client een module laadt, compileert deze de module en bewaart een gecompileerde kopie in de cache, zodat het laden van dezelfde content voortaan sneller gaat.

Bij de start van de module maakt het spel alle scripts in de content in één keer aan, zowel op actieve als op inactieve objecten. Daarna volgen de normale Unity-callbacks zodra de objecten actief worden.

1. Het spel maakt elke scriptinstantie aan met `new`, waardoor de constructor en de veldinitialisaties worden uitgevoerd. De Inspector-waarden zijn nog afwezig.
2. Het spel past voor elk script achtereenvolgens de tijdens de build opgeslagen Inspector-waarden toe en roept meteen na het toepassen van de eigen waarden `OnAfterDeserialize` van dat script aan. Andere scripts bevatten op dat moment mogelijk nog niet hun eigen waarden. Lees daarom geen velden van andere scripts uit in `OnAfterDeserialize`.
3. Voor elk actief object wordt `Awake` uitgevoerd, gevolgd door `OnEnable` als de component is ingeschakeld.
4. Als de component is ingeschakeld, wordt `Start` vóór de eerste `Update` van het script uitgevoerd.
5. De framegebeurtenissen beginnen.

Omdat de stappen 1 en 2 voor alle scripts voltooid zijn voordat de eerste `Awake` wordt uitgevoerd, kan elk script in `Awake` veilig verwijzingen naar andere scripts gebruiken. Hun velden bevatten dan de Inspector-waarden. Ook voor een script op een inactief object vinden de stappen 1 en 2 plaats tijdens het laden, maar `Awake` wacht tot het object voor het eerst actief wordt. Bij een uitgeschakelde component op een actief object wordt `Awake` wel uitgevoerd, terwijl `OnEnable` en `Start` wachten tot de component wordt ingeschakeld. Bij het uit- en opnieuw inschakelen volgen `OnDisable` en `OnEnable`. Een tweede `Awake` of `Start` vindt nooit plaats.

Bij de constructor, veldinitialisaties en `OnAfterDeserialize` is enige voorzichtigheid nodig. Een uitzondering in deze stappen stopt de hele module (zie [Uitvoering van scripts](architecture.md#when-your-script-throws)). Houd deze stappen eenvoudig en voer het eigenlijke werk uit in `Awake` of `Start`.

Dit script logt elke stap, zodat de volgorde in het logbestand van het spel te zien is.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Uitvoering per frame [#every-frame]

Elk ingeschakeld script op een actief object ontvangt de framegebeurtenissen die het definieert.

| Gebeurtenis | Tijdstip |
| --- | --- |
| `FixedUpdate` | Nul of meer keren per frame, tijdens de simulatiestap. De stapduur hangt af van de ingestelde framerate van de speler of de verversingsfrequentie van de headset. Lees daarom `Time.fixedDeltaTime` uit in plaats van uit te gaan van 0,02 s. |
| `PostFixedUpdate` | Na elke simulatiestap, zodra het spel en alle andere scripts hun `FixedUpdate` hebben voltooid. |
| `Update` | Eenmaal per frame. |
| `PostUpdate` | Nadat het spel en alle andere scripts `Update` hebben voltooid. |
| `LateUpdate` | Eenmaal per frame, na de animatie. |
| `PostLateUpdate` | Na `LateUpdate`, zodra het spel de pose van elke speler voor dit frame heeft bepaald. Lees hier de definitieve posities van de bones en kijkpunten uit. |
| `OnInputReady` | Eenmaal per frame, zodra het spel de invoer voor dat frame heeft verzameld. |

Spelgebeurtenissen zoals `OnPlayerJoined`, `OnPropSpawned` of de ontvangst van een netwerkbericht vallen daartussen, op het moment dat het spel ze activeert. Framegebeurtenissen en de meeste spelgebeurtenissen bereiken alleen ingeschakelde scripts op actieve objecten. `OnWorldPermissionsChanged` bereikt elk script in een wereld, en trigger- en botsingsgebeurtenissen bereiken ook uitgeschakelde scripts, net als in Unity. [Gebeurtenissen](events.md) bevat alle gebeurtenissen met hun tijdstip.

Binnen één gebeurtenis is de uitvoeringsvolgorde van scripts niet vastgelegd. `[DefaultExecutionOrder]` compileert wel, maar heeft in de huidige CCK geen effect (zie [Uitvoeringsvolgorde](events.md#execution-order)).

## Uitvoering per client [#who-runs-your-code]

Elke client in de instantie laadt de wereld en alle props en avatars die de filters van de speler doorlaten. Wereldscripts draaien op elke client. Avatar- en propscripts draaien alleen waar het contentfilter Scripts van de speler dat toestaat. Elke speler stelt dit in via Settings, op het tabblad Content Filters, afzonderlijk voor avatars en props. Standaard laat het filter scripts toe op de eigen avatar en props van de speler en op die van vrienden. Een speler die geen vriend is van de drager van de avatar of de speler die de prop heeft gespawnd, ontvangt dus helemaal geen kopie van het script. Als een speler via zelfmoderatie de weergave van een avatar forceert, draaien de scripts van die avatar ongeacht het filter. Bij het geforceerd weergeven van een prop gebeurt dit niet. Werelden worden nooit gefilterd.

De maker en de speler krijgen geen melding wanneer een script is verwijderd. Op die client werkt de avatar of prop zonder dat script en kan het geen bijbehorende netwerkberichten ontvangen of verzenden. Zorg daarom dat de content er ook zonder script acceptabel uitziet en bruikbaar blijft. Als Enable Verbose Logging onder Content Filter (Experimental-instellingen) is ingeschakeld, bevat het logbestand van die speler regels zoals `Destroying WasmRuntimeBehaviour on <name>.` en `Destroying WasmVMAnchor on <name>.`

Wijzigingen in de kopie op één client komen alleen bij andere clients terecht als het script ze via [Netwerkcommunicatie](networking.md) verstuurt. Met `WasmUtils.GetOwnerContext()` kan elke kopie de eigen eigenaarscontext opvragen.

| Content | `GetOwnerContext()` op de client van de eigenaar | Op alle andere clients |
| --- | --- | --- |
| Wereld | `Any` | `Any` |
| Prop | `Self` op de client van de speler die de prop heeft gespawnd | `Other` |
| Avatar | `None` in de huidige build van het spel, ook voor de drager | `None` |

Laat bij een prop de kopie op de client van de speler die de prop heeft gespawnd de toestand bepalen en doorgeven aan de andere clients. Bij een wereld draait hetzelfde script op elke client, dus moet het script zelf een beslissende client aanwijzen. Doorgaans is dat de speler met het laagste netwerk-ID, omdat elke client op dezelfde manier tot die keuze komt (zie [Beheer van de gedeelde toestand](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` geeft in de huidige build van het spel geen echte speler terug. Baseer de keuze daar dus niet op.

Een speler die later aansluit, laadt de content opnieuw vanaf stap 1, met de Inspector-waarden. De toestand die de andere clients inmiddels hebben bereikt, komt niet automatisch mee. Laat de client van een nieuwkomer daarom de huidige toestand opvragen bij de beslissende client. In een wereld wordt `OnPlayerJoined` ook geactiveerd voor elke speler die al in de instantie aanwezig was, omdat een client de wereld laadt voordat deze verbinding met de instantie maakt. Een prop of avatar wordt pas na de aanwezigheid van die spelers geladen en ontvangt daarom voor hen geen `OnPlayerJoined`. Bouw de eerste spelerslijst op met `Player.GetAllPlayers()` in `Start`. Sla in beide gevallen spelers over die al in de lijst staan.

## Nieuwe scripts tijdens het uitvoeren [#scripts-created-while-running]

Een wereldscript kan objecten kopiëren met `Instantiate`. Het spel maakt elk script op de kopie aan met de tijdens de build opgeslagen Inspector-waarden. De actuele veldwaarden van het origineel gaan niet mee. Vervolgens worden `Awake`, `OnEnable` en `Start` uitgevoerd, net als bij elk ander script. Het origineel moet een object in de eigen content zijn. Een prefabasset uit het project is hiervoor ongeschikt.

`gameObject.AddComponent<MyScript>()` met een eigen scriptklasse leidt in de huidige build van het spel tot een uitzondering in wereld- en propscripts (de aanroep werkt alleen in de testmodus van de CCK in de editor). Voeg het script in Unity toe aan het object met de component uitgeschakeld en schakel de component in zodra deze nodig is. Dan wordt `OnEnable` uitgevoerd, gevolgd door `Start` vóór de eerstvolgende `Update`.

## Stoppen van scripts [#when-scripts-stop]

`SetActive(false)` op een object of `enabled = false` op een script roept `OnDisable` aan, waarna het script geen framegebeurtenissen meer ontvangt totdat het opnieuw wordt ingeschakeld. `Destroy` op een object in de eigen content (vanuit wereld- en propscripts) roept aan het eind van het frame `OnDisable` en `OnDestroy` aan op de scripts van dat object.

Content wordt volledig verwijderd in de volgende gevallen.

| Content | Verwijderingsmoment |
| --- | --- |
| Prop | Zodra de speler die de prop heeft gespawnd, een script via `Prop.Destroy()` of het spel zelf de prop verwijdert, en wanneer de speler de instantie verlaat. |
| Avatar | Zodra de drager van avatar wisselt of de instantie verlaat. Op de client van een andere speler ook als de avatar 60 seconden (de standaardwaarde) verborgen is gebleven vanwege de afstand of de limiet van die speler voor het aantal getoonde avatars. Zodra de avatar weer wordt weergegeven, laadt deze opnieuw vanaf stap 1. |
| Wereld | Zodra de speler de wereld verlaat, een andere instantie betreedt of de wereld herlaadt. |

Unity vernietigt dan de objecten in de content en het spel verwijdert tegelijkertijd de module. Gebruik `OnDisable` en `OnDestroy` op dat moment voor het opruimen binnen de eigen module. Berichten die nog in de verzendwachtrij staan bij het verwijderen van de module worden verworpen. Geef belangrijke informatie daarom eerder door aan andere spelers. Veldwaarden en `static`-velden verdwijnen samen met de module. Om gegevens voor het volgende bezoek te behouden, moet een wereldscript ze opslaan via [Bestandsopslag](file-storage.md).

Bij het ontladen van een wereld herstelt het spel ook de algemene instellingen die wereldscripts mogelijk hebben gewijzigd, zoals `Time.timeScale`, zwaartekracht, schaduwinstellingen, globale shaderwaarden en NavMesh-gegevens (zie [Limieten](limits.md#guards)). Bij het herladen van de wereld begint de module opnieuw bij stap 1 met de Inspector-waarden, zoals bij de eerste keer. De keuzes die een speler in het verzoek om wereldrechten heeft gemaakt, blijven wel behouden tussen bezoeken (zie [Wereldrechten](world-permissions.md)).

## Testen van de levenscyclus [#testing-the-lifecycle]

Gebruik Build & Test in het CCK-paneel om een wereld of avatar te bouwen en in ChilloutVR op de lokale client te laden. Daar gelden de regels van het spel. In de huidige build van het spel spawnt Build & Test geen props. Upload en spawn een prop om het bijbehorende script te testen. Ook in de testmodus van de CCK in de Unity-editor worden scripts uitgevoerd. Klik op het tabblad Builder van het CCK-paneel op de kleine pijl rechts van de keuzelijst Selected Content en kies Test in PlayMode. Kies in hetzelfde menu Exit PlayMode om te stoppen. De uitvoer van `Debug.Log` verschijnt in de Unity Console, maar daar draait elk script als eigenaar met volledige toegang. Daardoor is een toegangsfout of een uitzondering die een avatarscript in het spel oplevert niet zichtbaar in de editor.

Content uit Build & Test bestaat alleen op de lokale client. Een testwereld plaatst de speler alleen in een lokale testinstantie, en andere spelers ontvangen nooit een testavatar. Upload voor tests die afhangen van welke client het script uitvoert de content en betreed dezelfde instantie vanaf een tweede client, bijvoorbeeld met een tweede account of met hulp van een vriend. Een gespawnde prop geeft `Self` terug op de client van de speler die de prop spawnde en `Other` op die van de andere speler. Alleen met de tweede client is te zien wat een speler die later aansluit ziet. Met het standaardfilter Scripts draait een client van een vriend de avatar- en propscripts van de maker wel, terwijl de client van een onbekende speler dat niet doet. Test de andere kopieën vanaf de client van een vriend (of met het filter Scripts op Show). Controleer wat alle overige spelers zien vanaf de client van iemand die geen vriend is, of met het filter Scripts op Hide.

Bewaar het logbestand van het spel voordat het spel opnieuw wordt gestart, omdat het bij elke start wordt vervangen. [Compileerfouten en foutopsporing](errors-and-debugging.md) beschrijft waar het logbestand staat en welke regels van belang zijn.

## Verwante onderwerpen [#related]

[Gebeurtenissen](events.md) bevat alle gebeurtenissen en hun signaturen. [Uitvoering van scripts](architecture.md) beschrijft wat scripts onderling delen en hoe uitzonderingen worden afgehandeld. [Serialisatie](serialization.md) behandelt welke Inspector-waarden in de velden terechtkomen. [Netwerkcommunicatie](networking.md) legt uit hoe clients hun toestand onderling afstemmen.
