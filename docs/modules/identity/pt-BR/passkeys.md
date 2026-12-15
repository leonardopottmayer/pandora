# Passkeys

[← Voltar ao índice](README.md) · Relacionados: [Autenticação](authentication.md), [MFA](mfa.md), [Modelo de dados](data-model.md#idt012_passkey), [Spec](../../../projects/2026-12-15-passkeys/spec.md)

---

Uma **passkey** entra na conta com um par de chaves guardado pelo aparelho ou pelo gerenciador de senhas
(Chaves do iCloud, Gerenciador de Senhas do Google, Windows Hello, Bitwarden). O Pandora guarda só a chave pública.
As checagens do WebAuthn e as regras das cerimônias ficam no Tars (`Pottmayer.Tars.Security.Passkeys`, motor
`Passkeys.Fido2`); o Identity guarda as credenciais na `idt012` e transforma uma passkey verificada em tokens.

## 1. Regras

- **Descobrível, com verificação do usuário, sem atestação.** O login não informa usuário: a passkey diz quem é,
  pelo user handle, que são os 16 bytes do id do usuário.
- **Dois fatores em um.** O aparelho e a biometria ou o PIN: entrar com passkey nunca pede o código TOTP.
- **Adicionar e remover pedem a senha de novo**, e cada um manda um e-mail de segurança (`PasskeyAdded`,
  `PasskeyRemoved` → Channels `passkey-added`, `passkey-removed`).
- **As recusas são iguais.** Passkey desconhecida, de outro usuário, assinatura inválida ou cerimônia já usada:
  todas respondem 401 `Identity.InvalidCredentials`. Depois da passkey, as checagens da conta são as do login
  com senha (`AccountNotActive`, `PendingApproval`).
- Uma cerimônia vale uma vez, por 5 minutos. As cerimônias ficam em memória: reiniciar só obriga a tentar de novo.
- O contador de assinaturas tem de subir (passkeys sincronizadas sempre mandam 0, e isso passa).

## 2. Fluxos

```
Adicionar (sessão)                               Entrar (anônimo)
POST /passkeys/registration/options {password}   POST /auth/passkey/options
  → { ceremonyId, options }                        → { ceremonyId, options }
navegador: navigator.credentials.create          navegador: navigator.credentials.get
POST /passkeys/registration                      POST /auth/passkey { ceremonyId, response }
  { ceremonyId, response, name } → passkey         → tokens (como /auth/signin)
```

`options` é o JSON do WebAuthn nível 3 (`PublicKeyCredential.parse…OptionsFromJSON`); `response` é o
`credential.toJSON()` do navegador.

## 3. Configuração

`Pandora:Identity:Passkeys` (`RpId`, `RpName`, `Origins`, validadas na subida). Uma passkey só funciona no
endereço em que foi criada:

| Ambiente | RP ID | Origem |
|---|---|---|
| Local | `localhost` | `http://localhost:5173` (`appsettings.Development.json`) |
| Docker | `PASSKEYS_RP_ID` (padrão `localhost`) | `APP_BASE_URL` (padrão `http://localhost:${HTTP_PORT}`) |

Em prod, as duas apontam para o endereço do Tailscale: passkeys criadas lá não funcionam em `localhost:8730`, e vice-versa.
