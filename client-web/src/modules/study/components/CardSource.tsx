import { Link } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Skeleton, Typography, theme } from 'antd'
import { FileTextOutlined } from '@ant-design/icons'
import { useCardSource } from '../hooks/useStudy'

/** The card's source excerpt after an "again": the blocks it comes from and a link to the Notes page. */
export function CardSource({ cardId }: { cardId: string }) {
  const { t } = useTranslation()
  const { token } = theme.useToken()
  const { data, isLoading, isError } = useCardSource(cardId)

  if (isLoading) return <Skeleton active paragraph={{ rows: 2 }} />
  if (isError || !data) return <Typography.Text type="secondary">{t('study.review.sourceGone')}</Typography.Text>

  return (
    <div className="flex flex-col gap-2 rounded-lg p-4" style={{ background: token.colorFillQuaternary }}>
      <Typography.Text type="secondary" className="text-xs uppercase tracking-wider">{t('study.review.goOver')}</Typography.Text>
      {data.blocks.map((text, i) => (
        <div key={i} className="whitespace-pre-wrap">{text.replace(/^#+\s*/, '')}</div>
      ))}
      <Link to={`/notes/${data.pageId}`} className="flex items-center gap-1 self-start">
        <FileTextOutlined /> {data.title || t('study.sources.untitled')}
      </Link>
    </div>
  )
}
