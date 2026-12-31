---
title: Byggeprosess for WASM
description: Hva som skjer med WASM-skript i ChilloutVR ved Build & Test og Build & Upload, installasjon ved første build, hvor byggefeil vises og hvordan du leser dem, Debug- og Release-builds og CCK Wasm Project Descriptor.
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "d00b8bed260a"
---

CCK kompilerer skriptene hver gang du bygger verdenen, proppen eller avataren, enten du velger Build & Test eller Build & Upload i CCK-kontrollpanelet. Her finner du informasjon om hvordan skriptene bygges, hva som installeres første gang, hvordan du leser feilmeldinger når byggingen mislykkes, og hvilke innstillinger som finnes i CCK Wasm Project Descriptor.

## Byggetrinn [#what-happens-when-you-build]

CCK jobber med en kopi av innholdet, slik at scenen beholder skriptene og innstillingene sine.

1. CCK samler inn alle skriptkomponentene i innholdet, både på aktive og inaktive objekter, samt skriptene som står under Included Scripts i prosjektbeskrivelsen.
2. CCK lagrer verdiene fra Inspector for hvert skript (se [Serialisering](serialization.md)) og kobler om UnityEvent-kall som har skriptene som mål (se [Skriptkall fra Unity-hendelser](unity-events-rewiring.md)).
3. CCK installerer byggeverktøyene hvis de mangler eller er utdaterte.
4. CCK kompilerer alle skriptfilene den har samlet inn, til én modul. Fremdriftsindikatoren viser «Compiling Wasm» og «Compiling Scripts».
5. CCK importerer resultatet som `Assets/WasmModule.wasm` («Importing Compiled Wasm Module») og pakker det sammen med innholdet.

CCK hopper over kompileringen for innhold uten skript. Etter en vellykket build starter Build & Test ChilloutVR med innholdet lokalt, mens Build & Upload går videre til opplastingen.

## Første build [#the-first-build]

Første gang du bygger på en maskin, laster CCK ned tre verktøy til en mappe kalt CVRBuildTools. Alle senere builds gjenbruker dem:

| Mappe | Innhold | Lastes ned fra |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114, kompilatoren | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0, verktøykjeden for WebAssembly | `github.com` |
| `CCKWasmModule` | WASM-modul 0.0.86 for CCK, Unity- og CVR-API-et som skriptene kompileres mot | `files.chilloutvr.net` |

Mappen ligger i `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools` på Windows og `~/.local/share/ChilloutVR/CVRBuildTools` på Linux. Under nedlastingen viser fremdriftsindikatoren «Installing .NET SDK», «Installing WASI SDK» og «Installing CCK Wasm Module». Første kompilering laster også ned kompilatorpakkene, WebAssembly-kompilatoren fra Microsofts pakkekilde `dotnet-experimental` på `pkgs.dev.azure.com` og resten fra `nuget.org`. Den første builden tar derfor noen minutter og krever en internettforbindelse med tilgang til begge pakkekildene. Når en CCK-oppdatering fastsetter nyere verktøyversjoner, lastes de ned ved neste build. CCK installerer verktøyene bare i Unity-editoren på Windows og Linux.

Hvis installasjonen mislykkes, viser Console `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module` sammen med årsaken. Kontroller at editoren har tilgang til vertene ovenfor, slett mappen med den mislykkede installasjonen i CVRBuildTools, og bygg på nytt. Hvis første kompilering mislykkes under gjenoppretting av pakker, kontroller også at editoren har tilgang til `pkgs.dev.azure.com` og `nuget.org`.

## Visning av byggefeil [#where-build-errors-appear]

Kompileringsfeil vises som røde linjer i Unitys Console-vindu, én for hvert problem, i dette formatet:

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

Delen før `: error` angir filen med linje- og kolonnenummer, etterfulgt av feilkoden og meldingen. Byggingen stopper deretter med `WasmCompilationException`, som gjentar kompilatorens utdata, og en dialogboks med tittelen «Script Compilation Failed» som bare sier «Check logs for more info». Bla derfor alltid opp til de røde linjene. Gule advarselslinjer stopper ikke byggingen.

Unity kompilerer også skriptene, men mot hele Unity-API-et. WASM-kompileringen bruker CCKs mindre WASM-modul, så kode som Unity godtar, kan likevel gi kompileringsfeil her, oftest `CS0103` eller `CS0246` for en type eller et medlem som ikke finnes i sandkassen. Enkelte feil peker på genererte filer som `Door.WasmBehaviour.g.cs`. De skyldes deklarasjonene dine, for eksempel et felt merket med `public readonly` (`CS0192`) eller en hendelsesmetode merket med `private` i en basisklasse (`CS0122`). [Kompileringsfeil og feilsøking](errors-and-debugging.md) forklarer de vanligste feilkodene, og [skriptvalidatoren](validator.mdx) rapporterer de samme feilene uten at du trenger å bygge i Unity.

Hvis kompileringen lykkes, men modulen ikke kan importeres, stopper byggingen med `FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.`

## Debug- og Release-builds [#debug-and-release-builds]

| Build | Når konfigurasjonen brukes | Resultat |
| --- | --- | --- |
| Release | Build & Test og Build & Upload når Enable Debugging er avslått | En mindre og raskere modul. Unntaksmeldinger inneholder ikke stakkspor. |
| Debug | Når Enable Debugging er slått på i prosjektbeskrivelsen, og alltid i CCKs testmodus i Unity-editoren | En større og tregere modul. Når et skript logger et unntak, viser loggen hver metode unntaket har gått gjennom, med filnavn, linjenummer og kodelinjen som ble kjørt der. |

