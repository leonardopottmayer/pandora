[← Projects](README.md) · [English](../en/overview.md)

# Visão geral

## Conceitos

| Conceito | O que é |
|---|---|
| **Projeto** | Uma chave (2 a 10 letras ou dígitos, começando com letra, única no Pandora), um nome, uma descrição e uma cópia própria de um processo. Pode ser arquivado. |
| **Processo** | Os níveis de backlog, tipos de item e estados que o projeto usa. Um projeto novo os copia de um template; mudar um projeto nunca muda outro. |
| **Template** | `basic` (Epic › Issue › Task; To Do, Doing, Done), `agile` (Epic › Feature › User Story / Bug › Task; New, Active, Resolved, Closed, Removed), `scrum` (Epic › Feature › Product Backlog Item / Bug › Task / Impediment). |
| **Nível de backlog** | portfolio, requirement ou task. Cada tipo pertence a um. |
| **Tipo de item** | Nome, cor, ícone e os tipos sob os quais pode ficar (`allowedParentTypeIds`). |
| **Estado** | Nome, cor e categoria: proposed, in-progress, resolved, completed ou removed. Cada tipo tem a sua lista; o primeiro é onde um item novo começa. |
| **Item de trabalho** | Numerado por projeto (`PAN-12`, número nunca reaproveitado). Título, descrição e critérios de aceite em rich text, prioridade 1–4, story points, trabalho original / restante / concluído, datas de início, prazo e meta, tags. |

## Regras

- **Chaves.** A chave do projeto nunca muda; a chave de um item é a do projeto mais o número. O número
  vem de um contador no projeto, pego na mesma transação do item.
- **Hierarquia.** O pai de um item é um item do mesmo projeto cujo tipo o tipo do item permite, e nunca
  o próprio item nem um descendente dele. Item com filhos não pode ser excluído.
- **Estado.** O estado tem de ser do tipo do item. Entrar num estado `completed` preenche `closedAt`;
  sair dele limpa.
- **Valores.** Título de 1 a 255 caracteres, prioridade 1–4, estimativas zero ou mais, tags de até 40
  caracteres (aparadas, duplicadas descartadas sem diferenciar maiúsculas).
- **Rich text** (descrição, critérios, comentários) é um documento de blocos do Notes
  (`{ "version": 1, "blocks": [...] }`), checado só no formato, até 1 MB. As tools MCP recebem e devolvem
  texto simples (`#` títulos, `-` marcadores, `1.` listas).
- **Concorrência.** Todo item tem `version`. Uma edição manda a versão com que foi carregada; se o item
  mudou nesse meio-tempo, a edição é recusada com 409 e nada é salvo.
- **Histórico.** Criar um item e toda edição que muda algo gravam uma revisão com os campos alterados,
  em texto legível (o nome do estado, a chave do pai). Adicionar ou excluir comentário e adicionar ou
  remover arquivo também gravam.
- **Comentários.** Só o autor edita um comentário; o autor ou um admin do projeto exclui. O comentário
  excluído continua na lista como "excluído", sem o conteúdo.
- **Anexos.** Qualquer arquivo de até 25 MB, no armazenamento compartilhado (`prj024_file_blob`).
  Excluir um item ou projeto apaga os arquivos depois do commit.

## Papéis

Quem cria o projeto é admin dele. Dentro do projeto o papel decide, além da permissão:

| Papel | Pode |
|---|---|
| reader | ler o projeto e os itens |
| member | também criar e editar itens, comentar e anexar arquivos |
| admin | também editar, arquivar e excluir o projeto, e excluir qualquer comentário |

Quem não é membro recebe 404 para o projeto e os itens, como se não existissem. A J1 ainda não tem tela
para adicionar membros (J7).

## Telas

- **Projetos** (`/projects`): os projetos de que o usuário participa, com a chave de arquivados; Novo
  projeto pede chave, nome, template e descrição.
- **Um projeto** (`/projects/:key`): os itens em árvore, filtrados por título ou chave e por tipo. A
  linha abre o drawer do item; o menu da linha adiciona filho ou exclui. `?item=PAN-12` abre esse item.
- **O drawer do item**: Detalhes (todos os campos, descrição e critérios no editor do Notes, Salvar),
  Discussão, Anexos, Vínculos (chega na J5) e Histórico.
