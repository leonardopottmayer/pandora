# Onboarding de agentes no MCP: a tool de guia

[Projetos](../README.pt-BR.md) · [English](README.md)

> **Status:** pronto (começado e terminado em 2026-12-06).

## Objetivo

Um agente conectado ao servidor MCP trabalha com o Pandora só pelo servidor: o que ele precisa saber
além da descrição de cada tool vem do servidor, não da leitura do código do Pandora.

## Por quê

Escrever uma página completa do Notes pelo MCP (2026-12-06) exigiu ler `blocks.md` e `lib/blocks.ts`:
o parâmetro `content` só diz "um documento de blocos", e o servidor aceita qualquer prop, então uma
errada é salva e só aparece quebrada na tela. Registrar o rendimento de um CDB exigiu ler a doc de
investimentos para saber que é um valor reportado, não um movimento `income`.

## Decisões

- **Uma tool, não resources MCP nem skill de cliente.** Todo cliente chama tools; resources e skills
  dependem do cliente. Mesmo formato das tools `guide` de outros servidores: sem tópico lista os
  tópicos, com tópico devolve Markdown.
- **As instruções do servidor apontam para ela.** O `initialize` leva um parágrafo: o que é o Pandora,
  ids vindos das tools de listagem, qual tópico antes de cada trabalho.
- **Os tópicos moram no Host** (`Host/Mcp/Guide/*.md`, embutidos), ao lado do registro do MCP,
  escritos para um agente: a regra, depois o JSON. Mover um tópico para o módulo fica para quando um
  módulo quiser ser dono de um.
- **Sem permissão:** toda chave pode ler como as tools funcionam.
- **Três tópicos para começar**, pelo que de fato faltou: `overview`, `notes-blocks`,
  `finances-investments`.

## Etapas

| Etapa | Estado |
|---|---|
| Tool `pandora_guide`, tópicos, instruções do servidor, teste de integração, docs | pronta, branch `feat/mcp-guide` |

## Resultado

- Construído: `pandora_guide` (`Host/Mcp/GuideTools.cs`), os três tópicos, as instruções do servidor e
  um teste de que as instruções citam o guia, o índice lista os tópicos, um tópico é servido e um
  desconhecido vira erro de tool.
- Continuação no mesmo dia (branch `feat/notes-block-props`): criar e atualizar recusam uma prop que
  um tipo de bloco conhecido do Notes não aceita, ou um valor errado (`BlockProps`,
  [blocos §1](../../modules/notes/pt-BR/blocks.md)); o tópico `notes-blocks` diz isso.
- Para depois: uma tool de upload de mídia, a aparência da página (largura, capa) e mais tópicos
  conforme os agentes precisarem.
- Docs estáveis atualizadas: [Servidor MCP §5.4](../../architecture/pt-BR/mcp-server.md#54-o-guia).
