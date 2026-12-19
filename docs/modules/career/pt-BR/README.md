# Módulo Carreira

> A vida profissional do usuário como fatos, dentro do monolito modular do Pandora.
> **Idioma:** a documentação principal é em inglês. 🇺🇸 [English version](../README.md).
>
> **Status: C1 e C2 construídas.** C1: perfil, empresas, cargos, salários, projetos, tecnologias com o
> seu tempo, registro do dia a dia, formação, vínculo com páginas do Notes, modo privacidade nos salários,
> MCP. C2: a caixa de entrada de rascunhos, a importação de currículo ou perfil (arquivo ou texto, app ou
> MCP) lida pela IA e os rascunhos de registro do Assistente. C3–C6 (conquistas, currículos, geração por
> IA, LinkedIn e GitHub) estão planejadas — veja o [projeto](../../../projects/2026-12-18-career-module/README.pt-BR.md) e a
> [spec](../../../projects/2026-12-18-career-module/spec.md).

Três camadas: **fatos** (o que aconteceu) → conquistas → saídas (currículos, LinkedIn, GitHub). A C1
constrói os fatos. Uma **empresa** tem **cargos** (um título por um período; promoção é um cargo novo);
um cargo tem o seu **histórico de salários** e os seus **projetos** (projeto sem cargo é pessoal). As
**tecnologias** são uma lista por usuário, ligadas a cargos, projetos e **registros**: as notas curtas do
trabalho do dia. **Formação** reúne graduação, certificações, cursos, idiomas e prêmios. O **perfil** é o
cabeçalho do currículo.

## Resumo

- **Backend:** `Pottmayer.Pandora.Modules.Career.*` (Abstractions, Domain, Application, Persistence,
  Presentation, Infrastructure), schema `career`, tabelas `car001`–`car008` e `car011`–`car013`. Sem
  outbox e sem eventos; o Infrastructure tem o `CareerImportBackgroundService`, que lê as importações na
  fila.
- **Frontend:** `client-web/src/modules/career` — Visão geral (`/carreira`), Caixa de entrada (`/carreira/caixa`, com
  o botão Importar; `?import={id}` mostra todos os rascunhos de uma importação), Registro
  (`/carreira/registro`), Empresas e cargos (`/carreira/empresas`; o cargo abre numa gaveta com salários e
  projetos), Projetos (`/carreira/projetos`), Tecnologias (`/carreira/tecnologias`), Formação e
  certificações (`/carreira/formacao`) e Perfil (`/carreira/perfil`).
- **Permissões:** `career.profile.read|update` e CRUD em `career.companies`, `career.positions`,
  `career.salaries`, `career.projects`, `career.technologies`, `career.log` e `career.credentials`, mais
  `career.imports.read|create` e `career.inbox.read|update`, sob a
  feature flag `career`. Membros recebem `career.*`. Salário é um recurso à parte, então uma chave pode
  ser negada a ele e manter o resto.
- **Fronteira com o Notes:** `INotePageLookup` em `Notes.Abstractions` (`GetTitlesAsync`: os títulos das
  páginas que o usuário pode ler, por id). A Carreira só usa isso para conferir um vínculo; as telas
  escolhem e criam páginas com os hooks do Notes. A Carreira nunca lê tabelas do Notes.
- **Fronteira com a IA:** `ITextCompletion` e `IFileReading` em `Assistant.Abstractions` (Gemini, com a
  chave do próprio usuário). Só o conteúdo da importação vai para o modelo; salário nunca vai.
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
| `car007_technology_link` | Uma tecnologia em exatamente um dono: cargo, projeto ou registro (um CHECK); some com qualquer dos lados. A C3 amplia o CHECK para conquistas |
| `car008_log_entry` | Data, tipo (`decision`, `delivery`, `learning`, `problem`, `note`), texto (até 4.000), cargo e projeto (ambos opcionais; viram nulo quando excluídos) |
| `car011_credential` | Tipo (`education`, `certification`, `course`, `language`, `award`), título, instituição, nível, início, fim, link, detalhes |
| `car012_import` | Fonte (`file` com um arquivo da biblioteca, ou `text` até 100.000 caracteres, um CHECK), origem (`app`, `mcp`), status (`queued`, `reading`, `read`, `failed`), erro, início da leitura |
| `car013_draft` | Tipo (`company`, `position`, `project`, `credential`, `log-entry`), payload (jsonb, os campos do registro a criar), ref (a chave dentro da importação), importação (some com ela) ou nenhuma para o Assistente, correspondência sugerida, status (`pending`, `approved`, `rejected`, `merged`), o registro em que virou |

Os números `car009`/`car010` e `car014`+ ficam para as próximas etapas (conquistas, documentos, perfis de
regras).

## Regras

- **Tempo de tecnologia** é a união dos períodos dos cargos e projetos ligados à tecnologia,
  sobreposições contadas uma vez e dias encostados unidos; um fim em aberto vai até o hoje do usuário e o
  futuro não conta. Projeto sem datas pega cada data que falta do seu cargo; projeto pessoal sem início
  não tem período. Meses = dias / (365,25 / 12), arredondado. Registros não somam tempo; contam como uso.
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
`career_merge_draft`, `career_reject_draft` e `career_create_log_draft`. As ferramentas de salário dizem na descrição
que os valores são privados. `pandora_guide("career")` explica o modelo, o tempo de tecnologia, os
vínculos com o Notes e por que salário fica privado.

## Testes

- Unidade (`Pottmayer.Pandora.Modules.Career.Tests`): tempo de tecnologia (sobreposições, lacunas, fins
  em aberto, futuro, projetos sem datas) e as regras que cada registro confere;
  chaves de correspondência e períodos, leitura da resposta da IA (cerca de código, datas parciais, valores
  desconhecidos) e conferência do payload.
- Integração (`Modules/Career/CareerTests.cs`): perfil substituído, tempo de tecnologia pela API, travas e
  cascatas de exclusão, cargo e filtros do registro, conferência do vínculo com o Notes e vínculos
  soltos, isolamento por dono. `Modules/Career/CareerInboxTests.cs` (IA falsa): importação de texto em
  rascunhos com correspondências e o processo no sino, mesclar preenchendo só os vazios, aprovar tudo em
  ordem com tecnologias, pai rejeitado, leitura que falha, importação de arquivo na biblioteca, rascunho
  de registro do Assistente. `McpCoverageTests` e `ApiDocsTests` cobrem o módulo.
- Frontend: a lib da carreira (união de meses, ordem por recência, variação salarial), a gaveta do cargo
  (variação em % e modo privacidade) o formulário rápido do registro e a caixa de entrada (grupos, sugestão de
  mesclar, aprovar tudo).
