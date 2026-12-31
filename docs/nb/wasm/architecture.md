---
title: Kjøring av skript
description: "Kjøremiljøet for WASM-skript i ChilloutVR, hva skriptene deler, hvorfor objektreferanser er håndtak, tidsbudsjett per kall og unntak."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

Når du bygger en verden, en prop eller en avatar, kompilerer CCK alle skriptene i innholdet til én WebAssembly-modul. Spillet kjører modulen i en sandkasse ved siden av innholdet. Denne siden beskriver hva skriptene deler og har tilgang til, hvorfor objektreferanser oppfører seg litt annerledes enn i vanlig Unity-kode, hvor lenge et kall kan vare, og hva spillet gjør når koden kaster unntak.

## Én modul per innhold [#one-module-per-content]

Hver innlastede kopi av en verden, en prop eller en avatar får sin egen kjørende kopi av modulen.

| Innhold | Kjørende kopier |
| --- | --- |
| Verden | Én på hver klient, så lenge verdenen er innlastet. |
| Prop | Én for hver prop som settes ut, på hver klient som laster den inn og lar skriptene kjøre. To kopier av samme prop deler ingenting. |
| Avatar | Én for hver spiller som bruker avataren, på hver klient som laster inn spillerens avatar og lar skriptene kjøre. |

Alle skriptene i ett og samme innhold deler modul. De kan lagre referanser til hverandre i felt, finne hverandre med `GetComponent<T>()`, kalle hverandres offentlige metoder og dele `static`-felt. Slike kall foregår i modulen og koster dermed ikke mer enn andre C#-kall. Skript i forskjellig innhold har ikke tilgang til hverandre. En prop kan ikke kalle et verdensskript, og `GetComponent<T>()` for en skripttype finner bare skript i ditt eget innhold.

