# Quadros: templates de oficina (W2)

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** concluído (2026-12-11).

A segunda onda da [paridade com o Miro](../2026-12-11-whiteboards-miro-parity/README.pt-BR.md): quadros prontos para
reuniões, oficinas, pesquisa, trabalho ágil e estratégia, feitos só com itens que o quadro já tem (molduras, post-its,
formas, texto, tabelas, conectores, árvores). Nenhum tipo de item novo e nenhuma mudança no formato do documento.

## Escopo

| Pacote (`key`) | Templates |
|---|---|
| Reuniões e retrospectivas (`meetings`) | Pauta, ata, carta do time, quebra-gelo, mural de elogios, start-stop-continue, 4Ls, rosa-botão-espinho, veleiro, estrela-do-mar, mad-sad-glad |
| Ideação (`ideation`) | Brainwriting 6-3-5, Crazy 8s, SCAMPER, diagrama de lótus, matriz how-now-wow, brainstorm reverso, diagrama de afinidade, mood board, mapa aranha, mapa de bolhas, mapa de círculo |
| Pesquisa e design (`research`) | Persona, mapa de empatia, jornada do cliente, blueprint de serviço, storyboard, fluxo do usuário, mapa do site, 5 porquês, árvore de problemas, plano de teste de usabilidade |
| Ágil (`agile`) | Kanban, planejamento de sprint, quadro de PI planning, daily, backlog do produto, mapa de histórias, roadmap, lean canvas, definição de pronto |
| Estratégia (`strategy`) | SWOT, business model canvas, OKRs, OGSM, matriz de Ansoff, impacto-esforço, matriz de Eisenhower, RACI, matriz de risco, mapa de stakeholders, matriz de decisão, análise de lacunas, árvore de KPIs, mapa estratégico, mapa perceptual, ciclo causal, ciclo OODA, árvore de falhas, 5S |

A galeria de novo quadro, agora com 84 templates do sistema, ganha busca (nome e pacote) e filtro por pacote.

## Decisões

- **D1.** Cinco pacotes novos só de templates, agrupados por área, em vez de um pacote grande: o filtro por pacote vira
  filtro por categoria, e um pacote pode ser concedido ou aposentado sozinho depois.
- **D2.** O conteúdo dos templates é em inglês, como os templates do sistema anteriores.
- **D3.** Análise de causa raiz vem como árvore de problemas; o diagrama de espinha de peixe já existe no `basic`.
- **D4.** Layouts de slide e telas de wireframe esperam os slides (W5) e o pacote de wireframe (W3).

## Resultado

- Backend: cinco arquivos de pacote em `SystemPacks/` (ids `…001a` a `…001e`), sincronizados na inicialização como os
  outros. O teste unitário que lê todo template do sistema cobre os 60 novos.
- Web: busca e filtro por pacote na galeria de novo quadro.
- Conferido no navegador: os pacotes sincronizam, a galeria mostra as 84 prévias, busca e filtro reduzem a lista, e um
  quadro criado de `meetings.sailboat` tem seus 11 itens. A prévia de cada template novo foi olhada uma vez.
