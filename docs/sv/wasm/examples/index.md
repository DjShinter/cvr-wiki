---
title: Exempel
description: Sex WASM-exempel som bygger på varandra, från loggning till synkronisering över nätverket, samt exempel för avatarer, props och världar och porteringar från UdonSharp.
tags: [wasm, examples]
sourceHash: "dd08f47778bc"
---

De här sex fristående skripten visar vanliga sätt att skriva CVR WASM-skript, från enkel loggning till tillstånd som synkroniseras över nätverket. Här finns också exempel för avatarer, props och världar samt [porteringar från UdonSharp](/wasm/examples/ports/) för dig som kommer från VRChat. Alla exempel är gjorda för CCK 4.0.3-Preview.2-WASM.

## Så använder du exemplen

1. Öppna Unity-projektet där du har importerat `CVR.CCK.Wasm`. Lägg till en `CCKWasmProjectDescriptor` på innehållsroten (världens eller propens rotobjekt).
2. Kopiera exemplets `.cs`-fil till mappen `Assets/` i projektet.
3. Lägg till komponenten på ett GameObject i innehållet eller lägg skriptet i beskrivarkomponentens lista `includedScripts`.
4. Koppla de serialiserade referenserna i Inspector (TMP-text, knappar, transformkomponenter och arrayen med kontrollpunkter).
5. Bygg via CCK. Bygget kompilerar alla skript som ingår till en gemensam modul för innehållet och binder modulen vid körtid.

## Exemplen

Varje exempel bygger på det föregående. Gå gärna igenom dem i ordning om du är ny på WASM-skriptning.

| # | Exempel | Kontext | Visar |
| --- | --- | --- | --- |
| 01 | [Hej världen](/wasm/examples/01-hello-world/) | värld, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klickräknare](/wasm/examples/02-click-counter/) | värld | Omkoppling av `Button.onClick`, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyrd rörelse](/wasm/examples/03-timed-animator/) | värld, prop | Animering av en transformkomponent med `Update`, styrmetoder vid körtid, skrivning inom åtkomstomfånget `Self` |
| 04 | [Tävlingssystem med varvräkning](/wasm/examples/04-racing-system/) | värld | Flera samverkande skript, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, kontroll av varv, HUD |
| 05 | [Anteckningsblock med fillagring](/wasm/examples/05-file-storage-notepad/) | värld | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField`, fortsatt drift med begränsad funktion |
| 06 | [Nätverkssynkroniserad räknare](/wasm/examples/06-networked-counter/) | värld | `Networking.SendMessage` och `OnReceiveMessage`, `BufferWriter` / `BufferReader`, skrivrätt för lägst nätverks-ID, överlåtelse via `OnPlayerJoined` / `OnPlayerLeft` |

## Exempel per kontext

Här hittar du mindre skript efter vilken innehållstyp de körs på, [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) och [värld](/wasm/examples/world/).

## Porteringar från UdonSharp

Om du flyttar ett projekt från VRChat hittar du fem porterade paket från communityn (AAChair, OpenFlight, HnFClimbing, PlayerPicker och UdonChat) i [översikten över porteringarna](/wasm/examples/ports/). Där finns också [sex kodexempel från VRChat-dokumentationen](/wasm/examples/ports/snippets/) som har anpassats till CVR WASM. Exemplen visar vad som fungerar direkt och vad du behöver ändra.

## Innan du bygger

Kontrollera att paketet `CVR.CCK.Wasm` är importerat. Första gången du bygger hämtas byggverktygen och cachas under `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, så att följande byggen går snabbare.

Världar och props använder olika uppsättningar bindningar. Avatarer och props använder samma uppsättning. Världar har dessutom `FileStorage`, `WorldPermissions`, `WorldSettings`, `World` och Unity-typer som bara fungerar i världar (`Graphics`, `ComputeShader`, `Input` med flera). Om en prop- eller avatarmodul anropar något som bara fungerar i världar ersätts anropet med en tom stubb som returnerar ett standardvärde. I det aktuella spelbygget kastar dessutom varje medlem som gör en åtkomstkontroll ett undantag på avatarer, så de flesta Unity-anrop misslyckas där. Se [Exempel för avatarkontexten](/wasm/examples/avatar/) för mer information.

Alla exempel följer [behörighetsmodellen](/wasm/permissions/). Skrivning kräver att målet finns i ditt eget innehåll. Vissa anrop kräver också en viss ägarkontext.

## Se även

I [Arbeta med skript](/wasm/authoring/) hittar du arbetsgången. [Händelser](/wasm/events/) listar metodnamnen som bygget letar efter och [API-översikten](/wasm/api/) visar var du hittar typerna som används i exemplen.
