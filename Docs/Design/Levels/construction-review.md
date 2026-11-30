# Revisão da construção das fases: Meadow, Volcano e Alien

Revisão feita em 30/11/2026 pelo agente `level-designer`. Ela parte de [campaign-curve.md](campaign-curve.md) e não repete aquela análise. O que está marcado como **(suposição)** não foi confirmado no código.

## Decisões do usuário (30/11/2026)

| Pergunta | Decisão |
|---|---|
| O que incomoda nas fases | Monotonia (tudo sobe e desce, sem momentos marcantes); pista reta, estreita e sem escolha de caminho; terreno, vegetação e pista não parecem o mesmo lugar. |
| Por onde começar | Volcano como piloto; depois Alien e Meadow. |
| Cair | Sempre falha e reinicia a fase. |

Ainda em aberto:
- tempo-alvo por fase;
- se o código de runtime (`TerrainShaper`, `VegetationScatter`) pode mudar;
- um pacote de arte por fase;
- se algum ponto deve exigir dash ou Perfect;
- ilhas flutuantes com collider no Alien;
- orçamento de performance.

## A. Diagnóstico

As três fases passam pelo mesmo processo: `Course[]` (comprimento, inclinação, curva) → `TrackLayout.Build` → waypoints → `TerrainShaper` → montes → `CarveGaps` → pintura por inclinação → `VegetationScatter` → landmarks. Só mudam a paleta e os prefabs.

### 1. Monotonia

- **Sobe e desce a cada ~2 s.** Os trechos têm de 10 a 35 m, e o sinal da inclinação troca quase sempre. No Meadow são 13 trocas em 320 m.
- **Montes demais.** `AddMounds` usa espaçamento regular `(comprimento - 50) / moundCount`.
  - Meadow: 24 montes, um a cada ~11 m, com 3 a 6 m de altura.
  - Somam-se o ruído `rollingHeight` e mais 20 a 30 "field mounds".
  - Resultado: um calombo a cada ~1 s.
- **Perigos sempre no mesmo lugar.** `CrestDistances` põe os 4 vãos de cada fase logo depois de uma crista.
- **Marcos em espaçamento fixo**, de 11 em 11% ou de 15 em 15% da pista. Nenhum ponto se destaca.
- **Nenhum trecho foge do padrão.** Não há descida longa, plano de descanso, mirante nem set piece.

### 2. Forma da pista

- **Quase reta.**
  - A curva máxima é de 20°, aplicada como uma quina instantânea (`yaw += segment.turn`).
  - Somando as curvas, o Meadow gira +5° no total e o Volcano e o Alien, +10°.
- **Largura constante.**
  - `TrackSegment.width` existe, mas `BuildCourse` grava sempre 8 e nada usa o campo.
  - A largura real vem de valores fixos para a fase inteira: o `laneHalfWidth` do `TerrainShaper` (28 / 22 / 26 m) e as distâncias mínimas do scatter.
  - O resultado é um tubo uniforme, com as paredes de um vale logo depois.
- **Sem escolha de caminho.**
  - Existe uma polilinha só.
  - O `TerrainShaper` achata tudo dentro de `laneHalfWidth`, então qualquer relevo que poderia ser rota alternativa some.

### 3. Visual

1. **A pista não existe visualmente.** O terreno é pintado só pela inclinação, e no Meadow a grama de detalhe cobre a linha onde se corre.
2. **A vegetação parece salpicada.** Os pontos são sorteados de forma uniforme, sem agrupamento e sem uma faixa que emoldure a borda. Depois de `maxPathDistance`, o morro fica pelado.
3. **Pacotes de arte misturados** na mesma fase.
4. **Volcano e Alien usam chão procedural** (`MakeColorLayer`: ruído de 256 px, sem normal map). Os props têm textura feita à mão, então parecem colados por cima.
5. **Props sem ligação com o chão** e sem mancha de textura na base.
6. **Fim do mundo à vista.** `ApplyEdgeFalloff` derruba o terreno até y = -50.
7. **Nenhum marco guia o jogador.** A névoa chega a 50% em ~140–185 m, então a chegada, a ~300 m, nunca aparece da largada.

### Achados laterais

