import { useTranslation } from 'react-i18next'
import { Alert, Modal, Typography } from 'antd'
import type { ApiKeySecret } from '../../models'

/** The only time a secret is shown: after creating a key or rotating it. */
export function ApiKeySecretModal({ secret, onClose }: { secret: ApiKeySecret | null; onClose: () => void }) {
  const { t } = useTranslation()
  return (
    <Modal
      open={secret !== null}
      title={t('apiKeys.secret.title', { name: secret?.key.name })}
      okText={t('apiKeys.secret.done')}
      onOk={onClose}
      onCancel={onClose}
      cancelButtonProps={{ style: { display: 'none' } }}
      mask={{ closable: false }}
    >
      <div className="flex flex-col gap-3">
        <Alert type="warning" showIcon title={t('apiKeys.secret.once')} />
        <Typography.Paragraph code copyable={{ text: secret?.secret }} className="!mb-0 break-all">
          {secret?.secret}
        </Typography.Paragraph>
        <Typography.Text type="secondary" className="text-xs">
          {t('apiKeys.secret.howTo')}
        </Typography.Text>
      </div>
    </Modal>
  )
}
