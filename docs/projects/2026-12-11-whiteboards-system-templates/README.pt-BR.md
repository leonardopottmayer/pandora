# Quadros: templates do sistema

[Projetos](../README.pt-BR.md) · [English](README.md)

**Status:** construído (2026-12-11) na `feat/whiteboards-rebuild`.

Os pacotes do sistema trazem um quadro pronto para cada tipo de diagrama do
levantamento do Miro (2026-12-09) que os Quadros reconstruídos já desenham. Eles
aparecem na galeria de novo quadro, em "Do sistema", cada um no pacote cujas formas usa.

## Decisão (2026-12-11)

| # | Decisão | Escolha |
|---|---|---|
| D1 | Templates agora, ou o que falta primeiro | **Templates agora** para os tipos que já dá para desenhar; as lacunas ficam como trabalho separado. |

## Templates

| Pacote | Templates |
|---|---|
| `flowchart` | Fluxograma, Fluxograma de algoritmo, Árvore de decisão, Fluxograma com raias |
| `bpmn` | Processo de pedido em BPMN |
| `mindmap` | Mapa mental, Mapa conceitual |
| `org` | Organograma |
| `uml` | Diagrama de classes, Diagrama de casos de uso, Máquina de estados |
| `dfd` | Diagrama de fluxo de dados |
| `vsm` | Mapa de fluxo de valor |
| `er` | Modelo de banco (das [tabelas de banco](../2026-12-11-whiteboards-db-tables/README.pt-BR.md)) |
| `basic` | EAP, Arquitetura de software, Diagrama de rede, T-chart, Gantt (uma tabela), Modelo lógico, Diagrama de Venn, Espinha de peixe |

Os nomes ficam em inglês, como os dos pacotes. Cada template é validado como quadro pelo teste dos pacotes. As
miniaturas da galeria montam as árvores como o quadro monta.

## Falta

- **Ainda não dá para desenhar:** gráficos (barra, pizza, linha), diagramas a partir do código do Mermaid, diagramas
  de sequência UML (linhas de vida).
- **Em parte:** arquitetura de nuvem sem ícones dos serviços (AWS, Azure, GCP), sem pacote Cisco, Gantt só como
  tabela, espinha de peixe montada à mão com conectores.
