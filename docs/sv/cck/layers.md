---
title: "Lager"
description: "Unity-lager som ChilloutVR reserverar, tillåtna lager för props, hantering av reserverade lager vid världsinläsning, världens kollisionsmatris och lagret Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR har gett de flesta av Unitys 32 lager en bestämd funktion. Objekt som ligger på otillåtna lager flyttas av spelet. Detta har betydelse för kollisionsgeometri i världar, barriärer som bara stoppar spelare, props som ska ligga kvar på ett särskilt lager och objekt som bara ska synas i den portabla kameran.

## Lagertabell [#the-layer-table]

CCK skriver lagernamnen i projektets Tag Manager. Lager 6 till 15 återfår alltid CCK:s namn, medan lager 16 till 31 behåller de namn som anges i projektet. Skript hämtar lagernumren från `CVRLayers` (`CVR.CVRLayers` i Lua, `CVRLayers` i namnrymden `CVR` i WASM). För lager 13 till 15 skiljer sig namnen från CCK:s, så båda varianterna visas i tabellen.

| Index | Namn i CCK-projektet | Namn i `CVRLayers` för skript | Användning | Tillåtet för props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Vanlig geometri. Objekt på otillåtna lager flyttas hit. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Inbyggt Unity-lager. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Träffas inte vid stråltest. Utlösare för [Gravity Zone](/cck/components/gravity-zone) ligger här. Partiklar på avatarer och props kolliderar aldrig med lagret. | ja |
| 3 | (tomt) | `Layer3` | Används inte av spelet. | nej |
| 4 | `Water` | `Water` | Utlösare för [Fluid Volume](/cck/components/fluid-volume) ligger här. | ja |
| 5 | `UI` | `UI` | Gränssnitt i världar och på props. Den portabla kameran har en egen av/på-knapp för lagret. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Stoppar `Default` och låter spelare passera. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Stoppar spelare och låter `Default` passera. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Den egna avataren och den lokala spelarens kollisionsgeometri. | nej |
| 9 | `PlayerClone` | `PlayerClone` | Reserverat av spelet. | nej |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Andra spelares avatarer. | nej |
| 11 | `MirrorReflection` | `MirrorReflection` | Ingår i spegelns förinställning Reflect Players. Spelarkameran renderar också lagret. | ja |
| 12 | `Camera Only` | `CameraOnly` | Syns i den portabla kameran och är osynligt för spelaren (se nedan). | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spelets egen volym för efterbearbetning. | nej |
| 14 | `CVRReserved2` | `CVRReserved3` | Världsspeglar, så att de inte speglar varandra. | nej |
| 15 | `CVRReserved3` | `UIInternal` | Spelets menyer och övriga interna gränssnitt. | nej |
| 16 till 31 | `CVRContent1` till `CVRContent16` | `CVRContent1` till `CVRContent16` | Fritt tillgängliga för världar och omfattas av den anpassade kollisionsmatrisen. | nej |

Funktionerna för `PassPlayer` och `BlockPlayer` styrs av spelets egna fysikinställningar, utan någon särskild komponent. Tredjepersonskameran passerar genom `PassPlayer` samt lager 2, 4 och 8 till 14.

## Avatarer [#avatars]

Avatarernas lager bestäms helt av spelet. När en avatarkopia filtreras flyttas varje GameObject till `PlayerLocal` (8) för den egna avataren och till `PlayerNetwork` (10) för någon annans. En [Lookalike](/avatars/lookalikes) eller reservfiguren som ersätter en avatar använder samma lager: `PlayerLocal` (8) för den egna figuren under avatarinläsning eller vid förhandsvisning av den egna Lookalike-kopian, och `PlayerNetwork` (10) för övriga spelares figurer. Avatarförhandsvisningen i menyerna placeras på `Camera Only` (12), som är det enda lager förhandsvisningskameran renderar. Förhandsvisning av Lookalike i den egna avatarens detaljvy fungerar likadant.

## Props [#props]

På props är bara lager 0, 1, 2, 4, 5, 6, 7, 11 och 12 tillåtna. Vid inläsning av en prop flyttas alla objekt som ligger på andra lager till `Default`. Kontrollen görs en gång på propen som den byggdes, så ett lager som ändras av ett skript senare kontrolleras inte igen.

