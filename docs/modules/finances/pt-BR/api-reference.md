# Referência de API

[← Voltar ao índice](README.md)

Base: **`/api/v{version}/finances`**. Todo endpoint é autenticado e escopado ao usuário do token. Um
recurso de outro usuário retorna **404** (não 403). Os controllers ficam em `Presentation/Controllers`.

---

## Contas — `/accounts`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/accounts` | Listar (filtrar arquivadas) |
| GET | `/accounts/{id}` | Detalhe |
| POST | `/accounts` | Criar (saldo inicial opcional) |
| PUT | `/accounts/{id}` | Atualizar |
| DELETE | `/accounts/{id}` | Excluir (só sem histórico) |
| POST | `/accounts/{id}/archive` · `/unarchive` | Arquivar / desarquivar |
| GET | `/accounts/{id}/balance` | Saldo postado + projetado |
| GET | `/accounts/{id}/transactions` | Extrato da conta |
| PUT | `/accounts/{id}/tags` | Substituir conjunto de tags |

## Cartões — `/cards`

| Método | Rota | Propósito |
|---|---|---|
| GET / POST | `/cards`, `/cards/{id}` (GET) | Listar / criar / detalhe |
| PUT / DELETE | `/cards/{id}` | Atualizar / excluir (só sem histórico) |
| POST | `/cards/{id}/archive` · `/unarchive` | Arquivar / desarquivar |
| GET | `/cards/{id}/statements` | Faturas |
| GET | `/cards/{id}/installment-plans` | Planos de parcelamento |
| GET | `/cards/{id}/available-limit` | Limite − faturas não pagas |
| PUT | `/cards/{id}/tags` | Substituir conjunto de tags |
| POST | `/cards/{id}/numbers` | Adicionar um número físico ou virtual |
| PUT / DELETE | `/cards/{id}/numbers/{numberId}` | Editar / remover (arquiva quando um lançamento usou) |

## Investimentos — `/asset-classes`, `/assets`, `/positions`, `/investments`

Ver [Investimentos](investments.md). Permissões `finances.investments.*`.

| Método | Rota | Objetivo |
|---|---|---|
| GET / POST | `/asset-classes` | Listar (sistema + próprias) / criar |
| PUT | `/asset-classes/{id}` | Renomear (só próprias) |
| POST | `/asset-classes/{id}/archive` · `/unarchive` | Só próprias |
| GET / POST | `/assets` | Listar (`search`, `classId`) / criar; `quoteSource` (`brapi`, `coingecko`, `ptax`, `none`) + `quoteSymbol`, omitido = padrão da classe |
| PUT | `/assets/{id}` | Editar (classe e moeda fixas) |
| POST | `/assets/{id}/archive` · `/unarchive` | Arquivado: sem posições novas |
| GET | `/positions` | Listar (`accountId`, `classId`, `includeClosed`) com valor atual |
| GET | `/positions/{id}` | Detalhe: posição, movimentos, valores informados |
| POST | `/positions` | Criar com o primeiro movimento (`opening` ou `buy`) |
| POST | `/positions/{id}/movements` | Adicionar um movimento (e o seu lançamento) |
| DELETE | `/positions/{id}/movements/latest` | Desfazer o último movimento; `false` = a posição deixou de existir |
| POST | `/positions/{id}/valuations` | Informar um valor numa data (mesma data substitui) |
| POST | `/positions/valuations` | Informar vários valores numa data |
| GET | `/investments/summary` | Totais por moeda, por classe, por conta; próximos vencimentos |
| POST | `/investments/refresh-quotes` | Busca cotações e CDI/Selic na hora e grava os valores gerados; uma vez a cada 15 minutos por usuário (MCP `finances_refresh_quotes`) |

## Faturas — `/statements`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/statements/{id}` | Detalhe + lançamentos |
| POST | `/statements/{id}/pay` | Pagar de uma conta |
| POST | `/statements/{id}/settle` | Write-off sem caixa (onboarding) |
| POST | `/statements/{id}/close` | Fechamento manual |
| POST | `/statements/{id}/reopen` | Reabrir para novas compras |
| PUT | `/statements/{id}/tags` | Substituir conjunto de tags |

