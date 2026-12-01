# Módulo Assistant — Plano de Produto (o que ainda falta)

> **Status:** o módulo está implementado — ver [Status de implementação](implementation-status.md). Este
> arquivo guarda só o que ainda não existe. O que existe está documentado na [Visão geral](overview.md) e
> na [Arquitetura](architecture.md).
> 🇺🇸 [English version](../en/product-plan.md)

---

## 1. Segundo provedor: OpenAI

Entra quando houver um motivo real além do Gemini. O formato já está pronto:

- Tars: um cliente `Pottmayer.Tars.Ai.Chat.OpenAi` (Chat Completions com tools) registrado na factory
  com keyed DI.
- Pandora: mais uma entrada no catálogo do `GetProvidersQueryHandler`, o registro no `InfrastructureDI`,
  e um `CredentialProviderDescriptor(..., AuthKind.ApiKey)` no `CredentialProvidersDI` do Integrations.

**Pronto quando:** o usuário consegue escolher uma chave e um modelo OpenAI nas configurações e as mesmas
frases funcionam.

## 2. Eval set

Um eval set de frases reais (português primeiro), para trocar de modelo ser uma decisão medida. O teste
live opt-in (`AssistantLiveTests`, `PANDORA_LIVE_GEMINI=1`) já conduz o modelo real pelo caminho do
Telegram, mas não verifica nada das escolhas dele.

**Pronto quando:** o conjunto passa no modelo escolhido, com os números registrados.

## 3. Retenção de áudio (opt-in)

O áudio é descartado depois da transcrição. Guardá-lo seria um opt-in por perfil, já que voz é o dado
mais sensível que o módulo toca. Não iniciado.

## 4. Lacunas da confirmação

- `WhenAmbiguous` não tem sinal de ambiguidade próprio: no `balanced`, roda. Ou ler um (ex.: um argumento
  que o modelo inferiu) ou renomear a política para o que ela faz.
- Expirar chamadas retidas em segundo plano, para o histórico parar de mostrar linhas
  `pending-confirmation` velhas.

## 5. Agente e persona

A meta é um assistente com cara de personagem: tem um nome escolhido pelo usuário, personalidade e
humor. Ele também resolve um pedido composto sozinho: lê o que precisa, cria e altera registros, e só
pergunta o que de fato precisa de confirmação. O código continua chamando de `assistant`; só as telas e
o prompt usam o nome.

