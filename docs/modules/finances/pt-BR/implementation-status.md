# Status de implementação

[← Voltar ao índice](README.md)

Um retrato do que está construído no código versus o que está projetado mas ainda não implementado.
Use para distinguir "documentado porque existe" de "documentado como plano".

---

## Implementado

| Área | Notas |
|---|---|
| **Scaffold do módulo + auditoria** | Todos os projetos por camada, schema `finances`, trilha de auditoria `fin016` ligada a toda mutação. |
| **Categorias** | Categorias do sistema (seed, árvore de 2 níveis) + CRUD de categorias do usuário (`fin002`, `fin003`). |
| **Contas** | CRUD, tipos, moeda imutável, arquivar/desarquivar, saldo inicial (`fin001`). |
| **Ledger** | Lançamentos, 11 kinds incl. `statement-writeoff`, sinais, máquina de status, saldo derivado, transferências (`fin008`). |
| **Cartões e faturas** | CRUD de cartão, ciclo da fatura, resolver, pagar, **quitar (write-off)**, fechar, **reabrir**, **mover lançamento para outra fatura**, limite disponível (`fin006`, `fin007`). |
| **Parcelamento** | Só planos manuais, divisão de centavos, cancelar parcela/plano (`fin009`). Planos inferidos de importação + projeções **não** estão implementados — ver abaixo. |
| **Tags** | CRUD de tags + vínculos polimórficos (`fin004`, `fin005`). |
| **Coleções** | Caixinhas de lançamentos com totais por moeda e gasto por categoria; inclusão em lote pela lista de transações (`fin030`, `fin031`). Ver [Coleções](collections.md). |
| **Anexos** | Imagens/PDFs num lançamento, numa sugestão ou numa fatura, com tipo (boleto, comprovante, nota fiscal, outro); os arquivos da sugestão vão para o lançamento na aprovação. Arquivos mandados ao bot do assistente no Telegram (com legenda "comprovante", "boleto", "financeiro"…) esperam numa fila no inbox até serem atribuídos (`fin017`, `fin018`). |
| **Recibos lidos pela IA** | Foto/PDF de recibo na fila vira despesa pendente lida pela IA do usuário: sob demanda, ou automático com a configuração de Finanças ligada (`fin029`, desligada por padrão). Cartão escolhido pelos quatro últimos dígitos, possíveis duplicatas avisadas; ver [Recibos lidos pela IA](recurrences-and-inbox.md#recibos-lidos-pela-ia). |
| **Recorrências e inbox** | Templates de recorrência + motor de regras, inbox de staging, aprovar/rejeitar/vincular/transferir-do-pendente, job de geração (`fin010`, `fin011`). |
| **Importação** | OFX **e** CSV, seed de layouts de banco + auto-detecção, dedup/conciliação de três níveis, extração do marcador de parcela para `parsed_payload`/`ImportRow` (número/count apenas — sem casamento de plano), data de corte, retry (`fin012`–`fin014`). |
| **Reversibilidade** | Cancelar, desfazer, estornar (todos os casos), proteções de exclusão em conta/cartão. |
| **Leituras de auditoria** | Timeline `/audit` por entidade ou correlation id. Lista responsiva com descrições traduzidas, drawer de leitura, opções carregadas por tipo e resultado completo buscado em lotes. Veja [Tela de auditoria](audit-and-provenance.md#tela-de-auditoria). |
| **Investimentos (parte 1: núcleo da carteira)** | Classes de ativo (semeadas + próprias), ativos, posições por conta (por unidade, ou uma por aplicação de renda fixa), movimentos com o seu lançamento e desfazer, valores informados (um ou vários de uma vez), valor atual derivado do último valor e dos movimentos posteriores, `/investments/summary`; página Investimentos, drawer e formulários da posição, posições na página da conta (`fin020`–`fin025`). Ver [Investimentos](investments.md); as partes 2–6 estão no [Plano de produto](product-plan.md). |
| **Investimentos (parte 2: cotações, Q1–Q3)** | Preços de mercado comuns a todos (`fin026`), cotação por ativo com padrão da classe (`fin021.quote_source/quote_symbol`), brapi (B3), CoinGecko (cripto) e PTAX (moedas), curva de CDI/Selic/pré a partir do último valor informado (bruto), job diário às 19h e botão "Atualizar cotações" (15 minutos por usuário); origem do valor nas telas. Valor informado vence na mesma data. IPCA+ (Q4) não construído. Ver [Cotações](quotes.md). |
| **Gráficos (G1–G4)** | Somas do ledger em `/analytics` (gasto por categoria com as filhas somando na mãe, receita × gasto por mês, ritmo do mês contra o anterior, evolução de uma categoria), tipo de gráfico salvo por card (`fin027`); faixa recolhível de cards em Transações que segue os filtros da página, com seletor por card. **G2:** tela Visão geral com os KPIs (patrimônio, gasto do mês, taxa de poupança, próxima fatura) e os cards; maiores gastos, gasto por etiqueta, saldo das contas, faturas por mês e recorrentes do mês, cada um também na tela dele. **G3:** alocação (por classe, instituição ou indexador), patrimônio mês a mês (contas + investimentos), aportes × resgates, proventos e vencimentos, na tela Investimentos e na Visão geral. **G4:** previsão do mês (realizado + projetado até o fim do mês, com o que está agendado, as recorrências que faltam e as faturas) e o KPI "Saldo previsto", na Visão geral e em Contas. Ver [Gráficos](charts.md). |
| **Orçamentos** | Orçamento mensal por categoria de despesa, com vigência (`fin028`): tela Orçamentos, card "Orçamento do mês" na Visão geral e o orçado na dica do card de gastos por categoria. Ver [Orçamentos](budgets.md). |
| **Calculadora** | Simulador de investimentos no front (juros compostos, aportes, IR por lote, come-cotas, meta, retirada, até 3 cenários), partindo do digitado ou da carteira. Ver [Calculadora](calculator.md). |
| **Modo privacidade** | Botão de olho no cabeçalho das telas com valores: troca todo valor em dinheiro por `R$ ••••`, inclusive nos gráficos; lembrado neste navegador. Ver [Gráficos](charts.md#ideias-futuras). |
| **Frontend** | Módulo React (`client-web/src/modules/finances`) cobrindo contas, cartões, faturas, lançamentos, transferências, categorias, tags, recorrências, inbox, importações, auditoria. |
| **Lista e formulário de cartões** | Redesenhados conforme os padrões de tela: linhas compactas e responsivas, menus identificados, confirmação de arquivamento/exclusão, tabela com rolagem e cabeçalho fixo no desktop e modal com campos em pares e opcionais recolhidos. Ver [Tela de cartões](cards-and-statements.md#tela-de-cartões). |
| **Detalhe do cartão** | Cabeçalho com edição, indicadores de limites, abas responsivas de faturas/parcelamentos com filtros e ordenação independentes preservados, filtros secundários de valores sobre a tabela, contagens e rolagem interna. Linhas de fatura abrem o detalhe existente. Ver [Tela de detalhe](cards-and-statements.md#tela-de-detalhe-do-cartão). |

O detalhe da fatura usa cabeçalho e indicadores compartilhados, filtros controlados com painel secundário, tabela responsiva com rolagem e anexos sob demanda. Veja [Detalhe da fatura](cards-and-statements.md#tela-de-detalhe-da-fatura).

Os formulários de transferência e pagamento de fatura agrupam obrigatórios, recolhem opcionais e têm rolagem interna. A confirmação de transferência pela inbox associa rótulos aos campos e exibe datas locais com envio ISO.

### Adições além do design original

O detalhe da importação usa lista responsiva com prévia do parser, filtros por linha, drawer de
leitura e ações de conciliação preservadas. A conclusão recarrega as linhas finais. Veja
[Tela de detalhe da importação](imports.md#tela-de-detalhe-da-importação).

A tela de importações tem histórico compacto com filtros de nome/situação, destino e contadores,
aborto confirmado e formulário separado para envio. O histórico é carregado por completo e atualiza
enquanto há arquivos ativos. Veja [Tela de importações](imports.md#tela-de-importações).

A tela de etiquetas usa lista compacta com busca, menus por linha, exclusão confirmada, amostras
de cor legíveis nos temas e formulário com prévia e opção de limpar a cor. Veja [Tela de etiquetas](categories-and-tags.md#tela-de-etiquetas).

A tela de categorias segue os padrões compartilhados, com abas pessoais/sistema, busca e filtro
de natureza independentes, linhas hierárquicas, menus por linha, formulário responsivo e rolagem
interna no desktop. Veja [Tela de categorias](categories-and-tags.md#tela-de-categorias).

A implementação evoluiu além da primeira proposta de design. Adições notáveis:

- **Kind `statement-writeoff`** + `SettleStatement` — quitação sem caixa de faturas pré-Pandora no
  onboarding.
- **`ReopenStatement`** — reabrir uma fatura fechada para novas compras.
- **`MoveTransactionToStatement`** — mover um lançamento de cartão para outra fatura do mesmo cartão
  (compra lançada atrasada, parcela que caiu pela data da compra).
- **Data de corte de importação** — pular linhas antes de uma data para não inundar o inbox no go-live.
- **Retry de importação** + armazenamento dos bytes brutos para reprocessar.
- **Auto-detecção de layout** (`ILayoutDetector`) para arquivos enviados.
- **Importação CSV** com layouts por banco (originalmente uma fase posterior).
- **Transferência do pendente** e **vincular a existente** no inbox.
- **Flag `auto_generate`** nas recorrências (opt-out da geração automática).
- `import_file.file_hash` é **informativo, não único** — reimportação deliberada é permitida.

O catálogo de layouts tem busca por nome/banco/código, filtros de formato e destino e tabela responsiva somente leitura. Veja [Importações](imports.md#tela-de-layouts-de-importação).

## Ainda não implementado (projetado / planejado)

| Área | Status |
|---|---|
| **Planos de parcelamento inferidos de importação + projeções** | `InstallmentPlan` só tem a factory `Origin.Manual` (`CreateManual`); aprovar uma sugestão de importação com marcador de parcela detectado cria uma transação simples, não um plano. Os valores de origem `import`/`projection`, e os campos de casamento em `ImportRow`/`PendingTransaction` (`matched_installment_plan_id`, etc.), existem no schema/domínio mas não são usados. O próprio comentário do agregado `InstallmentPlan` chama isso de "phase 10". |
| **Regras de categorização** (`fin015`) | Auto-categorizar sugestões de importação ("descrição contém UBER → Transporte"). Tabela e casos de uso não criados. |
| **Relatórios** | Endpoints de fluxo de caixa, por categoria, histórico de saldo e agenda de vencimentos não implementados — só existe a timeline de auditoria. |
| **Eventos de integração com Channels** | O projeto `Contracts` está vazio; `StatementClosed`/`StatementDueSoon`/`StatementOverdue`/`ImportCompleted`/`PendingTransactionsGenerated` não são publicados, e não há subscribers/templates no Channels. |
| **Layouts de importação criados pelo usuário** | Só há seed de layouts de sistema; layouts do usuário + endpoint de preview estão reservados para uma fase futura. |
| **Split de transação, metas, snapshots de saldo, consolidação multi-moeda, open finance, household multiusuário** | Futuro — o modelo deixa espaço sem reescrever o core. |

## Pontos em aberto conhecidos

1. **Calibração da heurística de duplicata** — a janela de ±2 dias e a tolerância de valor para
   duplicatas suspeitas são chutes iniciais; calibrar com extratos reais (possivelmente torná-los
   configuráveis por usuário/layout).
2. **Retenção do `file_content`** — os bytes brutos ficam no banco (`bytea`); revisar mover para object
   storage ou expurgar após N meses.
3. **Auto-post de recorrência em cartão** — se postar direto na fatura sem revisão é desejável, ou se o
   cartão sempre deve passar por staging.
4. **Pagamento de fatura multi-moeda** — a v1 registra o pagamento na moeda da conta + `fx_rate`;
   revisar com a consolidação multi-moeda.
5. **Backfill de parcelas passadas** — quando um plano é criado a partir da parcela N via importação,
   se gerar opcionalmente as parcelas 1..N−1 (default: não).

