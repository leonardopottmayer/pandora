# Módulo Estudos

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** E1 construída (falta conferir no navegador). Iniciado em 2026-12-13.

## Objetivo

Ajudar o usuário a aprender e a guardar o que aprende: o material de estudo fica em páginas do Notes,
agrupadas em assuntos, que viram cards que voltam com o tempo por repetição espaçada, com IA para
propor cards e corrigir respostas escritas.

## Decisões

- Nome **Estudos** (`Study`), em vez de `Learning` ("Aprendizado").
- **O Notes é dono do conteúdo.** O Estudos só referencia páginas e pastas; as páginas são criadas no
  Notes, no espaço e na pasta que o usuário escolher (um espaço "Estudos" sugerido, nunca travado).
- **As fontes de um assunto decidem o que é lido**: pastas do Notes (páginas novas entram sozinhas) ou
  páginas avulsas. Tags podem vir depois.
- **FSRS primeiro, não FSRS só.** Método de revisão, tipo de card e corretor são pontos de extensão
  escolhidos por chave; o método é definido por assunto e pode ser trocado refazendo o histórico de
  respostas, que nunca é apagado.
- Quatro tipos de card para começar: pergunta e resposta, múltipla escolha, resposta curta, explicar com
  as próprias palavras.
- **A IA propõe, o usuário decide**: cards gerados são rascunhos; notas da IA são sugestões que o usuário
  confirma.
- A IA passa pelo `ITextCompletion` do Assistant; os lembretes, pelo Channels.

## Etapas

| Etapa | O quê | Estado |
|---|---|---|
| E1 | Assuntos, fontes, cards manuais, FSRS, Hoje e a sessão de revisão, MCP | construída |
| E2 | Geração de cards pela IA a partir das páginas, rascunhos, páginas alteradas | planejada |
| E3 | Correção de respostas escritas pela IA, trecho da fonte ao errar | planejada |
| E4 | Lembrete diário pelo Channels, configurações | planejada |
| E5 | Árvore de assuntos e trilhas, próximos assuntos sugeridos | planejada |

## Notas da E1

- A porta do Notes é uma leitura só (`ReadAsync`); o texto das páginas vem na E2 (spec §5.2).
- Resposta curta e explicar usam `exact` e `self` até o corretor `ai` chegar na E3.
- Trocar o método de um tópico sempre reprocessa o histórico inteiro; `stu006`/`stu007` (gerações e
  versões de página) ficam para a E2.

## Resultado

Preenchido ao terminar.
