---
title: Niet beschikbaar
description: "Niet-beschikbare API's voor ChilloutVR WASM-scripts, het gevolg van gebruik (buildfout, aanroep zonder effect of uitzondering) en alternatieven."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

Een WASM-script kan uitsluitend gebruikmaken van Unity-typen met een binding, de ChilloutVR-API en gewone C#-code. Hieronder staan de beperkingen die het vaakst voorkomen, de gevolgen voor het script en de beschikbare alternatieven.

## Gedrag bij ontbrekende API's [#how-a-missing-api-behaves]

Unity compileert het script tegen de volledige Unity-API. Daardoor accepteert de editor ook API-elementen die in het spel ontbreken. De gevolgen hangen af van het soort beperking.

| Beperking | Gevolg |
| --- | --- |
| Het type of API-element ontbreekt in de API van de build (`Application`, `StartCoroutine`, `FindObjectOfType` en de overige API's op deze pagina) | De build mislukt met CS0103, CS0117, CS0246 of CS1061, hoewel Unity het script wel compileerde |
| Het API-element bestaat maar werkt alleen in werelden, terwijl het script op een prop of avatar draait | De aanroep compileert maar doet niets. De retourwaarde is 0, `false`, een struct met alle velden op nul, `null` (ook voor tekenreeksen en arrays van Unity-API-elementen) of een object dat niet werkelijk bestaat |
| Het API-element bestaat maar wordt niet ondersteund door het spel | De aanroep leidt in elk contenttype tot een uitzondering of doet niets, zie [API-elementen in de module zonder werkende aanroep](#in-the-module-but-not-callable) |

De [API-naslag](index.md#when-a-call-does-not-work-where-you-are) beschrijft de mogelijke uitkomsten en de foutmeldingen.

## Application, Screen, PlayerPrefs en het laden van assets [#application-screen-playerprefs-and-loading]

Voor geen van deze API's bestaat een binding. Code die ze gebruikt, veroorzaakt een buildfout.

| API | Alternatief |
| --- | --- |
| `Application.platform`, `version`, `productName` | Selecteer bij het bouwen het juiste codepad met `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP` of `_AVATAR`, of roep `WasmUtils.GetObjectContext()` aan |
| `Application.Quit`, `OpenURL` | Niet mogelijk. Het spel beheert het proces |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [Bestandsopslag](../file-storage.md) in werelden. Props en avatars hebben geen opslagmogelijkheid |
| `Screen`, `Cursor` | Niet beschikbaar. Het spel beheert het venster |
| `Resources.Load`, `AssetBundle` | Verwijs in de velden van het script naar de assets. Content kan alleen assets laden die bij de upload zijn opgenomen |
| `SceneManager`, `Scene` | Niet beschikbaar. Het spel laadt de wereldscènes zelf |

## Objecten zoeken [#finding-objects]

`GameObject.Find(string)` werkt in werelden en props en doorzoekt de actieve objecten van alle geladen scènes. De methode kan daardoor ook objecten uit andere content teruggeven, die een script wel mag uitlezen maar niet mag wijzigen. `GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType` en `DontDestroyOnLoad` ontbreken in de build. Verwijs in velden naar de benodigde objecten of zoek onder het eigen hoofdobject met `Transform.Find` en `GetComponentsInChildren<T>()`.

## Invoer in props en avatars [#input-in-props-and-avatars]

`UnityEngine.Input` werkt alleen in werelden. In props en avatars compileert elke leesaanroep en geeft deze `0`, `false` of `null` bij `Input.inputString` terug. Lees de besturing van de speler uit met [CVR-invoer](cvr-input.md), dat in elk contenttype werkt, of gebruik interactiecomponenten met UnityEvents (zie [Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md)).

## Audiomixers en AudioListener [#audio-mixers-and-audiolistener]

Voor `AudioMixer`, `AudioMixerSnapshot` en `AudioListener` bestaat geen binding. `AudioMixerGroup` komt alleen voor als de waarde van `AudioSource.outputAudioMixerGroup`. Die eigenschap is alleen in te stellen als zowel de audiobron als de mixergroep bij de eigen content hoort. Het geluid van een `AudioSource` die een wereldscript tijdens het uitvoeren toevoegt, gaat naar de uitvoer voor geluidseffecten van de wereld. Hetzelfde geldt voor de audiobron van `AudioSource.PlayClipAtPoint`.

## Coroutines en Invoke [#coroutines-and-invoke]

`StartCoroutine`, `Invoke`, `InvokeRepeating`, `Coroutine` en de `WaitFor*`-typen ontbreken in de build. Voer tijdgestuurde acties uit vanuit `Update` met een eigen timer of werk daar een kleine toestandsmachine bij.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## Beperkte ondersteuning voor UnityEngine.Rendering [#most-of-unityenginerendering]

Negen typen uit `UnityEngine.Rendering` hebben een binding: `CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup` en `SphericalHarmonicsL2`. Voor `AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` en de raytracingtypen ontbreekt een binding. Alleen wereldscripts kunnen een commandobuffer aan een camera koppelen.

## API's voor wereldscripts [#world-only-apis]

Deze API's zijn uitsluitend bruikbaar in wereldscripts. In avatars en props compileren de aanroepen wel, maar doen ze niets.

| Groep | API's |
| --- | --- |
| Objecten aanmaken | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`, constructors voor rendertexturen, alle textuurconstructors behalve de `Texture2D`-constructor met acht argumenten, `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| Gedeelde toestand | De setters van `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, de setters voor schaduwen van `QualitySettings`, NavMesh-gegevens en -links |
| GPU-bewerkingen en rechtstreeks renderen | `Graphics` (met uitzondering van één overload van `DrawMeshInstanced`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, de constructors van `RenderParams`, `Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| Audiobroninstellingen | De setters van `AudioSource.priority` en `AudioSource.spatialize` (uitlezen werkt ook in props) |
| Invoer en avatars | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

De volledige lijst staat onder [API-elementen die alleen in werelden beschikbaar zijn](unity-surface.md#world-only-members).

## API-elementen in de module zonder werkende aanroep [#in-the-module-but-not-callable]

Deze namen bestaan slechts in één van de twee omgevingen waarin het script wordt gecompileerd, of bestaan in beide maar werken niet in het spel.

| API | Gedrag in de huidige spelbuild |
| --- | --- |
| `CVR.CVRClone` (`Create`, `GetCloneRoot`, `SetPosition` en de overige API-elementen) | Bestaat in de build maar ontbreekt in Unity, waardoor een script dat deze API gebruikt niet compileert in Unity. Ook in de build ontbreekt de werking. Elke aanroep doet niets en `Create` geeft een kloon terug die niet werkelijk bestaat |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Bestaan in Unity maar ontbreken in de build, waardoor de build mislukt. Zie [CVR-camera's](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM`, `SendMessage`, `SubscribeToMessage` en de overige API-elementen) | Bestaat in de build maar ontbreekt in Unity. Elk API-element geeft `null` of `0` terug en doet niets |
| `CVR.CVRUtils.CrashVM()` | Bestaat in de build maar ontbreekt in Unity. Plaats de aanroep daarom binnen `#if CVR_SCRIPTING_ENVIRONMENT`. In het spel werkt de aanroep wel. Deze stopt alle scripts van de wereld of van de betreffende kopie van de prop of avatar op de lokale client, totdat de content opnieuw wordt geladen (zie [Limieten](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | De klasse bestaat in Unity maar ontbreekt onder die naam in de build, waardoor de build mislukt. Vang `Exception` af |
| `UnityEngine.PhysicsMaterial` | De build mislukt. Gebruik de naam uit Unity 2022, `PhysicMaterial`, die in werelden en props werkt (zie [Namen uit Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | Leiden altijd tot een uitzondering. Het spel schrijft `NotImplementedException` naar het logbestand, maar het script ontvangt een uitzondering met de melding `The method or operation is not implemented.` (bij een avatar een toegangsfout). Vang daarom `Exception` af. Gebruik `LocalPlayer.CharacterController.SetPosition` en `SetRotation` |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | Alleen beschikbaar in wereldscripts, waar aanroepen altijd dezelfde fout over de ontbrekende implementatie opleveren. Vang daarom `Exception` af. In een prop of avatar geeft `GetCurrentWorld` een object terug dat niet werkelijk bestaat en leiden `Name` en `ContentId` tot `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | Geeft een spelerobject terug dat geen werkelijke speler vertegenwoordigt, zie [Netwerkcommunicatie](../networking.md) |
| `AudioSource.SetSpatializerFloat` | Doet in geen enkel contenttype iets en geeft `false` terug. Met `GetSpatializerFloat` is de waarde wel uit te lezen. Stel ruimtelijk geluid in met `spatialBlend`, `spread`, `minDistance` en `maxDistance` |
| `GameObject.AddComponent<T>()` met een eigen klasse van het type `WasmBehaviour` | Leidt in werelden en props tot een uitzondering. In de Play Mode van Unity werkt de aanroep, waardoor de fout alleen bij een test in het spel zichtbaar wordt. Voeg de scriptinstantie in Unity toe aan het object en schakel deze op het gewenste moment in met `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | Zie [Beschikbare attributen](available-attributes.md) |

## Namen uit Unity 2022 [#unity-2022-names]

De CCK WASM-module is gebaseerd op Unity 2022 en gebruikt daardoor de oudere namen (`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` en andere), terwijl het spel op Unity 6 draait. Het spel leidt deze namen door naar de API-elementen van Unity 6, zodat `velocity`, `drag` en `angularDrag` respectievelijk `linearVelocity`, `linearDamping` en `angularDamping` aansturen. Ze werken in werelden en props met de gebruikelijke toegangsregels voor eigen content. De volledige lijst staat onder [Namen uit Unity 2022](unity-surface.md#unity-2022-names) op de pagina Beschikbare UnityEngine-API.

| Situatie | Gevolg |
| --- | --- |
| Code gebruikt een naam uit Unity 6, zoals `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode` of `PhysicsMaterial` | De build mislukt. Gebruik de naam uit Unity 2022 |
| `TMP_TextInfo.Clear` of `ClearLineInfo` | Wordt uitgevoerd maar wist niets |
| `Object.GetInstanceID` op een object uit andere content | Leidt tot een uitzondering, omdat het object bij de eigen content moet horen. Vergelijk objecten met `==` of gebruik `GetHashCode()` |
| Een van deze namen in een avatarscript | Leidt tot een uitzondering, net als elk API-element met een toegangscontrole |
| `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D` of `PointEffector2D` in een prop | De API-elementen bestaan, maar het spel behoudt deze componenten alleen in werelden. In een prop ontbreken daardoor de componenten waarop de aanroepen werken |

## API-elementen met beperkte toegang [#bound-but-restricted]

Deze API-elementen werken binnen bepaalde grenzen. Voor `Object.Destroy` en `DestroyImmediate` moet het object bij de eigen content horen. Aanroepen op objecten uit andere content mogen deze objecten alleen uitlezen. Bij prefabassets die in geen enkele scène staan, wordt elke aanroep geweigerd, ook bij uitlezen en bij `Instantiate`. Gebruik daarom voor het spawnen van kopieën in een wereld een uitgeschakeld sjabloonobject in de scène van de wereld en maak daar instanties van.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject en Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` compileert, maar heeft geen API-elementen met een binding. Een script kan daardoor de gegevens in een ScriptableObject-asset niet uitlezen. Bewaar gedeelde instellingen in `[Serializable]` `partial`-klassen of op een scriptinstantie voor instellingen (zie [Serialisatie](../serialization.md#your-own-classes-and-structs)). `Gizmos` bestaat om code met `OnDrawGizmos` te kunnen bouwen, maar elke aanroep van `Gizmos` doet niets in het spel.

## Toegang tot bestanden, het netwerk en het systeem [#files-network-and-system-access]

Er is geen bestandssysteem beschikbaar. `System.IO` compileert, maar er wordt niets naar een schijf geschreven. Bewaar gegevens in werelden met [Bestandsopslag](../file-storage.md). Ook netwerktoegang ontbreekt, met uitzondering van [Netwerkcommunicatie](../networking.md) tussen kopieën van hetzelfde script. Sockets en HTTP zijn niet beschikbaar. De wereldrechten `HttpApiAllowed` en `HttpAllowedDomains` bestaan, maar de huidige spelbuild heeft daarvoor nog geen HTTP-API.

`DateTime.UtcNow` en `Stopwatch` lezen de werkelijke klokwaarden uit. Willekeurige waarden die de runtime bij het systeem opvraagt, bijvoorbeeld voor `Guid.NewGuid()`, `RandomNumberGenerator` en standaardseeds, komen uit een generator die niet cryptografisch veilig is. Gebruik deze waarden daarom niet voor geheime gegevens. Schrijf uitvoer met `Debug.Log` naar het logbestand van het spel.

| API | Status |
| --- | --- |
| `System.Diagnostics.Process` | Geen processen beschikbaar |
| `[DllImport]` | Compileert, maar een aanroep van de methode leidt tot `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`). Er is geen native code om aan te roepen |
| `System.Reflection.Emit` | Wordt niet ondersteund door de compiler van de CCK. Gewone reflectie is uitgeschakeld tenzij deze op de `CCKWasmProjectDescriptor` wordt ingeschakeld, waardoor de module aanzienlijk groter wordt |
| `System.Threading.Thread`, `Task`, `async` | Compileren wel, maar het script heeft slechts één thread, waardoor niets parallel draait. Elke Unity- en CVR-aanroep moet vanuit de hoofdthread gebeuren |

## Gebeurtenissen die nooit worden uitgevoerd [#events-that-never-run]

Het spel roept `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized` en `OnConnectedToServer` nooit aan op een `WasmBehaviour`. Zie [Gebeurtenissen](../events.md) voor de gebeurtenissen die het spel wel aanroept.

## Overzicht van alternatieven [#summary]

| Doel | Beschikbare mogelijkheid |
| --- | --- |
| Een bestand lezen of schrijven | [Bestandsopslag](../file-storage.md) (wereld, vereist toestemming van de speler) |
| Gegevens naar andere spelers sturen | [Netwerkcommunicatie](../networking.md) |
| Toetsenbord, muis of controllers uitlezen | [CVR-invoer](cvr-input.md) in alle contenttypen, `Input` in werelden |
| Objecten spawnen tijdens het uitvoeren | `Instantiate` van een sjabloonobject in de scène van een wereld. Voor props en avatars is dit niet mogelijk |
| Wachten voordat een actie wordt uitgevoerd | Een timer in `Update` |
| De identiteit van de speler uitlezen | `Player.GetUserId()` met het wereldrecht `AccessUserIdentity` |
| Een asset laden tijdens het uitvoeren | Verwijs vóór het bouwen naar de asset in een veld |
| Code op een andere thread uitvoeren | Niet mogelijk |

## Verwante onderwerpen [#related]

[Beschikbare bindings](bindings-surface.mdx) bevat het overzicht van alle bindings. De pagina [Beschikbare UnityEngine-API](unity-surface.md) beschrijft de API-elementen die alleen in werelden werken en de bijbehorende limieten. [Rechten](../permissions.md) legt uit waarom ook een aanroep met een binding tot een uitzondering kan leiden.
