---
title: "Det första Lua-skriptet"
description: "En introduktion till Lua i ChilloutVR med en prop som skriver ut \"Hello, world!\", från skript och uppladdning till kontroll av utskriften i spelet."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

Det första skriptet får en kub att skriva ut "Hello, world!" när den spawnas som prop. Kuben får komponenten `CVR Lua ClientBehaviour` med en ny resurs av typen CVR Lua Script som anropar `print("Hello, world!")` i `Start()`. Efter uppladdningen går det att läsa meddelandet i spelet. Genomgången förklarar också de grundläggande Lua-begrepp som behövs.

## Konfiguration av kuben [#set-up-the-cube]

1. Skapa en kub i Unity-redigeraren via *GameObject* > *3D Object* > *Cube*.
2. Markera kuben, klicka på *Add Component* och lägg till *CVR Spawnable*. Kuben blir då en prop.
3. Klicka på *Add Component* igen, sök efter `Lua` och välj *CVR Lua ClientBehaviour* (under *ChilloutVR*). Komponenten innehåller och kör skriptet.

Komponenten har två avsnitt. I Lua Script finns kryssrutan "Run only for Prop's Spawner", som är markerad som standard och innebär att bara spelaren som spawnade propen kör skriptet. Där finns även fältet Script Asset och en förhandsvisning av skripttexten. I Bound Objects anges andra objekt som skriptet behöver. Det här skriptet behöver inga sådana objekt.

## Ny skriptfil [#create-the-script]

1. Skapa en mapp för skripten, till exempel `Lua/Hello World`. Mappen är valfri men håller skripten samlade.
2. Högerklicka på mappen och välj *Create* > *CVR Lua Script*.
3. Ge filen namnet `helloworld.lua` och dra den till komponentens fält Script Asset.
4. Öppna projektmappen (mappen som innehåller `Assets`) i VSCode och öppna sedan `helloworld.lua`. Anvisningar för att konfigurera VSCode finns under [Lua-konfiguration](/lua/getting-started/).

## Mallens innehåll [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Mallen innehåller redan två delar av Lua, funktioner och kommentarer.

En *funktion* börjar med nyckelordet `function` följt av ett namn utan mellanslag som inte får börja med en siffra. Efter namnet följer parenteser med noll eller flera *argument*, sedan de *satser* som ska köras och slutligen `end`. Funktioner kan ta emot argument av flera typer, som *tal*, *strängar* (text) och *tabeller* (listor eller strukturer med nycklar och värden), och kan *returnera* ett värde.

Två bindestreck (`--`) inleder en *kommentar*. Tolken ignorerar kommentarer, som bara är till för den som läser koden.

`Start` och `Update` är *händelser*, alltså funktioner med särskilda namn som spelet anropar automatiskt. Precis som med en `MonoBehaviour` i Unity startar skriptet när spelet läser in avataren, propen eller världsobjektet och finns kvar tills objektet förstörs. Spelet anropar `Start()` en gång vid skriptstart och sedan `Update()` varje bildruta så länge komponenten är aktiverad. Alla funktioner som spelet kan anropa finns under [Händelser](/lua/api/events/).

## Utskrift av meddelandet [#print-the-message]

Lägg till ett anrop till `print` i `Start()` och ta bort den tomma funktionen `Update()`, som inte behövs i det här skriptet:

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print` är en inbyggd funktion. I ChilloutVR skriver den meddelandet till skriptets logg, som går att läsa i spelet.

När det enda argumentet är en strängliteral får parenteserna utelämnas i Lua. Anropet `print "Hello, world!"` har därför samma betydelse. Sådana förenklingar av skrivsättet kallas *syntaktiskt socker*.

Argumenten är *positionella*. Det första värdet tilldelas alltså funktionens första parameter, det andra värdet den andra parametern och så vidare.

Spara filen och växla tillbaka till Unity. Den nya raden visas nu i komponentens förhandsvisning av skriptet, vilket betyder att Unity har läst in ändringen.

## Uppladdning och testning [#upload-and-test]

1. Kontrollera att spelet använder Steam-grenen public-scripting eller public-nightly. Standardgrenen kör inga skript.
2. Ladda upp kuben som en prop med CCK.
3. Spawna propen i spelet.
4. Öppna huvudmenyn och leta upp Lua-konsolen. Där listas skript som körs efter skriptresursens namn. Välj `helloworld`. Loggen visar `print: Hello, world!`.

Samma rad finns i spelets `Player.log` efter prefixet `[Lua]` och kubens sökväg och namn:

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

Sidan [Spelloggar](/logs/) beskriver var `Player.log` finns.

Eftersom "Run only for Prop's Spawner" är markerad körs skriptet bara på klienten hos spelaren som spawnade kuben. En vän som ser kuben kör inte skriptet och får inget meddelande i sin logg. Om kryssrutan avmarkeras kör varje spelare vars innehållsfilter tillåter skript på props från kubens ägare en egen kopia och skriver ut ett eget meddelande. Som standard gäller det bara vänner, eftersom filtret Scripts för props blockerar skript på props från spelare som inte är vänner.

## Om inget meddelande visas [#if-nothing-shows-up]

Kontrollera att komponentens fält Script Asset är ifyllt, att förhandsvisningen visar koden och att spelet körs på en gren med skriptstöd. Leta sedan i Lua-konsolen efter en rad som börjar med `Syntax Error:` (i `Player.log` står samma text efter prefixet `[Lua] ...:`). Det betyder att skriptet inte kunde tolkas och att ingen kod i det kördes. En rad som börjar med `Script Runtime Exception (Deferred):` betyder att skriptet kunde tolkas men att en händelse som `Start` ledde till ett fel, exempelvis ett anrop till en felstavad funktion som `prnt`. Meddelandet anger skriptets sökväg och radnummer. Skriptet förblir stoppat tills propen spawnas igen. Skript på egna props tillåts av innehållsfiltret så länge filtret Scripts för props inte är inställt på att blockera alla.
