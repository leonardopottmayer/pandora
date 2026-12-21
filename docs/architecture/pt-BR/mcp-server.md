[← Voltar ao índice](../../README.md) · Relacionados: [Chaves de API](../../modules/identity/pt-BR/api-keys.md), [Documentação da API](api-docs.md), [Como o Pandora está ligado ao Tars](tars-wiring.md)

# Servidor MCP

> **Status:** construído (2026-12-06): 335 tools em Agenda, Finanças, Notas, Metas, Projects, Comunicações,
> Canais e Integrações (só leitura); o Projects entrou com a J1 e cresceu da J2 à J6 (94 tools, [a API dele](../../modules/projects/pt-BR/api-reference.md#tools-mcp)); o Whiteboards entrou na reconstrução (2026-12-11, 22 tools: quadros, histórico, foto, templates, pacotes e edição de itens no formato do documento); Arquivos adiado (§8). Ainda não conferido em staging. Projeto P4 da trilha do MCP: depois das
> [Chaves de API](../../modules/identity/pt-BR/api-keys.md) (P1) e da [Documentação da API](api-docs.md)
> (P2), antes das skills, do plugin e da tela "Conectar agente" (P5) e do OAuth (P6).

## 1. Objetivo

Um agente de IA (Claude Code, Claude Desktop, Cursor) se conecta ao Pandora com uma chave de API e
trabalha com os dados do usuário por tools: lista as tarefas, registra uma despesa, edita uma página,
lança um registro de meta. O agente faz o que a chave permite, e nada além.

Fora da P4:

- OAuth (P6): a P4 só aceita `X-Api-Key`.
- A tela "Conectar agente" com snippets para copiar, as skills e o plugin (P5). A P4 documenta o
  comando de conexão só neste arquivo (§9).
- Resources e prompts: a P4 serve só tools.

## 2. O que existe hoje

- O módulo Assistente tem 32 tools em Agenda, Finanças, Notas e Metas (`IAssistantTool`). Elas recebem
  nomes (a lista "mercado", a tarefa "viagem"), resolvem para ids e respondem com uma frase localizada
  para um chat. Um agente precisa de ids e de dados.
- Todo comando declara sua permissão com `[RequiresPermission]` (302 arquivos) e o portão de
  autorização a confere, tanto para sessão quanto para chave.
- Os módulos declaram 83 permissões de escrita (create, update, delete) e 48 de leitura.
- As chaves de API (P1) autenticam com `X-Api-Key`, carregam permissões efetivas (dono ∩ chave) e
  gravam uma linha no log de uso por requisição, com uma coluna *operação* que o spec da P1 já reserva
  para `mcp <tool>`.

## 3. Decisões

| # | Decisão | Escolha |
|---|---|---|
| 1 | Quais módulos | **Os dados do usuário:** Agenda, Finanças, Notas, Metas, Comunicações, Arquivos, Canais e Integrações (só leitura). Arquivos foi adiado depois (§8). Fora: Admin, Identity (a segurança da conta já recusa chaves) e Assistente. |
| 2 | Como uma tool é definida | **Os atributos do SDK oficial:** uma classe por recurso na Presentation do módulo, métodos `[McpServerTool]` que enviam o comando ou a query do módulo e devolvem o DTO. As tools compartilham os casos de uso com o Assistente, não as definições. |
| 3 | O que o `tools/list` mostra | **Só o que a chave pode usar:** filtrado pelas permissões efetivas da chave e pelas flags. |
| 4 | Tools que alteram ou apagam dados | **Anotações MCP** (`readOnly`, `destructive`, `idempotent`); o cliente decide quando perguntar ao usuário. Sem argumento `confirm` extra. |
| — | O que vai para o Tars | **O mapeamento de erro e o filtro de permissão** (etapa T1, pacote novo `Pottmayer.Tars.Ai.Mcp`): o Tars é dono do `Result`/`Error` e das permissões, então os traduz para MCP para qualquer app. O resto é do Pandora. |
| — | Combinado no início da trilha | Um teste de cobertura falha quando uma permissão de escrita de um módulo do escopo não tem tool (§7). |

## 4. O endpoint

| | |
|---|---|
| Rota | `/api/mcp` (sob `/api/`, que o nginx e o Vite já encaminham) |
| Transporte | Streamable HTTP, **sem estado**: cada requisição é independente, nenhuma sessão MCP fica no servidor |
| Pacotes | `ModelContextProtocol.AspNetCore` e `Pottmayer.Tars.Ai.Mcp` no Host; as Presentations dos módulos referenciam `Pottmayer.Tars.Ai.Mcp` (que traz o `ModelContextProtocol` e seus atributos) |
| Autenticação | Só chave de API (`X-Api-Key`, esquema `ApiKey`). Requisição sem chave válida recebe 401 |
| Limite de requisições | A política própria `mcp`, 600 requisições por minuto por chave (`Pandora:RateLimiting:Policies:mcp`) |
| Log de uso | Uma linha por requisição. A *operação* é `mcp <tool>` no `tools/call` e `mcp <método>` no resto (`mcp tools/list`, `mcp initialize`) |

Sem estado significa uma requisição HTTP por mensagem JSON-RPC, então o nome da tool é conhecido dentro
da requisição: o handler do MCP o guarda no `HttpContext` e o `ApiKeyUsageMiddleware` o lê ao gravar a
linha, no lugar do template da rota.

O servidor se apresenta com o nome `pandora` e a versão do backend.

## 5. Tools

### 5.1 Formato

```csharp
[McpServerToolType]
public sealed class TaskTools(ISender sender, ICurrentUser user)
{
    [McpServerTool(Name = "agenda_create_task", Destructive = false), Description("Creates a task in a list.")]
    [RequiresPermission(AgendaPermissions.Tasks.Create)]
    public async Task<TaskDto> CreateAsync(Guid listId, string title, ..., CancellationToken ct) =>
        (await sender.Send(new CreateTaskCommand(new CreateTaskInput(user.Id, listId, title, ...)), ct)).Unwrap();
}
```

- **Uma classe por recurso**, em `Presentation/Mcp/`, como um controller. O módulo registra seu
  assembly uma vez; o Host soma as tools de todos os módulos.
- **Nome:** `<módulo>_<verbo>_<recurso>`, snake case, no máximo 64 caracteres: `agenda_create_task`,
  `finances_list_transactions`, `notes_update_page`.
- **Descrição:** uma ou duas frases em inglês: o que a tool faz e quando usá-la no lugar de uma vizinha.
  Parâmetros ganham `[Description]` quando o nome não basta (formatos, unidades, o que `null` significa).
- **Argumentos são ids.** O agente acha os ids pelas tools de leitura; não há busca por nome como no
  Assistente. Datas em ISO-8601; dinheiro mantém a representação do DTO.
- **Resultado:** o DTO do caso de uso, serializado pelo SDK como conteúdo estruturado mais o JSON em
  texto. Um `TimeOnly` sai como `08:00:00`; o filtro do `tools/list` tira o `"format": "time"` dos
  esquemas, porque o JSON Schema lê esse formato como hora com fuso e o Claude Code recusaria o resultado.
- **Erros:** o `Unwrap()` (Tars) devolve o valor de um `Result` com sucesso e transforma uma
  falha em erro de tool (`isError: true`) cujo texto é o código e a
  mensagem do erro do Tars (`Agenda.TaskNotFound: …`). Permissão recusada também é erro de tool, não um
  HTTP 403.

### 5.2 Quais tools

- **Escrita:** uma tool por ação do usuário que a API REST oferece nos módulos do escopo. Toda
  permissão de escrita fica coberta (§7).
- **Leitura:** uma tool `list` por recurso do qual o agente precisa de ids, e uma `get` quando a lista
  não traz o detalhe (os blocos de uma página, as divisões de uma transação). As listas aceitam os
  mesmos filtros e a mesma paginação do endpoint REST.
- Integrações: só leitura (quais contas estão conectadas). Conectar uma conta é um fluxo OAuth no
  navegador e fica lá.
- Arquivos: adiado (§8). Quando vier, o catálogo do usuário; as chamadas do agente desktop (envio de
  varreduras) ficam na API REST de dispositivo.

### 5.3 Anotações

| Tipo | Anotações |
|---|---|
| Leitura (`list`, `get`) | `readOnly` |
| Criar | nenhuma (nem só leitura, nem destrutiva) |
| Alterar, arquivar, mover | `idempotent` quando enviar duas vezes deixa o mesmo estado |
| Excluir, revogar, esvaziar lixeira | `destructive`, mais `idempotent` |

As tools são `openWorld: false` (só dados do Pandora), menos as que falam com um provedor de fora:
as de sincronização com o Google na Agenda, as de caixa de e-mail em Comunicações que falam com o
provedor (inclusive enviar) e `channels_send_test`.

### 5.4 O guia

A descrição de uma tool cabe em uma ou duas frases, e o schema só diz que um parâmetro é texto ou
objeto. O que o agente não aprende por eles (as convenções comuns, o documento de blocos de uma página
do Notes, quais movimentos de investimento mexem no caixa) está na tool **`pandora_guide`**, para que o
agente trabalhe sem ler o código do Pandora
([projeto](../../projects/2026-12-06-mcp-agent-onboarding/README.pt-BR.md)):

- `pandora_guide()` lista os tópicos; `pandora_guide("<tópico>")` devolve um, em Markdown. Um tópico
  desconhecido é erro de tool que lista os válidos.
- Tópicos: `overview`, `notes-blocks`, `finances-investments`, `whiteboards`. Cada um é um arquivo em
  `Host/Mcp/Guide/<tópico>.md`, embutido no Host, e nomeado em `GuideTools.Topics` com seu resumo.
- Não pede permissão: toda chave a vê.
- As **instruções** do servidor (enviadas no `initialize`, que todo cliente lê) dizem em um parágrafo
  o que é o Pandora, que as tools recebem ids e qual tópico ler antes de cada trabalho.

Um tópico novo é um arquivo Markdown mais uma linha em `GuideTools.Topics`. Escreva para um agente: a
regra, depois o JSON que ele envia; nada que a descrição de uma tool já diga.

## 6. Permissões

- Cada método de tool declara as permissões que seus casos de uso exigem com `[RequiresPermission]` (o
  mesmo atributo dos comandos); uma tool que lê uma lista antes de escrever declara as duas.
- O `tools/list` mantém uma tool só quando as permissões efetivas da chave têm todas elas e as features
  estão ligadas. O `AddTarsMcpPermissions()` do Tars registra os filtros do SDK que fazem isso, lendo o
  mesmo `IPermissionChecker` do portão.
- O `tools/call` de uma tool que a chave não pode usar responde como se a tool não existisse. O comando
  confere a permissão de novo quando roda, então o filtro é uma conveniência, nunca a única barreira.

## 7. Teste de cobertura

Um teste de integração lista toda permissão de escrita (create, update, delete e as ações de escrita
próprias de cada módulo) declarada pelos módulos do escopo e falha para qualquer uma que nenhuma tool
MCP declare.

- **Exclusões** são um dicionário no teste, permissão → motivo (por exemplo, o fluxo de conexão das
  Integrações: "OAuth no navegador"). Acrescentar uma é uma escolha revisada.
- **Módulos pendentes:** enquanto a P4 é construída, um módulo ainda não alcançado fica na lista de
  pendentes. A lista termina vazia ao fim da P4.

O teste também confere que os nomes das tools são únicos, seguem `^[a-z]+_[a-z_]+$` e têm no máximo 64
caracteres, e que toda tool tem descrição.

## 8. Etapas

Branch `feat/mcp-server`; este spec é o primeiro commit; um commit por etapa.

| Etapa | O quê |
|---|---|
| T1 | Tars: pacote novo `Pottmayer.Tars.Ai.Mcp` com `Unwrap()` e `AddTarsMcpPermissions()` (filtros de lista e de chamada), testes e docs; lançado (0.10.0) antes da M1. |
| M1 | Infra: pacote, `/api/mcp`, autenticação só por chave, filtro da lista, operação no log de uso, teste de cobertura (todos os outros módulos pendentes) e **Metas** como módulo piloto. Testes de integração com o cliente do SDK: uma chave `listed` só vê suas tools, uma chamada cria dados, um erro volta como erro de tool, sem chave dá 401. |
| M2 | Agenda |
| M3 | Finanças |
| M4 | Notas |
| M5 | Comunicações |
| M6 | Arquivos: só a **biblioteca** (`files_*`, spec 2026-12-15-library, L1). O catálogo é configurado pelo Pandora Desktop, então as permissões de escrita dele são exceções no teste de cobertura. |
| M7 | Canais |
| M8 | Integrações (leitura) |
| M9 | Docs: status aqui, índice, tars-wiring e o spec das chaves de API apontando para cá |

Verificado no fim: a suíte completa do backend e, no staging, o Claude Code conectado com uma chave
criando e listando dados reais.

## 9. Conectando um agente

Claude Code:

```
claude mcp add --transport http pandora https://<host>/api/mcp --header "X-Api-Key: pdk_…"
```

Qualquer cliente que fale Streamable HTTP usa a mesma URL e o mesmo cabeçalho. A P5 coloca esses
snippets na tela "Conectar agente".

## 10. Fora da P4

- Tools de Admin, Identity e Assistente.
- Tools do catálogo de Arquivos (busca, revisão), se um dia fizerem falta fora do desktop.
- Resources MCP (páginas como documentos) e prompts.
- Sessões com estado, notificações do servidor para o cliente e progresso.
- Uma visão de uso por tool: o log de uso da chave já mostra `mcp <tool>`.
