---
title: "Generowanie siatki podczas działania (falujący sześcian)"
description: "Skrypt świata tworzy siatkę sześcianu z kodu, przypisuje ją do komponentów Mesh Filter i Mesh Collider oraz wprawia jej wierzchołki w ruch."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Skrypt świata tworzy siatkę sześcianu w całości z kodu, przypisuje ją do powiązanych komponentów `MeshFilter` i `MeshCollider`, a następnie wprawia jej wierzchołki w ruch w każdej klatce. Przykład pokazuje tworzenie obiektu Unity z poziomu Lua i uzupełnianie jego danych tablicami wektorów i indeksów.

Skrypt musi działać w świecie. Tworzenie siatki oraz korzystanie z `Mesh` lub `MeshFilter` jest dostępne tylko dla skryptów świata. W propie lub avatarze już pierwsza linia tworząca siatkę powoduje błąd `Access to constructor (static) .ctor() denied in a PROP object context.` (lub `AVATAR`), a skrypt przestaje działać.

Animacja służy wyłącznie celom demonstracyjnym. Aktualizowanie siatki w pętli aktualizacji jest kosztowne, dlatego w docelowym świecie najlepiej wygenerować siatki raz i pozostawić je bez zmian.

## Konfiguracja [#setup]

1. Utwórz w świecie pusty obiekt GameObject i dodaj komponenty `MeshFilter`, `MeshRenderer` z dowolnym materiałem oraz `MeshCollider`.
2. Dodaj do niego komponent `CVR Lua ClientBehaviour`.
3. Na liście Bound Objects dodaj wpisy `meshFilter` i `meshCollider`. Przeciągnij obiekt GameObject do obu wpisów i przyciskiem C wybierz odpowiednio komponenty Mesh Filter i Mesh Collider. Skrypt potrzebuje samych komponentów, a nie obiektu GameObject. Jeśli powiązania mają wskazywać obiekty GameObject, zmień kod, aby wywoływał na nich `GetComponent`.
4. Utwórz zasób CVR Lua Script z poniższym kodem i przeciągnij go do pola Script Asset.

## Kod [#code]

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

## Działanie skryptu [#how-it-works]

Wywołanie `UnityEngine.Mesh()` tworzy pustą siatkę, która należy do świata i zostaje usunięta przy jego zwalnianiu z pamięci. Siatka składa się z listy pozycji wierzchołków, listy trójkątów odwołujących się do tych pozycji za pomocą indeksów (trzech na trójkąt, liczonych od `0`, choć tablice Lua są indeksowane od `1`) oraz opcjonalnych wektorów normalnych. Każda ściana ma własne cztery wierzchołki, aby jej wektory normalne mogły być skierowane prostopadle na zewnątrz. Dlatego sześcian potrzebuje 24 wierzchołków zamiast 8.

Skrypt zachowuje tablicę `originalVertices` i na jej podstawie oblicza pozycje w każdej klatce, dzięki czemu odkształcenia nie kumulują się z czasem. Ponowne przypisanie wartości do `mesh.vertices` aktualizuje pozycje wierzchołków siatki.

Komponent Mesh Collider nie wykrywa zmian siatki, dlatego skrypt po każdej zmianie wyłącza go i ponownie włącza, aby przebudować kształt kolidera. Ta przebudowa jest najbardziej kosztowną częścią pętli.

Jeśli brakuje jednego z powiązań na liście Bound Objects, `Script.Destroy` zatrzymuje skrypt i usuwa jego komponent, zanim pierwsza wartość `nil` doprowadzi do błędu. Skrypt znika więc z konsoli Lua. Jego komunikat (`No MeshCollider component found!` lub `No MeshFilter component found!`) pojawia się w pliku `Player.log` jako błąd po prefiksie skryptu `[Lua]`.

## Testowanie [#test-it]

Zbuduj świat. Obiekt wyświetla sześcian, którego powierzchnia faluje w górę i w dół na całej szerokości. Kolizje gracza z obiektem uwzględniają jego bieżący kształt. W konsoli Lua w menu głównym pojawia się komunikat `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Jeśli skrypt w ogóle nie pojawia się w konsoli Lua, poszukaj w pliku `Player.log` jednego z dwóch powyższych komunikatów.
