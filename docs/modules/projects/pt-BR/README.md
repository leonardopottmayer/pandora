# Módulo Projects

> Gestão de trabalho no espírito do Azure Boards e do Jira dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: construído** — J1–J6, as ferramentas do Assistant da J7 e o redesenho das telas; o que pode vir depois
> está em [Ideias futuras](implementation-status.md#ideias-futuras). Veja o
> [projeto](../../../projects/2026-12-06-projects-module/README.pt-BR.md) e a [spec](../../../projects/2026-12-06-projects-module/spec.pt-BR.md).

Um projeto tem uma chave (`PAN`) e um processo copiado de um template: níveis de backlog, tipos de item
com os pais permitidos e os estados do workflow de cada tipo. Os itens são numerados por projeto
(`PAN-12`), ficam sob um pai de tipo permitido (épico › feature › história › tarefa) e têm discussão,
arquivos e o histórico de cada mudança.

## Documentação

- [Visão geral](overview.md) — conceitos, regras e telas.
- [Modelo de dados](data-model.md) — schema `projects`, tabelas `prj001`–`prj024`.
- [Referência da API](api-reference.md) — endpoints REST e tools MCP.
- [Status de implementação](implementation-status.md) — o que a J1 construiu e o que falta.

## Fatos rápidos

- **Backend:** `Pottmayer.Pandora.Modules.Projects.*`, schema `projects`.
- **Frontend:** `client-web/src/modules/projects` — a lista de projetos, a árvore de itens e o drawer do item.
- **Permissões:** `projects.projects.*` e `projects.items.*` (comentários e anexos usam
  `projects.items.update`), sob a feature flag `projects`; o papel member recebe `projects.*`.
- **Dentro de um projeto**, decide o papel no projeto: admin, member ou reader ([Visão geral](overview.md#papéis)).
