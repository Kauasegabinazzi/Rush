# Curva de dificuldade da campanha: Meadow → Volcano → Alien

Revisão feita em 30/11/2026 pelo agente `level-designer`. Os números foram lidos dos construtores de fase, dos assets de configuração e das cenas salvas. As margens de pulo são **estimativas**, porque dependem da resolução do heightmap e dos montes aleatórios; a margem real fica em torno de ±1 m e só um playtest com o DebugHud (F1) confirma.

## Decisões do usuário (30/11/2026)

| Pergunta | Decisão | Efeito nas opções abaixo |
|---|---|---|
| A onda foi afrouxada por quê? | Para facilitar os testes, não por design. | Voltar a pressão real (P4-A) depois que a construção das fases estiver fechada. |
| Por que `gapWidth: 2` no Alien? | Provavelmente bug (o padrão do construtor é 9). | Corrigir em P1. |
| Cair deve reiniciar a fase? | Sim: cair sempre falha e reinicia. | Descartadas as opções de vala ou rio que só custam tempo (P2-A, P3 com fundo acima da lava). Ensinar o pulo com vãos letais, mas **largos** no começo. |

Pendências: tempo-alvo por fase; se dash e Perfect devem ser exigidos em algum ponto; se a perda de momento no Alien é intencional; dados de playtest de Volcano e Alien.

## Resumo

1. **O pico da campanha está na fase 2.** O Volcano é a fase mais difícil, e o Alien fica mais fácil nos três eixos: fendas, velocidade da onda e folga.
2. **A onda nunca alcança quem continua correndo.** A velocidade máxima dela (8 / 8 / 7 m/s) é menor que a corrida (12 m/s), então a folga mínima é sempre no spawn. A barra de perigo e o som da gosma quase não aparecem.
3. **O Meadow não testa nada.** Ele não tem vão e nada mata ali, então o primeiro pulo obrigatório do jogo já é letal (Volcano, 69 m).
4. **O Alien muda os verbos sem avisar.** Descer ladeira não dá velocidade, o tempo no ar quase dobra e mergulhar no ápice pode virar aterrissagem forte.
5. **As fendas do Alien estão com 2 m** (bug). Elas talvez nem exijam pulo e não têm marcador visual.

## Valores confirmados

| | Meadow | Volcano | Alien |
|---|---|---|---|
| waveStartPosition | -20 | -40 | -40 |
| waveStartSpeed | 5,84 | 3 | 3 |
| waveAcceleration | 0,6 | 0,6 | 0,6 |
| waveMaxSpeed | 8 | 8 | 7 |
| killHeight | -60 | -22,5 (lava em -22,2) | -38,2 |
| gapWidth / gapDepth | sem vãos | 5 / 4 | 2 / (não usado) |

- **Movimento** (`PlayerMovement.asset`): maxSpeed 12, gravity -30, fallGravityMultiplier 1,8, jumpHeight 2,2.
- **Padrões do código:** overspeedDrag 4; dash de 30 m/s por 0,18 s, saindo a 16 m/s; Perfect +5 m/s; aterrissagem forte acima de 28 m/s mantém 60%; o medidor enche 0,17/s acima de 11,5 m/s.
- **Alien** (`AlienMovement.asset`): gravity -14, jumpHeight 3, fallGravityMultiplier 1,3.
- **HUD e áudio** (iguais nas 3 cenas): `barMaxGap` 30, `dangerStartGap` 10, `silentGap` 45.

## 1. Por fase

O jogador nasce a 3 m e termina em `length - 1`, então percorre comprimento - 4.

Aceleração líquida na descida acima de 12 m/s, que é |g|·sinθ·cosθ - 4:

| Descida | Ganho com g = -30 | Ganho com g = -14 (Alien) |
|---|---|---|
| -10° | +1,1 m/s² | |
| -12° | +2,1 m/s² | |
| -14° | +3,0 m/s² | |
| -16° | +4,0 m/s² | **-0,3 m/s²** |

Ou seja, no Alien a descida nunca dá velocidade.

