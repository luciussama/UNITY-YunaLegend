# Guia de Arquitetura, Setup de Cena & Level Design — "A Casa de Flores"

**Branch:** `feat/casa-de-flores` · **Bounded Context:** `YunaLegend.FlowerHouse` · **Plano:** 3D `XZ` (2.5D Isométrico, compatível com `City_Gameplay` e URP 17)

---

## 1. Arquitetura de Classes (DDD + Humble Object)

```text
Assets/Scripts/Runtime/FlowerHouse/
├── Core/                                     # C# puro (noEngineReferences: true)
│   ├── Enums/
│   │   ├── GirlHerdingState.cs               # Distracted, FollowingFairy, GoalReached
│   │   └── FlowerRarity.cs                   # Common, Exotic, Rare
│   ├── Catalog/
│   │   ├── FlowerPoiSpec.cs                  # Descritor de vaso/flor (posição, raridade, raio)
│   │   ├── FlowerHouseObstacleSpec.cs        # Móveis baixos (fada sobrevoa) vs. paredes/estantes altas
│   │   └── FlowerHouseLayout.cs              # Mapa 26m × 36m (~60% da City) com 3 alas e 14 POIs
│   ├── Simulation/
│   │   ├── FlowerHouseInputFrame.cs          # Voo 360° (MoveX, MoveZ, AltitudeInput, CallPressed)
│   │   ├── GirlSkipLocomotion.cs             # Passos saltitantes ("andando pulando") e balanço de admiração
│   │   └── FlowerHouseSimulation.cs          # IStageSimulation<FlowerHouseInputFrame> + FSM + Timer TDAH
│   └── Qa/
│       └── FlowerHouseQaPilot.cs             # IStageQaPilot opt-in (?qa=1&qa_autoplay=1)
└── Runtime/                                  # Adaptadores MonoBehaviour (UnityEngine.AI + New Input System)
    ├── Stage/HerdingPhaseManager.cs          # Composition Root (conecta simulação, NavMesh, câmera, luz, pólen)
    ├── Characters/FairyController.cs         # Controle 360° da Nanda azul + pulso mágico + projeção no chão
    ├── Characters/GirlAIController.cs        # NavMeshAgent (updatePosition=false) + locomoção saltitante
    └── Scenery/
        ├── FlowerPOI.cs                      # Componente visual de vaso/flor (halo em flores raras)
        └── FlowerHouseNavMeshBuilder.cs      # Bake runtime de NavMeshData no plano XZ (Editor + WebGL)
```

---

## 2. Setup na Cena & Configuração do NavMesh (Plano XZ)

O projeto já possui `com.unity.modules.ai` nativo e opera no plano **3D `XZ`** (idêntico à `City_Gameplay`).

### Opção A — Automático (já pronto para PlayMode e WebGL)
1. Crie uma cena nova `Assets/Scenes/FlowerHouse_Gameplay.unity`.
2. Adicione um `GameObject` vazio chamado `FlowerHouseStage` com o componente **`HerdingPhaseManager`**.
3. No `Awake()`, `HerdingPhaseManager` chama automaticamente `FlowerHouseNavMeshBuilder.Build(...)`, que gera o `NavMeshData` no plano `XZ` (`Area 0 = Walkable` no piso `26m × 36m`, `Area 1 = Not Walkable` nos móveis/vasos, `agentRadius = 0.36m`, `voxelSize = 0.12m`), instancia `NandaFairyPlayer` (`FairyController`), `YunaAutonomousGirl` (`GirlAIController` com `NavMeshAgent`) e todos os `FlowerPOI`s.

### Opção B — Bake Manual com Arte Customizada no Editor
Quando substituir os volumes provisórios por arte 2.5D/3D ilustrada:
1. Marque o piso da estufa como **Navigation Static** (`Walkable`) e os móveis/estantes/vasos grandes como **Not Walkable** (ou adicione `NavMeshObstacle` com **Carve = true** nos móveis).
2. Configure o agente da Yuna em *Navigation → Agents*:
   - `Radius = 0.36`, `Height = 1.25`, `Step Height = 0.25`, `Max Slope = 35°`.
3. Em `GirlAIController`, mantenha `agent.updatePosition = false` e `agent.updateRotation = false` — o `NavMeshAgent` fornece `steeringTarget` contornando quinas sem travar, enquanto `GirlSkipLocomotion` aplica o ritmo saltitante (`SpeedMultiplier` + `VerticalHopOffset`) e `SmoothDampAngle` suaviza as curvas.
4. Para móveis **baixos** (`height < 1.2m`), deixe `BlocksFairyFlight = false` no `FlowerHouseObstacleSpec` (sem collider na camada da Fada), permitindo que Nanda sobrevoe mesas e canteiros enquanto Yuna contorna pelo NavMesh.

---

## 3. Level Design — Mapa `26 m × 36 m` (~60% da City) & Armadilhas de Distração

```text
  Z = 36 ┌─────────────── [ PORTA DO TEATRO (0, 34.6) ] ───────────────┐
         │   (Rare) Lotus (-2.4, 32.8)       (Exotic) Jasmine (3.2)    │  ALA 3: Galeria das Orquídeas
         │   [Mesa Oeste]         (Rare) Peony (0, 27.8)   [Mesa Leste]│  (Última tentação antes da saída)
  Z = 25 ├───[Pilar NW]──────────────────────────────[Pilar NE]────────┤
         │                (Rare) Crystal Lily (0, 21.4)                │
         │  [Banco W]         [Ilha Central Estufa]         [Banco E]  │  ALA 2: Átrio Botânico Central
         │       (Rare) Moon Orchid (-4.6)   (Exotic) Tulip (4.8)      │  (Fada sobrevoa a ilha para guiar)
  Z = 12 ├───────────────────[Estante Alta Central]────────────────────┤
         │  (Exotic) Hydrangea (-8.8)       (Exotic) Camellia (8.6)    │
         │      [Mesa Baixa W]               [Mesa Baixa E]            │  ALA 1: Salão de Entrada
         │    (Common) Sunflower (-4.2)   (Common) Lavender (4.6)      │  (Onboarding gentil do Chamado)
  Z = 0  └────────────────── [ Yuna (0, 2.2) / Nanda (0, 4.0) ] ───────┘
```

### Princípios de Design das "Armadilhas de Distração"
1. **Onboarding gentil (Ala 1):** mesas baixas de madeira permitem ao jogador descobrir imediatamente que Nanda **voa por cima** dos móveis enquanto Yuna contorna pelo chão. Apenas flores comuns/exóticas (fácil de chamar).
2. **Assimetria voo vs. chão (Ala 2):** a *Ilha Central* tem duas passagens laterais; a passagem oeste tem uma **Flor Rara** (`Moon Orchid`) próxima ao corredor — se o jogador passar rente a ela com o foco baixo, Yuna corre para cheirá-la! O jogador aprende a **chamar um pouco antes** (ativando a janela de imunidade de `0.85s`) ou contornar pelo lado leste.
3. **Clímax bem-humorado (Ala 3):** logo antes da porta do Teatro (`Z = 34.6`), a *Temptation Lotus* (`Rare`, em `(-2.4, 32.8)`) fica à espreita. Um último chamado bem cronometrado traz Yuna saltitando alegremente pela porta rumo ao Teatro — **zero punição, zero estresse, 100% paciência e vínculo afetivo**.
