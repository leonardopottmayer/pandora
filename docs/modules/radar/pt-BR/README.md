# Módulo Radar

> Notícias e posts das fontes que o usuário segue, em feeds por tema, dentro do monolito modular do Pandora.
> **Idioma:** o inglês é a documentação primária. 🇺🇸 [English version](../README.md).
>
> **Status: R1 e R2 construídas.** R1: radares, os plugins de seguir (`rss`, `youtube`, `medium`,
> `github-releases`, `reddit`), resolver endereço, o job de busca, deduplicação, o filtro barato, as telas
> de feed, fontes e configurações, MCP. R2: relevância por IA em lotes, texto completo e qualidade
> (anti caça-clique), resumos, motivos e tags, 👍/👎 como exemplos, perfil de interesse e limites, cotas diárias. Veja o [projeto](../../../projects/2026-12-20-radar-module/README.pt-BR.md) e o [spec](../../../projects/2026-12-20-radar-module/spec.md).

Um **radar** é um feed por tema (Tech, Notícias...). Um radar segue **fontes**; cada fonte pertence a um
**plugin** que sabe transformar um endereço num feed e ler esse feed. O que uma busca traz é um **item**
(guardado uma vez por usuário, pela URL canônica) ligado a cada radar que o recebeu (**item do radar**: o
card do feed, com as marcações). Itens novos passam por um **filtro barato** (Shorts, lives, duração,
idioma, palavras bloqueadas) e palavras obrigatórias os marcam.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Radar.*` (Abstractions, Domain, Application, Persistence,
  Infrastructure, Presentation), schema `radar`, tabelas `rdr001`, `rdr002`, `rdr004`, `rdr005`. Ainda sem
  outbox e sem eventos. A Infrastructure tem os plugins, o leitor de páginas e os jobs (`RadarFetchBackgroundService`,
  `RadarScoreBackgroundService`, ambos sobre `RadarTickService`).
- **Fronteira de IA:** `ITextCompletion` (`Assistant.Abstractions`, o perfil do Assistant do próprio usuário). Só
  títulos, trechos, o perfil do radar, os títulos dos itens com 👍/👎 e o texto de um item (cortado em
  `MaxContentChars`) vão para o modelo.
- **Frontend:** `client-web/src/modules/radar` — Feed (`/radar`, `/radar/{radarId}`), Fontes
  (`/radar/{radarId}/sources`, com o diálogo de seguir) e Configurações (`/radar/{radarId}/settings`).
- **Permissões:** CRUD em `radar.radars` e `radar.sources`, mais `radar.items.read|update`, sob a flag
  `radar` (com `radar.ai` e `radar.digest` já definidas para as próximas etapas). Membros recebem `radar.*`.
- **Configuração:** `Pandora:Radar` (`RadarOptions`): dias de retenção, a chave da API do YouTube (usada a
  partir da R4), as cotas de IA (`Ai`) e o app opcional do Reddit. Nada é obrigatório na R1.
- **MCP:** `radar_list_radars`, `radar_create_radar`, `radar_update_radar`, `radar_delete_radar`,
  `radar_list_plugins`, `radar_list_sources`, `radar_follow` (recebe um endereço e adivinha o plugin),
  `radar_update_source`, `radar_unfollow`, `radar_fetch_source`, `radar_list_items`, `radar_set_feedback`,
  `radar_save_item`; tópico do guia `radar`.

## Plugins

`IRadarPlugin` (Domain) é o ponto de extensão: uma chave, os campos do formulário de seguir, `Recognizes`
(um endereço colado parece meu?), `ResolveAsync` (endereço → config, nome, ícone) e `FetchAsync` (config e
o último estado → itens e o novo estado). Um plugin novo é uma classe registrada com `AddHttpClient`.

| Plugin | Campo | Lê | Observações |
|---|---|---|---|
| `rss` | Endereço do site ou do feed | RSS 2.0, RDF, Atom | Numa página web procura o feed no `<link rel="alternate">`, senão tenta `feed/`, `rss.xml`, `atom.xml`... |
| `youtube` | Link do canal ou `@handle` | O feed Atom do canal | Shorts e lives vêm dos feeds das playlists `UUSH`/`UULV`, então são marcados sem a Data API |
| `medium` | `@usuario`, `tag/x`, publicação ou `usuario.medium.com` | Os feeds do Medium | O corpo vira texto puro |
| `github-releases` | `dono/repo` | `releases.atom` | Nome `dono/repo`, avatar do dono como ícone |
| `reddit` | `r/nome` e pontuação mínima | `hot.json` | JSON e não RSS, porque só ele tem a pontuação; posts fixados são pulados. O Reddit bloqueia leitura anônima de muitos hosts (403): configure `Pandora:Radar:Reddit:ClientId` e `ClientSecret` (um app em reddit.com/prefs/apps) para ler por `oauth.reddit.com` |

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
9. **Cotas e falhas.** Por usuário por dia UTC: `MaxRelevanceItemsPerDay` (400) e `MaxQualityItemsPerDay`
   (120); acima disso os itens esperam. Uma chamada que falha (sem perfil do Assistant, resposta ilegível) é
   tentada de novo uma vez; um item novo então vira `failed` e aparece sem nota. Com a flag `radar.ai`
   desligada nada recebe nota.

## Dados

| Tabela | Guarda |
|---|---|
| `rdr001_radar` | Nome, ícone, cor, posição, perfil de interesse, palavras obrigatórias e bloqueadas (≤30 cada), limites de IA, configuração do digest, histórias, briefing, fatia de descoberta, arquivado em |
| `rdr002_source` | Radar (apagada com ele), plugin, nome, ícone, config (jsonb), filtros (jsonb), entrega (`now`, `digest`, `feed`), intervalo (15–1440 min), status (`active`, `paused`, `failing`), estado da busca, última busca, último erro, falhas, primeira busca |
| `rdr004_item` | Por usuário e hash da URL canônica (único): plugin, URL, título, autor, publicado em, trecho, conteúdo, miniatura, extra (duração, short, live, pontos, comentários, idioma) |
| `rdr005_radar_item` | Radar e item (par único), fonte (vira nula ao deixar de seguir), status (`new`, `filtered`, `scored`, `failed`), motivo do filtro, obrigatório, relevância, qualidade, resumo, motivos, tags, feedback (`up`, `down`), salvo, lido em, tentativas, nota em, qualidade em |

Excluir um radar o arquiva e pausa as fontes. Deixar de seguir apaga a fonte; os itens ficam.

## API

Base `/api/v1/radar`: `GET plugins`; `GET|POST radars`, `PUT|DELETE radars/{id}`; `GET sources?radarId`,
`POST sources/resolve`, `POST sources`, `PUT|DELETE sources/{id}`, `POST sources/{id}/fetch`;
`GET items` (`radarId`, `sourceId`, `unread`, `saved`, `showHidden`, `skip`, `take` ≤ 100) e
`PATCH items/{id}` (`feedback` `up|down|none`, `saved`, `read`).
