[← Projects](README.md) · [English](../en/overview.md)

# Visão geral

## Conceitos

| Conceito | O que é |
|---|---|
| **Projeto** | Uma chave (2 a 10 letras ou dígitos, começando com letra, única no Pandora), um nome, uma descrição e uma cópia própria de um processo. Pode ser arquivado. |
| **Processo** | Os níveis de backlog, tipos de item e estados que o projeto usa. Um projeto novo os copia de um template; mudar um projeto nunca muda outro. |
| **Template** | `basic` (Epic › Issue › Task; To Do, Doing, Done), `agile` (Epic › Feature › User Story / Bug › Task; New, Active, Resolved, Closed, Removed), `scrum` (Epic › Feature › Product Backlog Item / Bug › Task / Impediment). |
| **Nível de backlog** | portfolio, requirement ou task. Cada tipo pertence a um. |
| **Tipo de item** | Nome, cor, ícone, os tipos sob os quais pode ficar (`allowedParentTypeIds`), um modelo de descrição, os campos de sistema que o formulário esconde, os campos customizados e se itens novos podem usá-lo. |
| **Estado** | Nome, cor e categoria: proposed, in-progress, resolved, completed ou removed. Cada tipo tem a sua lista; o primeiro é onde um item novo começa. |
| **Transição** | Uma mudança permitida entre dois estados de um tipo, com motivos opcionais. Um tipo sem transições permite qualquer mudança. |
| **Campo customizado** | Definido uma vez por projeto (texto, texto longo, número, decimal, data, data e hora, sim/não, escolha única ou múltipla, URL, usuário) e colocado nos tipos, obrigatório ou não, com valor padrão. |
| **Board** | Uma visão kanban de um nível de backlog: árvore de colunas (grupos sobre folhas), raias e cartões. Cada nível tem um board padrão; dá para criar outros. |
| **Iteração** | Um nó da árvore de iterações (`2026 › T4 › Sprint 23`). Com data de início e fim é uma sprint: planejada, ativa, encerrada. |
| **Rank** | O lugar do item no backlog e nas colunas dos boards, uma string entre os vizinhos. |
| **Item de trabalho** | Numerado por projeto (`PAN-12`, número nunca reaproveitado). Título, descrição e critérios de aceite em rich text, prioridade 1–4, story points, trabalho original / restante / concluído, datas de início, prazo e meta, tags. |

## Regras

- **Chaves.** Um admin pode mudar a chave do projeto; a antiga vira um apelido que continua resolvendo
  (links, `OLD-12`, consultas) e fica reservada. A chave de um item é a do projeto mais o número. O número
  vem de um contador no projeto, pego na mesma transação do item.
- **Hierarquia.** O pai de um item é um item do mesmo projeto cujo tipo o tipo do item permite, e nunca
  o próprio item nem um descendente dele. Item com filhos não pode ser excluído.
- **Estado.** O estado tem de ser do tipo do item. Entrar num estado `completed` preenche `closedAt`;
  sair dele limpa.
- **Fluxo.** Com transições, o item só anda por elas; ficar no mesmo estado sempre pode e um item novo pode
  começar em qualquer estado. Quando a mudança tem motivos, o motivo do item é um deles (ou vazio); ele
  continua enquanto o estado não muda e vai para o histórico.
- **Edição do processo.** Cada categoria de proposed a completed que o tipo usa mantém pelo menos um estado.
  Remover um estado move os itens dele para outro estado do tipo, com histórico em cada um. Tipo com itens
  não sai (desative); nível com tipos não sai; só níveis de portfólio são criados, ordenados ou removidos.
- **Valores customizados.** Ficam no `custom` do item, por id de campo, num formato fixo por tipo (datas
  `yyyy-MM-dd`, opções por id, usuários por id e só membros). Um item novo começa com os padrões do tipo;
  campo obrigatório precisa de valor; valores de campos fora do tipo são recusados. Remover um campo remove os
  valores. O histórico mostra o valor como texto em `custom:{fieldId}`.
