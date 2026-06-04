# -*- coding: utf-8 -*-
from fpdf import FPDF
from pathlib import Path

OUTPUT = Path(__file__).parent / "Documentacao_PackmanClone.pdf"


class DocPDF(FPDF):
    def header(self):
        if self.page_no() > 1:
            self.set_font("Helvetica", "I", 8)
            self.set_text_color(100, 100, 100)
            self.cell(0, 8, "PackmanClone - Documentacao Tecnica", align="C")
            self.ln(10)

    def footer(self):
        self.set_y(-15)
        self.set_font("Helvetica", "I", 8)
        self.set_text_color(120, 120, 120)
        self.cell(0, 10, f"Pagina {self.page_no()}", align="C")

    def chapter_title(self, title):
        self.ln(4)
        self.set_font("Helvetica", "B", 14)
        self.set_text_color(20, 40, 120)
        self.multi_cell(0, 8, title)
        self.ln(2)
        self.set_draw_color(20, 40, 120)
        self.line(10, self.get_y(), 200, self.get_y())
        self.ln(4)

    def section_title(self, title):
        self.ln(2)
        self.set_font("Helvetica", "B", 11)
        self.set_text_color(40, 40, 40)
        self.multi_cell(0, 6, title)
        self.ln(1)

    def body(self, text):
        self.set_font("Helvetica", "", 10)
        self.set_text_color(30, 30, 30)
        self.multi_cell(0, 5, text)
        self.ln(2)

    def bullet(self, text):
        self.set_font("Helvetica", "", 10)
        self.set_text_color(30, 30, 30)
        self.multi_cell(0, 5, f"  - {text}")
        self.ln(1)

    def code_block(self, text):
        self.set_font("Courier", "", 9)
        self.set_fill_color(245, 245, 245)
        self.set_text_color(20, 20, 20)
        for line in text.split("\n"):
            self.cell(0, 4.5, "  " + line, ln=True, fill=True)
        self.ln(3)


