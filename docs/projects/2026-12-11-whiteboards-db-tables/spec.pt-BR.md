# Quadros: tabelas de banco de dados — spec

[README](README.pt-BR.md) · [English](spec.md)

## Objetivo

Desenhar um modelo de banco de verdade num quadro: tabelas com colunas tipadas e suas restrições, e os
relacionamentos entre elas, legível de relance e completo o bastante para entregar a quem escreve o DDL. Fora do
escopo: gerar SQL, ler um banco ao vivo, converter tipos entre dialetos, colunas de view a partir de uma consulta,
triggers, sequences e stored procedures.

## O item tabela (`dbtable`)

Um item com caixa (`x`, `y`, `w`, `h`), nunca um contêiner. A altura acompanha as linhas (como a da tabela comum); a
largura é do usuário.

```json
{
  "type": "dbtable",
  "data": {
    "name": "order",
    "schema": "sales",
    "comment": "One customer order.",
    "columns": [
      { "id": "c1", "name": "id", "type": "bigint", "pk": true, "identity": true },
      { "id": "c2", "name": "customer_id", "type": "bigint", "nn": true },
      { "id": "c3", "name": "code", "type": "varchar(20)", "nn": true, "uk": true },
      { "id": "c4", "name": "total", "type": "numeric(12,2)", "nn": true, "default": "0", "check": "total >= 0" },
      { "id": "c5", "name": "note", "type": "text", "comment": "Free text from the customer." }
    ],
    "uniques": [{ "id": "u1", "name": "uq_order_customer_code", "columns": ["c2", "c3"] }],
    "checks": [{ "id": "k1", "name": "ck_order_total", "expression": "total >= 0" }],
    "indexes": [{ "id": "i1", "name": "ix_order_customer", "columns": ["c2"], "unique": false }],
    "style": { "fill": "blue" }
  }
}
```

- **Coluna** — `id` (estável, para as referências sobreviverem a renomeações), `name`, `type` (texto livre, como
  `varchar(120)`) e as marcas `pk`, `nn` (NOT NULL; coluna de PK é sempre NOT NULL), `uk` (única sozinha), `identity`
  (autoincremento), mais `default`, `check` e `comment` como texto. Várias colunas `pk` formam uma chave composta.
- **FK nunca é gravada na coluna**: uma coluna é FK quando uma referência a cita. Assim, remover a referência deixa
  uma coluna comum, e o selo não tem como discordar das linhas.
- **Na tabela:** `uniques` (chaves nomeadas sobre várias colunas), `checks` (expressões nomeadas) e `indexes`
  (nomeados, sobre colunas em ordem, `unique` ou não). Os nomes são opcionais.
- `schema` e `comment` são opcionais; `style.fill` colore o cabeçalho.

## Relacionamentos (`reference` num conector)

Um relacionamento é um conector entre duas tabelas cujo `data.reference` diz quais colunas apontam para quais:

```json
{
  "type": "connector",
  "data": {
    "from": { "item": "<child table>", "anchor": "auto" },
    "to": { "item": "<parent table>", "anchor": "auto" },
    "routing": "elbow",
    "reference": {
      "columns": [{ "from": "c2", "to": "p1" }],
      "name": "fk_order_customer",
      "onDelete": "restrict",
      "onUpdate": "no-action"
    }
  }
}
```

- `columns` liga colunas do filho a colunas do pai (várias numa chave composta); a linha sai da linha da primeira
  coluna do filho e chega na linha da primeira coluna do pai, pelo lado voltado para a outra tabela.
- **Deduzido das colunas, nunca gravado:**
  - Ponta do pai: um (`er-one`) quando todas as colunas da FK são NOT NULL; senão, zero ou um (`er-zero-one`).
  - Ponta do filho: um (`er-zero-one`) quando as colunas da FK são únicas sozinhas (UK, uma chave única ou a PK
    inteira); senão, muitos (`er-zero-many`).
  - Identificador (linha cheia) quando as colunas da FK fazem parte da PK do filho; não identificador (tracejada)
    nos outros casos.
- `onDelete` / `onUpdate`: `no-action` (padrão), `restrict`, `cascade`, `set-null`, `set-default`. `name` é
  opcional.
- Excluir uma coluna tira os pares dela; uma referência sem par some. Excluir uma tabela leva as referências (como
  qualquer conector preso). Excluir uma referência mantém as colunas da FK, agora colunas comuns.

## O dialeto do quadro

