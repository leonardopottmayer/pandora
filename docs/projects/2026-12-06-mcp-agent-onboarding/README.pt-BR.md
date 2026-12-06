# Onboarding de agentes no MCP (P5)

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.pt-BR.md)

> **Status:** planejado. Início em 2026-12-06.

## Objetivo

Conectar um agente ao Pandora é um copiar e colar, e o agente sabe usar bem as tools desde o primeiro
pedido.

## Decisões

- Um **plugin** do Claude Code neste repositório, que também é o marketplace, levando a configuração do
  servidor MCP e a skill.
- O plugin lê a URL e a chave de duas variáveis de ambiente, `PANDORA_URL` e `PANDORA_API_KEY`; nada
  secreto ou específico de ambiente é commitado.
- **Uma skill `pandora`** com as regras comuns e uma referência por módulo, lida só quando precisa.
- O **Conectar agente** fica no modal do segredo da chave (comandos preenchidos para chaves de agente),
  mais um botão na página de chaves com a chave de exemplo.
- Arquivos são anexados com `curl` nos endpoints REST de upload que já existem, ensinado pela skill; sem
  tool de upload no MCP. Só funciona com o plugin.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| S1 | Marketplace, plugin, `.mcp.json` | planejada |
| S2 | Skill e as sete referências de módulo | planejada |
| S3 | Abas do Conectar agente no web | planejada |
| S4 | Docs estáveis | planejada |

## Resultado

Preenchido ao terminar.
