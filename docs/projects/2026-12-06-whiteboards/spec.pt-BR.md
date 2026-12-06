# Quadros (Whiteboards): spec

[Resumo](README.pt-BR.md) · [English](spec.md)

## 1. Objetivo

Um quadro branco nosso, tão completo quanto os que o usuário paga hoje: um quadro infinito com formas,
post-its, rich text, conectores, frames, imagens e caneta, exportável em PNG, SVG e PDF, editável por
agentes pelo MCP e gerado a partir de código na sintaxe de fluxograma do Mermaid.

Feito do zero: motor próprio em Canvas 2D, sem biblioteca de quadro. A experiência pode se inspirar em
quadros que já existem; o visual é o do Pandora ([DESIGN.md](../../../client-web/DESIGN.md)).

## 2. Escopo

Dentro: tudo o que está nas etapas da §7.

Fora, até haver necessidade:

- Colaboração em tempo real e compartilhamento (um usuário por quadro).
- Comentários, modo apresentação, votação, cronômetro.
- Desenho pensado para toque em tablets (mouse e trackpad primeiro; só arrastar e zoom básicos no toque).
- Tipos de diagrama por código além de fluxogramas.

## 3. Decisões

| Assunto | Decisão |
|---|---|
| Módulo | Módulo novo **Whiteboards** ("Quadros" na interface), prefixo de tabela `wbd`. Não "Boards": o módulo [Projects](../2026-12-06-projects-module/README.pt-BR.md), planejado, usa essa palavra para os quadros Kanban. |
| Desenho | **Canvas 2D, motor próprio.** Escolhido no lugar de SVG/HTML pelo espaço para crescer em quantidade de itens. Custos aceitos: saber o item sob o mouse, layout e edição de texto, telas de alta densidade e um segundo desenhador para exportar SVG, tudo nosso. |
| Modelo primeiro | O quadro é um documento JSON (§4). O motor lê e muda o modelo por comandos; o canvas só desenha. O exportador SVG, o conversor de código e o MCP trabalham sobre o mesmo modelo. |
| Rich text | Desde a primeira etapa de texto: negrito, itálico, sublinhado, tachado, código, link, cor e destaque em partes do texto, mais listas com marcador e numeradas. O formato inline reaproveita os trechos de texto do Notes (`{ text, marks }`, [blocos](../../modules/notes/pt-BR/blocks.md)), sem comentários. |
| Edição de texto | Durante a edição, um editor HTML fica exatamente sobre o item; ao sair, o canvas desenha o texto de novo com o nosso layout. Os dois precisam quebrar as linhas igual, para o texto não pular. |
| Código → quadro | **Sintaxe de fluxograma do Mermaid, com leitor próprio em C#**; a biblioteca do Mermaid não é usada. Os nossos extras entram pelo que o Mermaid já tem (`style`, `classDef`, `:::classe`, `A@{ shape: … }`, comentários `%%`), para o nosso código continuar sendo Mermaid válido. Cresce conforme a necessidade. |
| Layout automático | **MSAGL** (Microsoft Automatic Graph Layout, MIT) só calcula posições no código → quadro; o quadro continua nosso. |
| Onde roda o código → quadro | **No backend**, para o MCP usar sem navegador; o web chama o mesmo endpoint. |
| Salvar | Salva sozinho alguns segundos depois de uma mudança, o documento inteiro com número de versão (concorrência otimista). `ponytail:` salvar o documento inteiro; mandar só as mudanças se quadros grandes ficarem lentos para salvar. |

## 4. Modelo do quadro

```json
{
  "version": 1,
  "items": [
    { "id": "…", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 3,
      "style": { "fill": "yellow" },
      "text": [{ "type": "paragraph", "content": [{ "text": "Ideia", "marks": [{ "type": "bold" }] }] }] },
    { "id": "…", "type": "connector",
      "from": { "item": "…", "anchor": "right" }, "to": { "item": "…", "anchor": "auto" },
      "routing": "elbow", "label": [/* rich text */], "style": { "endArrow": "triangle" } }
  ]
}
```

