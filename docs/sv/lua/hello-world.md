---
title: "Ditt första Lua-skript"
description: "Skriv ditt första Lua-skript för ChilloutVR. Du får en prop att skriva ut \"Hello, world!\" samtidigt som du lär dig grunderna."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

I ditt första skript får du en kub att skriva ut "Hello, world!" när den spawnas. Du lägger till en `CVRLuaClientBehaviour` på kuben, ger den ett nytt CVR Lua Script som anropar `print("Hello, world!")` i `Start()` och laddar upp kuben som en prop. På vägen lär du dig de Lua-begrepp du behöver.

## Komponenten

Komponenten `CVRLuaClientBehaviour` håller reda på skriptet och kör det.

1. Skapa en kub i Unity via *GameObject* > *3D Object* > *Cube*.
2. Markera kuben.
3. Klicka på *Add Component* längst ned i Inspector, sök efter `cvrlua` och välj *CVR Lua Client Behaviour*.

## Skriptet

1. Skapa gärna en mapp för dina skript, till exempel `Lua/Hello World`, så att du lätt hittar dem.
2. Högerklicka på mappen och välj *Create* > *CVR Lua Script*.
3. Döp filen till `helloworld.lua` och tilldela den till komponentens skriptfält.
4. Öppna projektmappen (mappen ovanför `Assets`) i VSCode och öppna sedan `helloworld.lua`. Om du behöver ställa in VSCode går du först till [Kom igång](/lua/getting-started/).

## Vad mallen innehåller

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Mallen använder redan två saker från Lua, funktioner och kommentarer.

En *funktion* börjar med nyckelordet `function` och ett namn. Namnet får varken innehålla mellanslag eller börja med en siffra. Efter namnet kommer parenteser med noll eller fler *argument*, sedan de *satser* som ska köras och till sist `end`. Funktioner kan ta emot argument av flera olika typer, till exempel *tal*, *strängar* (text) och *tabeller* (listor eller strukturer med nycklar och värden). De kan också *returnera* ett värde.

Två bindestreck (`--`) inleder en *kommentar*. Tolken hoppar över kommentaren. Den är till för den som läser koden.

Precis som en `MonoBehaviour` i Unity startar en Lua-skriptkomponent när CVR skapar en instans av din avatar, prop eller ditt världsobjekt. Komponenten finns kvar tills objektet förstörs. CVR anropar `Start()` en gång när skriptet startar och sedan `Update()` varje bildruta medan komponenten är aktiv. I [Händelser](/lua/api/events/) finns alla funktioner som CVR kan anropa.

## Skriv ut meddelandet

Lägg till ett anrop till `print` i `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` är en inbyggd funktion. I CVR skriver den meddelandet till spelloggen och till skriptkonsolen i spelet.

Om det enda argumentet är en strängliteral kan du utelämna parenteserna. `print "Hello, world!"` ger alltså samma anrop. Sådana genvägar kallas *syntaktiskt socker*.

Argumenten är *positionella*. Det första värdet du skickar blir funktionens första parameter, nästa blir den andra och så vidare.

## Ladda upp

Lägg till en `CVRSpawnable` på kuben och ladda upp den som en prop. När du spawnar propen i spelet visas "Hello, world!" i spelloggen och i skriptkonsolen.
