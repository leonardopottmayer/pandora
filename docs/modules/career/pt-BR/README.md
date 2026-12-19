# Módulo Carreira

> A vida profissional do usuário como fatos, dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: C1 a C6 construídas.** C1: perfil, empresas, cargos, salários, projetos, tecnologias com o
> seu tempo, registro do dia a dia, formação, vínculo com páginas do Notes, modo privacidade nos salários,
> MCP. C2: a caixa de entrada de rascunhos, a importação de currículo ou perfil (arquivo ou texto, app ou
> MCP) lida pela IA e os rascunhos de registro do Assistente. C3: conquistas (STAR, XYZ ou livre) a partir dos
> registros, com "Escrever com IA" e guia de escrita. C4: perfis de regras, currículos salvos com três
> modelos, verificação das regras e PDF pela impressão. C5: currículos gerados por IA a partir de um
> perfil de regras e um alvo, e refinados por instrução. C6: textos do LinkedIn e perfil do GitHub,
> com limites e cópia. Veja o [projeto](../../../projects/2026-12-18-career-module/README.pt-BR.md) e a
> [spec](../../../projects/2026-12-18-career-module/spec.md).

Três camadas: **fatos** (o que aconteceu) → conquistas → saídas (currículos, LinkedIn, GitHub). A C1
constrói os fatos. Uma **empresa** tem **cargos** (um título por um período; promoção é um cargo novo);
um cargo tem o seu **histórico de salários** e os seus **projetos** (projeto sem cargo é pessoal). As
**tecnologias** são uma lista por usuário, ligadas a cargos, projetos e **registros**: as notas curtas do
trabalho do dia. **Formação** reúne graduação, certificações, cursos, idiomas e prêmios. O **perfil** é o
cabeçalho do currículo.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Career.*` (Abstractions, Domain, Application, Persistence,
  Presentation, Infrastructure), schema `career`, tabelas `car001`–`car015`. Sem
  outbox e sem eventos; o Infrastructure tem o `CareerImportBackgroundService`, que lê as importações na
  fila.
- **Frontend:** `client-web/src/modules/career` — Visão geral (`/carreira`), Caixa de entrada (`/carreira/caixa`, com
  o botão Importar; `?import={id}` mostra todos os rascunhos de uma importação), Conquistas
  (`/carreira/conquistas`; `?fromLog={id}` abre uma nova a partir daquele registro), Documentos
  (`/carreira/documentos`; o editor em `/carreira/documentos/{id}`, `novo` para um currículo novo, `novo?tipo=linkedin|github` para os outros), Regras
  (`/carreira/regras`), Registro
  (`/carreira/registro`), Empresas e cargos (`/carreira/empresas`; o cargo abre numa gaveta com salários e
  projetos), Projetos (`/carreira/projetos`), Tecnologias (`/carreira/tecnologias`), Formação e
  certificações (`/carreira/formacao`) e Perfil (`/carreira/perfil`).
- **Permissões:** `career.profile.read|update` e CRUD em `career.companies`, `career.positions`,
  `career.salaries`, `career.projects`, `career.technologies`, `career.log`, `career.achievements`, `career.rules`, `career.documents` e
  `career.credentials`, mais
  `career.imports.read|create` e `career.inbox.read|update`, sob a
  feature flag `career`. Membros recebem `career.*`. Salário é um recurso à parte, então uma chave pode
  ser negada a ele e manter o resto.
- **Fronteira com o Notes:** `INotePageLookup` em `Notes.Abstractions` (`GetTitlesAsync`: os títulos das
  páginas que o usuário pode ler, por id). A Carreira só usa isso para conferir um vínculo; as telas
  escolhem e criam páginas com os hooks do Notes. A Carreira nunca lê tabelas do Notes.
- **Fronteira com a IA:** `ITextCompletion` e `IFileReading` em `Assistant.Abstractions` (Gemini, com a
  chave do próprio usuário). Só o conteúdo da importação, ou o trabalho de que uma conquista fala, vai para o modelo; salário nunca vai.
- **Fronteira com o Files:** `ILibrary` guarda o currículo enviado na pasta "Carreira" da biblioteca
  (`LibraryModules.Career`); uma importação também pode apontar para um arquivo que já está lá.
- **Sino:** `IProcessNotifier` (Channels) mostra a importação como processo, categoria `career.import`.
- **Hoje:** o dia do usuário vem do `IEffectiveTimeZoneResolver` (Identity), para registro sem data e
  para fins em aberto no tempo de tecnologia.

## Dados

| Tabela | Guarda |
|---|---|
| `car001_profile` | Por usuário (a chave): nome completo, título, e-mail, telefone, localização, links (jsonb, até 10 `{label, url}`) |
| `car002_company` | Nome, site, localização, página do Notes |
| `car003_position` | Empresa (sem cascata), título, regime (`clt`, `pj`, `intern`, `freelance`, `other`), modelo (`onsite`, `hybrid`, `remote`, opcional), início, fim (nulo = atual), resumo, página do Notes |
| `car004_salary` | Cargo (some com ele), vigência, valor (numeric 14,2), moeda (ISO 4217), período (`monthly`, `yearly`, `hourly`), benefícios, observação |
| `car005_project` | Cargo (opcional, sem cascata), nome, contexto, papel, resumo, impacto, início, fim, link, repositório, página do Notes |
| `car006_technology` | Nome (único por usuário, sem diferenciar maiúsculas), categoria (`language`, `framework`, `database`, `cloud`, `tool`, `practice`, `other`) |
| `car007_technology_link` | Uma tecnologia em exatamente um dono: cargo, projeto, registro ou conquista (um CHECK); some com qualquer dos lados |
| `car008_log_entry` | Data, tipo (`decision`, `delivery`, `learning`, `problem`, `note`), texto (até 4.000), cargo e projeto (ambos opcionais; viram nulo quando excluídos) |
| `car009_achievement` | Cargo e projeto (ambos opcionais; viram nulo quando excluídos), título (até 200), formato (`star`, `xyz`, `free`), situação, tarefa, ação, resultado (até 2.000 cada), número (até 200), texto final (até 2.000), idioma (`pt-BR`, `en`) |
| `car010_achievement_source` | Os registros de que a conquista foi escrita (some com qualquer dos lados) |
| `car014_rule_profile` | Nome, idioma, máximo de páginas, mínimo e máximo de itens por cargo, formato de onde vêm os itens (`star`, `xyz`, `any`), todo item com número, tecnologias a mostrar (ids em jsonb), instruções |
| `car015_document` | Tipo (`resume`, `linkedin`, `github`), título, nota, alvo (cargo ou vaga), modelo, idioma, regras (cópia do perfil em jsonb), perfil de regras e documento de origem (ambos viram nulo quando excluídos), conteúdo (jsonb, spec §5.1), origem (`manual`, `ai`) |
| `car011_credential` | Tipo (`education`, `certification`, `course`, `language`, `award`), título, instituição, nível, início, fim, link, detalhes |
| `car012_import` | Fonte (`file` com um arquivo da biblioteca, ou `text` até 100.000 caracteres, um CHECK), origem (`app`, `mcp`), status (`queued`, `reading`, `read`, `failed`), erro, início da leitura |
| `car013_draft` | Tipo (`company`, `position`, `project`, `credential`, `log-entry`), payload (jsonb, os campos do registro a criar), ref (a chave dentro da importação), importação (some com ela) ou nenhuma para o Assistente, correspondência sugerida, status (`pending`, `approved`, `rejected`, `merged`), o registro em que virou |

## Regras

- **Tempo de tecnologia** é a união dos períodos dos cargos e projetos ligados à tecnologia,
  sobreposições contadas uma vez e dias encostados unidos; um fim em aberto vai até o hoje do usuário e o
  futuro não conta. Projeto sem datas pega cada data que falta do seu cargo; projeto pessoal sem início
  não tem período. Meses = dias / (365,25 / 12), arredondado. Registros não somam tempo; contam como uso. Conquistas também não somam tempo.
- **Tecnologias são criadas na hora.** `POST /technologies` com um nome que já existe (sem diferenciar
  maiúsculas) devolve a existente, então o seletor de qualquer formulário pode criar à vontade. Renomear
  para o nome de outra é conflito.
- **Excluir** empresa com cargos, ou cargo com projetos, é recusado (conflito): o usuário exclui ou move
  antes. O cargo leva os salários junto. Excluir projeto ou cargo mantém os registros, sem o vínculo.
  Excluir tecnologia a desvincula de tudo.
- **Registro** sem data é o hoje do usuário. Com projeto e sem cargo, o cargo vem do projeto; cargo e
  projeto de outro cargo são recusados. Registro digitado pelo usuário é final (sem rascunho); as anotações
  do Assistente são rascunhos (abaixo).
- **Vínculo com página do Notes** precisa ser uma página que o usuário pode ler quando é definido ou
  trocado; um vínculo já salvo nunca é reconferido, então uma página excluída depois fica como vínculo
  solto (a tela mostra como não encontrada) e o registro continua podendo ser salvo.
- **Salário é privado:** sem ligação com o Finances, nunca vai para a IA, e o modo privacidade (o olho do
  Finances, agora compartilhado em `src/components/privacy.tsx`, lembrado no navegador com a mesma chave)
  mascara todo valor. A gaveta do cargo mostra a variação de cada valor em relação ao anterior, em
  percentual, quando moeda e período são os mesmos.
- **Conquistas:** STAR guarda situação, tarefa, ação e resultado; XYZ guarda resultado (X), número (Y) e
  ação (Z); livre guarda só o texto. Título e texto final são obrigatórios. Cargo e projeto seguem a regra
  do registro (o cargo vem do projeto). As fontes precisam ser registros do usuário; excluir um registro o
  tira das fontes, excluir a conquista mantém os registros.
- **Escrever com IA** manda o cargo e a empresa, os campos do projeto, os registros escolhidos e as notas
  do usuário (nunca salário) e recebe os campos, o texto final e perguntas sobre o que falta ("qual número
  mostra o resultado?"). Não grava nada: o formulário mostra a proposta e o usuário salva. Precisa de
  registros, um projeto ou notas. O guia de escrita ao lado do formulário é texto fixo.
- **Perfis de regras:** nome (até 100), idioma, máximo de páginas (1–10), mínimo e máximo de itens por
  cargo (0–20, mínimo não acima do máximo), o formato de onde vêm os itens (`star`, `xyz`, `any`), "todo
  item com número", tecnologias a mostrar e instruções livres (até 4.000). O documento guarda uma
  **cópia** das regras do perfil: editar ou excluir o perfil não o muda; escolher outro perfil copia
  aquele; a cópia de um documento mantém a cópia do original.
- **Verificações** (`POST documents/check`, função pura no domínio): cada item de experiência entre o
  mínimo e o máximo de itens; cada item com dígito, `%` ou moeda (`R$`, `US$`, `$`, `€`, `£`); cada item
  vindo de uma conquista no formato do perfil (itens digitados ficam de fora); cada tecnologia destacada
  nas competências ou num item. A contagem de páginas é feita no navegador, pela folha A4 renderizada.
  São avisos: nada impede salvar ou exportar.
- **Documentos:** um currículo precisa de título (até 200), modelo (`classic`, `compact`, `two-column`),
  idioma e conteúdo no formato do §5.1 (até 200.000 caracteres de JSON). Os textos são cópias: editar um
  item nunca muda a conquista. "Novo currículo" monta, no navegador, o cabeçalho do perfil, os cargos do
  mais recente ao mais antigo com as melhores conquistas (primeiro as do formato do perfil, depois as com
  número, depois as mais novas; até o máximo do perfil, 4 sem ele), as tecnologias usadas por categoria e
  a formação. "Exportar PDF" é a impressão do navegador só da folha.
- **Gerar com IA** (`POST documents/generate`): o perfil de regras, o idioma, um alvo opcional (cargo ou
  vaga colada, até 8.000) e instruções extras (até 2.000). O contexto é o cabeçalho do perfil, os cargos
  com seus projetos e conquistas (com ids), as tecnologias com os meses e a formação. **Salários nunca
  são lidos** para montá-lo (um teste garante que nenhum valor chega ao prompt), e páginas do Notes só
  quando "incluir as páginas do Notes vinculadas" está marcado (até 10 páginas, 4.000 caracteres cada,
  pela porta de texto de páginas do Notes). A resposta é o JSON do §5.1; ids que não são do usuário são
  descartados, então uma linha só pode dizer que vem dos registros dele. Devolve o conteúdo e os avisos e
  não grava nada: o editor mostra e o usuário salva (`origin` `ai`).
- **Refinar** (`POST documents/refine`): o conteúdo atual (salvo ou não), uma instrução e as regras; a IA
  vê só o currículo e o pedido e responde o currículo inteiro, que substitui o conteúdo com um nível de
  desfazer no editor.
- **LinkedIn e GitHub** (C6): documentos de tipo `linkedin` e `github`, com os mesmos perfis de regras,
  verificações, geração e refino, e sem modelo. Seções do LinkedIn: `headline` e `about` (um corpo) e
  `experience` (itens cujas linhas são as da descrição, então as regras de linhas valem). GitHub: `readme`
  (corpo em Markdown) e `repositories` (itens com título, o repositório, e `description`). O editor mostra
  um texto por campo com o limite (título 220, Sobre 2.600, descrição de experiência 2.000, descrição de
  repositório 350; aviso acima quando passa, nunca bloqueia) e um botão de copiar; o README aparece
  renderizado ao lado (sanitizado). "Novo" monta, no navegador, o título do perfil e os cargos com as
  melhores conquistas (LinkedIn), ou um README curto (nome, título, as tecnologias mais usadas, os links do
  perfil) e uma descrição por projeto com repositório (GitHub). A verificação de tecnologias também lê os
  corpos e as descrições.
- **Importação:** criar só põe na fila (arquivo: PDF ou imagem). A cada 5 s o job pega a importação mais
  antiga na fila, marca como lendo, pede à IA um JSON (empresas, cargos com `companyRef`, projetos com
  `positionRef`, formação; tecnologias como nomes; sem salários nem conquistas) e grava um rascunho por
  item numa transação. Resposta que não é esse JSON falha a importação e não cria nada. Importação lendo
  há mais de 10 minutos é marcada como falha. O sino acompanha como processo (`career.import:{id}`, 2
  passos: lendo, montando rascunhos) e o link abre a caixa de entrada nessa importação; o fim (pronto ou
  falha) também vai para e-mail/Telegram conforme as preferências do usuário.
- **Correspondência:** cada rascunho sugere um registro existente que parece ser a mesma coisa — empresa
  pelo nome ignorando maiúsculas, acentos, pontuação e sufixos (Ltda, S.A., Inc...); cargo pelo título e
  período sobreposto na mesma empresa; projeto pelo nome; formação por título e instituição. Tecnologias
  batem pelo nome com apelidos (`dotnet` = `.NET`, `postgres` = `PostgreSQL`...).
- **Aprovar** cria o registro pelas mesmas regras de um formulário; tecnologias que faltam são criadas
  (categoria `other`). Um filho aponta para o rascunho pai (`companyRef`/`positionRef`) ou para um
  registro existente (`companyId`/`positionId`): aprová-lo aprova antes o pai pendente; um pai rejeitado
  o bloqueia até o usuário escolher um existente. **Aprovar tudo** vai empresas → cargos → projetos → o
  resto e pula o que falhar. **Mesclar** preenche só os campos vazios do registro existente e soma as
  tecnologias; rascunho de registro não pode ser mesclado. **Editar** substitui o payload, conferido pelo
  tipo. Rascunho fechado não muda mais.
- **Rascunhos de registro do Assistente:** a ferramenta `note_career_log` (e `career_create_log_draft` no
  MCP) nunca grava o registro direto: deixa um rascunho `log-entry`, que o usuário aprova na caixa de
  entrada.
- Todo registro pertence a um usuário; o id de outro usuário não é encontrado.

## API

Tudo em `/api/v1/career`, com o envelope e os erros do resto da API:

| Recurso | Chamadas |
|---|---|
| `profile` | `GET`, `PUT` (substitui todos os campos) |
| `companies` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` |
| `positions` | `GET ?companyId=`, `POST`, `PUT {id}`, `DELETE {id}` — cada um com `technologyIds` |
| `salaries` | `GET ?positionId=`, `POST` (com `positionId`), `PUT {id}`, `DELETE {id}` |
| `projects` | `GET ?positionId=`, `POST`, `PUT {id}`, `DELETE {id}` — cada um com `technologyIds` |
| `technologies` | `GET` (cada uma com `months`, `positionIds`, `projectIds`, `logEntries`), `POST`, `PUT {id}`, `DELETE {id}` |
| `log-entries` | `GET ?from=&to=&projectId=&kind=`, `POST` (`occurredOn` opcional), `PUT {id}`, `DELETE {id}` |
| `credentials` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` |
| `achievements` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` — cada uma com `technologyIds` e `logEntryIds`; `POST write` (`{format, language, logEntryIds, projectId, positionId, notes}`) devolve uma proposta |
| `rule-profiles` | `GET`, `POST`, `PUT {id}`, `DELETE {id}` |
| `documents` | `GET` (com o conteúdo), `POST` (`kind`, `title`, `note`, `target`, `templateKey`, `language`, `ruleProfileId`, `content`, `copiedFromId`), `PUT {id}`, `DELETE {id}`; `POST check` (`{content, rules}`) devolve os avisos; `POST generate` (`{ruleProfileId, language, target, instructions, includeNotesPages}`) e `POST refine` (`{content, instruction, language, rules}`) devolvem `{content, warnings}` |
| `imports` | `GET` (as últimas 30), `POST text` (`{text}`), `POST file` (multipart), `POST library-file` (`{libraryFileId}`) |
| `drafts` | `GET ?importId=` (os pendentes, ou todos de uma importação), `PUT {id}` (o payload), `POST {id}/approve`, `POST {id}/merge` (`{targetId}`, por padrão a correspondência), `POST {id}/reject`, `POST approve-import/{importId}` |