Innholdsfilteret Scripts hos en spiller avgjør om skriptene på en avatar eller prop i det hele tatt kjører på spillerens klient. Som standard kjører klienten bare skript på spillerens egen avatar og egne propper, samt på vennenes avatarer og propper (se [Hvem som kjører koden](runtime-lifecycle.md#who-runs-your-code)). Verdensskript kjører alltid.

Siden hver klient kjører sin egen kopi, kjører `Start` én gang på hver klient, tilfeldige tall varierer mellom klientene, og endringer i felt gjelder bare klienten som kjørte koden. Bestem hvilken klient som skal ha styringsrett (se [Livssyklusen til skript](runtime-lifecycle.md#who-runs-your-code)), og bruk [Nettverk](networking.md) til å informere de andre klientene.

## Tilgang fra skript [#what-a-script-can-reach]

Tre regler avgjør om et kall fungerer.

Innholdstypen avgjør hvilke API-er som er tilgjengelige. Verdensskript har tilgang til alle. Prop- og avatarskript har et mindre utvalg, som utelater objektoppretting, globale innstillinger, inndata og verdenstjenestene oppført nedenfor. Kall til disse fra en prop eller avatar kompileres og lastes inn, men har ingen virkning.

Regelen for eierskap avgjør hvilke objekter du kan endre. De fleste lesemetoder fungerer på alle objekter du kan få en referanse til, men settere og metoder som endrer noe, fungerer bare på objekter i ditt eget innhold. [Hva et skript har tilgang til](permissions.md) forklarer regelen og hvilket unntak skriptet får hvis den brytes.

Avatarskript er et særtilfelle i gjeldende spillbuild. Alle medlemmer som kontrollerer eierskapet, kaster unntak i slike skript. Dette gjelder nesten alle Unity-medlemmer. Se [Avatarskript](permissions.md#avatar-scripts).

### Kall som bare fungerer i verdensskript [#what-only-world-scripts-can-call]

| Gruppe | Medlemmer |
| --- | --- |
| Inndata og GPU-arbeid | `Input`, `Graphics` (propper beholder den overlastede varianten av `Graphics.DrawMeshInstanced` med tolv argumenter som slutter med `Camera`, `LightProbeUsage` og `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| Objektoppretting | `Object.Instantiate`, `GameObject.AddComponent` for Unity-komponenter og konstruktører som `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture`, de fleste overlastede variantene av `new Texture2D`, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| Globale innstillinger | Settere på `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, skyggeinnstillingene på `QualitySettings`, `Random.InitState`, NavMesh-data og -forbindelser, `NavMeshSurface.BuildNavMesh`. |
| Gjengivelse ved behov | `Camera.Render` og variantene av denne, kommandobuffere for kameraer, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData` og `GetData`. |
| CVR-tjenester | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

Forsøk på å legge til et av dine egne skript med `gameObject.AddComponent<MyScript>()` kaster unntak i verdens- og propskript i gjeldende spillbuild, og loggen viser `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` Legg skriptet på objektet i Unity, deaktiver det om nødvendig og aktiver det fra koden. [Bindingsoversikten](api/bindings-surface.mdx) viser detaljene for hver type.

Et kall som bare gjelder verdener, returnerer en standardverdi som `0`, `false`, en nullvektor eller `null` i propper og avatarer. Hvis kallet returnerer et objekt, får skriptet en objektreferanse som ikke er `null`, men som ikke peker på noe brukbart. Det første kallet på referansen feiler eller påvirker feil objekt. Bruk `#if CVR_SCRIPTING_CONTEXT_WORLD` (se [Skriptskriving](authoring.md#compile-defines)) til å utelate slike kall fra builds for propper og avatarer fremfor å sjekke returverdien.

## Objektreferanser som håndtak [#object-references-are-handles]

Et spillobjekt av typen `GameObject`, `Transform`, `Player` eller en annen type i skriptet er representert med et lite håndtak som spillet slår opp ved hvert kall. Dette har tre følger.

`obj == null` og `if (obj)` spør spillet om objektet fortsatt finnes. Når objektet er ødelagt, er `obj == null` derfor sann og `if (obj)` usann, akkurat som i Unity. `obj is null`, `obj?.Member` og `obj ?? other` undersøker bare C#-referansen og oppdager dermed ikke at objektet er ødelagt. Hver `== null` på et spillobjekt er et kall til spillet, så unngå å kjøre denne testen tusenvis av ganger per bilde.

To referanser til samme objekt regnes som like med `==`, selv om de kom fra forskjellige kall. `ReferenceEquals` fungerer ikke til dette.

Et håndtak har bare betydning i den kjørende modulen som mottok det. Unngå å lagre det med `FileStorage` eller å sende verdien i en nettverksmelding. Andre klienter, og samme klient etter ny innlasting, har andre håndtak. Send heller en stabil verdi som `player.GetNetworkId()`, indeksen til et underordnet objekt eller en indeks i et tabellfelt.

Dette prop- eller verdensskriptet beholder en `Player` mens det kjører, og sender bare spillerens nettverks-ID:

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

## Én tråd med ett kall om gangen [#one-thread-one-call-at-a-time]

Spillet kaller modulen fra Unitys hovedtråd, ett kall om gangen, og modulen har ingen egne tråder. Du trenger aldri en lås, men kan heller ikke vente inne i et kall. `StartCoroutine`, `Invoke` og `InvokeRepeating` finnes ikke og gir kompileringsfeil. En `async`-metode som må vente ved en `await`, har heller ingen mekanisme som gjenopptar den senere, fordi spillet bare kjører modulen når det sender en hendelse. Fordel arbeidet over flere bilder fra `Update` med egne tidsur.

Hvert kall med binding kontrollerer at det kjøres på hovedtråden, og kaster ellers `InvalidOperationException` med meldingen `<member> must be called from the main thread.` Dette skjer ikke i vanlig hendelseskode.

## Tidsbudsjett [#the-time-budget]

Hvert kall til modulen, for eksempel én `Update` for alle skriptene eller én triggerhendelse, har en tidsgrense. Grensen beregnes ut fra et budsjett som fylles opp over tid.

| | Verden | Prop eller avatar |
| --- | --- | --- |
| Lengste enkeltkall | 200 ms | 50 ms |
| Korteste tidsgrense når budsjettet er oppbrukt | 10 ms | 2 ms |
| Påfyll av budsjett | 200 ms per sekund | 50 ms per sekund |
| Budsjettstørrelse | 10 s | 0,5 s |

Et verdensskript kan dermed i gjennomsnitt bruke 20 % av den faktiske tiden, mens et prop- eller avatarskript kan bruke 5 %. Før det første bildet for innholdet er kjørt, kan et kall bruke hele budsjettet, slik at innlasting og de første `Start`-kallene får mer tid. Tiden regnes fra spillet går inn i modulen til kallet returnerer, så tid brukt i kall til spillet teller også med. Se [Grenser](limits.md#compute-budget) for detaljer.

Når et kall overskrider tidsgrensen, avbryter spillet det umiddelbart. Ingen etterfølgende kode kjøres, verken `catch` eller `finally`, og skriptene som ennå ikke har fått sin tur i kallet, går glipp av det. Spillet logger en `TrapException` og fortsetter å sende hendelser, men en modul som avbrytes midt i koden, gjenopptar ikke kjøringen. Alle senere kall til innholdet feiler umiddelbart med en ny `TrapException`, og ingen av skriptene kjører igjen før innholdet lastes inn på nytt. Grensen er et absolutt tak. En overskridelse innebærer mer enn at ett bilde hoppes over. Hvis grensen nås mens spillet oppretter skriptene og setter verdiene fra Inspector, slutter spillet også å sende hendelser (se nedenfor).

## Unntak i skriptet [#when-your-script-throws]

Hva som skjer med et unntak du ikke fanger opp, avhenger av hvor det oppstår.

| Hvor unntaket oppstår | Hva som skjer |
| --- | --- |
| En enkelt hendelse som `Start`, `OnTriggerEnter` eller en metode som en knapp kaller | Kallet avsluttes, modulen logger unntaket som en feil, og skriptet fortsetter å kjøre. |
| En hendelse per bilde som `Update`, `LateUpdate`, `FixedUpdate` eller en `Post`-hendelse, eller en hendelse som sendes til alle skriptene samtidig, som `OnPlayerJoined`, `OnPropSpawned` eller `OnInputReady` | Kallet avsluttes for alle skriptene samtidig. De som ennå ikke har fått tur, går glipp av hendelsen for dette bildet (se [Kjørerekkefølge](events.md#execution-order)). Alt kjører igjen neste gang. |
| En konstruktør, en feltinitialisator eller `OnAfterDeserialize` | Hele modulen stopper. Loggen viser `WasmVM threw a trap exception:`, og ingen skript i innholdet mottar nye hendelser før innholdet lastes inn på nytt. |

Komponentene forblir aktiverte i alle tilfellene, og spillerne får ingen melding. Bruk `try` og `catch` rundt kode som kan kaste unntak, og hold konstruktører og feltinitialisatorer enkle. Gjør oppsettet i `Awake` eller `Start`.

Når et kall til spillet feiler, for eksempel ved skriving til et objekt du ikke eier, logger spillet `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` og kaster deretter et unntak i skriptet. I gjeldende spillbuild er dette alltid en `WasmScripting.WasmRemoteException`, uansett hvilket unntak spillet kastet, så en `catch (WasmAccessDeniedException)` ville aldri fange det opp. Koden kan heller ikke bygges, fordi klassen ikke ligger i navnerommet `WasmScripting` i WASM-builden, slik at CCK-builden feiler med `CS0246`. `WasmRemoteException` finnes bare i modulen, så Unitys egen kompilering feiler hvis du bruker navnet. Fang opp `Exception` og les meldingen, som er den opprinnelige meldingen fra spillet, for eksempel `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` I en Debug-build når alle unntak i en `try`-blokk frem til `catch` innpakket i et annet unntak (se [Bygging](build-pipeline.md#debug-and-release-builds)). Les derfor `e.GetBaseException()`, som er det samme unntaket i begge builds:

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

Hvis du vil stoppe modulen med vilje, kall `CVR.CVRUtils.CrashVM()`. Spillet logger `Purposely crashing the WasmVM.` og slutter å sende hendelser til innholdet. Siden klassen bare finnes i modulen og ikke i Unity-editoren, må kallet ligge i `#if CVR_SCRIPTING_ENVIRONMENT`.

## Refleksjon [#reflection-is-off]

CCK bygger modulen uten metadata for refleksjon for å holde den liten. Kode som slår opp typer eller medlemmer etter navn under kjøring, som `Type.GetType`, `GetMethod` eller `Activator.CreateInstance`, fungerer dermed ikke. Bruk en `switch` eller en tabell med delegater, eller aktiver Enable Reflection i prosjektbeskrivelsen hvis du kan godta en betydelig større modul (se [Bygging](build-pipeline.md#project-descriptor)).

## Relatert [#related]

[Livssyklusen til skript](runtime-lifecycle.md) beskriver når hver del av skriptet kjører, [Hva et skript har tilgang til](permissions.md) beskriver regelen for eierskap, [Hendelser](events.md) dekker alle hendelsene skriptet kan motta, og [Grenser](limits.md) angir grensene for tid, lagring og nettverk.
