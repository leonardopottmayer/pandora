# Cotações e índices (Investimentos, parte 2)

[← Voltar ao índice](../README.md) · Relacionados: [Investimentos](investments.md), [Modelo de dados](data-model.md), [Plano de produto](product-plan.md)

> **Status:** Q1, Q2 e Q3 construídas (2026-12-16); Q4 (IPCA+) não. O que mudou em relação à especificação está em [Como ficou](#como-ficou).

## Objetivo

O valor da carteira se atualiza sozinho. Ações, FIIs, ETFs e BDRs usam a cotação da B3, cripto usa a cotação
do dia e moeda usa a PTAX. CDB, LCI, LCA e Tesouro pós ou prefixado são calculados pela curva. Fundos,
previdência e COE continuam informados à mão. Com isso, "Atualizar valores" deixa de ser rotina e vira
correção.

## Decisões

| # | Decisão | Por quê |
|---|---|---|
| COT-1 | **Cotação só gera valores datados** (`fin024`, `source = quote`), como o INV-4 já previa. O valor atual continua sendo o mais recente mais os movimentos depois dele (INV-9). Nada muda na leitura. | Telas, totais e saldo da conta continuam iguais. O histórico diário de valores fica pronto para os relatórios (parte 6). |
| COT-2 | **Preços e índices ficam numa tabela global** (`fin026_market_price`): símbolo, fonte, data e valor. Cada símbolo é buscado **uma vez por dia**, para todos os usuários. Os valores das posições saem dessa tabela. | Economiza cota das APIs (a brapi grátis dá 15 mil requisições por mês e 1 ativo por requisição). O mesmo preço serve a quem tem o ativo. |
| COT-3 | **Cada ativo diz se e de onde é cotado** (`quote_source`, `quote_symbol` na `fin021`). Na criação, o padrão vem da classe: ação, FII, ETF e BDR com código vão para a `brapi` usando o código; cripto vai para a `coingecko` (o símbolo é o id da moeda lá, ex.: `bitcoin`); moeda vai para a `ptax`. O usuário pode desligar ou trocar. Classes `application` e as demais ficam sem cotação. | Um ticker estranho ou um ativo fora da bolsa não quebra nada: basta desligar. |
| COT-4 | **Valor de posição `unit` = quantidade × último preço** da tabela, gravado na data do preço. | É o que banco e corretora mostram. |
| COT-5 | **Renda fixa pela curva parte da última âncora:** o último valor **não** vindo de cotação (abertura, compra, valor informado ou importado) multiplicado pelo fator do índice entre a data dela e hoje. Um extrato do banco digitado depois corrige qualquer desvio, e a curva segue dali. | Não é preciso reconstruir a aplicação desde o primeiro dia, e o resgate parcial (INV-9) já mexe na âncora. |
| COT-6 | **O fator por dia útil:** `% do CDI` → Π(1 + CDIₐ × p); `CDI + taxa` → Π(1 + CDIₐ)·(1 + taxa)^(1/252); `Selic` igual ao CDI, com a série da Selic; `pré` → (1 + taxa)^(1/252) por dia útil. **Os dias úteis são as datas em que a série do CDI foi publicada.** | A série do BC já só tem dias úteis, então não precisamos manter um calendário de feriados. |
| COT-7 | **Valor bruto.** A curva não desconta IR nem IOF, porque impostos são a parte 4. A tela mostra "bruto" nessas posições. | Descontar imposto agora seria fazer a parte 4 pela metade. |
| COT-8 | **IPCA+ fica para uma fatia posterior** (Q4): IPCA mensal com pró-rata nos dias úteis do mês, e a projeção para o mês ainda sem índice publicado tem regra própria. Até lá, IPCA+ e `other` continuam informados à mão. | É o caso com mais armadilhas; as outras fatias não dependem dele. |
| COT-9 | **Valor informado à mão vence a cotação na mesma data.** A cotação não grava em cima de um valor `manual` ou `import` do mesmo dia; no dia seguinte a cotação volta a valer. | Se o usuário corrigiu hoje, a correção fica. |
| COT-10 | **Quando a fonte falha, nada é apagado.** A posição segue com o último valor, e a data mostrada já denuncia o atraso. Para ativos cotados, "desatualizado" passa a ser **mais de 5 dias**; para os demais continua 30. A falha vai para o log. | Feriado, fim de semana ou API fora do ar não podem zerar a carteira. |

## Fontes

| Fonte | Para quê | Acesso | Limite que importa |
|---|---|---|---|
| **brapi** | Ações, FIIs, ETFs e BDRs da B3 | Token (conta grátis do usuário, guardado no `appsettings`, nunca commitado) | 15 mil req/mês, 1 ativo por requisição, atraso de ~30 min |
| **CoinGecko** | Cripto, em BRL ou USD conforme a moeda do ativo | Chave Demo grátis (opcional; sem chave o limite é bem menor) | 10 mil chamadas/mês |
| **BC – SGS** | CDI e Selic diários (e IPCA mensal na Q4) | Aberta, sem chave | Período máximo de 10 anos por consulta; filtro de datas obrigatório |
| **BC – PTAX** | Dólar, euro e outras moedas contra o real | Aberta, sem chave | — |

O código de cada série do SGS e o formato de cada API são conferidos na fonte oficial no início da fatia que
os usa, nunca de memória.

As fontes ficam atrás de uma porta (`IMarketPriceSource`), uma implementação por fonte, na Infrastructure.
Trocar a brapi por outra fonte é escrever uma implementação nova.

## Quando roda

- **Um job diário** (`MarketPricesBackgroundService`) às **19h de Brasília**, depois do fechamento. Ele
  busca os preços dos símbolos que alguma posição aberta usa, busca os índices desde a última data salva e
  grava os valores das posições. Tudo é idempotente: rodar duas vezes no mesmo dia não duplica nada.
- **Botão "Atualizar cotações"** na página Investimentos, para rodar na hora só para o usuário. Há uma trava
  de uma execução a cada 15 minutos por usuário, para não queimar a cota.
- Ao **criar uma posição** de ativo cotado, o valor do dia já é calculado.

## Telas

- **Formulário de ativo:** a seção "Cotação" com fonte (`brapi`, `CoinGecko`, `PTAX`, `nenhuma`) e
  símbolo, preenchidos pelo padrão da classe.
- **Linha da posição e drawer:** o valor mostra a origem ("cotação", "curva", "informado") e a data. Posições
  pela curva mostram "bruto".
- **Página Investimentos:** botão "Atualizar cotações" ao lado de "Atualizar valores".
- **Ativos e classes:** a linha do ativo mostra a fonte da cotação.

## Modelo de dados (migrations novas)

- `fin026_market_price`: `id`, `source` (`brapi`/`coingecko`/`ptax`/`sgs`), `symbol` (`ITSA4`, `bitcoin`,
  `USD`, `cdi`), `price_on` (date), `value` numeric, `currency` (null nos índices), `fetched_at`. Única por
  (`source`, `symbol`, `price_on`). Não tem `user_id`: é dado de mercado.
- `fin021_asset` ganha `quote_source` varchar(20) NULL e `quote_symbol` varchar(40) NULL. Os ativos que já
  existem recebem o padrão da classe na migration.
- `fin024.source` ganha o valor `curve`, para separar a curva da cotação (as duas são geradas).

## Fatias

| Fatia | Entrega |
|---|---|
| **Q1** | `fin026`, colunas no ativo, porta + **brapi**, job diário, botão, valor das posições `unit` da B3, origem e data nas telas |
| **Q2** | **CoinGecko** (cripto) e **PTAX** (moedas) |
| **Q3** | **Curva**: SGS (CDI, Selic), fator COT-6 para `% do CDI`, `CDI + taxa`, Selic e pré, âncora COT-5 |
| **Q4** | **IPCA+** (COT-8) |

Cada fatia tem testes do cálculo (unitários, com números conferidos contra um extrato real quando houver) e
de integração com as fontes simuladas. Nenhum teste chama API de verdade.

## Como ficou

O que a construção mudou ou deixou de fora em relação ao texto acima:

- **`CDI + taxa` não foi feito.** A posição não tem esse modo (a taxa só vale para pré, IPCA e outros), então
  a curva cobre `% do CDI`, Selic e pré. Entra quando o formulário da posição ganhar "CDI + taxa".
- **Criar a posição não calcula o valor do dia.** O próximo job ou o botão "Atualizar cotações" calcula.
- **A curva grava na data da última taxa publicada**, não em "hoje": o CDI do dia só sai no dia útil
  seguinte. O fator de um dia vale da data dele até o dia seguinte.
- **PTAX só para moeda guardada em reais** (classe moeda com `currency = BRL`). Um ativo em USD com moeda USD
  não tem o que cotar.
- **A unicidade da `fin026` inclui a moeda** (`source`, `symbol`, `currency`, `price_on`), porque o mesmo
  bitcoin pode ser cotado em BRL e em USD.
- **A cotação e a curva não entram na auditoria**: são geradas, e a origem fica no `source` do valor.
- O job se chama `MarketQuotesBackgroundService`. As chaves ficam em `Pandora:Finances:MarketPrices`
  (`BrapiToken`, `CoinGeckoApiKey`), no `appsettings` e nunca no repositório; sem elas, a brapi só responde
  PETR4, MGLU3, VALE3 e ITUB4.
- A trava de 15 minutos fica em memória: reiniciar o processo a zera.

## Perguntas em aberto

- **Token da brapi:** quem cria a conta é você. Eu não crio contas. Sem token, só PETR4, MGLU3, VALE3 e
  ITUB4 funcionam. O código já lê o token de `Pandora:Finances:MarketPrices:BrapiToken`.
- **Tesouro Direto:** o valor de mercado do Tesouro (marcação a mercado) difere do valor na curva. Esta parte
  usa a curva. O preço de mercado do Tesouro pode virar uma fonte depois, se fizer falta.
- **Arredondamento da curva:** bancos truncam o fator em 8 ou 16 casas conforme o produto. Começamos
  com o fator completo e conferimos contra um extrato real seu durante a Q3.
