# Biblioteca de mídia

[← Voltar ao índice](README.md) · Relacionados: [Modelo de dados](data-model.md), [Blocos e editor](blocks.md), [Referência de API](api-reference.md)

---

## 1. O que é

As imagens e os arquivos que as notas mostram são **arquivos da biblioteca compartilhada** do Files
([Files §9](../../files/pt-BR/product-plan.md#9-biblioteca)). O Notes guarda só os ids, nos blocos; os
bytes, o nome, a pasta, as tags e as miniaturas ficam na biblioteca. Desde 2026-12 (L2 do projeto da
biblioteca) o Notes não tem biblioteca própria nem a tela `/notes/library`: essa rota leva para
`/files/library`.

Colar ou arrastar um arquivo no editor, ou "Enviar e inserir" no seletor, manda ele por
`POST /notes/media`, que o adiciona à pasta **Notes** da biblioteca (`ILibrary.AddAsync` com o módulo
`notes`) e insere o bloco que o mostra.

## 2. O que o Notes ainda serve

As URLs que uma nota embute continuam as mesmas, então o conteúdo que já existe segue funcionando:

- `GET /notes/media/{id}` e `GET /notes/media/{id}/thumbnail` abrem o arquivo da biblioteca
  (`ILibrary.OpenAsync`) para o dono, com **`Cache-Control: private, max-age=31536000, immutable`** —
  um id aponta para bytes que nunca mudam.
- `GET /notes/media/lookup?ids=` responde vários ids de uma vez (até 200) como `MediaItemDto`
  (`kind` = `image` quando a biblioteca mediu o arquivo, senão `file`); ids que não são do usuário
  ficam de fora. O cartão de arquivo tira o tamanho daqui.
- Uma página pública busca os bytes por `/public/notes/pages/{token}/media/{id}`, que só serve os
  arquivos que aquela página usa, da biblioteca do dono da página.

O token fica no `localStorage`, não num cookie, então nem um `<img src>` nem um clique chegam nessas
rotas sozinhos: o cliente busca o blob pelo `apiClient` (`lib/api/blob.ts`) e usa uma object URL
(`hooks/useMediaUrls.ts`).

Miniaturas (WebP de até 400 px, para imagens maiores que isso), limite de upload e arquivos recusados
são regras da biblioteca; ver Files §9.

## 3. Mídia dentro das notas

**Inserir.** `/image` e `/file` no menu de barra, ou o botão de imagem na barra da página, abrem o
seletor da biblioteca (`components/library/MediaPickerModal.tsx` sobre o compartilhado
`src/components/library/LibraryFilePicker.tsx`): pastas, busca, grade e "Enviar e inserir".
`/gallery`, `/audio` e `/pdf` também aceitam arquivos da biblioteca. Todos esses blocos guardam o
`mediaId` do arquivo; ver [Blocos e editor §3](blocks.md#mídia).

- Um **bloco de imagem** tem largura, alinhamento (`left`, `center`, `right`; uma imagem flutuante
  perde a flutuação no celular) e legenda. Um clique abre em tela cheia.
- Um **bloco de arquivo** aparece como cartão com ícone, nome e tamanho; um clique baixa.
- Uma **capa** e um **ícone de página** (`media:{id}`) também podem ser imagens da biblioteca.

## 4. Que notas usam cada arquivo

`nte010_page_media` é derivada do documento a cada salvamento, como os links entre páginas
(`PageMediaSynchronizer`): todo `mediaId` nas props de qualquer bloco, mais a capa ou o ícone da
biblioteca, de um arquivo do usuário, vira uma linha. Tirar o bloco tira a linha; excluir a página de
vez tira todas as linhas dela.

O Notes registra `NotesLibraryUsageSource` (`ILibraryUsageSource`), então a biblioteca lista essas
páginas como usos do arquivo (com link para `/notes/{pageId}`), não o conta em **Sem uso** e **recusa
excluí-lo** enquanto uma página o mostra (409 `Files.LibraryFileInUse`).

## 5. As tabelas antigas

`nte002_media`, `nte003_file_blob`, `nte008_media_folder` e `nte009_media_rendition` foram copiadas
para a biblioteca com os mesmos ids (migration `20261227120000-copy-notes-media-to-library`): as pastas
debaixo da pasta do módulo Notes, os itens vivos mais os excluídos que alguma página ainda mostrava.
Nada lê mais essas tabelas; elas ficam uma release para permitir rollback e saem numa migration
posterior.
