# Módulo Carreira

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** C1 a C6 construídas e conferidas no navegador; todas as etapas prontas. Iniciado em 2026-12-18. Docs do módulo: [docs/modules/career](../../modules/career/pt-BR/README.md).

## Objetivo

Um lugar para a vida profissional do usuário (empresas, cargos, salários, projetos, tecnologias,
decisões, entregas), alimentado de forma retroativa pela importação de currículos e perfis e, no dia a
dia, por um registro rápido. Dessa base saem currículos e textos de LinkedIn e GitHub, montados à mão
ou gerados pela IA sob regras de escrita reutilizáveis, e salvos como documentos com data.

## Decisões

- Nome **Carreira** (`Career`); três camadas: fatos → conquistas (STAR/XYZ) → saídas.
- O texto longo fica em **páginas do Notes ligadas** a campos curtos e estruturados (D1).
- O registro do dia a dia tem formulário, e o **Assistente/MCP criam rascunhos** revisados numa caixa de entrada (D2).
- **Salário é só histórico**: escondido pelo modo privacidade, nunca enviado à IA, sem ligação com o Finances (D3).
- **Templates HTML/CSS no front**, PDF pela impressão do navegador; documentos guardam o conteúdo estruturado (D4).
- **Uma entrada de importação** (arquivo ou texto, app ou MCP) → IA → rascunhos com sugestão de junção (D5).
- **Perfis de regras**: regras verificadas mais instruções livres, copiadas para cada documento (D6).

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| C1 | Fatos: perfil, empresas, cargos, salários, projetos, tecnologias, registro, formação | construída |
| C2 | Caixa de entrada e importação (arquivo/texto, app/MCP), rascunhos do Assistente | construída |
| C3 | Conquistas com STAR/XYZ e "Escrever com IA" | construída |
| C4 | Perfis de regras, editor de currículo, templates, verificações, PDF | construída |
| C5 | Geração e refino de currículos pela IA | construída |
| C6 | Documentos de LinkedIn e GitHub | construída |

## Resultado

Preenchido ao terminar.
