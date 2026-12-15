import { useCallback, useEffect, useRef } from 'react'
import { Link, useNavigate, useLocation } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { App, Button, Card, Divider, Form, Input } from 'antd'
import { KeyOutlined } from '@ant-design/icons'
import { useMutation } from '@tanstack/react-query'
import { useAuth } from '../context/auth-context'
import { AuthLayout } from '../components/AuthLayout'
import { toErrorMessage } from '@/lib/api/envelope'
import { passkeysSupported } from '../services/passkeys.service'

// The server keeps a sign-in ceremony for 5 minutes; the waiting suggestion starts a new one before that.
const CONDITIONAL_RENEW_MS = 4 * 60_000

interface LoginForm {
  login: string
  password: string
}

export function LoginPage() {
  const { t } = useTranslation()
  const { login, loginWithPasskey } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const { message } = App.useApp()

  const from = (location.state as { from?: { pathname: string } } | null)?.from?.pathname ?? '/'

  const mutation = useMutation({
    mutationFn: (values: LoginForm) => login(values.login.trim(), values.password),
    onSuccess: (result) => {
      if (result.mfa) {
        navigate('/mfa', { state: { ticket: result.mfa.ticket, from }, replace: true })
        return
      }
      message.success(t('login.success'))
      navigate(from, { replace: true })
    },
    onError: (err) => message.error(toErrorMessage(err, t('login.error'))),
  })

  const signedIn = useCallback(() => {
    message.success(t('login.success'))
    navigate(from, { replace: true })
  }, [message, navigate, from, t])

  // Conditional UI: the username field offers the user's passkeys among its suggestions. Each start bumps the
  // generation; a loop that sees a newer one (stopped, restarted, unmounted) gives up.
  const generation = useRef(0)
  const conditional = useRef<AbortController | null>(null)
  const startConditional = useCallback(async () => {
    const mine = ++generation.current
    if (!passkeysSupported() || !(await PublicKeyCredential.isConditionalMediationAvailable?.())) return
    while (generation.current === mine) {
      const call = new AbortController()
      conditional.current = call
      const renew = setTimeout(() => call.abort(), CONDITIONAL_RENEW_MS)
      try {
        if (await loginWithPasskey('conditional', call.signal)) return signedIn()
      } catch (err) {
        // A refused passkey or a server that won't answer: say so and wait for the button, instead of looping.
        if (generation.current === mine) message.error(toErrorMessage(err, t('login.passkeyError')))
        return
      } finally {
        clearTimeout(renew)
      }
      // Ended on its own (the browser refused, nothing to offer): only the renewal timer starts another round.
      if (!call.signal.aborted) return
    }
  }, [loginWithPasskey, signedIn, message, t])

  const stopConditional = () => {
    generation.current++
    conditional.current?.abort()
  }

  useEffect(() => {
    void startConditional()
    return stopConditional
  }, [startConditional])

  const passkey = useMutation({
    mutationFn: () => {
      stopConditional()
      return loginWithPasskey()
    },
    onSuccess: (ok) => (ok ? signedIn() : void startConditional()),
    onError: (err) => {
      message.error(toErrorMessage(err, t('login.passkeyError')))
      void startConditional()
    },
  })

  return (
    <AuthLayout>
      <Card title={t('login.title')} className="shadow-sm">
        <Form layout="vertical" onFinish={mutation.mutate} autoComplete="on">
          <Form.Item
            name="login"
            label={t('login.idLabel')}
            rules={[{ required: true, message: t('login.idRequired') }]}
          >
            <Input placeholder={t('login.idLabel')} autoComplete="username webauthn" size="large" />
          </Form.Item>
          <Form.Item
            name="password"
            label={t('login.passwordLabel')}
            rules={[{ required: true, message: t('login.passwordRequired') }]}
          >
            <Input.Password
              placeholder={t('login.passwordLabel')}
              autoComplete="current-password"
              size="large"
            />
          </Form.Item>
          <Form.Item className="mb-0">
            <Button type="primary" htmlType="submit" loading={mutation.isPending} block size="large">
              {t('login.submit')}
            </Button>
          </Form.Item>
        </Form>
        {passkeysSupported() && (
          <>
            <Divider plain>{t('login.or')}</Divider>
            <Button icon={<KeyOutlined />} block size="large" loading={passkey.isPending} onClick={() => passkey.mutate()}>
              {t('login.passkey')}
            </Button>
          </>
        )}
        <div className="mt-4 flex flex-col items-center gap-2 text-center">
          <Link to="/forgot-password">{t('login.forgot')}</Link>
          <Link to="/register">{t('login.noAccount')}</Link>
        </div>
      </Card>
    </AuthLayout>
  )
}