- **Tipos de item**: `shape` (retângulo, arredondado, elipse, losango, triângulo e outros com o tempo),
  `sticky`, `text`, `connector`, `frame`, `image`, `pen`, `group`.
- Todo item tem id estável, posição, tamanho, rotação e ordem (`z`). Frames e grupos listam os filhos.
- Conectores apontam para itens (`from`/`to` com um ponto de ancoragem), não para coordenadas: mover uma
  forma arrasta os conectores junto, e o código consegue gerá-los.
- Cores são tokens ou nomes da paleta do Pandora, não hex, para os quadros seguirem o tema; hex
  personalizado é permitido.
- `version` é a versão do formato; uma mudança de formato vem com uma migração no front.

## 5. Motor (client-web)

Em `client-web/src/modules/whiteboards/engine`, TypeScript puro sem React:

| Parte | Faz |
|---|---|
| Modelo e comandos | Toda mudança é um comando (adicionar, mover, redimensionar, mudar estilo, editar texto, reordenar, agrupar…) com o inverso. Desfazer e refazer percorrem a pilha. |
| Viewport | Arrastar, zoom (no cursor), coordenadas tela ↔ quadro, telas de alta densidade. |
| Desenhador | Desenha só o que está na tela, item a item, depois a seleção e as alças. |
| Item sob o ponto | Qual item está sob um ponto, dentro de formas, perto de linhas e curvas, numa seleção em área, pelo índice espacial (§6). |
| Layout de texto | Quebra o rich text em linhas com a medição de texto do canvas; o mesmo código posiciona o editor HTML. |
| Rota dos conectores | Reto, curvo e em ângulo (ortogonal, desviando das duas formas das pontas). |
| Exportador SVG | Desenha o mesmo modelo em SVG. |

O React envolve o motor: barra de ferramentas, painel de estilo, lista de quadros, o editor de texto
sobreposto.

Modelo, comandos, layout de texto, item sob o ponto e rotas são cobertos com Vitest; o que o canvas
mostra é conferido no navegador.

## 6. Fluidez

O quadro nunca pode parecer travado. Estas metas fazem parte do "pronto" de toda etapa do motor (Q1–Q5).

### Metas

Medidas num quadro gerado com **5.000 itens** (formas, post-its com rich text, conectores), no Chrome na
máquina do usuário:

| Ação | Meta |
|---|---|
| Arrastar o quadro, zoom, arrastar um ou vários itens, redimensionar | 60 quadros por segundo (no máximo 16 ms por quadro), sem engasgo visível |
| Digitar num item | Cada tecla aparece na hora; o item se reorganiza no mesmo quadro |
| Abrir o quadro | Utilizável em menos de 1 s |
| Salvar sozinho, desfazer, refazer | Nunca congelam o quadro |

Uma etapa que não bate a meta não está pronta.

### Como

- **Desenhar só quando algo mudou**, no `requestAnimationFrame`, nunca em loop nem a cada evento do
  mouse.
- **Duas camadas de canvas**: a cena e, por cima, a camada de interação (seleção, alças, o item sendo
  arrastado, guias). Arrastar redesenha a camada de cima; a cena só é redesenhada quando muda.
- **Só o que está na tela** (culling), com **índice espacial** desde a Q1, para desenhar e para achar o
  item sob o mouse.
- **Nível de detalhe**: com zoom bem afastado, texto vira linhas e itens pequenos viram formas simples.
- **Layout de texto em cache**: as linhas de um item são calculadas quando o texto, a largura ou o
  estilo mudam, não a cada quadro.
- **Desenhos em cache**: itens caros de desenhar (rich text, traços de caneta) ficam guardados como
  imagem e só são redesenhados quando eles ou o nível de zoom mudam.