- **Valores.** Título de 1 a 255 caracteres, prioridade 1–4, estimativas zero ou mais, tags de até 40
  caracteres (aparadas, duplicadas descartadas sem diferenciar maiúsculas).
- **Rich text** (descrição, critérios, comentários) é um documento de blocos do Notes
  (`{ "version": 1, "blocks": [...] }`), checado só no formato, até 1 MB. As tools MCP recebem e devolvem
  texto simples (`#` títulos, `-` marcadores, `1.` listas).
- **Boards.** Cada folha mapeia um estado por tipo do nível do board; folhas podem dividir um estado. O cartão fica
  na folha onde foi solto enquanto ela ainda mapeia o estado dele; senão, na primeira que mapeia. Soltar um cartão
  numa folha de outro estado muda o estado do item pelo fluxo (com a versão do item); mover entre folhas do mesmo
  estado só registra a troca de coluna no histórico (`board:{boardId}`). Adicionar coluna embaixo de uma folha a
  vira grupo e passa os estados dela para a nova. Limites de WIP aparecem, nunca bloqueiam. Itens removidos não
  aparecem nos boards. O board e a raia padrão não podem ser excluídos.
- **Sprints.** Um item fica em no máximo uma iteração; uma encerrada não recebe itens novos. Dias úteis são os dias
  de semana da sprint menos as folgas da equipe; a capacidade de um membro é horas por dia vezes os dias úteis menos
  as folgas dele. Trabalho planejado é o trabalho restante dos itens abertos da sprint. Encerrar a sprint leva todo
  item não concluído nem removido para a iteração escolhida ou para o backlog, com histórico em cada um. O board de
  sprint é um por projeto e mostra os itens da sprint escolhida.
- **Consultas.** Uma árvore de consulta para a tela, a caixa de texto, a API, o MCP e os filtros e estilos dos
  boards; valores por nome (tipos, estados, iterações, áreas, releases), campos customizados por id. Avaliada em
  memória, até 1000 linhas. A edição em massa aplica as regras de um item a todos antes e não muda nada se um falhar.
- **Concorrência.** Todo item tem `version`. Uma edição manda a versão com que foi carregada; se o item
  mudou nesse meio-tempo, a edição é recusada com 409 e nada é salvo.
- **Histórico.** Criar um item e toda edição que muda algo gravam uma revisão com os campos alterados,
  em texto legível (o nome do estado, a chave do pai). Adicionar ou excluir comentário e adicionar ou
  remover arquivo também gravam.
- **Comentários.** Só o autor edita um comentário; o autor ou um admin do projeto exclui. O comentário
  excluído continua na lista como "excluído", sem o conteúdo.
- **Anexos.** Qualquer arquivo de até 25 MB, guardado na biblioteca de quem enviou (Files, pasta Projects),
  ou um que já está na biblioteca, anexado sem cópia. Remover um anexo, item ou projeto deixa o arquivo na
  biblioteca, que não o exclui enquanto algum item o mostra.

## Papéis

Quem cria o projeto é admin dele. Dentro do projeto o papel decide, além da permissão:

| Papel | Pode |
|---|---|
| reader | ler o projeto e os itens |
| member | também criar e editar itens, comentar e anexar arquivos |
| admin | também editar, arquivar e excluir o projeto, e excluir qualquer comentário |

Quem não é membro recebe 404 para o projeto e os itens, como se não existissem. Não há tela
para adicionar membros (membros saíram do plano).

## Telas

- **Projetos** (`/projects`): os projetos de que o usuário participa, com a chave de arquivados; Novo
  projeto pede chave, nome, template e descrição.
- **O menu do projeto**: o menu lateral do app lista, em Projetos, as seções do projeto atual agrupadas como no
  Finances — Visão geral; Trabalho (Itens, Quadro); Planejamento (Sprints, Linha do tempo, Versões); Análise (Buscas
  salvas, Relatórios, Painéis); Configuração (Configurações, só admins). Toda tela do projeto tem um seletor de projeto
  no cabeçalho (como o olhinho do Finances), com Todos os projetos. O projeto atual é compartilhado e fica guardado no
  navegador: escolher outro abre o mesmo tipo de tela nele, e o menu e as outras telas acompanham. Sem projeto ainda,
  Projetos é a lista simples.