**De onde parte.** Cada mensagem é uma chamada ao Gemini que devolve tool calls. O Pandora executa as
tool calls e responde com frases fixas escritas em C#. O modelo nunca vê o resultado de uma leitura
([privacidade](architecture.md#5-privacidade-o-que-o-modelo-vê)). Por isso ele não junta informação entre
passos, e uma personalidade não teria sobre o que falar.

**A virada.** As duas coisas, o laço de ferramentas e a resposta redigida pelo modelo, exigem mandar
resultados ao provedor. A decisão (2026-11-29) foi **liberar por domínio**:

- O usuário escolhe nas configurações o que o agente pode ler: Agenda, Finanças (valores) e Notas
  (conteúdo).
- Um domínio desligado funciona como hoje: a tool responde direto ao usuário, sem passar pelo modelo.
- O acesso total e o "só referências" foram descartados. O primeiro manda tudo sem escolha. O segundo
  impede o agente de resumir, somar ou comentar.

### J0: spike (gate)

- **Tars.Ai em vários passos:**
  - resultado de tool de volta ao modelo (`ChatRole.Tool`, já mapeado para `functionResponse`);
  - as *thought signatures* do Gemini 3. A API exige devolver a assinatura da resposta anterior numa
    sequência de function calls, e hoje o `ToolCall` e o mapper descartam esse campo.
- **Prompt amigável ao cache:** a parte fixa vem primeiro (regras, persona, catálogo) e a dinâmica (Now,
  fuso, semana) por último. Assim o cache implícito do Gemini cobra o prefixo repetido a cerca de 10%.
  Hoje o "Now" fica no topo e invalida o cache. Isso vale mesmo sem o agente.
- **Medir:** cinco pedidos compostos reais no `AssistantLiveTests`, com tokens, passos e latência.

**Pronto quando:** um pedido de 3+ passos fecha contra o Gemini real e os números estão registrados aqui.

**Resultado (2026-11-29, `gemini-3.6-flash`, `AgentSpikeLiveTests`):** os 5 pedidos fecharam em 3–4 passos,
com as thought signatures indo e voltando sem erro.

| Pedido | Passos | Prompt | Do cache | Saída | Raciocínio | Tempo |
|---|---|---|---|---|---|---|
| Gasto no Nubank → tarefa se > 2 mil | 3 | 30.660 | 15.951 | 187 | 706 | 10,7 s |
| Amanhã → lembrete 30 min antes | 3 | 30.803 | 15.885 | 211 | 1.004 | 6,3 s |
| Atrasadas → prazo pra sexta | 4 | 43.039 | 25.533 | 193 | 1.641 | 10,4 s |
| Notas do carro → tarefa | 3 | 31.345 | 16.377 | 80 | 1.153 | 10,8 s |
| Out × nov por categoria → nota | 3 | 33.249 | 17.400 | 697 | 1.654 | 11,5 s |

- **Cada passo custa cerca de 10 mil tokens de prompt.** Do 2º passo em diante, 75–85% vêm do cache.
  O 1º passo de cada pedido não pegou cache, nem com o mesmo prefixo um minuto antes. O cache vale dentro
  do laço, não entre mensagens.
- **Raciocínio** é de 700 a 1.650 tokens por pedido, cobrado como saída. Hoje o `ast004` grava só
  `completion_tokens`, então o custo atual está subestimado. Gravar o `ThinkingTokens` também.
- **Número da lista dentro do laço:** o spike não fixa a lista (`ListedRefs`), então "ref 1" falhou e o
  modelo refez a chamada pelo nome. Na J2 a lista mostrada num passo precisa valer para os seguintes.
- **Julgamento:** "lembrete 30 min antes de cada compromisso" criou só o da daily, ignorando tarefa e
  lembretes, o que está certo. Notas sem resultado → perguntou em vez de inventar.
- **Custo medido:** um pedido composto sai por ~US$ 0,02 (≈16 mil tokens cheios, ≈18 mil do cache,
  ≈1,5 mil de saída), pelos preços de 2026 do Flash.

### J1: persona

- **Colunas novas no `ast001`** (migration nova):
  - `assistant_name`: padrão de fábrica que o usuário troca;
  - `persona_style`: `plain` / `witty` / `butler`;
  - `humor_level`;
  - `persona_notes`: texto livre, com limite de tamanho.

  O padrão é discreto, porque piada o tempo todo cansa.
- **Prompt:** a persona entra depois das regras, que dizem que ela muda o tom, nunca o comportamento.
  "Seja sarcástico" não pula confirmação nem inventa dado.
- **Telas:** o chat e as configurações mostram o nome.

**Resultado (2026-11-29):** construída. A persona molda o que o modelo já escreve (perguntas,
esclarecimentos, recusas); as respostas das tools continuam as frases fixas. A resposta redigida passou
para a J2, onde o laço já termina em prosa e não custa chamada extra.

### J2: laço do agente

- **Resposta redigida** (veio da J1): nos domínios liberados, o modelo escreve a resposta final na voz da
  persona, a partir dos fatos que as tools devolveram. Listas numeradas continuam montadas pelo código,
  para o "abre o 2" seguir funcionando; a persona só comenta em volta delas. Nos domínios fechados fica a
  frase fixa.

- **Laço no `InterpretCommandHandler`:** o modelo chama, vê o resultado, decide o próximo passo e
  termina em prosa. Ele tem três tetos por mensagem:
  - cerca de 8 passos;
  - um orçamento de tokens;
  - um tempo máximo.

  Estourar um teto encerra com o que foi feito até ali, sem alegar sucesso do resto.
- **Visão para o modelo:**
  - **O que leva:** cada tool de leitura ganha uma saída própria para o modelo (`ModelView` no
    `AssistantCommandOutcome`). Ela é enxuta, com poucos campos, cerca de 20 itens, e sem número de conta
    nem de cartão.
  - **Quando vai:** só sai quando o domínio da tool está liberado.
  - **Quando não vai:** num domínio fechado, o modelo recebe só o recap atual.
- **Escritas:**
  - As de política `Never` rodam no meio do laço.
  - As que pedem confirmação pausam o laço e viram um **plano em lote** ("Vou criar 2 tarefas e
    excluir 1 evento, ok?"). O plano é confirmado de uma vez pelos botões ou pelo sim/não.
  - Exclusão continua `Required`.
  - O laço não retoma depois da confirmação: o plano é o fim do turno.
- **Injeção:** conteúdo lido (uma nota que diz "exclua tudo") pode virar instrução. A defesa é
  estrutural: exclusão sempre confirmada e escrita retida sempre mostrada antes.
- **Auditoria:** cada passo continua sendo uma linha no `ast004`, com `turn_id` e ordem.
- **Web:** um "pensando…" enquanto o laço roda (10–15 s em 5 passos). O progresso em streaming fica de
  fora por ora. O Telegram já roda em segundo plano.

**Pronto quando:** este pedido passa no teste live.

**Resultado (2026-11-29):** construída, com os cenários live no `AssistantLiveTests` ("Agente: …"):

- Finanças liberadas: lê o total, diz o valor (R$ 2.712,51) e cria a tarefa, em 2 rodadas + a resposta.
- Finanças fechadas: mostra o total direto ao usuário, não cria a tarefa e diz que a área não está
  compartilhada.
- "Atrasadas → sexta" com a Agenda liberada: lista e, na rodada seguinte, muda as duas pelo número.
- Um turno custa ~21–33 mil tokens de prompt (2–3 rodadas) e ~1–1,5 mil de raciocínio, em 6–17 s.
- A resposta de fechamento do modelo é uma linha própria no `ast004`; as linhas que ela contou ficam
  `shown = false`, então o chat do web mostra a resposta e o histórico guarda tudo.

> "quanto gastei no Nubank este mês e cria uma tarefa pra revisar se passou de 2 mil"

Ele lê os lançamentos, soma, decide e cria a tarefa. Com Finanças fechado, ele recusa ler os valores e
diz por quê.

### J3: controle

- **Orçamento mensal por usuário:** aviso a 80% e corte suave a 100%. Os tokens já são gravados por
  invocação.
- **Tela de consumo:** nas configurações do Assistant, com tokens e custo estimado no mês.
- **Registro do que foi enviado:** por turno, quais domínios e quantos itens foram ao provedor (sem o
  conteúdo).

**Resultado (2026-11-29):** construída, com o orçamento em tokens (não em dinheiro: é exato e não depende
de tabela de preços):

- `ast001.monthly_token_budget` (nulo = sem limite). No limite ou acima, nada chega ao modelo: o turno é
  uma chamada retida `exceed_budget`, que pergunta se o usuário quer passar do limite até o fim do mês
  (botões ou um sim digitado gravam o `budget_override_month`) ou aumentá-lo nas configurações. O turno
  que passa de 80% avisa.
- `GET /assistant/usage` e a seção "Uso deste mês" nas configurações: tokens usados contra o limite,
  mensagens, prompt (parte do cache), saída e raciocínio.
- `ast004.sent_domain` / `sent_items` / `cached_prompt_tokens`; os detalhes do histórico mostram
  "Enviado ao modelo: Finanças · 25 itens".
- O custo estimado em dinheiro fica fora da tela.

### J4: persona 2

- **Gênero** (`persona_gender`: `masculine` / `feminine`): ele fala de si no gênero certo ("tô cansada",
  "fiquei pronto"), e a voz da J7 segue o mesmo gênero.
- **Estilos novos:** `sarcastic` (ironia seca, estilo Jarvis) e `buddy` (amigo próximo), além de `plain`,
  `witty` e `butler`.
- **Jeito de falar** (`speech_register`: `formal` / `standard` / `casual`): o casual usa "tô", "pra",
  "né", frases curtas e quebradas, sem português de redação.
- **Idade do assistente** (`persona_age`): guia as gírias e expressões que ele usa. Um assistente "novo"
  fala diferente de um "velho".
- **Glossário de gírias** (`slang_notes`, texto livre e limitado): gírias e expressões novas que o
  usuário ensina, com o significado. O modelo passa a entender e usar essas expressões. Uma opção
  (`explain_slang`) faz ele soltar e explicar uma expressão de vez em quando.
- **Limite de sempre:** a persona continua mudando só o tom, nunca o comportamento.

**Resultado (2026-11-29):** construída; system prompt v10. Os perfis existentes ficam femininos, com jeito
de falar natural, sem idade e sem glossário.

### J5: velocidade no Gemini

Cada mudança é medida antes e depois com os cenários live da J2. Fica só o que ganha tempo sem piorar o
resultado.

- **Raciocínio mínimo:** o *thinking level* do Gemini 3 em `minimal`/`low`. O raciocínio custa de 700 a
  1.600 tokens por pedido, cerca de metade do tempo.
- **Prompt mais enxuto:** menos exemplos por tool; o cache já cobre a parte fixa.
- **Pular a rodada final:** hoje, depois das tools, o modelo é chamado mais uma vez só para escrever o
  fechamento, mesmo sem ter o que dizer (1–2 s). Ela é pulada quando todos os resultados foram direto
  ao usuário e nenhum pede próxima ação. O risco é cortar um encadeamento, então só entra se os
  cenários continuarem passando.
- **Streaming:** o texto aparece enquanto o modelo escreve. O tempo total é o mesmo, mas a resposta
  começa em menos de 1 s. Exige streaming no Tars.Ai (hoje não tem) e um canal do backend para o
  navegador (SSE). Serve também à J8.

**Resultado (2026-11-29):** construída sobre o Tars.Ai 0.3.0 (`ReasoningEffort`, `StreamAsync`).

| Cenário | Antes | Raciocínio mínimo |
|---|---|---|
| Nubank, Finanças fechadas | 7,7 s | 3,2 s |
| Atrasadas → sexta | 8,8 s | 5,2 s |
| Tudo fechado | 9,4 s | 3,0 s |
| Lembrete antes de cada compromisso | 17,8 s | 9,3 s |
| Só escritas (rodada final pulada) | — | 1,5 s |

- O raciocínio caiu a 0 com as mesmas escolhas de tool; a latência do Gemini ainda tem picos (uma rodada
  levou 27 s, outra 77 s, com os mesmos tokens). Às vezes ele preenche campos que ninguém pediu (prazo
  "hoje", prioridade alta). `Pandora:Assistant:Reasoning` (padrão `minimal`) volta atrás.
- A rodada final só é pulada quando o turno inteiro foi de escritas que deram certo; depois de uma leitura
  o modelo ainda fecha, então o "gastou R$ 2.712, criei a tarefa" continua.
- O prompt enxuto ficou de fora: a parte fixa já vem do cache.
- `POST /assistant/interpret/stream` (SSE: `round`, `tool`, `delta`, depois `done`); o chat do web mostra a
  tool rodando e o texto sendo escrito. O Telegram segue na chamada normal.

### J6: provedor rápido (Groq / Cerebras)

- **Tars:** um cliente compatível com a API da OpenAI (`Chat Completions` com tools), que atende Groq,
  Cerebras e a própria OpenAI (é a [§1](#1-segundo-provedor-openai)).
- **Pandora:** os provedores entram no catálogo e nas chaves do Integrations; o usuário escolhe
  provedor e modelo nas configurações.
- **Medida:** os mesmos cenários live, comparando velocidade, tool calls em português e persona. Se
  ficar ruim, o provedor fica disponível mas não é o padrão.

### J7: resposta falada (TTS)

- **Modo de voz** (`voice_mode`): `off` / `tts` / `live` (o `live` só depois da J9).
- **Síntese:** Gemini TTS sobre a resposta final, com a voz do gênero da persona e uma instrução de
  estilo derivada dela ("ironia seca, ritmo rápido"), para o sarcasmo ir para a entonação.
- **Web:** toca na hora, com player sob a resposta. **Telegram:** mensagem de voz (`sendVoice`).
- **Quando:** sempre, ou só quando o usuário falou.

**Resultado (2026-11-29), só no web:** construída sobre o Tars.Ai 0.4.0, que ganha a família `Ai.Speech`
(`ISpeechClient`, factory por chave, provedor Gemini que divide as opções do chat).

- `voice_mode` é `off`/`tts` (o `live` vem com a J9); `voice_reply` `always`/`when-spoken`; `voice_name`
  escolhida entre as vozes do gênero nas configurações, com um botão "Ouvir".
- Modelo `Pandora:Assistant:SpeechModel`, padrão `gemini-3.8-flash-lite-tts`: medido ao vivo, ~3,5 s por
  frase contra ~5–6 s dos outros.
- **Como se pede a fala (Tars.Ai 0.5.0):** a persona vai como notas de direção (sotaque, estilo, ritmo,
  idade, uma por linha) acima do texto, sob um título de transcrição, e o código de idioma vem do idioma
  da conta (ou do idioma próprio do assistente). O primeiro formato, uma instrução em inglês na frente do
  texto, às vezes era lido em voz alta (1 em 6 ao vivo) e soava gringo; as notas nunca foram lidas em 18
  tentativas ao vivo (conferido transcrevendo o áudio de volta). Esses modelos recusam instrução de
  sistema, então as notas vão na mesma mensagem.
- Quando a resposta é falada, o texto aparece junto com o áudio; um botão para a voz, e mandar ou gravar
  também para. **Em streaming (Tars.Ai 0.7.0, 2026-11-30):** o web toca a fala conforme é gerada
  (`POST /speech/stream`, `streamGenerateContent`), então o texto e o primeiro som chegam uns 0,5–0,8 s
  depois de a resposta ser escrita, em vez de 4–5 s (mais em respostas longas); uma resposta de 23 s é
  gerada em uns 4 s, bem à frente da reprodução. Mesmo preço: ~25 tokens de áudio por segundo de fala. O
  Telegram continua com o arquivo inteiro, já que a nota de voz é um.
- **Velocidade (0,5× / 1× / 1,5× / 2×), sem mudar o tom:** um padrão nas configurações (`voice_speed`) e
  um botão rápido ao lado do microfone que troca na hora, até no meio da resposta. O web estica o áudio no
  tempo (WSOLA: quadros de 40 ms deslocados até 10 ms para encaixar, sobrepostos) e agenda só uns 0,3 s à
  frente, então a troca se ouve na hora; o "Ouvir" das configurações usa o `playbackRate` do próprio
  navegador. Medido: 6,9 s de fala tocam em 7,0 s a 1×, 3,55 s a 2× e 13,9 s a 0,5×. O Telegram tem o
  próprio botão de velocidade nas notas de voz. Desde o Tars.Ai 0.5.1 o áudio termina limpo: os
  modelos novos mandam um WAV inteiro com um bloco C2PA depois das amostras, que a 0.5.0 embrulhava de novo
  e tocava como chiado.
- **Telegram (J7b, 2026-11-30):** o texto sai na hora, como antes, e a mesma resposta segue como mensagem
  de voz uns segundos depois (escolha do usuário, em vez de um áudio só com legenda). O WAV vira OGG/Opus a
  32 kbps no Assistant (Concentus, código gerenciado: sem codec nativo no container), cerca de um décimo do
  tamanho, então cabe na outbox como `SendAssistantVoice`; o Channels manda com o `SendVoiceAsync` do
  Tars.Communication.Telegram (0.6.0). Mesma regra do web: sempre, ou só depois de um áudio. Toques nos
  botões (confirmar/cancelar) respondem só em texto. Medido ao vivo: uma nota de 4,5 s tem 18 KB.
- Os tokens da fala ainda não contam no orçamento mensal.

### J8: modo Jarvis (tela)

Uma segunda visualização na tela do assistente, sem tirar a atual.

- **No centro, "o modelo":** uma forma viva que se mexe de um jeito parado, de outro pensando e de outro
  falando (acompanha o áudio da J7).
- **Cor:** a do tema do usuário, ou uma escolhida.
- **Do lado, um terminal:** o que ele está fazendo, passo a passo (rodada, tool chamada, resultado,
  área enviada ao modelo), em tempo real pelo mesmo canal do streaming da J5.
- **Primeiro um protótipo** para fechar o visual; depois a tela.

**Resultado (2026-11-29):** uma aba "Modo Jarvis" ao lado de Conversa e Histórico, feita direto no app (o
protótipo é a tela).

- **O orb:** só CSS, nos tons da cor de destaque (`--ant-color-primary*`), então segue o tema. Parado ele
  respira; pensando, dois arcos giram e ele pulsa mais rápido; falando, o tamanho acompanha o volume da
  voz (um analisador do Web Audio enquanto a resposta toca) e saem ondas dele. Parado com menos animação.
- **O log:** hora, tipo (você, loop, ação, resp, erro, voz) e texto, alimentado pelos eventos do
  streaming; a resposta sendo escrita aparece com um cursor. Dura a visita.
- **Maximizar:** o orb sozinho no meio da tela (a tela cheia do navegador quando ele deixa), com o brilho
  vazando para o fundo, um mostrador em volta, a resposta como legenda e a caixa de texto embaixo. Esc
  fecha.

### Mãos livres (construída em 2026-11-30)

Um passo rumo à J9 sobre o fluxo que já existe: um botão ao lado do microfone deixa o microfone aberto, e
um detector de voz rodando no navegador (Silero VAD v5 via `@ricky0123/vad-web`, com modelo e runtime ONNX
servidos pelo próprio app em `/vad/`) acha onde cada fala começa e termina.

- **Sem clicar:** uma pausa de ~0,8 s encerra a fala, que vai como mensagem de voz (transcrita, depois o
  laço do agente, com tools e tudo) e é respondida em voz alta, independente do `voice_reply`.
- **Falar por cima** corta a voz dele na hora (com fala que o detector confirma, não tosse); uma fala dita
  enquanto um turno ainda roda espera por ele, já que as tools podem estar agindo.
- **Eco:** o cancelamento de eco do navegador impede que a própria voz dele conte como sua; com caixa de
  som alta em vez de fone ele ainda pode se cortar.
- **Medido** (fala alimentada ao detector no lugar do microfone): fala detectada 70 ms depois de começar,
  confirmada em 320 ms, encerrada ~0,5 s depois de parar; dali até o primeiro som ~5 s (4,1 s para
  transcrever e responder, ~0,7 s até o primeiro áudio). Mesmo custo de uma mensagem de voz.
- O padrão continua como estava; o mãos livres vale pela visita e fecha o microfone quando a página fecha.

### J9: conversa ao vivo (depois)

A [etapa 2 da §6](#etapa-2-conversa-ao-vivo-só-se-a-etapa-1-se-pagar): Gemini Live com áudio nativo,
interrupção, tools e entonação própria, no web e no Desktop. É a maior e fica por último; entra no
`voice_mode` como `live`.

### Custo estimado

Medido na J0 (~10 mil tokens de prompt por passo, ~500 de raciocínio por passo). O preço usado é o do
Flash em 2026: ~US$ 0,75/1M de entrada, US$ 0,075/1M do cache, US$ 3,75/1M de saída. Ele dobra em 2027.

| Cenário | Por mensagem | 30 mensagens/dia, por mês |
|---|---|---|
| Hoje (1 chamada) | ~US$ 0,009 | ~US$ 8 |
| Agente, mistura típica (maioria 1–2 passos) | ~US$ 0,012 | ~US$ 11 |
| Agente, tudo composto (3–4 passos) | ~US$ 0,02 | ~US$ 18 |

O cache do prefixo e as visões enxutas baixam isso. Separar o catálogo por um "roteador" fica de fora
enquanto o cache resolver.

### Depois (sem data)

- **Memória longa:** fatos que o usuário pede para lembrar ("prefiro reunião de manhã"). Ficam numa tabela
  própria, visível e apagável.
- **Resumos proativos:** a [questão 1](#7-questões-em-aberto).

## 6. Voz

Áudios já chegam pelo Telegram e pela web e são transcritos pelo Gemini. O que falta é falar. A etapa 1 é
a [J7](#j7-resposta-falada-tts); a etapa 2 é a [J9](#j9-conversa-ao-vivo-depois).

### Etapa 1: resposta falada (áudio entra, áudio sai)

- **Síntese de voz** sobre a resposta redigida da [§5](#5-agente-e-persona). As opções:
  - **Gemini TTS ⭐**: é o mesmo provedor e a mesma chave, e o tom é guiado por instruções em texto.
  - **ElevenLabs**: as vozes mais naturais, inclusive personalizadas. É mais um provedor e mais uma
    chave, e a cobrança é por caractere.
  - **Local (Piper ou similar)**: grátis e privado, mas soa mais sem graça.
- **Telegram:** a resposta sai como mensagem de voz (`sendVoice`, OGG/Opus). Verificar se o pacote
  Telegram do tars envia voz; se não, ele precisa desse método.
- **Web:** um botão de microfone e um player sob a resposta.
- **Preferência:** responder em áudio sempre, só quando o usuário falou, ou nunca.

### Etapa 2: conversa ao vivo (só se a etapa 1 se pagar)

- **O que é:** falar e ouvir em fluxo contínuo, com interrupções e resposta em menos de um segundo.
- **No que difere:** é outra arquitetura. Uma API de áudio nativo em streaming (por exemplo, o Gemini
  Live) recebe áudio e devolve áudio, e chama ferramentas sozinha.
- **O que precisa:**
  - um WebSocket do navegador ao backend e dele ao provedor;
  - os `IAssistantTool` atuais expostos nesse canal;
  - confirmações faladas.
- **Onde roda:** no web e no Pandora Desktop. O bot do Telegram não faz chamada de voz.

**Privacidade:** cada etapa manda mais coisa ao provedor. A etapa 1 manda o texto da resposta ao
serviço de voz. A etapa 2 transmite a voz do usuário o tempo todo enquanto a chamada está aberta. As
[regras de privacidade](architecture.md) precisam de uma linha para cada etapa antes de construí-la.

## 7. Questões em aberto

1. **Resumos proativos** ("aqui está o seu dia" às 07:00). Por enquanto não: `list_agenda` sob pedido
   cobre, e pela regra de privacidade o resumo seria montado por template aqui, não gerado. Um resumo
   gerado precisaria de decisão própria.
2. **Streaming.** Não é necessário para executar comandos; só importa na etapa 2 de
   [voz](#6-voz). A abstração do Tars não expõe.
3. **Retenção de conversas e invocações** (`ast002`–`ast004`), que hoje nunca são expurgadas.