def build_pdf():
    pdf = DocPDF()
    pdf.set_auto_page_break(auto=True, margin=20)
    pdf.add_page()

    pdf.ln(40)
    pdf.set_font("Helvetica", "B", 26)
    pdf.set_text_color(20, 40, 120)
    pdf.cell(0, 12, "PackmanClone", ln=True, align="C")
    pdf.ln(4)
    pdf.set_font("Helvetica", "", 16)
    pdf.set_text_color(60, 60, 60)
    pdf.cell(0, 10, "Documentacao Tecnica do Projeto", ln=True, align="C")
    pdf.ln(8)
    pdf.set_font("Helvetica", "", 11)
    pdf.cell(0, 8, "Clone 2D de Pac-Man em Unity", ln=True, align="C")
    pdf.cell(0, 8, "Engine: Unity 6  |  Linguagem: C#", ln=True, align="C")
    pdf.ln(30)
    pdf.set_font("Helvetica", "I", 10)
    pdf.set_text_color(100, 100, 100)
    pdf.multi_cell(0, 5, "Este documento descreve a arquitetura, os scripts, os sistemas de gameplay e as ferramentas de editor implementados no projeto.", align="C")

    pdf.add_page()
    pdf.chapter_title("1. Visao Geral do Projeto")
    pdf.body(
        "PackmanClone e um jogo 2D inspirado em Pac-Man, desenvolvido em Unity. O jogador controla "
        "o Pac-Man em labirintos gerados proceduralmente, coleta bolinhas, evita fantasmas e pode "
        "ativar um modo furtivo temporario. O projeto inclui menu principal estilizado, fase tutorial "
        "(Fase1) e fase principal (Fase2)."
    )
    pdf.section_title("1.1 Cenas do jogo")
    pdf.bullet("Menu.unity - Tela inicial com botoes Tutorial e Jogar")
    pdf.bullet("Fase1.unity - Fase tutorial com popup explicativo")
    pdf.bullet("Fase2.unity - Fase principal (sem tutorial, com pontuacao no game over)")
    pdf.section_title("1.2 Fluxo do jogo")
    pdf.body(
        "Menu -> Tutorial (Fase1) ou Jogar (Fase2). Em ambas as fases, o ProceduralLevelBuilder "
        "gera um labirinto unico na inicializacao. O jogador coleta bolinhas ate vencer ou ser "
        "capturado por um fantasma."
    )
    pdf.section_title("1.3 Estrutura de pastas")
    pdf.bullet("Assets/Scripts/ - Scripts de gameplay e UI")
    pdf.bullet("Assets/Editor/ - Ferramentas exclusivas do Unity Editor")
    pdf.bullet("Assets/Scenes/ - Cenas Menu, Fase1 e Fase2")
    pdf.bullet("Assets/Sprites/ - Sprites do Pac-Man, fantasmas e UI")
    pdf.bullet("Assets/Animation/ - Animacoes do jogador")
    pdf.bullet("Assets/Resources/Prefabs/ - Prefabs de parede e bolinha")

    pdf.add_page()
    pdf.chapter_title("2. Arquitetura e Sistemas Principais")
    pdf.section_title("2.1 Singletons e estado global")
    pdf.bullet("GameManager.instance - Pontuacao e condicao de vitoria")
    pdf.bullet("GameOverManager.instance - Popup de derrota")
    pdf.bullet("ProceduralLevelBuilder.Instance - Geracao do nivel")
    pdf.bullet("SecondaryEnemySpawner.Instance - Spawn do segundo fantasma")
    pdf.bullet("PlayerStealthMode (estatico) - Modo furtivo do jogador")
    pdf.bullet("MazeNavigation (estatico) - Grade e pathfinding do labirinto")
    pdf.bullet("TutorialState (estatico) - Flag para pular tutorial")
    pdf.bullet("MazeRuntimeState (estatico) - Controle de seed do labirinto")
    pdf.section_title("2.2 Ordem de execucao na fase")
    pdf.body(
        "1) ProceduralLevelBuilder (Awake, ordem -100) gera o labirinto.\n"
        "2) MazeNavigation.Configure registra a grade para pathfinding.\n"
        "3) GameManager conta as bolinhas e inicializa a pontuacao.\n"
        "4) PlayerMovement e EnemyMovement controlam movimento e colisoes.\n"
        "5) Collectible notifica GameManager a cada bolinha coletada."
    )

    pdf.add_page()
    pdf.chapter_title("3. Geracao Procedural do Labirinto")
    pdf.section_title("3.1 MazeGenerator.cs")
    pdf.body(
        "Classe estatica que implementa geracao de labirinto por backtracking recursivo (DFS). "
        "Recebe cellsX, cellsY, seed e extraLoops."
    )
    pdf.bullet("Gera grade booleana IsWall com dimensoes (cellsX*2+1) x (cellsY*2+1)")
    pdf.bullet("Carve() - Remove paredes aleatoriamente a partir de (1,1) usando DFS")
    pdf.bullet("TryAddLoop() - Abre paredes extras para criar loops e evitar becos unicos")
    pdf.bullet("Retorna struct MazeData com IsWall, dimensoes e contagem de celulas")
    pdf.section_title("3.2 ProceduralLevelBuilder.cs")
    pdf.body("MonoBehaviour principal da geracao de nivel. Executa BuildLevel() no Awake.")
    pdf.bullet("ResolveReferences() - Encontra Player, Enemy, Walls e prefabs automaticamente")
    pdf.bullet("SpawnWalls() - Instancia WallCell em cada celula de parede")
    pdf.bullet("SpawnPellets() - Coloca bolinhas nos corredores com densidade configuravel")
    pdf.bullet("PlaceActors() - Posiciona jogador e fantasma em cantos opostos do labirinto")
    pdf.bullet("FindSpawnCell() - Escolhe celulas validas longe de paredes e do outro ator")
    pdf.bullet("FitCamera() - Ajusta camera ortografica para enquadrar o labirinto")
    pdf.bullet("SpawnSecondaryEnemy() - Clona fantasma template com cor personalizada")
    pdf.section_title("3.3 MazeRuntimeState.cs")
    pdf.body(
        "Controla a seed usada na geracao. RequestNewSeed() marca que a proxima partida deve "
        "usar labirinto diferente. ConsumeSeedForGeneration() retorna a seed no momento da geracao."
    )

    pdf.add_page()
    pdf.chapter_title("4. Navegacao e Pathfinding (MazeNavigation.cs)")
    pdf.body(
        "Sistema estatico que converte coordenadas mundo <-> grade e calcula caminhos para os fantasmas."
    )
    pdf.bullet("Configure() - Registra IsWall, origem e tamanho da celula")
    pdf.bullet("WorldToGrid() / GridToWorld() - Conversao de coordenadas")
    pdf.bullet("IsWalkable() - Verifica se celula nao e parede")
    pdf.bullet("GetNearestWalkable() - BFS para encontrar celula valida mais proxima")
    pdf.bullet("FindPath() - BFS do fantasma ate o jogador, retorna lista de waypoints")
    pdf.bullet("CanStepFromWorld() - Verifica movimento cardinal a partir de posicao mundo")
    pdf.bullet("GetGridFallbackDirection() - Direcao heuristica quando pathfinding falha")

    pdf.add_page()
    pdf.chapter_title("5. Sistema do Jogador")
    pdf.section_title("5.1 PlayerMovement.cs")
    pdf.body("Controla movimento grid-like do Pac-Man com fisica 2D.")
    pdf.bullet("Entrada: WASD ou setas do teclado")
    pdf.bullet("Movimento em FixedUpdate com Rigidbody2D.linearVelocity")
    pdf.bullet("IsBlocked() - CircleCast contra layer Wall antes de mover")
    pdf.bullet("RotatePlayer() - Gira sprite conforme direcao (0, 90, 180, -90 graus)")
    pdf.bullet("TryCollect() - Detecta bolinhas via trigger e chama Collectible.TryCollect()")
    pdf.section_title("5.2 PlayerStealthMode.cs")
    pdf.body(
        "Modo furtivo ativado a cada 40 bolinhas coletadas, durando 10 segundos. "
        "Enquanto ativo, fantasmas nao matam o jogador (CanDetectKill retorna false)."
    )
    pdf.code_block("PelletsPerActivation = 40\nDurationSeconds = 10f\nShouldActivateAtScore(score) -> score % 40 == 0")
    pdf.section_title("5.3 PlayerStealthVisual.cs")
    pdf.body(
        "Efeitos visuais do modo furtivo: cor pulsante azul/dourado, escala aumentada, "
        "aura (StealthGlow) e parametro Stealth no Animator para animacao mais rapida."
    )

    pdf.add_page()
    pdf.chapter_title("6. Sistema dos Fantasmas")
    pdf.section_title("6.1 EnemyMovement.cs")
    pdf.body("IA de perseguicao com pathfinding BFS e fallback heuristico.")
    pdf.bullet("UpdatePath() - Recalcula caminho a cada 0.25s ou quando jogador muda de celula")
    pdf.bullet("GetPathDirection() - Segue waypoints do BFS em direcoes cardinais")
    pdf.bullet("AlignToCorridorCenter() - Centraliza fantasma no corredor durante movimento")
    pdf.bullet("HasLineOfSightToPlayer() - Aumenta velocidade em 15% com linha de visao")
    pdf.bullet("CanDetectKill() - Respeita stealth, delay inicial e popup de tutorial")
    pdf.bullet("IsTouchingPlayer() - Distancia + overlap do trigger de kill")
    pdf.bullet("IgnoreLayerCollision Enemy/Wall - Fantasmas atravessam paredes na fisica")
    pdf.section_title("6.2 SecondaryEnemySpawner.cs")
    pdf.body(
        "Spawna um segundo fantasma verde apos o jogador coletar 25 bolinhas. "
        "Usa ProceduralLevelBuilder.SpawnSecondaryEnemy() com template do fantasma existente."
    )
    pdf.section_title("6.3 GhostAppearance.cs")
    pdf.body(
        "Recoloracao procedural de sprites de fantasma. Copia textura via RenderTexture, "
        "preserva olhos brancos e pupilas azuis, aplica cor do corpo. Funciona com "
        "SpriteRenderer (jogo) e Image (menu UI). Cache de sprites recoloridos."
    )

    pdf.add_page()
    pdf.chapter_title("7. Gameplay, Pontuacao e UI de Jogo")
    pdf.section_title("7.1 GameManager.cs")
    pdf.body("Gerencia pontuacao e vitoria.")
    pdf.bullet("RefreshCollectibleCount() - Conta bolinhas ativas na cena")
    pdf.bullet("AddScore() - Incrementa score, ativa stealth, spawna 2o fantasma, verifica vitoria")
    pdf.bullet("ShowWin() - Ativa WinManager quando score >= totalCollectibles")
    pdf.section_title("7.2 Collectible.cs")
    pdf.body("Componente nas bolinhas. TryCollect() evita coleta dupla, chama GameManager.AddScore() e destroi o objeto.")
    pdf.section_title("7.3 GameOverManager.cs")
    pdf.body("Exibe popup de game over, pausa o jogo (Time.timeScale = 0).")
    pdf.bullet("showScoreOnGameOver - Exibe 'Pontos: X' na Fase2")
    pdf.bullet("RestartGame() - Nova seed + recarrega cena atual")
    pdf.bullet("GoToMenu() - Volta ao menu principal")
    pdf.section_title("7.4 WinManager.cs")
    pdf.body("Popup de vitoria ao coletar todas as bolinhas. RestartGame() e GoToMenu() com comportamento similar ao GameOverManager.")
    pdf.section_title("7.5 TutorialPopup.cs")
    pdf.body(
        "Controla popup e blur do tutorial na Fase1. So executa logica completa no objeto "
        "TutorialPopUp. Respeita TutorialState.skipTutorial para Fase2 e game over."
    )
    pdf.section_title("7.6 TutorialState.cs")
    pdf.code_block("public static bool skipTutorial = false;")
    pdf.body("Definido como true ao clicar Jogar no menu.")

    pdf.add_page()
    pdf.chapter_title("8. Menu Principal (MenuManager.cs)")
    pdf.body("Script com [ExecuteAlways] que monta visualmente o menu e gerencia navegacao.")
    pdf.section_title("8.1 Visual do menu")
    pdf.bullet("BuildDecor() - Cria MenuDecor: fundo, moldura azul, bolinhas, fantasmas, icone Pac-Man")
    pdf.bullet("StyleTitle() - Titulo PAC-MAN amarelo com outline")
    pdf.bullet("StyleButtons() - Botoes TUTORIAL (vermelho) e JOGAR (azul)")
    pdf.bullet("RefreshMenuSprites() - Atualiza sprites mesmo se MenuDecor ja existir")
    pdf.bullet("GhostAppearance.ApplyBodyColor() - Fantasmas coloridos no menu")
    pdf.bullet("Animacao do Pac-Man e bob dos fantasmas no Update (somente em Play)")
    pdf.section_title("8.2 Navegacao")
    pdf.bullet("GoToTutorial() -> Carrega Fase1")
    pdf.bullet("GoToGame() -> Define skipTutorial, reseta stealth, carrega Fase2")

    pdf.add_page()
    pdf.chapter_title("9. Ferramentas do Unity Editor")
    pdf.section_title("9.1 MenuSceneTools.cs")
    pdf.bullet("Tools/Packman/Recarregar Menu do disco")
    pdf.bullet("Tools/Packman/Forcar visual do Menu")
    pdf.bullet("Limpeza automatica de scripts missing e componentes legados")
    pdf.section_title("9.2 Fase1SceneTools.cs")
    pdf.bullet("Tools/Packman/Recarregar Fase1 do disco")
    pdf.bullet("Aviso quando Fase1 parece vazia no Editor")
    pdf.section_title("9.3 MazePrefabCreator.cs")
    pdf.body("Utilitario de editor para criar prefabs de parede e bolinha.")

    pdf.add_page()
    pdf.chapter_title("10. Fisica, Layers e Colisoes")
    pdf.bullet("Layer Wall - Paredes do labirinto (bloqueia jogador)")
    pdf.bullet("Layer Enemy - Fantasmas ignoram colisao fisica com Wall")
    pdf.bullet("Jogador usa CircleCollider2D para movimento e coleta")
    pdf.bullet("Fantasma usa CircleCollider2D (corpo) + trigger (kill)")
    pdf.bullet("Physics2D.IgnoreCollision entre corpo do fantasma e jogador")
    pdf.bullet("Kill detectado por trigger ou distancia entre centros")

    pdf.add_page()
    pdf.chapter_title("11. Referencia Rapida de Scripts")
    scripts = [
        ("GameManager.cs", "Pontuacao, vitoria, orquestracao de eventos"),
        ("PlayerMovement.cs", "Movimento do jogador e coleta"),
        ("PlayerStealthMode.cs", "Modo furtivo (40 bolinhas / 10s)"),
        ("PlayerStealthVisual.cs", "Efeitos visuais do furtivo"),
        ("EnemyMovement.cs", "IA com BFS e perseguicao"),
        ("SecondaryEnemySpawner.cs", "2o fantasma apos 25 bolinhas"),
        ("Collectible.cs", "Bolinha coletavel"),
        ("MazeGenerator.cs", "Algoritmo de labirinto"),
        ("MazeNavigation.cs", "Pathfinding BFS na grade"),
        ("MazeRuntimeState.cs", "Controle de seed"),
        ("ProceduralLevelBuilder.cs", "Montagem completa do nivel"),
        ("GhostAppearance.cs", "Recoloracao de fantasmas"),
        ("GameOverManager.cs", "Tela de derrota"),
        ("WinManager.cs", "Tela de vitoria"),
        ("TutorialPopup.cs", "Popup tutorial e blur"),
        ("TutorialState.cs", "Flag skip tutorial"),
        ("MenuManager.cs", "Menu visual e navegacao"),
        ("MenuSceneTools.cs", "Ferramentas editor do menu"),
        ("Fase1SceneTools.cs", "Ferramentas editor Fase1"),
    ]
    pdf.set_font("Helvetica", "B", 9)
    pdf.set_fill_color(230, 235, 250)
    pdf.cell(55, 7, "Script", border=1, fill=True)
    pdf.cell(125, 7, "Funcao", border=1, fill=True, ln=True)
    pdf.set_font("Helvetica", "", 9)
    for name, desc in scripts:
        pdf.cell(55, 6, name, border=1)
        pdf.cell(125, 6, desc, border=1, ln=True)

    pdf.add_page()
    pdf.chapter_title("12. Resumo das Mecanicas Implementadas")
    pdf.section_title("12.1 Labirinto procedural")
    pdf.body("Cada partida pode gerar layout diferente usando seed. Loops extras evitam labirinto puramente arboreo.")
    pdf.section_title("12.2 Coleta e vitoria")
    pdf.body("Coletar todas as bolinhas ativa popup de vitoria. Pontuacao = bolinhas coletadas.")
    pdf.section_title("12.3 Modo furtivo")
    pdf.body("A cada 40 bolinhas: 10s invencivel + visual pulsante. Fantasmas param de matar.")
    pdf.section_title("12.4 Segundo fantasma")
    pdf.body("Apos 25 bolinhas, spawna fantasma verde adicional longe do jogador e do primeiro.")
    pdf.section_title("12.5 Tutorial vs Fase principal")
    pdf.body("Fase1 mostra popup tutorial pausado. Fase2 pula tutorial e mostra pontos no game over.")
    pdf.section_title("12.6 Menu tematico")
    pdf.body("Tela estilo Pac-Man com moldura, bolinhas, 4 fantasmas coloridos, titulo amarelo e botoes estilizados.")

    pdf.ln(10)
    pdf.set_font("Helvetica", "I", 9)
    pdf.set_text_color(100, 100, 100)
    pdf.multi_cell(0, 5, "Documento gerado a partir do codigo-fonte do projeto PackmanClone.")

    pdf.output(str(OUTPUT))
    print(f"PDF gerado: {OUTPUT}")


if __name__ == "__main__":
    build_pdf()
