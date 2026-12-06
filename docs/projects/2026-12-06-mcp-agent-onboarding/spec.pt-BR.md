# Onboarding de agentes no MCP (P5): spec

[Resumo](README.pt-BR.md) · [English](spec.md)

## 1. Objetivo

Conectar um agente ao Pandora é um copiar e colar, e o agente sabe usar bem as tools desde o primeiro
pedido. P5 da trilha MCP, depois do [servidor MCP](../../architecture/pt-BR/mcp-server.md) (P4).

Hoje o agente conecta com um `claude mcp add` que só está escrito na doc do MCP (§9), com a URL e a
chave digitadas à mão, e aprende as 241 tools só pelas descrições: não sabe que uma compra parcelada é
uma transação, que uma página é feita de blocos nem o que é o período de uma meta.

## 2. Escopo

Dentro:

- Um **plugin do Claude Code** neste repositório, que também é o marketplace: a configuração do servidor
  MCP e a skill.
- Uma **skill `pandora`**: as regras que todos os módulos compartilham, mais uma referência por módulo
  com os conceitos e receitas.
- **Conectar agente** no web: o modal do segredo da chave mostra os comandos preenchidos; um botão na
  página de chaves mostra as mesmas instruções para uma chave que já existe.
- **Anexar arquivos**: o MCP não carrega arquivos, então a skill ensina o agente a enviá-los com `curl`
  para os endpoints de upload que o web já usa, que aceitam a mesma chave. Só com o plugin, que deixa a
  URL e a chave no ambiente do agente.

Fora:

- Uma tool de upload no MCP (por exemplo uma URL de upload temporária e de uso único): só se anexar
  fizer falta sem o plugin.
- OAuth, e com ele o Claude Desktop e o claude.ai, que não mandam header próprio (P6).
- Tools ou conteúdo de skill para Arquivos (M6 do MCP adiada).
- Qualquer mudança no servidor MCP ou nas tools.

## 3. Plugin

### Estrutura

```
.claude-plugin/
  marketplace.json          o repositório como marketplace com um plugin
plugins/pandora/
  .claude-plugin/plugin.json
  .mcp.json
  README.md                 instalação, as duas variáveis, como atualizar
  skills/pandora/
    SKILL.md
    references/
      agenda.md  finances.md  notes.md  goals.md
      communications.md  channels.md  integrations.md
```

### Configuração do servidor

O `.mcp.json` declara um servidor, `pandora`, do tipo `http`:

- URL `${PANDORA_URL}/api/mcp`.
- Header `X-Api-Key: ${PANDORA_API_KEY}`.

`PANDORA_URL` é a URL base da instância, sem `/api` e sem barra no fim (`https://pandora.example.com`,
`http://localhost:8731`). Nada específico de ambiente ou secreto é commitado.

Um segundo ambiente ao mesmo tempo (staging ao lado de prod) entra com `claude mcp add` com outro nome;
a skill funciona com qualquer um, porque cita as tools pelo nome curto.

### Instalação

```
/plugin marketplace add leonardopottmayer/pandora
/plugin install pandora@pandora
```

As duas variáveis precisam existir no ambiente de onde o Claude Code é aberto. Atualizar é `/plugin
marketplace update pandora`.

## 4. Skill

### SKILL.md

A descrição faz a skill disparar em qualquer pedido sobre os dados do usuário no Pandora (tarefas,
calendário, dinheiro, notas, metas, e-mail, canais, contas conectadas). O corpo é curto e traz o que
todos os módulos compartilham:

- O que é o Pandora e uma linha por módulo, com o prefixo das tools (`agenda_`, `finances_`, …).
- Ids são GUIDs encontrados com as tools `list_`/`get_` do módulo; nunca chutar um.
- Datas são `AAAA-MM-DD`, horários são ISO 8601 com offset, e o fuso do usuário vem do perfil dele.
- Valores de enum são kebab-case (`in-progress`, `at-least`); valor desconhecido é erro de tool.
- Uma chamada que falha volta como erro de tool com o código do caso de uso (`Goals.NotFound`); ler,
  corrigir a entrada, não repetir às cegas.
- Tools marcadas como destrutivas (excluir, enviar) são confirmadas com o usuário antes.
- A chave está em `PANDORA_API_KEY`: usar só como `$PANDORA_API_KEY` dentro de um comando, nunca
  imprimir.
- A chave pode não permitir todas as tools: uma tool que não aparece na lista não é permitida, não está
  quebrada.
- Qual referência ler para cada módulo, e lê-la antes da primeira escrita naquele módulo.

### references/<módulo>.md

Uma por módulo com tools, lida só quando a tarefa toca o módulo. Cada uma tem:

- **Conceitos**: as palavras do módulo e como se relacionam, do jeito que as tools expõem.
- **Receitas**: os pedidos comuns como uma sequência curta de chamadas.
- **Armadilhas**: o que um agente erra se ninguém avisar.

Conteúdo mínimo, a conferir contra as tools ao escrever:

