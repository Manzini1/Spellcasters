# Spellcasters

Prototipo Godot .NET de combate em turnos inspirado em Gunbound, com magos 2D em uma arena 3D fechada.

O prototipo atual ja roda uma partida com ate 4 combatentes na arena. Em modo offline, o Jogador 1 e controlado localmente e os outros slots usam IA simples. Em modo online, o host pode receber ate 3 amigos para assumir os slots 2, 3 e 4.

## Controles

### Terceira pessoa

- `Mouse`: olha para os lados e para cima/baixo.
- `W`, `A`, `S`, `D`: anda relativo a direcao da camera.
- `Espaco` ou `A` no controle Xbox: pula.
- Ao andar, a animacao acompanha o direcional e essa direcao vira o novo norte do personagem.
- `Analogico esquerdo`: anda.
- `Analogico direito`: olha.
- Duplo clique esquerdo ou duplo `R3`: volta a camera para tras do norte atual do personagem.
- `F` ou `X` no controle Xbox: entra/sai do modo tiro.
- `Q`: teleporte curto na direcao da camera, uma vez por turno.
- `ESC`: libera ou captura o mouse.

### Modo tiro

- `Mouse`: move a seta direcional em 3D.
- `W`, `A`, `S`, `D`: ajustam levemente a seta.
- `Analogicos`: ajustam a seta.
- `Espaco` ou `R2`: segure para carregar forca, solte para disparar.
- `1`: projetil Spark, dois tiros leves por turno.
- `2`: projetil Meteor, tiro unico mais forte.
- `3`: projetil Inferno, especial liberado apos 4 acertos e resetado ao usar.

## Prototipo atual

- Arena quadrada 3D com chao e paredes.
- Terreno com pequenas elevacoes e plataformas baixas para testar verticalidade.
- Skillbar com slots `Q`, `1`, `2`, `3` e destaque da skill selecionada.
- Camera em terceira pessoa seguindo o player.
- Ate 4 magos por partida.
- Combate em turnos ate sobrar um vencedor.
- Rivais automatizados disparam com mira simples ou passam o turno.
- Projeteis com gravidade, dano, colisao com chao/personagem e preparacao para quicar na parede.
- Vento por rodada: depois que todos os jogadores vivos agem, a direcao e a forca mudam e passam a empurrar os projeteis. O HUD mostra um indicador circular no topo da tela com forca preenchida e seta central de direcao relativa a camera.
- Personagens usando spritesheets animadas em `assets/sprites/player`: `idle_front`, `idle_back` e `idle_side`, trocando a visao conforme a camera gira.

## Distribuicao e multiplayer online

Para distribuir uma demo jogavel offline/local:

1. Abra o projeto no Godot .NET.
2. Instale os export templates quando o Godot pedir.
3. Va em `Project > Export`.
4. Adicione preset `Windows Desktop`.
5. Exporte como pasta/ZIP e envie o ZIP para os amigos.

Para jogar online com amigos:

1. O jogador host abre a demo e clica `Host`.
2. Amigos abrem a demo, digitam o IP do host e clicam `Join`.
3. O host usa o slot 1; os amigos entram nos slots 2, 3 e 4.
4. Slots sem jogador continuam sendo controlados por IA simples.

A camada online usa `ENetMultiplayerPeer` na porta UDP `7777`.

Para testar na mesma rede local, use o IP local do host, por exemplo `192.168.x.x`.

Para testar pela internet, use uma das opcoes:

- liberar/encaminhar a porta UDP `7777` no roteador do host;
- usar uma VPN de LAN virtual como Tailscale, ZeroTier ou Radmin VPN e conectar pelo IP virtual do host.

O host e autoritativo: ele valida turno, aplica dano, avanca rodada, decide vencedor e sincroniza posicoes, HP, projeteis e efeitos.