## Lançamentos — `/transactions`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/transactions` | Listar (filtros ricos) |
| GET | `/transactions/{id}` | Detalhe |
| POST | `/transactions` | Criar (conta/cartão; `installments`) |
| POST | `/transactions/transfer` | Criar um par de transferência |
| PUT | `/transactions/{id}` | Editar campos cosméticos |
| POST | `/transactions/{id}/post` | Postar um lançamento agendado |
| POST | `/transactions/{id}/void` · `/unvoid` · `/reverse` | Cancelar / desfazer / estornar |
| POST | `/transactions/{id}/move-to-statement` | Mover um lançamento de cartão para outra fatura do cartão |
| POST | `/transactions/{id}/link-recurrence` | Tornar um lançamento existente a ocorrência de uma recorrência no período dele |
| PUT | `/transactions/{id}/tags` | Substituir conjunto de tags |
| GET / PUT | `/transactions/{id}/collections` | Ids das coleções do lançamento / substituir |

## Planos de parcelamento — `/installment-plans`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/installment-plans/{id}` | Detalhe do plano |

## Categorias

| Método | Rota | Propósito |
|---|---|---|
| GET | `/categories/system` | Árvore de categorias do sistema |
| GET / POST | `/categories` | Categorias do usuário: listar / criar |
| PUT | `/categories/{id}` | Atualizar |
| POST | `/categories/{id}/activate` · `/deactivate` | Ativar / desativar |

## Tags — `/tags`

| Método | Rota | Propósito |
|---|---|---|
| GET / POST | `/tags` | Listar / criar |
| PUT / DELETE | `/tags/{id}` | Atualizar / excluir |
| GET | `/tags/{id}/links` | Vínculos de uma tag |
| GET | `/tags/entities/{entityType}/{entityId}` | Ids das tags de uma entidade |
| POST | `/tags/{id}/links` | Adicionar vínculo |
| DELETE | `/tags/{id}/links/{entityType}/{entityId}` | Remover vínculo |

## Coleções — `/collections`

| Método | Rota | Propósito |
|---|---|---|
| GET / POST | `/collections` | Listar com totais / criar |
| GET / PUT / DELETE | `/collections/{id}` | Detalhe com totais / atualizar / excluir |
| POST | `/collections/{id}/transactions` | Incluir lançamentos em lote |
| POST | `/collections/{id}/transactions/remove` | Remover lançamentos em lote |

Ver [Coleções](collections.md).

## Recorrências — `/recurring-transactions`

| Método | Rota | Propósito |
|---|---|---|
| GET / POST | `/recurring-transactions`, `/{id}` (GET) | Listar / criar / detalhe |
| PUT / DELETE | `/recurring-transactions/{id}` | Atualizar / excluir |
| POST | `/recurring-transactions/{id}/pause` · `/resume` · `/generate` | Controle / geração sob demanda |

## Transações pendentes (inbox) — `/pending-transactions`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/pending-transactions` | Inbox (filtros) |
| PUT | `/pending-transactions/{id}` | Editar proposta; uma manual sem destino também aceita `accountId` ou `cardId` |
| POST | `/pending-transactions/{id}/approve` · `/reject` · `/link` | Decidir |
| POST | `/pending-transactions/approve-batch` | Aprovar em lote |
| POST | `/pending-transactions/bulk-update` | Mesmos campos em várias sugestões (tudo ou nada) |
| POST | `/pending-transactions/transfer` | Montar transferência de duas sugestões |

