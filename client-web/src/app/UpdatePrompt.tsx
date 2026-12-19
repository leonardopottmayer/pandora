import { useEffect } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button } from 'antd'

/**
 * Registers the app shell's service worker (production only) and, when a release arrives while the app
 * is open, offers to reload. An installed app can stay open for days, so it looks again on coming back.
 */
export function UpdatePrompt() {
  const { t } = useTranslation()
  const { notification } = App.useApp()

  useEffect(() => {
    if (!import.meta.env.PROD || !('serviceWorker' in navigator)) return
    let registration: ServiceWorkerRegistration | undefined
    const checkForUpdate = () => {
      if (document.visibilityState === 'visible') void registration?.update().catch(() => {})
    }

    navigator.serviceWorker
      .register('/sw.js')
      .then((reg) => {
        registration = reg
        reg.addEventListener('updatefound', () => {
          // The first install is not an update: nothing was running before it.
          if (!navigator.serviceWorker.controller) return
          const worker = reg.installing
          worker?.addEventListener('statechange', () => {
            if (worker.state !== 'activated') return
            notification.info({
              key: 'app-update',
              title: t('app.updateTitle'),
              description: t('app.updateDescription'),
              duration: 0,
              actions: (
                <Button type="primary" size="small" onClick={() => window.location.reload()}>
                  {t('app.updateReload')}
                </Button>
              ),
            })
          })
        })
      })
      .catch(() => {
        /* without the worker the app still works, only without the cache */
      })

    document.addEventListener('visibilitychange', checkForUpdate)
    return () => document.removeEventListener('visibilitychange', checkForUpdate)
  }, [notification, t])

  return null
}