I den aktuella spelbuilden ingår `MirrorReflection` bland de tillåtna lagren, trots att det saknades i äldre versionsanteckningar.

## Världar [#worlds]

Alla lager utom de fyra interna lagren 9 (`PlayerClone`), 13, 14 och 15 får användas i världar. I skript returnerar `CVRLayers.IsInternalLayer(layer)` värdet `true` för just dessa lager. Vid världsinläsning flyttas varje objekt på något av dem till `Default`. Detta omfattar objekt i scenen, prefabs som världen spawnar senare och terrängens trädprototyper. Världsspeglar placeras på lager 14 av själva spegelkomponenten (se [CVR Mirror](/cck/components/cvr-mirror)).

Samma regel gäller för Lua vid körning. Om ett internt lager anges i `GameObject.layer` kastas undantaget `InternalLayerUsedException`. Övriga lager kan anges från Lua även på props och avatarer, eftersom deras lager bara kontrolleras vid inläsning. Skrivmetoden för `GameObject.layer` i WASM har ingen sådan kontroll. I världs- och propskript kan den ändra lager på objekt i det egna innehållet till vilket lager som helst. Kontrollera därför lagret med `CVRLayers.IsInternalLayer` innan det anges. I avatarskript kastar skrivmetoden ett undantag, precis som alla anrop med åtkomstkontroll (se [behörigheter](/wasm/permissions#avatar-scripts)).

## Kollisionsmatris [#the-collision-matrix]

Spelet ändrar bara kollisioner som omfattar minst ett innehållslager (16 till 31). Kollisioner mellan lager 0 till 15 styrs alltid av spelets egna fysikinställningar och går inte att ändra.

Utan anpassad matris kolliderar alla lager med lager 16 till 31 utom `UI` (5) och `UIInternal` (15). Om Use Advanced Settings och Use Custom Collision Matrix är aktiverade i [CVR World](/cck/components/cvr-world) används i stället den angivna `collisionMatrix` för dessa lagerpar. CCK hämtar matrisen från projektets Physics-inställningar med Capture Collision Matrix. Ställ därför in matrisen i Unitys Project Settings och hämta den före uppladdning.

| Matrisrad | Effekt i spelet |
|------------|----------------|
| Valfritt lager mot 16 till 31 | Kollisioner aktiveras eller inaktiveras enligt matrisen. |
| `PlayerLocal` (8) mot 16 till 31 | Avgör även om den lokala spelarens rörelsekontroller och tredjepersonskameran kolliderar med innehållslagret. |
| Lagerpar inom 0 till 15 | Ignoreras. Spelets inställningar fortsätter att gälla. |

Matrisen tillämpas vid världsinläsning. När en värld utan avancerade inställningar läses in återgår matrisen till standardvärdena.

## Kameror och lagret Camera Only [#cameras-and-the-camera-only-layer]

Om världen har en referenskamera bortser spelet från dess culling mask. Spelarkameran renderar alla lager utom 12 (`Camera Only`), 13 och 15. Utan referenskamera används standardmasken, där samma tre lager är uteslutna. Spelarkamerans efterbearbetning använder alltid spelets volym på lager 13 och aldrig volymer på lager 12.

Den portabla kameran utgår från spelarkamerans mask men lägger till lager 12 och utesluter lager 15. Den har egna av/på-knappar för `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) och `PlayerNetwork` (10) och tar hänsyn till efterbearbetningsvolymer på lager 12. Bankameran lägger också till lager 12 och utesluter 5 och 15.

Objekt på `Camera Only` syns alltså bara i den portabla kameran och dess banläge, exempelvis dolda hjälpobjekt, fotobakgrunder eller volymer för efterbearbetning som bara ska påverka bilder. Speglar återger lagret endast om det ingår i deras reflektionsmask. CCK varnar när så är fallet.

## Vidare läsning [#related]

[Innehållsfiltrering](/cck/content-filtering) beskriver stegen vid inläsning som flyttar objekt mellan lager. [CVR Mirror](/cck/components/cvr-mirror) beskriver speglarnas lagerhantering.