- **Salvar fora do caminho quente**: o documento é serializado quando o quadro está parado, e num Web
  Worker se medir lento.
- **Comandos guardam inversos pequenos**: desfazer guarda o que mudou, nunca uma cópia do quadro.

### Conferência

- Um gerador de quadros (5.000 itens, e um de estresse com 20.000) fica junto dos testes do motor.
- Ao fim de cada etapa do motor, as metas são medidas com o painel de desempenho do navegador e os
  números vão para o README do projeto.

## 7. Etapas

| Etapa | O quê | Pronta quando |
|---|---|---|
| Q1 | Módulo (backend: lista de quadros, documento do quadro, versão; web: lista e página do quadro). Motor: viewport, desenhador, formas e post-its com texto simples, selecionar (clique, área, vários), mover, redimensionar, girar, excluir, desfazer/refazer, salvar sozinho | Um quadro é criado, preenchido e reaberto como estava; desfazer/refazer em toda ação; testes do motor; metas da §6 batidas |
| Q2 | Rich text em todo item com texto: marcações, listas, editor sobreposto, atalhos | O texto edita e volta igual; sem pulo entre editar e desenhar; testes de layout; metas da §6 batidas |
| Q3 | Conectores: presos aos itens, reto/curvo/ângulo, pontas de seta, rótulos com rich text, rota refeita quando os itens se movem | Mover uma forma mantém os conectores certos; testes de rota; metas da §6 batidas |
| Q4 | Frames, grupos, ordem, alinhar e distribuir, guias de encaixe, copiar/colar (no quadro e entre quadros), duplicar, atalhos | Metas da §6 batidas |
| Q5 | Imagens (upload, colar, arrastar; guardadas como as mídias do Notes), caneta, minimapa | Metas da §6 batidas, com imagens e traços de caneta no quadro de teste |
| Q6 | Exportar PNG, SVG e PDF (quadro inteiro, um frame, a seleção); templates (alguns prontos e "salvar quadro como template") | Exportações batem com o quadro |
| Q7 | Código → quadro: leitor C# do subconjunto de fluxograma (nós, formatos, arestas, rótulos, direção, `style`/`classDef`, `@{ shape }`), layout MSAGL, endpoint que acrescenta o resultado a um quadro dentro de um frame; "Colar código" no web | Testes do leitor; um fluxograma colado no web vira itens editáveis |
| Q8 | Tools MCP (listar, ler, criar, renomear, arquivar quadros; ler itens como texto; adicionar post-it/texto/forma; editar texto; mover; excluir; **adicionar diagrama a partir de código**) e os conjuntos OData do módulo | Testes de integração de MCP e OData; o Claude Code desenha um diagrama num quadro em staging |
| Q9 | Docs estáveis | Docs do módulo (visão geral, arquitetura, modelo de dados, API, status) e o índice |

O primeiro quadro usável no dia a dia sai depois da Q1–Q3.

## 8. Backend

- Tabelas (a detalhar na Q1): `wbd001_board` (nome, arquivado, miniatura, datas), `wbd002_board_content`
  (o documento em `jsonb`, versão), e na Q5 os blobs de imagem como as mídias do Notes; na Q6 os
  templates.
- Permissões: `whiteboards.boards.read/create/update/delete`, e `whiteboards.templates.*` na Q6.
- Histórico de versões do quadro (como nas páginas do Notes) fica para depois; o número de versão do
  documento é só para concorrência.

## 9. Docs estáveis a atualizar (Q9)

- `docs/modules/whiteboards/` com README e arquivos de tópico em `en/` e `pt-BR/`, como todo módulo.
- O [índice da documentação](../../README.md); [servidor MCP](../../architecture/pt-BR/mcp-server.md)
  (as tools novas); a doc de OData se já existir.
- O README deste projeto e o [índice de projetos](../README.pt-BR.md).
