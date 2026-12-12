[← Quadros](README.md) · [English](../en/implementation-status.md)

# Status da implementação

O módulo foi construído primeiro em [Whiteboards](../../../projects/2026-12-06-whiteboards/README.md) (Q1–Q7) e no
Quadros 2 (W1–W9), e depois reconstruído do zero na `feat/whiteboards-rebuild` (2026-12-11), com um documento mais
limpo (campos do tipo em `data`), pacotes no lugar de bibliotecas de formas fixas no código e o motor dividido em
partes.

## Construído

| Peça | O quê |
|---|---|
| Backend | Banco (`wbd001`–`wbd011`); domínio e persistência; o formato do documento (um `IBoardItemType` por tipo); pacotes do sistema sincronizados na inicialização; commands e endpoints de quadros; histórico e foto; templates e imagens; API dos pacotes; 29 tools MCP; a foto recortada numa moldura; tabelas de banco e referências; templates de pacote. |
| Web 1–2 | Lista de quadros, novo quadro, o editor mínimo (canvas, selecionar, mover, redimensionar, girar, desfazer, salvamento automático, foto). |
| Web 3–5 | Texto rico (TipTap), formas dos pacotes, conectores. |
| Web 6–8 | Molduras, grupos, ordem das camadas, área de transferência; a barra de estilo, o painel de histórico e a galeria de templates; busca, modo apresentação, minimapa, exportação (PNG, SVG, PDF) e atalhos. |
| Web 9–12 | Caneta, ícones e imagens; blocos de código e cartões que viram; tabelas e raias; árvores e mapas mentais. |
| Modelos de banco | [Tabelas de banco](../../../projects/2026-12-11-whiteboards-db-tables/README.pt-BR.md) (T1–T5): o item `dbtable`, referências desenhadas de coluna a coluna, o painel lateral, o banco do quadro, o template "Database model" do pacote `er`. |
| Diagramas de sequência | [Diagramas de sequência](../../../projects/2026-12-11-whiteboards-sequence-diagrams/README.pt-BR.md): o item `sequence` com barras de ativação, fragmentos e notas, o painel lateral, o template "Sequence diagram" do pacote `uml`. |
| Gráficos | [Gráficos](../../../projects/2026-12-11-whiteboards-charts/README.pt-BR.md): o item `chart` (coluna, barra, linha, área, pizza, rosca), o painel de dados com colar de planilha, o template "Charts" do pacote `basic`. |
| Básico do quadro | [Básico do quadro](../../../projects/2026-12-11-whiteboards-canvas-basics/README.pt-BR.md): adição rápida, encaixe com guias, copiar e colar estilo, saltos de linha, fundo e vista inicial, links entre itens, modos da caneta (marca-texto, borracha, laço). |
| Pacotes (W3) | [Pacotes](../../../projects/2026-12-11-whiteboards-packs/README.pt-BR.md): 47 formas a mais em fluxograma, BPMN e UML; pacote `wireframe` (25 controles, 2 telas); pacotes de ícones de nuvem `aws`, `azure`, `gcp`, `kubernetes` (1.487 ícones, aba Nuvem no painel de ícones, um template de arquitetura cada). |
| Registros (W4) | [Registros](../../../projects/2026-12-11-whiteboards-records/README.pt-BR.md): o item `records` com visões de tabela, kanban, linha do tempo e matriz 2×2, arrastes no quadro, painel lateral com colar de planilha; templates de quadro de tarefas e roadmap no `agile`, matriz de prioridades no `strategy`. |
| Organização | [Organização](../../../projects/2026-12-12-whiteboards-organization/README.pt-BR.md): pastas com subpastas como linhas da lista (caminho no topo, arrastar, Mover para…, busca em todas as pastas); categorias na galeria; miniaturas sob demanda; a barra em grupos (13 botões). |
| Importação (W6) | [Importação](../../../projects/2026-12-11-whiteboards-import/README.pt-BR.md): fluxograma, sequência, classe e ER do Mermaid e arquivos draw.io viram itens do quadro, organizados com o MSAGL; um diálogo no menu do quadro, um endpoint e a tool MCP `whiteboards_import_diagram`. |
| Formatos (W5) | [Formatos](../../../projects/2026-12-11-whiteboards-formats/README.pt-BR.md): camadas, adesivos Twemoji, os itens `doc`, `slide`, `journey` e `storymap` com painéis laterais e arrastes; notas do apresentador na apresentação; um pacote `presentations` (5 apresentações); os templates de mapa de jornada e de histórias passaram para os itens novos. |
| Templates de oficina | [Templates de oficina](../../../projects/2026-12-11-whiteboards-workshop-templates/README.pt-BR.md): 60 templates em cinco pacotes novos (reuniões e retrospectivas, ideação, pesquisa e design, ágil, estratégia); busca e filtro por pacote na galeria de novo quadro. |
| Templates do sistema | [Templates do sistema](../../../projects/2026-12-11-whiteboards-system-templates/README.pt-BR.md): 24 quadros prontos nos pacotes do sistema, um por tipo de diagrama que o quadro desenha. |

## Falta

- **Configurações do quadro para agentes:** nenhuma tool MCP muda `board.background`, `view` ou `lineJumps` ainda.
- **Uma tool de alinhar para agentes:** os agentes alinham mudando `x`/`y` com `whiteboards_update_items`.
- **Concessão de pacotes:** as tabelas existem; as telas do admin esperam um pacote que não seja gratuito. Pacotes do
  usuário ainda não têm envio.
- **Árvores:** a linha de um galho é desenhada junto com o nó filho, então some enquanto só o pai está à vista; não há
  ferramenta de mapa mental na barra (Tab num post-it, forma ou texto começa um).
- **Importação:** cópia única (sem vínculo com o código); os outros tipos do Mermaid (estado, gantt, mindmap…), imagens e stencils próprios do draw.io não entram; os avisos da importação saem em inglês.