| | Meadow | Volcano | Alien |
|---|---|---|---|
| Comprimento | 320 m (18 segmentos) | 292 m (14) | 334 m (14) |
| Desnível total | -15,2 m | -17,2 m | -23,2 m |
| Subida / descida mais íngreme | +16° / -16° | +16° / -14° | +18° / -16° |
| Perigos | nenhum | 4 rios: 69, 124, 181, 246 m | 4 fendas: 75,6 / 139,6 / 206,6 / 280,6 m |
| Médio a 12 m/s | 26,3 s | 24,0 s | 27,5 s |
| Médio ganhando na descida | ≈ 24,4 s | ≈ 21,5 s | 27,5 s |
| Bom | ≈ 19,8 s | ≈ 18,0 s | ≈ 22 s (só dash e Perfect) |

### Meadow
- **Introduz:** corrida, ganho na descida (pico de ~18,5 m/s entre 142 e 167 m), pulo, mergulho, Perfect (só nos 24 montes aleatórios) e o medidor de dash.
- **Testa:** nada.
- **Combina:** nada.

### Volcano
- **Introduz:** o vão letal, avisado por braseiros 9 m antes de cada rio.
- **Testa:** o tempo do pulo, 4 vezes, sempre na mesma dificuldade. Os rios caem aos ≈ 5,4 / 9,5 / 13,7 / 18,4 s.
- **Combina:** nada.
- **Ponto positivo:** o ciclo subida (tensão) → pulo (pico) → descida (alívio).

### Alien
- **Introduz:** baixa gravidade e subidas de 18°.
- **Testa:** fendas de 2 m.
- **Combina:** nada novo.

## 2. Folga contra a onda

| t (s) | Meadow 12 m/s | Meadow 16 m/s | Volcano 12 | Volcano 16 | Alien 12 | Alien 16 |
|---|---|---|---|---|---|---|
| 0 | 23 | 23 | 43 | 43 | 43 | 43 |
| 5 | 47 | 63 | 81 | 101 | 75 | 95 |
| 10 | 67 | 107 | 104 | 144 | 103 | 143 |
| 15 | 87 | 147 | 124 | 184 | 131 | 191 |
| chegada | 132 | 185 | 160 | 208 | 194 | 242 |

- **Quem fica parado desde o início** é pego aos 3,4 s no Meadow e aos ≈ 8 s no Volcano e no Alien.
- **O aviso de perigo** (abaixo de 10 m) nunca dispara.
- **A onda só chega à linha de chegada** aos 42,9 / 44,0 / 55,2 s.

## 3. A curva entre as fases

- **Não sobe em ondas.**
  - O perigo vai de 0, para alto e plano, para baixo.
  - A pressão da onda cai de fase em fase.
- **Nenhuma fase ensina antes de testar.** O primeiro vão obrigatório já é letal.
- **O Alien muda o que o jogador sabe fazer, sem ensinar.**
  - O tempo no ar passa de 0,67 s para 1,23 s.
  - O alcance do pulo a 12 m/s passa de 8 m para 14,7 m.
  - O ganho de velocidade na descida acaba.
  - Mergulhar no ápice de um pulo de 3 m leva ~0,20 s e bate o chão a ~30 m/s. Apertar um pouco antes vira aterrissagem forte.

## 4. Problemas e opções

### P1. Fendas do Alien com 2 m (75,6 / 139,6 / 206,6 / 280,6 m)

Alcance do pulo em baixa gravidade a 12 m/s: ≈ 17–19 m. Margem estimada por largura:

| gapWidth | 6 | 9 | 12 | 14 | 16 |
|---|---|---|---|---|---|
| Margem | ~7,5 m | ~5 m | ~2,7 m | ~1,1 m | ~-0,6 m (pede dash no ar) |

