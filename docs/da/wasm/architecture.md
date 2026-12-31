---
title: Sådan kører scripts
description: Kørselsmiljøet for WASM-scripts i ChilloutVR, hvad scripts deler, hvordan objektreferencer fungerer, tidsbudgettet for hvert kald, og hvad der sker, når et script kaster en undtagelse.
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "9c9543a3a044"
---

Når du bygger en verden, en prop eller en avatar, kompilerer CCK alle dens scripts til ét WebAssembly-modul. Spillet kører modulet i en sandbox sammen med indholdet. Her gennemgås, hvad dine scripts deler, hvad de har adgang til, hvorfor objektreferencer fungerer lidt anderledes end i almindelig Unity-kode, hvor længe et kald må vare, og hvad spillet gør, når koden kaster en undtagelse.

## Ét modul pr. indholdsinstans [#one-module-per-content]

Hver indlæst kopi af en verden, en prop eller en avatar får sin egen kørende kopi af modulet.

| Indhold | Kørende kopier |
| --- | --- |
| Verden | Én på hver klient, så længe verdenen er indlæst. |
| Prop | Én pr. spawnet prop på hver klient, der indlæser den og tillader dens scripts at køre. To kopier af samme prop deler intet. |
| Avatar | Én pr. spiller, der bruger avataren, på hver klient, der indlæser spillerens avatar og tillader dens scripts at køre. |

Alle scripts i samme indhold deler modul. De kan gemme referencer til hinanden i felter, finde hinanden med `GetComponent<T>()`, kalde hinandens offentlige metoder og dele `static`-felter. Kaldene foregår udelukkende i modulet og koster derfor ikke mere end ethvert andet C#-kald. Scripts i forskelligt indhold har ingen adgang til hinanden. En prop kan ikke kalde et verdensscript, og `GetComponent<T>()` finder kun scripts af den angivne type i scriptets eget indhold.