- `MeadowLevelBuilder` duplica quase todo o `LevelKit`.
- `CollapseRun.Start` usa `FindObjectsByType` em código de runtime.

## Números do movimento usados para dimensionar

### Pulo (g -30, multiplicador de queda 1,8, altura 2,2)

- 0,67 s no ar.
- Alcance no plano: 8,0 m a 12 m/s · 10,7 m a 16 m/s · 12,0 m a 18 m/s.
- Pousando 4 m abaixo da decolagem: 10,3 m a 12 m/s e 13,8 m a 16 m/s.

### Outros números

- **Pulo com dash no ápice:** ≈ 14,5 m a 12 m/s.
- **Aterrissagem forte:** acontece acima de 28 m/s de velocidade vertical, ou seja, uma queda de mais de ~5 m abaixo da decolagem já pune.
- **Alien:** 1,23 s no ar, 14,7 m de alcance a 12 m/s.

### Curvas

A física não limita as curvas: o raio mínimo é de ~2,4 m a 12 m/s e ~5,7 m a 18 m/s. Os limites reais são outros três:

1. **`GooWave.width` = 110.** Em curvas de raio menor que 55 m, a fita de gosma se cruza do lado de dentro. Com curvas de raio 35 m, `width` deve ficar ≤ 70.
2. **Ponto mais próximo global.** `TrackPath.ProgressOf` e `TerrainShaper.ClosestOnPath` buscam o ponto mais próximo da pista inteira. Partes não consecutivas da pista precisam ficar a ≥ 60 m uma da outra.
3. **Arcos.** São feitos de n subtrechos com a mesma curva, e o raio sai de r ≈ L / θ(rad).

## B. Layouts novos

Larguras de referência: 20–24 m é largo (descanso), 10–12 m é o padrão, 5–6 m é tenso e 4–5 m é ponte.

### Volcano: "Fuga da Erupção" (piloto)

**Identidade:** a lava sempre ao lado. O vulcão em erupção fica atrás, e a torre de obsidiana da chegada fica à frente.

```
LARGADA(0) [colunas; vulcão em erupção ATRÁS]
  |  larg 12
  \__ descida de fuga -10°, curva 40° dir (25-70)
      |  RIO-ESCOLA 3 m @82, no plano, braseiros + fumaça, larg 14
      | subida +12° -> MIRANTE (125): vê o lago e a torre
     (125) BIFURCA
        |\
        | \  B: PONTE DE BASALTO, corda, larg 5, lava dos 2 lados
        |  \     vãos de 4 m
        A: margem, arco 120° esq r40 (84 m), larg 6, lava à esq
        |___\________(210) junta
              \  GARGANTA -12°, 50 m, larg 6 (penhascos)
               \_ RIO 2 4,5 m @255, no pé
                 \_ saída +4° -> 0°, curva 30° dir, larg 14
                    RIO 3 4 m @282
                  CHEGADA (300) [torre 40 m]
```

| # | Trecho | m | Incl. | Curva | Larg. | Evento | t (s) |
|---|---|---|---|---|---|---|---|
| 1 | Largada | 0–25 | 0° | — | 12 | Erupção atrás | 0–2,1 |
| 2 | Descida de fuga | 25–70 | -10° | 40° dir. | 10 | — | 2,1–5,2 |
| 3 | Rio-escola | 70–95 | 0° | — | 14 | Rio de 3 m em 82 | 5,2–7,0 |
| 4 | Mirante | 95–125 | +12° | — | 8 | Vista do lago | 7,0–9,6 |
| 5A | Margem (segura) | 125–210 | 0° | 120° esq., r40 | 6 | Lava de um lado | 9,6–16,1 |
| 5B | Ponte (arriscada) | corda | 0° | — | 5 | Dois vãos de 4 m | ≈ −1,2 s |
| 6 | Garganta | 210–260 | -12° | — | 6 | Rio de 4,5 m em 255 | 16,1–19,3 |
| 7 | Saída | 260–300 | +4° → 0° | 30° dir. | 14 | Rio de 4 m em 282 | 19,3–23,0 |

### Meadow: "Colinas do Vento"

**Identidade:** velocidade e fluxo; é a única fase sem queda letal.

