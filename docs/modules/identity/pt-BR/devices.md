# Dispositivos

[← Voltar ao índice](README.md) · Relacionados: [Chaves de API](api-keys.md), [Autenticação](authentication.md), [Modelo de Dados](data-model.md#idt009_device), [Pandora Desktop](../../../architecture/pt-BR/desktop-client.md)

---

Um **dispositivo** é um computador pareado — hoje o Pandora Desktop; depois um agente headless ou um
celular — que chama a API com **chave própria** em vez da sessão do usuário. Trabalho em segundo plano
(o agente do Files escaneando um disco com a janela fechada) não pode depender de uma sessão: sessões
expiram e carregam todo o alcance do usuário.

A chave de um dispositivo é uma [chave de API](api-keys.md) comum, do tipo `desktop`: fica na `idt010`,
tem uma lista de permissões limitada às do dono, registra as requisições e é revogada junto com o
dispositivo. A linha do dispositivo (`idt009`) guarda o que descreve a máquina.

## 1. Pareamento

O usuário está logado; o dispositivo é pareado pela web, com a sessão:

```
POST /identity/devices  { name, platform, form }
→ { device, key }        ← a chave aparece aqui uma vez, nunca mais
```

- `platform`: `windows` | `linux` | `macos` | `android` | `ios`. `form`: `desktop` | `headless` | `mobile`.
- A chave nasce com `access = listed` e as permissões que os comandos do agente do Files pedem:
  `files.roots.read`, `files.scans.run`. Como qualquer chave, nunca faz mais do que o dono pode.

Dentro do Pandora Desktop, **Conta → Chaves de API** mostra "Conectar este computador": a página registra
o dispositivo com o nome do computador e entrega a chave ao app pela bridge
(`desktop.storeCredential`), que a criptografa com DPAPI. Ver
[desktop-client §4.5](../../../architecture/pt-BR/desktop-client.md).

## 2. Autenticando com a chave

O dispositivo envia `X-Api-Key: pdk_…`, como qualquer chave de API (ver
[Chaves de API §5](api-keys.md#5-autorização)). Além das claims da chave, a de um dispositivo leva
`device_id`.

## 3. Endpoints que pedem um dispositivo

Uma chave alcança qualquer endpoint que as permissões dela permitam. Um endpoint que só faz sentido para
um computador (a configuração do agente do Files é por dispositivo) também pede a política de
dispositivo:

```csharp
[Authorize(AuthenticationSchemes = DeviceAuthorization.Scheme, Policy = DeviceAuthorization.Policy)]
```

Ela exige a claim `device_id`, então uma sessão ou uma chave que não é de dispositivo nunca a satisfaz.

## 4. Listar e revogar

`GET /identity/devices` lista os dispositivos **ativos** do usuário (mais novos primeiro); `scopes` e
`lastSeenAt` vêm da chave do dispositivo (as permissões e o último uso). `DELETE /identity/devices/{id}`
revoga o dispositivo **e** a chave; revogar a chave pela tela de chaves revoga o dispositivo também.
Dispositivos revogados saem da lista; as linhas ficam. Dispositivo de outro usuário responde 404.
Parear, listar e revogar são só com sessão.

O Pandora Desktop confere a chave ao abrir (`GET /identity/devices/me`) e a esquece num 401, então um
computador revogado de outro lugar aparece como "não conectado" na próxima vez que abrir.