Spillerens indholdsfilter Scripts afgør, om en avatars eller props scripts overhovedet kører på spillerens klient. Som standard kører klienten kun scripts på spillerens egne avatarer og props og på vennernes (se [Hvem kører din kode](runtime-lifecycle.md#who-runs-your-code)). Verdensscripts kører altid.

Fordi hver klient kører sin egen kopi, kører `Start` én gang på hver klient, tilfældige tal varierer mellem klienterne, og en ændring i et felt gælder kun på den klient, der har kørt koden. Beslut, hvilken klient der styrer tilstanden (se [Kørselsforløbet](runtime-lifecycle.md#who-runs-your-code)), og brug [Netværk](networking.md) til at informere de andre.

## Et scripts adgang [#what-a-script-can-reach]

Tre regler afgør, om et kald virker.

Indholdstypen afgør, hvilke dele af API'et der er tilgængelige. Verdensscripts har adgang til det hele. Propscripts og avatarscripts har adgang til et mindre udvalg, som udelader oprettelse af objekter, globale indstillinger, input og de verdenstjenester, der er anført nedenfor. Et kald til et af disse medlemmer fra en prop eller avatar kan kompileres og indlæses, men har ingen virkning ved kørsel.

Ejerskabsreglen afgør, hvilke objekter du må ændre. De fleste læsemetoder virker på ethvert objekt, scriptet kan få en reference til, men skrivemetoder og andre metoder, der ændrer noget, virker kun på objekter i scriptets eget indhold. [Tilladelser og adgangskontrol](permissions.md) forklarer reglen og den undtagelse, der udløses, hvis den overtrædes.

Avatarscripts er et særtilfælde i det aktuelle spilbuild. Alle medlemmer, der kontrollerer ejerskab, kaster en undtagelse for avatarscripts, hvilket gælder næsten alle Unity-medlemmer. Se [Avatarscripts](permissions.md#avatar-scripts).

### Kald forbeholdt verdensscripts [#what-only-world-scripts-can-call]

| Gruppe | Medlemmer |
| --- | --- |
| Input og GPU-beregninger | `Input`, `Graphics` (props beholder overbelastningen af `Graphics.DrawMeshInstanced` med tolv argumenter, der ender med `Camera`, `LightProbeUsage` og `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Oprettelse af objekter | `Object.Instantiate`, `GameObject.AddComponent` til Unity-komponenter og konstruktører som `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, de fleste overbelastninger af `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globale indstillinger | Skrivemetoder i `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skyggeindstillingerne i `QualitySettings`, `Random.InitState`, NavMesh-data og -forbindelser, `NavMeshSurface.BuildNavMesh`. |
| Rendering efter behov | `Camera.Render` og dens varianter, kameraers kommandobuffere, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` og `GetData`. |
| CVR-tjenester | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Hvis du tilføjer et af dine egne scripts med `gameObject.AddComponent<MyScript>()` i et verdensscript eller propscript i det aktuelle spilbuild, kaster kaldet en undtagelse, og loggen viser `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Tilføj scriptet til objektet i Unity, eventuelt deaktiveret, og aktivér det fra koden. Se [bindingskataloget](api/bindings-surface.mdx) for oplysninger om de enkelte typer.

Et kald forbeholdt verdener returnerer en standardværdi i en prop eller avatar, f.eks. `0`, `false`, en nulvektor eller `null`. Hvis det returnerer et objekt, får scriptet en objektreference, der ikke er `null`, men som ikke peger på noget brugbart. Første kald på referencen fejler eller bruger det forkerte objekt. Hold sådanne kald ude af builds til props og avatarer med `#if CVR_SCRIPTING_CONTEXT_WORLD` (se [Udvikling af et WASM-script](authoring.md#compile-defines)), så du ikke behøver at kontrollere resultatet.

## Objektreferencer [#object-references-are-handles]

En `GameObject`, `Transform`, `Player` eller et andet spilobjekt i scriptet repræsenteres som en lille reference, som spillet slår op ved hvert kald. Det har tre konsekvenser.

`obj == null` og `if (obj)` spørger spillet, om objektet stadig findes. Når objektet er destrueret, er `obj == null` derfor sand, og `if (obj)` er falsk, ligesom i Unity. `obj is null`, `obj?.Member` og `obj ?? other` kontrollerer kun C#-referencen og registrerer ikke, at et objekt er destrueret. Hver brug af `== null` på et spilobjekt kræver et kald til spillet, så undgå at gøre det tusindvis af gange pr. billede.

To referencer til samme objekt er lig med hinanden ved sammenligning med `==`, selv om de stammer fra forskellige kald. `ReferenceEquals` kan ikke bruges til det.

En reference har kun betydning i det kørende modul, der modtog den. Gem den ikke med `FileStorage`, og send ikke dens værdi i en netværksbesked. En anden klient, eller samme klient efter genindlæsning, har andre referencer. Send i stedet en stabil værdi som `player.GetNetworkId()`, indekset for et underordnet objekt eller et indeks i et arrayfelt.

Dette prop- eller verdensscript beholder en `Player` under kørsel og sender kun spillerens netværks-id.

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

## Én tråd og ét kald ad gangen [#one-thread-one-call-at-a-time]

Spillet kalder modulet fra Unitys hovedtråd ét kald ad gangen, og modulet har ingen egne tråde. Du behøver aldrig en lås, men kan heller ikke vente inde i et kald. `StartCoroutine`, `Invoke` og `InvokeRepeating` findes ikke og giver kompileringsfejl. En `async`-metode, der skal vente ved et `await`, bliver ikke genoptaget senere, fordi spillet kun kører modulet, når det sender en hændelse. Fordel i stedet arbejdet over flere billeder fra `Update` med egne timere.

Alle bundne kald kontrollerer, at de kører på hovedtråden, og kaster ellers `InvalidOperationException` med meddelelsen `<member> must be called from the main thread.` Det sker ikke ved normal kode i hændelsesmetoder.

## Tidsbudget [#the-time-budget]

Hvert kald til modulet, f.eks. ét `Update` til alle dine scripts eller én triggerhændelse, har en tidsgrænse. Grænsen beregnes ud fra et budget, der løbende fyldes op.

| | Verden | Prop eller avatar |
| --- | --- | --- |
| Længste enkeltkald | 200 ms | 50 ms |
| Korteste grænse ved opbrugt budget | 10 ms | 2 ms |
| Genopfyldning af budget | 200 ms pr. sekund | 50 ms pr. sekund |
| Budgettets størrelse | 10 s | 0,5 s |

Et verdensscript kan derfor i gennemsnit bruge 20 % af den faktiske tid, mens et propscript eller avatarscript kan bruge 5 %. Inden indholdets første billede er kørt, må et kald bruge hele budgettet, så der er mere tid til indlæsning og de første `Start`-kald. Tiden måles fra spillet kalder modulet, til modulet returnerer, så tid brugt i kald til spillet tæller også med. Se [Grænser](limits.md#compute-budget) for yderligere oplysninger.

Hvis et kald overskrider sin tidsgrænse, afbryder spillet det straks. Intet efter det punkt køres, hverken `catch` eller `finally`, og de scripts, der endnu ikke har fået deres tur i kaldet, springes over. Spillet skriver en `TrapException` til loggen og fortsætter med at sende hændelser, men et modul, der er stoppet midt i koden, kan ikke fortsætte. Alle efterfølgende kald til indholdet fejler straks med endnu en `TrapException`, så ingen af dets scripts kører igen, før indholdet genindlæses. Betragt tidsgrænsen som en absolut grænse, da en overskridelse har større konsekvenser end et oversprunget billede. Hvis grænsen nås, mens spillet opretter scripts og anvender deres værdier fra Inspector, holder spillet også op med at sende hændelser (se nedenfor).

## Undtagelser i scripts [#when-your-script-throws]

Hvad der sker med en undtagelse, som scriptet ikke fanger, afhænger af, hvor den kastes.

| Hvor undtagelsen kastes | Virkning |
| --- | --- |
| En enkelt hændelse som `Start`, `OnTriggerEnter` eller en metode, som en knap kalder | Kaldet afsluttes, modulet skriver undtagelsen til loggen som en fejl, og scriptet fortsætter med at køre. |
| En hændelse pr. billede som `Update`, `LateUpdate`, `FixedUpdate` eller en `Post`-hændelse, eller en hændelse, der går til alle scripts på én gang, som `OnPlayerJoined`, `OnPropSpawned` eller `OnInputReady` | Kaldet afsluttes for alle scripts på én gang. Scripts, der endnu ikke har fået deres tur, springer hændelsen over i dette billede (se [Kørselsrækkefølge](events.md#execution-order)). Alle kører igen næste gang. |
| En konstruktør, en feltinitialisering eller `OnAfterDeserialize` | Hele modulet stopper. Loggen viser `WasmVM threw a trap exception:`, og ingen scripts i indholdet modtager flere hændelser, før indholdet genindlæses. |

Komponenterne forbliver aktiveret i alle tilfælde, og spillerne får ingen besked. Brug selv `try` og `catch` omkring kode, der kan fejle, og hold konstruktører og feltinitialiseringer enkle. Foretag opsætning i `Awake` eller `Start`.

Når et kald til spillet fejler, f.eks. ved skrivning til et objekt, der ikke tilhører dit indhold, skriver spillet `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` til loggen og kaster derefter en undtagelse i scriptet. I det aktuelle spilbuild er denne undtagelse altid en `WasmScripting.WasmRemoteException`, uanset hvilken undtagelse spillet kastede. En `catch (WasmAccessDeniedException)` ville derfor aldrig fange den, og koden kan endda ikke bygges. I WASM-buildet findes klassen ikke i navnerummet `WasmScripting`, så CCK-buildet fejler med `CS0246`. `WasmRemoteException` findes kun i modulet, så Unitys egen kompilering fejler, hvis typen nævnes. Fang `Exception`, og læs meddelelsen fra spillet, f.eks. `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` I et Debug-build når hver undtagelse fra en `try`-blok frem til din `catch` indpakket i en anden undtagelse (se [Buildforløbet](build-pipeline.md#debug-and-release-builds)). Læs derfor `e.GetBaseException()`, som giver samme undtagelse i begge builds.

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

Hvis du bevidst vil stoppe modulet, så kald `CVR.CVRUtils.CrashVM()`. Spillet skriver `Purposely crashing the WasmVM.` til loggen og sender ikke flere hændelser til indholdet. Klassen findes kun i modulet og ikke i Unity-editoren, så placér kaldet inden for `#if CVR_SCRIPTING_ENVIRONMENT`.

## Refleksion er slået fra [#reflection-is-off]

CCK fjerner metadata til refleksion fra modulet under build for at holde det lille. Kode, der slår typer eller medlemmer op efter navn under kørsel, som `Type.GetType`, `GetMethod` eller `Activator.CreateInstance`, virker ikke. Brug i stedet en `switch`-sætning eller en tabel med delegater, eller slå Enable Reflection til på projektbeskrivelsen og acceptér et betydeligt større modul (se [Buildforløbet](build-pipeline.md#project-descriptor)).

## Relaterede sider [#related]

[Kørselsforløbet](runtime-lifecycle.md) gennemgår, hvornår de enkelte dele af scriptet kører, [Tilladelser og adgangskontrol](permissions.md) beskriver ejerskabsreglen, [Hændelser](events.md) viser alle de hændelser, scriptet kan modtage, og [Grænser](limits.md) angiver værdierne for tid, lagring og netværk.
