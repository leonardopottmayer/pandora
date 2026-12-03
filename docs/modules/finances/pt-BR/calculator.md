# Calculadora de investimentos

> **Status:** desenho aprovado com o usuário em 2026-12-03, em construção.

## Objetivo

Simular um investimento ao longo do tempo: juros compostos, aportes, prazo, meta e IR. A calculadora
resolve a variável que faltar ("quanto vou ter", "quanto aportar", "em quanto tempo", "que taxa",
"quanto ter hoje"). Funciona só com o que o usuário digita, ou partindo da carteira real.

## Decisões

| Tema | Decisão |
|---|---|
| Onde roda | **Todo no front**, como funções puras (`client-web/src/modules/finances/lib/calculator.ts`). Sem migration, sem endpoint novo. |
| Carteira | Opcional: "Usar minha carteira" e "Simular uma aplicação" leem os GETs que já existem (`/investments/summary`, `/analytics/investments/flows`, `/positions`). |
| Salvar | **Não salva** por agora: a simulação fica no link (query string), dá para favoritar ou mandar. |
| Moeda | BRL: as regras de IR são as brasileiras. |

## Regras

| # | Regra | Por quê |
|---|---|---|
| CA-1 | A simulação anda **mês a mês**. Taxa anual vira mensal por equivalência: (1+a)^(1/12)−1. | É o passo do aporte. |
| CA-2 | **% do CDI**: o CDI anual vira diário em 252 dias úteis, o diário é multiplicado pelo %, e volta a anual: (1+((1+CDI)^(1/252)−1)×p)^252−1. **CDI + x**, **Selic + x** e **IPCA + x** compõem: (1+índice)×(1+x)−1. Os índices são a expectativa digitada pelo usuário. | É como os bancos calculam; o CDI esperado é uma premissa, não um dado. |
| CA-3 | **IR por aporte**: cada aporte é um lote com a sua idade. No resgate, cada lote paga a alíquota da sua idade sobre o seu ganho: até 6 meses 22,5%, até 12 meses 20%, até 24 meses 17,5%, depois 15%. | Um aporte do último mês paga mais que o do primeiro. |
| CA-4 | **Come-cotas** (fundo): em maio e novembro, 15% do ganho de cada lote desde o último come-cotas sai do lote. No resgate, cada lote paga a alíquota da sua idade sobre o ganho total menos o que já pagou, nunca negativo. | Aproximação do fundo de longo prazo; a compensação de prejuízo fica de fora. |
| CA-5 | **Isento** (LCI, LCA, poupança): sem IR. A tela mostra a **taxa equivalente tributada**: a taxa prefixada que, com a tabela regressiva, chega ao mesmo líquido no mesmo prazo. | Responde "LCI 92% do CDI ou CDB 110%?". |
| CA-6 | **Dinheiro de hoje** = valor ÷ (1+IPCA esperado)^(meses/12). | Mostra o poder de compra, não o número nominal. |
| CA-7 | **Aporte**: no início ou no fim do mês; reajustado a cada 12 meses pelo % informado; um **aporte extra anual** opcional num mês do calendário (ex.: 13º em dezembro). O mês 1 da simulação é o mês corrente. | É como o aporte acontece na vida real. |
| CA-8 | **Resolver a variável**: o **valor final** sai direto. **Aporte**, **valor inicial** e **taxa** saem por bisseção sobre a própria simulação (o líquido cresce com cada um), então IR, reajuste e extras continuam valendo. **Prazo** avança mês a mês até o líquido bater a meta, com limite de 100 anos. Meta inalcançável → a tela diz isso. A meta é comparada com o **líquido**, ou com o líquido em dinheiro de hoje se a opção estiver ligada. | Uma conta só, a mesma para todas as perguntas. |
| CA-9 | **Retirada** (opcional): depois de acumular, um saque mensal fixo sai do líquido, que segue rendendo à taxa mensal com o IR de 15% (0% se isento) sobre o rendimento. A tela mostra por quantos meses o dinheiro dura (até 100 anos) e o **saque que preserva o poder de compra** (rendimento líquido real do mês). | Aproximação: a alíquota de um resgate depois de 2 anos é 15%. |
| CA-10 | Ficam de fora: IOF (resgate antes de 30 dias), taxa de administração, custódia, compensação de prejuízo. | Ver "Depois". |

## Tela

**Calculadora** (`/finances/calculator`, no menu depois de Orçamentos).

- **Calcular:** Valor final · Aporte · Prazo · Taxa · Valor inicial. O campo escolhido sai do formulário
  e vira o resultado; Prazo e Aporte/Valor inicial/Taxa pedem a **meta**.
- **Formulário:**
  - *Dinheiro:* valor inicial, aporte mensal, início ou fim do mês, reajuste anual, extra anual (mês + valor).
  - *Rentabilidade:* prefixado (ao ano ou ao mês), % do CDI, CDI + x, Selic + x, IPCA + x; CDI, Selic e IPCA esperados ao ano.
  - *Tributação:* tabela regressiva, isento, fundo com come-cotas.
  - *Prazo e meta:* em meses ou anos; meta líquida, opção "em dinheiro de hoje".
  - *Retirada:* saque mensal.
- **Da carteira** (precisa de `finances.investments.read` e `finances.analytics.read`):
  - *Usar minha carteira:* valor inicial = valor atual investido em BRL (`/investments/summary`);
    aporte = média do **aporte líquido** (aportado − resgatado, mínimo 0) dos últimos 12 meses (`/analytics/investments/flows`).
  - *Simular uma aplicação:* uma renda fixa aberta em BRL preenche valor atual, custo e idade (para o IR
    do CA-3), indexador e taxa (CDI com % → % do CDI; CDI com taxa → CDI + x; Selic → Selic + x; IPCA → IPCA + x;
    pré → prefixado) e o prazo até o vencimento; aporte zero. Indexador `other` não é aceito.
- **Resultado:** bruto, IR, líquido, líquido em dinheiro de hoje, total aportado, total de juros; a
  variável resolvida em destaque; marcos (mês em que o juro do mês passa o aporte; mês em que bate a
  meta); gráfico empilhado aportado × juros; tabela ano a ano.
- **Comparar:** até 3 cenários (A, B, C) em abas; com mais de um, uma tabela lado a lado e um gráfico
  com o líquido de cada um.

Os campos e cenários vão para a query string (`?s=`), então recarregar ou mandar o link mostra a mesma simulação.

## Permissões

Nenhuma nova. A tela aparece com o módulo Finances; os botões da carteira só aparecem com as permissões de leitura acima.

## Testes

Front (`calculator.test.ts`): juros compostos puros batem com a fórmula fechada; aporte no início × fim;
reajuste anual; extra anual; % do CDI e CDI + x; IR por lote (um lote de 3 meses e um de 30 no mesmo
resgate); come-cotas cobra em maio e novembro e o resgate completa a diferença; isento sem IR e com taxa
equivalente; cada bisseção devolve um valor que, simulado, bate a meta; meta inalcançável; retirada.

## Depois

Salvar cenários com nome e acompanhar planejado × real; CDI, Selic e IPCA preenchidos pela curva (Q3 de
[Cotações](quotes.md)); IOF, taxa de administração e custódia; ações (15% sobre o ganho, isenção de R$ 20 mil/mês).