| # | Trecho | m | Incl. | Curva | Larg. | Evento | t (s) |
|---|---|---|---|---|---|---|---|
| 1 | Largada | 0–25 | 0° | — | 16 | — | — |
| 2 | Aquecimento | 25–75 | -10° | 30° dir. | 12 | — | — |
| 3 | Troncos | 75–120 | 0/+4° | — | 6 | Troncos em 88 e 108 | — |
| 4 | Mirante | 120–150 | +12° | — | 10 | — | — |
| 5 | Grande Descida | 150–235 | -14° → -10° | 80° esq., r32 | 28 | Pico de ~18 m/s | — |
| 6A | Base do Carvalho (segura) | 235–300 | 0° | 110° dir., r34 | 12 | — | — |
| 6B | Morro (arriscada) | corda | +16° → -12° | — | 6 | Chance de Perfect | ≈ −0,9 s |
| 7 | Reta final | 300–335 | -4° → 0° | — | 24 | Farol | — |

Duração total: ~24,7 s.

### Alien: "Jardim Suspenso"

**Identidade:** tempo no ar e verticalidade.

| # | Trecho | m | Incl. | Curva | Larg. | Evento |
|---|---|---|---|---|---|---|
| 1 | Largada | 0–25 | 0° | — | 12 | — |
| 2 | Escola de ar | 25–65 | +10° → -12° | — | 12 | Arco de cristais |
| 3 | Fenda 1 | 65–90 | 0° | — | 12 | 6 m |
| 4 | Anel de Cristal | 90–160 | -6° | 90° esq., r45 | 10 | — |
| 5A | Vale (seguro) | 160–230 | 0° | 100° dir., r40 | 8 | — |
| 5B | Ilhas (arriscado) | corda | — | — | Ilhas de 8 m | 3 vãos de 10–12 m |
| 6 | Fenda 2 | 230–255 | 0° | — | 12 | 9 m |
| 7 | Abismo | 255–300 | +18° → -8° | — | 10 | 12 m |
| 8 | Chegada | 300–335 | 0° | — | 16 | Farol |

Duração total: ~28 s.

## C. Bifurcações com uma pista 1D

- **C1 (recomendada).** Os waypoints seguem a rota segura em arco, e o atalho é a corda desse arco, afastada no máximo ~20 m da linha. O progresso continua contínuo, então a onda, o HUD e o ghost funcionam sem mudança. O relevo do atalho precisa ser aplicado **depois** do `ShapeTerrain`.
- **C2.** Linha central entre duas rotas paralelas. O progresso é igual nas duas, então a vantagem só pode ser de velocidade.
- **C3.** `TrackPath` com busca em janela e ramos. Aceita qualquer forma, mas mexe em runtime e no `GooWave`.

## D. Visual coeso

1. Trilha pintada no terreno pela distância à linha (camada própria, borda com ruído).
2. Moldura de vegetação: faixa densa logo além da trilha, agrupada por ruído, mais esparsa longe dela; sem grama de detalhe na trilha.
3. Um pacote de arte por fase; chão com texturas reais em vez do ruído procedural.
4. Mancha de textura na base dos props.
5. Farol de 40–60 m na chegada, visível da largada, com névoa mais leve.
6. Anel de serras na borda do mapa em vez do falloff para y = -50.
7. Sol em contraluz atrás do farol.

## E. Plano

### Só dados e Inspector

1. `gapWidth` do Alien de 2 para 9.
2. `moundCount` para ~4–6 por fase.
3. `GooWave.width` de 110 para ~70.

### Editor (Rush.Editor)

4. `BuildCourse` com largura por trecho e utilitário de arco.
5. No `LevelKit`:
   - lista explícita de vãos;
   - `PaintTrail`;
   - relevos carimbados;
   - lava ou abismo dos lados;
   - rota de atalho;
   - farol;
   - anel de borda.
6. Volcano.
7. Meadow (migrar para o `LevelKit`).
8. Alien.

### Runtime

9. `TerrainShaper` com corredor de largura por ponto.
10. `VegetationScatter` com moldura e agrupamento.
11. C3 (opcional).

### Depois

Playtest com F1 a cada passo; por fim, endurecer a onda (P4-A) com `/balance-check`.
