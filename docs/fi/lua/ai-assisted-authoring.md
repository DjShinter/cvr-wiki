---
title: "Skriptien kirjoittaminen tekoälyn avulla"
description: "Pidä Claude, Gemini, ChatGPT ja paikalliset mallit ChilloutVR:n Lua-rajapinnan rajoissa järjestelmäkehotteen, viitesivujen ja julkaisua edeltävän tarkistuslistan avulla."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Kielimallit kirjoittavat oletuksena vakio-Luaa. Jos malli ei tunne CVR:n rajapintaa, se saattaa keksiä oman tai yrittää käyttää esimerkiksi kutsuja `io.open`, `socket.http` tai `os.execute`. Kopioi alla olevat rajoitukset järjestelmäkehotteeseen, ohjaa malli viitesivuille ja tarkista ennen julkaisua jokainen kutsu [sidontaluettelosta](/lua/api/bindings/).

## Järjestelmäkehote

Lisää alla oleva tekstilohko työkalusi järjestelmäkehotteeseen. Käytä esimerkiksi Clauden projektiohjeita, Geminin Gemiä, ChatGPT:n mukautettuja ohjeita tai Ollaman Modelfilen `SYSTEM`-riviä. Nämä tiedot riittävät karsimaan useimmat mallin keksimät ominaisuudet.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Mallille annettavat sivut

Pyydä mallia hakemaan nämä sivut tai kopioi niiden sisältö itse keskusteluun.

| Sivu | Mitä malli saa sivulta |
| --- | --- |
| `/lua/api/bindings/` ja sivulla linkitetyt moduulisivut | Kaikki Luan käytettävissä olevat tyypit `require()`-kutsulla ladattavan moduulin mukaan. |
| `/lua/api/context-and-permissions/` | Käyttöoikeusmalli. Ilman sitä malli kirjoittaa kutsuja, jotka aiheuttavat poikkeuksen ajon aikana. |
| `/lua/api/globals/` | Käytettävissä olevien globaalien muuttujien ja funktioiden nimet. |
| `/lua/api/events/` | Tapahtumafunktioiden nimet ja argumentit. |
| `/lua/api/storage/` | Tietojen pysyvä tallennus, jotta malli osaa välttää `io.open`-kutsua. |
| `/lua/security/` | Kopioi tämä sivu keskusteluun, jos malli yrittää ”salata” koodiin kirjoitetun salasanan. |
| `/lua/examples/` ja `/lua/recipes/` | Käytännön esimerkkejä. |

Jos työkalusi pääsee verkkoon esimerkiksi Clauden verkkohaulla, Geminin verkkolähteillä tai ChatGPT:n selauksella, pyydä sitä avaamaan nämä osoitteet. Näin se voi tarkistaa tiedot suoraan sivuilta.

## Työkalukohtaiset ohjeet

| Työkalu | Ohjeet |
| --- | --- |
| Claude | Lisää tekstilohko projektin ohjeisiin. Pyydä mallia avaamaan viitesivut ennen koodin kirjoittamista ja lisäämään kommentteja vain, jos koodin ratkaisun syy kaipaa selitystä. |
| Gemini | Lisää tekstilohko Gemiin. Gemini palaa muita herkemmin vakio-Luaan, joten toista rajoitukset pitkissä keskusteluissa. |
| ChatGPT | Käytä mukautettuja ohjeita tai projektia. Päättelymallit toimivat hyvin, kun pyydät niitä ensin luettelemaan käyttämänsä sidonnat. |
| Paikalliset mallit | Kirjaa rajoitukset Modelfileen lyhyinä, suorina lauseina. Pienet mallit keksivät herkästi omia rajapintoja. Pyydä mallia tekemään ensin suunnitelma ja kirjoittamaan koodi vasta sen jälkeen. |

## Pyyntöpohja

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

Pyydä mallia luettelemaan ensin moduulit ja tapahtumat ja odottamaan vahvistustasi. Näin huomaat useimmat keksityt rajapinnat ennen kuin ne päätyvät koodiin.

## Yleiset virheet

| Virhe | Miten Lua toimii |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Luassa ei ole verkkorajapintaa, joten yksikään näistä moduuleista ei lataudu. |
| `io.open`, `os.execute` | Kumpikaan kutsu ei ole käytettävissä. Käytä pysyvään tallennukseen `Storage`-rajapintaa ja ajan lukemiseen `UnityEngine.Time`-tyyppiä tai `os.time()`-funktiota. |
| `pcall` / `error` | Virheenkäsittelykirjasto ei ole käytössä. Tarkista arvot ennen kutsua esimerkiksi `IsValid`-funktiolla. |
| `debug.*`, `load`, `loadstring` | Nämä eivät ole käytettävissä. |
| Pienellä alkukirjaimella kirjoitetut tai keksityt globaalit nimet (`players`, `boundObjects`, `PublicBin`) | Käytössä olevat nimet löydät sivulta [Globaalit muuttujat ja funktiot](/lua/api/globals/). |
| Viiveiden toteuttaminen pitkillä korutiineilla | Skripti toimii tapahtumien varassa, joten ajastimet sopivat paremmin `Update()`-funktioon. |
| Sidottujen tyyppien muuttaminen ajon aikana | Käärityt Unity- ja CVR-objektit ovat userdata-arvoja, joten `setmetatable`-kutsu epäonnistuu niillä. |

## Tarkistuslista ennen julkaisua

1. Tarkista, että jokainen `require(...)`-kutsu lataa yhden kahdeksasta tuetusta moduulista.
2. Varmista, että jokainen metodikutsu löytyy sidontojen viitesivuilta. Anna skripti ja sidontasivu mallille ja pyydä sitä merkitsemään kutsut, joille se ei löydä vastinetta.
3. Tarkista, että ylimmällä tasolla ajetaan vain määrittelyjä ja tapahtumafunktioita.
4. Tarkista, ettei koodiin ole kirjoitettu salaisuuksia. Katso [Tietoturva](/lua/security/).
5. Rajaa omistajalle tarkoitetut kutsut tarkistamalla `IsWornByMe` tai `IsSpawnedByMe` ennen kutsua.
6. Tarkista, että skripti kirjoittaa vain niihin tallennusavaimiin, joihin sen on tarkoitus kirjoittaa. Yksityisen tallennustilan tiedot säilyvät istuntojen välillä.

## Kun malli jää jumiin

Anna mallille kääreluokan nimi. Sidontasivuilta löydät esimerkiksi luokan `_LUAINSTANCE_ScriptedCamera`. Tarkka nimi auttaa mallia löytämään oikean tyypin pelkkää kuvausta paremmin.

Pyydä mallia ennen skriptin kirjoittamista kertomaan, miten testaisit skriptin pelissä. Jos sekään ei auta, kokeile toista mallia. Mallit kompastuvat eri asioihin.

## Katso myös

[Aloittaminen](/lua/getting-started/), [Rajapintaviite](/lua/api/), [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/) ja [Tietoturvaohjeet](/lua/security/).
