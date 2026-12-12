# Quadros: diagramas de sequência

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** concluído (2026-12-11) na `feat/whiteboards-rebuild`.

Diagramas de sequência UML num quadro: participantes lado a lado, suas linhas de vida descendo, as mensagens entre eles
em ordem, barras de ativação, fragmentos combinados (`alt`, `opt`, `loop`, `par`) e notas. Um item `sequence` guarda
o diagrama inteiro e o quadro o monta, então ele fica sempre alinhado e um agente o escreve como dados simples.

## Decisões (2026-12-11)

| # | Decisão | Escolha |
|---|---|---|
| D1 | Como modelar | **Um item só**: participantes, passos e fragmentos no `data`; o quadro monta. As mensagens não se arrastam à mão: a ordem muda no painel. |
| D2 | Primeira versão | **Completa**: participante e ator; mensagens síncrona, assíncrona, retorno e para si mesmo; ativações calculadas; `alt`/`opt`/`loop`/`par` com rótulos e ramos `else`; notas; um template no pacote `uml`. |
| D3 | Onde editar | **Canvas + painel**, como nas tabelas de banco: nomes e textos no quadro (Enter adiciona a próxima mensagem), tipos, ordem e fragmentos no painel lateral. |

## O item

O formato está na [versão em inglês](README.md#the-item), com um exemplo.

- `participants`: 1 a 20, cada um `{ id, name, kind }`; `kind` é `participant` (uma caixa, o padrão) ou `actor` (um
  boneco). Ids têm de 1 a 40 letras, dígitos, `-` ou `_`, únicos no item.
- `steps`: até 200, em ordem. Uma mensagem (`sync`, `async`, `reply`) vai `from` um participante `to` outro ou a ele
  mesmo; uma `note` fica sobre `from`, ou vai de `from` a `to`. `text` é texto simples, até 200 caracteres.
- `fragments`: até 50, cada um `{ id, kind, label?, from, to, branches? }`: `kind` é `alt`, `opt`, `loop` ou `par`;
  `from` e `to` são o primeiro e o último passo que ele contém; `branches` (`alt` e `par`) são `{ step, label? }`,
  cada um começando uma parte nova num passo depois de `from` e até `to`.
- A largura distribui os participantes por igual; a altura segue os passos.
- As ativações são calculadas: uma mensagem `sync` abre uma no destino, e o próximo `reply` dele fecha a mais recente.

## Etapas

| Etapa | O quê |
|---|---|
| S1 | Backend: o tipo `sequence` e suas validações; testes; guia do MCP. |
| S2 | Canvas: o desenho, a ferramenta na barra, nomes e textos editados no lugar, Enter adiciona uma mensagem. |
| S3 | Painel: participantes, passos (tipo, de, para, ordem) e fragmentos. |
| S4 | Um template "Sequence diagram" no pacote `uml`, os docs estáveis e a checagem no navegador. |

## Resultado

S1–S4 construídos. Um quadro abre um item `sequence` na altura que os passos pedem, então um template ou um agente
não precisam acertar o `h`. Docs alterados: [visão geral](../../modules/whiteboards/pt-BR/overview.md#tipos-de-item),
[modelo de dados](../../modules/whiteboards/pt-BR/data-model.md),
[status da implementação](../../modules/whiteboards/pt-BR/implementation-status.md).
