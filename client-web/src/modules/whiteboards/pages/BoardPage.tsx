import { Link, useParams } from 'react-router-dom'
import { useTranslation } from 'react-i18next'
import { Skeleton, Typography } from 'antd'
import { ArrowLeftOutlined } from '@ant-design/icons'
import { PageHeading } from '@/components/settings/PageHeading'
import { useBoard } from '../hooks/useWhiteboards'

// ponytail: only the board's name for now; the canvas editor replaces this page's body in the next piece.
export function BoardPage() {
  const { t } = useTranslation()
  const { id = '' } = useParams()
  const { data: board, isLoading } = useBoard(id)

  return (
    <div className="mx-auto flex w-full max-w-5xl flex-col gap-6">
      <Link to="/whiteboards" className="flex w-fit items-center gap-2 text-sm">
        <ArrowLeftOutlined /> {t('nav.whiteboards')}
      </Link>
      {isLoading || !board ? (
        <Skeleton active />
      ) : (
        <>
          <PageHeading title={board.name} description={t('whiteboards.boards.items', { count: board.itemCount })} />
          <Typography.Text type="secondary">{t('whiteboards.board.editorSoon')}</Typography.Text>
        </>
      )}
    </div>
  )
}