- **A)** `gapWidth` 9 no `AlienSettings.asset` e reconstruir. Só Inspector.
- **B)** Largura progressiva: 6 → 9 → 12 → 14 (ou 16 na última). Exige uma lista de larguras no `AlienLevelBuilder` em vez de `settings.gapWidth`.
- **C)** Marcar as fendas com um par de `SP_Crystal01` brilhantes a ±8 m, 9 m antes do centro, como os braseiros do Volcano.
- **Recomendação:** B + C. Correção rápida: A + C.

### P2. O vão não tem introdução segura

Cair sempre reinicia a fase, então as valas não letais foram descartadas. Sobra:

- **B)** O primeiro rio do Volcano vira o vão de ensino: largo o bastante para errar pouco (gapWidth 3, margem ~2,2 m), com aviso bem visível.
- **C)** Só avisar melhor: braseiros maiores e fumaça no eixo da pista. Barato, mas não dá prática.
- **Recomendação:** B + C.

### P3. Volcano: 4 rios iguais, margem de ~0,6 m e crista cega (69 / 124 / 181 / 246 m)

Margem estimada por largura:

| gapWidth | 3 | 4 | 5 (atual) | 6 |
|---|---|---|---|---|
| Margem | ~2,2 m | ~1,4 m | ~0,6 m | ~-0,2 m |

- **A)** Largura progressiva: 3 → 4 → 4,5 → 5. Usa a mesma lista de larguras do P1-B.
- **B)** Rios no pé das descidas, onde o jogador chega a 15,8–17,2 m/s e alcança ~10,7–11,5 m. Combina pulo com momento e acaba com a crista cega.
- **C)** Ponte estreita de rocha num lado dos rios 3 e 4: caminho lento e seguro contra o pulo arriscado.
- **Recomendação:** A agora; C depois.

### P4. A onda não persegue ninguém

- **A)** Pressão real, subindo por fase, aplicada depois que a construção estiver fechada e validada com `/balance-check`:

  | | start | v0 | acc | max |
  |---|---|---|---|---|
  | Meadow | -15 | 8 | 1,0 | 10 |
  | Volcano | -20 | 8 | 1,0 | 10,5 |
  | Alien | -20 | 8 | 1,0 | 11 |

- **B)** Só percepção: `silentGap` de 45 para ~90 e `barMaxGap` de 30 para ~70.
- **Decisão:** A. A onda só foi afrouxada para facilitar os testes.

### P5. O Alien muda os verbos sem ensinar (primeiros 75 m)

- **A)** Trecho-escola entre 25 e 60 m: trocar `(35, -12)` por uma rampa `(15, +10)` e uma descida `(20, -12)`, com uma linha de cristais desenhando o arco do pulo.
- **B)** Descidas de 20° ou mais. O ganho é quase nulo (+0,5 m/s²); o ajuste real é em `overspeedDrag` ou `slopeGravityMultiplier` do `AlienMovement`, que é com o `systems-designer`.
- **Recomendação:** A, e levar o mergulho no ápice ao `systems-designer`.

### P6. Ordem das fases

Manter Meadow → Volcano → Alien e fazer do Alien o clímax corrigindo P1, P3 e P4.

## Arquivos usados

- `Assets/_Project/Scripts/Editor/MeadowLevelBuilder.cs`
- `Assets/_Project/Scripts/Editor/VolcanoLevelBuilder.cs`
- `Assets/_Project/Scripts/Editor/AlienLevelBuilder.cs`
- `Assets/_Project/Scripts/Editor/LevelKit.cs`
- `Assets/_Project/Data/Alien/AlienSettings.asset`
- `Assets/_Project/Data/Volcano/VolcanoSettings.asset`
- `Assets/_Project/Data/Alien/AlienMovement.asset`
- `Assets/_Project/Data/PlayerMovement.asset`
- `Assets/_Project/Scripts/Core/CollapseWave.cs`
- `Assets/_Project/Scripts/Race/CollapseRun.cs`
- `Assets/_Project/Scripts/Movement/PlayerController.cs`
- `Assets/_Project/Scenes/Level1_Meadow.unity`
- `Assets/_Project/Scenes/Level2_Volcano.unity`
- `Assets/_Project/Scenes/Level3_Alien.unity`
