# Módulo Estudos

[Projetos](../README.pt-BR.md) · [English](README.md) · [Spec](spec.md)

> **Status:** E3 construída (falta conferir no navegador). Iniciado em 2026-12-13.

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
| E2 | Geração de cards pela IA a partir das páginas, rascunhos, páginas alteradas | construída |
| E3 | Correção de respostas escritas pela IA, trecho da fonte ao errar | construída |
| E4 | Lembrete diário pelo Channels, configurações | planejada |
| E5 | Árvore de assuntos e trilhas, próximos assuntos sugeridos | planejada |

## Notas da E1

- A porta do Notes é uma leitura só (`ReadAsync`); o texto das páginas vem na E2 (spec §5.2).
- Resposta curta e explicar usam `exact` e `self` até o corretor `ai` chegar na E3.
- Trocar o método de um tópico sempre reprocessa o histórico inteiro; `stu006`/`stu007` (gerações e
  versões de página) ficam para a E2.

## Notas da E2

- Páginas longas são divididas nos títulos pelo Estudos (§7); o resumo de página do Notes recusa páginas
  com mais de 32.000 caracteres em vez de dividir, então o "como o Notes faz" da spec estava errado e foi
  corrigido.
- Uma página só conta como vista quando se gera cards dela ou quando o usuário marca como vista (decisão:
  editar ou revisar um card da página não conta).
- Depois de gerar, a tela abre os rascunhos do tópico.
- A faixa de páginas alteradas oferece "gerar do que mudou" e "marcar como vistas"; abrir os cards de uma
  página só espera um filtro por página na aba Cards.
- `stu007_settings` fica para a E4, que é a primeira etapa que precisa dela.

## Notas da E3

- Resposta curta tenta a comparação exata primeiro e só chama o Assistente quando erra (decisão).
- O trecho no `again` são os blocos do card; card escrito à mão mostra só o link da página (decisão).
  Escolher blocos para cards escritos à mão com a IA ficou de fora.
- Quando o corretor falha, a tela avisa e o usuário avalia sozinho (decisão); o `check` traz
  `graderFailed`.
- A chave `ai` vale para todo card de resposta curta e explicar sem corretor definido, inclusive os
  criados antes da E3.
- O `StudyCatalog` virou scoped, porque o corretor `ai` usa o Assistente por requisição.

## Resultado

Preenchido ao terminar.
