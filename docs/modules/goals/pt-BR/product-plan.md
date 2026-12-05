# Metas — Plano de Produto

[Módulo Metas](README.md) · [English](../en/product-plan.md)

> **Status:** desenhado com o usuário em 2026-12-03 (protótipo clicável aprovado no mesmo dia).
> **A G1 está construída**; G2–G4 não.

## Objetivo

Um lugar só para tudo o que o usuário quer medir: beber 3 L de água por dia, estudar 5 horas por
semana, treinar 4 vezes por semana, chegar a 78 kg até junho, investir R$ 2.000 por mês, gastar no
máximo R$ 600 por mês com delivery. Tudo isso é a mesma coisa: **um número, uma regra e um período**. O
número vem do usuário (um registro) ou, a partir da G2, de outro módulo.

## Decisões

| Tema | Decisão |
|---|---|
| Onde vive | **Módulo próprio** (Goals), que lê os outros módulos pelas portas das `Abstractions`. |
| Orçamentos do Finances | **Metas mostra os orçamentos como metas, sem cópia.** Uma meta "gastar no máximo R$ X por mês numa categoria" é um orçamento do Finances (G2). |
| Lembretes | **Channels (Telegram)**, com botões que já registram ("+500 ml"), e só enquanto a meta não foi batida (G3). |
| Primeira entrega | **G1: metas manuais** (os cinco tipos), o painel Hoje e o detalhe da meta. Depois o Finances (G2), depois lembretes e o Assistant (G3). |

## Conceitos

- **Meta**: o que se mede (o *tipo*), como se julga (*regra* e *alvo*) e em que tempo (*período* ou
  *prazo*). Uma meta é arquivada, não apagada, quando o usuário deixa de acompanhar; apagar existe para
  engano.
- **Registro**: um valor num dia, com hora e nota opcionais. Qualquer dia até hoje: esquecer de anotar
  ontem é normal.
- **Vigência do alvo**: o alvo que vale a partir de uma data. Mudar o alvo nunca muda o passado.

### Duas formas

| Forma | Comportamento | Exemplos |
|---|---|---|
| `recurring` (recorrente) | Recomeça a cada período: `day`, `week`, `month`, `quarter`, `year`. Tem ritmo, sequência e histórico por período. | 3 L de água por dia; 5 h de estudo por semana |
| `deadline` (com prazo) | Não recomeça: chegar a um valor até uma data. Mostra a tendência, a data prevista e quanto falta por mês. | Chegar a 78 kg até junho; ler 24 livros em 2027 |

### Cinco tipos

| Tipo | No período conta | Valor do registro |
|---|---|---|
| `quantity` (quantidade) | a soma | qualquer número positivo, na unidade da meta (L, páginas, km) |
| `duration` (duração) | a soma | minutos |
| `check` (sim ou não) | os dias com registro | nenhum (um registro por dia) |
| `value` (valor medido) | o último registro | qualquer número positivo (kg, %) |
| `scale` (nota) | a média | de 1 a 5 |

### Regras

| Regra | Forma | Batida quando |
|---|---|---|
| `at-least` (pelo menos) | recorrente | valor ≥ alvo |
| `at-most` (no máximo) | recorrente | valor ≤ alvo |
| `between` (entre) | recorrente | alvo ≤ valor ≤ alvo máximo |
| `reach` (chegar a) | com prazo | o valor chegou ao alvo (subindo ou descendo, a partir de onde começou) |

## Regras de negócio

| # | Regra | Por quê |
|---|---|---|
| GO-1 | Meta **recorrente** tem período e regra `at-least`, `at-most` ou `between`; meta **com prazo** tem prazo depois do início, regra `reach` e nenhum período. `between` pede alvo máximo > alvo. | As duas formas não se misturam. |
| GO-2 | Tipo, forma, regra e período **não mudam** depois de criada. Nome, unidade, cor, ícone, dias da semana, ritmo, exibição, prazo e alvo mudam. | Mudar o que se mede faria o histórico significar outra coisa. Outra meta é uma meta nova. |
| GO-3 | `check` aceita **um registro por dia**; `scale`, inteiros de 1 a 5; os outros tipos, valores > 0. Registros vão em qualquer dia até o hoje do usuário (no fuso dele). | Um dia foi feito ou não; nota é nota. |
| GO-4 | **Vigência do alvo**: mudar o alvo grava uma vigência que começa no primeiro dia do período atual da meta. Um período passado é julgado pelo alvo que valia no primeiro dia dele (o primeiro alvo, se o período é anterior a todos). | O passado fica com a meta que tinha (como o OR-6 dos orçamentos). |
| GO-5 | **Dias da semana** (só metas diárias): um dia que não conta não é batido nem perdido, e não quebra a sequência. | Metas de "segunda a sexta". |
| GO-6 | **Ritmo** (semana para cima, quando ligado): esperado = alvo × dias passados contando hoje ÷ dias do período. Só as somas (`quantity`, `duration`, `check`) têm ritmo: um último valor ou uma média não se espalha pelos dias. Meta diária não tem ritmo. Desligado, a meta só diz quanto falta. | O OR-5 dos orçamentos. Desligado serve para o que acontece de uma vez, como o aporte do dia do salário. |
| GO-7 | **Situação** do período atual. `at-least`: batida → *Batida*; no ritmo ou acima → *No ritmo*; abaixo → *Atrás do ritmo*; sem ritmo → *Em aberto*. `at-most`: acima do alvo → *Estourou*; de 80% → *Perto do limite*; acima do ritmo → *Acima do ritmo*; senão → *Dentro*. `between`: acima do máximo → *Acima da faixa*; dentro → *Na faixa*; abaixo → *Abaixo da faixa*. | As mesmas cores dos orçamentos: verde, amarelo de 80%, vermelho estourado. |
| GO-8 | **Sequência**: períodos batidos em seguida, contados para trás a partir do último período fechado, mais o atual quando já está batido (só `at-least` e `between`: um período `at-most` ainda pode estourar). Períodos antes do início da meta não contam. | Um mês `at-most` em andamento não está ganho até acabar. |
| GO-9 | **Prazo**: o início é o primeiro registro em `value` (0 nas somas); a tendência é a reta de mínimos quadrados sobre os registros (total acumulado nas somas); *Chegou*, *No ritmo* (data prevista ≤ prazo), *Atrás do prazo*, *Prazo passou* ou *Sem tendência* com menos de dois registros. `scale` não tem forma com prazo. | Peso desce, total sobe; a mesma conta serve para os dois. |

