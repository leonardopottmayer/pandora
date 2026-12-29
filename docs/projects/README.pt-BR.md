# Projetos

[Índice da documentação](../README.md) · [English](README.md)

Uma pasta para cada trabalho que planejamos e construímos: a spec, as decisões e qualquer material
extra. A pasta de um projeto é o **registro do que foi decidido e feito naquele momento**, não a
descrição de como o Pandora funciona hoje. Esse é o papel das docs estáveis ([módulos](../modules),
[arquitetura](../architecture/pt-BR)), que todo projeto atualiza ao terminar. Um projeto de um ano atrás
pode não bater mais com o código; as docs estáveis precisam bater.

## Projetos

Do mais antigo ao mais novo.

| Início | Projeto | Status | Resumo |
|---|---|---|---|
| 2026-12-06 | [Onboarding de agentes no MCP: a tool de guia](2026-12-06-mcp-agent-onboarding/README.pt-BR.md) | concluído | Tool MCP `pandora_guide` com tópicos, e instruções do servidor apontando para ela. |
| 2026-12-06 | [Exposição à internet](2026-12-06-internet-exposure/README.pt-BR.md) | pausado | Pandora acessível por HTTPS via Cloudflare Tunnel (fase 2 do homelab); necessário para o OAuth de agentes (P6). |
| 2026-12-06 | [OData (P3)](2026-12-06-odata/README.pt-BR.md) | planejado | Todos os dados do usuário só leitura por OData em `/api/odata`, para Excel/Power BI e consultas livres; permissões de leitura existentes mais `identity.odata.read`. |
| 2026-12-06 | [Quadros (Whiteboards)](2026-12-06-whiteboards/README.pt-BR.md) | planejado | Quadro branco nosso, do zero em Canvas 2D: formas, post-its, rich text, conectores, exportação; código → quadro na sintaxe de fluxograma do Mermaid; tools MCP. |
| 2026-12-06 | [Módulo Projects](2026-12-06-projects-module/README.pt-BR.md) | concluído | Gerenciador de trabalho como o Azure Boards: projetos, tipos e workflows próprios, backlogs, sprints, boards com colunas aninhadas; J1–J6 e o Assistant da J7 construídos. |
| 2026-12-11 | [Quadros: tabelas de banco](2026-12-11-whiteboards-db-tables/README.pt-BR.md) | concluído | Modelagem de banco num quadro: tabelas com colunas tipadas e restrições, chaves, checks, índices, relacionamentos coluna a coluna com pé de galinha; um dialeto por quadro. |
| 2026-12-11 | [Quadros: templates do sistema](2026-12-11-whiteboards-system-templates/README.pt-BR.md) | concluído | 22 quadros prontos nos pacotes do sistema, um por tipo de diagrama que o quadro desenha, na galeria de novo quadro. |
| 2026-12-11 | [Quadros: diagramas de sequência](2026-12-11-whiteboards-sequence-diagrams/README.pt-BR.md) | concluído | Diagramas de sequência UML como um item montado pelo quadro: participantes, linhas de vida, mensagens, ativações, fragmentos e notas. |
| 2026-12-11 | [Quadros: gráficos](2026-12-11-whiteboards-charts/README.pt-BR.md) | concluído | Gráficos de coluna, barra, linha, área, pizza e rosca como um item desenhado a partir de números digitados ou colados. |
| 2026-12-11 | [Quadros: importação (W6)](2026-12-11-whiteboards-import/README.pt-BR.md) | concluído | Fluxograma, sequência, classe e ER do Mermaid e arquivos draw.io como itens do quadro, organizados com o MSAGL; um diálogo, um endpoint e uma tool MCP. |
| 2026-12-11 | [Quadros: paridade com o Miro](2026-12-11-whiteboards-miro-parity/README.pt-BR.md) | concluído | Tudo o que o Miro tem e os quadros não, em seis ondas: básico do quadro, templates, pacotes, registros com visões, formatos novos, importação. |
| 2026-12-11 | [Quadros: básico do quadro (W1)](2026-12-11-whiteboards-canvas-basics/README.pt-BR.md) | concluído | Adição rápida, encaixe com guias, copiar/colar estilo, saltos de linha, fundo e vista inicial, links entre itens, modos da caneta. |
| 2026-12-11 | [Quadros: pacotes (W3)](2026-12-11-whiteboards-packs/README.pt-BR.md) | concluído | Fluxograma, BPMN e UML mais completos; pacote de wireframe; pacotes de ícones AWS, Azure, Google Cloud e Kubernetes com aba Nuvem e um template de arquitetura cada. |
| 2026-12-11 | [Quadros: formatos (W5)](2026-12-11-whiteboards-formats/README.pt-BR.md) | concluído | Camadas, adesivos Twemoji, itens `doc`, `slide`, `journey` e `storymap`, notas do apresentador, um pacote de apresentações. |
| 2026-12-11 | [Quadros: registros com visões (W4)](2026-12-11-whiteboards-records/README.pt-BR.md) | concluído | Um item `records` mostrado como tabela, kanban, linha do tempo ou matriz 2×2; arrastes no quadro; painel lateral com colar de planilha; três templates. |
| 2026-12-11 | [Quadros: templates de oficina (W2)](2026-12-11-whiteboards-workshop-templates/README.pt-BR.md) | concluído | 60 templates em cinco pacotes novos (reuniões e retrospectivas, ideação, pesquisa, ágil, estratégia); busca e filtro por pacote na galeria. |
| 2026-12-12 | [Quadros: organização](2026-12-12-whiteboards-organization/README.pt-BR.md) | concluído | Pastas com subpastas para os quadros, categorias na galeria, miniaturas sob demanda, a barra em grupos. |
| 2026-12-13 | [Módulo Estudos](2026-12-13-study-module/README.pt-BR.md) | planejado | Páginas do Notes agrupadas em assuntos viram cards revisados por repetição espaçada (FSRS primeiro, trocável), com IA para propor cards e corrigir respostas. |
| 2026-12-15 | [Passkeys](2026-12-15-passkeys/README.pt-BR.md) | planejado | Entrar com passkey (Face ID, Windows Hello, Bitwarden), sugerida pelo navegador; WebAuthn no tars para .NET e Node, abstrações mais adaptadores por biblioteca; dispensa o TOTP. |
| 2026-12-15 | [Biblioteca](2026-12-15-library/README.pt-BR.md) | em andamento | Uma biblioteca no Files para todo arquivo que o Pandora guarda: pastas, tags, busca; Notes, Finances, Projects e Quadros referenciam arquivos da biblioteca em vez de guardá-los; depois uma cópia para um disco pelo Desktop. |
| 2026-12-16 | [Leitor de recibos](2026-12-16-receipt-reader/README.pt-BR.md) | em revisão | A foto ou PDF de um recibo vira despesa na Caixa de entrada lida por IA, com o recibo anexado; leitura automática desligada por padrão, cartão pelo final, possíveis duplicados marcados. |
| 2026-12-18 | [Módulo Carreira](2026-12-18-career-module/README.pt-BR.md) | planejado | A vida profissional num lugar só (cargos, salários, projetos, tecnologias, registro diário) alimentada por importação com IA e rascunhos; conquistas STAR/XYZ; currículos e textos de LinkedIn e GitHub sob perfis de regras, salvos como documentos. |
| 2026-12-19 | [Central de notificações](2026-12-19-notification-center/README.pt-BR.md) | N1 e N2 construídas | Um sino com notificações ao vivo por SSE; processos longos como uma notificação atualizada no lugar, com as fases ao vivo na tela que os iniciou; o fim também por e-mail/Telegram. |
| 2026-12-19 | [App instalado (PWA)](2026-12-19-pwa/README.pt-BR.md) | P1 construída | O Pandora no celular como app: instalável, sem zoom nos campos, barra inferior com atalhos escolhidos pelo usuário, service worker do casco com aviso para recarregar; web push pelo Channels depois. |
| 2026-12-20 | [Módulo Radar](2026-12-20-radar-module/README.pt-BR.md) | planejado | Radares com fontes seguidas (YouTube, Medium, blogs, releases do GitHub, sites de notícia) e temas de busca; notas de relevância e de qualidade (anti-slop) por IA; entrega na hora, no digest ou só no feed; plugins extensíveis. |
| 2026-12-29 | [Finances: coleções](2026-12-29-finances-collections/README.pt-BR.md) | em revisão | Uma caixinha de lançamentos (uma viagem, uma reforma): quantas coleções quiser por lançamento, inclusão em lote, com gasto, recebido e saldo. |

