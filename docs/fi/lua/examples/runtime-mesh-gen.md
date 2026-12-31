---
title: "Ajonaikainen meshin luonti (aaltoileva kuutio)"
description: "Maailmaskripti luo kuution meshin koodissa, asettaa sen MeshFilter- ja MeshCollider-komponentteihin ja liikuttaa sen kärkipisteitä."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Maailmaskripti luo kuution meshin kokonaan koodissa, asettaa sen sidottuihin `MeshFilter`- ja `MeshCollider`-komponentteihin ja liikuttaa sen kärkipisteitä aaltomaisesti jokaisella ruudulla. Esimerkissä luodaan Unity-objekti Lualla ja täytetään se vektoreita ja indeksejä sisältävillä taulukoilla.

Esimerkkiä on käytettävä maailmaskriptinä. Meshin luominen sekä tyyppien `Mesh` ja `MeshFilter` käyttö onnistuvat vain maailmaskripteissä. Propissa tai avatarissa meshin luova koodirivi aiheuttaa heti virheen `Access to constructor (static) .ctor() denied in a PROP object context.` (tai `AVATAR`), ja skripti pysähtyy.

Aaltoilu havainnollistaa vain meshin muokkaamista. Meshin päivittäminen päivityssilmukassa kuormittaa peliä, joten luo meshit varsinaisessa maailmassa kerran ja jätä ne sen jälkeen muuttumattomiksi.

## Käyttöönotto [#setup]

1. Luo maailmaan tyhjä GameObject ja lisää siihen `MeshFilter`, `MeshRenderer` millä tahansa materiaalilla sekä `MeshCollider`.
2. Lisää samaan objektiin `CVR Lua ClientBehaviour`.
3. Lisää Bound Objects -kenttään `meshFilter` ja `meshCollider`. Vedä GameObject kenttään ja valitse C-painikkeella MeshFilter- ja MeshCollider-komponentit, sillä skripti tarvitsee juuri komponentit. Jos sidot GameObjectit, muuta koodia niin, että se kutsuu niiden metodia `GetComponent`.
4. Luo alla olevasta koodista CVR Lua Script ja vedä se Script Asset -kenttään.

## Koodi [#code]

```lua

UnityEngine = require "UnityEngine"

-- Variables to store mesh data
local mesh = nil
local meshCollider = nil
local vertices = nil
local originalVertices = nil

-- Configurable parameters
local wobbleStrength = 0.5
local wobbleSpeed = 2.0

function Start()

    -- Save a reference of our mesh collider, so we can force it to update
    meshCollider = BoundObjects.meshCollider

    if not meshCollider then
        Script.Destroy("No MeshCollider component found!")
        return
    end
    
    local meshFilter = BoundObjects.meshFilter
    
    if not meshFilter then
        Script.Destroy("No MeshFilter component found!")
        return
    end

    -- Create an empty mesh
    mesh = UnityEngine.Mesh()
    
    -- Create cube vertices (24 vertices, 4 for each face)
    vertices = {
        -- Front face
        UnityEngine.NewVector3(-0.5, -0.5,  0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5, -0.5,  0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5,  0.5,  0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5,  0.5,  0.5),  -- Top Left
        
        -- Right face
        UnityEngine.NewVector3( 0.5, -0.5,  0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5, -0.5, -0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5,  0.5, -0.5),  -- Top Right
        UnityEngine.NewVector3( 0.5,  0.5,  0.5),  -- Top Left
        
        -- Back face
        UnityEngine.NewVector3( 0.5, -0.5, -0.5),  -- Bottom Left
        UnityEngine.NewVector3(-0.5, -0.5, -0.5),  -- Bottom Right
        UnityEngine.NewVector3(-0.5,  0.5, -0.5),  -- Top Right
        UnityEngine.NewVector3( 0.5,  0.5, -0.5),  -- Top Left
        
        -- Left face
        UnityEngine.NewVector3(-0.5, -0.5, -0.5),  -- Bottom Left
        UnityEngine.NewVector3(-0.5, -0.5,  0.5),  -- Bottom Right
        UnityEngine.NewVector3(-0.5,  0.5,  0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5,  0.5, -0.5),  -- Top Left
        
        -- Top face
        UnityEngine.NewVector3(-0.5,  0.5,  0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5,  0.5,  0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5,  0.5, -0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5,  0.5, -0.5),  -- Top Left
        
        -- Bottom face
        UnityEngine.NewVector3(-0.5, -0.5, -0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5, -0.5, -0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5, -0.5,  0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5, -0.5,  0.5)   -- Top Left
    }
    
    -- Create triangles (faces)
    local triangles = {
        -- Front face
        0, 1, 2,  0, 2, 3,
        -- Right face
        4, 5, 6,  4, 6, 7,
        -- Back face
        8, 9, 10, 8, 10, 11,
        -- Left face
        12, 13, 14, 12, 14, 15,
        -- Top face
        16, 17, 18, 16, 18, 19,
        -- Bottom face
        20, 21, 22, 20, 22, 23
    }
    
    -- Create normals (pointing outward)
    local normals = {
        -- Front face normals (pointing forward)
        UnityEngine.NewVector3(0, 0, 1),
        UnityEngine.NewVector3(0, 0, 1),
        UnityEngine.NewVector3(0, 0, 1),
        UnityEngine.NewVector3(0, 0, 1),
        
        -- Right face normals (pointing right)
        UnityEngine.NewVector3(1, 0, 0),
        UnityEngine.NewVector3(1, 0, 0),
        UnityEngine.NewVector3(1, 0, 0),
        UnityEngine.NewVector3(1, 0, 0),
        
        -- Back face normals (pointing back)
        UnityEngine.NewVector3(0, 0, -1),
        UnityEngine.NewVector3(0, 0, -1),
        UnityEngine.NewVector3(0, 0, -1),
        UnityEngine.NewVector3(0, 0, -1),
        
        -- Left face normals (pointing left)
        UnityEngine.NewVector3(-1, 0, 0),
        UnityEngine.NewVector3(-1, 0, 0),
        UnityEngine.NewVector3(-1, 0, 0),
        UnityEngine.NewVector3(-1, 0, 0),
        
        -- Top face normals (pointing up)
        UnityEngine.NewVector3(0, 1, 0),
        UnityEngine.NewVector3(0, 1, 0),
        UnityEngine.NewVector3(0, 1, 0),
        UnityEngine.NewVector3(0, 1, 0),
        
        -- Bottom face normals (pointing down)
        UnityEngine.NewVector3(0, -1, 0),
        UnityEngine.NewVector3(0, -1, 0),
        UnityEngine.NewVector3(0, -1, 0),
        UnityEngine.NewVector3(0, -1, 0)
    }
    
    -- Store original vertices positions
    originalVertices = {}
    for i = 1, #vertices do
        originalVertices[i] = UnityEngine.NewVector3(vertices[i].x, vertices[i].y, vertices[i].z)
    end
    
    -- Set the mesh data
    mesh.vertices = vertices
    mesh.triangles = triangles
    mesh.normals = normals

    -- Assign the created mesh instance, to both the mesh filter and mesh collider
    meshFilter.mesh = mesh
    meshCollider.sharedMesh = mesh
    
    print("Cube Mesh created and Wobble initialized successfully! Vertice Count: " .. tostring(#vertices))
    
end

function Update()
    if not mesh or not originalVertices then return end
    
    -- Update vertices using original positions
    for i = 1, #vertices do
        local originalVertex = originalVertices[i]
        
        -- Calculate wobble based on original position
        local wobble = math.sin(UnityEngine.Time.time * wobbleSpeed + originalVertex.x) * wobbleStrength
        
        -- Create new vertex position based on original position
        vertices[i] = UnityEngine.NewVector3(
            originalVertex.x,
            originalVertex.y + wobble,
            originalVertex.z
        )
    end
    
    -- Apply vertices to mesh
    mesh.vertices = vertices

    -- Force mesh collider to update
    -- We need to do this to force the collider to update with the mesh changes
    meshCollider.enabled = false
    meshCollider.enabled = true
end

```

