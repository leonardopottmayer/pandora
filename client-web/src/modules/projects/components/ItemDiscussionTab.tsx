import { useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { App, Button, Empty, Spin, Typography, theme } from 'antd'
import { toErrorMessage } from '@/lib/api/envelope'
import { useAuth } from '@/modules/identity/context/auth-context'
import { usePreferences } from '@/modules/identity/context/preferences-context'
import { formatDateTime } from '@/modules/finances/lib/format'
import type { CommentDto } from '../models'
import { useAddComment, useComments, useDeleteComment, useEditComment } from '../hooks/useProjects'
import { RichTextEditor } from './RichTextEditor'

/** The item's comments, oldest first, and a box for a new one. The author edits; the author or an admin deletes. */
export function ItemDiscussionTab({ itemKey, isAdmin, readOnly }: { itemKey: string; isAdmin: boolean; readOnly: boolean }) {
  const { t } = useTranslation()
  const { message, modal } = App.useApp()
  const { token } = theme.useToken()
  const { user } = useAuth()
  const { timeZone } = usePreferences()
  const { data: comments, isLoading } = useComments(itemKey)
  const add = useAddComment()
  const edit = useEditComment()
  const remove = useDeleteComment()
  const draft = useRef<string | null>(null)
  const [draftId, setDraftId] = useState(0)
  const [editing, setEditing] = useState<string | null>(null)
  const editBody = useRef<string | null>(null)

  async function post() {
    if (!draft.current) return
    try {
      await add.mutateAsync({ key: itemKey, body: draft.current })
      draft.current = null
      setDraftId((n) => n + 1)
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.comments.saveError')))
    }
  }

  async function saveEdit(comment: CommentDto) {
    if (!editBody.current) return
    try {
      await edit.mutateAsync({ key: itemKey, id: comment.id, body: editBody.current })
      setEditing(null)
    } catch (err) {
      message.error(toErrorMessage(err, t('projects.comments.saveError')))
    }
  }

  function confirmDelete(comment: CommentDto) {
    modal.confirm({
      title: t('projects.comments.deleteConfirm'),
      okText: t('common.delete'),
      okButtonProps: { danger: true },
      cancelText: t('common.cancel'),
      onOk: async () => {
        try {
          await remove.mutateAsync({ key: itemKey, id: comment.id })
        } catch (err) {
          message.error(toErrorMessage(err, t('projects.comments.deleteError')))
        }
      },
    })
  }

  if (isLoading) return <Spin size="small" />

  return (
    <div className="flex flex-col gap-4">
      {!comments?.length && <Empty image={Empty.PRESENTED_IMAGE_SIMPLE} description={t('projects.comments.empty')} />}
      {comments?.map((c) => {
        const mine = c.authorId === user?.id
        return (
          <div key={c.id} className="rounded-lg px-3 py-2" style={{ background: token.colorFillQuaternary }}>
            <div className="mb-1 flex flex-wrap items-center justify-between gap-2 text-xs" style={{ color: token.colorTextSecondary }}>
              <span>
                {mine ? t('projects.comments.you') : t('projects.comments.someone')} · {formatDateTime(c.createdAt, timeZone)}
                {c.editedAt && !c.deletedAt && ` · ${t('projects.comments.edited')}`}
              </span>
              {!c.deletedAt && !readOnly && editing !== c.id && (
                <span className="flex gap-1">
                  {mine && (
                    <Button size="small" type="link" onClick={() => { editBody.current = c.body; setEditing(c.id) }}>
                      {t('common.edit')}
                    </Button>
                  )}
                  {(mine || isAdmin) && (
                    <Button size="small" type="link" danger onClick={() => confirmDelete(c)}>
                      {t('common.delete')}
                    </Button>
                  )}
                </span>
              )}
            </div>
            {c.deletedAt ? (
              <Typography.Text type="secondary" italic>{t('projects.comments.deleted')}</Typography.Text>
            ) : editing === c.id ? (
              <div className="flex flex-col gap-2">
                <RichTextEditor docId={`comment-edit-${c.id}`} value={c.body} minHeight={60} onChange={(json) => (editBody.current = json)} />
                <span className="flex justify-end gap-2">
                  <Button size="small" onClick={() => setEditing(null)}>{t('common.cancel')}</Button>
                  <Button size="small" type="primary" loading={edit.isPending} onClick={() => void saveEdit(c)}>{t('common.save')}</Button>
                </span>
              </div>
            ) : (
              <RichTextEditor docId={`comment-${c.id}-${c.editedAt ?? ''}`} value={c.body} editable={false} />
            )}
          </div>
        )
      })}

      {!readOnly && (
        <div className="flex flex-col gap-2">
          <RichTextEditor docId={`${itemKey}-new-comment-${draftId}`} value={null} minHeight={80} onChange={(json) => (draft.current = json)} />
          <div className="flex justify-end">
            <Button type="primary" loading={add.isPending} onClick={() => void post()}>
              {t('projects.comments.post')}
            </Button>
          </div>
        </div>
      )}
    </div>
  )
}
