# Módulo Estudos

> Repetição espaçada sobre o Notes do usuário, dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: E1 construída** (tópicos, fontes do Notes, cards manuais, FSRS, Hoje e a sessão de revisão,
> MCP). Geração de cards por IA, correção por IA, lembretes e trilhas vêm depois — veja o
> [projeto](../../../projects/2026-12-13-study-module/README.pt-BR.md) e a [spec](../../../projects/2026-12-13-study-module/spec.md).

Um **tópico** é algo que o usuário estuda ("Kafka"). As **fontes** dele são pastas ou páginas do Notes;
o Notes é dono do conteúdo e o Estudos só referencia. O tópico tem **cards**, e cada card volta quando o
**método de revisão** do tópico diz que está na hora. **Hoje** junta os cards do dia de todos os
tópicos, e a **sessão de revisão** mostra um por vez.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Study.*`, schema `study`, tabelas `stu001`–`stu005`.
- **Frontend:** `client-web/src/modules/study` — Hoje (`/study`), sessão de revisão
  (`/study/review?topicId=`), tópicos (`/study/topics`) e um tópico com cards e fontes
  (`/study/topics/:id`). O Ctrl K tem "Começar revisão".
- **Permissões:** `study.topics.*`, `study.cards.*`, `study.reviews.read|create`, sob a flag `study`.
  Membros recebem `study.*`.
- **Fronteira com o Notes:** `INoteStudySource` em `Notes.Abstractions` (uma leitura: pasta ou página,
  com ou sem filhos, como títulos e versões das páginas). O Estudos nunca lê tabelas do Notes.

## Pontos de extensão

| Ponto | Interface | Construído |
|---|---|---|
| Método de revisão | `IReviewScheduler` | `fsrs` (FSRS-6, pesos padrão, retenção 0,9, intervalo máximo 36 500 dias) |
| Tipo de card | `ICardKind` | `basic`, `multiple-choice`, `short-answer`, `explain` |
| Corretor | `IAnswerGrader` | `self` (sem sugestão), `exact` (escolhas; resposta curta ignorando maiúsculas, acentos e espaços) |

Cada um é escolhido por uma chave; `GET /study/catalog` lista. O corretor de um card é a chave dele, senão
o padrão do tipo, senão `self`. Até existir o `ai`, resposta curta usa `exact` e explicar usa `self`.

## Regras

- **Hoje** conta os dias no fuso do usuário. Cards em aprendizado (respondidos hoje, vencendo antes do
  fim do dia) não têm limite; os vencidos vão pela ordem de atraso relativo ao intervalo, até o limite de
  revisões por dia do tópico; os novos, até o limite de novos por dia, descontando o que já foi feito
  hoje. Os tópicos se revezam na lista.
- **Responder** guarda a nota que o usuário escolheu; a sugestão do corretor fica ao lado, nunca é
  aplicada sozinha. `check` corrige e mostra o verso sem gravar nada.
- **Desfazer** marca a última revisão do card como desfeita e refaz o agendamento com o resto.
- **Trocar o método** de um tópico reprocessa o histórico de cada card com o método novo, desde a
  criação do card; voltar ao anterior dá as mesmas datas.
- Os horários das revisões são gravados em microssegundos (a precisão do PostgreSQL) para o
  reprocessamento ser exato.
- Uma fonte cuja pasta ou página sumiu, foi arquivada ou não é do usuário aparece como
  **indisponível**; os cards continuam.

Tabelas, rotas da API e ferramentas MCP: veja o [README em inglês](../README.md#data).
