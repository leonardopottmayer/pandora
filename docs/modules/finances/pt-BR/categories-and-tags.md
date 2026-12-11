# Categorias e tags

[← Voltar ao índice](README.md) · Aggregates: `SystemCategory`, `UserCategory`, `Tag`, `TagLink` · Tabelas: `fin002`, `fin003`, `fin004`, `fin005`

---

## Categorias

Há **duas dimensões de categorização independentes** (decisão de design D5). Um lançamento pode ter
uma categoria de sistema **e** uma do usuário ao mesmo tempo — análises podem cruzar as duas.

### Categorias do sistema (`fin002_system_category`)

- **Mantidas pelo sistema, seed, globais** — iguais para todos os usuários, sem `user_id`.
- **Hierárquicas, 2 níveis** (pai → filho) via `parent_category_id`.
- Tipadas por `transaction_nature` (`expense` | `income`).
- Cada uma tem `code` único global, mais `color`, `icon`, `display_order`, `is_active` e `is_other`
  (o filho fallback do grupo, ex.: "Outras moradia").
- Atualizadas por migration sem tocar nos dados do usuário. `created_by NULL` marca linhas de seed.
- **Somente-leitura para o usuário** — expostas via `GET /categories/system` (árvore; filtro por
  `nature`, `includeInactive`). Lidas via `ISystemCategoryReader`; sem comportamento/aggregate.

O seed cobre a taxonomia comum de finanças pessoais: grupos de despesa (Moradia, Alimentação,
Transporte, Saúde, Educação, Cuidados Pessoais, Família, Compras, Entretenimento, Viagem, Despesas
Financeiras, Assinaturas, Despesas de Trabalho, Pets, …) e grupos de receita (Renda Principal, Renda
de Investimentos, Renda de Vendas, Renda de Apoio, …), cada um com um conjunto de filhos incluindo um
fallback `is_other`. Códigos de sistema específicos referenciados pelo app incluem
`credit-card-payment` (usado em pagamentos de fatura).

Migrações posteriores acrescentam filhos mais específicos, cada um antes do fallback do grupo:
Telecom (internet, celular, fixo), contabilidade, hospedagem e suplementos (2026-06); e, a partir da
classificação de faturas reais de cartão, IOF internacional (`foreign-transaction-tax`) e
refinanciamento de fatura em Despesas Financeiras, ferramentas de IA, domínios e segurança e
privacidade (VPN, gerenciador de senhas, antivírus) em Assinaturas, padaria e bebidas em
Alimentação, acessórios de eletrônicos, consertos e relojoaria e joalheria em Compras, streaming de
música e festas e comemorações (formaturas, aniversários, casamentos) em Entretenimento, e descontos
em Receitas Diversas (2026-12). O código `streaming` foi renomeado para "Video Streaming" no lugar,
então os lançamentos nele continuam com o mesmo sentido.

### Categorias do usuário (`fin003_user_category`)

- CRUD completo, escopado a `user_id`.
- **Hierárquicas, 2 níveis**: um filho não pode ter filho; a `transaction_nature` do filho deve ser
  igual à do pai.
- Nome único por `(user_id, name, parent_category_id)`.
- **Desativação não destrutiva** (`is_active`): desativar uma categoria nunca quebra lançamentos
  existentes (a FK permanece); ela só some de *novos* lançamentos.
- API `/categories`: `GET` (listar), `POST`, `PUT {id}`, `POST {id}/activate`, `POST {id}/deactivate`.

Auditoria: `category.created`, `category.updated`, `category.activated`, `category.deactivated`.

### Tela de categorias

A página segue os padrões compartilhados: cabeçalho e ação Nova categoria, seguidos das abas Minhas
categorias e Categorias do sistema. Cada aba preserva sua busca, filtro de natureza e grupos abertos.
A busca ignora acentos e maiúsculas, mantém o pai de uma subcategoria encontrada e abre os grupos
correspondentes; encontrar o pai inclui seus filhos. Limpar filtros atua apenas na aba atual.

As duas abas usam linhas hierárquicas compactas, com natureza abaixo do nome e contagem incluindo
subcategorias no rodapé. Linhas pessoais abrem a edição e oferecem Editar e Ativar/Desativar num
menu identificado pelo nome; inativas aparecem quando solicitadas, com uma tag Inativa. As linhas
do sistema são apenas para consulta. No desktop, o painel tem rolagem interna e cabeçalho fixo;
no celular, a página rola sem transbordamento horizontal. Carregamento e estado vazio ficam no painel.

O formulário põe nome primeiro, natureza e categoria principal opcional lado a lado em telas maiores,
e ordem de exibição em Mais opções (aberto ao editar uma ordem diferente de zero). Trocar a natureza
limpa a categoria principal selecionada. Natureza e categoria principal continuam imutáveis após o
cadastro. Contratos de API e regras de hierarquia permanecem iguais.

## Tags (`fin004_tag` / `fin005_tag_link`)

- **Rótulos livres** do usuário: `name` (único por usuário), `color`.
- **Vínculo polimórfico** (`TagLink`): uma tag pode se atrelar a qualquer um destes `entity_type`:
  `account`, `card`, `card-statement`, `transaction`, `recurring-transaction`, `pending-transaction`.
- Sem FK física no `entity_id` (polimórfico) — a aplicação valida que a entidade-alvo existe e
  pertence ao usuário. O trio `(tag_id, entity_type, entity_id)` é único (sem vínculo duplicado).
- Excluir uma tag **cascateia** seus vínculos (`ON DELETE CASCADE`), auditado.
- Filtrável em listagens (ex.: `GET /transactions?tags=`).

### Tela de etiquetas

A lista compacta segue os padrões compartilhados: cabeçalho, ação Nova etiqueta, busca por nome
sem distinguir acentos, menus identificados por linha e contagem no rodapé. Clicar na linha abre
a edição. Nomes usam as cores de texto do tema; uma amostra com borda mostra a cor escolhida para
que etiquetas brancas ou amarelas continuem legíveis. Excluir pede confirmação com o nome e avisa
que os vínculos serão removidos.

O formulário mantém nome e cor opcional visíveis, oferece Escolher cor e Limpar cor e mostra uma
prévia conforme os valores mudam. Limpar a cor envia `null`. No desktop, o painel tem rolagem
interna e cabeçalho fixo; no celular, a página rola sem transbordamento horizontal. Lista vazia e
busca sem resultados têm mensagens diferentes. Contratos de API permanecem iguais.

### Aplicar etiquetas

As páginas de conta, cartão e fatura e o painel do lançamento têm um seletor de etiquetas que salva
assim que a seleção muda (`EntityTags`). As listas de contas e cartões, e "Mais filtros" na lista de
lançamentos, filtram por etiqueta (qualquer uma das escolhidas).

### API

| Método | Rota | Propósito |
|---|---|---|
| GET / POST / PUT / DELETE | `/tags`, `/tags/{id}` | CRUD |
| GET | `/tags/{id}/links` | Vínculos de uma tag |
| GET | `/tags/entities/{entityType}/{entityId}` | Ids das tags de uma entidade |
| POST | `/tags/{id}/links` | Adicionar vínculo |
| DELETE | `/tags/{id}/links/{entityType}/{entityId}` | Remover vínculo |
| PUT | `/{entity}/{id}/tags` | Substituir o conjunto inteiro de tags de uma conta/cartão/fatura/lançamento |

Auditoria: `tag.created/updated/deleted/linked/unlinked`.