A conta dos períodos, a situação, o ritmo, a sequência e a projeção são feitos no front
(`client-web/src/modules/goals/lib/goals.ts`) a partir das metas e dos registros, como na calculadora.
O backend guarda os dados e garante GO-1 a GO-4.

## Modelo de dados (G1)

Schema `goals`, prefixo `goa`.

`goa001_goal`

| Coluna | Tipo | Nota |
|---|---|---|
| `id`, `user_id` | uuid | |
| `name` | varchar(80) | |
| `kind` | varchar(20) | `quantity`, `duration`, `check`, `value`, `scale` |
| `shape` | varchar(20) | `recurring`, `deadline` |
| `rule` | varchar(20) | `at-least`, `at-most`, `between`, `reach` |
| `period` | varchar(20) null | `day`, `week`, `month`, `quarter`, `year`; null com prazo |
| `unit` | varchar(20) null | só `quantity` e `value` |
| `color` | char(7) null | `#rrggbb` |
| `icon` | varchar(30) null | chave de um ícone do front |
| `weekdays` | smallint | bit 0 = segunda … bit 6 = domingo; 127 = todos os dias |
| `pace` | boolean | |
| `display` | varchar(20) | `ring`, `bar`, `number`, `streak` |
| `starts_on` | date | o hoje do usuário quando foi criada |
| `deadline` | date null | só metas com prazo |
| `archived_at`, `created_at`, `updated_at` | timestamptz | |

`goa002_goal_target`: `id`, `goal_id` (fk, cascade), `starts_on` date, `target` numeric(18,4),
`target_max` numeric(18,4) null; único `(goal_id, starts_on)`.

`goa003_entry`: `id`, `goal_id` (fk, cascade), `user_id`, `occurred_on` date, `occurred_at` time null,
`value` numeric(18,4), `note` varchar(200) null, `created_at`; índice `(user_id, occurred_on)`.

## API (G1)

Tudo em `api/v1/goals`, para o usuário autenticado.

| Método | Rota | O quê |
|---|---|---|
| GET | `/goals?archived=false` | As metas, cada uma com suas vigências de alvo |
| POST | `/goals` | Criar (GO-1, GO-3) |
| PUT | `/goals/{id}` | Mudar o que a GO-2 deixa; um alvo novo entra a partir de `targetFrom` (GO-4) |
| POST | `/goals/{id}/archive`, `/goals/{id}/unarchive` | |
| DELETE | `/goals/{id}` | Apaga a meta e os registros |
| GET | `/goals/entries?from=&to=&goalId=` | Registros num intervalo de datas, opcionalmente de uma meta |
| POST | `/goals/{id}/entries` | Registrar (GO-3) |
| DELETE | `/goals/{id}/entries/{entryId}` | |

Permissões: `goals.goals.{read,create,update,delete}` e `goals.entries.{read,create,delete}`, sob a
feature flag `goals`. O papel `member` do Admin ganha `goals.*` numa migration.

## Telas (G1)

- **Hoje** (`/goals`): as metas agrupadas por período (hoje, esta semana, este mês, este trimestre, este
  ano, com prazo), cada uma num cartão na exibição escolhida (anel, barra, número, sequência; um `check`
  semanal mostra os dias da semana), com botões rápidos do tipo, e um aviso quando ontem ficou em branco
  numa meta diária que conta esse dia (meta semanal não se registra todo dia, então não tem aviso).
- **Meta** (`/goals/:id`): números, o histórico em barras, calendário (metas diárias) ou tendência, o
  gráfico do prazo com a projeção, os registros do período atual (ou os últimos) com apagar, e
  "registrar em outro dia".
- **Nova / editar meta**: um modal em blocos (o que medir, a regra, o período ou prazo, como mostrar)
  com a frase ao vivo ("Pelo menos 3 L por dia, de segunda a sexta").
- **Todas as metas** (`/goals/all`): uma tabela, incluindo as arquivadas.

## Fases

| Fase | O quê | Status |
|---|---|---|
| **G1** | Metas manuais (cinco tipos, duas formas), registros, Hoje, detalhe, formulário, arquivar | Construída |
| **G2** | Metas vindas do Finances: aportes, gasto por categoria (orçamentos, sem cópia), saldo de conta; uma meta com fonte não tem registros | — |
| **G3** | Lembretes pelo Channels (horários, "só enquanto não bateu", botões de registro no Telegram); ferramenta do Assistant "registra 500 ml de água" | — |
| **G4** | Agenda (tarefas concluídas) e Notes como fontes; os cartões das metas na tela Início | — |