| Módulo | Precisa cobrir |
|---|---|
| Agenda | Listas e tarefas; valores de status e prioridade; lembretes × eventos; eventos recorrentes e o escopo de edição/exclusão (`this`, `this-and-future`, `all`; o MCP usa `all` por padrão). |
| Finances | Contas, cartões e faturas; despesa, receita e transferência; parcelamento como uma compra; categorias e tags; recorrências e a caixa de entrada; investimentos; por que os valores são positivos com um tipo. Anexar um recibo: `curl -H "X-Api-Key: $PANDORA_API_KEY" -F file=@<caminho> -F kind=<tipo> -F transactionId=<id> "$PANDORA_URL/api/v1/finances/attachments"` (ou `pendingTransactionId`, `cardStatementId`, ou nenhum para ir para a fila); limite de 25 MB. |
| Notes | Espaços, pastas, páginas; conteúdo como texto (markdown) ou blocos; acrescentar × atualizar (atualizar sem conteúdo mantém os blocos); links e tags. Subir uma imagem: `curl` para `$PANDORA_URL/api/v1/notes/media` com `file` e `folderId` opcional, depois usar a mídia devolvida num bloco. |
| Goals | Tipos, formatos, regras e períodos; registros em qualquer dia passado; metas vindas do Finances são só leitura. |
| Communications | Contas e pastas; ler e buscar; rascunho × enviar (enviar é destrutivo e chega ao provedor); regras. |
| Channels | O que é um canal; preferências e horário de silêncio; `channels_send_test` envia de verdade. |
| Integrations | Só leitura: quais contas estão conectadas; conectar uma é feito no web. |

### Mantendo em dia

A skill faz parte do produto. Uma mudança numa tool do MCP (nova, renomeada, argumento novo, regra nova)
atualiza a referência do módulo no mesmo trabalho; [a doc do MCP](../../architecture/pt-BR/mcp-server.md)
passa a dizer isso.

## 5. Conectar agente no web

### No modal do segredo

O `ApiKeySecretModal` (mostrado depois de criar e de girar) mantém o que tem (aviso, segredo, copiar).
Quando o tipo da chave é `agent`, ganha três abas abaixo, cada trecho com botão de copiar e preenchido
com o segredo e a origem atual (`window.location.origin`; o `/api` é repassado pelo nginx em produção e
pelo Vite em desenvolvimento):

| Aba | Conteúdo |
|---|---|
| Plugin | Definir as duas variáveis: linhas `setx` (Windows) e `export` (Linux/macOS), com o aviso de que o terminal e o Claude Code precisam ser reabertos depois do `setx`. Depois os dois comandos `/plugin`. |
| Claude Code | `claude mcp add --transport http pandora <origem>/api/mcp --header "X-Api-Key: <segredo>"`, para quem não quer o plugin (sem skill). |
| Outros clientes | A URL e o header, e a entrada do `mcp.json` do Cursor. Uma linha dizendo que Claude Desktop e claude.ai precisam de OAuth, que vem depois. |

Chaves do tipo `integration` veem o modal como hoje.

### Na página de chaves

Um botão **Conectar agente** no cabeçalho da página abre as mesmas abas num modal, com `pdk_…` no lugar do
segredo e uma linha dizendo que o verdadeiro só aparece ao criar ou girar uma chave.

As abas são um componente só, usado pelos dois modais. Os textos passam pelo i18n (pt-BR e en).

## 6. Etapas

| Etapa | O quê | Pronta quando |
|---|---|---|
| S1 | Marketplace, manifesto do plugin, `.mcp.json`, README do plugin | Em staging, o Claude Code instala o plugin pelo repositório, conecta com as duas variáveis e lista as tools. Confirma que as variáveis são expandidas na URL e no header; se não forem, parar e rever a decisão. |
| S2 | `SKILL.md` e as sete referências | Em staging, pedidos reais saem certos sem corrigir o agente: uma compra parcelada no cartão, uma página com títulos e checklist, um registro de meta de ontem, mover uma tarefa para em andamento, anexar um PDF local a uma transação. |
| S3 | Abas do Conectar agente no modal do segredo e o botão da página | Testes de front das abas (agente × integração, trechos preenchidos, chave de exemplo na página); conferido no navegador. |
| S4 | Docs estáveis | Ver §8. |

## 7. Testes

- S1 e S2 são conferidas à mão em staging com o Claude Code; não há o que testar em unidade num
  manifesto ou numa skill. O resultado de cada pedido da S2 fica registrado no README do projeto.
- S3: testes de componente ao lado do `ApiKeysPage.test.tsx`; a conferência no navegador é reportada.
- O backend não é tocado; a suíte dele não precisa rodar.

## 8. Docs estáveis a atualizar

- [Servidor MCP](../../architecture/pt-BR/mcp-server.md) (en, pt-BR): o §9 aponta para o plugin e para as
  abas de conectar; a regra de que mudar uma tool atualiza a referência da skill; linha de status.
- [Chaves de API](../../modules/identity/pt-BR/api-keys.md) (en, pt-BR): as abas no modal do segredo e o
  botão Conectar agente.
- [Índice da documentação](../../README.md): a entrada do MCP cita o plugin.
- O README deste projeto: resultado e status; o [índice de projetos](../README.pt-BR.md).
