# Módulo Radar

> Notícias e posts das fontes que o usuário segue, em feeds por tema, dentro do monolito modular do Pandora.
> **Idioma:** o inglês é a documentação primária. 🇺🇸 [English version](../README.md).
>
> **Status: R1 a R5 construídas** (a R5 em parte; veja abaixo). R1: radares, os plugins de seguir (`rss`, `youtube`, `medium`,
> `github-releases`, `reddit`), resolver endereço, o job de busca, deduplicação, o filtro barato, as telas
> de feed, fontes e configurações, MCP. R2: relevância por IA em lotes, texto completo e qualidade
> (anti caça-clique), resumos, motivos e tags, 👍/👎 como exemplos, perfil de interesse e limites, cotas diárias.
> R3: entrega na hora e resumos pelo Channels, botões 👍/👎 no Telegram, prévia do resumo, retenção. R4: tópicos
> (buscas) em `google-news`, `hacker-news`, `reddit` e `youtube`, a capa do Hacker News, feeds de notícia
> conhecidos, histórias e o resumo do dia. R5: fatia de descoberta no resumo, aba Lançamentos, salvar no Notes e
> importar as inscrições do YouTube. Não construídos: fontes sugeridas (`rdr008`), cards no Estudos (vão pela página
> salva no Notes) e newsletters do Communications (o Communications ainda não tem porta de leitura para outros
> módulos). Veja o [projeto](../../../projects/2026-12-20-radar-module/README.pt-BR.md) e o [spec](../../../projects/2026-12-20-radar-module/spec.md).