As atualizações substituem todos os campos. Os códigos de erro são `Career.*` (`CompanyNotFound`,
`InvalidPosition`, `CompanyHasPositions`, `TechnologyExists`, `ProjectOutsidePosition`,
`NotesPageNotFound`...), traduzidos em `PandoraMessages`.

## MCP

Ferramentas `career_*` em duas classes: `CareerEmploymentTools` (perfil, empresas, cargos, salários) e
`CareerWorkTools` (projetos, tecnologias, registros, formação) — listar, criar, atualizar e excluir para
cada um, mais `career_get_profile` / `career_update_profile` — e `CareerInboxTools`:
`career_import_text`, `career_import_file` (um arquivo da biblioteca), `career_list_imports`,
`career_list_drafts`, `career_update_draft`, `career_approve_draft`, `career_approve_import`,
`career_merge_draft`, `career_reject_draft` e `career_create_log_draft` — e `CareerAchievementTools`:
`career_list_achievements`, `career_create_achievement`, `career_update_achievement`,
`career_delete_achievement` e `career_write_achievement` (uma proposta, não grava) — e `CareerDocumentTools`: listar, criar, atualizar e
excluir perfis de regras e documentos, mais `career_check_document` (um documento salvo contra as regras dele), `career_generate_document` e
`career_refine_document` (conteúdo e avisos, salvos com `career_create_document`, origem `ai`). As ferramentas de salário dizem na descrição
que os valores são privados. `pandora_guide("career")` explica o modelo, o tempo de tecnologia, os
vínculos com o Notes e por que salário fica privado.

