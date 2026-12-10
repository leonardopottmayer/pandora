[← Quadros](README.md) · [English](../en/implementation-status.md)

# Status da implementação

Construído nos projetos [Quadros](../../../projects/2026-12-06-whiteboards/README.pt-BR.md) (Q) e
[Quadros 2](../../../projects/2026-12-09-whiteboards-2/README.pt-BR.md) (W), uma etapa por vez, cada uma com seu
contrato, suas tools MCP e o orçamento de fluidez medido num quadro de 5.000 itens.

## Construído

| Etapa | O quê |
|---|---|
| Q1 | O módulo (quadros, documento, versão), a base do motor (interface de host, registros, viewport, renderizador, índice espacial), formas básicas e post-its, seleção, mover, redimensionar, girar, desfazer, salvar sozinho, 10 tools MCP |
| Q2 | Rich text em todo item que tem texto, o editor TipTap sobreposto |
| Q3 | Conectores: pontas presas ou soltas, rota reta, curva e em cotovelo, pontas de seta, rótulos em rich text |
| Q4 | Molduras, grupos, organizar (ordem, alinhar, distribuir), a área de transferência do sistema, atalhos, `_align_items` |
| Q5 | Imagens (envio, prévia, cache), caneta e borracha, minimapa |
| Q6 | Exportar PNG / SVG / PDF, modo apresentação, modelos (prontos e do usuário), a imagem do quadro para a lista e para agentes |
| Q7 | Bibliotecas de formas (fluxograma, organograma, mapa mental, BPMN, UML, ER), seções, raias, as pontas UML e pé de galinha, um modelo por biblioteca |
| Q11 | Estas docs |
| W1 | Texto livre, 16 formas básicas a mais, trava, opacidade do preenchimento, alinhamento vertical, fontes, copiar e colar estilo, texto do post-it que se ajusta e tamanhos de post-it, medidas ao redimensionar, tamanhos prontos de moldura, fundo e vista inicial do quadro, inverter as pontas do conector, `_update_board_settings` ([Quadros 2](../../../projects/2026-12-09-whiteboards-2/README.pt-BR.md)) |
| W2 | Adição rápida pelas âncoras do item, dobrar conector à mão (`waypoints`), saltos de linha (`board.lineJumps`) |
| W3 | Mapas mentais e árvores: `treeParent`, `treeLayout`, `collapsed`, Tab e Enter, layouts automáticos (direita, dois lados, para baixo), cores de ramo, recolher com contagem, trocar o pai arrastando, apagar e copiar a subárvore, nós de árvore pelo MCP |
| W4 | Ícones e logos (`icon`: Lucide e uma seleção do Simple Icons, carregados no uso, buscados com as formas, cor da marca), bibliotecas de fluxo de dados (Yourdon e Gane-Sarson), fluxo de valor e agentes de IA, 7 modelos (Venn, espinha de peixe, prós e contras, árvore de decisão, mapa conceitual, fluxo de dados, arquitetura de nuvem), ícones pelo MCP com nomes parecidos no erro |
| W5 | Quadros grandes: busca (Ctrl+F), o quadro como lista, links (URL ou item, `?item=`, Voltar), camadas que ocultam e travam (`board.layers`, `layer`), exportar e importar o arquivo do quadro (`.board.json` com imagens), `link`, `layer` e `layers` pelo MCP |
| W6 | Itens estruturados: blocos de código coloridos pelo highlight.js (22 linguagens, números de linha, tema do quadro ou escuro), grades de células com rich text (cabeçalho, largura das colunas, preenchimento de célula, Tab e Enter entre células), cartões que viram com o lado salvo; campos pelo MCP em incluir e mudar |
| W8 | Histórico de versões: pontos de restauração guardados pelo banco nos salvamentos (a cada 10 minutos de edição, antes da mudança de um agente, antes de uma restauração), versões com nome, as 100 sem nome mais novas mantidas, visualização só leitura no canvas, restaurar; `_list_versions`, `_restore_version` e `_get_board` com `historyVersion` pelo MCP |
| W9 | Estas docs postas em dia |

Testes: unitários do backend (`Pottmayer.Pandora.Modules.Whiteboards.Tests`), de integração
(`IntegrationTests/Modules/Whiteboards`, mais o teste de cobertura do MCP) e os testes Vitest do motor ao lado dos
arquivos.

## Não construído

- **Diagramas por código** (Q8, Q9): adiados em 2026-12-09, nada de Mermaid no Pandora por enquanto.
- **Itens vivos do Pandora no quadro** (W7: uma página do Notes, uma tarefa da Agenda, um item do Projects): pulada
  em 2026-12-09.
- **Conjuntos OData** (Q10): foram para o [projeto do OData](../../../projects/2026-12-06-odata/README.pt-BR.md),
  etapa O7.
- **Fora de propósito:** colaboração em tempo real, comentários, votação, desenho pensado para toque, carregar
  plugins, apagar bytes de imagens.

## Ideias futuras

O que o [backlog](../../../projects/2026-12-09-whiteboards-2/backlog.pt-BR.md) do Quadros 2 deixou de fora, para quando
houver necessidade: desenho inteligente (traços que viram formas), marca-texto e laço; diagramas por código; colaboração
e o que vem com ela (comentários, presença, votação, autor dos itens); e tirar o quadro para um produto próprio.