En Debug-build endrer hvordan skriptet mottar unntak. Alle unntak som kastes i en `try`-blokk, kommer frem til `catch`-blokkene innpakket i et annet unntak, med det opprinnelige som `InnerException`. En blokk for en bestemt type, som `catch (FormatException)`, fanger derfor aldri unntaket i en Debug-build, og `Message` på det ytre unntaket inneholder en annen melding enn den opprinnelige. Fang `Exception` og les `e.GetBaseException()`, som gir samme unntak i begge konfigurasjonene (se [Kjøring av skript](architecture.md#when-your-script-throws)).

Slå på Enable Debugging når du undersøker et unntak, og slå det av igjen før opplasting.

## Refleksjon [#reflection]

Byggeprosessen fjerner refleksjonsmetadata for å holde modulen liten. Derfor fungerer ikke `Type.GetType`, `GetMethod`, `Activator.CreateInstance` og lignende kall. Enable Reflection i prosjektbeskrivelsen beholder metadataene, men gir en betydelig større modul.

## Prosjektbeskrivelse [#project-descriptor]

CCK Wasm Project Descriptor er valgfri. Når du trenger en av innstillingene, legger du den til på innholdets rotobjekt, altså objektet med CVR World, CVR Spawnable eller CVR Avatar, via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor. Komponenten blir værende i editoren og følger ikke med ved opplasting.

| Felt | Funksjon |
| --- | --- |
| Enable Debugging | Bygger en Debug-modul (se ovenfor). |
| Enable Reflection | Beholder refleksjonsmetadata i modulen. |
| Included Scripts | Skriptfiler som kompileres inn i modulen selv om de ikke ligger på noen av objektene i innholdet. Hver oppføring har en avkrysningsboks for å slå den av. |
| Project Defines | Ekstra betingede kompileringssymboler for `#if`, hvert med en avkrysningsboks. |
| External Project Path | En mappe med ditt eget C#-prosjekt som bygges i stedet for det genererte prosjektet (se nedenfor). |

Bruk Included Scripts for hjelpeklasser som ikke er komponenter. Forsøk på å legge til egne skriptklasser under kjøring med `AddComponent<T>()` kaster et unntak i gjeldende spillbuild, så legg slike skript på objekter i stedet. Du kan raskt legge til skript ved å markere dem i Project-vinduet, velge Assets > ChilloutVR > Add To Wasm Project Descriptor og deretter velge innholdet. CCK legger til prosjektbeskrivelsen hvis den mangler.

CCK renser symbolene under Project Defines slik at bare bokstaver, sifre og understreker gjenstår. Begynn hvert symbol med en bokstav eller en understrek. Når gjeldende CCK må fjerne tegn fra begynnelsen, fjerner den også like mange tegn fra slutten. [Betingede kompileringssymboler](authoring.md#compile-defines) viser hvilke symboler byggeprosessen automatisk legger til for innholdstypen.

## Sti til eksternt prosjekt [#external-project-path]

Angi External Project Path når du vil bruke NuGet-pakker eller en egen prosjektstruktur. CCK kjører da `dotnet publish` i den angitte mappen i stedet for å generere et prosjekt. CCK legger ikke skriptene fra scenen til i prosjektet. Ved gjenoppretting av pakker brukes dine egne NuGet-innstillinger i tillegg til de to pakkekildene som `WasmModule.props` legger til, `nuget.org` og `dotnet-experimental` på `pkgs.dev.azure.com`. Før hver build skriver CCK `UnityEventRegister.cs` til mappen, og etter byggingen forventer den å finne modulen i `Assets/WasmModule.wasm` i Unity-prosjektet.

Prosjektet må derfor importere `WasmModule.props` fra CCKs WASM-modul, beholde assemblynavnet `WasmModule`, sette `WasmOutputPath` til `Assets`-mappen i Unity-prosjektet, selv definere symbolet for innholdstypen og kompilere `UnityEventRegister.cs` sammen med nøyaktig de skriptklassene innholdet bruker. Byggeprosessen nummererer skriptklasser etter navn, så en ekstra `WasmBehaviour`-klasse i prosjektet som innholdet ikke bruker, fører til at spillet oppretter feil skript.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Knappen Generate Project ber deg velge en mappe og skriver et utgangspunkt til `WasmModule.csproj` der. Utdatastien og importen er allerede angitt, refleksjon er slått på, og verken symbolet for innholdstypen eller skriptlisten er angitt. Et prosjekt uten skriptliste kompilerer alle `.cs`-filer i mappen, inkludert `UnityEventRegister.cs`.

## Verbose Wasm Build [#verbose-wasm-build]

Fanen Settings i CCK-kontrollpanelet har innstillingen Verbose Wasm Build. Når den er slått på, sendes hver utdatalinje fra kompilatoren til Console, og kompilatoren skriver en binær byggelogg (`msbuild.binlog`) i prosjektmappen. Det genererte prosjektet ligger i `Library/CCKWasmBuilds/` i Unity-prosjektet, i en mappe med ID-en som CCK gir hvert innhold.

## Filer fra byggeprosessen [#build-output]

| Resultat | Merknader |
| --- | --- |
| `Assets/WasmModule.wasm` | Modulen for innholdet du bygde sist. Hver build overskriver filen, så unngå å redigere den eller legge den i versjonskontrollen. |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | Det genererte prosjektet. CCK skriver bare filen på nytt når innholdet endres. |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | Generert fra UnityEvent-feltene på skriptene. CCK skriver bare filen på nytt når den endres. |

## Relaterte sider [#related]

[Utvikling av WASM-skript](authoring.md) beskriver hvordan du skriver skriptene, [Kompileringsfeil og feilsøking](errors-and-debugging.md) dekker alle feilkodene og spilloggen, og [Feilsøking](troubleshooting.md) beskriver vanlige problemer ved første build.