## Convenções

### Nome da pasta

`AAAA-MM-DD-<slug>`: o dia em que o projeto começou (quando a spec foi aberta) e um nome curto em
kebab-case, por exemplo `2026-12-06-mcp-agent-onboarding`. A data mantém as pastas em ordem; dois
projetos do mesmo dia se ordenam pelo slug.

### Conteúdo

```
AAAA-MM-DD-<slug>/
  README.md          resumo: leia primeiro
  README.pt-BR.md    a tradução
  spec.md            a spec completa: detalhes, etapas, aceite
  spec.pt-BR.md      a tradução
  adr/               só quando uma decisão merece registro próprio (só em inglês)
    0001-<slug>.md
  assets/            protótipos, prints, arquivos de exemplo
```

Só o `README.md` e a tradução são obrigatórios. Um projeto pequeno pode deixar tudo no README e
dispensar o `spec.md`.

### README.md: o resumo

Curto o bastante para ler em um minuto. Ele condensa tudo o que o projeto fez, para ninguém precisar ler
a spec para saber o que aconteceu:

```markdown
# <Título>

[Projetos](../README.pt-BR.md) · [English](README.md)

> **Status:** planejado | em andamento | pausado | concluído | abandonado, com datas (início, fim).

## Objetivo
Uma ou duas frases: o que o usuário ganha.

## Decisões
As poucas decisões que deram forma ao projeto, uma linha cada (com link para o ADR, se houver).

## Etapas
As etapas e o estado de cada uma (construída no commit/PR …, pulada, adiada).

## Resultado
Preenchido ao terminar: o que foi construído, o que ficou de fora e os links para as docs estáveis
atualizadas.
```

### spec.md: os detalhes

Tudo o que é preciso para construir: escopo e fora do escopo, comportamento, regras, dados, API, etapas
com o que "pronto" significa em cada uma, e como é testado. É escrita antes do trabalho começar e fica
como foi decidida; quando o plano muda durante o trabalho, a mudança vai para as decisões do README.

### adr/: registros de decisão

Só para uma decisão com alternativas reais sobre a qual alguém vai perguntar depois. Um arquivo cada,
numerado dentro do projeto: contexto, as opções, a decisão e as consequências.

### Quando um projeto termina

1. As docs estáveis descrevem o novo comportamento: os arquivos de tópico do módulo (ou o plano de
   produto), as docs de arquitetura, [o índice da documentação](../README.md) e o status do módulo.
2. O README do projeto ganha o **Resultado**, o status e o link de cada doc estável alterada.
3. A tabela de índice acima ganha o status e o resumo.

Depois disso a pasta do projeto não é mais atualizada.