## Testes

- Unidade (`Pottmayer.Pandora.Modules.Career.Tests`): tempo de tecnologia (sobreposições, lacunas, fins
  em aberto, futuro, projetos sem datas) e as regras que cada registro confere;
  chaves de correspondência e períodos, leitura da resposta da IA (cerca de código, datas parciais, valores
  desconhecidos) e conferência do payload; regras da conquista e leitura da
  resposta do "Escrever com IA"; perfis de regras, conteúdo do documento e as verificações; leitura do currículo da IA (ids de outros
  descartados) e o prompt da geração.
- Integração (`Modules/Career/CareerTests.cs`): perfil substituído, tempo de tecnologia pela API, travas e
  cascatas de exclusão, cargo e filtros do registro, conferência do vínculo com o Notes e vínculos
  soltos, isolamento por dono. `Modules/Career/CareerInboxTests.cs` (IA falsa): importação de texto em
  rascunhos com correspondências e o processo no sino, mesclar preenchendo só os vazios, aprovar tudo em
  ordem com tecnologias, pai rejeitado, leitura que falha, importação de arquivo na biblioteca, rascunho
  de registro do Assistente. `Modules/Career/CareerAchievementTests.cs`: fontes e tecnologias sem tempo,
  isolamento por dono, o que sobrevive a uma exclusão, "Escrever com IA" (modelo falso) sem salário no
  prompt e sem gravar nada. `Modules/Career/CareerDocumentTests.cs`: a cópia das regras mantida através de
  edição e exclusão do perfil e de cópias, o endpoint de verificação, conteúdo inválido, isolamento por dono.
  `Modules/Career/CareerDocumentAiTests.cs` (modelo falso): nenhum salário no prompt, ids de outros
  descartados, avisos, nada gravado, resposta ruim, refinar, textos do LinkedIn salvos sem modelo.
  `McpCoverageTests` e `ApiDocsTests` cobrem o módulo.
- Frontend: a lib da carreira (união de meses, ordem por recência, variação salarial), a gaveta do cargo
  (variação em % e modo privacidade) o formulário rápido do registro e a caixa de entrada (grupos, sugestão de
  mesclar, aprovar tudo) e o formulário de conquista ("Escrever com IA" preenche, só Salvar grava), a montagem do currículo e a contagem de páginas, e o
  editor (montado, verificado contra o perfil escolhido, salvo; gerado, refinado, desfeito, salvo como `ai`; textos do LinkedIn com
  os limites; perfil do GitHub com o README renderizado).
