# Módulo Radar

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** R1 a R5 construídas (R5 em parte: fontes sugeridas, cards no Estudos e newsletters não construídos). Substitui o plano de produto de 2026-11-07 (removido; está no histórico do git). A descrição estável é o [README do módulo](../../modules/radar/pt-BR/README.md).

## Objetivo

Trazer ao usuário o que vale ler ou assistir (lançamentos de tecnologia, posts do Medium sem
caça-clique, vídeos novos dos canais seguidos, as notícias) sem curadoria manual: radares com fontes
seguidas e temas de busca, uma IA que dá nota de relevância e de qualidade, e entrega na hora, no digest
ou só no feed.

## Decisões

- **Só conteúdo para ler**; o contrato de plugin tem um tipo de saída para um plugin de API/métrica entrar depois (D1).
- **Vários radares**, cada um com fontes, temas, perfil de interesse e digest próprios (D2).
- **IA em dois passos**: relevância pelo título e resumo; texto completo e nota de qualidade (anti-slop) só para os relevantes (D3).
- **Tech de ponta a ponta primeiro**, depois temas e notícias (D4).
- **Busca no YouTube com uma chave de API do Pandora**; importar inscrições pelo OAuth do Integrations depois (D5).

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| R1 | Radares, plugins de seguir, busca, deduplicação, filtro barato, telas de feed e fontes | feita |
| R2 | Relevância, texto completo, qualidade, feedback, limites | feita |
| R3 | Modos de entrega, aviso na hora, digest por radar, botões no Telegram | feita |
| R4 | Temas e plugins de busca, sites de notícia, histórias, briefing do dia | feita |
| R5 | Descoberta, fontes sugeridas, aba Lançamentos, ligação com Notes/Estudos, newsletters, inscrições do YouTube | feita em parte: descoberta, Lançamentos, salvar no Notes, importar do YouTube; não construídos: fontes sugeridas, cards no Estudos (pela página do Notes), newsletters |

## Resultado

Preenchido ao terminar.