`board.dialect`: `postgresql` (padrão), `mysql`, `sqlserver`, `oracle`, `sqlite`. Só alimenta as sugestões de tipo
(os tipos usuais de cada dialeto, com um marcador de parâmetro onde houver, como `varchar(n)`); trocá-lo nunca
reescreve tipos. É escolhido no painel da tabela e salvo com o documento.

## No quadro (T2)

- Cabeçalho: o nome (`schema.nome` quando há schema) sobre a cor do cabeçalho; as linhas embaixo.
- Uma linha por coluna: um selo de chave (chave dourada para PK, chave com elo para FK, as duas para PK que também é
  FK), o nome (em negrito quando NOT NULL), o tipo à direita em cor mais apagada e pequenas marcas depois: `UK`, `AI`
  (identity), `CK` (check), `DF` (default). As linhas de uma coluna FK pegam o selo das referências.
- Dois cliques num nome ou tipo editam ali mesmo (texto simples). Enter na última linha adiciona uma coluna; Tab vai
  nome → tipo → nome da linha seguinte.
- A barra da seleção: adicionar coluna, remover a coluna em edição, subir ou descer, ligar PK, NN e UK, abrir o
  painel.
- Abaixo de zoom 0,3 as linhas viram barras, como os outros textos.

## O painel (T3)

Abre à direita quando uma tabela (ou uma referência) está selecionada, por um botão da barra ou dois cliques no
cabeçalho:

- **Tabela:** nome, schema, comentário, cor do cabeçalho; o dialeto do quadro.
- **Colunas:** uma linha cada, arrastável para reordenar: nome, tipo (autocompletar com os tipos do dialeto, texto
  livre permitido), caixas PK, NN, UK, AI, default, check e comentário; adicionar e remover.
- **Chaves únicas, checks, índices:** adicionar, nomear, escolher colunas (em ordem num índice), remover.
- **Uma referência**, quando selecionada: o nome, os pares de colunas (coluna do filho → coluna do pai), on delete,
  on update; a cardinalidade e o identificador deduzidos aparecem só para leitura.

Toda mudança passa pelos comandos do motor, então desfazer, salvamento automático e histórico funcionam como em
qualquer edição.

## Desenhar relacionamentos (T4)

- Com a ferramenta de conector (ou arrastando da borda de uma linha), arrastar de uma tabela para outra cria uma
  referência do **filho** (onde começa) para o **pai** (onde termina).
- Solto numa **coluna** do pai, essa coluna é o alvo; solto na tabela, a PK dela é.
- Se o arrasto começou numa **coluna** do filho, essa coluna é a FK (um par, até o alvo). Se começou na tabela,
  novas colunas FK são criadas no filho, uma por coluna alvo: com nome `<pai>_<coluna>` (`customer_id`), o mesmo
  tipo (o tipo `serial`/`identity` vira o inteiro simples correspondente), NOT NULL — tudo num só passo de desfazer.
- Um conector entre tabelas feito antes disso (sem `reference`) continua um conector comum.

## MCP

Nenhuma tool nova: agentes criam tabelas e referências com `whiteboards_add_items` / `_update_items` no formato
acima, e o tópico `whiteboards` do guia descreve isso com um exemplo. O backend valida:

- `dbtable`: nome obrigatório; colunas com ids e nomes únicos, marcas conhecidas, textos dentro dos limites; uniques,
  checks e índices citando colunas existentes.
- `reference`: só num conector entre duas `dbtable`; as colunas de cada par existem na tabela certa; ações
  conhecidas.
- `board.dialect`: um dos cinco.

## Etapas e aceite

| Etapa | Pronta quando |
|---|---|
| T1 | O documento aceita tabelas, referências e o dialeto, e recusa os errados com erro claro (testes unitários); excluir uma coluna pelo MCP tira os pares dela; o guia mostra um exemplo com duas tabelas. |
| T2 | Uma tabela pode ser colocada pela barra, renomeada, ganhar colunas e tipos no quadro, e os selos mostram PK/FK/UK/NN/AI/CK/DF; salva e recarrega. |
| T3 | Todo campo do painel vai e volta; dá para criar uniques, checks e índices sobre colunas; o dialeto muda as sugestões. |
| T4 | Arrastar do filho para o pai cria a FK e a linha; pontas e tracejado acompanham ao vivo NOT NULL, UK e PK; excluir uma coluna ou tabela limpa as referências. |
| T5 | Um template "Modelo de banco" num pacote, os docs estáveis atualizados e tudo checado no navegador. |
