# OData (P3)

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** planejado. Início em 2026-12-06.

## Objetivo

Todos os dados do usuário no Pandora legíveis por OData: Excel e Power BI montam relatórios com uma
chave de API, e agentes e scripts fazem consultas livres. Só leitura.

## Decisões

- Dentro do backend atual, em `/api/odata/{módulo}`; todo módulo com dados do usuário, Finances primeiro.
- Cada conjunto exige a permissão de leitura que já existe para o assunto; `$expand` exige também a do
  conjunto juntado; sem ligação entre módulos; sem permissão por tabela.
- Permissão nova `identity.odata.read` no papel padrão (o Admin nega por usuário); uma flag global do
  Admin desliga o OData.
- A chave vem como `X-Api-Key` ou como senha do Basic, Basic só em `/api/odata`; nunca na URL.
- Limites: 1.000 linhas por página, `$expand` com 2 níveis, 30 s por consulta.
- Segredos (credenciais, tokens, hashes) e tabelas técnicas nunca são expostos; Identity, Admin,
  Assistant e Arquivos ficam de fora.
- O Tars ganha `Pottmayer.Tars.Web.OData` (limites, checagem do `$expand`) e Basic com chave no esquema
  de chave de API.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| O0 | Pacote do Tars e Basic com chave; release | planejada |
| O1 | Infra no Pandora e Finances | planejada |
| O2 | Goals | planejada |
| O3 | Agenda | planejada |
| O4 | Notes | planejada |
| O5 | Communications | planejada |
| O6 | Channels e Integrations | planejada |
| O7 | Projects e Whiteboards (conjuntos adiados nos projetos deles) | planejada |
| O8 | Docs estáveis | planejada |

## Resultado

Preenchido ao terminar.