## Toimintaperiaate [#how-it-works]

`UnityEngine.Mesh()` luo tyhjän meshin, joka kuuluu maailmaan ja poistetaan sen mukana. Mesh koostuu kärkipisteiden sijaintien luettelosta, näihin sijainteihin indekseillä viittaavasta kolmioluettelosta (kolme indeksiä kolmiota kohden, numerointi alkaa arvosta `0`, vaikka Lua-taulut alkavat arvosta `1`) sekä valinnaisista normaaleista. Kuution joka tahkolla on omat neljä kärkipistettään, jotta normaalit voivat osoittaa suoraan tahkosta ulospäin. Siksi kuutio tarvitsee kahdeksan kärkipisteen sijaan 24 kärkipistettä.

Skripti säilyttää alkuperäiset kärkipisteet muuttujassa `originalVertices` ja laskee niiden perusteella uudet sijainnit joka ruudulla, joten sijainnit eivät ajaudu vähitellen pois alkuperäisestä muodostaan. Kun ominaisuudelle `mesh.vertices` asetetaan arvo uudelleen, uudet sijainnit päivittyvät meshiin.

Meshiin perustuva törmäytin ei tunnista meshin muutoksia, joten skripti poistaa törmäyttimen käytöstä ja ottaa sen uudelleen käyttöön jokaisen muutoksen jälkeen, jolloin törmäysmuoto rakennetaan uudelleen. Tämä on silmukan raskain vaihe.

Jos jompikumpi Bound Objects -kentän sidonnoista puuttuu, `Script.Destroy` pysäyttää skriptin ennen kuin ensimmäinen `nil` aiheuttaa virheen, ja poistaa komponentin. Skripti ei siis enää näy Lua-konsolissa. Metodin viesti (`No MeshCollider component found!` tai `No MeshFilter component found!`) näkyy virheenä tiedostossa `Player.log` skriptin `[Lua]`-etuliitteen jälkeen.

## Testaus [#test-it]

Kokoa maailma. Objektissa näkyy kuutio, joka aaltoilee ylös ja alas koko leveydeltään. Pelaaja törmää kuution kulloiseenkin muotoon, ja päävalikon Lua-konsoli näyttää viestin `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Jos skripti puuttuu kokonaan Lua-konsolista, etsi tiedostosta `Player.log` jompaakumpaa edellä mainituista viesteistä.
