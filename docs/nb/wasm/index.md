---
title: WASM-skripting
description: Slik kjører ChilloutVR C#-skript som WebAssembly i en sandkasse med Wasmtime. Her finner du også arkitekturen, veiledning i skriptskriving, tillatelser, API-referansen og eksempler.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR kjører C#-skriptene dine som WebAssembly-moduler i det innebygde kjøremiljøet Wasmtime. CCK kompilerer dem med NativeAOT-verktøykjeden fra forhåndsversjonen av .NET 10 og med WASI SDK 25. Klienten laster inn én modul per innholdsrot, altså én per verden, rekvisitt eller avatar. Verdener har tilgang til hele API-et. Rekvisitter og avatarer får et mindre API uten objektoppretting, globale innstillinger og verdenstjenester.

Denne delen tar utgangspunkt i CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86) og spillbygget public-scripting 2026-11-28 (bygg 27001621).

> WASM-innhold kjører allerede på public-scripting-grenen, som følger den stabile utgivelsen, og på public-nightly. WASM-versjonen av CCK som brukes til å bygge innholdet, er fortsatt under lukket testing. Planen er at WASM skal erstatte Lua-skripting i CVR. Både API-et og verktøykjeden endrer seg fortsatt mellom CCK-utgivelsene.

## Verdensskript, rekvisittskript og avatarskript

| | Verden | Rekvisitt | Avatar |
| --- | --- | --- | --- |
| Vertens lenker | Verdenslenker | Rekvisittlenker | Rekvisittlenker |
| Beregningsbudsjett per kall | 10 til 200 ms | 2 til 50 ms | 2 til 50 ms |
| Objektoppretting med `Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D` og `new RenderTexture` | Ja | Nei | Nei |
| Globale innstillinger for gjengivelse, fysikk, tid og kvalitet | Ja | Nei | Nei |
| `Input`, compute-shadere, `Graphics` | Ja | Nei | Nei |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Ja | Nei | Nei |
| API-ene Player, Prop, Portal, Networking og LocalPlayer | Ja | Ja | Bare medlemmer uten tilgangskontroll (lesemetodene og `Networking`) |
| Unity-medlemmer med tilgangskontroll (nesten alle, inkludert `transform.position`) | Ja | Ja, for mål som tilgangskontrollen gir tilgang til | Nei, de kaster unntak |
| Eierkontekst | `Any` | `Self` hos spilleren som satte ut objektet, `Other` hos de andre | `None` i dette bygget |

Et kall som bare virker i verdener, kompileres og lastes inn som vanlig i en rekvisitt eller avatar, men gjør ingenting. I det gjeldende spillbygget har avatarer enda strengere begrensninger. Avatarskript får et unntak fra alle medlemmer med tilgangskontroll. Det gjelder alle Unity-medlemmer unntatt `Debug.Log*`, `Object.ToString` og `Object.GetHashCode`. Rundt 137 bundne medlemmer fungerer i en avatar, for det meste lesemetoder i CVR. Se [Arkitektur](architecture.md) og [Tillatelser](permissions.md).

Skal du skrive et rekvisittskript, kan du begynne med [veiledningen i rekvisittskripting](/wasm/prop-scripting/). Der ser du hvilke kall en rekvisitt kan gjøre, hvordan du sikter og gjør strålekast fra spillerens synspunkt, hvordan du leser museklikk, og hvilke kall som ikke gjør noe og heller ikke gir en feilmelding.

## Før du skriver kode

Bygget kan lykkes selv om du bruker et Unity-medlem uten binding eller et medlem som bare fungerer i verdener. Da får du tilbake `0`, `false`, en nullvektor eller et håndtak som har en annen verdi enn `null`, men som feiler første gang du bruker det. Ingen av tilfellene logger en feil. Slå opp hvert medlem i [typereferansen](/wasm/api/types/) eller [bindingsoversikten](/wasm/api/bindings-surface/) før du tar det i bruk. Les også siden for innholdstypen din, siden oppførselen kan avvike fra det du er vant til i Unity. Tabellen dekker feilene folk og KI-assistenter gjør oftest.

