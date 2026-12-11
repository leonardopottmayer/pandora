# Quadros: pacotes (W3)

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** concluído (2026-12-11).

A terceira onda da [paridade com o Miro](../2026-12-11-whiteboards-miro-parity/README.pt-BR.md): bibliotecas de
diagrama mais completas, um pacote de wireframe e os ícones de arquitetura dos provedores de nuvem. Nenhum tipo de item
novo e nenhuma mudança no formato do documento.

## Escopo

| Pacote (`key`) | Adicionado |
|---|---|
| Fluxograma (`flowchart`) | 12 formas: dados armazenados, armazenamento interno, limite de laço, ordenar, intercalar, extrair, junção de soma, ou, cartão, fita perfurada, armazenamento de acesso direto, acesso sequencial |
| BPMN (`bpmn`) | 22 formas: tarefas de usuário, serviço, script, envio, recebimento, manual e regra de negócio; atividade de chamada, transação, subprocesso de evento; inícios por mensagem, tempo e sinal; mensagem e tempo intermediários; fins com mensagem, erro e terminal; gateway complexo; entrada e saída de dados; mensagem |
| UML (`uml`) | 13 formas: ação, fim de fluxo, enviar sinal, aceitar evento, evento de tempo, nó, artefato, interfaces fornecida e requerida, quadro (fragmento) e os estereótipos fronteira, controle e entidade |
| Wireframe (`wireframe`, novo) | 25 controles (telas desktop, celular e tablet, botão, campo, lista suspensa, busca, área de texto, caixa de seleção, rádio, interruptor, controle deslizante, contador, barra de progresso, abas, avatar, imagem, barra de navegação, item de lista, cartão, diálogo, alerta, etiqueta, paginação, calendário) e 2 templates (login no celular, painel no desktop) |
| AWS (`aws`, novo) | 767 ícones (de serviço e de recurso, versão clara) e um template de aplicação web |
| Azure (`azure`, novo) | 644 ícones e um template de aplicação web |
| Google Cloud (`gcp`, novo) | 45 ícones de produto e de categoria e um template de app com analytics |
| Kubernetes (`kubernetes`, novo) | 31 ícones de recurso e um template de deployment |

## Decisões

- **D1.** Os quatro provedores agora, para uso pessoal (escolha do usuário). Os ícones vêm do pacote de cada
  provedor, baixado uma vez com a aprovação do usuário; o gerador só lê os SVGs.
- **D2.** Ícones de nuvem são figuras coloridas inteiras, não traços na grade do Lucide: cada conjunto é um pedaço JSON
  de documentos SVG limpos (`{slug: [título, svg]}`), carregado na primeira vez que um ícone dele é desenhado ou a aba
  Nuvem abre. O quadro os desenha como imagens, então os únicos estilos são os do rótulo (tamanho, fonte, alinhamento).
- **D3.** Os SVGs são limpos na geração: scripts, `foreignObject`, estilos (as regras de classe vão antes para os
  elementos), metadados de editor e links externos saem. A exportação SVG embute o ícone pela URL `data:`.
- **D4.** As chaves dos ícones são slugs dos nomes do provedor (`aws.amazon-simple-storage-service`), para passar na
  checagem de nome do backend; o painel agrupa por provedor e pelas categorias do próprio provedor.

## Resultado

- Backend: quatro pacotes de ícones novos (ids `…0003` a `…0006`) e o pacote `wireframe` (`…001f`); `flowchart`,
  `bpmn` e `uml` revisados. 22 pacotes do sistema, 90 templates do sistema.
- Web: as formas novas em `engine/shapes/`; os conjuntos de nuvem em `icons/` (`LICENSES.md` lista fontes e termos);
  aba Nuvem no painel de ícones, com busca nos conjuntos carregados. Um teste confere cada forma que os pacotes listam
  com o desenho dela (tamanho e cores).
- Conferido no navegador: os pacotes sincronizam; os seis templates novos criam quadros que desenham certo (uma
  primeira versão desenhava a maioria dos ícones do Google Cloud em preto, corrigido copiando as regras de classe);
  todas as formas novas num quadro; a aba Nuvem e a busca.
