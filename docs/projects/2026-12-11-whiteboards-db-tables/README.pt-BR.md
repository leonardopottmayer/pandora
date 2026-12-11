# Quadros: tabelas de banco de dados

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** construído (2026-12-11), T1–T5 na `feat/whiteboards-rebuild`. Spec: [spec.pt-BR.md](spec.pt-BR.md).

Modelagem de banco num quadro: um item `dbtable` com uma linha por coluna (PK, FK, UK, NOT NULL, identity, default,
check, comentário), chaves únicas, checks e índices da tabela, e relacionamentos desenhados de coluna a coluna, com as
pontas de pé de galinha e a linha identificadora deduzidas das colunas. Cada quadro escolhe um dialeto (PostgreSQL,
MySQL, SQL Server, Oracle, SQLite) para a lista de tipos. Inspirado no que as ferramentas de modelagem oferecem,
desenhado do nosso jeito; nenhum SQL é gerado.

## Decisões (2026-12-11)

| # | Decisão | Escolha |
|---|---|---|
| D1 | Onde editar os detalhes | **Painel + canvas:** nome e tipo no quadro, o resto num painel lateral. |
| D2 | O que um relacionamento liga | **Coluna a coluna**, com pontas e estilo da linha deduzidos das colunas. |
| D3 | Desenhar um relacionamento | **Cria a FK** no filho a partir da PK do pai, ou usa a coluna onde soltar. |
| D4 | Tipos das colunas | **Um dialeto por quadro**, cujos tipos o campo de tipo sugere. |
| D5 | O template de banco (T5) | **Templates de pacote na galeria:** pacotes podem ter templates (`kind: template`, um documento inteiro como `data`); a galeria de novo quadro os lista ao lado dos do usuário, e `POST boards` aceita `packTemplate` (`er.database-model`). |

## Como ficou

- A barra da seleção adiciona uma coluna ou remove a última; marcas por coluna, mover e remover qualquer coluna ficam
  no painel (a spec punha as marcas na barra também).
- As colunas se movem com botões subir/descer, não arrastando. A cor do cabeçalho fica na barra da seleção.
- Trocar o dialeto do quadro não entra no desfazer.
- Tabelas nunca giram, para as referências se ancorarem na linha de uma coluna.

## Etapas

| Etapa | O quê |
|---|---|
| T1 | Backend: o tipo `dbtable`, `reference` nos conectores, `board.dialect`; testes; guia do MCP. |
| T2 | Canvas: a tabela desenhada e editada no quadro (nome, colunas, selos, adicionar/remover/mover linhas). |
| T3 | Painel: tabela, colunas, chaves, checks, índices e o dialeto do quadro. |
| T4 | Relacionamentos: âncoras por coluna, desenhar filho → pai cria a FK, pontas deduzidas, o painel da referência. |
| T5 | Um template de banco, os docs estáveis e a checagem no navegador. |