Um **radar** é um feed por tema (Tech, Notícias...). Um radar segue **fontes**; cada fonte pertence a um
**plugin** que sabe transformar um endereço num feed e ler esse feed. O que uma busca traz é um **item**
(guardado uma vez por usuário, pela URL canônica) ligado a cada radar que o recebeu (**item do radar**: o
card do feed, com as marcações). Itens novos passam por um **filtro barato** (Shorts, lives, duração,
idioma, palavras bloqueadas) e palavras obrigatórias os marcam.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Radar.*` (Abstractions, Domain, Application, Persistence,
  Infrastructure, Presentation), schema `radar`, tabelas `rdr001` a `rdr007` e o
  outbox `radar.tars_outbox_message` (relay `radar`). A Infrastructure tem os plugins, o leitor de páginas e os
  jobs (`RadarFetchBackgroundService`, `RadarScoreBackgroundService`, `RadarDeliverBackgroundService`,
  `RadarCleanupBackgroundService`, todos sobre `RadarTickService`).
- **Eventos:** publica `NotifyUserRequested` (categorias `radar.now`, `radar.digest` e `radar.briefing`, templates
  `radar-now`, `radar-digest` e `radar-briefing`); trata `InboundInteractionReceived` dos próprios botões (`radar`, `feedback-up|down`).
- **Fronteira de IA:** `ITextCompletion` (`Assistant.Abstractions`, o perfil do Assistant do próprio usuário). Só
  títulos, trechos, o perfil do radar, os títulos dos itens com 👍/👎 e o texto de um item (cortado em
  `MaxContentChars`) vão para o modelo.
- **Frontend:** `client-web/src/modules/radar` — Feed (`/radar`, `/radar/{radarId}`), Fontes
  (`/radar/{radarId}/sources`, com o diálogo de seguir, os feeds de notícia conhecidos e os tópicos) e
  Configurações (`/radar/{radarId}/settings`, com histórias, resumo do dia, o resumo e a prévia). O feed mostra uma
  história como um card com links "também em". As três categorias aparecem nas preferências de notificação do Channels.
- **Permissões:** CRUD em `radar.radars` e `radar.sources` (tópicos usam as permissões de fontes), mais `radar.items.read|update`, sob a flag
  `radar`; `radar.ai` controla as notas, histórias e o resumo do dia, `radar.digest` os resumos. Membros recebem `radar.*`.
- **Configuração:** `Pandora:Radar` (`RadarOptions`): `RetentionDays` (90), `ContentRetentionDays` (14), a
  chave da Data API do YouTube (`YouTube:ApiKey`, só para tópicos no YouTube, até `YouTube:DailySearchLimit` buscas por dia, 80 por padrão), as cotas de IA (`Ai`) e o app opcional do Reddit. Nada é obrigatório.
- **MCP:** `radar_list_radars`, `radar_create_radar`, `radar_update_radar`, `radar_delete_radar`,
  `radar_list_plugins`, `radar_list_sources`, `radar_follow` (recebe um endereço e adivinha o plugin),
  `radar_update_source`, `radar_unfollow`, `radar_fetch_source`, `radar_list_items`, `radar_set_feedback`,
  `radar_save_item`, `radar_preview_digest`, `radar_list_topics`, `radar_create_topic`, `radar_update_topic`,
  `radar_delete_topic`, `radar_save_to_notes`, `radar_import_youtube_subscriptions` (`radar_list_items` aceita
  `releasesOnly`); tópico do guia `radar`.

## Plugins

`IRadarPlugin` (Domain) é o ponto de extensão: uma chave, os campos do formulário de seguir, `Recognizes`
(um endereço colado parece meu?), `ResolveAsync` (endereço → config, nome, ícone) e `FetchAsync` (config e
o último estado → itens e o novo estado). Um plugin que `CanSearch` também responde `SearchAsync` (busca, idioma,
estado → itens) para os tópicos. Um plugin novo é uma classe registrada com `AddHttpClient`.

| Plugin | Campo | Lê | Observações |
|---|---|---|---|
| `rss` | Endereço do site ou do feed | RSS 2.0, RDF, Atom | Numa página web procura o feed no `<link rel="alternate">`, senão tenta `feed/`, `rss.xml`, `atom.xml`... |
| `youtube` | Link do canal ou `@handle` | O feed Atom do canal | Shorts e lives vêm dos feeds das playlists `UUSH`/`UULV`, então são marcados sem a Data API. A busca precisa da chave da Data API; vídeos buscados não têm marca de Short |
| `medium` | `@usuario`, `tag/x`, publicação ou `usuario.medium.com` | Os feeds do Medium | O corpo vira texto puro |
| `github-releases` | `dono/repo` | `releases.atom` | Nome `dono/repo`, avatar do dono como ícone |
| `hacker-news` | Pontos mínimos (100) | `front_page` do Algolia | Busca: stories do Algolia por termo. Post sem link (Ask HN) aponta para a discussão |
| `google-news` | — (só busca) | `news.google.com/rss/search` | Edição pelo idioma (`pt` → Brasil, senão EUA), últimos 7 dias. Os links são redirecionamentos do Google, então o mesmo artigo de outro plugin vira história, não duplicata |
| `reddit` | `r/nome` e pontuação mínima | `hot.json` | JSON e não RSS, porque só ele tem a pontuação; posts fixados são pulados. O Reddit bloqueia leitura anônima de muitos hosts (403): configure `Pandora:Radar:Reddit:ClientId` e `ClientSecret` (um app em reddit.com/prefs/apps) para ler por `oauth.reddit.com`. Busca: `search.json`, mais novos da semana |

O diálogo de seguir também oferece feeds de notícia conhecidos (BBC, CNN, G1, Folha, The Guardian, NYT, The
Verge, Ars Technica, Tecnoblog...) como atalhos sobre `rss`.

Toda busca manda GET condicional (ETag, Last-Modified), para em 5 MB e espera no máximo 20 s. Os testes
automáticos nunca chamam sites reais: leem fixtures gravadas.

## Pipeline

1. **Busca.** A cada minuto o job pega até 30 fontes vencidas (`last_fetched_at + intervalo`), não
   pausadas, e busca cada uma fora de transação.
2. **Primeira busca.** Só entram itens publicados no último dia; o arquivo antigo é pulado. Itens sem data
   só entram a partir da segunda busca.
3. **Deduplicação.** A URL vira canônica (sem `utm_*`, `fbclid` e afins, sem fragmento, host minúsculo, sem
   `www.`, `youtu.be` → `youtube.com/watch`) e vira hash; um item com o mesmo hash do usuário é
   reaproveitado e só é ligado ao radar se ainda não estiver nele.
4. **Filtro barato.** Shorts ou lives quando a fonte os pula, curto ou longo demais, outro idioma, palavra
   bloqueada: o item do radar é gravado com status `filtered` e o motivo, e o feed o esconde a menos que
   "mostrar filtrados" esteja ligado. Uma palavra obrigatória o marca.
5. **Falhas.** Uma busca que falha guarda o erro; depois de 5 seguidas a fonte é pausada. Retomar limpa.
   **Tópicos (R4)** rodam no mesmo job, até 5 por rodada: cada tópico vencido (intervalo 60–1440 min, padrão 180)
   busca em cada um dos seus plugins, com um estado por plugin; os itens passam pelos mesmos passos e levam o
   tópico no lugar da fonte. Um tópico só falha quando todos os plugins falham.

6. **Relevância (R2).** A cada 2 minutos, itens `new` dos últimos 3 dias (fontes com entrega `now` primeiro)
   vão para a IA em lotes de até `BatchSize` (20) por radar, com o perfil de interesse do radar e os títulos
   dos últimos 20 👍 e 20 👎. Cada um volta com relevância 0–100, resumo de 2–3 frases no idioma do usuário,
   um motivo de uma linha e até 5 tags; o status vira `scored`.
7. **Qualidade (R2).** Itens na relevância mínima do radar ou acima recebem o texto: o corpo do feed quando
   tem 500+ caracteres, senão a página pelo leitor (`<article>`, `<main>` ou o body sem navegação; guardado em
   `content`), nunca no YouTube (vale a descrição). A IA devolve qualidade 0–100 e um motivo (conteúdo versus
   enrolação, caça-clique, texto de IA, repetição, paywall).
8. **Esconder.** O feed esconde itens abaixo da relevância ou da qualidade mínima do radar, salvo os
   obrigatórios; "mostrar filtrados" os traz de volta.
8b. **Histórias (R4).** Num radar com histórias ligadas, a chamada de qualidade também recebe as histórias do
   radar das últimas 48 h (até 30) e responde se o item entra numa ou começa outra (com título dado pela IA);
   opinião e tutorial não entram em nenhuma. O feed e o resumo mostram uma história uma vez, puxada pelo melhor
   item, com as outras fontes.
9. **Cotas e falhas.** Por usuário por dia UTC: `MaxRelevanceItemsPerDay` (400) e `MaxQualityItemsPerDay`
   (120); acima disso os itens esperam. Uma chamada que falha (sem perfil do Assistant, resposta ilegível) é
   tentada de novo uma vez; um item novo então vira `failed` e aparece sem nota. Com a flag `radar.ai`
   desligada nada recebe nota.

## Entrega

Cada fonte tem uma entrega: `now`, `digest` (padrão) ou `feed`. Um item fica pronto quando passa dos limites do
radar (ou é obrigatório, ou a IA desistiu dele); com `radar.ai` desligada todo item não filtrado fica pronto.

- **Na hora.** A cada 2 minutos o job de entrega envia cada item pronto de uma fonte `now` criado no último dia e
  ainda não notificado: um `NotifyUserRequested` (`radar.now`) com título, fonte, resumo ou trecho, link e botões
  👍/👎. O item é marcado na mesma transação, pelo outbox.
- **Resumo.** Por radar: diário ou semanal (dia da semana) num horário no fuso do usuário, até `digestMaxItems`
  (1–50). Quando o horário passa e nenhum resumo saiu desde então, o job pega os itens prontos das fontes `digest`
  ainda não enviados (últimos 2 dias, 8 no semanal): obrigatórios primeiro, depois relevância mais qualidade. Uma
  mensagem `radar.digest` os numera (título, fonte, resumo, link) com botões `👍 n` / `👎 n`; o Telegram põe mais
  de cinco botões quatro por linha. Cada rodada fica em `rdr007`, até a vazia, então um horário nunca envia duas
  vezes e um resumo vazio não envia nada.
  Itens da mesma história são uma entrada só, com as fontes listadas.
- **Resumo do dia (R4).** Com o resumo do dia ligado no radar, todo dia no horário do resumo (mesmo com o resumo
  semanal ou desligado) a IA lê as melhores entradas do dia (até 30, por história) e escreve de 5 a 10 pontos com
  referências `[n]`, enviados como `radar.briefing` com os links numerados. Fica em `rdr007` como `briefing`; uma
  chamada de IA que falha gasta o resumo do dia. Precisa de `radar.ai` e `radar.digest`.
- **Descoberta (R5).** Com `discoveryShare` (0–50 %) e a IA ligada, essa fatia das vagas do resumo vai para itens
  com nota até 20 pontos abaixo da relevância mínima do radar, melhores primeiro; ficam marcados `discovery` e
  aparecem com 🔭.
- **Botões.** O toque volta como `InboundInteractionReceived`; o handler grava o feedback do item, que a próxima
  chamada de relevância aprende.
- **Prévia.** `POST radars/{id}/digest/preview` devolve o que o resumo enviaria agora, sem marcar nada.
- **Retenção.** Uma vez por dia: itens de radar mais velhos que `RetentionDays` saem, salvo os salvos ou com
  feedback, os itens que nenhum radar guarda vão junto, e textos completos mais velhos que `ContentRetentionDays`
  são apagados.

## Ligações (R5)

- **Lançamentos.** `GET items?releases=true` (a aba Lançamentos do feed) mantém os itens de `github-releases` e os
  que a IA marcou com a tag `release`, em todos os radares.
- **Salvar no Notes.** `POST items/{id}/notes` manda título, link e resumo para a captura do Notes (`INoteCapture`, a
  mesma caixa de entrada em que o Assistant escreve) e salva o item. O id do item do radar é o id da captura, então
  salvar de novo não escreve nada. Dessa página o Estudos pode gerar cards.
- **Inscrições do YouTube.** `POST radars/{id}/import/youtube` (`accountId`, `delivery`) lê `subscriptions?mine=true`
  com uma conta Google do Integrations que tenha `youtube.readonly` e segue cada canal ainda não seguido; o job de busca
  os lê na próxima rodada. A tela de Fontes pede o escopo pelo "conceder acesso" de sempre do seletor de contas.
  Configuração: a YouTube Data API ativada no projeto do Google Cloud e `youtube.readonly` liberado na tela de
  consentimento OAuth.

## Dados

| Tabela | Guarda |
|---|---|
| `rdr001_radar` | Nome, ícone, cor, posição, perfil de interesse, palavras obrigatórias e bloqueadas (≤30 cada), limites de IA, configuração do digest, histórias, briefing, fatia de descoberta, arquivado em |
| `rdr002_source` | Radar (apagada com ele), plugin, nome, ícone, config (jsonb), filtros (jsonb), entrega (`now`, `digest`, `feed`), intervalo (15–1440 min), status (`active`, `paused`, `failing`), estado da busca, última busca, último erro, falhas, primeira busca |
| `rdr003_topic` | Radar (apagado junto), busca (≤200), idioma, plugins, filtros, entrega, intervalo (60–1440 min), status, estado por plugin, última busca, último erro, falhas |
| `rdr004_item` | Por usuário e hash da URL canônica (único): plugin, URL, título, autor, publicado em, trecho, conteúdo, miniatura, extra (duração, short, live, pontos, comentários, idioma) |
| `rdr005_radar_item` | Radar e item (par único), fonte ou tópico (vira nulo ao remover), história, status (`new`, `filtered`, `scored`, `failed`), motivo do filtro, obrigatório, relevância, qualidade, resumo, motivos, tags, feedback (`up`, `down`), salvo, lido em, tentativas, nota em, qualidade em, notificado em, no resumo em |
| `rdr006_story` | Uma história de notícia do radar (apagada com ele): título, vista primeiro e por último, número de itens |
| `rdr007_delivery` | Um resumo ou resumo do dia que o radar rodou: usuário, radar (apagado junto), tipo (`digest`, `briefing`), enviado em, os itens enviados, correlation id |

Excluir um radar o arquiva e pausa as fontes. Deixar de seguir apaga a fonte; os itens ficam.

## API

Base `/api/v1/radar`: `GET plugins`; `GET|POST radars`, `PUT|DELETE radars/{id}`; `GET sources?radarId`,
`POST sources/resolve`, `POST sources`, `PUT|DELETE sources/{id}`, `POST sources/{id}/fetch`;
`GET items` (`radarId`, `sourceId`, `unread`, `saved`, `showHidden`, `skip`, `take` ≤ 100) e
`PATCH items/{id}` (`feedback` `up|down|none`, `saved`, `read`); `POST radars/{id}/digest/preview`;
`GET topics?radarId`, `POST topics`, `PUT|DELETE topics/{id}`; `POST items/{id}/notes`; `POST radars/{id}/import/youtube`. Os itens do feed trazem `topicId` e `storyId`.