## Anexos — `/attachments`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/attachments?transactionId=` · `?pendingTransactionId=` · `?cardStatementId=` · `?queued=true` | Anexos de um dono, ou a fila, mais antigos primeiro |
| POST | `/attachments` | `multipart/form-data`: `file` (imagem, PDF ou documento `.xlsx`/`.ofx`/`.csv`/`.txt`, ≤ 25 MB), `kind`, e no máximo um de `transactionId` · `pendingTransactionId` · `cardStatementId` (nenhum põe na fila) |
| POST | `/attachments/from-library` | `{ libraryFileId, kind, transactionId? · pendingTransactionId? · cardStatementId? }`: anexa um arquivo que já está na biblioteca, sem cópia (nenhum dono põe na fila); 404 se o arquivo não é do usuário |
| POST | `/attachments/{id}/read` | Lê um recibo (imagem/PDF) da fila com a IA do usuário e cria uma despesa pendente que leva o arquivo ([Recibos lidos pela IA](recurrences-and-inbox.md#recibos-lidos-pela-ia)); 400 `ReceiptUnreadable` mantém na fila |
| POST | `/attachments/{id}/assign` | Atribui um anexo da fila: `{ transactionId }` · `{ pendingTransactionId }` · `{ cardStatementId }`; 409 se já tem dono |
| GET | `/attachments/{id}` | Os bytes do arquivo da biblioteca, inline, com o content type e o nome dele |
| DELETE | `/attachments/{id}` | Remove o anexo; o arquivo continua na biblioteca |

As listas de lançamentos e de transações pendentes trazem `attachmentCount`.

## Importação — `/imports`

| Método | Rota | Propósito |
|---|---|---|
| POST | `/imports` | Upload (multipart) |
| GET | `/imports` · `/imports/{id}` | Listar / status + contadores |
| GET | `/imports/{id}/rows` | Linhas (bruto + dedup) |
| POST | `/imports/{id}/abort` · `/retry` | Descartar / reprocessar |

## Layouts de importação — `/import-layouts`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/import-layouts` | Layouts de sistema |

## Gráficos — `/analytics`

Ver [Gráficos](charts.md). Permissões `finances.analytics.read` e `finances.analytics.update`. Só lançamentos
`posted` em uma moeda (`currency`, padrão BRL); gasto = `expense` − `refund`, receita = `income`. Todos
os de gasto aceitam `accountIds` e `cardIds`; `/spending`, `/spending/pace` e `/cash-flow` também `categoryIds` (uma categoria leva as filhas).

| Método | Rota | Objetivo |
|---|---|---|
| GET | `/analytics/spending?from=&to=&parentId=` | Gasto por categoria raiz; com `parentId`, pelas filhas dela |
| GET | `/analytics/spending/pace?month=` | Gasto acumulado dia a dia no mês e no anterior |
| GET | `/analytics/spending/monthly?categoryId=&until=&months=12` | Gasto de uma categoria por mês, com a média |
| GET | `/analytics/cash-flow?until=&months=12` | Receita e gasto por mês |
| GET | `/analytics/spending/tags?from=&to=` | Gasto por etiqueta; uma compra com duas etiquetas conta nas duas |
| GET | `/analytics/top-expenses?from=&to=&limit=10` | Os maiores gastos do período (`limit` de 1 a 50) |
| GET | `/analytics/balances?until=&months=12` | Saldo de cada conta no fim de cada mês |
| GET | `/analytics/statements?until=&months=12` | Total de cada fatura por mês de referência, com o status |
| GET | `/analytics/recurring?month=` | Quanto do mês está comprometido com recorrências e quanto já foi lançado |
| GET | `/analytics/kpis?month=&today=` | Patrimônio, gasto do mês e do anterior até o mesmo dia, receita, próxima fatura |
| GET | `/analytics/forecast?month=&today=` | Previsão do mês das contas: realizado até hoje, projetado até o fim e os itens que ainda vêm (agendados, recorrências, faturas) |
| GET | `/analytics/net-worth?until=&months=12` | Por fim de mês: saldo das contas e valor dos investimentos |
| GET | `/analytics/investments/flows?until=&months=12` | Por mês: aportes, resgates e proventos (líquidos) |
| GET | `/analytics/views` | Tipo escolhido e estado recolhido de cada card |
| PUT | `/analytics/views/{cardKey}` | Salva `view` e/ou `collapsed` (o que vier nulo fica como estava) |

## Preferências — `/preferences`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/preferences` | `{ readReceiptsWithAi }`; os padrões quando nunca salvas |
| PUT | `/preferences` | Salva (MCP `finances_get_preferences` / `finances_update_preferences`) |

## Orçamentos — `/budgets`

Ver [Orçamentos](budgets.md). Permissões `finances.budgets.read` e `finances.budgets.update`.

| Método | Rota | Descrição |
|---|---|---|
| GET | `/budgets?month=&today=&currency=BRL` | Orçamentos do mês: por categoria, orçado, gasto, ritmo esperado até hoje; e o total, que não conta duas vezes a filha cuja mãe tem orçamento |
| PUT | `/budgets/{categoryId}?currency=BRL` | Body `{ month, amount }`: o valor vale a partir do mês; `amount` nulo remove dali em diante |

## Auditoria — `/audit`

| Método | Rota | Propósito |
|---|---|---|
| GET | `/audit?entityType=&entityId=` | Timeline da entidade |
| GET | `/audit?correlationId=` | Tudo de uma operação |
