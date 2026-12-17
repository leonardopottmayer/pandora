# Status de implementação

[← Voltar ao índice](README.md)

Um retrato do que está construído no código versus o que está desenhado mas ainda não implementado.

---

## Implementado

| Área | Notas |
|---|---|
| **Revisão do frontend** | Segurança e troca de senha seguem PageHeading/SettingsSection, com quebra de linha nas ações dos códigos de recuperação. Dispositivos distinguem falhas de consulta de resultados vazios e formatam o último acesso com idioma e fuso do aplicativo. Alertas e espaçamentos usam a API atual do Ant Design. |
| **Scaffold do módulo** | Sete projetos por camada; schema `identity`; `idt001`–`idt011`. |
| **Usuário + senha** | Agregado `User`; hash Argon2id (`Argon2PasswordHasher`); username/e-mail únicos. |
| **Cadastro + ativação** | `SignUp`; `AccountActivationRequested` → e-mail; `activate` consome `idt004`; `AccountActivated`. |
| **Login** | Verificação Argon2id; falha uniforme; JWT access token + refresh rotativo (`idt002`), via Tars. |
| **Refresh + logout** | `refresh` rotaciona tokens de uso único (`consumed_at`); `signout` consome; `RefreshTokenPurgeBackgroundService` limpa. |
| **Reset/troca de senha** | `forgot` (uniforme) → `PasswordResetRequested`; `reset` consome `idt005`; `change` autenticado; `PasswordChanged`. |
| **MFA (TOTP)** | `setup`/`enable`/`disable`/`status`; biblioteca TOTP do Tars; segredo encriptado (`idt006`, `ISecretProtector` do Tars), nenhum código aceito duas vezes; códigos de recuperação hasheados de uso único (`idt007`); challenge de login (`idt008`); `MfaEnabled`/`MfaDisabled`. |
| **Preferências** | `idt003` — tema, idioma, **fuso, início da semana**; `GET`/`PUT` com validação. |
| **Contratos** | Seis eventos de segurança consumidos pelos subscribers do Channels. |
| **Passkeys** | `idt012`; adicionar (senha, depois o aparelho) / listar / renomear / remover (senha) em `/identity/passkeys`; login por `/auth/passkey`, que pula o MFA; e-mails `PasskeyAdded`/`PasskeyRemoved`. Checagens do WebAuthn no tars (`Security.Passkeys.Fido2`). Tela: seção Passkeys na Segurança, e botão mais sugestão no campo de usuário no login. Ver [Passkeys](passkeys.md). |
| **Dispositivos** | `idt009`; parear/listar/revogar + `devices/me`; cada dispositivo tem uma chave de API `desktop`; `DeviceAuthorization.Policy` para endpoints que pedem um computador. Ver [Dispositivos](devices.md). |
| **Chaves de API (K1, backend)** | Chaves na `idt010` (tipo, acesso total ou listado, validade, troca, revogação) e histórico de cada requisição na `idt011`; um `[Authorize]` simples aceita sessão ou `X-Api-Key`, limitado às permissões do dono e à lista da chave (`AddTarsApiKeyPermissionBound` do tars no Admin); endpoints só de sessão declaram `SessionAuthorization.Scheme`; limite por chave; endpoints `/identity/api-keys`. Tela (K2): Conta › Chaves de API, com Dispositivos incorporado. Visão do admin (K3): Admin › Chaves de API lista toda chave ativa, abre o uso e revoga (auditado como `api-key.revoked`). Ver [Chaves de API](api-keys.md). |
| **Frontend** | `client-web/src/modules/identity` — login, cadastro, MFA, preferências, dispositivos conectados (pareia este computador dentro do Pandora Desktop). |

## Fatos notáveis para outros módulos

- **O Identity carrega o fuso IANA e o início da semana** (`idt003`) — o par
  que o plano da Agenda listava como pré-requisito de "fase 0". Está **construído e exposto** via
  `PUT /identity/preferences`. Consumi-lo por completo (padrões de item na Agenda, quiet hours do
  Channels) é trabalho de follow-up *naqueles* módulos, não aqui. Ver [Preferências](preferences.md). O offset de alerta
  padrão foi para a `agd013_preferences`, da própria Agenda, em 2026-11-01.
- **E-mails de segurança** fluem inteiramente pelo caminho fato→template do Channels; o Identity não
  nomeia template.

## Ainda não implementado (futuro)

| Área | Status |
|---|---|
| **Login social / OAuth** (ex. login com Google) | Não implementado. (Distinto de [Integrations](../../integrations/pt-BR/overview.md), que é o Pandora chamando o Google *como* o usuário.) |
| **UI de gestão de sessões** | Refresh tokens são guardados + purgados, mas não há lista de sessões logadas para revogar uma a uma. (Os *dispositivos* pareados têm — ver [Dispositivos](devices.md).) |
| **WebAuthn / passkeys** | Futuro — o MFA é só TOTP hoje. |
| **Papéis / permissões** | Ficam no módulo [Admin](../../admin/pt-BR/README.md) (papéis, permissões por ação, feature flags), não no Identity. |