| Spørsmål | Svar i det gjeldende spillbygget |
| --- | --- |
| Kan en rekvisitt lese inndata fra mus eller tastatur? | `UnityEngine.Input` virker bare i verdener. Bruk `CVR.CVRInput`. I skrivebordsmodus er venstre museknapp `InteractRight` og høyre museknapp `GripRight`. Se [CVR-inndata](/wasm/api/cvr-input/). |
| Utløses `OnMouseDown` og de andre `OnMouse*`-hendelsene? | Nei, de utløses ikke for noen innholdstype. Se [Hendelser](/wasm/events/). |
| Kan en rekvisitt gjøre strålekast? | Ja. Alle fysikkspørringene i `Physics` har bindinger for rekvisitter, inkludert de overlastede variantene som tar `Ray` og `QueryTriggerInteraction`. Bare verdener kan endre `Physics.gravity`. |
| Hvor sikter en rekvisitt fra? | Bruk `Camera.main`, som du bare kan lese. Om nødvendig kan du bruke `LocalPlayer.PlayerObject.GetViewPoint()`. |
| Hvem kjører koden som leser inndata? | Alle klienter kjører skriptet. Les bare inndata når `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` er sant. Det gjelder bare spilleren som satte ut objektet. |
| Kan en rekvisitt opprette objekter eller legge til komponenter? | Nei. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og alle teksturkonstruktørene er stubber i rekvisitter. Bygg alt inn i rekvisitten og slå det av og på ved behov. Små verdiobjekter som `new MaterialPropertyBlock()` og `new Keyframe(...)` fungerer. |
| Hvilke kall kan et avatarskript gjøre? | Bare kall til medlemmer uten tilgangskontroll. Det gjelder lesemetodene i CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` og lesemetodene i `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` og `Debug.Log*`. Alt annet, inkludert `transform.position` og `SetActive`, kaster `WasmAccessDeniedException` i det gjeldende spillbygget. `GetOwnerContext()` gir `None`, og meldinger fra skriptkopien hos den som bruker avataren, når aldri de andre klientene. Legg derfor synlig logikk eller nettverkslogikk i en rekvisitt som er festet til avataren. Se [Slå tilbehør av og på](/wasm/examples/avatar/accessory-toggle/). |
| Fungerer `Rigidbody.velocity`? | Nei. Det gjeldende spillbygget har fjernet bindingene til navnene fra Unity 2022 som CCK-modulen fortsatt tilbyr (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` og rundt 110 til). Navnene fra Unity 6, som `linearVelocity`, mangler også bindinger. Kallene kompileres, men gjør ingenting og returnerer standardverdier, også i verdener. Les hastigheten med `rb.GetPointVelocity(rb.worldCenterOfMass)` og endre den med `AddForce(..., ForceMode.VelocityChange)`. Se [Utilgjengelige API-er](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Kan et skript styre en CVR Wheel Hub Controller? | Kjøretøykomponentene i CCK har ingen direkte WASM-bindinger. Styr inndataene via en Animator, les hastigheten via en CVR Parameter Stream, eller styr `WheelCollider` selv. Se [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Kan en verden lagre filer? | Ja, med `FileStorage` når brukeren har gitt `FileStorageApiAllowed`. I det gjeldende spillbygget trenger du også `FileStorageReadRawFiles` for å opprette en fil. Testmodus i editoren bruker nyere lagringskode som skjuler problemet. Se [Fillagring](/wasm/file-storage/#differences-in-the-current-game-build). |
| Får spillere som kommer inn senere, tidligere nettverksmeldinger? | Nei. Be eieren om gjeldende tilstand i `Start`. Se [Nettverk](/wasm/networking/). |

## Les sidene som ren tekst

Du finner en Markdown-kopi ved å legge `.md` til adressen til siden, for eksempel https://cvr.wiki/wasm/events.md eller https://cvr.wiki/wasm/prop-scripting.md. Du får samme kopi hvis du ber om den vanlige adressen med `Accept: text/markdown`. https://cvr.wiki/llms.txt lister opp alle sidene, og https://cvr.wiki/wasm/llms-full.txt og https://cvr.wiki/wasm/api/llms-full.txt samler hele deler i én fil hver. Bruk disse hvis verktøyet ditt bare gir et sammendrag av den viste siden eller utelater kodeblokkene.

## Slik er delen organisert

### Start her

Med [Hurtigstart](/wasm/quickstart/) får du et "Hello, world!"-skript i gang på fem minutter. Hvis du vil ha hjelp av et KI-verktøy, kan du lese [Skriptskriving med KI](/wasm/ai-assisted-authoring/) og bruke [Instruksjonsbyggeren](/wasm/prompt-builder/).

### Begreper

| Side | Innhold |
| --- | --- |
| [API-konvensjoner](/wasm/api-conventions/) | Metodebasert API, navnerom og navngiving. |
| [Arkitektur](/wasm/architecture/) | Hvordan Wasmtime er koblet til spillet, verdenslenkeren og rekvisittlenkeren, og én Store per innholdsrot. |
| [Livssyklusen til skript](/wasm/runtime-lifecycle/) | Innlasting, instansiering, utsending av hendelser og opprydding. |
| [Skriptskriving](/wasm/authoring/) | Arv fra `WasmBehaviour`, gjenkjenning av hendelser og `CCKWasmProjectDescriptor`. |
| [Hendelser](/wasm/events/) | Unity-hendelser, fysikkhendelser og spillhendelser. |
| [Tillatelser](/wasm/permissions/) | Fordelingen mellom lenkerne og kontroller av eier og tilgangsområde. |
| [Verdenstillatelser](/wasm/world-permissions/) | Tilganger brukeren godkjenner (identitet, lagring og HTTP-domener). |
| [Serialisering](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` og standardverdier. |
| [Grenser](/wasm/limits/) | Beregningsbudsjett, grensekontroller og kvoter. |
| [Omkobling av Unity-hendelser](/wasm/unity-events-rewiring/) | Hvordan `Button.onClick` når skriptet ditt. |

Hvis noe går galt, kan du slå opp i [Problemløsing](/wasm/troubleshooting/) eller [Kompileringsfeil og feilsøking](/wasm/errors-and-debugging/), eller bruke [validatoren](/wasm/validator/). Kommer du fra VRChat, kan du lese [Oversikt for deg som bruker UdonSharp](/wasm/udonsharp-mapping/).

### Bygging

[Byggeprosessen](/wasm/build-pipeline/) forklarer den genererte filen `WasmModule.csproj`, steget `dotnet publish` og hvordan verktøyene installeres ved behov.

### Inn- og utdata

[Nettverk](/wasm/networking/) forklarer `SendType`, samling av meldinger i puljer, budsjetter og testkall. [Fillagring](/wasm/file-storage/) forklarer nøkkelverdilageret og lagringskvoten hver verden har.

### Ytelse

[Ytelse](/wasm/performance/) tar for seg kostnaden ved kall mellom gjest og vert, bufring, samling av arbeid i puljer og hvordan du holder antallet minneallokeringer nede.

### API-referanse

Start med [API-oversikten](/wasm/api/).

| Side | Innhold |
| --- | --- |
| [Bindingsoversikt](/wasm/api/bindings-surface/) | Alle Unity-typer med bindinger. Typer som bare er tilgjengelige i verdener, er merket. |
| [CVR-vertsfunksjoner](/wasm/api/cvr-bindings/) | Importmodulen `CVR`, blant annet `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Bevegelse og fysikk for den lokale spilleren. |
| [Tilgjengelige UnityEngine-kall](/wasm/api/unity-surface/) | Hvordan Unity-bindingene genereres, fordeles og kontrolleres. |
| [Utilgjengelige API-er](/wasm/api/not-exposed/) | Hva som mangler i sandkassen, og hva du kan bruke i stedet. |

### Eksempler

På [eksempelsiden](/wasm/examples/) finner du kontekstpakker for [avatarer](/wasm/examples/avatar/), [rekvisitter](/wasm/examples/prop/) og [verdener](/wasm/examples/world/), samt [porteringer fra UdonSharp](/wasm/examples/ports/). Skript fra andre innholdsskapere er samlet under [Eksempler fra fellesskapet](/wasm/community-examples/).

## Referansekilder

I spillet ligger vertens kjøremiljø i navnerommet `WasmScripting` i `Assembly-CSharp.dll` (VM-en, bindingene og grensekontrollene) og i `ABI_RC.Systems.WasmScripting` (koblingen til innholdsinnlasting og tillatelsessiden). De genererte Unity-bindingene ligger under `WasmScripting.Bindings.*`.

I CCK kompileres editor- og byggekoden inn i `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). Kopien av kjøremiljøet, attributter, enumer, stubber og bindinger kompileres inn i `Assembly-CSharp.dll`, hovedsakelig i navnerommene `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` og `CVR`.

Wasmtime følger med CCK i `Assets/CVR.CCK.Wasm/Wasmtime/`, som `CVR.Wasmtime.dll` med plattformspesifikke kjøremiljøer for `win-x64` og `android-aarch64`.