- **Visão geral** (`/projects/:key`): um guia "como o trabalho anda aqui" que o usuário pode esconder, contagens de
  itens em aberto, em andamento e concluídos, o progresso e os dias restantes da sprint ativa, o que precisa de
  atenção (atrasado, ou em andamento sem mudança há 14 dias), os itens abertos comigo e o que mudou por último.
- **Itens** (`/projects/:key/items` e `/projects/:key/backlog/:levelId`): uma tela com duas leituras dos itens —
  Árvore (filtrada por título ou chave e por tipo; o menu da linha adiciona filho ou exclui) e Por prioridade (os
  itens de um nível pelo rank, arrastar para reordenar, criação rápida, "Mover para sprint", edição em massa, mostrar
  concluídos).
- **Um item** (`/projects/:key/items/:itemKey`): página própria. O conteúdo à esquerda (título, descrição, "Quando
  está pronto" no editor do Notes, os itens dentro dele, depois Comentários, Histórico, Vínculos e Arquivos); os
  campos à direita em grupos — Situação (tipo, os estados que o fluxo permite, motivo, prioridade), Planejamento (pai,
  iteração, versão, área), Esforço (story points; horas atrás de "Mostrar horas"), Datas e etiquetas, Campos extras —
  e Salvar.
- **Quadro** (`/projects/:key/boards/:boardId`): o seletor de boards agrupado por nível, o board com cabeçalhos de
  coluna aninhados, o WIP como "2 de no máx. 3", a definição de pronto de cada coluna embaixo do nome, raias
  recolhíveis e cartões; arrastar e soltar ou o menu "Mover para" de cada cartão. Admins têm Personalizar colunas
  (Geral, Colunas, Raias) e Novo quadro.
- **Sprints** (`/projects/:key/sprints/:iterationId`): as sprints num lugar só — o seletor de sprint, Nova sprint,
  Gerenciar sprints (a árvore de iterações num drawer), Iniciar / Encerrar e as abas Na sprint (planejado contra
  capacidade), Fila de trabalho (os itens de requisito fora de sprint, com "Mover para sprint"), Quadro e Capacidade.
- **Linha do tempo** (`/projects/:key/roadmap`): os itens de um nível como barras pelas datas de início e alvo (um
  ponto quando só há uma data), meses ou trimestres, as datas das versões, hoje, setas de dependência e os itens sem
  datas; uma barra abre o item.
- **Versões** (`/projects/:key/releases`): as versões com nome, data prevista, estado e descrição.
- **Buscas salvas** (`/projects/:key/queries`): consultas salvas, o construtor de filtro e a caixa de texto,
  resultados com agrupamento, CSV e edição em massa.
- **Relatórios** (`/projects/:key/reports`): um relatório por vez (burndown, burnup, velocidade, fluxo cumulativo,
  lead e cycle time, tendência de bugs, gráfico, contagem ou lista de uma consulta salva), as configurações na URL,
  CSV dos números e "Adicionar ao dashboard".
- **Painéis** (`/projects/:key/dashboards/:dashboardId`): os meus e os compartilhados; o dono edita nome,
  compartilhamento e widgets numa grade de 12 colunas (move e redimensiona com botões; uma coluna no celular);
  duplicar, excluir.
- **Configurações** (`/projects/:key/settings`, só admins): um cartão por parte, cada um dizendo o que é com um
  exemplo — Projeto (nome, chave, descrição), Tipos de item, Campos extras, Hierarquia (os níveis), Áreas, Quadro (um
  atalho para Personalizar colunas) — e uma caixa separada para Arquivar ou excluir. Um cartão abre
  `settings/:section`: `types` (um drawer por tipo com Geral, Estados, Transições e Campos), `fields`, `levels` ou
  `areas`.
