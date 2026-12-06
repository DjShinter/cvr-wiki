---
title: "Det första Lua-skriptet"
description: "En introduktion till grundläggande Lua-begrepp i ChilloutVR, med ett skript som får en prop att skriva ut \"Hello, world!\"."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Det första Lua-skriptet får en kub att skriva ut ”Hello, world!” när den spawnas. Kuben får komponenten `CVRLuaClientBehaviour`, som kör ett nytt CVR Lua Script med anropet `print("Hello, world!")` i `Start()`, och laddas sedan upp som en prop. Genomgången förklarar de Lua-begrepp som behövs för att skriva skriptet.

## Skriptkomponenten [#the-component]

Skriptet kopplas till komponenten `CVRLuaClientBehaviour`, som sedan kör det.

1. Välj *GameObject* > *3D Object* > *Cube* i Unity för att skapa en kub.
2. Markera den nya kuben.
3. Klicka på knappen *Add Component* längst ned i Inspector, sök efter `cvrlua` och välj *CVR Lua Client Behaviour*.

## Ny skriptfil [#the-script]

1. Skapa vid behov en mapp för skripten, till exempel `Lua/Hello World`, så att de ligger samlade.
2. Högerklicka på skriptmappen och välj *Create* > *CVR Lua Script*.
3. Ge filen namnet `helloworld.lua` och lägg den i skriptfältet på komponenten.
4. Öppna först projektmappen i VSCode, alltså mappen som innehåller `Assets`, och öppna sedan `helloworld.lua`. Om redigeraren ännu inte är konfigurerad finns anvisningarna under [Lua-konfiguration](/lua/getting-started/).

## Mallens innehåll [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Mallen innehåller två grundläggande delar av Lua, nämligen funktioner och kommentarer.

En *funktion* inleds med nyckelordet `function`, följt av ett namn som varken får innehålla mellanslag eller börja med en siffra. Efter namnet står parenteser med noll eller flera *argument*. Därefter följer de *satser* som ska köras, och `end` avslutar funktionen. En funktion kan ta emot argument av olika typer, exempelvis *tal*, *strängar* (text) och *tabeller* (listor eller strukturer med nycklar och värden), och kan även *returnera* ett värde.

Två bindestreck (`--`) markerar början på en *kommentar*. Eftersom tolken hoppar över kommentarer finns de bara till för den som läser koden.

Precis som en `MonoBehaviour` i Unity startar Lua-skriptkomponenten när CVR skapar en instans av avataren, propen eller världsobjektet och finns kvar tills objektet förstörs. CVR anropar `Start()` en gång vid skriptstart och därefter `Update()` varje bildruta så länge komponenten är aktiv. Alla funktioner som CVR kan anropa finns samlade under [Händelser](/lua/api/events/).

## Utskrift av meddelandet [#print-the-message]

Skriv anropet till `print` inuti `Start()` för att få skriptet att skriva ut meddelandet.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Den inbyggda funktionen `print` skriver i CVR meddelandet både till spelloggen och till spelets skriptkonsol.

När det enda argumentet är en strängliteral tillåter Lua att parenteserna utelämnas, så `print "Hello, world!"` är likvärdigt med anropet ovan. En sådan genväg i skrivsättet kallas *syntaktiskt socker*.

Argumenten är *positionella*, vilket innebär att det första värdet tilldelas funktionens första parameter, nästa värde den andra och så vidare.

## Uppladdning av propen [#upload]

Lägg till komponenten `CVRSpawnable` på kuben och ladda upp den som en prop. När propen spawnas i spelet visas ”Hello, world!” både i spelloggen och i skriptkonsolen.
